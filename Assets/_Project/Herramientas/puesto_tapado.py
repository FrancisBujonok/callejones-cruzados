"""
Paso 92: los puestos cerrados del final de la feria. Cuatro parantes, un mostrador y una lona que cae encima (simulacion de tela de
Blender, como en auto_tapado.py); despues, dos sogas que siguen la forma de la lona.

Uso: python puesto_tapado.py <carpeta de salida>     (necesita el paquete bpy, o correrlo desde Blender)
"""
import bpy, sys, math, numpy as np
from scipy.spatial import ConvexHull
D = sys.argv[1]


def puesto(nombre, seed, tam=(6.1, 5.2), giro=3.0):
    bpy.ops.wm.read_factory_settings(use_empty=True); r = np.random.default_rng(seed)
    def caja(c, s, rot=0.0):
        bpy.ops.mesh.primitive_cube_add(size=1, location=c, rotation=(0, 0, rot)); o = bpy.context.object; o.scale = s; bpy.ops.object.transform_apply(scale=True); o.modifiers.new("c", "COLLISION"); o.collision.thickness_outer = 0.015; o.collision.cloth_friction = 15
    for x in (-1.35, 1.35):
        for y in (-0.85, 0.85): caja((x, y, 0.98 + (0.07 if y > 0 else 0)), (0.07, 0.07, 1.96 + (0.14 if y > 0 else 0)))
    for y, h in ((-0.85, 1.96), (0.85, 2.10)): caja((0, y, h), (2.77, 0.07, 0.07))
    for x in (-1.35, -0.45, 0.45, 1.35): caja((x, 0, 2.03), (0.05, 1.7, 0.05))
    caja((0, -0.70, 0.47), (2.7, 0.5, 0.94)); caja((r.uniform(-0.8, 0.8), 1.05, 0.25), (0.6, 0.45, 0.5), 0.3)                         # el mostrador y un cajon atras
    bpy.ops.mesh.primitive_plane_add(size=30); p = bpy.context.object; p.modifiers.new("c", "COLLISION"); p.collision.thickness_outer = 0.01; p.collision.cloth_friction = 40
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=122, y_subdivisions=104, size=1, location=(r.uniform(-0.06, 0.06), r.uniform(-0.05, 0.05), 2.22), rotation=(0, 0, math.radians(giro))); t = bpy.context.object; t.scale = (*tam, 1); bpy.ops.object.transform_apply(scale=True, rotation=True)
    m = t.modifiers.new("tela", "CLOTH"); c = m.settings; c.quality = 7; c.mass = 0.45; c.tension_stiffness = 35; c.compression_stiffness = 35; c.shear_stiffness = 14; c.bending_stiffness = 1.6; c.air_damping = 2.5; m.collision_settings.distance_min = 0.014; m.collision_settings.collision_quality = 3; m.collision_settings.use_self_collision = True; m.collision_settings.self_distance_min = 0.010; m.point_cache.frame_end = 70
    for f in range(1, 71): bpy.context.scene.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get(); lona = bpy.data.meshes.new_from_object(t.evaluated_get(dg)); o = bpy.data.objects.new("lona", lona); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    v = np.array([q.co[:] for q in lona.vertices])
    for h in (0.70, 1.32):                                                                                                            # las sogas aprietan la lona: se hunde un poco ahi
        k = np.exp(-((v[:, 2] - h) / 0.10) ** 2) * (v[:, 2] > 0.1); v[:, 0] -= np.sign(v[:, 0]) * np.clip(np.abs(v[:, 0]) - 1.30, 0, 0.2) * k * 0.75; v[:, 1] -= np.sign(v[:, 1]) * np.clip(np.abs(v[:, 1]) - 0.85, 0, 0.25) * k * 0.75
    lona.vertices.foreach_set("co", v.ravel()); lona.update(); d = o.modifiers.new("d", "DECIMATE"); d.ratio = 0.072; bpy.ops.object.modifier_apply(modifier="d"); lona = o.data; w = np.array([q.co[:] for q in lona.vertices]); uv = lona.uv_layers.active.data
    V, W, G, M = [], [], [], []
    for p in lona.polygons:
        i = len(V); G.append([i + k for k in range(len(p.vertices))] + [-1] * (16 - len(p.vertices))); M.append(0)
        for l in p.loop_indices: q = lona.vertices[lona.loops[l].vertex_index].co; V.append((-q[0], q[2], -q[1])); W.append(tuple(uv[l].uv))
    for h in (0.70, 1.32):
        b = w[np.abs(w[:, 2] - h) < 0.16][:, :2]; hull = b[ConvexHull(b).vertices]; c = hull.mean(0); hull = c + (hull - c) * 1.012; n = len(hull)
        for a in range(n):
            p, q = hull[a], hull[(a + 1) % n]; e = (q - p) / max(1e-6, np.linalg.norm(q - p)); s = np.array([e[1], -e[0]])
            an = [[np.array([*(x + s * 0.011 * math.cos(g)), h + 0.011 * math.sin(g)]) for g in (0, 2.094, 4.189)] for x in (p, q)]
            for k in range(3):
                i = len(V); G.append([i, i + 1, i + 2, i + 3] + [-1] * 12); M.append(1)
                for x in (an[0][k], an[1][k], an[1][(k + 1) % 3], an[0][(k + 1) % 3]): V.append((-x[0], x[2], -x[1])); W.append((0.125, 0.125))
    np.savez(f"{D}/{nombre}.npz", v=np.array(V), uv=np.array(W), f=np.array(G), mat=np.array(M)); V = np.array(V); print(nombre, sum(len([k for k in g if k >= 0]) - 2 for g in G), V.min(0).round(2), V.max(0).round(2))


puesto("PuestoTapadoA", 1); puesto("PuestoTapadoB", 5, (5.8, 5.4), -5.0)
