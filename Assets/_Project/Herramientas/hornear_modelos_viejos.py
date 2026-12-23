# Paso 70: pasa al estilo nuevo (textura horneada, Paso 69) los modelos que ya estaban en el juego.
#
# No rehace la geometria: abre cada FBX tal como estaba, cambia cada material de color plano por un
# material de mugre (pmat de modelos_horneados.py) del mismo color, le bisela los bordes, hornea todo
# en Horneado_<Modelo>.png y vuelve a exportar el FBX en el mismo lugar. Asi sirve tambien para los
# modelos del Paso 64 que no tienen script (vasos, cuencos, mesitas, el celular...).
#
# La primera vez guarda el FBX original en <proyecto>/ModelosOriginales/ (afuera de Assets, Unity no
# lo ve). Las veces siguientes parte de ese original: se puede correr las veces que haga falta.
#
# Uso, en la consola de Python de Blender:
#   exec(open(r"<proyecto>/Assets/_Project/Herramientas/hornear_modelos_viejos.py").read(), {"ONLY": ["Bicicleta"]})
# Sin ONLY hace todos los de MODELOS.
#
# Materiales especiales:
# - Los que empiezan con "Luz" o "Cartel" no se hornean (en Unity brillan).
# - TINTES: los que Unity tiñe con otro color (el toldo de cada puesto, el papel del farolito) se
#   hornean aparte, en gris claro, como Horneado_<Modelo>_<Parte>: Unity multiplica el color encima.
import bpy, os, re, shutil, math

PROJ = r"C:\Users\franc\Documents\Callejones\Callejones-Cruzados\Assets\_Project"
LIB = os.path.join(PROJ, "Herramientas", "modelos_horneados.py")
ORIG = os.path.normpath(os.path.join(PROJ, "..", "..", "ModelosOriginales"))
ONLY = globals().get("ONLY")

lib = {"LIB_ONLY": True, "__name__": "lib"}
exec(open(LIB, encoding="utf-8").read(), lib)
pmat, glow, bevel, export, select_only = lib["pmat"], lib["glow"], lib["bevel"], lib["export"], lib["select_only"]
sc, MESH, TEX = lib["sc"], lib["MESH"], lib["TEX"]

# modelo: (tamaño de la textura, bisel en metros o 0 para no biselar)
MODELOS = {
    "Bicicleta": (256, 0), "Moto": (256, 0.006), "Auto": (512, 0.01), "Taxi": (512, 0.01),
    "Escoba": (128, 0.003), "AireAcondicionado": (256, 0.008), "Olla": (128, 0.004),
    "Taburete": (128, 0.004), "Registradora": (128, 0.005),
    "Cama": (256, 0.006), "Mesita": (128, 0.004), "Pava": (128, 0.003), "Tele": (256, 0.006),
    "Ventilador": (128, 0.003), "Pantuflas": (128, 0.004),
    "PuestoTapado": (256, 0.008), "Farolito": (128, 0),
    "Cuenco": (128, 0), "BotellaSoju": (128, 0), "Vaso": (128, 0), "MesaPlastico": (128, 0.005),
    "TablaCortar": (128, 0.003), "Cuchillo": (64, 0), "Cigarrillo": (64, 0), "Celular": (64, 0.002),
}
# parte que Unity tiñe -> nombre de la parte en el material horneado aparte
TINTES = {"PuestoTapado": {"ToldoColor": "Toldo"}, "Farolito": {"Farolito": "Papel"}}


def params(name):
    """Cuanta mugre lleva cada material, segun su nombre (los nombres de modelos_edificio.py)."""
    n = name.lower()
    if any(k in n for k in ("negro", "goma", "neum", "brasa")): return dict(dirt=0.25, streak=0.1, wear=0.35)
    if any(k in n for k in ("cromo", "metal", "cuchillo", "olla")): return dict(dirt=0.35, streak=0.25, wear=0.6)
    if any(k in n for k in ("pintura", "carroceria", "chapa")): return dict(dirt=0.45, streak=0.5, wear=0.4)
    if any(k in n for k in ("madera", "mango", "tabla")): return dict(dirt=0.45, streak=0.15, wear=0.5)
    if any(k in n for k in ("sabana", "frazada", "asiento", "cerdas", "lona", "toldo", "cuerda", "pantufla", "papel", "farolito")):
        return dict(dirt=0.35, streak=0.12, wear=0.12)
    if any(k in n for k in ("vidrio", "pantalla", "caldo", "soju", "vaso")): return dict(dirt=0.2, streak=0.2, wear=0.1, ao=0.4)
    return dict(dirt=0.42, streak=0.25, wear=0.28)


