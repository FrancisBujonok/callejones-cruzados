# Paso 69: modelos con TEXTURA HORNEADA (estilo nuevo, a prueba).
#
# Hasta ahora los modelos de Blender llegaban a Unity con un color plano por material (Unity les
# ponia el "Hormigon" teñido). Aca cada modelo sale con su propia textura de 256 px hecha en
# Blender: el color de cada pieza + mugre en los rincones (oclusion ambiental) + desgaste en los
# bordes + chorreaduras + calcomanias (el panel, la etiqueta). Todo eso se "hornea" con Cycles en
# una imagen (Horneado_<Modelo>.png) y el modelo se exporta con un solo material que la usa.
# Es como trabajaban los juegos de PS2 que imitaban foto (Silent Hill 2/3) y los juegos de terror
# "PS1" de hoy (Puppet Combo): poca geometria, bordes biselados y la luz sucia pintada en la textura.
#
# Uso, desde Blender (Text Editor, o la consola de Python):
#   exec(open(r"<proyecto>/Assets/_Project/Herramientas/modelos_horneados.py").read(), {"ONLY": ["Lavarropas"]})
# Sin ONLY hace todos. Necesita las calcomanias de Textures/Edificio/Calcos (texturas_lavanderia.py).
#
# Ejes: X adelante, Z arriba. En Unity el frente mira a -X (AtmosphereBuilder.Prop).
# Materiales que salen en el FBX:
# - "Horneado_<Modelo>": la textura horneada (Unity la busca por nombre en Textures/Edificio).
# - "Luz...": brilla en Unity (tubos, farola). No se hornea.
# - Los hijos "Vidrio" (ojo del lavarropas/secadora) usan "Horneado_TamborVacio": una textura
#   pintada aparte (texturas_lavanderia.py); Unity la gira para que el tambor de vueltas.
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

PROJ = r"C:\Users\franc\Documents\Callejones\Callejones-Cruzados\Assets\_Project"
MESH = os.path.join(PROJ, "Meshes", "Edificio")
TEX = os.path.join(PROJ, "Textures", "Edificio")
CALC = os.path.join(TEX, "Calcos")
ONLY = globals().get("ONLY")
SIZE = 256

sc = bpy.data.scenes.get("CC_Horneado") or bpy.data.scenes.new("CC_Horneado")
bpy.context.window.scene = sc
sc.render.engine = "CYCLES"
sc.cycles.samples = 48
sc.cycles.device = "CPU"
sc.render.bake.margin = 4
sc.render.bake.use_clear = True


def wanted(name): return ONLY is None or name in ONLY


def clear_scene():
    for o in list(sc.collection.objects):
        bpy.data.objects.remove(o, do_unlink=True)


# ================================================================== materiales procedurales

def _n(nt, kind, x, y, **kw):
    n = nt.nodes.new(kind); n.location = (x, y)
    for k, v in kw.items(): setattr(n, k, v)
    return n

def _math(nt, op, *args, clamp=False):
    """Nodo de matematica. args = las entradas y, al final, la posicion x, y en el editor."""
    *ins, x, y = args
    m = _n(nt, "ShaderNodeMath", x, y, operation=op, use_clamp=clamp)
    for i, v in enumerate(ins):
        if v is None: continue
        if isinstance(v, (int, float)): m.inputs[i].default_value = v
        else: nt.links.new(v, m.inputs[i])
    return m.outputs[0]

def _mix(nt, fac, a, b, x=0, y=0, blend="MIX"):
    m = _n(nt, "ShaderNodeMix", x, y, data_type="RGBA", blend_type=blend)
    for sock, v in ((m.inputs[0], fac), (m.inputs[6], a), (m.inputs[7], b)):
        if isinstance(v, (int, float)): sock.default_value = v
        elif isinstance(v, tuple): sock.default_value = (*v, 1) if len(v) == 3 else v
        else: nt.links.new(v, sock)
    return m.outputs[2]


def pmat(name, rgb, dirt=0.45, streak=0.25, wear=0.25, var=0.10, ao=0.6, decals=(), dirt_rgb=(0.22, 0.19, 0.14)):
    """Material de Cycles que se hornea: color + variacion + mugre en rincones + chorreaduras +
    desgaste en bordes + calcomanias + sombra de oclusion. 'decals': lista de dicts:
    {"img": archivo, "axis": "X" (frente plano) o "CYL" (envuelve un cilindro), "y0" (borde izquierdo
    visto de frente: el de Y mas chica), "z0" (borde de abajo), "w", "h", "xmin"}.
    """
    lin = lambda c: tuple(v ** 2.2 for v in c)       # los colores se escriben como en una foto (sRGB)
    rgb, dirt_rgb = lin(rgb), lin(dirt_rgb)
    m = bpy.data.materials.get(name)
    if m: bpy.data.materials.remove(m)
    m = bpy.data.materials.new(name)
    try: m.use_nodes = True
    except Exception: pass
    nt = m.node_tree
    nt.nodes.clear()
    out = _n(nt, "ShaderNodeOutputMaterial", 1400, 0)
    bsdf = _n(nt, "ShaderNodeBsdfPrincipled", 1150, 0)
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    tc = _n(nt, "ShaderNodeTexCoord", -1400, 0)
    obj = tc.outputs["Object"]

    # variacion fina del color
    n_fine = _n(nt, "ShaderNodeTexNoise", -1100, 300); n_fine.inputs["Scale"].default_value = 40; n_fine.inputs["Detail"].default_value = 3
    nt.links.new(obj, n_fine.inputs["Vector"])
    vfac = _math(nt, "MULTIPLY_ADD", n_fine.outputs["Fac"], var, 1 - var / 2, -900, 300)
    base = _mix(nt, 1.0, rgb, vfac, -700, 300, blend="MULTIPLY")
    # gris para multiplicar: el Mix MULTIPLY con un float conectado a color usa el float como gris

    # mugre grande (manchas) + rincones (oclusion)
    n_big = _n(nt, "ShaderNodeTexNoise", -1100, 0); n_big.inputs["Scale"].default_value = 3.5; n_big.inputs["Detail"].default_value = 6
    nt.links.new(obj, n_big.inputs["Vector"])
    blot = _math(nt, "SUBTRACT", n_big.outputs["Fac"], 0.42, -900, 0)
    blot = _math(nt, "MULTIPLY", blot, 2.5, -750, 0, clamp=True)
    aon = _n(nt, "ShaderNodeAmbientOcclusion", -1100, -300, samples=16)
    aon.inputs["Distance"].default_value = 0.2
    cav = _math(nt, "SUBTRACT", 1.0, aon.outputs["AO"], -900, -300)
    cav = _math(nt, "MULTIPLY", cav, 2.2, -750, -300, clamp=True)
    # chorreaduras: ruido estirado en Z
    mp = _n(nt, "ShaderNodeMapping", -1250, -600); mp.inputs["Scale"].default_value = (18, 18, 1.2)
    nt.links.new(obj, mp.inputs["Vector"])
    n_st = _n(nt, "ShaderNodeTexNoise", -1100, -600); n_st.inputs["Scale"].default_value = 3; n_st.inputs["Detail"].default_value = 2
    nt.links.new(mp.outputs[0], n_st.inputs["Vector"])
    st = _math(nt, "SUBTRACT", n_st.outputs["Fac"], 0.5, -900, -600)
    st = _math(nt, "MULTIPLY", st, 4.0, -750, -600, clamp=True)
    d1 = _math(nt, "MULTIPLY", blot, dirt * 0.8, -600, 0)
    d2 = _math(nt, "MULTIPLY", cav, dirt * 1.2, -600, -300)
    d3 = _math(nt, "MULTIPLY", st, streak, -600, -600)
    # abajo, donde se patea y salpica: sucio que sube desde el piso (los primeros 30 cm)
    zsep = _n(nt, "ShaderNodeSeparateXYZ", -1250, -750); nt.links.new(obj, zsep.inputs[0])
    low = _math(nt, "MULTIPLY_ADD", zsep.outputs[2], -1 / 0.3, 1.0, -900, -750, clamp=True)
    d4 = _math(nt, "MULTIPLY", low, dirt * 0.7, -600, -750)
    dsum = _math(nt, "ADD", _math(nt, "ADD", d1, d2, -450, -150), _math(nt, "ADD", d3, d4, -450, -650), -300, -300, clamp=True)
    dcol = tuple(c * 0.35 + d * 0.65 for c, d in zip(rgb, dirt_rgb))
    col = _mix(nt, dsum, base, dcol, -150, 200)

    # desgaste: bordes salientes un poco mas claros (oclusion "de adentro" con radio chico)
    aoi = _n(nt, "ShaderNodeAmbientOcclusion", -1100, -900, samples=8, inside=True)
    aoi.inputs["Distance"].default_value = 0.015
    edge = _math(nt, "SUBTRACT", 1.0, aoi.outputs["AO"], -900, -900)
    edge = _math(nt, "MULTIPLY", edge, 2.5 * wear, -750, -900, clamp=True)
    light = tuple(min(1, c * 1.3 + 0.04) for c in rgb)
    col = _mix(nt, edge, col, light, 0, 100)

    # calcomanias
    geo = _n(nt, "ShaderNodeNewGeometry", -1400, -1200)
    sep = _n(nt, "ShaderNodeSeparateXYZ", -1250, -1200); nt.links.new(obj, sep.inputs[0])
    nsep = _n(nt, "ShaderNodeSeparateXYZ", -1250, -1400); nt.links.new(geo.outputs["Normal"], nsep.inputs[0])
    for k, dc in enumerate(decals):
        y = -1200 - k * 250
        img = bpy.data.images.load(os.path.join(CALC, dc["img"]), check_existing=True)
        tex = _n(nt, "ShaderNodeTexImage", 0, y, image=img, interpolation="Closest", extension="CLIP")
        if dc.get("axis", "X") == "X":
            u = _math(nt, "MULTIPLY_ADD", sep.outputs[1], 1.0 / dc["w"], -dc["y0"] / dc["w"], -700, y)
            front = _math(nt, "GREATER_THAN", nsep.outputs[0], 0.7, -500, y - 80)
            if "xmin" in dc:
                front = _math(nt, "MULTIPLY", front, _math(nt, "GREATER_THAN", sep.outputs[0], dc["xmin"], -500, y - 160), -350, y - 80)
        else:
            ang = _math(nt, "ARCTAN2", sep.outputs[1], sep.outputs[0], -850, y)
            u = _math(nt, "MULTIPLY_ADD", ang, 1 / (2 * math.pi), 0.5, -700, y)
            front = _math(nt, "LESS_THAN", _math(nt, "ABSOLUTE", nsep.outputs[2], None, -600, y - 80), 0.5, -500, y - 80)
        v = _math(nt, "MULTIPLY_ADD", sep.outputs[2], 1.0 / dc["h"], -dc["z0"] / dc["h"], -700, y - 60)
        cxyz = _n(nt, "ShaderNodeCombineXYZ", -300, y); nt.links.new(u, cxyz.inputs[0]); nt.links.new(v, cxyz.inputs[1])
        nt.links.new(cxyz.outputs[0], tex.inputs["Vector"])
        fac = _math(nt, "MULTIPLY", tex.outputs["Alpha"], front, 200, y)
        col = _mix(nt, fac, col, tex.outputs["Color"], 400, y + 100)

    # sombra pintada (oclusion): lo que en la PS2 hacia el horneado de luz
    aosh = _math(nt, "MULTIPLY_ADD", aon.outputs["AO"], ao, 1 - ao, 600, -300)
    col = _mix(nt, 1.0, col, aosh, 800, 0, blend="MULTIPLY")
    nt.links.new(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.7
    m.diffuse_color = (*rgb, 1)
    return m


def glow(name, rgb):
    """Material que en Unity brilla (empieza con 'Luz'). Simple: no se hornea."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    try: m.use_nodes = True
    except Exception: pass
    m.diffuse_color = (*rgb, 1)
    b = m.node_tree.nodes.get("Principled BSDF")
    if b: b.inputs["Base Color"].default_value = (*rgb, 1)
    return m


def flat(name, rgb):
    """Material de un hijo que ya tiene textura propia (el vidrio del tambor)."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    return m


# ================================================================== armado de mallas

class Part:
    """Una malla que se arma de a piezas y se guarda con sus materiales."""
    def __init__(self): self.bm = bmesh.new(); self.mats = []

    def tag(self, faces, m):
        if m not in self.mats: self.mats.append(m)
        for f in faces: f.material_index = self.mats.index(m)

    def _faces(self, verts): return {f for v in verts for f in v.link_faces}

    def box(self, c, s, m, rot=None):
        res = bmesh.ops.create_cube(self.bm, size=1)
        M = Matrix.Translation(Vector(c)) @ (rot or Matrix.Identity(4)) @ Matrix.Diagonal((*s, 1))
        bmesh.ops.transform(self.bm, matrix=M, verts=res["verts"])
        self.tag(self._faces(res["verts"]), m)

    def box2(self, lo, hi, m, rot=None):
        lo, hi = Vector(lo), Vector(hi)
        self.box((lo + hi) / 2, hi - lo, m, rot)

    def tube(self, a, b, r, m, seg=8, caps=True):
        a, b = Vector(a), Vector(b); d = b - a
        res = bmesh.ops.create_cone(self.bm, cap_ends=caps, segments=seg, radius1=r, radius2=r, depth=d.length)
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation((a + b) / 2) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4(), verts=res["verts"])
        self.tag(self._faces(res["verts"]), m)

    def ring_x(self, c, r_out, r_in, depth, m, seg=8, rot=0.0):
        """Aro de frente (mirando a +X): el marco octogonal del ojo del lavarropas."""
        c = Vector(c)
        def circ(r, x):
            return [self.bm.verts.new(c + Vector((x, r * math.cos(rot + 2 * math.pi * i / seg), r * math.sin(rot + 2 * math.pi * i / seg)))) for i in range(seg)]
        of, inf, ob, inb = circ(r_out, depth / 2), circ(r_in, depth / 2), circ(r_out, -depth / 2), circ(r_in, -depth / 2)
        fs = []
        for i in range(seg):
            j = (i + 1) % seg
            fs.append(self.bm.faces.new([of[i], of[j], inf[j], inf[i]]))     # frente
            fs.append(self.bm.faces.new([ob[i], of[i], of[j], ob[j]][::-1]))  # canto de afuera
            fs.append(self.bm.faces.new([inb[i], inf[i], inf[j], inb[j]]))    # canto de adentro
            fs.append(self.bm.faces.new([ob[j], ob[i], inb[i], inb[j]]))      # atras
        self.tag(fs, m)

    def disc_x(self, c, r, depth, m, seg=16):
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=depth)
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(Vector(c)) @ Matrix.Rotation(math.pi / 2, 4, "Y"), verts=res["verts"])
        self.tag(self._faces(res["verts"]), m)

    def cyl(self, c, r, h, m, seg=12):
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=h)
        bmesh.ops.translate(self.bm, vec=Vector(c) + Vector((0, 0, h / 2)), verts=res["verts"])
        self.tag(self._faces(res["verts"]), m)

    def build(self, name, parent=None):
        me = bpy.data.meshes.new(name)
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0001)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(me); self.bm.free()
        for m in self.mats: me.materials.append(m)
        ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob)
        if parent: ob.parent = parent
        return ob


