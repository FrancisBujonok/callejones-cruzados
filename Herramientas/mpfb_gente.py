"""
Paso 53: arma las personas nuevas de la feria con MPFB2 (MakeHuman para Blender) y las exporta a Unity.

Uso: abrir Blender (con la extension MPFB y los paquetes de recursos instalados), ir a Scripting,
abrir este archivo y darle Run. Arma las personas de la lista PERSONAS y exporta cada una a
Assets/_Project/Models/GenteNueva/<Nombre>.fbx (con sus texturas en <Nombre>.fbm y un <Nombre>.json
que dice que textura va en cada material; Unity lo lee para armar los materiales PS1).

Recursos (todos CC0) en Documents/Callejones/Blender/mpfb_packs:
makehuman_system_assets, skins01, skins02, shirts01, pants01.

Lo importante que aprendimos (Paso 53):
- detailed_helpers=True: sin las "ayudas" de las articulaciones, el esqueleto sale siempre del
  tamano por defecto y no coincide con el cuerpo (brazos metidos en el pecho).
- feet_on_ground=False: con True, el esqueleto queda corrido. Se apoya en el piso despues,
  moviendo el esqueleto (el cuerpo es hijo del esqueleto).
- El cuerpo se cambia por un "proxy" de baja resolucion (male1591 / female1605): queda en
  unos 3.000 triangulos y la cara no se rompe como cuando se reduce el cuerpo a la fuerza.
- La ropa y el pelo se reducen con un modificador Decimate (25-30 %).
"""
import bpy, os, glob, json
from mathutils import Vector, Matrix
from bl_ext.blender_org.mpfb.services.humanservice import HumanService

UD = os.path.join(os.environ["APPDATA"], r"Blender Foundation\Blender\5.3\extensions\.user\blender_org\mpfb\data")
OUT = os.path.expanduser(r"~\Documents\Callejones\Callejones-Cruzados\Assets\_Project\Models\GenteNueva")


def J(*p):
    return os.path.join(UD, *p)


def mhclo(kind, name):
    f = glob.glob(J(kind, name, "*.mhclo")) or glob.glob(J(kind, "*", name + ".mhclo"))
    return f[0]


def pose_arms(rig, spread):
    """Baja los brazos (de la pose en A a una pose quieta) y lo guarda como accion 'Quieto'."""
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')

    def point(bname, d):
        pb = rig.pose.bones[bname]
        bpy.context.view_layer.update()
        head = rig.matrix_world @ pb.head
        tail = rig.matrix_world @ pb.tail
        rot = (tail - head).normalized().rotation_difference(d.normalized()).to_matrix().to_4x4()
        mw = rig.matrix_world @ pb.matrix
        loc = mw.to_translation()
        pb.matrix = rig.matrix_world.inverted() @ (Matrix.Translation(loc) @ rot @ Matrix.Translation(-loc) @ mw)
        bpy.context.view_layer.update()

    for s in ("l", "r"):
        side = 1 if (rig.matrix_world @ rig.pose.bones["upperarm_" + s].head).x > rig.matrix_world.translation.x else -1
        point("upperarm_" + s, Vector((spread * side, 0.03, -1)))
        point("lowerarm_" + s, Vector((spread * 0.45 * side, -0.15, -1)))
        point("hand_" + s, Vector((0.02 * side, -0.05, -1)))
    bpy.ops.object.mode_set(mode='OBJECT')
    act = bpy.data.actions.new(rig.name + "_Quieto")
    rig.animation_data_create()
    rig.animation_data.action = act
    for pb in rig.pose.bones:
        for f in (1, 30):
            pb.keyframe_insert("location", frame=f)
            pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)


def diffuse_of(mat):
    """La textura de color de un material (no la de normales, rugosidad, etc.)."""
    if not mat or not mat.use_nodes:
        return None
    cands = []
    for n in mat.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image:
            nm = os.path.basename(n.image.filepath) or n.image.name
            if any(k in nm.lower() for k in ("norm", "rough", "height", "_ao", "bump", "spec", "displace", "metal")):
                continue
            cands.append(nm)
    pref = [c for c in cands if any(k in c.lower() for k in ("diffuse", "color", "base", "tex", "albedo"))]
    return (pref or cands or [None])[0]


