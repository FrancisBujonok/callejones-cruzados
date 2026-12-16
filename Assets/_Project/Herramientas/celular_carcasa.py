# Paso 54: la carcasa del celular de mamá, renderizada de frente para usarla como imagen en la interfaz.
# Correr en Blender (Scripting > Abrir > Ejecutar). Empieza un archivo vacío: guardá antes lo que tengas.
#
# Medidas en "pixeles de interfaz" / 100: el celular mide 340 x 680 (como en el prototipo), con un
# borde de 12 alrededor de la pantalla. La imagen sale de 800 x 1480 px (2 px por unidad de interfaz)
# y tiene 30 unidades de margen alrededor del celular, para los botones de los costados y la sombra.
import bpy, bmesh, math, os

OUT = os.path.expanduser(r"~\Documents\Callejones\Callejones-Cruzados\Assets\_Project\Textures\UI\UI_Cel_Carcasa.png")

W, H, D = 3.40, 6.80, 0.18      # el cuerpo
R = 0.38                        # radio de las esquinas del cuerpo
BEZ, RS = 0.12, 0.28            # borde de la pantalla y radio de sus esquinas
MARGIN = 0.30

bpy.ops.wm.read_homefile(use_empty=True)
scene = bpy.context.scene


def rounded_rect(w, h, r, seg=14):
    pts = []
    for cx, cy, a0 in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        for i in range(seg + 1):
            a = math.radians(a0 + 90 * i / seg)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def slab(name, w, h, r, z0, z1, bevel, mat):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    vs = [bm.verts.new((x, y, z0)) for x, y in rounded_rect(w, h, r)]
    face = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[face])
    for v in ext["geom"]:
        if isinstance(v, bmesh.types.BMVert):
            v.co.z = z1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    if bevel > 0:
        m = ob.modifiers.new("Bisel", "BEVEL")
        m.width = bevel
        m.segments = 4
        m.limit_method = "ANGLE"
        m.angle_limit = math.radians(50)
    for p in me.polygons:
        p.use_smooth = True
    ob.data.materials.append(mat)
    return ob


def material(name, color, rough, metal=0.0, noise=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if noise > 0:
        # rayones y mugre: la aspereza cambia un poco de un lado a otro
        n = nt.nodes.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = 38
        n.inputs["Detail"].default_value = 9
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["To Min"].default_value = rough - noise
        mr.inputs["To Max"].default_value = rough + noise
        nt.links.new(n.outputs["Fac"], mr.inputs["Value"])
        nt.links.new(mr.outputs["Result"], b.inputs["Roughness"])
    return m


def lin(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


body_m = material("Carcasa", lin("#1c1d21"), 0.42, 0.15, 0.12)
edge_m = material("Marco", lin("#3a3c42"), 0.28, 0.7, 0.08)
glass_m = material("Vidrio", lin("#07080a"), 0.08)
dark_m = material("Agujero", lin("#020203"), 0.6)

# el marco (un poco mas grande y metalico) y el frente de plastico encima
slab("Marco", W, H, R, -D, -0.02, 0.05, edge_m)
slab("Frente", W - 0.04, H - 0.04, R - 0.02, -0.02, 0.0, 0.015, body_m)
slab("Pantalla", W - 2 * BEZ, H - 2 * BEZ, RS, 0.0, 0.004, 0.0, glass_m)

# botones de los costados: se ven porque asoman un poco de la silueta
def box(name, x, y, sx, sy, mat):
    # sin bpy.ops: asi funciona tambien desde afuera de la ventana de Blender
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    ob.location = (x, y, -D / 2)
    ob.scale = (sx, sy, D * 0.55)
    bev = ob.modifiers.new("Bisel", "BEVEL")
    bev.width = 0.012
    bev.segments = 3
    ob.data.materials.append(mat)
    return ob

box("Encendido", W / 2 + 0.015, 1.25, 0.05, 0.62, edge_m)
box("Volumen", -W / 2 - 0.015, 1.55, 0.05, 0.95, edge_m)

# el parlante de arriba y la camarita, sobre el borde
box("Parlante", 0, H / 2 - 0.055, 0.52, 0.035, dark_m).location.z = 0.002
cm = bpy.data.meshes.new("Camarita")
bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=0.03, radius2=0.03, depth=0.01)
bm.to_mesh(cm)
bm.free()
camarita = bpy.data.objects.new("Camarita", cm)
scene.collection.objects.link(camarita)
camarita.location = (0.42, H / 2 - 0.055, 0.003)
cm.materials.append(dark_m)

# luces: una grande arriba a la izquierda (como los faroles), un borde frio a la derecha
def area(name, loc, rot, size, energy, color):
    ld = bpy.data.lights.new(name, "AREA")
    l = bpy.data.objects.new(name, ld)
    scene.collection.objects.link(l)
    l.location = loc
    l.rotation_euler = rot
    l.data.size = size
    l.data.energy = energy
    l.data.color = color

area("Farol", (-4.5, 5.0, 6.0), (math.radians(-35), math.radians(-30), 0), 6.0, 1800, (1.0, 0.78, 0.55))
area("Borde", (6.0, -2.0, 2.0), (math.radians(20), math.radians(70), 0), 3.0, 700, (0.65, 0.75, 1.0))
area("Relleno", (0, -6, 4), (math.radians(55), 0, 0), 8.0, 250, (1.0, 0.9, 0.8))

world = bpy.data.worlds.new("Mundo")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.012, 0.01, 0.01, 1)
scene.world = world

cam_data = bpy.data.cameras.new("Camara")
cam_data.type = "ORTHO"
cam_data.ortho_scale = H + 2 * MARGIN
cam = bpy.data.objects.new("Camara", cam_data)
cam.location = (0, 0, 20)
scene.collection.objects.link(cam)
scene.camera = cam

scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
scene.render.resolution_x = int((W + 2 * MARGIN) * 200)
scene.render.resolution_y = int((H + 2 * MARGIN) * 200)
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "Standard"
scene.render.filepath = OUT
bpy.ops.render.render(write_still=True)
print("listo:", OUT, scene.render.resolution_x, scene.render.resolution_y)