def select_only(ob):
    for o in sc.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob


def bevel(ob, width=0.006, angle=40):
    """Bordes biselados: la luz los marca y la oclusion los ensucia (lo que hace que se vea 'PS2')."""
    md = ob.modifiers.new("Bisel", "BEVEL"); md.width = width; md.segments = 1
    md.limit_method = "ANGLE"; md.angle_limit = math.radians(angle); md.harden_normals = False
    select_only(ob)
    with bpy.context.temp_override(object=ob, active_object=ob):
        bpy.ops.object.modifier_apply(modifier=md.name)


def bake(ob, name, size=SIZE, align=False):
    """Hornea el color de todas las piezas (menos 'Luz...') en Horneado_<name>.png y cambia sus
    materiales por uno solo que la usa. Paso 73: 'align' endereza las islas (las tiras largas
    torcidas en la textura se veian escalonadas, con el color del vecino en el borde)."""
    select_only(ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    if align:   # cada cara en su rectangulo derecho (Lightmap Pack): sin escalones en los bordes
        bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_PACK_IN_ONE=True, PREF_BOX_DIV=12, PREF_MARGIN_DIV=0.3)
    else:
        bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.03, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    tex_name = "Horneado_" + name
    img = bpy.data.images.get(tex_name)
    if img: bpy.data.images.remove(img)
    img = bpy.data.images.new(tex_name, size, size, alpha=False)
    for m in ob.data.materials:
        nt = m.node_tree
        node = nt.nodes.get("BakeTarget") or nt.nodes.new("ShaderNodeTexImage")
        node.name = "BakeTarget"; node.image = img
        nt.nodes.active = node
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, margin=4, use_clear=True)
    img.filepath_raw = os.path.join(TEX, tex_name + ".png"); img.file_format = "PNG"; img.save()
    baked = bpy.data.materials.get(tex_name) or bpy.data.materials.new(tex_name)
    try: baked.use_nodes = True
    except Exception: pass
    bnodes = baked.node_tree.nodes
    t = bnodes.get("Imagen") or bnodes.new("ShaderNodeTexImage"); t.name = "Imagen"; t.image = img; t.interpolation = "Closest"
    p = bnodes.get("Principled BSDF")
    if p: baked.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
    for i, m in enumerate(ob.data.materials):
        if not m.name.startswith(("Luz", "Cristal")): ob.data.materials[i] = baked   # Paso 75: "Cristal..." = vidrio transparente en Unity
    print("horneado:", tex_name)


