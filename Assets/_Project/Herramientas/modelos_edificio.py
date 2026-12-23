# Paso 61: modelos low-poly del capitulo 3, hechos en Blender con Python (sin librerias de afuera).
# Uso: abrir Blender, pegar en el Text Editor y correr (Alt+P). Exporta a Meshes/Edificio/*.fbx.
#
# - Bicicleta: de paseo asiatica (tipo "mamachari" japonesa): cuadro abierto, canasto de alambre,
#   guardabarros, portaequipaje, timbre y pata. Referencia: las bicis de vecindario de Tokio y Taipei.
# - Moto: scooter de 110 cc como las de Taipei, Saigon o Bangkok: escudo delantero, piso plano,
#   asiento largo y baul atras.
# - Auto y Taxi: sedan chico; el taxi amarillo con el cartelito arriba (como los de Taipei).
# - Escoba: de paja, con mango de madera (para el que barre el pasillo).
# - AireAcondicionado: la unidad de afuera, con la rejilla del ventilador y el caño que baja.
# - Paso 62: Olla (con caldo y cucharon, para los barcitos), Taburete de plastico rojo (como los de
#   los puestos de Hanoi o Seul) y Registradora (la caja de la tienda 24 h).
# - Paso 65: lo de la habitacion 4B: Cama, Mesita, Pava (con dos tazas), Tele, Ventilador (con
#   Cabezal y Aspas como hijos) y Pantuflas.
# - Paso 68: la feria cerrada: PuestoTapado (toldo a rayas y lona azul) y Farolito (chochin).
#
# Paso 70: estos modelos ahora pasan por Herramientas/hornear_modelos_viejos.py (textura horneada,
# estilo nuevo). Si cambias la geometria de uno: exportalo aca, borra su copia en
# <proyecto>/ModelosOriginales/ y corre hornear_modelos_viejos.py con ONLY = [ese modelo].
#
# Ejes: X adelante, Z arriba. En Unity el frente queda mirando a -X (lo usa AtmosphereBuilder.Prop).
# Los nombres de los materiales importan: Unity los cambia por materiales PS1 del mismo color, y
# los que empiezan con "Luz" o "Cartel" brillan.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = os.path.join(os.path.dirname(bpy.data.filepath) or os.path.expanduser("~"), "Meshes_Edificio")
# Si se corre desde el proyecto, cambiar OUT por la carpeta Assets/_Project/Meshes/Edificio.

sc = bpy.data.scenes.get("CC_Props") or bpy.data.scenes.new("CC_Props")
bpy.context.window.scene = sc
for o in list(sc.collection.objects): bpy.data.objects.remove(o)

def mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    if b: b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = 0.7
    return m