def build_person(name, macro, skin, hair, clothes, eyes="brown", brows="eyebrow001", lashes="eyelashes01",
                 proxy="male1591", spread=0.2):
    bm = HumanService.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True,
                                   feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm.name = name
    HumanService.add_builtin_rig(bm, "game_engine")
    rig = bm.parent
    rig.name = name + ".rig"
    assets = [(J("eyes", "low-poly", "low-poly.mhclo"), "Eyes"), (mhclo("eyebrows", brows), "Eyebrows"),
              (mhclo("eyelashes", lashes), "Eyelashes")]
    if hair:
        assets.append((mhclo("hair", hair), "Hair"))
    assets += [(mhclo("clothes", c), "Clothes") for c in clothes]
    for path, kind in assets:
        HumanService.add_mhclo_asset(path, bm, asset_type=kind, subdiv_levels=0, material_type="MAKESKIN")
    HumanService.add_mhclo_asset(J("proxymeshes", proxy, proxy + ".proxy"), bm, asset_type="Proxymeshes",
                                 subdiv_levels=0, material_type="MAKESKIN")
    px = [o for o in bpy.data.objects if o.name.startswith(name + "." + proxy)][0]
    HumanService.set_character_skin(glob.glob(J("skins", skin, "*.mhmat"))[0], bm, bodyproxy=px, skin_type="MAKESKIN")
    # Ojos: una textura simple (MPFB los arma con nodos que no pasan al FBX)
    eye = [o for o in bpy.data.objects if o.name.startswith(name + ".low-poly")][0]
    m = bpy.data.materials.new(name + "_ojos")
    m.use_nodes = True
    t = m.node_tree.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(J("eyes", "materials", eyes + "_eye.png"), check_existing=True)
    m.node_tree.links.new(t.outputs["Color"], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    eye.data.materials.clear()
    eye.data.materials.append(m)
    bm.hide_set(True)
    bm.hide_render = True
    # Apoyar en el piso
    dg = bpy.context.evaluated_depsgraph_get()
    low = 99.0
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.name.startswith(name + ".") and o.visible_get():
            ev = o.evaluated_get(dg)
            me = ev.to_mesh()
            low = min(low, min((o.matrix_world @ v.co).z for v in me.vertices))
            ev.to_mesh_clear()
    rig.location.z -= low
    pose_arms(rig, spread)
    # Menos poligonos en ropa y pelo
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.name.startswith(name + ".") and not any(k in o.name for k in (proxy, "low-poly", "eyebrow", "eyelash")):
            d = o.modifiers.new("PS2", "DECIMATE")
            d.ratio = 0.3 if hair and ("." + hair) in o.name else 0.25
    # Exportar
    for o in bpy.data.objects:
        o.select_set(False)
    parts = [o for o in bpy.data.objects if o.name.startswith(name + ".") and o.visible_get()]
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 30
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True,
                             object_types={'ARMATURE', 'MESH'}, use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                             path_mode='COPY', embed_textures=False, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', armature_nodetype='NULL')
    info = {"materials": {}}
    for o in parts:
        if o.type != 'MESH':
            continue
        for mat in o.data.materials:
            info["materials"][mat.name] = {"tex": diffuse_of(mat),
                                           "alpha": any(k in o.name for k in ("eyebrow", "eyelash", "." + (hair or "~")))}
    with open(os.path.join(OUT, name + ".json"), "w") as f:
        json.dump(info, f, indent=1)
    rig.location.x = (len([o for o in bpy.data.objects if o.type == 'ARMATURE']) - 1) * 1.0


# Edad: 0.5 = unos 25 anos, 0.7 = unos 50, 0.9 = unos 80. Raza: cuanto de cada rasgo (suma 1).
PERSONAS = [
    ("Vendedor", {"gender": 1.0, "age": 0.68, "muscle": 0.45, "weight": 0.55, "height": 0.45, "proportions": 0.55,
                  "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.05, "asian": 0.8, "caucasian": 0.15}},
     dict(skin="middleage_asian_male", hair="short02", clothes=["namuhekam_male_polo_shirt", "toigo_wool_pants", "shoes01"],
          eyes="brown", proxy="male1591", spread=0.2)),
    ("Senora", {"gender": 0.0, "age": 0.92, "muscle": 0.35, "weight": 0.62, "height": 0.3, "proportions": 0.4,
                "cupsize": 0.45, "firmness": 0.3, "race": {"african": 0.0, "asian": 0.95, "caucasian": 0.05}},
     dict(skin="old_asian_female", hair="bob02", clothes=["female_elegantsuit01", "shoes02"], eyes="brown",
          brows="eyebrow010", lashes="eyelashes02", proxy="female1605", spread=0.26)),
    ("Chica", {"gender": 0.0, "age": 0.44, "muscle": 0.4, "weight": 0.42, "height": 0.5, "proportions": 0.6,
               "cupsize": 0.45, "firmness": 0.6, "race": {"african": 0.0, "asian": 0.5, "caucasian": 0.5}},
     dict(skin="young_asian_female", hair="ponytail01", clothes=["toigo_basic_tucked_t-shirt", "toigo_wool_pants", "shoes03"],
          eyes="brownlight", brows="eyebrow011", lashes="eyelashes02", proxy="female1605", spread=0.22)),
    ("Muchacho", {"gender": 1.0, "age": 0.42, "muscle": 0.55, "weight": 0.45, "height": 0.55, "proportions": 0.5,
                  "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.0, "asian": 1.0, "caucasian": 0.0}},
     dict(skin="young_asian_male", hair="short04", clothes=["elvs_crude_t-shirt_male", "cortu_cargo_pants", "shoes01"],
          eyes="brown", brows="eyebrow002", proxy="male1591", spread=0.2)),
    ("Senor", {"gender": 1.0, "age": 0.9, "muscle": 0.35, "weight": 0.5, "height": 0.5, "proportions": 0.45,
               "cupsize": 0.5, "firmness": 0.4, "race": {"african": 0.05, "asian": 0.35, "caucasian": 0.6}},
     dict(skin="onlytheghosts_old_eurasian_male", hair="short03", clothes=["male_casualsuit05", "fedora01", "shoes04"],
          eyes="grey", brows="eyebrow005", proxy="male1591", spread=0.2)),
    # Paso 53 (segunda tanda): chicos y mas adultos
    ("Nene", {"gender": 1.0, "age": 0.17, "muscle": 0.45, "weight": 0.45, "height": 0.5, "proportions": 0.5,
              "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.0, "asian": 0.9, "caucasian": 0.1}},
     dict(skin="young_asian_male", hair="short04", clothes=["toigo_basic_tucked_t-shirt", "cortu_cargo_pants", "shoes01"],
          eyes="brown", brows="eyebrow002", proxy="male1591", spread=0.2)),
    ("Nena", {"gender": 0.0, "age": 0.15, "muscle": 0.4, "weight": 0.45, "height": 0.5, "proportions": 0.5,
              "cupsize": 0.3, "firmness": 0.5, "race": {"african": 0.0, "asian": 0.7, "caucasian": 0.3}},
     dict(skin="young_asian_female", hair="braid01", clothes=["toigo_camisole_top", "toigo_harem_pants", "shoes03"],
          eyes="brownlight", brows="eyebrow011", lashes="eyelashes02", proxy="female1605", spread=0.22)),
    ("MujerMedia", {"gender": 0.0, "age": 0.66, "muscle": 0.4, "weight": 0.55, "height": 0.4, "proportions": 0.5,
                    "cupsize": 0.5, "firmness": 0.45, "race": {"african": 0.0, "asian": 0.85, "caucasian": 0.15}},
     dict(skin="middleage_asian_female", hair="bob01", clothes=["toigo_basic_tucked_t-shirt", "toigo_harem_pants", "shoes05"],
          eyes="brown", brows="eyebrow012", lashes="eyelashes02", proxy="female1605", spread=0.24)),
    ("MujerJoven", {"gender": 0.0, "age": 0.48, "muscle": 0.42, "weight": 0.45, "height": 0.45, "proportions": 0.6,
                    "cupsize": 0.5, "firmness": 0.6, "race": {"african": 0.0, "asian": 0.9, "caucasian": 0.1}},
     dict(skin="young_asian_female", hair="long01", clothes=["female_casualsuit02", "shoes03"],
          eyes="brown", brows="eyebrow010", lashes="eyelashes02", proxy="female1605", spread=0.22)),
    ("HombreMedio", {"gender": 1.0, "age": 0.62, "muscle": 0.5, "weight": 0.6, "height": 0.55, "proportions": 0.5,
                     "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.05, "asian": 0.55, "caucasian": 0.4}},
     dict(skin="middleage_caucasian_male", hair="short01", clothes=["male_casualsuit03", "shoes02"],
          eyes="brownlight", brows="eyebrow004", proxy="male1591", spread=0.22)),
    ("Joven", {"gender": 1.0, "age": 0.47, "muscle": 0.5, "weight": 0.42, "height": 0.6, "proportions": 0.55,
               "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.0, "asian": 0.75, "caucasian": 0.25}},
     dict(skin="young_asian_male", hair="short02", clothes=["male_casualsuit01", "shoes03"],
          eyes="brown", brows="eyebrow003", proxy="male1591", spread=0.2)),
    ("Trabajador", {"gender": 1.0, "age": 0.6, "muscle": 0.65, "weight": 0.55, "height": 0.5, "proportions": 0.5,
                    "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.0, "asian": 0.95, "caucasian": 0.05}},
     dict(skin="middleage_asian_male", hair="short03", clothes=["male_worksuit01", "shoes04"],
          eyes="brown", brows="eyebrow006", proxy="male1591", spread=0.22)),
]

if __name__ == "__main__":
    for nombre, macro, kw in PERSONAS:
        build_person(nombre, macro, **kw)
        print("listo:", nombre)