def export(ob):
    for o in sc.objects: o.select_set(False)
    for o in [ob] + list(ob.children_recursive): o.select_set(True)
    bpy.context.view_layer.objects.active = ob
    os.makedirs(MESH, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(MESH, ob.name + ".fbx"), use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")
    print("exportado:", ob.name)


def glass_child(parent, name, c, r, mat, seg=16):
    """El vidrio del ojo: un disco aparte con UV plana (0..1), para que Unity lo haga girar."""
    p = Part(); p.disc_x(c, r, 0.006, mat, seg)
    ob = p.build(name, parent)
    me = ob.data; uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (0.5 + (v.y - c[1]) / (2 * r), 0.5 + (v.z - c[2]) / (2 * r))
    return ob


# ================================================================== los modelos

def lavarropas():
    """Lavarropas de carga frontal de lavanderia: esmalte blanco gastado, panel arriba con
    visor y ranura de monedas, ojo octogonal de metal (como en la foto de referencia)."""
    W, Dp, H = 0.68, 0.72, 1.10
    X = Dp / 2                                         # frente
    esm = pmat("Esmalte", (0.80, 0.79, 0.74), dirt=0.5, streak=0.35, wear=0.3)
    pan = pmat("PanelLav", (0.24, 0.25, 0.26), dirt=0.3, decals=[{"img": "Calco_Panel.png", "y0": -0.31, "z0": 0.915, "w": 0.62, "h": 0.155, "xmin": X - 0.02}])
    mar = pmat("MarcoOjo", (0.62, 0.64, 0.64), dirt=0.35, wear=0.5)
    gom = pmat("Goma", (0.05, 0.05, 0.05), dirt=0.1, wear=0.2)
    zoc = pmat("ZocaloLav", (0.20, 0.20, 0.21), dirt=0.6)
    p = Part()
    p.box2((-X, -W / 2, 0.08), (X, W / 2, 0.90), esm)                  # cuerpo
    p.box2((-X, -W / 2, 0.90), (X - 0.04, W / 2, H), esm)              # tapa de arriba (un poco atras)
    p.box2((X - 0.06, -W / 2 + 0.02, 0.915), (X + 0.005, W / 2 - 0.02, 1.07), pan)  # panel
    p.box2((-X + 0.02, -W / 2 + 0.03, 0.0), (X - 0.02, W / 2 - 0.03, 0.08), zoc)  # zocalo
    for y in (-W / 2 + 0.07, W / 2 - 0.07):                            # patas
        p.box2((X - 0.08, y - 0.03, -0.0), (X - 0.02, y + 0.03, 0.02), gom)
    p.box2((X, -W / 2 + 0.06, 0.12), (X + 0.008, W / 2 - 0.06, 0.16), zoc)  # rejilla de abajo
    cz = 0.52
    p.ring_x((X + 0.03, 0, cz), 0.27, 0.195, 0.05, mar, seg=8, rot=math.pi / 8)   # marco octogonal
    p.ring_x((X + 0.012, 0, cz), 0.20, 0.17, 0.03, gom, seg=16)                    # burlete
    p.box2((X + 0.05, 0.20, cz - 0.07), (X + 0.075, 0.235, cz + 0.07), mar)          # manija
    ob = p.build("Lavarropas")
    bevel(ob, 0.008)
    bake(ob, "Lavarropas")
    glass_child(ob, "Vidrio", (X + 0.008, 0, cz), 0.172, flat("Horneado_TamborVacio", (0.1, 0.1, 0.1)))
    return ob


def secadora():
    """Secadora de lavanderia (van de a dos, una arriba de la otra): ojo grande redondo."""
    W, Dp, H = 0.76, 0.72, 0.95
    X = Dp / 2
    esm = pmat("EsmalteSec", (0.78, 0.78, 0.75), dirt=0.5, streak=0.3, wear=0.3)
    pan = pmat("PanelSec", (0.24, 0.25, 0.26), dirt=0.3, decals=[{"img": "Calco_PanelSecadora.png", "y0": -0.33, "z0": 0.80, "w": 0.66, "h": 0.124, "xmin": X - 0.02}])
    mar = pmat("MarcoSec", (0.66, 0.67, 0.68), dirt=0.3, wear=0.5)
    gom = pmat("GomaSec", (0.05, 0.05, 0.05), dirt=0.1)
    p = Part()
    p.box2((-X, -W / 2, 0.0), (X, W / 2, H), esm)
    p.box2((X - 0.04, -W / 2 + 0.02, 0.795), (X + 0.005, W / 2 - 0.02, 0.93), pan)
    cz = 0.40
    p.ring_x((X + 0.02, 0, cz), 0.33, 0.27, 0.035, mar, seg=20)
    p.ring_x((X + 0.008, 0, cz), 0.275, 0.25, 0.02, gom, seg=20)
    p.box2((X, -0.22, 0.04), (X + 0.01, 0.22, 0.07), gom)               # ranura del filtro
    ob = p.build("Secadora")
    bevel(ob, 0.008)
    bake(ob, "Secadora")
    glass_child(ob, "Vidrio", (X + 0.006, 0, cz), 0.252, flat("Horneado_TamborVacio", (0.1, 0.1, 0.1)), seg=20)
    return ob


def sillas():
    """Fila de cuatro sillas de plastico sobre una viga (las de la foto de referencia)."""
    pla = pmat("PlasticoSilla", (0.80, 0.80, 0.76), dirt=0.45, streak=0.1, wear=0.2)
    met = pmat("MetalSilla", (0.18, 0.18, 0.19), dirt=0.3, wear=0.6)
    p = Part()
    L = 2.2
    p.box2((-0.03, -L / 2, 0.30), (0.03, L / 2, 0.36), met)               # viga
    for y in (-L / 2 + 0.12, L / 2 - 0.12):                              # patas en T
        p.box2((-0.02, y - 0.02, 0.0), (0.02, y + 0.02, 0.32), met)
        p.box2((-0.28, y - 0.03, 0.0), (0.28, y + 0.03, 0.03), met)
    for k in range(4):
        y = -L / 2 + 0.275 + k * 0.55
        p.box2((-0.02, y - 0.04, 0.36), (0.02, y + 0.04, 0.40), met)       # soporte
        tilt = Matrix.Rotation(math.radians(-4), 4, "Y")
        p.box((0.0, y, 0.42), (0.44, 0.44, 0.035), pla, tilt)             # asiento
        p.box((0.04, y, 0.445), (0.40, 0.40, 0.03), pla, tilt)            # borde levantado
        back = Matrix.Rotation(math.radians(-12), 4, "Y")
        p.box((-0.24, y, 0.66), (0.035, 0.44, 0.42), pla, back)           # respaldo
    ob = p.build("SillasFila")
    bevel(ob, 0.012, 30)
    bake(ob, "SillasFila")
    return ob


def mesa():
    """Mesa para doblar ropa: mueble bajo con puertitas y tapa de formica gastada."""
    form = pmat("Formica", (0.70, 0.68, 0.62), dirt=0.35, streak=0.05, wear=0.5)
    mue = pmat("MuebleMesa", (0.55, 0.52, 0.46), dirt=0.5, streak=0.2)
    met = pmat("ManijaMesa", (0.5, 0.5, 0.5), dirt=0.2, wear=0.5)
    p = Part()
    p.box2((-0.30, -0.80, 0.86), (0.30, 0.80, 0.90), form)
    p.box2((-0.27, -0.77, 0.06), (0.27, 0.77, 0.86), mue)
    p.box2((-0.25, -0.75, 0.0), (0.25, 0.75, 0.06), pmat("ZocaloMesa", (0.15, 0.15, 0.15), dirt=0.5))
    for y in (-0.38, 0.38):
        p.box2((0.27, y - 0.36, 0.1), (0.285, y + 0.36, 0.82), mue)        # puertitas
        p.box2((0.285, y - 0.05 if y < 0 else y + 0.03, 0.62), (0.30, y - 0.03 if y < 0 else y + 0.05, 0.76), met)
    ob = p.build("MesaDoblar")
    bevel(ob, 0.006)
    bake(ob, "MesaDoblar")
    return ob


def lata():
    """Lata de cafe frio, abandonada (como la de la foto)."""
    alu = pmat("AluminioLata", (0.70, 0.71, 0.72), dirt=0.2, wear=0.5)
    eti = pmat("EtiquetaLata", (0.6, 0.1, 0.1), dirt=0.25, wear=0.4, decals=[{"img": "Calco_Lata.png", "axis": "CYL", "z0": 0.012, "h": 0.10}])
    p = Part()
    p.cyl((0, 0, 0.0), 0.031, 0.012, alu, 14)
    p.cyl((0, 0, 0.012), 0.033, 0.10, eti, 14)
    p.cyl((0, 0, 0.112), 0.031, 0.01, alu, 14)
    ob = p.build("Lata")
    bake(ob, "Lata", 128)
    return ob


def tubo():
    """Artefacto de tubos fluorescentes de techo (el origen esta arriba: va pegado al techo)."""
    caja = pmat("CajaTubo", (0.78, 0.78, 0.75), dirt=0.45, streak=0.1)
    luz = glow("LuzTubo", (0.92, 1.0, 0.95))
    p = Part()
    p.box2((-0.16, -0.62, -0.07), (0.16, 0.62, 0.0), caja)
    for y in (-0.6, 0.6):
        p.box2((-0.05, y - 0.02, -0.11), (0.05, y + 0.02, -0.07), caja)    # sockets
    for x in (-0.06, 0.06):
        p.tube((x, -0.58, -0.095), (x, 0.58, -0.095), 0.016, luz, seg=6)
    ob = p.build("TuboTecho")
    bake(ob, "TuboTecho", 128)
    return ob


def expendedora():
    """Expendedora de jabon en polvo: cajita de metal con vidrio, la venden en cada lavanderia."""
    W, Dp, H = 0.56, 0.42, 1.55
    X = Dp / 2
    chapa = pmat("ChapaJabon", (0.78, 0.80, 0.80), dirt=0.45, streak=0.4, wear=0.4,
                 decals=[{"img": "Calco_Jabon.png", "y0": -0.25, "z0": 0.55, "w": 0.50, "h": 0.75, "xmin": X - 0.01}])
    oscuro = pmat("BandejaJabon", (0.12, 0.12, 0.13), dirt=0.3)
    p = Part()
    p.box2((-X, -W / 2, 0.0), (X, W / 2, H), chapa)
    p.box2((X, -0.15, 0.25), (X + 0.06, 0.15, 0.38), oscuro)              # bandeja de salida
    p.box2((-X - 0.01, -W / 2 - 0.01, H), (X + 0.02, W / 2 + 0.01, H + 0.04), oscuro)
    ob = p.build("ExpendedoraJabon")
    bevel(ob, 0.008)
    bake(ob, "ExpendedoraJabon")
    return ob


def parada():
    """Parada de colectivo con nieve en el techo (segunda foto de referencia): postes de metal
    verde, vidrios esmerilados, banco de madera y el cartel de las lineas."""
    met = pmat("MetalParada", (0.20, 0.27, 0.24), dirt=0.5, streak=0.5, wear=0.5)
    vid = pmat("VidrioParada", (0.55, 0.60, 0.62), dirt=0.6, streak=0.6, wear=0.1)
    nie = pmat("NieveParada", (0.85, 0.87, 0.91), dirt=0.05, streak=0.0, wear=0.0, ao=0.3)
    mad = pmat("BancoParada", (0.40, 0.28, 0.18), dirt=0.5, wear=0.5)
    car = pmat("CartelParada", (0.9, 0.9, 0.88), dirt=0.3, decals=[{"img": "Calco_Parada.png", "y0": -1.0, "z0": 1.35, "w": 0.5, "h": 0.5, "xmin": 0.64}])
    p = Part()
    L, Dp, H = 2.6, 1.3, 2.35
    for x in (-Dp / 2 + 0.05, Dp / 2 - 0.05):
        for y in (-L / 2 + 0.05, L / 2 - 0.05):
            p.box2((x - 0.04, y - 0.04, 0), (x + 0.04, y + 0.04, H), met)
    p.box2((-Dp / 2 - 0.1, -L / 2 - 0.1, H), (Dp / 2 + 0.15, L / 2 + 0.1, H + 0.1), met)   # techo
    p.box2((-Dp / 2 - 0.08, -L / 2 - 0.08, H + 0.1), (Dp / 2 + 0.13, L / 2 + 0.08, H + 0.2), nie)  # nieve
    p.box2((-Dp / 2 + 0.03, -L / 2 + 0.1, 0.3), (-Dp / 2 + 0.06, L / 2 - 0.1, 2.1), vid)      # vidrio de atras
    for y in (-L / 2 + 0.03, L / 2 - 0.06):
        p.box2((-Dp / 2 + 0.1, y, 0.3), (Dp / 2 - 0.25, y + 0.03, 2.1), vid)                   # vidrios del costado
    p.box2((-Dp / 2 + 0.12, -L / 2 + 0.2, 0.44), (-Dp / 2 + 0.5, L / 2 - 0.2, 0.48), mad)      # banco
    for y in (-0.9, 0.0, 0.9):
        p.box2((-Dp / 2 + 0.2, y - 0.03, 0), (-Dp / 2 + 0.26, y + 0.03, 0.44), met)
    p.box2((Dp / 2 - 0.02, -L / 2 + 0.25, 1.3), (Dp / 2 + 0.02, -L / 2 + 0.85, 1.9), car)     # cartel en el poste
    ob = p.build("ParadaColectivo")
    bevel(ob, 0.01, 35)
    bake(ob, "ParadaColectivo")
    return ob


def farola():
    """Farola de brazo curvo con la luz amarilla (la de la foto). 6 m."""
    met = pmat("MetalFarola", (0.30, 0.31, 0.31), dirt=0.5, streak=0.6, wear=0.4)
    luz = glow("LuzFarola", (1.0, 0.92, 0.7))
    p = Part()
    p.box2((-0.15, -0.15, 0), (0.15, 0.15, 0.5), met)                      # base
    p.tube((0, 0, 0.5), (0, 0, 5.2), 0.07, met, 8)
    pts = [(0, 0, 5.2), (0.15, 0, 5.6), (0.45, 0, 5.85), (0.95, 0, 5.95), (1.45, 0, 5.92)]
    for a, b in zip(pts, pts[1:]): p.tube(a, b, 0.05, met, 8)
    p.box2((1.25, -0.16, 5.78), (1.85, 0.16, 5.98), met)                    # cabeza
    p.box2((1.30, -0.13, 5.74), (1.80, 0.13, 5.78), luz)                    # la luz (abajo)
    ob = p.build("Farola")
    bevel(ob, 0.01, 35)
    bake(ob, "Farola")
    return ob


def colectivo():
    """Paso 73/75: el colectivo 44, que pasa por la calle nevada y no frena (salvo una vez).
    Uno de esos de ciudad del norte (Ulan Bator, Harbin): crema con la pollera turquesa, barro de
    nieve abajo y nieve en el techo. 10.4 m.

    Paso 75 (version 2): mas low poly (sin bisel, ruedas de 8 lados, cajas grandes) y con mas
    detalles: aire acondicionado en el techo, espejos con brazo, limpiaparabrisas, rejilla, guiños
    y luces de posicion ambar, moldura bajo las ventanas, cartel lateral. Y es HUECO: adentro tiene
    piso, asientos azules de a dos, caños amarillos, pasamanos, tiras de luz en el techo, el
    asiento del chofer vacio con su volante. Los vidrios son "Cristal..." (transparentes en Unity):
    desde afuera se ve el colectivo vacio e iluminado.

    Las dos puertas (lado -Y) son hijos aparte, con el pivote en la bisagra, para que Unity las abra:
    "PuertaDelantera" y "PuertaTrasera". En Unity, con yaw 180, quedan del lado de la parada."""
    L, W = 10.4, 2.5
    X, Y = L / 2, W / 2
    T = 0.10                                                         # espesor de la chapa
    crema = pmat("CremaColectivo", (0.80, 0.78, 0.68), dirt=0.5, streak=0.6, wear=0.35)
    turq = pmat("PolleraColectivo", (0.16, 0.42, 0.45), dirt=0.8, streak=0.5, wear=0.4, dirt_rgb=(0.25, 0.22, 0.18))
    techo = pmat("TechoColectivo", (0.70, 0.70, 0.66), dirt=0.6, streak=0.3)
    nieve = pmat("NieveColectivo", (0.86, 0.88, 0.92), dirt=0.05, streak=0.0, wear=0.0, ao=0.25)
    negro = pmat("NegroColectivo", (0.08, 0.08, 0.08), dirt=0.3, wear=0.4)
    goma = pmat("GomaColectivo", (0.05, 0.05, 0.05), dirt=0.4, wear=0.2)
    puerta = pmat("PuertaColectivo", (0.30, 0.32, 0.33), dirt=0.5, streak=0.3, wear=0.5)
    chapa = pmat("ChapaColectivo", (0.72, 0.73, 0.72), dirt=0.4, wear=0.3)
    amarillo = pmat("CanoColectivo", (0.86, 0.66, 0.10), dirt=0.3, wear=0.5)
    asiento = pmat("AsientoColectivo", (0.22, 0.28, 0.42), dirt=0.4, wear=0.3)
    piso = pmat("PisoColectivo", (0.24, 0.24, 0.23), dirt=0.7, streak=0.1, wear=0.2)
    adentro = pmat("InteriorColectivo", (0.74, 0.74, 0.68), dirt=0.3, streak=0.2)
    vidrio = glow("CristalColectivo", (0.62, 0.78, 0.74))           # no se hornea: en Unity es vidrio transparente
    faro = glow("LuzFaroColectivo", (1.0, 0.95, 0.8))
    roja = glow("LuzRoja", (0.9, 0.1, 0.05))
    ambar = glow("LuzGuinoColectivo", (1.0, 0.55, 0.08))
    luz = glow("LuzTechoColectivo", (0.88, 1.0, 0.92))
    cartel = glow("LuzCartelColectivo", (1.0, 0.6, 0.15))
    p = Part()
    xs = [-4.7, -3.3, -1.9, -0.5, 0.9, 2.3, 3.5]                    # parantes de las ventanas
    doors = [(-0.45, 0.45), (3.65, 4.55)]                            # huecos de las puertas (lado -Y)
    wells = [(-4.02, -2.78), (2.78, 4.02)]                           # huecos de las ruedas

    # ---- los costados: una cascara con huecos (adentro esta vacio)
    for side in (-1, 1):
        yo, yi = (Y - T, Y) if side == 1 else (-Y, -Y + T)
        yg = (Y - 0.03, Y) if side == 1 else (-Y, -Y + 0.03)         # el vidrio, al ras
        cuts = doors if side == -1 else []

        def band(z0, z1, m, holes):
            x = -X
            for d0, d1 in sorted(holes) + [(X, X)]:
                if d0 > x: p.box2((x, yo, z0), (d0, yi, z1), m)
                x = max(x, d1)
        band(0.35, 0.96, turq, cuts + wells)                         # pollera
        band(0.96, 1.05, turq, cuts)
        band(1.05, 1.45, crema, cuts)                                # abajo de las ventanas
        p.box2((-X, yo, 2.55), (X, yi, 2.95), crema)                 # arriba
        for w0, w1 in wells:
            p.box2((w0, yo, 0.9), (w1, yi, 0.96), negro)             # arco de la rueda
        p.box2((-X, yo, 1.45), (xs[0] + 0.06, yi, 2.55), crema)      # punta de atras
        for x in xs[1:-1]:
            p.box2((x - 0.06, yo, 1.45), (x + 0.06, yi, 2.55), crema)
        for a, b in zip(xs, xs[1:]):
            if side == -1 and a == -0.5:                             # la puerta de atras + relleno
                p.box2((0.45, yo, 1.45), (b - 0.06, yi, 2.55), crema)
                continue
            p.box2((a + 0.06, yg[0], 1.45), (b - 0.06, yg[1], 2.55), vidrio)
        if side == 1:
            p.box2((xs[-1] - 0.06, yo, 1.45), (X, yi, 2.55), crema)  # punta de adelante
        else:
            p.box2((xs[-1] - 0.06, yo, 1.45), (3.65, yi, 2.55), crema)
            p.box2((4.55, yo, 1.45), (X, yi, 2.55), crema)
        # moldura de chapa bajo las ventanas (sale 6 cm) y luces de posicion ambar en la pollera
        mo = (Y, Y + 0.06) if side == 1 else (-Y - 0.06, -Y)
        x = -X
        for d0, d1 in sorted(cuts) + [(X, X)]:
            if d0 > x: p.box2((x, mo[0], 1.38), (d0, mo[1], 1.45), chapa)
            x = max(x, d1)
        for lx in (-4.6, -2.2, 1.6, 2.4):
            if any(d0 - 0.1 < lx < d1 + 0.1 for d0, d1 in cuts + wells): continue
            p.box2((lx - 0.06, mo[0], 0.78), (lx + 0.06, mo[1], 0.86), ambar)
    # cartel lateral, arriba de la puerta de adelante (en Unity va el "44" encima)
    p.box2((2.4, -Y - 0.06, 2.62), (3.4, -Y, 2.88), cartel)

    # ---- adelante: parabrisas al ras, cartel de la linea, rejilla, paragolpes, faros, guiños
    p.box2((X - T, -Y, 0.35), (X, Y, 1.3), crema)
    p.box2((X - T, -Y, 2.5), (X, Y, 2.95), crema)
    p.box2((X - 0.03, -Y + T, 1.3), (X, Y - T, 2.5), vidrio)
    p.box2((X, -Y + 0.3, 2.58), (X + 0.05, Y - 0.3, 2.88), negro)   # marco del cartel (el LED lo pone Unity)
    p.box2((X, -0.55, 0.62), (X + 0.05, 0.55, 0.98), negro)          # rejilla
    p.box2((X, -Y - 0.02, 0.28), (X + 0.14, Y + 0.02, 0.52), negro)  # paragolpes
    p.box2((X + 0.14, -0.26, 0.33), (X + 0.17, 0.26, 0.47), chapa)   # patente
    for y in (-0.92, 0.92):
        p.box2((X, y - 0.16, 0.62), (X + 0.06, y + 0.16, 0.84), faro)
        p.box2((X, y + (0.2 if y > 0 else -0.28), 0.64), (X + 0.06, y + (0.28 if y > 0 else -0.2), 0.82), ambar)
    for y0 in (-0.95, 0.05):                                         # limpiaparabrisas (cruzados)
        rot = Matrix.Rotation(math.radians(-35 if y0 < 0 else -40), 4, "X")
        p.box((X + 0.03, y0 + 0.45, 1.62), (0.03, 0.9, 0.04), negro, rot)
    for side in (-1, 1):                                             # espejos con brazo
        a = (X - 0.05, side * (Y - 0.02), 2.35)
        b = (X + 0.28, side * (Y + 0.28), 2.5)
        p.tube(a, b, 0.025, negro, seg=4)
        p.box2((X + 0.24, side * (Y + 0.22) - 0.07, 2.12), (X + 0.33, side * (Y + 0.22) + 0.07, 2.52), negro)

    # ---- atras: luneta, rejilla del motor, luces
    p.box2((-X, -Y, 0.35), (-X + T, Y, 1.6), crema)
    p.box2((-X, -Y, 2.5), (-X + T, Y, 2.95), crema)
    for y0, y1 in ((-Y, -Y + 0.25), (Y - 0.25, Y)):
        p.box2((-X, y0, 1.6), (-X + T, y1, 2.5), crema)
    p.box2((-X, -Y + 0.25, 1.6), (-X + 0.03, Y - 0.25, 2.5), vidrio)
    p.box2((-X - 0.06, -0.8, 0.6), (-X, 0.8, 1.2), negro)            # rejilla del motor
    p.box2((-X - 0.14, -Y - 0.02, 0.28), (-X, Y + 0.02, 0.5), negro)
    for y in (-0.95, 0.95):
        p.box2((-X - 0.06, y - 0.12, 0.7), (-X, y + 0.12, 1.0), roja)

    # ---- techo: chapa, aire acondicionado, nieve a manchones
    p.box2((-X + 0.1, -Y + 0.04, 2.95), (X - 0.15, Y - 0.04, 3.05), techo)
    p.box2((-1.6, -0.75, 3.05), (1.1, 0.75, 3.33), chapa)            # el aire
    for gx in (-1.2, -0.6, 0.0, 0.6):
        p.box2((gx - 0.18, -0.55, 3.33), (gx + 0.18, 0.55, 3.38), negro)
    p.box2((-1.5, -0.6, 3.38), (-0.3, 0.6, 3.45), nieve)
    p.box2((1.5, -Y + 0.15, 3.05), (X - 0.5, Y - 0.15, 3.13), nieve)
    p.box2((-X + 0.4, -Y + 0.25, 3.05), (-2.2, Y - 0.2, 3.12), nieve)

    # ---- ruedas (8 lados)
    for x in (-3.4, 3.4):
        for side in (-1, 1):
            y = side * (Y - 0.13)
            p.tube((x, y - 0.16, 0.48), (x, y + 0.16, 0.48), 0.48, goma, seg=8)
            p.tube((x, y + side * 0.165, 0.48), (x, y + side * 0.175, 0.48), 0.25, chapa, seg=8)

    # ---- adentro: piso, techo, tiras de luz, arcos de las ruedas, asientos, caños, chofer
    fy0, fy1 = -Y + T, Y - T
    p.box2((-X + T, fy0, 0.35), (X - T, fy1, 0.55), piso)
    p.box2((-X + T, fy0, 2.85), (X - T, fy1, 2.95), adentro)
    for y in (-0.55, 0.55):
        p.box2((-4.6, y - 0.07, 2.79), (4.3, y + 0.07, 2.85), luz)
    for w0, w1 in wells:
        for side in (-1, 1):
            ya, yb = (Y - 0.5, fy1) if side == 1 else (fy0, -Y + 0.5)
            p.box2((w0, ya, 0.55), (w1, yb, 1.0), adentro)
    for sx in (-4.3, -3.45, -2.6, -1.75, -0.9, 0.9, 1.75):            # bancos de a dos, mirando adelante
        for side in (-1, 1):
            if side == -1 and abs(sx) < 1.0: continue                # frente a la puerta de atras
            yc = side * 0.68
            base = 1.02 if any(w0 - 0.2 < sx < w1 + 0.2 for w0, w1 in wells) else 0.55
            seat = base + 0.42
            p.box2((sx - 0.22, yc - 0.45, seat - 0.08), (sx + 0.22, yc + 0.45, seat), asiento)
            p.box2((sx - 0.3, yc - 0.45, seat), (sx - 0.22, yc + 0.45, seat + 0.65), asiento)
            if base < 0.6:
                p.box2((sx - 0.05, yc - 0.05, base), (sx + 0.05, yc + 0.05, seat - 0.08), chapa)
            p.tube((sx - 0.26, side * 0.25, seat + 0.65), (sx - 0.26, side * 0.25, seat + 0.78), 0.02, amarillo, seg=4)
    for px in (-3.0, -1.3, 0.6, 2.6):                                # caños verticales
        for side in (-1, 1):
            p.tube((px, side * 0.24, 0.55), (px, side * 0.24, 2.85), 0.022, amarillo, seg=6)
    for side in (-1, 1):                                             # pasamanos
        p.tube((-4.5, side * 0.3, 2.05), (3.4, side * 0.3, 2.05), 0.018, amarillo, seg=6)
    p.box2((4.0, 0.35, 0.55), (4.6, 1.0, 1.0), negro)                # asiento del chofer, vacio
    p.box2((4.0, 0.35, 1.0), (4.08, 1.0, 1.6), negro)
    p.box2((4.75, fy0, 0.55), (X - T, fy1, 1.3), negro)              # tablero
    rot = Matrix.Rotation(math.radians(55), 4, "Y")
    p.box((4.62, 0.68, 1.42), (0.04, 0.42, 0.42), negro, rot)        # volante (un cuadrado de PS1)
    p.box2((3.1, -0.85, 0.55), (3.35, -0.6, 1.3), chapa)             # la maquina del boleto

    ob = p.build("Colectivo")
    bake(ob, "Colectivo", 1024, align=True)

    # ---- las puertas: hijos con el pivote en la bisagra (el borde de adelante)
    for name, (d0, d1) in (("PuertaTrasera", doors[0]), ("PuertaDelantera", doors[1])):
        q = Part()
        y0, y1 = -Y + 0.01, -Y + 0.07
        q.box2((d0, y0, 0.42), (d1, y1, 1.02), puerta)               # panel de abajo
        q.box2((d0, y0, 2.43), (d1, y1, 2.53), puerta)               # arriba
        q.box2((d0, y0, 1.02), (d0 + 0.08, y1, 2.43), puerta)        # costados
        q.box2((d1 - 0.08, y0, 1.02), (d1, y1, 2.43), puerta)
        q.box2((d0 + 0.08, y0 + 0.02, 1.02), (d1 - 0.08, y1 - 0.02, 2.43), vidrio)
        q.box2((d0 + 0.3, y0 - 0.06, 1.1), (d0 + 0.34, y0, 1.6), amarillo)   # manija
        door = q.build(name, ob)
        hinge = Vector((d1, (y0 + y1) / 2, 0.42))
        for v in door.data.vertices: v.co -= hinge
        door.location = hinge
        bake(door, "Colectivo" + name, 128, align=True)
    return ob


# ================================================================== Paso 76: las marcas del recorrido
# Cosas que aparecen en la 4B del final, traidas de los lugares que recorriste.

def _flat_poly(p, pts, z0, z1, m):
    """Una placa plana (de z0 a z1) con el contorno 'pts' (x, y): charcos y pisadas."""
    bm = p.bm
    bot = [bm.verts.new((x, y, z0)) for x, y in pts]
    top = [bm.verts.new((x, y, z1)) for x, y in pts]
    fs = [bm.faces.new(top), bm.faces.new(bot[::-1])]
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        fs.append(bm.faces.new([bot[i], bot[j], top[j], top[i]]))
    p.tag(fs, m)


def furin():
    """La campanita de viento (furin) de la feria, colgada en la ventana de la 4B: una campana
    de vidrio con una franja roja pintada, el badajo y el papelito (tanzaku) que agarra el viento.
    El pivote esta arriba (el gancho): Unity la hace hamacarse."""
    vid = glow("CristalFurin", (0.75, 0.85, 0.88))
    rojo = pmat("PinturaFurin", (0.72, 0.12, 0.10), dirt=0.1, streak=0.0, wear=0.2)
    hilo = pmat("HiloFurin", (0.85, 0.82, 0.75), dirt=0.2)
    papel = pmat("PapelFurin", (0.86, 0.80, 0.62), dirt=0.3, streak=0.2)
    p = Part()
    p.tube((0, 0, 0), (0, 0, -0.04), 0.004, hilo, seg=4)              # el hilo del gancho
    res = bmesh.ops.create_cone(p.bm, cap_ends=False, segments=8, radius1=0.05, radius2=0.025, depth=0.06)
    bmesh.ops.translate(p.bm, vec=Vector((0, 0, -0.07)), verts=res["verts"])
    p.tag(p._faces(res["verts"]), vid)
    p.box2((-0.026, -0.026, -0.042), (0.026, 0.026, -0.038), vid)    # la tapa
    res = bmesh.ops.create_cone(p.bm, cap_ends=False, segments=8, radius1=0.051, radius2=0.044, depth=0.012)
    bmesh.ops.translate(p.bm, vec=Vector((0, 0, -0.088)), verts=res["verts"])
    p.tag(p._faces(res["verts"]), rojo)                              # la franja pintada
    p.tube((0, 0, -0.04), (0, 0, -0.17), 0.002, hilo, seg=4)          # el hilo del badajo
    p.box2((-0.008, -0.008, -0.1), (0.008, 0.008, -0.092), hilo)     # el badajo
    p.box2((-0.025, -0.002, -0.33), (0.025, 0.002, -0.17), papel)    # el tanzaku
    ob = p.build("Furin")
    bake(ob, "Furin", 128, align=True)
    return ob


def media():
    """Una media sola (de la lavanderia), tirada sobre la cama. Mostaza con rayas, hecha un bollo."""
    lana = pmat("LanaMedia", (0.72, 0.52, 0.14), dirt=0.25, streak=0.0, wear=0.15, var=0.2)
    raya = pmat("RayaMedia", (0.18, 0.22, 0.38), dirt=0.2, streak=0.0, wear=0.1)
    p = Part()
    p.box2((-0.13, -0.045, 0), (0.08, 0.045, 0.035), lana)           # la caña
    p.box2((-0.13, -0.047, 0.003), (-0.10, 0.047, 0.037), raya)      # el elastico
    p.box2((-0.06, -0.047, 0.003), (-0.045, 0.047, 0.037), raya)
    rot = Matrix.Rotation(math.radians(-25), 4, "Z")
    p.box((0.13, 0.03, 0.017), (0.13, 0.085, 0.034), lana, rot)      # el pie, doblado
    p.box2((0.20, -0.002, 0.003), (0.24, 0.08, 0.036), raya)         # la punta
    ob = p.build("Media")
    bake(ob, "Media", 128, align=True)
    return ob


def charco():
    """El agua de la nieve que se derrite (al lado de las pantuflas). Plano, de borde irregular."""
    agua = pmat("AguaCharco", (0.20, 0.22, 0.26), dirt=0.05, streak=0.0, wear=0.0, ao=0.0, var=0.05)
    pts = [(0.22, 0.0), (0.17, 0.11), (0.05, 0.15), (-0.08, 0.13), (-0.2, 0.06), (-0.23, -0.04), (-0.12, -0.12), (0.02, -0.1), (0.14, -0.13)]
    p = Part()
    _flat_poly(p, pts, 0, 0.008, agua)
    ob = p.build("Charco")
    bake(ob, "Charco", 64, align=True)
    return ob


def pisada():
    """Una pisada mojada (suela de zapatilla), para el camino de la puerta a la cama."""
    agua = pmat("AguaPisada", (0.30, 0.30, 0.31), dirt=0.1, streak=0.0, wear=0.0, ao=0.0, var=0.08)
    pts = [(0.13, 0.0), (0.12, 0.04), (0.08, 0.05), (0.02, 0.045), (-0.04, 0.035), (-0.1, 0.04), (-0.13, 0.02),
           (-0.135, -0.015), (-0.1, -0.035), (-0.04, -0.03), (0.02, -0.04), (0.08, -0.045), (0.12, -0.035)]
    p = Part()
    _flat_poly(p, pts, 0, 0.008, agua)
    ob = p.build("Pisada")
    bake(ob, "Pisada", 64, align=True)
    return ob


# ================================================================== Paso 77: la terminal

def maquina_bebidas():
    """La maquina de bebidas de la terminal: lo unico que funciona. Roja y blanca, con la vidriera
    de latas iluminada, los botones y la boca de abajo. El frente da a +X (en Unity, a -X con yaw 0)."""
    W, D, H = 0.9, 0.75, 1.85
    X, Y = D / 2, W / 2
    rojo = pmat("RojoMaquina", (0.62, 0.10, 0.09), dirt=0.5, streak=0.4, wear=0.4)
    blanco = pmat("BlancoMaquina", (0.82, 0.80, 0.74), dirt=0.5, streak=0.3, wear=0.3)
    negro = pmat("NegroMaquina", (0.07, 0.07, 0.07), dirt=0.3, wear=0.3)
    gris = pmat("GrisMaquina", (0.5, 0.5, 0.5), dirt=0.3, wear=0.5)
    panel = glow("LuzPanelMaquina", (0.95, 0.97, 1.0))
    vid = glow("CristalMaquina", (0.7, 0.8, 0.85))
    p = Part()
    p.box2((-X, -Y, 0.0), (X, Y, 0.08), negro)                       # el zocalo
    p.box2((-X, -Y, 0.08), (X - 0.06, Y, H), rojo)                   # el cuerpo
    p.box2((X - 0.06, -Y, 0.08), (X, Y, 0.55), blanco)               # el frente de abajo
    p.box2((X - 0.06, -Y, 1.7), (X, Y, H), blanco)                   # la franja de arriba
    p.box2((X - 0.06, 0.24, 0.55), (X, Y, 1.7), blanco)              # la columna de los botones
    p.box2((X - 0.06, -Y, 0.55), (X - 0.05, 0.24, 1.7), panel)       # el fondo iluminado
    latas = [pmat("Lata%d" % i, c, dirt=0.2, streak=0.0, wear=0.2) for i, c in
             enumerate([(0.7, 0.1, 0.1), (0.1, 0.3, 0.6), (0.85, 0.6, 0.1), (0.2, 0.5, 0.25), (0.9, 0.9, 0.9)])]
    for row, z in enumerate((0.68, 0.92, 1.16, 1.4)):                # las latas, por fila
        for k in range(5):
            y = -Y + 0.08 + k * 0.125
            p.tube((X - 0.12, y, z), (X - 0.12, y, z + 0.14), 0.035, latas[(k + row) % 5], seg=6)
            p.box2((X - 0.08, y - 0.05, z - 0.03), (X - 0.05, y + 0.05, z - 0.015), gris)   # la etiqueta del precio
    p.box2((X - 0.02, -Y + 0.03, 0.58), (X, 0.22, 1.67), vid)        # el vidrio (al ras)
    for z in (0.72, 0.86, 1.0, 1.14, 1.28, 1.42):                    # botones
        p.box2((X, 0.29, z), (X + 0.03, 0.4, z + 0.06), panel)
    p.box2((X, 0.3, 1.52), (X + 0.02, 0.39, 1.62), negro)            # la ranura de las monedas
    p.box2((X, -0.3, 0.18), (X + 0.04, 0.2, 0.4), negro)             # la boca de abajo
    ob = p.build("MaquinaBebidas")
    bake(ob, "MaquinaBebidas", 256, align=True)
    return ob


# ================================================================== Paso 78: la pileta de la escuela

def _cone(p, c, r1, r2, h, m, seg=6):
    res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h)
    bmesh.ops.translate(p.bm, vec=Vector(c) + Vector((0, 0, h / 2)), verts=res["verts"])
    p.tag(p._faces(res["verts"]), m)