class Part:
    """Una malla que se arma de a piezas (tubos, cajas, aros) y se guarda con sus materiales."""
    def __init__(self): self.bm = bmesh.new(); self.mats = []
    def tag(self, faces, m):
        if m not in self.mats: self.mats.append(m)
        for f in faces: f.material_index = self.mats.index(m)
    def _faces(self, verts): return {f for v in verts for f in v.link_faces}
    def tube(self, a, b, r, m, seg=6):
        a, b = Vector(a), Vector(b); d = b - a
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=d.length)
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=res['verts'])
        self.tag(self._faces(res['verts']), m)
    def box(self, c, s, m, rot=None):
        res = bmesh.ops.create_cube(self.bm, size=1)
        M = Matrix.Translation(Vector(c)) @ (rot or Matrix.Identity(4)) @ Matrix.Diagonal((*s, 1))
        bmesh.ops.transform(self.bm, matrix=M, verts=res['verts'])
        self.tag(self._faces(res['verts']), m)
    def torus(self, c, R, r, m, seg=14, rs=5):
        rings = [[self.bm.verts.new(Vector(c) + Vector(((R + r * math.cos(b)) * math.cos(a), r * math.sin(b), (R + r * math.cos(b)) * math.sin(a))))
                  for b in (2 * math.pi * j / rs for j in range(rs))] for a in (2 * math.pi * i / seg for i in range(seg))]
        faces = [self.bm.faces.new([rings[i][j], rings[(i + 1) % seg][j], rings[(i + 1) % seg][(j + 1) % rs], rings[i][(j + 1) % rs]])
                 for i in range(seg) for j in range(rs)]
        self.tag(faces, m)
    def disc(self, c, r, m, seg=12, thick=0.01):
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=thick)
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(Vector(c)) @ Matrix.Rotation(math.pi / 2, 4, 'X'), verts=res['verts'])
        self.tag(self._faces(res['verts']), m)
    def loft(self, sections, m):
        rings = [[self.bm.verts.new(Vector((x, y, z))) for y, z in pts] for x, pts in sections]
        n = len(rings[0])
        faces = [self.bm.faces.new([a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]]) for a, b in zip(rings, rings[1:]) for i in range(n)]
        faces += [self.bm.faces.new(list(reversed(rings[0]))), self.bm.faces.new(rings[-1])]
        self.tag(faces, m)
    def build(self, name):
        me = bpy.data.meshes.new(name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(me); self.bm.free()
        for m in self.mats: me.materials.append(m)
        ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob)
        return ob

negro = mat("Negro", (0.03, 0.03, 0.03)); cromo = mat("Cromo", (0.62, 0.64, 0.66))
pintura = mat("Pintura", (0.18, 0.32, 0.42)); asiento = mat("Asiento", (0.12, 0.09, 0.07))
luz = mat("Luz", (1.0, 0.95, 0.8)); vidrio = mat("Vidrio", (0.05, 0.07, 0.1)); roja = mat("LuzRoja", (0.7, 0.05, 0.04))
plastico = mat("Plastico", (0.75, 0.74, 0.7))

# ---- Bicicleta
p = Part(); R = 0.33
rear, front = Vector((-0.52, 0, R)), Vector((0.55, 0, R))
for c in (rear, front):
    p.torus(c, R - 0.02, 0.022, negro, seg=16); p.torus(c, R - 0.05, 0.008, cromo, seg=16, rs=3)
    for i in range(8):
        a = 2 * math.pi * i / 8
        p.tube(c, c + Vector((math.cos(a) * (R - 0.05), 0, math.sin(a) * (R - 0.05))), 0.003, cromo, seg=3)
    p.tube(c + Vector((0, -0.04, 0)), c + Vector((0, 0.04, 0)), 0.02, cromo)
bb, seat = Vector((-0.05, 0, 0.3)), Vector((-0.25, 0, 0.82))
headtop, headlow = Vector((0.36, 0, 0.92)), Vector((0.42, 0, 0.72))
p.tube(bb, seat + Vector((0, 0, -0.06)), 0.02, pintura); p.tube(bb, headlow, 0.024, pintura)
p.tube(bb + Vector((0.05, 0, 0.05)), headlow + Vector((-0.04, 0, 0.12)), 0.018, pintura); p.tube(headlow, headtop, 0.025, pintura)
for s in (-1, 1):
    p.tube(rear + Vector((0, s * 0.05, 0)), bb + Vector((0, s * 0.03, 0)), 0.012, pintura)
    p.tube(rear + Vector((0, s * 0.05, 0)), seat + Vector((0, s * 0.02, -0.12)), 0.011, pintura)
    p.tube(headlow + Vector((0, s * 0.03, 0)), front + Vector((0, s * 0.05, 0)), 0.013, cromo)
for c, a0, a1 in ((rear, 20, 160), (front, 25, 150)):
    pts = [c + Vector((math.cos(math.radians(a)) * (R + 0.03), 0, math.sin(math.radians(a)) * (R + 0.03))) for a in range(a0, a1 + 1, 15)]
    for a, b in zip(pts, pts[1:]): p.box((a + b) / 2, ((b - a).length + 0.01, 0.06, 0.008), cromo, rot=(b - a).to_track_quat('X', 'Z').to_matrix().to_4x4())
