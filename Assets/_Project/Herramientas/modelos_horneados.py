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
import bpy, bmesh, math, os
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
        if not m.name.startswith("Luz"): ob.data.materials[i] = baked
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
    """Paso 73: el colectivo que pasa por la calle nevada y no frena. Uno de esos de ciudad del
    norte (Ulan Bator, Harbin): crema con la pollera turquesa, oxido y barro de nieve abajo, nieve en
    el techo, las ventanas prendidas (luz fria, adentro no hay nadie, ni el chofer). 10.4 m.
    Las ventanas, los faros y el cartel son 'Luz...'/'Cartel...': en Unity brillan. Las puertas van
    del lado -Y (en Unity, con yaw 180, quedan del lado de la parada)."""
    L, W = 10.4, 2.5
    X, Y = L / 2, W / 2
    crema = pmat("CremaColectivo", (0.80, 0.78, 0.68), dirt=0.5, streak=0.6, wear=0.35)
    turq = pmat("PolleraColectivo", (0.16, 0.42, 0.45), dirt=0.8, streak=0.5, wear=0.4, dirt_rgb=(0.25, 0.22, 0.18))
    techo = pmat("TechoColectivo", (0.70, 0.70, 0.66), dirt=0.6, streak=0.3)
    nieve = pmat("NieveColectivo", (0.86, 0.88, 0.92), dirt=0.05, streak=0.0, wear=0.0, ao=0.25)
    negro = pmat("NegroColectivo", (0.08, 0.08, 0.08), dirt=0.3, wear=0.4)
    goma = pmat("GomaColectivo", (0.05, 0.05, 0.05), dirt=0.4, wear=0.2)
    puerta = pmat("PuertaColectivo", (0.30, 0.32, 0.33), dirt=0.5, streak=0.3, wear=0.5)
    chapa = pmat("ChapaColectivo", (0.85, 0.85, 0.80), dirt=0.3)
    ventana = glow("LuzVentanaColectivo", (0.80, 0.92, 0.84))
    faro = glow("LuzFaroColectivo", (1.0, 0.95, 0.8))
    roja = glow("LuzRoja", (0.9, 0.1, 0.05))
    cartel = glow("CartelColectivo", (1.0, 0.6, 0.15))
    p = Part()
    # La chapa es una "cascara" de 12 cm alrededor de un nucleo hundido: asi las ventanas quedan al
    # ras de los parantes y no hay chapa justo detras de ellas (con chapa a 1-3 cm, la profundidad
    # del shader PS1 peleaba y en Unity se veia la chapa en vez de la ventana prendida).
    T = 0.12
    p.box2((-X + T, -Y + T, 0.35), (X - T, Y - T, 2.95), crema)      # nucleo (no se ve)
    xs = [-4.7, -3.3, -1.9, -0.5, 0.9, 2.3, 3.5]
    doors = [(-0.45, 0.45), (3.65, 4.55)]                            # del lado -Y
    for side in (-1, 1):
        yo, yi = (Y - T, Y) if side == 1 else (-Y, -Y + T)           # la capa de afuera
        yg = (Y - 0.03, Y) if side == 1 else (-Y, -Y + 0.03)         # el vidrio, al ras
        cuts = doors if side == -1 else []

        wells = [(-4.02, -2.78), (2.78, 4.02)]                       # los huecos de las ruedas

        def band(z0, z1, m, holes):
            x = -X
            for d0, d1 in sorted(holes) + [(X, X)]:
                if d0 > x: p.box2((x, yo, z0), (d0, yi, z1), m)
                x = max(x, d1)
        band(0.35, 0.96, turq, cuts + wells)                         # pollera (con los huecos)
        band(0.96, 1.05, turq, cuts)
        band(1.05, 1.45, crema, cuts)                                # abajo de las ventanas
        for w0, w1 in wells:                                         # el arco negro de cada rueda
            p.box2((w0, yo, 0.9), (w1, yi, 0.96), negro)
        p.box2((-X, yo, 2.55), (X, yi, 2.95), crema)                 # arriba de las ventanas
        p.box2((-X, yo, 1.45), (xs[0] + 0.06, yi, 2.55), crema)      # las puntas
        p.box2((xs[-1] - 0.06, yo, 1.45), (X, yi, 2.55), crema) if side == 1 else None
        for x in xs[1:-1]:                                           # parantes
            p.box2((x - 0.06, yo, 1.45), (x + 0.06, yi, 2.55), crema)
        for a, b in zip(xs, xs[1:]):
            if side == -1 and a == -0.5:                             # puerta del medio + relleno
                p.box2((0.45, yo, 1.45), (b - 0.06, yi, 2.55), crema)
                continue
            p.box2((a + 0.06, yg[0], 1.45), (b - 0.06, yg[1], 2.55), ventana)
        if side == -1:                                               # el tramo de la puerta de adelante
            p.box2((xs[-1] - 0.06, yo, 1.45), (3.65, yi, 2.55), crema)
            p.box2((4.55, yo, 1.45), (X, yi, 2.55), crema)
            for d0, d1 in doors:                                     # las puertas, con su ventana al ras
                p.box2((d0, yo, 0.4), (d1, yi, 1.4), puerta)
                p.box2((d0, yo, 1.4), (d0 + 0.07, yi, 2.55), puerta)
                p.box2((d1 - 0.07, yo, 1.4), (d1, yi, 2.55), puerta)
                p.box2((d0 + 0.07, yg[0], 1.4), (d1 - 0.07, yg[1], 2.55), ventana)
    # adelante: parabrisas al ras; atras: la luneta
    p.box2((X - T, -Y, 0.35), (X, Y, 1.3), crema)
    p.box2((X - T, -Y, 2.55), (X, Y, 2.95), crema)
    p.box2((X - 0.03, -Y + T, 1.3), (X, Y - T, 2.55), ventana)
    p.box2((-X, -Y, 0.35), (-X + T, Y, 1.6), crema)
    p.box2((-X, -Y, 2.5), (-X + T, Y, 2.95), crema)
    for y0, y1 in ((-Y, -Y + 0.25), (Y - 0.25, Y)):
        p.box2((-X, y0, 1.6), (-X + T, y1, 2.5), crema)
    p.box2((-X, -Y + 0.25, 1.6), (-X + 0.03, Y - 0.25, 2.5), ventana)
    p.box2((-X + 0.15, -Y + 0.05, 2.95), (X - 0.2, Y - 0.05, 3.05), techo)
    p.box2((-X + 0.4, -Y + 0.2, 3.05), (X - 0.6, Y - 0.2, 3.13), nieve)  # la nieve del techo
    for y in (-0.95, 0.95):                                          # faros y luces de atras (salen 6 cm)
        p.box2((X, y - 0.14, 0.62), (X + 0.06, y + 0.14, 0.82), faro)
        p.box2((-X - 0.06, y - 0.12, 0.7), (-X, y + 0.12, 0.98), roja)
    p.box2((X, -Y, 0.3), (X + 0.08, Y, 0.55), negro)                 # paragolpes
    p.box2((-X - 0.08, -Y, 0.3), (-X, Y, 0.55), negro)
    p.box2((X + 0.03, -0.26, 0.38), (X + 0.09, 0.26, 0.5), chapa)    # patente
    p.box2((X - 0.2, Y, 2.1), (X + 0.1, Y + 0.25, 2.4), negro)       # espejos
    p.box2((X - 0.2, -Y - 0.25, 2.1), (X + 0.1, -Y, 2.4), negro)
    for x in (-3.4, 3.4):
        for side in (-1, 1):
            y = side * (Y - 0.13)
            a = (x, y - 0.16, 0.48); b = (x, y + 0.16, 0.48)
            p.tube(a, b, 0.48, goma, seg=12)
            p.tube((x, y + side * 0.165, 0.48), (x, y + side * 0.17, 0.48), 0.25, chapa, seg=10)
    ob = p.build("Colectivo")
    bevel(ob, 0.015, 35)
    bake(ob, "Colectivo", 512, align=True)
    return ob


MODELS = [("Lavarropas", lavarropas), ("Secadora", secadora), ("SillasFila", sillas), ("MesaDoblar", mesa),
          ("Lata", lata), ("TuboTecho", tubo), ("ExpendedoraJabon", expendedora),
          ("ParadaColectivo", parada), ("Farola", farola), ("Colectivo", colectivo)]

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