def _ico(p, c, r, m, sub=1):
    res = bmesh.ops.create_icosphere(p.bm, subdivisions=sub, radius=r)
    bmesh.ops.translate(p.bm, vec=Vector(c), verts=res["verts"])
    p.tag(p._faces(res["verts"]), m)


def arbol():
    """Un arbol de afuera del paredon: tronco y tres copas de pocas caras, oscuro (contra el cielo
    nublado se ve como silueta). 7 m."""
    tronco = pmat("TroncoArbol", (0.16, 0.12, 0.09), dirt=0.4, streak=0.6, wear=0.1)
    hoja = pmat("CopaArbol", (0.07, 0.12, 0.07), dirt=0.3, streak=0.0, wear=0.0, var=0.3)
    p = Part()
    _cone(p, (0, 0, 0), 0.28, 0.16, 3.6, tronco, seg=6)
    p.tube((0, 0, 2.6), (0.9, 0.4, 3.6), 0.09, tronco, seg=5)
    _ico(p, (0.2, 0, 4.4), 2.0, hoja)
    _ico(p, (1.3, 0.6, 3.9), 1.3, hoja)
    _ico(p, (-0.9, -0.5, 5.2), 1.5, hoja)
    _ico(p, (0.1, 0.3, 6.0), 1.1, hoja)
    ob = p.build("Arbol")
    bake(ob, "Arbol", 128, align=True)
    return ob


def montanas():
    """Las montañas del fondo: un anillo de picos (piramides de pocas caras), radio 55 m, para
    que el horizonte no sea plano. Gris azulado oscuro; la niebla hace el resto."""
    roca = pmat("RocaMontana", (0.13, 0.14, 0.16), dirt=0.3, streak=0.4, wear=0.0, var=0.2)
    rnd = random.Random(78)
    p = Part()
    n = 34
    for i in range(n):
        a = 2 * math.pi * i / n + rnd.uniform(-0.05, 0.05)
        r = 55 + rnd.uniform(0, 8)
        h = rnd.uniform(9, 24)
        _cone(p, (math.cos(a) * r, math.sin(a) * r, -1), rnd.uniform(9, 15), 0.0, h, roca, seg=rnd.choice((4, 5)))
    ob = p.build("Montanas")
    bake(ob, "Montanas", 128, align=True)
    return ob


def silueta():
    """La silueta que esta parada en el banco de largada 4 y no esta mas cuando volves a mirar.
    Una persona de pocas cajas, toda negra, un poco encorvada, con los brazos colgando. Mira a +X
    (en Unity, a -X con yaw 0)."""
    negro = pmat("NegroSilueta", (0.015, 0.015, 0.018), dirt=0.0, streak=0.0, wear=0.0, ao=0.0)
    p = Part()
    rot = Matrix.Rotation(math.radians(8), 4, "Y")                     # encorvada hacia adelante
    p.box2((-0.08, -0.17, 0.0), (0.1, -0.04, 0.86), negro)            # piernas
    p.box2((-0.08, 0.04, 0.0), (0.1, 0.17, 0.86), negro)
    p.box((0.03, 0, 1.18), (0.22, 0.4, 0.66), negro, rot)             # torso
    p.box2((-0.02, -0.29, 0.66), (0.09, -0.2, 1.42), negro)           # brazos largos
    p.box2((-0.02, 0.2, 0.66), (0.09, 0.29, 1.42), negro)
    p.box((0.1, 0, 1.6), (0.2, 0.19, 0.25), negro, rot)               # cabeza
    p.box((0.05, 0, 1.52), (0.22, 0.23, 0.18), negro, rot)            # el pelo, largo
    ob = p.build("Silueta")
    bake(ob, "Silueta", 64, align=True)
    return ob


