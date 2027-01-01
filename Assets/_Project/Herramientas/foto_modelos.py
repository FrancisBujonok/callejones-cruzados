"""
Prueba de estilo "foto" (videoclub): los modelos, con su textura horneada a 512 px.

Uso: python foto_modelos.py <carpeta de _Project>       (Blender como modulo: pip install bpy)
     o desde Blender: exec(open(r"...foto_modelos.py").read(), {"PROJ": r"...Assets/_Project"})

Es el mismo metodo de modelos_horneados.py (color + mugre + desgaste + sombra pintada), con tres cambios:
- 512 px en vez de 256, y suavizada: Unity la filtra, no la deja en cuadraditos.
- Mas piezas y biseles mas finos: entre 200 y 2.500 triangulos por objeto.
- El vidrio y las pantallas van aparte ("Cristal...", "Pantalla...", "Luz...") para darles su propio material.
Ejes: X adelante, Z arriba (en Unity el frente mira a -X).
"""
import sys, os, math, random
PROJ = globals().get("PROJ") or sys.argv[1]
ONLY = globals().get("ONLY") or ([a for a in sys.argv[2:]] or None)
import bpy, bmesh
from mathutils import Vector, Matrix, noise as mnoise

src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.path.join(PROJ, "Herramientas"), "modelos_horneados.py"), encoding="utf-8").read()
src = src.split("# ================================================================== los modelos")[0]
if not bpy.context.window: src = src.replace("bpy.context.window.scene = sc", "pass").replace('sc = bpy.data.scenes.get("CC_Horneado") or bpy.data.scenes.new("CC_Horneado")', "sc = bpy.context.scene")
src = src.replace("sc.cycles.samples = 48", "sc.cycles.samples = 24").replace('interpolation="Closest"', 'interpolation="Linear"')
src = src.replace('nsep.outputs[0], 0.7', 'nsep.outputs[0], 0.35')             # tambien calcos en caras inclinadas (el teclado)
exec(compile(src, "modelos_horneados (base)", "exec"), globals())
import re
PROJ = globals().get("PROJ_FOTO") or (sys.argv[1] if len(sys.argv) > 1 and not globals().get("PROJ_BLENDER") else PROJ)
MESH, TEX = os.path.join(PROJ, "Meshes", "Foto"), os.path.join(PROJ, "Textures", "Foto"); CALC = os.path.join(TEX, "Calcos")
os.makedirs(MESH, exist_ok=True); clear_scene()


def done(ob, w=0.004, size=512, keep=()):
    """Bisel, hornear y exportar. 'keep': los hijos que no se hornean (vidrios, pantallas)."""
    bevel(ob, w); bake(ob, "Foto_" + ob.name, size); export(ob)
    print("   triangulos:", sum(len(p.vertices) - 2 for o in [ob] + list(ob.children_recursive) for p in o.data.polygons))


