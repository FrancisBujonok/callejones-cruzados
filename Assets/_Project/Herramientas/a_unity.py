"""
Paso 92: pasa los modelos (npz) a FBX y las texturas a su tamaño final.

Uso: python a_unity.py <carpeta con los npz y las texturas> <carpeta Assets/_Project>
Orden completo: vehiculos.py, ruedas.py, dos_ruedas.py, auto_tapado.py, puesto_tapado.py y arboles.py dejan todo en una carpeta; este lo lleva al proyecto.
Cada FBX trae un objeto por parte: "Sedan" (la chapa), "Sedan_Faros" y "Sedan_Traseras"; "Scooter", "Scooter_Ruedas"...
"""
import bpy, sys, os, math, numpy as np
from PIL import Image
D, A = sys.argv[1] + "/", sys.argv[2]; MV, MA, TV, TA = [A + p for p in ("/Meshes/FotoFeria/Vehiculos", "/Meshes/FotoFeria/Arboles", "/Textures/FotoFeria/Vehiculos", "/Textures/FotoFeria/Arboles")]
for p in (MV, MA, TV, TA): os.makedirs(p, exist_ok=True)
AUTOS = ["Sedan", "Taxi", "Compacto", "Furgon", "Camioneta", "Colectivo"]
PARTES = {**{n: {0: "", 1: "_Faros", 2: "_Traseras"} for n in AUTOS}, "Scooter": {0: "", 1: "_Ruedas", 2: "_Faros", 3: "_Traseras"}, "ScooterReparto": {0: "", 1: "_Ruedas", 2: "_Faros", 3: "_Traseras"}}


PARTES.update({n: {0: "", 1: "_Soga"} for n in ("PuestoTapadoA", "PuestoTapadoB")})


def pieza(n, z, mats, nombre):
    """Una parte como malla de Blender (ejes: bx = -x, by = -z, bz = y; el exportador los deja como en Unity)."""
    F = [[int(i) for i in f if i >= 0] for f, m in zip(z["f"], z["mat"]) if int(m) in mats]
    if not F: return None
    us = sorted({i for f in F for i in f}); ix = {k: j for j, k in enumerate(us)}; v = z["v"][us]; v = np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1); F = [[ix[i] for i in f] for f in F]
    me = bpy.data.meshes.new(nombre); me.from_pydata(v.tolist(), [], F); uv = me.uv_layers.new(name="UVMap"); U = z["uv"][us]
    for l in me.loops: uv.data[l.index].uv = U[l.vertex_index]
    o = bpy.data.objects.new(nombre, me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    if "n" in z:                                                                        # arboles: normales y sombra propias
        N = z["n"][us]; N = np.stack([-N[:, 0], -N[:, 2], N[:, 1]], 1); C = z["col"][us]; ca = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        for l in me.loops: ca.data[l.index].color = tuple(C[l.vertex_index])
        for p in me.polygons: p.use_smooth = True
        me.normals_split_custom_set_from_vertices(N.tolist())
    else:
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.remove_doubles(threshold=0.0004); bpy.ops.object.mode_set(mode="OBJECT"); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(60 if "Tapado" in n else 35))
    o.select_set(False); return o


def fbx(n, carpeta, partes):
    bpy.ops.wm.read_factory_settings(use_empty=True); z = dict(np.load(D + n + ".npz")); obs = [o for o in (pieza(n, z, {m}, n + s) for m, s in partes.items()) if o]
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.export_scene.fbx(filepath=f"{carpeta}/{n}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, path_mode="STRIP", colors_type="LINEAR")
    print(n, [(o.name, len(o.data.polygons)) for o in obs])


for n in AUTOS + ["Scooter", "ScooterReparto", "PuestoTapadoA", "PuestoTapadoB"]: fbx(n, MV, PARTES[n])
for n in ["Rueda_auto", "Rueda_chapa", "Rueda_furgon", "Rueda_reparto", "Rueda_colectivo", "BiciA", "BiciB", "BiciC", "AutoTapado"]: fbx(n, MV, {0: ""})
for n in ["ArbolA", "ArbolB", "ArbolC"]: fbx(n, MA, {0: "_Tronco", 1: "_Hojas"})
fbx("Arbusto", MA, {1: ""})
for n in ["Auto_" + a for a in AUTOS] + ["Auto_Ruedas", "Scooter"]:
    Image.open(D + n + ".png").convert("RGB").save(f"{TV}/{n}.jpg", quality=92); m = Image.open(D + n + "_m.png").convert("RGB"); m.resize((m.width // 2, m.height // 2), Image.BOX).save(f"{TV}/{n}_m.png", optimize=True)
Image.open(D + "Bici.png").save(TV + "/Bici.png", optimize=True); Image.open(D + "Bici_m.png").convert("RGB").save(TV + "/Bici_m.png"); Image.open(D + "Auto_Luces.png").convert("RGB").save(TV + "/Auto_Luces.jpg", quality=92)
Image.open(D + "Arbol_Corteza.jpg").save(TA + "/Arbol_Corteza.jpg", quality=92); h = Image.open(D + "Arbol_Hojas.png"); h.resize((1024, 1024), Image.LANCZOS).save(TA + "/Arbol_Hojas.png", optimize=True)