def llave():
    """La llave del porton: de bronce, vieja, con un llaverito de plastico rojo con un numero."""
    bronce = pmat("BronceLlave", (0.62, 0.48, 0.22), dirt=0.3, streak=0.0, wear=0.6)
    rojo = pmat("PlasticoLlavero", (0.65, 0.1, 0.08), dirt=0.2, streak=0.0, wear=0.3)
    p = Part()
    p.box2((0.0, -0.006, 0.0), (0.075, 0.006, 0.006), bronce)        # la caña
    p.box2((0.055, -0.006, -0.016), (0.062, 0.006, 0.0), bronce)      # dientes
    p.box2((0.066, -0.006, -0.012), (0.072, 0.006, 0.0), bronce)
    p.box2((-0.03, -0.018, 0.0), (0.0, 0.018, 0.006), bronce)         # la cabeza
    p.tube((-0.045, 0, 0.003), (-0.045, 0, 0.004), 0.016, bronce, seg=8)   # el aro
    p.box2((-0.11, -0.02, 0.0), (-0.06, 0.02, 0.008), rojo)           # el llaverito
    ob = p.build("Llave")
    bake(ob, "Llave", 64, align=True)
    return ob


def silla_banero():
    """La silla alta del profesor/banero, de caño pintado de blanco y oxidado. Mira a +X."""
    blanco = pmat("BlancoSilla", (0.82, 0.82, 0.78), dirt=0.6, streak=0.7, wear=0.5)
    madera = pmat("MaderaSilla", (0.42, 0.3, 0.18), dirt=0.5, streak=0.3, wear=0.3)
    p = Part()
    for y in (-0.35, 0.35):
        p.tube((-0.55, y, 0), (-0.15, y * 0.85, 1.85), 0.03, blanco, seg=6)   # patas de atras
        p.tube((0.45, y, 0), (0.05, y * 0.85, 1.85), 0.03, blanco, seg=6)     # patas de adelante
        p.tube((-0.15, y * 0.85, 1.85), (-0.2, y * 0.85, 2.55), 0.025, blanco, seg=6)   # respaldo
        p.tube((-0.15, y * 0.85, 2.15), (0.2, y * 0.85, 2.15), 0.02, blanco, seg=6)     # apoyabrazos
    for z in (0.35, 0.75, 1.15, 1.55):                                 # escalones (adelante)
        x = 0.45 - 0.4 * z / 1.85
        p.box2((x - 0.04, -0.3, z), (x + 0.04, 0.3, z + 0.03), madera)
    p.box2((-0.2, -0.32, 1.85), (0.15, 0.32, 1.9), madera)             # asiento
    p.box2((-0.22, -0.3, 2.25), (-0.18, 0.3, 2.5), madera)             # respaldo
    ob = p.build("SillaBanero")
    bake(ob, "SillaBanero", 128, align=True)
    return ob


def bloque_largada():
    """Un banco de largada de la pileta: pedestal de cemento con la tapa inclinada y la manija.
    El numero lo pone Unity (cartel). Mira a +X (hacia el agua en Unity se gira)."""
    cemento = pmat("CementoBloque", (0.66, 0.65, 0.6), dirt=0.6, streak=0.5, wear=0.4)
    goma = pmat("GomaBloque", (0.18, 0.32, 0.5), dirt=0.4, streak=0.1, wear=0.4)
    cromo = pmat("CromoBloque", (0.7, 0.7, 0.72), dirt=0.3, wear=0.3)
    p = Part()
    p.box2((-0.25, -0.25, 0.0), (0.25, 0.25, 0.62), cemento)
    rot = Matrix.Rotation(math.radians(-10), 4, "Y")
    p.box((0.02, 0, 0.66), (0.56, 0.52, 0.06), goma, rot)              # la tapa inclinada
    p.tube((-0.28, -0.18, 0.4), (-0.28, -0.18, 0.62), 0.015, cromo, seg=6)   # la manija de espalda
    p.tube((-0.28, 0.18, 0.4), (-0.28, 0.18, 0.62), 0.015, cromo, seg=6)
    p.tube((-0.28, -0.18, 0.4), (-0.28, 0.18, 0.4), 0.015, cromo, seg=6)
    ob = p.build("BloqueLargada")
    bake(ob, "BloqueLargada", 128, align=True)
    return ob


def escalerilla():
    """La escalerita de caño para salir del agua: dos caños que pasan por arriba del borde y
    bajan, con tres escalones. El borde de la pileta esta en x = 0 (el agua hacia +X)."""
    cromo = pmat("CromoEscalera", (0.72, 0.72, 0.74), dirt=0.4, streak=0.4, wear=0.3)
    p = Part()
    for y in (-0.25, 0.25):
        p.tube((-0.45, y, 0), (-0.45, y, 0.85), 0.025, cromo, seg=6)
        p.tube((-0.45, y, 0.85), (-0.15, y, 1.0), 0.025, cromo, seg=6)
        p.tube((-0.15, y, 1.0), (0.1, y, 0.9), 0.025, cromo, seg=6)
        p.tube((0.1, y, 0.9), (0.14, y, -1.1), 0.025, cromo, seg=6)
    for z in (-0.25, -0.55, -0.85):
        p.box2((0.08, -0.25, z), (0.2, 0.25, z + 0.03), cromo)
    ob = p.build("Escalerilla")
    bake(ob, "Escalerilla", 64, align=True)
    return ob


# ================================================================== Paso 79: el noraebang

def sofa_karaoke():
    """El sillon de las salas: un banco largo de cuero sintetico rojo oscuro, con el respaldo
    acolchado en tres partes y una costura rota. 2.4 m de largo. Mira a +X."""
    cuero = pmat("CueroSofa", (0.42, 0.06, 0.1), dirt=0.35, streak=0.05, wear=0.55, var=0.15)
    base = pmat("BaseSofa", (0.08, 0.07, 0.08), dirt=0.4, streak=0.1)
    p = Part()
    p.box2((-0.3, -1.2, 0.0), (0.3, 1.2, 0.08), base)
    p.box2((-0.3, -1.2, 0.08), (0.3, 1.2, 0.42), cuero)                 # el asiento
    for y in (-0.8, 0.0, 0.8):                                         # el respaldo en tres
        p.box2((-0.3, y - 0.39, 0.42), (-0.12, y + 0.39, 0.95), cuero)
    p.box2((-0.31, -0.3, 0.3), (-0.27, -0.1, 0.36), pmat("EspumaSofa", (0.75, 0.68, 0.4), dirt=0.3))   # la costura rota
    ob = p.build("SofaKaraoke")
    bevel(ob, 0.02, 30)
    bake(ob, "SofaKaraoke", 256, align=True)
    return ob


def mesa_karaoke():
    """La mesa baja del medio: tapa de vidrio negro con el control remoto, el libro de canciones,
    dos microfonos inalambricos y una pandereta. Mira a +X."""
    tapa = pmat("TapaMesaK", (0.05, 0.05, 0.06), dirt=0.3, streak=0.0, wear=0.3)
    pata = pmat("PataMesaK", (0.4, 0.4, 0.42), dirt=0.3, wear=0.4)
    libro = pmat("LibroCanciones", (0.15, 0.3, 0.6), dirt=0.3, wear=0.5)
    control = pmat("ControlRemoto", (0.15, 0.15, 0.17), dirt=0.2, wear=0.4)
    mic = pmat("Microfono", (0.6, 0.6, 0.63), dirt=0.2, wear=0.4)
    p = Part()
    p.box2((-0.4, -0.7, 0.4), (0.4, 0.7, 0.44), tapa)
    for x in (-0.33, 0.33):
        for y in (-0.62, 0.62):
            p.box2((x - 0.03, y - 0.03, 0.0), (x + 0.03, y + 0.03, 0.4), pata)
    p.box2((-0.2, 0.1, 0.44), (0.12, 0.42, 0.48), libro)
    p.box2((0.15, -0.5, 0.44), (0.22, -0.28, 0.465), control)
    for y in (-0.15, 0.0):
        p.tube((-0.25, y, 0.465), (0.0, y, 0.465), 0.02, mic, seg=8)
        p.tube((0.0, y, 0.465), (0.06, y, 0.465), 0.032, mic, seg=8)
    ob = p.build("MesaKaraoke")
    bevel(ob, 0.006)
    bake(ob, "MesaKaraoke", 256, align=True)
    return ob


def pandereta():
    """Una pandereta de plastico con sus platillos (la que suena sola en la sala 6)."""
    aro = pmat("AroPandereta", (0.85, 0.75, 0.15), dirt=0.3, wear=0.4)
    plat = pmat("PlatilloPandereta", (0.75, 0.75, 0.72), dirt=0.2, wear=0.5)
    p = Part()
    res = bmesh.ops.create_cone(p.bm, cap_ends=False, segments=16, radius1=0.12, radius2=0.12, depth=0.05)
    bmesh.ops.translate(p.bm, vec=Vector((0, 0, 0.025)), verts=res["verts"])
    p.tag(p._faces(res["verts"]), aro)
    for k in range(5):
        a = 2 * math.pi * k / 5
        p.cyl((math.cos(a) * 0.12, math.sin(a) * 0.12, 0.018), 0.025, 0.014, plat, seg=8)
    ob = p.build("Pandereta")
    bake(ob, "Pandereta", 64, align=True)
    return ob


def parlante():
    """El parlante de pared de las salas: caja negra con la tela gris y el logo gastado."""
    caja = pmat("CajaParlante", (0.07, 0.07, 0.08), dirt=0.3, wear=0.5)
    tela = pmat("TelaParlante", (0.22, 0.22, 0.24), dirt=0.2, var=0.3)
    p = Part()
    p.box2((-0.25, -0.2, 0.0), (0.0, 0.2, 0.55), caja)
    p.box2((0.0, -0.17, 0.04), (0.02, 0.17, 0.51), tela)
    ob = p.build("Parlante")
    bevel(ob, 0.008)
    bake(ob, "Parlante", 128, align=True)
    return ob


def freezer_helados():
    """La heladera horizontal de helados gratis de la recepcion: blanca, con tapa de vidrio
    corrediza y escarcha. Adentro brilla una luz fria. Mira a +X."""
    blanco = pmat("BlancoFreezer", (0.85, 0.86, 0.86), dirt=0.45, streak=0.4, wear=0.3)
    gris = pmat("ZocaloFreezer", (0.25, 0.25, 0.27), dirt=0.5)
    escarcha = pmat("EscarchaFreezer", (0.8, 0.88, 0.95), dirt=0.05, var=0.3, ao=0.2)
    luz = glow("LuzFreezer", (0.7, 0.85, 1.0))
    p = Part()
    p.box2((-0.35, -0.6, 0.0), (0.35, 0.6, 0.08), gris)
    p.box2((-0.35, -0.6, 0.08), (0.35, 0.6, 0.85), blanco)
    p.box2((-0.3, -0.55, 0.855), (0.3, 0.55, 0.87), escarcha)
    p.box2((-0.3, -0.555, 0.87), (0.3, -0.53, 0.88), luz)
    p.box2((0.35, -0.3, 0.6), (0.37, 0.3, 0.75), pmat("CalcoFreezer", (0.2, 0.45, 0.8), dirt=0.2, wear=0.4))
    ob = p.build("FreezerHelados")
    bevel(ob, 0.01)
    bake(ob, "FreezerHelados", 256, align=True)
    return ob


# ================================================================== Paso 80: la azotea

def tanque_agua():
    """El tanque de agua de acero inoxidable de las azoteas de Taipei: un cilindro acostado sobre
    una base de hierro, con el caño y la escalerita. Mira a +X."""
    acero = pmat("AceroTanque", (0.66, 0.67, 0.68), dirt=0.45, streak=0.6, wear=0.3)
    hierro = pmat("HierroBase", (0.25, 0.18, 0.14), dirt=0.6, streak=0.4, wear=0.4)
    cano = pmat("CanoTanque", (0.75, 0.75, 0.72), dirt=0.4, wear=0.3)
    p = Part()
    for x in (-0.6, 0.6):
        for y in (-0.45, 0.45):
            p.box2((x - 0.04, y - 0.04, 0.0), (x + 0.04, y + 0.04, 1.0), hierro)
    p.box2((-0.75, -0.5, 0.95), (0.75, 0.5, 1.02), hierro)
    res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=12, radius1=0.55, radius2=0.55, depth=1.7)
    bmesh.ops.transform(p.bm, matrix=Matrix.Translation(Vector((0, 0, 1.58))) @ Matrix.Rotation(math.pi / 2, 4, "Y"), verts=res["verts"])
    p.tag(p._faces(res["verts"]), acero)
    p.tube((0.86, 0.0, 1.4), (0.86, 0.0, 0.0), 0.04, cano, seg=6)
    p.tube((0.86, 0.0, 1.4), (0.78, 0.0, 1.4), 0.04, cano, seg=6)
    p.cyl((0.0, 0.0, 2.1), 0.12, 0.08, acero, seg=10)                  # la tapa
    ob = p.build("TanqueAgua")
    bake(ob, "TanqueAgua", 256, align=True)
    return ob


def antena():
    """Una antena de tele de las viejas (espina de pescado) en un caño de 3 m, torcida."""
    metal = pmat("MetalAntena", (0.5, 0.5, 0.52), dirt=0.5, streak=0.3, wear=0.5)
    p = Part()
    p.tube((0, 0, 0), (0.05, 0, 3.0), 0.03, metal, seg=6)
    p.tube((0.05, -0.6, 2.85), (0.05, 0.7, 2.95), 0.015, metal, seg=4)    # el brazo, torcido
    for k in range(7):
        y = -0.5 + k * 0.18
        w = 0.5 - k * 0.05
        p.tube((0.05 - w / 2, y, 2.86 + k * 0.012), (0.05 + w / 2, y, 2.86 + k * 0.012), 0.008, metal, seg=4)
    p.box2((-0.15, -0.15, 0.0), (0.15, 0.15, 0.05), metal)
    ob = p.build("Antena")
    bake(ob, "Antena", 64, align=True)
    return ob


def camiseta():
    """Una remera colgada de la soga (plana, con broches). Cuelga desde arriba (z 0 = la soga)."""
    tela = pmat("TelaRemera", (0.85, 0.85, 0.82), dirt=0.2, streak=0.1, wear=0.0, var=0.2, ao=0.3)
    broche = pmat("Broche", (0.2, 0.5, 0.8), dirt=0.1)
    p = Part()
    p.box2((-0.01, -0.25, -0.7), (0.01, 0.25, -0.02), tela)             # el cuerpo
    p.box2((-0.01, -0.42, -0.25), (0.01, -0.25, -0.02), tela)           # las mangas
    p.box2((-0.01, 0.25, -0.25), (0.01, 0.42, -0.02), tela)
    for y in (-0.2, 0.2):
        p.box2((-0.02, y - 0.015, -0.05), (0.02, y + 0.015, 0.03), broche)
    ob = p.build("Camiseta")
    bake(ob, "Camiseta", 64, align=True)
    return ob


def toalla():
    """Una toalla doblada sobre la soga, con rayas."""
    tela = pmat("TelaToalla", (0.8, 0.8, 0.78), dirt=0.25, streak=0.1, wear=0.0, var=0.25, ao=0.3,
                decals=())
    p = Part()
    p.box2((-0.015, -0.3, -0.55), (0.015, 0.3, 0.0), tela)
    p.box2((0.0, -0.3, -0.4), (0.03, 0.3, 0.0), tela)                   # la otra mitad, del otro lado
    ob = p.build("Toalla")
    bake(ob, "Toalla", 64, align=True)
    return ob