hb = headtop + Vector((0, 0, 0.08)); p.tube(headtop, hb, 0.015, cromo)
for s in (-1, 1):
    end = hb + Vector((-0.16, s * 0.27, 0.02))
    p.tube(hb, hb + Vector((0, s * 0.18, 0)), 0.012, cromo); p.tube(hb + Vector((0, s * 0.18, 0)), end, 0.012, cromo)
    p.tube(end, end + Vector((-0.1, s * 0.02, 0)), 0.018, negro)
p.tube(hb + Vector((0, 0.12, 0.01)), hb + Vector((0, 0.12, 0.04)), 0.02, cromo, seg=8)
p.box(seat, (0.26, 0.17, 0.06), asiento); p.tube(seat + Vector((0, 0, -0.03)), seat + Vector((0, 0, -0.12)), 0.014, cromo)
p.box(rear + Vector((0.02, 0, R + 0.1)), (0.38, 0.16, 0.015), cromo)
for s in (-1, 1): p.tube(rear + Vector((0.1, s * 0.07, R + 0.1)), rear + Vector((0, s * 0.06, 0.02)), 0.006, cromo)
bc = front + Vector((0.08, 0, R + 0.38))
for z in (-0.12, 0.08):
    for a, b in (((-0.14, -0.17), (0.14, -0.17)), ((0.14, -0.17), (0.14, 0.17)), ((0.14, 0.17), (-0.14, 0.17)), ((-0.14, 0.17), (-0.14, -0.17))):
        p.tube(bc + Vector((a[0], a[1], z)), bc + Vector((b[0], b[1], z)), 0.005, cromo, seg=3)
for i in range(7):
    for x in (-0.14, 0.14): p.tube(bc + Vector((x, -0.17 + i * 0.0567, -0.12)), bc + Vector((x, -0.17 + i * 0.0567, 0.08)), 0.003, cromo, seg=3)
p.box(bc + Vector((0, 0, -0.125)), (0.28, 0.34, 0.006), cromo)
p.tube(bc + Vector((-0.14, 0, -0.04)), headtop + Vector((0.01, 0, -0.02)), 0.008, cromo)
p.tube(bc + Vector((0.05, 0, -0.12)), front + Vector((0.02, 0, 0.02)), 0.006, cromo, seg=3)
p.disc(bb + Vector((0, 0.06, 0)), 0.09, cromo, thick=0.008)
for s in (-1, 1):
    end = bb + Vector((0.12 * s, s * 0.08, -0.08 * s))
    p.tube(bb + Vector((0, s * 0.07, 0)), end, 0.01, cromo, seg=4); p.box(end + Vector((0, s * 0.05, 0)), (0.09, 0.08, 0.02), negro)
p.tube(rear + Vector((0.12, 0.06, 0)), rear + Vector((0.22, 0.16, -R + 0.01)), 0.008, cromo, seg=4)
p.build("Bicicleta")

# ---- Moto scooter
def sec(w, z0, z1): return [(-w, z0), (w, z0), (w * 1.05, (z0 + z1) / 2), (w, z1), (-w, z1), (-w * 1.05, (z0 + z1) / 2)]
p = Part(); R = 0.2
for x in (-0.55, 0.6):
    p.torus((x, 0, R), R - 0.04, 0.045, negro); p.disc((x, 0, R), R - 0.07, cromo, seg=10, thick=0.06)