def base_color(m):
    """El color con que se exporto el material (el numero que tenia en modelos_edificio.py)."""
    if m.node_tree:
        for n in m.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                c = n.inputs["Base Color"].default_value
                return (c[0], c[1], c[2])
    c = m.diffuse_color
    return (c[0], c[1], c[2])


def clean(name): return re.sub(r"\.\d+$", "", name)


def reset():
    for o in list(sc.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.outliner.orphans_purge(do_recursive=True)


def bake_object(ob, model, size, bev):
    """Hornea un objeto (una malla): una textura principal y, si tiene partes que se tiñen, una
    por cada una. Los 'Luz'/'Cartel' quedan como estaban."""
    tint = TINTES.get(model, {})
    tex_main = "Horneado_" + (model if ob.name == model else ob.name)
    slot_kind, new_mats = [], {}
    for i, m in enumerate(ob.data.materials):
        n = clean(m.name)
        if n.startswith("Luz") or n.startswith("Cartel"):
            g = glow(n, base_color(m)); ob.data.materials[i] = g; slot_kind.append(("keep", n)); continue
        # antes Unity teñia el "Hormigon" (gris) con este color y quedaba mas oscuro: un poco menos de brillo
        rgb = (0.86, 0.86, 0.84) if n in tint else tuple(min(1.0, c * 0.85) for c in base_color(m))
        key = "PM_" + n
        if key not in new_mats: new_mats[key] = pmat(key, rgb, **params(n))
        ob.data.materials[i] = new_mats[key]
        slot_kind.append(("tint", tint[n]) if n in tint else ("main", None))
    if bev > 0: bevel(ob, bev, 40)
    # UV y una imagen por destino
    select_only(ob)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.03, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    images = {}
    def image(name):
        if name not in images:
            old = bpy.data.images.get(name)
            if old: bpy.data.images.remove(old)
            images[name] = bpy.data.images.new(name, size, size, alpha=False)
        return images[name]
    for i, m in enumerate(ob.data.materials):
        kind, part = slot_kind[i]
        target = image(tex_main) if kind == "main" else image(tex_main + "_" + part) if kind == "tint" else image("_descarte")
        nt = m.node_tree
        node = nt.nodes.get("BakeTarget") or nt.nodes.new("ShaderNodeTexImage")
        node.name = "BakeTarget"; node.image = target; nt.nodes.active = node
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, margin=4, use_clear=True)
    baked = {}
    for name, img in images.items():
        if name == "_descarte": continue
        img.filepath_raw = os.path.join(TEX, name + ".png"); img.file_format = "PNG"; img.save()
        bm = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        try: bm.use_nodes = True
        except Exception: pass
        t = bm.node_tree.nodes.get("Imagen") or bm.node_tree.nodes.new("ShaderNodeTexImage")
        t.name = "Imagen"; t.image = img; t.interpolation = "Closest"
        p = bm.node_tree.nodes.get("Principled BSDF")
        if p: bm.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
        baked[name] = bm
        print("  horneado:", name)
    for i in range(len(ob.data.materials)):
        kind, part = slot_kind[i]
        if kind == "main": ob.data.materials[i] = baked[tex_main]
        elif kind == "tint": ob.data.materials[i] = baked[tex_main + "_" + part]


def do(model):
    size, bev = MODELOS[model]
    src = os.path.join(MESH, model + ".fbx")
    os.makedirs(ORIG, exist_ok=True)
    keep = os.path.join(ORIG, model + ".fbx")
    if not os.path.exists(keep):
        shutil.copy2(src, keep)                       # el original, una sola vez
    reset()
    bpy.ops.import_scene.fbx(filepath=keep, axis_forward="-Z", axis_up="Y", bake_space_transform=True)
    roots = [o for o in sc.objects if o.parent is None and o.type == "MESH"]
    if not roots:
        print("SIN MALLA:", model); return
    root = roots[0]; root.name = model
    for o in [root] + list(root.children_recursive):
        if o.type == "MESH" and len(o.data.materials) > 0:
            bake_object(o, model, size, bev)
    for o in list(sc.objects):                        # lo que trajo el FBX y no es malla (vacios)
        if o.type != "MESH" and not o.children: bpy.data.objects.remove(o, do_unlink=True)
    export(root)


if bpy.context.object and bpy.context.object.mode != "OBJECT":
    bpy.ops.object.mode_set(mode="OBJECT")
for name in MODELOS:
    if ONLY is None or name in ONLY:
        print(name)
        do(name)
print("listo")