def maceta_telgopor():
    """Una caja de telgopor usada de maceta, con verdura que crece (las huertas de las azoteas)."""
    telgo = pmat("Telgopor", (0.86, 0.86, 0.82), dirt=0.6, streak=0.3, wear=0.2)
    tierra = pmat("TierraMaceta", (0.18, 0.12, 0.08), dirt=0.2)
    hoja = pmat("HojaMaceta", (0.18, 0.4, 0.15), dirt=0.2, var=0.35)
    rnd = random.Random(80)
    p = Part()
    p.box2((-0.3, -0.22, 0.0), (0.3, 0.22, 0.3), telgo)
    p.box2((-0.27, -0.19, 0.3), (0.27, 0.19, 0.31), tierra)
    for k in range(7):
        x, y = rnd.uniform(-0.22, 0.22), rnd.uniform(-0.14, 0.14)
        h = rnd.uniform(0.15, 0.35)
        rot = Matrix.Rotation(rnd.uniform(-0.4, 0.4), 4, "X") @ Matrix.Rotation(rnd.uniform(0, 3.14), 4, "Z")
        p.box((x, y, 0.31 + h / 2), (0.1, 0.012, h), hoja, rot)
    ob = p.build("MacetaTelgopor")
    bake(ob, "MacetaTelgopor", 128, align=True)
    return ob


def silla_plastico():
    """La silla de plastico rojo de siempre, un poco descolorida, mirando la ciudad. Mira a +X."""
    roja = pmat("PlasticoRojo", (0.62, 0.1, 0.08), dirt=0.3, streak=0.2, wear=0.4, var=0.12)
    p = Part()
    for x in (-0.2, 0.2):
        for y in (-0.2, 0.2):
            p.tube((x * 1.1, y * 1.1, 0.0), (x, y, 0.44), 0.02, roja, seg=6)
    p.box2((-0.22, -0.22, 0.44), (0.22, 0.22, 0.47), roja)
    rot = Matrix.Rotation(math.radians(-10), 4, "Y")
    p.box((-0.24, 0.0, 0.7), (0.03, 0.44, 0.45), roja, rot)            # el respaldo
    ob = p.build("SillaPlastico")
    bevel(ob, 0.008)
    bake(ob, "SillaPlastico", 128, align=True)
    return ob


# ================================================================== Paso 81: el PC bang

def puesto_pc():
    """Un puesto de PC bang: escritorio de 95 cm con separadores, monitor (la pantalla la pone
    Unity), teclado con luz, mouse, auriculares colgados y el gabinete con su LED. El que se sienta
    queda del lado +X (en Unity, -X con yaw 0)."""
    tabla = pmat("TablaPuesto", (0.12, 0.12, 0.14), dirt=0.3, streak=0.05, wear=0.4)
    plast = pmat("PlasticoMonitor", (0.05, 0.05, 0.06), dirt=0.2, wear=0.3)
    sep = pmat("SeparadorPuesto", (0.2, 0.22, 0.26), dirt=0.3, wear=0.3)
    gab = pmat("Gabinete", (0.08, 0.08, 0.1), dirt=0.3, wear=0.3)
    luzT = glow("LuzTeclado", (0.4, 0.6, 1.0))
    luzG = glow("LuzGabinete", (0.9, 0.2, 0.9))
    p = Part()
    p.box2((-0.35, -0.475, 0.70), (0.35, 0.475, 0.74), tabla)
    p.box2((-0.35, -0.475, 0.0), (-0.32, 0.475, 0.70), tabla)          # el frente de atras
    for y in (-0.475, 0.475):
        p.box2((-0.35, y - 0.012, 0.0), (0.35, y + 0.012, 0.74), tabla)
        p.box2((-0.35, y - 0.01, 0.74), (0.1, y + 0.01, 1.25), sep)     # separador
    p.box2((-0.26, -0.3, 0.79), (-0.22, 0.3, 1.15), plast)             # monitor
    p.box2((-0.27, -0.04, 0.74), (-0.24, 0.04, 0.80), plast)
    p.box2((-0.3, -0.12, 0.74), (-0.18, 0.12, 0.75), plast)
    p.box2((0.02, -0.22, 0.74), (0.17, 0.2, 0.765), plast)             # teclado
    p.box2((0.03, -0.215, 0.74), (0.16, 0.195, 0.745), luzT)
    p.box2((0.06, 0.27, 0.74), (0.13, 0.32, 0.77), plast)              # mouse
    p.box2((-0.3, 0.2, 0.05), (0.15, 0.42, 0.5), gab)                  # gabinete
    p.box2((0.15, 0.25, 0.1), (0.155, 0.37, 0.45), luzG)
    p.tube((-0.05, 0.47, 1.12), (-0.05, 0.47, 0.95), 0.06, plast, seg=8)   # auriculares colgados
    ob = p.build("PuestoPC")
    bevel(ob, 0.005)
    bake(ob, "PuestoPC", 256, align=True)
    return ob


def silla_gamer():
    """La silla gamer de cuero sintetico negro y rojo, con la base de cinco patas. Mira a +X."""
    negro = pmat("CueroGamer", (0.06, 0.06, 0.07), dirt=0.25, wear=0.5)
    rojo = pmat("RojoGamer", (0.55, 0.06, 0.08), dirt=0.25, wear=0.4)
    metal = pmat("BaseGamer", (0.15, 0.15, 0.16), dirt=0.3, wear=0.4)
    p = Part()
    for k in range(5):
        a = 2 * math.pi * k / 5
        p.box((math.cos(a) * 0.15, math.sin(a) * 0.15, 0.06), (0.3, 0.05, 0.04), metal, Matrix.Rotation(a, 4, "Z"))
    p.tube((0, 0, 0.06), (0, 0, 0.44), 0.03, metal, seg=8)
    p.box2((-0.24, -0.25, 0.44), (0.24, 0.25, 0.54), negro)            # asiento
    p.box2((-0.24, -0.1, 0.54), (0.24, 0.1, 0.545), rojo)
    rot = Matrix.Rotation(math.radians(-12), 4, "Y")
    p.box((-0.3, 0.0, 0.95), (0.1, 0.48, 0.8), negro, rot)             # respaldo alto
    p.box((-0.245, 0.0, 0.95), (0.012, 0.16, 0.7), rojo, rot)
    for y in (-0.27, 0.27):
        p.box2((-0.15, y - 0.03, 0.66), (0.15, y + 0.03, 0.7), negro)   # apoyabrazos
        p.box2((-0.02, y - 0.02, 0.54), (0.02, y + 0.02, 0.66), metal)
    ob = p.build("SillaGamer")
    bevel(ob, 0.01, 30)
    bake(ob, "SillaGamer", 256, align=True)
    return ob


def vaso_ramen():
    """Un vaso de ramen instantaneo a medio comer, con la tapa levantada y los palitos encima."""
    vaso = pmat("VasoRamen", (0.85, 0.82, 0.75), dirt=0.25, wear=0.2,
                decals=[])
    rojo = pmat("BandaRamen", (0.75, 0.15, 0.1), dirt=0.2, wear=0.3)
    caldo = pmat("CaldoRamen", (0.55, 0.32, 0.12), dirt=0.1, ao=0.2)
    palito = pmat("Palitos", (0.8, 0.68, 0.45), dirt=0.2)
    p = Part()
    res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=12, radius1=0.04, radius2=0.052, depth=0.1)
    bmesh.ops.translate(p.bm, vec=Vector((0, 0, 0.05)), verts=res["verts"])
    p.tag(p._faces(res["verts"]), vaso)
    p.cyl((0, 0, 0.06), 0.05, 0.02, rojo, seg=12)
    p.cyl((0, 0, 0.088), 0.049, 0.004, caldo, seg=12)
    p.box((-0.02, 0.05, 0.12), (0.09, 0.07, 0.003), vaso, Matrix.Rotation(math.radians(70), 4, "X"))   # la tapa
    for y in (-0.01, 0.01):
        p.tube((-0.06, y, 0.1), (0.1, y + 0.01, 0.11), 0.004, palito, seg=4)
    ob = p.build("VasoRamen")
    bake(ob, "VasoRamen", 64, align=True)
    return ob


# ================================================================== Paso 82: el sentō

def banquito():
    """El banquito bajo de plastico de los lugares para lavarse (amarillento, gastado)."""
    plast = pmat("PlasticoBanquito", (0.88, 0.8, 0.55), dirt=0.35, streak=0.2, wear=0.4)
    p = Part()
    p.box2((-0.15, -0.15, 0.2), (0.15, 0.15, 0.24), plast)
    for x in (-0.12, 0.12):
        p.box2((x - 0.025, -0.13, 0.0), (x + 0.025, 0.13, 0.2), plast)
    ob = p.build("Banquito")
    bevel(ob, 0.008)
    bake(ob, "Banquito", 64, align=True)
    return ob


def balde():
    """El balde de plastico amarillo de los sentō (sin marca)."""
    plast = pmat("PlasticoBalde", (0.92, 0.78, 0.2), dirt=0.3, streak=0.15, wear=0.35)
    adentro = pmat("AdentroBalde", (0.8, 0.66, 0.15), dirt=0.2, ao=0.8)
    p = Part()
    res = bmesh.ops.create_cone(p.bm, cap_ends=False, segments=14, radius1=0.1, radius2=0.12, depth=0.12)
    bmesh.ops.translate(p.bm, vec=Vector((0, 0, 0.06)), verts=res["verts"])
    p.tag(p._faces(res["verts"]), plast)
    p.cyl((0, 0, 0.0), 0.1, 0.01, adentro, seg=14)
    ob = p.build("Balde")
    bake(ob, "Balde", 64, align=True)
    return ob


def canasta():
    """Una canasta de mimbre del vestuario, para la ropa."""
    mimbre = pmat("Mimbre", (0.62, 0.48, 0.28), dirt=0.3, var=0.3, wear=0.3)
    p = Part()
    p.box2((-0.22, -0.16, 0.0), (0.22, 0.16, 0.02), mimbre)
    for y in (-0.16, 0.16):
        p.box2((-0.22, y - 0.01, 0.0), (0.22, y + 0.01, 0.2), mimbre)
    for x in (-0.22, 0.22):
        p.box2((x - 0.01, -0.16, 0.0), (x + 0.01, 0.16, 0.2), mimbre)
    ob = p.build("Canasta")
    bake(ob, "Canasta", 64, align=True)
    return ob


# ================================================================== Paso 84: el noraebang, decoracion inquietante

def maquina_garra():
    """La maquina de garra (인형뽑기) de la recepcion. El vidrio lo pone Unity; los conejos tambien.
    Caja de abajo rosa con el tablero y la puerta del premio, cuatro parantes, techo y la garra. Mira a +X."""
    rosa = pmat("RosaGarra", (0.78, 0.34, 0.5), dirt=0.5, streak=0.35, wear=0.5)
    blanco = pmat("BlancoGarra", (0.82, 0.8, 0.8), dirt=0.45, streak=0.3, wear=0.4)
    negro = pmat("NegroGarra", (0.06, 0.05, 0.07), dirt=0.2, wear=0.5)
    metal = pmat("MetalGarra", (0.55, 0.56, 0.6), dirt=0.3, wear=0.6)
    rojo = pmat("BotonGarra", (0.75, 0.1, 0.1), dirt=0.2, wear=0.4)
    tela = pmat("FondoGarra", (0.36, 0.2, 0.46), dirt=0.3, var=0.3)
    luz = glow("LuzGarra", (1.0, 0.8, 0.92))
    p = Part()
    p.box2((-0.45, -0.45, 0.0), (0.45, 0.45, 0.08), negro)
    p.box2((-0.45, -0.45, 0.08), (0.45, 0.45, 0.78), rosa)
    p.box2((0.45, -0.32, 0.18), (0.47, -0.02, 0.5), negro)                 # la puerta del premio
    p.box2((0.45, 0.1, 0.3), (0.465, 0.3, 0.5), metal)                     # el monedero
    p.box2((0.45, -0.4, 0.62), (0.58, 0.4, 0.7), blanco)                   # el tablero
    p.tube((0.52, -0.15, 0.7), (0.52, -0.13, 0.82), 0.012, metal, seg=6)   # la palanca
    p.box((0.52, -0.128, 0.84), (0.045, 0.045, 0.045), rojo)
    p.cyl((0.52, 0.15, 0.7), 0.035, 0.02, rojo, seg=8)
    p.box2((-0.42, -0.42, 0.78), (0.42, 0.42, 0.8), tela)                  # el piso de adentro
    p.box2((-0.45, -0.45, 0.78), (-0.42, 0.45, 1.75), blanco)              # el fondo
    for y in (-0.45, 0.41):
        for x in (-0.45, 0.41):
            p.box2((x, y, 0.78), (x + 0.04, y + 0.04, 1.75), blanco)       # parantes
    p.box2((-0.45, -0.45, 1.75), (0.45, 0.45, 2.0), rosa)                  # el techo (el cartel lo pone Unity)
    p.box2((-0.38, -0.4, 1.735), (0.4, -0.36, 1.75), luz)                  # tubos
    p.box2((-0.38, 0.36, 1.735), (0.4, 0.4, 1.75), luz)
    p.box2((-0.4, -0.02, 1.7), (0.4, 0.02, 1.73), metal)                   # el riel y la garra
    p.tube((0.1, 0, 1.7), (0.1, 0, 1.45), 0.008, metal, seg=5)
    p.box((0.1, 0, 1.43), (0.08, 0.08, 0.05), metal)
    for a in (0, 2.09, 4.19):
        c, s = math.cos(a), math.sin(a)
        p.tube((0.1 + c * 0.03, s * 0.03, 1.41), (0.1 + c * 0.11, s * 0.11, 1.35), 0.009, metal, seg=5)
        p.tube((0.1 + c * 0.11, s * 0.11, 1.35), (0.1 + c * 0.05, s * 0.05, 1.26), 0.009, metal, seg=5)
    ob = p.build("MaquinaGarra")
    bevel(ob, 0.008)
    bake(ob, "MaquinaGarra", 256, align=True)
    return ob