p.loft([(-0.75, sec(0.09, 0.42, 0.6)), (-0.55, sec(0.15, 0.3, 0.72)), (-0.25, sec(0.17, 0.3, 0.78)), (0.0, sec(0.12, 0.25, 0.7))], pintura)
p.box((0.12, 0, 0.27), (0.42, 0.26, 0.05), negro)
p.loft([(0.3, sec(0.17, 0.25, 0.85)), (0.42, sec(0.2, 0.3, 1.0)), (0.5, sec(0.16, 0.45, 1.05)), (0.56, sec(0.1, 0.62, 1.02))], pintura)
p.box((-0.33, 0, 0.82), (0.66, 0.26, 0.09), asiento); p.box((-0.7, 0, 0.98), (0.3, 0.3, 0.26), plastico)
p.tube((0.5, 0, 0.6), (0.62, 0, R), 0.03, cromo); p.tube((0.5, 0, 0.98), (0.47, 0, 1.12), 0.035, pintura)
p.box((0.48, 0, 1.12), (0.18, 0.2, 0.08), pintura); p.box((0.57, 0, 1.12), (0.02, 0.12, 0.05), luz)
for s in (-1, 1):
    p.tube((0.47, 0, 1.13), (0.42, s * 0.33, 1.15), 0.014, cromo); p.tube((0.42, s * 0.33, 1.15), (0.36, s * 0.42, 1.15), 0.022, negro)
    p.tube((0.48, s * 0.15, 1.18), (0.5, s * 0.22, 1.32), 0.008, cromo, seg=4); p.box((0.5, s * 0.23, 1.34), (0.02, 0.09, 0.06), cromo)
p.box((-0.78, 0, 0.6), (0.03, 0.14, 0.05), roja); p.box((0.66, 0, R + 0.16), (0.3, 0.12, 0.02), pintura)
p.tube((-0.15, 0.13, 0.25), (-0.05, 0.22, 0.02), 0.01, cromo, seg=4)
p.build("Moto")

# ---- Auto y taxi
def car(name, paint, taxi=False):
    p = Part(); body = mat("Carroceria_" + name, paint)
    S = lambda w, z0, z1, top: [(-w, z0), (w, z0), (w, z1), (w * top, z1 + 0.02), (-w * top, z1 + 0.02), (-w, z1)]
    p.loft([(-2.05, S(0.78, 0.35, 0.8, 0.9)), (-1.9, S(0.84, 0.3, 0.92, 0.95)), (1.6, S(0.84, 0.3, 0.9, 0.95)), (2.0, S(0.8, 0.35, 0.72, 0.9)), (2.1, S(0.74, 0.4, 0.62, 0.85))], body)
    C = lambda w, z0, z1: [(-w, z0), (w, z0), (w * 0.85, z1), (-w * 0.85, z1)]
    p.loft([(-1.25, C(0.8, 0.92, 0.95)), (-0.95, C(0.8, 0.92, 1.42)), (0.55, C(0.8, 0.92, 1.42)), (1.15, C(0.8, 0.92, 0.95))], vidrio)
    p.box((-0.2, 0, 1.43), (1.45, 1.36, 0.03), body)
    for x in (-0.95, 0.55):
        for s in (-1, 1): p.box((x, s * 0.75, 1.17), (0.06, 0.05, 0.5), body)
    for x in (-1.3, 1.3):
        for s in (-1, 1):
            c = Vector((x, s * 0.78, 0.32))
            res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=12, radius1=0.31, radius2=0.31, depth=0.2)
            bmesh.ops.transform(p.bm, matrix=Matrix.Translation(c) @ Matrix.Rotation(math.pi / 2, 4, 'X'), verts=res['verts'])
            p.tag(p._faces(res['verts']), negro); p.disc(c + Vector((0, s * 0.101, 0)), 0.17, cromo, seg=10, thick=0.01)
    for s in (-1, 1): p.box((2.1, s * 0.55, 0.6), (0.04, 0.22, 0.1), luz); p.box((-2.06, s * 0.6, 0.7), (0.03, 0.2, 0.1), roja)
    p.box((2.12, 0, 0.42), (0.04, 0.7, 0.1), cromo); p.box((-2.08, 0, 0.42), (0.04, 0.7, 0.1), cromo)
    p.box((2.12, 0, 0.52), (0.02, 0.3, 0.12), negro); p.box((-2.08, 0, 0.58), (0.02, 0.32, 0.12), plastico)
    if taxi: p.box((-0.2, 0, 1.53), (0.4, 0.22, 0.16), mat("CartelTaxi", (0.95, 0.9, 0.7)))
    p.build(name)
