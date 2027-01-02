"""
Paso 92: un auto tapado con una lona. La lona es una simulacion de tela de Blender: cae sobre el sedan y se acomoda sola.

Uso: python auto_tapado.py <carpeta con Sedan.npz>     (necesita el paquete bpy, o correrlo desde Blender)
"""
import bpy, sys, math, numpy as np
D = sys.argv[1]; bpy.ops.wm.read_factory_settings(use_empty=True); z = np.load(D + "/Sedan.npz")
U = lambda v: np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1)
me = bpy.data.meshes.new("auto"); me.from_pydata(U(z["v"]).tolist(), [], [[int(i) for i in f if i >= 0] for f in z["f"]]); auto = bpy.data.objects.new("auto", me); bpy.context.collection.objects.link(auto)
for x, y, zz in z["ruedas"]:
    for s in (1, -1): bpy.ops.mesh.primitive_cylinder_add(radius=0.31, depth=0.2, location=(-s * x, -zz, 0.31), rotation=(0, math.radians(90), 0)); o = bpy.context.object; o.modifiers.new("c", "COLLISION"); o.collision.thickness_outer = 0.012
auto.modifiers.new("c", "COLLISION"); auto.collision.thickness_outer = 0.012; auto.collision.cloth_friction = 12
bpy.ops.mesh.primitive_plane_add(size=40); p = bpy.context.object; p.modifiers.new("c", "COLLISION"); p.collision.thickness_outer = 0.01; p.collision.cloth_friction = 40
bpy.ops.mesh.primitive_grid_add(x_subdivisions=92, y_subdivisions=150, size=1, location=(0.03, 0.02, 1.62)); t = bpy.context.object; t.scale = (3.55, 5.75, 1); bpy.ops.object.transform_apply(scale=True)
m = t.modifiers.new("tela", "CLOTH"); c = m.settings; c.quality = 8; c.mass = 0.5; c.tension_stiffness = 30; c.compression_stiffness = 30; c.shear_stiffness = 12; c.bending_stiffness = 1.2; c.air_damping = 2; m.collision_settings.distance_min = 0.012; m.collision_settings.collision_quality = 3; m.collision_settings.use_self_collision = True; m.collision_settings.self_distance_min = 0.008; m.point_cache.frame_end = 75
for f in range(1, 76): bpy.context.scene.frame_set(f)
dg = bpy.context.evaluated_depsgraph_get(); lona = bpy.data.meshes.new_from_object(t.evaluated_get(dg)); o = bpy.data.objects.new("lona", lona); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
v = np.empty(len(lona.vertices) * 3); lona.vertices.foreach_get("co", v); v = v.reshape(-1, 3)
d = o.modifiers.new("d", "DECIMATE"); d.ratio = 0.24; bpy.ops.object.modifier_apply(modifier="d"); lona = o.data
v = np.array([p.co[:] for p in lona.vertices]); uv = lona.uv_layers.active.data; F = [list(p.vertices) for p in lona.polygons]; V, W, G = [], [], []
for p in lona.polygons:
    i = len(V); G.append([i + k for k in range(len(p.vertices))] + [-1] * (16 - len(p.vertices)))
    for l in p.loop_indices: q = lona.vertices[lona.loops[l].vertex_index].co; V.append((-q[0], q[2], -q[1])); W.append(tuple(uv[l].uv))
np.savez(D + "/AutoTapado.npz", v=np.array(V), uv=np.array(W), f=np.array(G), mat=np.zeros(len(G), int), largo=4.6, alto=1.45); print("AutoTapado", sum(len([k for k in g if k >= 0]) - 2 for g in G), "alto", max(q[1] for q in V))