def conejo_peluche():
    """El conejo de la luna (달토끼) de peluche, sentado: gris rosado, un ojo de boton y el otro
    descosido, la boca cosida con puntadas. 32 cm. Mira a +X."""
    felpa = pmat("FelpaConejo", (0.72, 0.62, 0.64), dirt=0.5, streak=0.1, wear=0.1, var=0.35)
    panza = pmat("PanzaConejo", (0.84, 0.78, 0.72), dirt=0.5, streak=0.0, wear=0.0, var=0.3)
    adentro = pmat("OrejaConejo", (0.7, 0.36, 0.42), dirt=0.3, streak=0.0, wear=0.0, var=0.2)
    negro = pmat("BotonConejo", (0.02, 0.02, 0.025), dirt=0.0, streak=0.0, wear=0.2, ao=0.0)
    hilo = pmat("HiloConejo", (0.16, 0.05, 0.06), dirt=0.0, streak=0.0, wear=0.0, ao=0.0)
    p = Part()
    p.box((0.0, 0, 0.085), (0.13, 0.15, 0.17), felpa)                      # cuerpo
    p.box((0.062, 0, 0.085), (0.02, 0.1, 0.12), panza)
    for y in (-0.055, 0.055): p.box((0.1, y, 0.03), (0.12, 0.05, 0.055), felpa)              # patas estiradas
    p.box((0.035, -0.09, 0.11), (0.05, 0.035, 0.11), felpa, Matrix.Rotation(-0.4, 4, "Y"))   # brazos
    p.box((0.035, 0.09, 0.11), (0.05, 0.035, 0.11), felpa, Matrix.Rotation(-0.4, 4, "Y"))
    p.box((0.01, 0, 0.23), (0.13, 0.155, 0.13), felpa)                     # cabeza
    p.box((0.075, 0, 0.205), (0.03, 0.07, 0.05), panza)                    # hocico
    p.box((-0.005, -0.045, 0.36), (0.03, 0.045, 0.15), felpa, Matrix.Rotation(0.12, 4, "X"))
    p.box((-0.005, 0.045, 0.36), (0.03, 0.045, 0.15), felpa, Matrix.Rotation(-0.12, 4, "X"))
    p.box((0.012, -0.045, 0.36), (0.008, 0.024, 0.11), adentro, Matrix.Rotation(0.12, 4, "X"))
    p.box((0.012, 0.045, 0.36), (0.008, 0.024, 0.11), adentro, Matrix.Rotation(-0.12, 4, "X"))
    p.disc_x((0.078, -0.042, 0.25), 0.02, 0.012, negro, seg=8)             # el ojo de boton
    p.box((0.076, 0.042, 0.25), (0.004, 0.034, 0.006), hilo, Matrix.Rotation(0.7, 4, "X"))   # el descosido: una cruz
    p.box((0.076, 0.042, 0.25), (0.004, 0.034, 0.006), hilo, Matrix.Rotation(-0.7, 4, "X"))
    p.box((0.091, 0, 0.2), (0.003, 0.06, 0.005), hilo)                     # la boca cosida
    for y in (-0.022, -0.008, 0.008, 0.022): p.box((0.092, y, 0.2), (0.003, 0.004, 0.02), hilo)
    ob = p.build("ConejoPeluche")
    bevel(ob, 0.012, 30)
    bake(ob, "ConejoPeluche", 128, align=True)
    return ob


def paraguero():
    """El paraguero de la entrada con siete paraguas mojados (afuera no llueve)."""
    chapa = pmat("ChapaParaguero", (0.3, 0.3, 0.33), dirt=0.5, streak=0.4, wear=0.5)
    mango = pmat("MangoParaguas", (0.35, 0.2, 0.1), dirt=0.2, wear=0.4)
    colores = [(0.08, 0.08, 0.1), (0.1, 0.13, 0.3), (0.5, 0.08, 0.1), (0.75, 0.78, 0.8), (0.1, 0.24, 0.16), (0.08, 0.08, 0.1), (0.85, 0.7, 0.15)]
    rnd = random.Random(84)
    p = Part()
    p.box2((-0.17, -0.3, 0.0), (0.17, 0.3, 0.03), chapa)
    for z in (0.22, 0.48):
        for y in (-0.3, 0.28): p.box2((-0.17, y, z), (0.17, y + 0.02, z + 0.02), chapa)
        for x in (-0.17, 0.15): p.box2((x, -0.3, z), (x + 0.02, 0.3, z + 0.02), chapa)
    for x in (-0.17, 0.15):
        for y in (-0.3, 0.28): p.box2((x, y, 0.0), (x + 0.02, y + 0.02, 0.5), chapa)
    for k, col in enumerate(colores):
        tela = pmat("TelaParaguas%d" % k, col, dirt=0.15, streak=0.6, wear=0.05, var=0.2)
        x, y = -0.08 + 0.15 * (k % 2), -0.23 + 0.077 * k
        lean = Vector((rnd.uniform(-0.09, 0.09), rnd.uniform(-0.09, 0.09), 1)).normalized()
        a = Vector((x, y, 0.04)); L = rnd.uniform(0.62, 0.8)
        d = lean.to_track_quat("Z", "Y").to_matrix().to_4x4()
        res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=6, radius1=0.012, radius2=0.05, depth=L * 0.8)
        bmesh.ops.transform(p.bm, matrix=Matrix.Translation(a + lean * L * 0.4) @ d, verts=res["verts"]); p.tag(p._faces(res["verts"]), tela)
        p.tube(a + lean * L * 0.8, a + lean * L, 0.011, mango, seg=5)
        hook = a + lean * L
        p.tube(hook, hook + Vector((0.0, 0.05, 0.02)), 0.011, mango, seg=5); p.tube(hook + Vector((0.0, 0.05, 0.02)), hook + Vector((0.0, 0.065, -0.03)), 0.011, mango, seg=5)
    ob = p.build("Paraguero")
    bake(ob, "Paraguero", 256, align=True)
    return ob


def rack_microfonos():
    """El estante de los microfonos, con sus fundas rojas de goma espuma y un numero por sala. Falta el 4."""
    caja = pmat("CajaRack", (0.13, 0.12, 0.15), dirt=0.4, wear=0.5)
    mic = pmat("MicRack", (0.62, 0.62, 0.66), dirt=0.2, wear=0.5)
    funda = pmat("FundaMic", (0.72, 0.08, 0.1), dirt=0.25, var=0.35, wear=0.1)
    chapa = pmat("NumeroRack", (0.9, 0.82, 0.5), dirt=0.3, wear=0.3)
    luz = glow("LuzVerdeRack", (0.3, 1.0, 0.4))
    p = Part()
    p.box2((-0.1, -0.6, 0.0), (0.12, 0.6, 0.06), caja)
    p.box2((-0.1, -0.6, 0.06), (-0.07, 0.6, 0.4), caja)
    for k in range(6):
        y = -0.5 + k * 0.2
        p.box2((0.12, y - 0.035, 0.015), (0.125, y + 0.035, 0.05), chapa)
        p.cyl((0.02, y, 0.06), 0.035, 0.03, caja, seg=8)
        if k == 3: continue                                                # el de la sala 4 no volvio
        p.tube((0.02, y, 0.07), (0.02, y, 0.27), 0.02, mic, seg=8)
        p.box((0.02, y, 0.31), (0.075, 0.075, 0.085), funda)
        p.box2((0.1, y + 0.05, 0.06), (0.112, y + 0.062, 0.07), luz)
    ob = p.build("RackMicrofonos")
    bevel(ob, 0.006)
    bake(ob, "RackMicrofonos", 128, align=True)
    return ob


def torta():
    """Una torta de cumpleaños con cuatro velas, sin cortar. Las llamas las pone Unity (se apagan)."""
    crema = pmat("CremaTorta", (0.9, 0.86, 0.78), dirt=0.2, streak=0.1, wear=0.0, var=0.12)
    frutilla = pmat("FrutillaTorta", (0.7, 0.08, 0.08), dirt=0.15, wear=0.1)
    plato = pmat("PlatoTorta", (0.76, 0.7, 0.42), dirt=0.3, wear=0.5)
    vela = pmat("VelaTorta", (0.55, 0.7, 0.88), dirt=0.05, wear=0.0)
    p = Part()
    p.cyl((0, 0, 0.0), 0.16, 0.008, plato, seg=12)
    p.cyl((0, 0, 0.008), 0.13, 0.09, crema, seg=12)
    for k in range(8):
        a = 2 * math.pi * k / 8
        p.box((math.cos(a) * 0.1, math.sin(a) * 0.1, 0.108), (0.028, 0.028, 0.024), frutilla, Matrix.Rotation(a, 4, "Z"))
    for x in (-0.03, 0.03):
        for y in (-0.03, 0.03): p.tube((x, y, 0.098), (x, y, 0.165), 0.005, vela, seg=5)
    ob = p.build("Torta")
    bake(ob, "Torta", 128, align=True)
    return ob


def gorrito():
    """Un gorrito de cumpleaños de carton, apoyado."""
    carton = pmat("CartonGorrito", (0.85, 0.35, 0.5), dirt=0.2, streak=0.0, wear=0.2, var=0.4)
    pompon = pmat("PomponGorrito", (0.95, 0.85, 0.35), dirt=0.1, var=0.3)
    p = Part()
    _cone(p, (0, 0, 0), 0.075, 0.006, 0.17, carton, seg=9)
    p.box((0, 0, 0.175), (0.03, 0.03, 0.03), pompon)
    ob = p.build("Gorrito")
    bake(ob, "Gorrito", 64, align=True)
    return ob


def globo():
    """Un globo nacarado con su piolin (el origen es la punta de abajo del piolin)."""
    goma = pmat("GomaGlobo", (0.86, 0.7, 0.78), dirt=0.12, streak=0.0, wear=0.0, var=0.08, ao=0.3)
    piolin = pmat("PiolinGlobo", (0.8, 0.8, 0.8), dirt=0.1)
    p = Part()
    p.tube((0, 0, 0), (0, 0, 0.6), 0.003, piolin, seg=4)
    _cone(p, (0, 0, 0.6), 0.02, 0.012, 0.03, goma, seg=6)
    _ico(p, (0, 0, 0.77), 0.15, goma, sub=2)
    ob = p.build("Globo")
    bake(ob, "Globo", 64, align=True)
    return ob


def ofrenda():
    """Lo que alguien dejo en la puerta de la sala 4: una bandeja con un cuenco de arroz con la cuchara
    clavada (asi se le sirve a los muertos en Corea), un vasito y tres sahumerios prendidos. Mira a +X."""
    laca = pmat("LacaBandeja", (0.2, 0.05, 0.05), dirt=0.3, wear=0.5)
    laton = pmat("LatonCuenco", (0.72, 0.58, 0.28), dirt=0.3, wear=0.6)
    arroz = pmat("ArrozOfrenda", (0.92, 0.9, 0.85), dirt=0.05, streak=0.0, wear=0.0, var=0.25, ao=0.4)
    vidrio = pmat("VasitoOfrenda", (0.62, 0.74, 0.7), dirt=0.1, wear=0.3)
    ceniza = pmat("CenizaOfrenda", (0.5, 0.48, 0.46), dirt=0.1, var=0.3)
    palo = pmat("PaloSahumerio", (0.42, 0.2, 0.12), dirt=0.1)
    brasa = glow("LuzBrasaSahumerio", (1.0, 0.35, 0.1))
    p = Part()
    p.box2((-0.15, -0.24, 0.0), (0.15, 0.24, 0.02), laca)
    for y in (-0.24, 0.225): p.box2((-0.15, y, 0.02), (0.15, y + 0.015, 0.035), laca)
    _cone(p, (0.02, -0.08, 0.02), 0.04, 0.07, 0.06, laton, seg=10)
    _ico(p, (0.02, -0.08, 0.075), 0.062, arroz, sub=1)
    p.tube((0.02, -0.08, 0.1), (0.03, -0.07, 0.25), 0.005, laton, seg=5)    # la cuchara clavada, parada
    p.box((0.031, -0.069, 0.262), (0.03, 0.008, 0.045), laton)
    p.cyl((0.09, 0.03, 0.02), 0.022, 0.045, vidrio, seg=8)
    _cone(p, (-0.02, 0.14, 0.02), 0.035, 0.05, 0.05, laton, seg=8)
    p.cyl((-0.02, 0.14, 0.066), 0.043, 0.006, ceniza, seg=8)
    for k, (dx, dy) in enumerate(((-0.02, 0.0), (0.012, 0.018), (0.012, -0.018))):
        h = 0.2 + 0.02 * k
        p.tube((-0.02 + dx, 0.14 + dy, 0.07), (-0.02 + dx * 1.6, 0.14 + dy * 1.6, h), 0.003, palo, seg=4)
        p.box((-0.02 + dx * 1.6, 0.14 + dy * 1.6, h + 0.004), (0.009, 0.009, 0.012), brasa)
    ob = p.build("Ofrenda")
    bake(ob, "Ofrenda", 128, align=True)
    return ob


# ================================================================== Paso 85: la pileta, decoracion inquietante

def teru_teru():
    """Un teru teru bozu (てるてる坊主), el muñequito de tela que se cuelga para que no llueva. Este va
    dado vuelta, cabeza abajo: asi se pide que SI llueva. El origen es el piolin, arriba."""
    tela = pmat("TelaTeru", (0.86, 0.86, 0.83), dirt=0.45, streak=0.35, wear=0.0, var=0.15)
    cinta = pmat("CintaTeru", (0.6, 0.1, 0.1), dirt=0.2)
    p = Part()
    p.tube((0, 0, 0), (0, 0, -0.1), 0.003, cinta, seg=4)
    _cone(p, (0, 0, -0.3), 0.03, 0.115, 0.19, tela, seg=8)                   # la pollera, abierta arriba
    p.cyl((0, 0, -0.315), 0.034, 0.018, cinta, seg=8)                        # el cuello atado
    _ico(p, (0, 0, -0.37), 0.062, tela, sub=2)                               # la cabeza, abajo
    ob = p.build("TeruTeru")
    bake(ob, "TeruTeru", 64, align=True)
    return ob


def pelota():
    """Una pelota de goma de escuela, roja y blanca, gastada. El origen es el centro."""
    roja = pmat("GomaRojaPelota", (0.72, 0.12, 0.1), dirt=0.35, streak=0.0, wear=0.3, var=0.15, ao=0.2)
    blanca = pmat("GomaBlancaPelota", (0.86, 0.84, 0.78), dirt=0.4, streak=0.0, wear=0.2, var=0.12, ao=0.2)
    p = Part()
    res = bmesh.ops.create_uvsphere(p.bm, u_segments=12, v_segments=8, radius=0.14)
    fs = p._faces(res["verts"])
    p.tag([f for f in fs if int((math.atan2(f.calc_center_median().y, f.calc_center_median().x) + math.pi) / (2 * math.pi) * 6 - 1e-4) % 2 == 0], roja)
    p.tag([f for f in fs if int((math.atan2(f.calc_center_median().y, f.calc_center_median().x) + math.pi) / (2 * math.pi) * 6 - 1e-4) % 2 == 1], blanca)
    ob = p.build("Pelota")
    bake(ob, "Pelota", 128, align=True)
    return ob


# ================================================================== Paso 86: el PC bang, decoracion inquietante