car("Auto", (0.8, 0.8, 0.78)); car("Taxi", (0.85, 0.72, 0.15), True)

# ---- Escoba y aire acondicionado
p = Part()
p.tube((0, 0, 0.18), (0, 0, 1.35), 0.013, mat("Mango", (0.55, 0.35, 0.2)))
p.box((0, 0, 0.14), (0.3, 0.06, 0.08), mat("BaseEscoba", (0.6, 0.12, 0.1)))
p.loft([(-0.15, [(-0.03, 0.1), (0.03, 0.1), (0.05, 0.0), (-0.05, 0.0)]), (0.15, [(-0.03, 0.1), (0.03, 0.1), (0.05, 0.0), (-0.05, 0.0)])], mat("Cerdas", (0.75, 0.62, 0.35)))
p.build("Escoba")
p = Part(); gris = mat("Maquina", (0.8, 0.8, 0.76))
p.box((0, 0, 0.3), (0.8, 0.3, 0.6), gris); p.disc((0.12, -0.151, 0.3), 0.22, negro, seg=16, thick=0.004)
for r in (0.08, 0.14, 0.2): p.torus((0.12, -0.155, 0.3), r, 0.006, cromo, seg=16, rs=3)
for i in range(6): p.box((-0.27, -0.152, 0.12 + i * 0.07), (0.18, 0.004, 0.02), negro)
for s in (-1, 1): p.box((s * 0.3, 0, -0.03), (0.06, 0.4, 0.06), cromo)
p.tube((0.4, 0.05, 0.4), (0.48, 0.05, 0.4), 0.015, cromo); p.tube((0.48, 0.05, 0.4), (0.48, 0.05, -0.5), 0.015, negro)
p.build("AireAcondicionado")

# ---- Paso 62: olla con caldo y cucharon, taburete de plastico rojo y caja registradora vieja
p = Part(); caldo = mat("Caldo", (0.55, 0.32, 0.12))
res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=14, radius1=0.17, radius2=0.17, depth=0.22)
bmesh.ops.translate(p.bm, vec=Vector((0, 0, 0.11)), verts=res['verts']); p.tag(p._faces(res['verts']), cromo)
res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=14, radius1=0.155, radius2=0.155, depth=0.035)
bmesh.ops.translate(p.bm, vec=Vector((0, 0, 0.1975)), verts=res['verts']); p.tag(p._faces(res['verts']), caldo)
for s in (-1, 1): p.box((s * 0.2, 0, 0.18), (0.06, 0.03, 0.025), negro)
p.box((0.06, 0.02, 0.32), (0.015, 0.015, 0.28), cromo)
p.build("Olla")
p = Part(); rojo = mat("PlasticoRojo", (0.72, 0.1, 0.08))
res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=12, radius1=0.15, radius2=0.15, depth=0.03)
bmesh.ops.translate(p.bm, vec=Vector((0, 0, 0.435)), verts=res['verts']); p.tag(p._faces(res['verts']), rojo)
for i in range(4):
    a = math.pi / 4 + i * math.pi / 2
    p.tube((math.cos(a) * 0.17, math.sin(a) * 0.17, 0.0), (math.cos(a) * 0.11, math.sin(a) * 0.11, 0.42), 0.02, rojo, seg=4)
    b = i * math.pi / 2
    p.box((math.cos(b) * 0.15, math.sin(b) * 0.15, 0.2), (0.03 + abs(math.sin(b)) * 0.24, 0.03 + abs(math.cos(b)) * 0.24, 0.02), rojo)