def plane(name, mat, parent, c, sy, sz, tilt=0.0, bulge=0.0, n=1):
    """Un vidrio o pantalla mirando a +X, con UV de 0 a 1. bulge: la panza de los tubos viejos."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); vs = {}
    for i in range(n + 1):
        for j in range(n + 1):
            u, v = i / n, j / n; x = bulge * (1 - (2 * u - 1) ** 2) * (1 - (2 * v - 1) ** 2)
            p = Vector((x, (u - 0.5) * sy, (v - 0.5) * sz)); p.rotate(Matrix.Rotation(tilt, 3, "Y")); vs[i, j] = bm.verts.new(Vector(c) + p)
    for i in range(n):
        for j in range(n):
            f = bm.faces.new([vs[i, j], vs[i + 1, j], vs[i + 1, j + 1], vs[i, j + 1]])
            for l, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uv].uv = (a / n, b / n)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(flat(mat, (0.5, 0.6, 0.6)))
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); ob.parent = parent
    return ob


def vitrina():
    """Mostrador de vidrio de 1.6 m: tapa de formica, zocalo negro, estante de vidrio adentro."""
    W, D, H = 1.6, 0.62, 1.02; X = D / 2
    form, gris, neg, met = pmat("VForm", (0.66, 0.65, 0.61), dirt=0.45, var=0.2), pmat("VGris", (0.50, 0.50, 0.48), dirt=0.6), pmat("VNegro", (0.07, 0.07, 0.07), dirt=0.6), pmat("VMetal", (0.62, 0.62, 0.60), dirt=0.3, wear=0.6)
    p = Part()
    p.box2((-X + .05, -W / 2 + .03, 0), (X - .06, W / 2 - .03, .10), neg); p.box2((-X, -W / 2, .10), (X, W / 2, .22), gris); p.box2((-X, -W / 2, .22), (-X + .025, W / 2, H - .06), gris)
    for s in (-1, 1): p.box2((-X, s * (W / 2 - .0125) - .0125, .22), (X - .12, s * (W / 2 - .0125) + .0125, H - .06), gris)
    p.box2((-X - .03, -W / 2, H - .06), (X + .035, W / 2, H), form)
    for y in (-W / 2 + .01, W / 2 - .01): p.box2((X - .02, y - .01, .22), (X, y + .01, H - .06), met)
    p.box2((X - .02, -W / 2, .22), (X, W / 2, .235), met); p.box2((X - .02, -W / 2, H - .075), (X, W / 2, H - .06), met)
    for y in (-.4, .4): p.box2((-X + .03, y - .01, .55), (X - .10, y + .01, .56), met)
    ob = p.build("Vitrina"); plane("CristalFrente", "Cristal_Vitrina", ob, (X - .006, 0, .59), W - .04, .72)
    q = Part(); q.box2((-X + .03, -W / 2 + .03, .56), (X - .07, W / 2 - .03, .568), flat("Cristal_Estante", (0.5, 0.7, 0.66))); q.build("CristalEstante", ob); done(ob, .004, 1024)


def registradora():
    cre, osc, tec, mon = pmat("RCrema", (0.60, 0.58, 0.50), dirt=0.6), pmat("ROscuro", (0.20, 0.20, 0.20), dirt=0.4), None, None
    tec = pmat("RTeclas", (0.24, 0.24, 0.23), dirt=0.3, decals=[{"img": "Foto_Teclas.png", "y0": -0.17, "z0": 0.125, "w": 0.34, "h": 0.085, "xmin": -9}])
    p = Part(); p.box2((-.23, -.21, 0), (.23, .21, .10), cre); p.box2((.225, -.19, .015), (.238, .19, .085), osc); p.box((.243, 0, .05), (.012, .05, .012), cre)
    for v, z, x in ((0, .10, .20), (1, .20, .02)): pass
    bm = p.bm; q = [bm.verts.new(v) for v in ((.21, -.19, .10), (.21, .19, .10), (.0, .19, .215), (.0, -.19, .215), (-.10, -.19, .215), (-.10, .19, .215), (-.10, -.19, .10), (-.10, .19, .10))]
    p.tag([bm.faces.new([q[0], q[1], q[2], q[3]])], tec); p.tag([bm.faces.new([q[3], q[2], q[5], q[4]]), bm.faces.new([q[0], q[3], q[4], q[6]]), bm.faces.new([q[1], q[7], q[5], q[2]]), bm.faces.new([q[4], q[5], q[7], q[6]])], cre)
    p.box((-.13, 0, .235), (.07, .08, .05), osc); R = Matrix.Rotation(math.radians(-12), 4, "Y"); p.box((-.10, 0, .39), (.10, .36, .29), cre, R); p.box((-.19, 0, .385), (.12, .25, .20), cre, R); p.box((-.055, 0, .40), (.03, .31, .235), osc, R)
    p.box2((-.21, .10, .10), (-.05, .20, .26), cre); p.box2((-.17, .115, .26), (-.09, .185, .30), pmat("RPapel", (0.88, 0.86, 0.80), dirt=0.2))
    ob = p.build("Registradora"); plane("PantallaCaja", "Pantalla_Caja", ob, (-.035, 0, .404), .27, .195, math.radians(-12), .008, 4); done(ob)


def tele():
    """Tele de tubo de 21 pulgadas: el marco, la panza de atras, la rejilla y los botones."""
    pla, neg, ple = pmat("TPlastico", (0.23, 0.23, 0.24), dirt=0.45, wear=0.3), pmat("TNegro", (0.05, 0.05, 0.055), dirt=0.2), pmat("TPlata", (0.55, 0.55, 0.55), dirt=0.3)
    W, H = .64, .52; p = Part()
    p.box2((.17, -W / 2, 0), (.25, W / 2, .075), pla); p.box2((.17, -W / 2, H - .045), (.25, W / 2, H), pla)
    for s in (-1, 1): p.box2((.17, min(s * W / 2, s * (W / 2 - .05)), .075), (.25, max(s * W / 2, s * (W / 2 - .05)), H - .045), pla)
    p.box2((.165, -W / 2 + .04, .07), (.20, W / 2 - .04, H - .04), neg); p.box2((-.02, -W / 2 + .012, .012), (.17, W / 2 - .012, H - .012), pla)
    bm = p.bm; a = [bm.verts.new((-.02, sy * (W / 2 - .02), z)) for z, sy in ((.02, -1), (.02, 1), (H - .02, 1), (H - .02, -1))]; b = [bm.verts.new((-.25, sy * .17, z)) for z, sy in ((.05, -1), (.05, 1), (H - .14, 1), (H - .14, -1))]
    p.tag([bm.faces.new([a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]]) for i in range(4)] + [bm.faces.new(b)], pla)
    for k in range(7): p.box2((-.12 - .012 * k, -.15, .12 + .025 * k), (-.10 - .012 * k, .15, .128 + .025 * k), neg)
    for k in range(5): p.box((.252, .10 + k * .035, .035), (.008, .022, .010), ple)
    p.box((.252, -.23, .035), (.008, .05, .022), neg); p.box((.252, 0, .035), (.006, .07, .012), ple)
    ob = p.build("TeleTubo"); plane("PantallaTele", "Pantalla_Tele", ob, (.205, 0, .275), W - .10, H - .125, 0, .028, 8); done(ob)


def aparatos():
    """Los que estan adentro de las vitrinas: chicos y simples, la calcomania hace el trabajo."""
    def one(name, sx, sy, sz, rgb, img, face="X", extra=None, w=.004, size=256):
        neg = pmat(name + "N", (0.10, 0.10, 0.11), dirt=0.2)
        m = pmat(name + "C", rgb, dirt=0.25, decals=[{"img": img, "y0": -sy / 2 * .96, "z0": sz * .02, "w": sy * .96, "h": sz * .96, "xmin": sx / 2 - .004}] if img and face == "X" else ())
        p = Part(); p.box2((-sx / 2, -sy / 2, 0), (sx / 2, sy / 2, sz), m)
        if extra: extra(p, m, neg)
        ob = p.build(name); done(ob, w, size)
    one("Videocasetera", .28, .42, .092, (0.11, 0.11, 0.12), "Foto_Videocasetera.png", extra=lambda p, m, n: [p.box2((-.12, y - .02, -.008), (.12, y + .02, .001), n) for y in (-.17, .17)])
    def handle(p, m, n):
        for y in (-.21, .21): p.box2((-.012, y - .01, .22), (.012, y + .01, .285), n)
        p.box2((-.014, -.22, .275), (.014, .22, .295), n); p.tube((-.04, .19, .22), (-.05, .02, .44), .003, n, 5)
    one("Radiograbador", .13, .50, .23, (0.36, 0.37, 0.39), "Foto_Radio.png", extra=handle, size=512)
    one("TelefonoMovil", .018, .046, .096, (0.62, 0.64, 0.66), "Foto_Telefono.png", extra=lambda p, m, n: p.box2((-.010, -.022, .09), (.004, -.014, .118), n), w=.003)
    one("ReproductorVCD", .024, .13, .135, (0.76, 0.77, 0.79), "Foto_VCD.png", w=.006)
    # una camara de fotos vieja
    ple, neg = pmat("CamPlata", (0.68, 0.67, 0.63), dirt=0.35), pmat("CamCuero", (0.09, 0.08, 0.08), dirt=0.3); p = Part()
    p.box2((-.022, -.068, 0), (.022, .068, .058), neg); p.box2((-.023, -.069, .058), (.023, .069, .080), ple); p.box2((-.023, -.069, 0), (.023, .069, .010), ple); p.box2((-.016, -.022, .08), (.020, .022, .098), ple)
    p.tube((.022, 0, .036), (.055, 0, .036), .028, neg, 14); p.tube((.055, 0, .036), (.060, 0, .036), .022, ple, 14); [p.cyl((0, y, .08), .010, .010, ple, 10) for y in (-.05, .048)]; done(p.build("CamaraVieja"), .002, 256)


def canasto():
    """Canasto de alambre: marco redondo y varillas cuadradas (de lejos nadie las cuenta)."""
    neg = pmat("Alambre", (0.09, 0.09, 0.10), dirt=0.3, wear=0.7); p = Part(); L, W, H = .46, .31, .24; t = .82
    def c(u, v, z): k = t + (1 - t) * z / H; return ((u - .5) * L * k, (v - .5) * W * k, z + .01)
    for z in (0, H * .33, H * .66, H):
        r = .005 if z == H else .0025; q = [c(0, 0, z), c(1, 0, z), c(1, 1, z), c(0, 1, z)]
        for i in range(4): p.tube(q[i], q[(i + 1) % 4], r, neg, 6 if z == H else 4)
    for i in range(15): u = i / 14; [p.tube(c(u, v, 0), c(u, v, H), .0022, neg, 4, False) for v in (0, 1)]; p.tube(c(u, 0, 0), c(u, 1, 0), .0022, neg, 4, False)
    for i in range(1, 10): v = i / 10; [p.tube(c(u, v, 0), c(u, v, H), .0022, neg, 4, False) for u in (0, 1)]; p.tube(c(0, v, 0), c(1, v, 0), .0022, neg, 4, False)
    a = [(-.02, -W / 2, H), (-.09, -W / 2 + .02, H + .10), (-.11, 0, H + .125), (-.09, W / 2 - .02, H + .10), (-.02, W / 2, H)]
    for i in range(4): p.tube(a[i], a[i + 1], .005, neg, 6)
    p.box((-.11, 0, H + .127), (.022, .11, .018), pmat("Manija", (0.62, 0.10, 0.08), dirt=0.4)); ob = p.build("Canasto"); bake(ob, "Foto_Canasto", 256); export(ob)


def heladera():
    """Heladera exhibidora: marco negro, adentro blanco con botellas, puerta de vidrio aparte."""
    neg, bla, est = pmat("HNegro", (0.08, 0.08, 0.09), dirt=0.5, wear=0.4), pmat("HBlanco", (0.78, 0.80, 0.80), dirt=0.3, ao=0.4), pmat("HEstante", (0.55, 0.56, 0.56), dirt=0.3)
    W, D, H = .76, .68, 2.02; X = D / 2; p = Part()
    p.box2((-X, -W / 2, 0), (X, W / 2, .20), neg); p.box2((-X, -W / 2, 1.78), (X + .02, W / 2, H), neg); p.box2((-X, -W / 2, .20), (-X + .04, W / 2, 1.78), bla)
    for s in (-1, 1): p.box2((-X, min(s * W / 2, s * (W / 2 - .04)), .20), (X - .05, max(s * W / 2, s * (W / 2 - .04)), 1.78), neg); p.box2((-X + .04, min(s * (W / 2 - .04), s * (W / 2 - .05)), .20), (X - .06, max(s * (W / 2 - .04), s * (W / 2 - .05)), 1.78), bla)
    for k in range(6): p.box2((X + .001, -W / 2 + .06, .05 + k * .022), (X + .012, W / 2 - .06, .058 + k * .022), est)
    for s in (-1, 1): p.box2((X - .05, min(s * W / 2, s * (W / 2 - .055)), .20), (X, max(s * W / 2, s * (W / 2 - .055)), 1.78), neg)
    p.box2((X - .05, -W / 2, .20), (X, W / 2, .26), neg); p.box2((X - .05, -W / 2, 1.72), (X, W / 2, 1.78), neg); p.box((X + .025, -W / 2 + .03, 1.0), (.025, .02, .34), est)
    r = random.Random(3); cols = [(0.10, 0.34, 0.16), (0.50, 0.20, 0.07), (0.66, 0.10, 0.08), (0.75, 0.72, 0.62), (0.12, 0.26, 0.48), (0.78, 0.55, 0.12)]; ms = [pmat("Bot%d" % i, c, dirt=0.1, ao=0.5) for i, c in enumerate(cols)]; tap = pmat("BotTapa", (0.80, 0.78, 0.72), dirt=0.1)
    for z in (.27, .62, .95, 1.28):
        p.box2((-X + .04, -W / 2 + .05, z - .015), (X - .08, W / 2 - .05, z), est)
        for i in range(8):
            y = -W / 2 + .10 + i * .08; m = ms[(int(z * 10) + i // 2) % 6]; h = r.uniform(.13, .17)
            for x in (.20, .10): p.cyl((x, y, z), .031, h, m, 8); p.tube((x, y, z + h), (x, y, z + h + .075), .012, m, 6); p.cyl((x, y, z + h + .07), .014, .014, tap, 6)
    p.box2((X - .10, -W / 2 + .08, 1.70), (X - .07, W / 2 - .08, 1.72), glow("Luz_Heladera", (0.9, 0.95, 1)))
    ob = p.build("HeladeraExhibidora"); plane("CristalPuerta", "Cristal_Heladera", ob, (X - .02, 0, .99), W - .11, 1.46); done(ob, .004, 1024)


def bolsa():
    """Bolsa de nylon llena, parada en el mostrador. Los pliegues son ruido, no escultura."""
    m = pmat("Nylon", (0.86, 0.85, 0.82), dirt=0.12, wear=0.1, ao=0.7, decals=[{"img": "Foto_Bolsa.png", "y0": -.12, "z0": .07, "w": .24, "h": .15, "xmin": .02}])
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=7, use_grid_fill=True)
    for v in bm.verts:
        x, y, z = v.co; h = z + .5; k = 1 - .22 * h ** 2 + .10 * math.sin(math.pi * h); sq = 1 - .22 * (abs(2 * x) * abs(2 * y)) ** 3
        q = Vector((x * .19 * k * sq, y * .32 * k * sq, h * .30)); q += mnoise.noise_vector(Vector((x * 5, y * 5, z * 4))) * .016 + mnoise.noise_vector(Vector((x * 14, y * 14, z * 9))) * .005; q.z = max(q.z, 0) if h > .02 else 0; v.co = q
    me = bpy.data.meshes.new("Bolsa"); bm.to_mesh(me); bm.free(); me.materials.append(m)
    p = Part(); p.bm.from_mesh(me); p.mats = [m]
    for x in (-.035, .035):
        a = [(x, -.10, .27), (x * 1.2, -.085, .37), (x * 1.1, -.04, .415), (x * 1.1, .04, .415), (x * 1.2, .085, .37), (x, .10, .27)]
        for i in range(5):
            u, v = Vector(a[i]), Vector(a[i + 1]); p.box((u + v) / 2, (.004, .038, (v - u).length * 1.08), m, (v - u).to_track_quat("Z", "X").to_matrix().to_4x4())
    ob = p.build("BolsaNylon"); bake(ob, "Foto_BolsaNylon", 512); export(ob)
    for f in ob.data.polygons: f.use_smooth = True


def lampara():
    """Farol de papel con costillas y borlas. 'Luz_Papel' brilla en Unity."""
    pap, neg = glow("Luz_Papel", (0.95, 0.36, 0.16)), pmat("FNegro", (0.07, 0.06, 0.06), dirt=0.3); p = Part(); n, seg = 13, 14; bm = p.bm; rings = []
    for i in range(n): t = i / (n - 1); r = .19 * math.sqrt(max(.10, 1 - (2 * t - 1) ** 2 * .90)) * (1 if i % 2 else .955); rings.append([bm.verts.new((r * math.cos(2 * math.pi * k / seg), r * math.sin(2 * math.pi * k / seg), t * .42)) for k in range(seg)])
    p.tag([bm.faces.new([rings[i][k], rings[i][(k + 1) % seg], rings[i + 1][(k + 1) % seg], rings[i + 1][k]]) for i in range(n - 1) for k in range(seg)], pap)
    p.cyl((0, 0, -.025), .068, .03, neg, 12); p.cyl((0, 0, .415), .068, .03, neg, 12); p.tube((0, 0, .44), (0, 0, .56), .004, neg, 4)
    bor = pmat("Borla", (0.62, 0.12, 0.08), dirt=0.3); p.cyl((0, 0, -.06), .012, .035, bor, 6); p.cyl((0, 0, -.20), .016, .14, bor, 6)
    ob = p.build("FarolPapel"); bake(ob, "Foto_FarolPapel", 256); export(ob)


def carpa():
    """Un pez dorado de papel, grande, colgado del techo del fondo: el mismo de la pileta."""
    pap, ale, ojo, osc = glow("Luz_Pez", (0.95, 0.42, 0.14)), glow("Luz_Aleta", (0.95, 0.62, 0.36)), pmat("PezOjo", (0.92, 0.90, 0.84), dirt=0.1), pmat("PezPupila", (0.04, 0.04, 0.04), dirt=0)
    p = Part(); bm = p.bm; seg = 12; prof = [(-.62, .05, .04), (-.50, .17, .15), (-.34, .27, .23), (-.12, .33, .27), (.12, .30, .24), (.34, .20, .15), (.52, .11, .07), (.62, .07, .035)]; rings = []
    for y, rz, rx in prof: rings.append([bm.verts.new((rx * math.cos(2 * math.pi * k / seg), y, rz * math.sin(2 * math.pi * k / seg))) for k in range(seg)])
    p.tag([bm.faces.new([rings[i][k], rings[i + 1][k], rings[i + 1][(k + 1) % seg], rings[i][(k + 1) % seg]]) for i in range(len(prof) - 1) for k in range(seg)] + [bm.faces.new(rings[0]), bm.faces.new(rings[-1][::-1])], pap)
    def fin(pts, w=.012): f1 = [bm.verts.new((-w, *q)) for q in pts]; f2 = [bm.verts.new((w, *q)) for q in pts]; n = len(pts); p.tag([bm.faces.new(f1), bm.faces.new(f2[::-1])] + [bm.faces.new([f1[i], f2[i], f2[(i + 1) % n], f1[(i + 1) % n]]) for i in range(n)], ale)
    fin([(.58, .05), (.80, .26), (1.10, .40), (1.0, .14), (.86, 0), (1.02, -.16), (1.08, -.42), (.78, -.26), (.58, -.05)]); fin([(-.22, .27), (-.06, .47), (.16, .50), (.26, .36), (.30, .20)]); fin([(-.02, -.28), (.08, -.46), (.22, -.40), (.24, -.21)])
    for s in (-1, 1): p.tube((s * .13, -.44, .06), (s * .185, -.44, .06), .062, ojo, 12); p.tube((s * .183, -.44, .06), (s * .19, -.44, .06), .032, osc, 10)
    for y in (-.25, .28): p.tube((0, y, .20), (0, y, 1.1), .004, osc, 4)
    ob = p.build("PezPapel"); bake(ob, "Foto_PezPapel", 256); export(ob)


def gato():
    """Gato de la suerte, pero con manchas: el del cartel de SE BUSCA."""
    bla, man, neg, oro, roj = pmat("GBlanco", (0.86, 0.83, 0.76), dirt=0.3), pmat("GMancha", (0.30, 0.20, 0.13), dirt=0.2), pmat("GNegro", (0.05, 0.05, 0.05), dirt=0), pmat("GOro", (0.76, 0.56, 0.18), dirt=0.3), pmat("GRojo", (0.68, 0.10, 0.08), dirt=0.2)
    p = Part()
    def ball(c, s, m, sub=2):
        r = bmesh.ops.create_icosphere(p.bm, subdivisions=sub, radius=1); bmesh.ops.transform(p.bm, matrix=Matrix.Translation(Vector(c)) @ Matrix.Diagonal((*s, 1)), verts=r["verts"]); p.tag(p._faces(r["verts"]), m)
    ball((0, 0, .075), (.060, .068, .080), bla); ball((.005, 0, .178), (.055, .064, .054), bla); ball((-.012, .034, .206), (.034, .032, .028), man, 1); ball((-.035, -.02, .09), (.030, .042, .050), man, 1)
    for s in (-1, 1): p.box((0, s * .040, .228), (.020, .030, .032), bla if s < 0 else man, Matrix.Rotation(s * -.5, 4, "X")); ball((.050, s * .024, .184), (.006, .008, .010), neg, 1); ball((.045, s * .032, .018), (.028, .020, .016), bla, 1)
    ball((.058, 0, .170), (.005, .006, .004), roj, 1); p.tube((.012, -.068, .10), (.018, -.078, .20), .018, bla, 8); ball((.018, -.079, .214), (.020, .020, .022), bla, 1); p.tube((0, 0, .127), (0, 0, .137), .056, roj, 14); ball((.056, 0, .122), (.013, .013, .013), oro, 1)
    ball((.058, .022, .070), (.010, .026, .034), oro, 1); done(p.build("GatoSuerte"), .002, 256)


def caja_carton():
    c, c2 = pmat("Carton", (0.55, 0.42, 0.27), dirt=0.4), pmat("CartonIn", (0.42, 0.32, 0.20), dirt=0.5); p = Part(); L, W, H, t = .42, .32, .26, .006
    p.box2((-W / 2, -L / 2, 0), (W / 2, L / 2, t), c2)
    for s in (-1, 1): p.box((s * W / 2, 0, H / 2), (t, L, H), c); p.box((0, s * L / 2, H / 2), (W, t, H), c); p.box((s * (W / 2 + .06), 0, H + .03), (.14, L, t), c, Matrix.Rotation(s * .55, 4, "Y")); p.box((0, s * (L / 2 + .05), H - .02), (W, .13, t), c, Matrix.Rotation(s * -2.2, 4, "X"))
    done(p.build("CajaCarton"), .002, 256)


ALL = dict(Vitrina=vitrina, Registradora=registradora, TeleTubo=tele, Aparatos=aparatos, Canasto=canasto, HeladeraExhibidora=heladera, BolsaNylon=bolsa, FarolPapel=lampara, PezPapel=carpa, GatoSuerte=gato, CajaCarton=caja_carton)
for n, f in ALL.items():
    if ONLY and n not in ONLY: continue
    clear_scene(); f()