def campera_silla():
    """Una campera larga inflada (롱패딩) puesta en el respaldo de una silla gamer, cerrada, con las mangas
    colgando. De atras parece alguien sentado. La capucha va aparte (CapuchaSilla). Mira a +X, igual que
    SillaGamer, y se pone en la misma posicion."""
    tela = pmat("TelaCampera", (0.40, 0.38, 0.33), dirt=0.45, streak=0.15, wear=0.35, var=0.2)
    forro = pmat("ForroCampera", (0.32, 0.07, 0.08), dirt=0.3, wear=0.1)
    cierre = pmat("CierreCampera", (0.55, 0.55, 0.58), dirt=0.2, wear=0.4)
    p = Part()
    rot = Matrix.Rotation(math.radians(-10), 4, "Y")
    for k in range(6):                                                     # los rollos del inflado
        z = 0.6 + k * 0.128; w = 0.56 + (0.05 if k in (3, 4) else 0.0) - (0.1 if k == 5 else 0.0)
        p.box((-0.2 - (z - 0.55) * 0.15, 0, z), (0.34 - k * 0.012, w, 0.122), tela, rot)
    p.box((-0.03, 0, 0.88), (0.02, 0.05, 0.6), cierre, rot)
    p.box((-0.27, 0, 1.31), (0.2, 0.24, 0.07), forro, rot)                 # el cuello, vacio
    for s in (-1, 1):                                                      # las mangas
        for k in range(5):
            z = 1.16 - k * 0.12
            p.box((-0.24 + k * 0.035, s * (0.35 + 0.012 * k), z), (0.17 - k * 0.006, 0.15, 0.115), tela, Matrix.Rotation(math.radians(-14), 4, "Y"))
        p.box((-0.075, s * 0.41, 0.6), (0.11, 0.11, 0.035), forro)         # el puño: no hay mano
    ob = p.build("CamperaSilla")
    bevel(ob, 0.022, 30)
    bake(ob, "CamperaSilla", 256, align=True)
    return ob


def capucha_silla():
    """La capucha de la campera, armada como si hubiera una cabeza, con el borde de piel. El origen es la
    nuca: Unity la gira para que se incline. Mira a +X."""
    tela = bpy.data.materials.get("TelaCampera") or pmat("TelaCampera", (0.40, 0.38, 0.33), dirt=0.45, streak=0.15, wear=0.35, var=0.2)
    piel = pmat("PielCapucha", (0.5, 0.44, 0.36), dirt=0.3, wear=0.0, var=0.6)
    hueco = pmat("HuecoCapucha", (0.012, 0.012, 0.014), dirt=0.0, streak=0.0, wear=0.0, ao=0.0)
    p = Part()
    p.box2((-0.15, -0.14, 0.0), (0.08, 0.14, 0.27), tela)
    p.box2((-0.11, -0.115, 0.27), (0.05, 0.115, 0.31), tela)
    p.box2((-0.175, -0.1, 0.05), (-0.15, 0.1, 0.23), tela)
    p.box2((0.08, -0.105, 0.03), (0.084, 0.105, 0.24), hueco)              # adentro no hay nada
    for y in (-0.15, 0.108): p.box2((0.06, y, 0.0), (0.12, y + 0.042, 0.27), piel)
    p.box2((0.06, -0.15, 0.24), (0.12, 0.15, 0.29), piel)
    ob = p.build("CapuchaSilla")
    bevel(ob, 0.018, 30)
    bake(ob, "CapuchaSilla", 128, align=True)
    return ob


def caja_perdidos():
    """La caja de carton de los objetos perdidos, abierta (los celulares y el cartel los pone Unity)."""
    carton = pmat("CartonPerdidos", (0.62, 0.46, 0.28), dirt=0.4, streak=0.1, wear=0.4)
    adentro = pmat("AdentroPerdidos", (0.36, 0.26, 0.16), dirt=0.3)
    p = Part()
    p.box2((-0.2, -0.28, 0.0), (0.2, 0.28, 0.02), adentro)
    for y in (-0.28, 0.268): p.box2((-0.2, y, 0.0), (0.2, y + 0.012, 0.2), carton)
    for x in (-0.2, 0.188): p.box2((x, -0.28, 0.0), (x + 0.012, 0.28, 0.2), carton)
    p.box((-0.27, 0, 0.17), (0.16, 0.54, 0.008), carton, Matrix.Rotation(math.radians(-28), 4, "Y"))
    p.box((0, -0.35, 0.17), (0.38, 0.16, 0.008), carton, Matrix.Rotation(math.radians(24), 4, "X"))
    p.box((0, 0.35, 0.17), (0.38, 0.16, 0.008), carton, Matrix.Rotation(math.radians(-24), 4, "X"))
    ob = p.build("CajaPerdidos")
    bake(ob, "CajaPerdidos", 128, align=True)
    return ob


def torre_ramen():
    """Doce vasos de ramen vacios, apilados y torcidos."""
    vaso = pmat("VasoTorre", (0.85, 0.82, 0.75), dirt=0.45, streak=0.2, wear=0.2)
    rojo = pmat("BandaTorre", (0.75, 0.15, 0.1), dirt=0.3, wear=0.3)
    rnd = random.Random(86); p = Part(); x = y = 0.0
    for k in range(12):
        z = k * 0.045; _cone(p, (x, y, z), 0.04, 0.052, 0.1, vaso if k % 3 else rojo, seg=9)
        x += rnd.uniform(-0.007, 0.008); y += rnd.uniform(-0.007, 0.007)
    ob = p.build("TorreRamen")
    bake(ob, "TorreRamen", 128, align=True)
    return ob


# ================================================================== Paso 87: la azotea, decoracion inquietante

def tambor_papel():
    """El tacho de chapa donde se queman las ofrendas de papel, con agujeros por los que se ven las brasas."""
    chapa = pmat("ChapaTambor", (0.32, 0.22, 0.17), dirt=0.6, streak=0.5, wear=0.5, var=0.3)
    ceniza = pmat("CenizaTambor", (0.24, 0.23, 0.22), dirt=0.2, var=0.5)
    papel = pmat("PapelOfrenda", (0.86, 0.68, 0.24), dirt=0.3, wear=0.1, var=0.3)
    brasa = glow("LuzBrasaTambor", (1.0, 0.42, 0.1))
    rnd = random.Random(87); p = Part()
    p.cyl((0, 0, 0.0), 0.29, 0.72, chapa, seg=14)
    for z in (0.24, 0.48): p.cyl((0, 0, z), 0.305, 0.025, chapa, seg=14)
    p.cyl((0, 0, 0.72), 0.27, 0.01, ceniza, seg=14)
    for k in range(7):
        a = 2 * math.pi * k / 7; p.box((math.cos(a) * 0.29, math.sin(a) * 0.29, 0.12), (0.03, 0.06, 0.05), brasa, Matrix.Rotation(a, 4, "Z"))
    for k in range(9):
        a, r = rnd.uniform(0, 6.28), rnd.uniform(0, 0.2); p.box((math.cos(a) * r, math.sin(a) * r, 0.745), (0.05, 0.04, 0.025), brasa if k % 3 == 0 else ceniza, Matrix.Rotation(a, 4, "Z"))
    for k in range(6):                                                     # papelitos a medio quemar, y una pila al lado
        a = rnd.uniform(0, 6.28); p.box((math.cos(a) * 0.17, math.sin(a) * 0.17, 0.77), (0.11, 0.07, 0.004), papel, Matrix.Rotation(rnd.uniform(-0.6, 0.6), 4, "Y") @ Matrix.Rotation(a, 4, "Z"))
    for k in range(5): p.box((0.02 * k, -0.5 + 0.01 * k, 0.012 + 0.022 * k), (0.2, 0.13, 0.02), papel, Matrix.Rotation(0.1 * k, 4, "Z"))
    ob = p.build("TamborPapel")
    bake(ob, "TamborPapel", 256, align=True)
    return ob


def _chico_papel(name, tunica, borde):
    """Un chico de papel (de los que se queman para acompañar a los muertos): tunica acampanada, cuello
    blanco, mangas y una cabeza cuadrada. La cara la pone Unity. 92 cm. Mira a +X."""
    t = pmat("Tunica" + name, tunica, dirt=0.35, streak=0.3, wear=0.15, var=0.25)
    b = pmat("Borde" + name, borde, dirt=0.3, wear=0.2)
    blanco = pmat("PapelBlanco" + name, (0.92, 0.89, 0.83), dirt=0.25, streak=0.15, wear=0.0)
    negro = pmat("PeloPapel" + name, (0.05, 0.045, 0.055), dirt=0.1, wear=0.1)
    p = Part()
    _cone(p, (0, 0, 0.0), 0.19, 0.12, 0.6, t, seg=4)
    _cone(p, (0, 0, 0.0), 0.196, 0.19, 0.05, b, seg=4)
    p.box2((0.1, -0.02, 0.06), (0.135, 0.02, 0.58), b)
    p.box2((-0.07, -0.08, 0.6), (0.07, 0.08, 0.64), blanco)
    for s in (-1, 1):
        p.box((0.08, s * 0.14, 0.48), (0.2, 0.07, 0.08), t, Matrix.Rotation(math.radians(18), 4, "Y")); p.box((0.18, s * 0.1, 0.45), (0.05, 0.06, 0.05), blanco)
    p.box2((-0.1, -0.11, 0.64), (0.1, 0.11, 0.86), blanco)
    p.box2((-0.115, -0.12, 0.7), (0.06, 0.12, 0.9), negro)
    if name == "Nina":
        for s in (-1, 1): p.box((-0.02, s * 0.14, 0.88), (0.07, 0.06, 0.07), negro)          # los rodetes
    else: p.box2((-0.13, -0.13, 0.88), (0.1, 0.13, 0.93), b)               # el gorrito
    ob = p.build(name + "Papel")
    bake(ob, name + "Papel", 128, align=True)
    return ob


def nino_papel(): return _chico_papel("Nino", (0.2, 0.36, 0.66), (0.86, 0.7, 0.24))


def nina_papel(): return _chico_papel("Nina", (0.76, 0.16, 0.26), (0.9, 0.76, 0.3))


# ================================================================== Paso 89: la remerita de la secadora

def remera_doblada():
    """La remerita amarilla doblada, como se la sostiene para mirarla (se ve muy de cerca). Mira a +X, parada:
    el cuello arriba. La chapita (la cara la pone Unity) va cosida abajo a la derecha, con hilo rojo."""
    tela = pmat("TelaRemerita", (0.93, 0.76, 0.2), dirt=0.3, streak=0.1, wear=0.25, var=0.22, dirt_rgb=(0.5, 0.36, 0.1))
    costura = pmat("CosturaRemerita", (0.78, 0.58, 0.12), dirt=0.2, wear=0.1)
    adentro = pmat("AdentroRemerita", (0.55, 0.4, 0.08), dirt=0.2)
    laton = pmat("LatonChapita", (0.66, 0.52, 0.27), dirt=0.4, wear=0.6)
    hilo = pmat("HiloChapita", (0.72, 0.1, 0.1), dirt=0.1)
    p = Part()
    p.box2((-0.02, -0.13, -0.14), (0.0, 0.13, 0.14), tela)                 # dos capas de tela, un poco corridas
    p.box2((-0.032, -0.122, -0.147), (-0.018, 0.126, 0.132), tela)
    for s in (-1, 1):                                                      # las mangas, dobladas hacia adelante
        p.box((0.004, s * 0.108, 0.07), (0.012, 0.055, 0.13), tela, Matrix.Rotation(math.radians(s * 7), 4, "X"))
        p.box((0.006, s * 0.1, 0.006), (0.013, 0.055, 0.008), costura, Matrix.Rotation(math.radians(s * 7), 4, "X"))
    for k in range(7):                                                     # el cuello redondo
        a0, a1 = math.pi * (1 + k / 7), math.pi * (1 + (k + 1) / 7); am = (a0 + a1) / 2
        p.box((0.004, math.cos(am) * 0.052, 0.142 + math.sin(am) * 0.05), (0.014, 0.028, 0.012), costura, Matrix.Rotation(am + math.pi / 2, 4, "X"))
    p.box2((-0.012, -0.046, 0.1), (0.002, 0.046, 0.1405), adentro)
    p.box2((0.0, -0.128, -0.14), (0.003, 0.128, -0.128), costura)          # el dobladillo
    p.box2((0.004, 0.012, -0.112), (0.01, 0.092, -0.012), laton)           # la chapita: 8 x 10 cm (Y+ es la derecha, vista de frente)
    p.box((0.008, 0.052, -0.012), (0.004, 0.005, 0.03), hilo); p.box((0.008, 0.047, 0.004), (0.004, 0.022, 0.004), hilo, Matrix.Rotation(0.4, 4, "X"))
    ob = p.build("RemeraDoblada")
    bevel(ob, 0.004, 30)
    bake(ob, "RemeraDoblada", 256, align=True)
    return ob


MODELS = [("Lavarropas", lavarropas), ("Secadora", secadora), ("SillasFila", sillas), ("MesaDoblar", mesa),
          ("Lata", lata), ("TuboTecho", tubo), ("ExpendedoraJabon", expendedora),
          ("ParadaColectivo", parada), ("Farola", farola), ("Colectivo", colectivo),
          ("Furin", furin), ("Media", media), ("Charco", charco), ("Pisada", pisada),   # Paso 76
          ("MaquinaBebidas", maquina_bebidas),                                          # Paso 77
          ("Arbol", arbol), ("Montanas", montanas), ("Silueta", silueta), ("Llave", llave),  # Paso 78
          ("SillaBanero", silla_banero), ("BloqueLargada", bloque_largada), ("Escalerilla", escalerilla),
          ("SofaKaraoke", sofa_karaoke), ("MesaKaraoke", mesa_karaoke), ("Pandereta", pandereta),  # Paso 79
          ("Parlante", parlante), ("FreezerHelados", freezer_helados),
          ("TanqueAgua", tanque_agua), ("Antena", antena), ("Camiseta", camiseta), ("Toalla", toalla),  # Paso 80
          ("MacetaTelgopor", maceta_telgopor), ("SillaPlastico", silla_plastico),
          ("PuestoPC", puesto_pc), ("SillaGamer", silla_gamer), ("VasoRamen", vaso_ramen),  # Paso 81
          ("Banquito", banquito), ("Balde", balde), ("Canasta", canasta),                    # Paso 82
          ("MaquinaGarra", maquina_garra), ("ConejoPeluche", conejo_peluche), ("Paraguero", paraguero),  # Paso 84
          ("RackMicrofonos", rack_microfonos), ("Torta", torta), ("Gorrito", gorrito), ("Globo", globo), ("Ofrenda", ofrenda),
          ("TeruTeru", teru_teru), ("Pelota", pelota),                                   # Paso 85
          ("CamperaSilla", campera_silla), ("CapuchaSilla", capucha_silla), ("CajaPerdidos", caja_perdidos), ("TorreRamen", torre_ramen),  # Paso 86
          ("TamborPapel", tambor_papel), ("NinoPapel", nino_papel), ("NinaPapel", nina_papel),     # Paso 87
          ("RemeraDoblada", remera_doblada)]                                             # Paso 89

# Paso 70: con {"LIB_ONLY": True} solo define las funciones (las usa hornear_modelos_viejos.py).
if not globals().get("LIB_ONLY"):
    if bpy.context.object and bpy.context.object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    clear_scene()
    for name, fn in MODELS:
        if not wanted(name): continue
        ob = fn()
        if globals().get("EXPORT", True): export(ob)
    print("listo")