p.build("Taburete")
p = Part(); visor = mat("LuzVisor", (0.3, 0.9, 0.5)); teclas = mat("Teclas", (0.25, 0.25, 0.27)); gris = mat("Maquina", (0.8, 0.8, 0.76))
p.box((0, 0, 0.05), (0.36, 0.38, 0.1), gris)
p.box((0.03, 0, 0.15), (0.26, 0.34, 0.08), teclas, rot=Matrix.Rotation(math.radians(-20), 4, 'Y'))
p.box((-0.12, 0, 0.24), (0.06, 0.2, 0.16), gris); p.box((-0.09, 0, 0.29), (0.005, 0.16, 0.05), visor)
p.build("Registradora")

# ---- Paso 65: la habitacion 4B (un cuarto de hospedaje barato, como los de Chungking Mansions)
# Cama angosta de cano con colchon, almohada y frazada doblada; mesita; pava electrica con dos tazas;
# tele de tubo sobre un mueble bajo; ventilador de pie (el cabezal y las aspas son objetos hijos,
# para que Unity los haga girar) y pantuflas de hotel.
sabana = mat("Sabana", (0.78, 0.78, 0.74)); frazada = mat("Frazada", (0.24, 0.34, 0.37))
madera2 = mat("MaderaClara", (0.5, 0.36, 0.24)); crema = mat("PlasticoCrema", (0.82, 0.8, 0.72))
celeste = mat("AspasCeleste", (0.5, 0.7, 0.76)); pantalla = mat("PantallaApagada", (0.05, 0.07, 0.065))
azul = mat("PantuflaAzul", (0.2, 0.3, 0.55)); blanco = mat("Taza", (0.86, 0.85, 0.8))

def ring_x(p, c, R, r, m, seg=16):
    """Un aro en el plano YZ (alrededor del eje X): la rejilla del ventilador."""
    for i in range(seg):
        a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        p.tube((c[0], c[1] + R * math.cos(a0), c[2] + R * math.sin(a0)), (c[0], c[1] + R * math.cos(a1), c[2] + R * math.sin(a1)), r, m, seg=4)

def cyl(p, c, r, h, m, seg=12, axis='Z'):
    res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=h)
    rot = Matrix.Identity(4) if axis == 'Z' else Matrix.Rotation(math.pi / 2, 4, 'Y')
    bmesh.ops.transform(p.bm, matrix=Matrix.Translation(Vector(c)) @ rot, verts=res['verts'])
    p.tag(p._faces(res['verts']), m)

# Cama: el largo va en Y (la cabecera en +Y, que en Unity queda hacia -Z)
p = Part()
for sx in (-0.44, 0.44):
    for sy in (-0.98, 0.98): p.tube((sx, sy, 0), (sx, sy, 0.85 if sy > 0 else 0.6), 0.018, negro)
    p.tube((sx, -0.98, 0.33), (sx, 0.98, 0.33), 0.016, negro)
for z in (0.55, 0.7, 0.84): p.tube((-0.44, 0.98, z), (0.44, 0.98, z), 0.014, negro)
p.tube((-0.44, -0.98, 0.58), (0.44, -0.98, 0.58), 0.014, negro)
p.box((0, 0, 0.43), (0.86, 1.94, 0.17), sabana)
p.box((0, 0.72, 0.56), (0.56, 0.34, 0.1), sabana)
p.box((0, -0.58, 0.545), (0.86, 0.5, 0.07), frazada)
p.build("Cama")

# Mesita de madera
p = Part()
p.box((0, 0, 0.5), (0.45, 0.4, 0.03), madera2)
for sx in (-0.2, 0.2):
    for sy in (-0.17, 0.17): p.box((sx, sy, 0.245), (0.03, 0.03, 0.49), madera2)
p.box((0, 0, 0.15), (0.42, 0.37, 0.02), madera2)
p.build("Mesita")

# Pava electrica con dos tazas (el pico hacia +X)
p = Part()
cyl(p, (0, 0, 0.012), 0.09, 0.024, negro)
res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=12, radius1=0.08, radius2=0.062, depth=0.18)
bmesh.ops.translate(p.bm, vec=Vector((0, 0, 0.115)), verts=res['verts']); p.tag(p._faces(res['verts']), crema)
cyl(p, (0, 0, 0.21), 0.055, 0.02, negro)
p.box((-0.09, 0, 0.12), (0.03, 0.03, 0.14), negro)
p.tube((0.06, 0, 0.16), (0.11, 0, 0.2), 0.014, crema, seg=5)
for y in (0.17, 0.27): cyl(p, (0.02, y, 0.04), 0.035, 0.08, blanco, seg=8)
p.build("Pava")

# Tele de tubo sobre un mueble bajo (la pantalla mira a +X)
p = Part()
p.box((0, 0, 0.22), (0.45, 0.72, 0.44), madera2)
p.box((0.226, 0, 0.22), (0.005, 0.66, 0.003), negro)
p.box((-0.02, 0, 0.62), (0.38, 0.44, 0.36), negro)
p.box((-0.12, 0, 0.62), (0.2, 0.34, 0.28), negro)
p.box((0.172, -0.03, 0.635), (0.01, 0.32, 0.25), pantalla)
for z in (0.5, 0.53): p.box((0.172, 0.17, z), (0.01, 0.03, 0.015), cromo)
p.build("Tele")

# Ventilador de pie: base y cano; el cabezal (hijo, gira de lado a lado) y las aspas (nieto, giran)
p = Part()
cyl(p, (0, 0, 0.02), 0.19, 0.04, crema, seg=14)
p.tube((0, 0, 0.04), (0, 0, 0.98), 0.016, cromo)
base = p.build("Ventilador")
p = Part()
cyl(p, (-0.06, 0, 0), 0.07, 0.16, crema, axis='X')
p.tube((-0.02, 0, -0.08), (-0.02, 0, 0), 0.02, crema)
for x in (0.03, 0.16):
    ring_x(p, (x, 0, 0), 0.21, 0.006, cromo)
for i in range(8):
    a = 2 * math.pi * i / 8
    p.tube((0.03, 0.21 * math.cos(a), 0.21 * math.sin(a)), (0.16, 0.21 * math.cos(a), 0.21 * math.sin(a)), 0.004, cromo, seg=3)
    p.tube((0.165, 0, 0), (0.165, 0.21 * math.cos(a), 0.21 * math.sin(a)), 0.003, cromo, seg=3)
cyl(p, (0.165, 0, 0), 0.03, 0.01, crema, axis='X')
head = p.build("Cabezal")
head.parent = base; head.location = (0, 0, 1.06)
p = Part()
cyl(p, (0, 0, 0), 0.035, 0.04, celeste, axis='X')
for i in range(3):
    a = 2 * math.pi * i / 3
    rot = Matrix.Rotation(a, 4, 'X') @ Matrix.Rotation(math.radians(18), 4, 'Z')
    p.box((0, 0.11 * math.cos(a), 0.11 * math.sin(a)), (0.008, 0.16, 0.08), celeste, rot=rot)
blades = p.build("Aspas")
blades.parent = head; blades.location = (0.09, 0, 0)

# Pantuflas de hotel (las puntas hacia +X)
p = Part()
for y in (-0.07, 0.07):
    p.box((0, y, 0.01), (0.26, 0.1, 0.02), azul)
    p.box((0.05, y, 0.035), (0.1, 0.1, 0.03), azul)
p.build("Pantuflas")

# ---- Paso 68: la feria cerrada. Un puesto tapado con lona azul (como los puestos de los matsuri o
# de los mercados nocturnos de Taiwan cuando cierran) con su toldo a rayas, y el farolito de papel
# (chochin) que cuelga de los cables. El color del toldo y del farolito se cambia en Unity
# (SwapMaterial), asi que alcanza con un modelo de cada uno. Frente = +X (en Unity, -X).
toldo = mat("ToldoColor", (0.7, 0.12, 0.1)); toldob = mat("ToldoBlanco", (0.86, 0.84, 0.8))
lonaz = mat("LonaAzul", (0.12, 0.3, 0.62)); cuerda = mat("Cuerda", (0.7, 0.62, 0.45))
madera3 = mat("MaderaPuesto", (0.45, 0.32, 0.2)); papel = mat("Farolito", (0.78, 0.16, 0.12))

p = Part()
for sx, h in ((0.7, 2.2), (-0.7, 2.45)):
    for sy in (-1.18, 1.18): p.box((sx, sy, h / 2), (0.06, 0.06, h), madera3)
p.box((0.45, 0, 0.45), (0.5, 2.3, 0.9), madera3)                    # el mostrador
p.box((-0.69, 0, 1.1), (0.02, 2.3, 2.2), madera3)                   # la tabla del fondo
ang = math.atan2(0.3, 1.7)                                           # el toldo baja hacia adelante
for i in range(8):
    y = -1.2 + 0.15 + i * 0.3
    rot = Matrix.Rotation(ang, 4, 'Y')
    p.box((0.15, y, 2.33), (1.75, 0.3, 0.02), toldo if i % 2 == 0 else toldob, rot=rot)
    p.box((1.03, y, 2.06), (0.02, 0.3, 0.2), toldo if i % 2 == 0 else toldob)   # el volado
# la lona azul: tapa el mostrador por arriba y por delante, con pliegues y atada con cuerdas
p.box((0.45, 0, 0.93), (0.56, 2.36, 0.03), lonaz)
p.box((0.74, 0, 0.5), (0.03, 2.36, 0.88), lonaz)
for y in (-0.8, -0.2, 0.45, 0.95): p.box((0.765, y, 0.5), (0.02, 0.12, 0.86), lonaz)   # pliegues
for y in (-1.0, 1.0):
    p.tube((0.78, y, 0.95), (0.78, y, 0.08), 0.008, cuerda, seg=4)
    p.tube((0.2, y, 0.96), (0.78, y, 0.96), 0.008, cuerda, seg=4)
p.build("PuestoTapado")

# Farolito de papel: un cilindro abombado con tapas negras y el gancho
p = Part()
rings = [(0.0, 0.09), (0.06, 0.12), (0.13, 0.135), (0.2, 0.135), (0.27, 0.12), (0.33, 0.09)]
for (z0, r0), (z1, r1) in zip(rings, rings[1:]):
    res = bmesh.ops.create_cone(p.bm, cap_ends=False, segments=10, radius1=r0, radius2=r1, depth=z1 - z0)
    bmesh.ops.translate(p.bm, vec=Vector((0, 0, -(z0 + z1) / 2)), verts=res['verts'])
    p.tag(p._faces(res['verts']), papel)
for z in (0.0, -0.33):
    res = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=10, radius1=0.095, radius2=0.095, depth=0.03)
    bmesh.ops.translate(p.bm, vec=Vector((0, 0, z - 0.015 * (1 if z == 0 else -1))), verts=res['verts'])
    p.tag(p._faces(res['verts']), negro)
p.tube((0, 0, 0.0), (0, 0, 0.12), 0.006, negro, seg=4)
p.build("Farolito")

# ---- Exportar cada uno en el origen (Paso 65: los que tienen hijos, con sus hijos)
os.makedirs(OUT, exist_ok=True)
for ob in [o for o in sc.collection.objects if o.parent is None]:
    for o in sc.objects: o.select_set(False)
    for o in [ob] + list(ob.children_recursive): o.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='FACE', add_leaf_bones=False)
print("listo:", OUT)
