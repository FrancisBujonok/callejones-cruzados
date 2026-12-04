# Paso 43: la gente de la feria (modelos, pesos y texturas). Se ejecuta dentro de Blender con
# herramientas.py cargado como sys.modules["bt"]. Estilo PS1 (Fears to Fathom / Garry's Mod):
# proporciones reales, poca geometria, caras y ropa pintadas en texturas chicas sin filtrar.
#
# Ejes de Blender: Z arriba, la persona mira hacia -Y, +X es su izquierda.
import bpy, bmesh, math, sys
import numpy as np
from mathutils import Vector, Matrix
bt = sys.modules["bt"]

# ------------------------------------------------------------------ esqueleto comun
J = dict(hip=(0, 0, 0.92), spine=(0, 0, 1.04), chest=(0, 0, 1.22), neck=(0, 0, 1.42), head=(0, 0, 1.50),
         head_end=(0, 0, 1.74), sh=(0.195, 0, 1.375), el=(0.225, 0.02, 1.11), wr=(0.245, -0.01, 0.865),
         hand_end=(0.25, -0.02, 0.775), thigh=(0.088, 0, 0.905), knee=(0.092, -0.012, 0.50),
         ankle=(0.095, 0.012, 0.085), toe=(0.095, -0.14, 0.02))

def jp(name, side=1):
    x, y, z = J[name]
    return Vector((x * side, y, z))

# Huesos: nombre, padre, cabeza, cola (side: +1 izquierda / -1 derecha)
def bone_defs():
    b = [("Raiz", None, Vector((0, 0, 0)), Vector((0, 0.0, 0.15))),
         ("Cadera", "Raiz", jp("hip"), jp("spine")),
         ("Columna", "Cadera", jp("spine"), jp("chest")),
         ("Pecho", "Columna", jp("chest"), jp("neck")),
         ("Cuello", "Pecho", jp("neck"), jp("head")),
         ("Cabeza", "Cuello", jp("head"), jp("head_end"))]
    for s, suf in ((1, "Izq"), (-1, "Der")):
        b += [("Hombro" + suf, "Pecho", Vector((0.03 * s, 0, 1.385)), jp("sh", s)),
              ("Brazo" + suf, "Hombro" + suf, jp("sh", s), jp("el", s)),
              ("Antebrazo" + suf, "Brazo" + suf, jp("el", s), jp("wr", s)),
              ("Mano" + suf, "Antebrazo" + suf, jp("wr", s), jp("hand_end", s)),
              ("Muslo" + suf, "Cadera", jp("thigh", s), jp("knee", s)),
              ("Pierna" + suf, "Muslo" + suf, jp("knee", s), jp("ankle", s)),
              ("Pie" + suf, "Pierna" + suf, jp("ankle", s), jp("toe", s))]
    return b

def build_armature(col, name="Esqueleto"):
    old = bpy.data.objects.get(name)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    arm = bpy.data.armatures.new(name)
    ob = bpy.data.objects.new(name, arm); col.objects.link(ob)
    bt.select_only(ob)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    for nm, parent, h, t in bone_defs():
        e = arm.edit_bones.new(nm); e.head = h; e.tail = t; e.roll = 0.0
        if parent: e.parent = eb[parent]; e.use_connect = False
        eb[nm] = e
    bpy.ops.object.mode_set(mode='OBJECT')
    arm.display_type = 'STICK'
    return ob

# ------------------------------------------------------------------ tipos de cuerpo
BODIES = {
    "Hombre": dict(pelvis=(0.155, 0.105), waist=(0.14, 0.095), chest=(0.18, 0.112), neck_r=0.05,
                   thigh=0.083, knee=0.058, ankle=0.044, arm=0.054, elbow=0.044, wrist=0.034, head_s=1.0,
                   head_r=(0.088, 0.1, 0.113)),
    "Mujer": dict(pelvis=(0.165, 0.11), waist=(0.122, 0.088), chest=(0.16, 0.108), neck_r=0.043,
                  thigh=0.084, knee=0.054, ankle=0.04, arm=0.046, elbow=0.038, wrist=0.03, head_s=0.97,
                  head_r=(0.085, 0.097, 0.11)),
    "Nene": dict(pelvis=(0.16, 0.11), waist=(0.15, 0.105), chest=(0.17, 0.11), neck_r=0.055,
                 thigh=0.088, knee=0.064, ankle=0.05, arm=0.056, elbow=0.05, wrist=0.042, head_s=1.36,
                 head_r=(0.088, 0.1, 0.11)),
}
BODIES["Yukata"] = dict(BODIES["Mujer"], skirt=True)

# Partes (atributo "part"): 0 cuerpo, 1 cabeza, 3 falda, 5 pies, 6 gorra, 7 pelo largo, 8 rodete
ACCESSORIES = {"Hombre": ["Gorra"], "Mujer": ["PeloLargo", "Rodete"], "Yukata": ["PeloLargo", "Rodete"],
               "Nene": ["Gorra", "PeloLargo"]}
ACC_PART = {"Gorra": 6, "PeloLargo": 7, "Rodete": 8}

def head_center(B):
    rz = B["head_r"][2] * B["head_s"]
    return Vector((0, -0.008, J["head"][2] + rz * 0.93))

def head_radii(B):
    return Vector(B["head_r"]) * B["head_s"]

def build_head(bm, B):
    hc = head_center(B); hr = head_radii(B)
    vs = bt.ellipsoid(bm, hc, hr, seg=10, rings=8)
    for v in vs:
        L = Vector(((v.co.x - hc.x) / hr.x, (v.co.y - hc.y) / hr.y, (v.co.z - hc.z) / hr.z))
        if L.z < 0:  # mandibula mas angosta
            v.co.x = hc.x + (v.co.x - hc.x) * (1 - 0.22 * min(1, -L.z))
        if L.y < -0.75 and abs(L.x) < 0.3 and -0.45 < L.z < 0.15:  # nariz
            v.co.y -= 0.014 * hr.y / 0.1
        if L.y < -0.6 and L.z < -0.75:  # menton
            v.co.y -= 0.006
        if L.y > 0.4 and L.z > -0.2:  # nuca
            v.co.y += 0.008
    # orejas
    for s in (1, -1):
        e = bt.ellipsoid(bm, (hc.x + s * hr.x * 0.98, hc.y + hr.y * 0.05, hc.z - hr.z * 0.05),
                         (hr.x * 0.12, hr.y * 0.22, hr.z * 0.3), seg=5, rings=3)
    return hc, hr

def build_body_mesh(kind, col):
    B = BODIES[kind]
    V, E, R = [], [], []
    def v(co, r):
        V.append(tuple(co)); R.append(r); return len(V) - 1
    pel = v(Vector(J["hip"]) + Vector((0, 0, 0.02)), B["pelvis"])
    wai = v(Vector((0, 0, 1.07)), B["waist"])
    che = v(Vector((0, 0, 1.26)), B["chest"])
    nb = v(Vector((0, 0, 1.40)), (B["chest"][0] * 0.4, B["chest"][1] * 0.55))
    nt = v(Vector((0, 0.004, 1.5)), (B["neck_r"], B["neck_r"]))
    E += [(pel, wai), (wai, che), (che, nb), (nb, nt)]
    if not B.get("skirt"):
        for s in (-1, 1):
            h = v(jp("thigh", s), B["thigh"]); k = v(jp("knee", s), B["knee"]); a = v(jp("ankle", s), B["ankle"])
            E += [(pel, h), (h, k), (k, a)]
    for s in (-1, 1):
        sh = v(jp("sh", s), B["arm"]); el = v(jp("el", s), B["elbow"]); wr = v(jp("wr", s), B["wrist"])
        ha = v(jp("hand_end", s), (B["wrist"] * 1.08, B["wrist"] * 0.72))
        E += [(nb, sh), (sh, el), (el, wr), (wr, ha)]
    body = bt.skin_mesh(kind + "_cuerpo", V, E, R, col)
    bt.add_mod_apply(body, 'SUBSURF', levels=1, render_levels=1)
    bt.set_part(body, 0)
    objs = [body]
    if B.get("skirt"):
        pr = B["pelvis"]
        sk = bt.skin_chain(kind + "_falda", [(0, 0, 1.06), (0, 0, 0.9), (0, 0.004, 0.5), (0, 0.01, 0.1)],
                           [(B["waist"][0] * 1.02, B["waist"][1] * 1.04), (pr[0] * 1.06, pr[1] * 1.1),
                            (pr[0] * 0.98, pr[1] * 1.04), (pr[0] * 0.8, pr[1] * 0.9)], col, subsurf=1)
        bt.set_part(sk, 3); objs.append(sk)
    bm = bmesh.new()
    hc, hr = build_head(bm, B)
    head = bt.mesh_from_bm(kind + "_cabeza", bm, col); bt.set_part(head, 1); objs.append(head)
    for s in (-1, 1):
        bm = bmesh.new()
        c = Vector((0.095 * s, -0.045, 0.045)) if kind != "Nene" else Vector((0.095 * s, -0.04, 0.05))
        r = (0.05, 0.125, 0.048) if kind != "Nene" else (0.058, 0.13, 0.055)
        vs = bt.ellipsoid(bm, c, r, seg=6, rings=4)
        for vv in vs:
            if vv.co.z < 0.0: vv.co.z = 0.0
        foot = bt.mesh_from_bm(kind + "_pie", bm, col); bt.set_part(foot, 5); objs.append(foot)
    # accesorios (en la misma malla para compartir el UV; despues se separan)
    for acc in ACCESSORIES[kind]:
        bm = bmesh.new()
        if acc == "Gorra":
            vs = bt.ellipsoid(bm, hc, hr * 1.08, seg=10, rings=6)
            dead = [vv for vv in vs if (vv.co.z - hc.z) / (hr.z * 1.08) < 0.22]
            bmesh.ops.delete(bm, geom=dead, context='VERTS')
            # visera
            y0 = hc.y - hr.y * 0.92; z0 = hc.z + hr.z * 0.3
            pts = [(-0.085, y0 + 0.02), (0.085, y0 + 0.02), (0.07, y0 - 0.075), (-0.07, y0 - 0.075)]
            vv = [bm.verts.new((x * B["head_s"], y, z0 - (0.01 if y < y0 else 0))) for x, y in pts]
            bm.faces.new(vv); bm.faces.new(list(reversed([bm.verts.new((x * B["head_s"], y, z0 - 0.012 - (0.01 if y < y0 else 0))) for x, y in pts])))
        elif acc == "PeloLargo":
            vs = bt.ellipsoid(bm, hc + Vector((0, 0.004, 0.004)), hr * 1.06, seg=10, rings=6)
            dead = [vv for vv in vs if (vv.co.y - hc.y) / hr.y < -0.35 and (vv.co.z - hc.z) / hr.z < 0.55]
            bmesh.ops.delete(bm, geom=dead, context='VERTS')
            # la caida por detras hasta los hombros
            ret = bmesh.ops.create_cube(bm, size=1.0)
            for vv in ret["verts"]:
                vv.co = Vector((vv.co.x * hr.x * 1.9, vv.co.y * 0.05 + hr.y * 0.72 + hc.y,
                                vv.co.z * hr.z * 1.5 + hc.z - hr.z * 1.0))
        elif acc == "Rodete":
            bt.ellipsoid(bm, hc + Vector((0, hr.y * 0.95, hr.z * 0.5)), (0.048 * B["head_s"],) * 3, seg=6, rings=4)
        o = bt.mesh_from_bm(kind + "_" + acc, bm, col); bt.set_part(o, ACC_PART[acc]); objs.append(o)
    ob = bt.join(objs, kind)
    bt.shade(ob, True)
    return ob

def split_part(ob, part, name):
    """Copia ob con solo las caras de 'part' (y se las saca a ob)."""
    new = ob.copy(); new.data = ob.data.copy(); new.name = name; new.data.name = name
    for c in ob.users_collection: c.objects.link(new)
    for o, keep in ((new, True), (ob, False)):
        bm = bmesh.new(); bm.from_mesh(o.data)
        lay = bm.faces.layers.int.get("part")
        dead = [f for f in bm.faces if (f[lay] == part) != keep]
        bmesh.ops.delete(bm, geom=dead, context='FACES')
        bm.to_mesh(o.data); bm.free()
    return new

# ------------------------------------------------------------------ pesos (sin calor de huesos)
def _seg_dist(P, a, b):
    ab = b - a; t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1)
    return np.linalg.norm(P - (a + t[:, None] * ab), axis=1), t

def skin_weights(ob, arm_ob, kind):
    B = BODIES[kind]
    me = ob.data; n = len(me.vertices)
    P = np.zeros(n * 3, np.float32); me.vertices.foreach_get("co", P); P = P.reshape(-1, 3)
    # parte por vertice (la de alguna de sus caras)
    vpart = np.zeros(n, np.int32)
    pa = np.zeros(len(me.polygons), np.int32); me.attributes["part"].data.foreach_get("value", pa)
    for poly in me.polygons:
        for vi in poly.vertices: vpart[vi] = pa[poly.index]
    W = {}
    def add(name, idx, w):
        W.setdefault(name, np.zeros(n, np.float32))[idx] += w
    A = lambda nm, s=1: np.array(jp(nm, s), np.float32)
    # extremidades: (nombre de grupo, [(hueso, a, b, ra, rb)])
    limbs = {"torso": [("Cadera", np.array([0, 0, 0.85], np.float32), A("spine"), max(B["pelvis"]), max(B["waist"])),
                       ("Columna", A("spine"), A("chest"), max(B["waist"]), max(B["chest"])),
                       ("Pecho", A("chest"), A("neck"), max(B["chest"]), max(B["chest"]) * 0.6),
                       ("Cuello", A("neck"), A("head") + np.array([0, 0, 0.03], np.float32), B["neck_r"], B["neck_r"])]}
    for s, suf in ((1, "Izq"), (-1, "Der")):
        limbs["brazo" + suf] = [("Brazo" + suf, A("sh", s), A("el", s), B["arm"], B["elbow"]),
                                ("Antebrazo" + suf, A("el", s), A("wr", s), B["elbow"], B["wrist"]),
                                ("Mano" + suf, A("wr", s), A("hand_end", s), B["wrist"], B["wrist"])]
        if not B.get("skirt"):
            limbs["pierna" + suf] = [("Muslo" + suf, A("thigh", s), A("knee", s), B["thigh"], B["knee"]),
                                     ("Pierna" + suf, A("knee", s), A("ankle", s), B["knee"], B["ankle"])]
    body = (vpart == 0)
    idx_all = np.where(body)[0]; Pb = P[idx_all]
    best = np.full(len(idx_all), 1e9); best_l = np.empty(len(idx_all), object)
    for ln, segs in limbs.items():
        nd = np.full(len(idx_all), 1e9)
        for _, a, b, ra, rb in segs:
            d, t = _seg_dist(Pb, a, b); r = ra + (rb - ra) * t
            nd = np.minimum(nd, d / r)
        m = nd < best; best[m] = nd[m]; best_l[m] = ln
    for ln, segs in limbs.items():
        sel = idx_all[best_l == ln]
        if len(sel) == 0: continue
        Q = P[sel]
        ds = np.stack([_seg_dist(Q, a, b)[0] for _, a, b, _, _ in segs], 1)
        w = 1.0 / (ds + 0.02) ** 4
        # solo los dos mas cercanos
        order = np.argsort(-w, 1)
        mask = np.zeros_like(w, bool); mask[np.arange(len(sel)), order[:, 0]] = True
        if w.shape[1] > 1: mask[np.arange(len(sel)), order[:, 1]] = True
        w = np.where(mask, w, 0); w /= w.sum(1, keepdims=True)
        # raiz de brazos y piernas: un poco del torso
        first = segs[0]
        d0, t0 = _seg_dist(Q, first[1], first[2])
        root_w = np.clip(1 - t0 / 0.25, 0, 1) * 0.5 if ln != "torso" else np.zeros(len(sel))
        w *= (1 - root_w)[:, None]
        for k, sg in enumerate(segs): add(sg[0], sel, w[:, k])
        if ln.startswith("brazo"): add("Pecho", sel, root_w)
        if ln.startswith("pierna"): add("Cadera", sel, root_w)
    # cabeza y accesorios
    for p in (1, 6, 7, 8):
        sel = np.where(vpart == p)[0]
        if len(sel) == 0: continue
        z = P[sel, 2]
        low = np.clip((J["head"][2] + 0.03 - z) / 0.06, 0, 1) if p == 1 else np.zeros(len(sel))
        add("Cabeza", sel, 1 - low * 0.5); add("Cuello", sel, low * 0.5)
    # pies
    for s, suf in ((1, "Izq"), (-1, "Der")):
        sel = np.where((vpart == 5) & (np.sign(P[:, 0]) == s))[0]
        add("Pie" + suf, sel, np.full(len(sel), 0.85)); add("Pierna" + suf, sel, np.full(len(sel), 0.15))
    # falda: sigue a las dos piernas (mas a la del lado) y arriba a la cadera
    sel = np.where(vpart == 3)[0]
    if len(sel):
        Q = P[sel]; x = Q[:, 0]; z = Q[:, 2]
        side = 1 / (1 + np.exp(-x / 0.035))  # 1 = izquierda
        top = np.clip((z - 0.82) / 0.2, 0, 1)
        knee_t = np.clip((0.86 - z) / (0.86 - 0.5), 0, 1)
        thigh_w = (1 - top) * np.where(z > 0.5, 1 - knee_t * 0.5, 0.5 * np.clip((z - 0.1) / 0.4, 0, 1))
        shin_w = (1 - top) - thigh_w
        add("Cadera", sel, top)
        add("MusloIzq", sel, thigh_w * side); add("MusloDer", sel, thigh_w * (1 - side))
        add("PiernaIzq", sel, shin_w * side); add("PiernaDer", sel, shin_w * (1 - side))
    # escribir grupos
    ob.vertex_groups.clear()
    for name, w in W.items():
        g = ob.vertex_groups.new(name=name)
        for i in np.where(w > 0.001)[0]:
            g.add([int(i)], float(w[i]), 'REPLACE')
    ob.parent = arm_ob
    m = ob.modifiers.new("Esqueleto", 'ARMATURE'); m.object = arm_ob
    return ob

# ------------------------------------------------------------------ pintura
def _hash(P, s=1.0):
    q = np.floor(P * s)
    return np.modf(np.sin(q[:, 0] * 12.9898 + q[:, 1] * 78.233 + q[:, 2] * 37.719) * 43758.5453)[0] % 1.0

def paint(kind, look):
    B = BODIES[kind]
    C = {k: bt.hexc(v) for k, v in look["colors"].items()}
    hc = np.array(head_center(B)); hr = np.array(head_radii(B))
    sh_x = J["sh"][0]
    def fn(P, N, part):
        n = len(P)
        x, y, z = P[:, 0], P[:, 1], P[:, 2]
        ax = np.abs(x)
        col = np.zeros((n, 3), np.float32); col[:] = C["top"]
        b0 = part == 0
        arm = b0 & (ax > sh_x - 0.04) & (z < 1.43) & (z > 0.7)
        legs = b0 & (z < 0.9) & ~arm
        waist_z = look.get("waist_z", 1.0)
        lower = b0 & ~arm & (z < waist_z)
        col[lower] = C["bottom"]
        if look.get("onepiece"):
            col[lower] = C["top"]
        sleeve = {"long": 0.885, "mid": 1.05, "short": 1.25, "none": 1.36}[look.get("sleeves", "short")]
        armskin = arm & (z < sleeve)
        col[armskin] = C["skin"]
        hands = arm & (z < 0.885)
        col[hands] = C["skin"]
        if look.get("gloves"): col[hands] = C["gloves"]
        if look.get("shorts"):
            col[legs & (z < 0.62)] = C["skin"]
        if kind == "Yukata": legs = np.zeros(n, bool)
        neck = b0 & (z > 1.405) & (ax < 0.075)
        col[neck] = C["skin"]
        front = y < -0.02
        # escotes y cuellos
        nk = look.get("neck", "round")
        if nk == "v":
            vz = 1.30 + ax * 2.3
            col[b0 & front & ~arm & (z > vz) & (ax < 0.075)] = C["skin"]
            col[b0 & front & ~arm & (np.abs(z - vz) < 0.016) & (ax < 0.09)] = C.get("trim", C["top"])
        elif nk == "round":
            col[b0 & front & ~arm & (z > 1.375) & (ax < 0.07)] = C["skin"]
            col[b0 & ~arm & (np.abs(z - 1.38 - 0.02 * (y > 0)) < 0.012) & (ax < 0.085)] = C["top"] * 0.75
        elif nk == "shirt":
            col[b0 & front & ~arm & (z > 1.36 + ax * 1.2) & (ax < 0.05)] = C["skin"]
            collar = b0 & ~arm & (z > 1.35) & (z < 1.42) & (ax < 0.1) & ~((z > 1.36 + ax * 1.2) & front & (ax < 0.05))
            col[collar] = C.get("collar", C["top"] * 1.08)
            placket = b0 & front & ~arm & (ax < 0.008) & (z > waist_z) & (z < 1.36)
            col[placket] = C["top"] * 0.8
            btn = placket & (np.modf((z - waist_z) / 0.07)[0] < 0.2)
            col[btn] = C.get("collar", np.array([0.9, 0.9, 0.85]))
        elif nk == "hood":
            col[b0 & ~arm & (z > 1.36) & (y > 0.0) & (ax < 0.13)] = C["top"] * 0.85
        # campera abierta: remera adentro
        if "inner" in C:
            col[b0 & front & ~arm & (ax < 0.06) & (z > waist_z - 0.06) & (z < 1.38)] = C["inner"]
            col[b0 & front & ~arm & (np.abs(ax - 0.062) < 0.008) & (z > waist_z - 0.06)] = C["top"] * 0.7
        # dibujos
        pat = look.get("pattern")
        clothes = (b0 & ~armskin & ~neck & ~hands & ~(legs & look.get("shorts", False) & (z < 0.62))) | (part == 3)
        upper = clothes & ((z > waist_z) | (part == 3) | bool(look.get("onepiece")))
        if pat == "flores" or pat == "lunares":
            f = 12 if pat == "flores" else 18
            q = np.stack([x * f + y * f * 0.7, z * f], 1); fr = q - np.floor(q) - 0.5
            on = ((fr ** 2).sum(1) < (0.07 if pat == "flores" else 0.04)) & ((np.floor(q[:, 0]) + np.floor(q[:, 1])) % 2 == 0)
            col[upper & on] = C["trim"]
            if pat == "flores":
                ctr = ((fr ** 2).sum(1) < 0.012) & ((np.floor(q[:, 0]) + np.floor(q[:, 1])) % 2 == 0)
                col[upper & ctr] = C.get("trim2", C["trim"] * 0.7)
        elif pat == "rayas":
            col[upper & (np.floor(z * 28) % 2 == 0)] = C["trim"]
        elif pat == "cuadros":
            a = (np.floor((x + y) * 16) % 2 == 0); b = (np.floor(z * 16) % 2 == 0)
            col[upper & a] = col[upper & a] * 0.7 + C["trim"] * 0.3
            col[upper & b] = col[upper & b] * 0.7 + C["trim"] * 0.3
            col[upper & a & b] = C["trim"] * 0.8
        elif pat == "kasuri":  # rombos chicos en la espalda del happi
            q = np.stack([(x + z) * 13, (z - x) * 13], 1); fr = np.abs(q - np.floor(q) - 0.5)
            on = (y > 0.04) & (ax < 0.13) & (z > 1.05) & (z < 1.33) & ((fr[:, 0] < 0.1) | (fr[:, 1] < 0.1))
            col[clothes & on & ~arm] = C["trim"]
        # happi: borde y cinta
        if look.get("happi"):
            col[b0 & ~arm & ~legs & (np.abs(z - 0.95) < 0.022)] = C["trim"]
            col[arm & (np.abs(z - sleeve - 0.015) < 0.018)] = C["trim"]
            col[b0 & front & ~arm & (np.abs(ax - (0.06 - (1.3 - z) * 0.05)) < 0.01) & (z < 1.33) & (z > 0.95)] = C["trim"]
        # cinto u obi
        if "belt" in C:
            hw = 0.055 if kind == "Yukata" or look.get("obi") else 0.016
            bz = 1.02 if kind == "Yukata" else waist_z + 0.005
            band = (b0 | (part == 3)) & ~arm & (np.abs(z - bz) < hw)
            col[band] = C["belt"]
            if kind != "Yukata" and not look.get("obi"):
                col[band & front & (ax < 0.018)] = np.array([0.6, 0.55, 0.4])  # hebilla
        # delantal
        if "apron" in C:
            ap = b0 & front & (ax < 0.13) & (z < 1.3) & (z > 0.58) & ~arm
            col[ap] = C["apron"]
            col[b0 & ~arm & (np.abs(z - 1.0) < 0.01)] = C["apron"] * 0.85  # tira
        # jeans: costuras y bolsillos
        if look.get("jeans"):
            seam = legs & (np.abs(ax - 0.088) > 0.075) & (np.abs(ax - 0.088) < 0.085)
            col[seam] = C["bottom"] * 1.25
            pock = b0 & ~arm & front & (z < waist_z - 0.02) & (z > waist_z - 0.07) & (np.abs(ax - 0.1) < 0.035) & (np.abs(z - (waist_z - 0.02) + (ax - 0.065)) < 0.012)
            col[pock] = C["bottom"] * 1.25
        # falda
        sk = part == 3
        if sk.any() and not pat:
            col[sk] = C["bottom"] if not look.get("onepiece") else C["top"]
        # zapatos
        sh = part == 5
        col[sh] = C["shoes"]
        col[sh & (z < 0.018)] = C.get("sole", C["shoes"] * 0.6 + 0.25)
        if look.get("geta"):
            col[sh & (z < 0.03)] = bt.hexc("#8a6a44"); col[sh & (z >= 0.03)] = C["skin"]
            col[sh & (np.abs(x - np.sign(x) * 0.095) < 0.01) & (y < -0.05) & (z > 0.03)] = C.get("trim", bt.hexc("#a83226"))
        # accesorios
        col[part == 6] = C.get("cap", C["top"])
        acc_cap = part == 6
        col[acc_cap & (z < head_center(B)[2] + head_radii(B)[2] * 0.32)] = C.get("cap", C["top"]) * 0.8
        col[(part == 7) | (part == 8)] = C["hair"]
        hair_acc = (part == 7) | (part == 8)
        hn = 0.85 + 0.15 * (np.sin(x * 260 + np.sin(z * 40) * 2) * 0.5 + 0.5)
        col[hair_acc] *= hn[hair_acc, None]
        # cabeza
        hd = part == 1
        col[hd] = _face(P[hd], N[hd], hc, hr, C, look)
        # pliegues y ruido de tela
        fold = np.ones(n, np.float32)
        fold[arm] *= 1 - 0.12 * np.exp(-((z[arm] - 1.11) / 0.03) ** 2)            # codo
        fold[legs] *= 1 - 0.12 * np.exp(-((z[legs] - 0.5) / 0.035) ** 2)          # rodilla
        crotch = b0 & ~arm & (ax < 0.06) & (z > 0.8) & (z < 0.93)
        fold[crotch] *= 0.82
        under = b0 & ~arm & (ax > 0.13) & (z > 1.25) & (z < 1.36)                 # axila
        fold[under] *= 0.85
        chin = neck & (z > 1.43) & front
        fold[chin] *= 0.8
        noise = 0.95 + 0.1 * _hash(P, 90)
        cloth = ~hd & ~hair_acc
        col[cloth] *= (fold * noise)[cloth, None]
        # luz de arriba horneada (suave)
        ao = 0.8 + 0.2 * np.clip(N[:, 2] * 0.5 + 0.5, 0, 1)
        ao[legs] *= 0.92 + 0.08 * np.clip((z[legs] - 0.1) / 0.8, 0, 1)
        col *= ao[:, None]
        return col, np.zeros_like(col)
    return fn

def _face(P, N, hc, hr, C, look):
    L = (P - hc) / hr
    lx, ly, lz = L[:, 0], L[:, 1], L[:, 2]
    ax = np.abs(lx)
    skin = C["skin"]
    col = np.repeat(skin[None], len(P), 0)
    front = ly < -0.3
    # orejas (mas rojizas) y sombra
    ear = (ax > 0.95) & (np.abs(lz + 0.05) < 0.3) & (np.abs(ly - 0.05) < 0.24)
    col[ear] = skin * np.array([1.0, 0.9, 0.86])
    # mejillas
    cheek = front & (np.abs(ax - 0.5) < 0.18) & (np.abs(lz + 0.22) < 0.14)
    col[cheek] = col[cheek] * 0.94 + bt.hexc(look.get("blush", "#c06a5a")) * 0.06
    # cuencas
    sock = front & (np.abs(ax - 0.37) < 0.22) & (lz > -0.06) & (lz < 0.24)
    col[sock] *= 0.88
    # nariz: luz en el puente, sombra a los costados, fosas
    bridge = front & (ax < 0.07) & (lz > -0.25) & (lz < 0.2)
    col[bridge] *= 1.05
    side = front & (ax > 0.07) & (ax < 0.17) & (lz > -0.32) & (lz < 0.0)
    col[side] *= 0.88
    nostril = front & (np.abs(ax - 0.08) < 0.05) & (np.abs(lz + 0.33) < 0.04)
    col[nostril] *= 0.6
    under_nose = front & (ax < 0.12) & (np.abs(lz + 0.4) < 0.04)
    col[under_nose] *= 0.9
    # boca
    lips = front & (ax < 0.22 - np.abs(lz + 0.52) * 0.8) & (np.abs(lz + 0.52) < 0.07)
    col[lips] = col[lips] * 0.7 + bt.hexc(look.get("lips", "#9a4a42")) * 0.3
    line = front & (ax < 0.2) & (np.abs(lz + 0.51) < 0.022)
    col[line] = skin * 0.45
    # menton y mandibula (sombra abajo)
    jaw = lz < -0.72
    col[jaw] *= 0.9
    if look.get("beard"):
        b = (lz < -0.25) & (ly < 0.2) & ~(front & (ax < 0.2) & (lz > -0.6) & (lz < -0.42))
        col[b] = col[b] * 0.72 + C["hair"] * 0.28
    # ojos
    eye = front & (np.abs(ax - 0.37) < 0.15) & (np.abs(lz - 0.07) < 0.055)
    col[eye] = bt.hexc("#cfc6b8")
    iris = eye & (np.abs(ax - 0.36) < 0.065)
    col[iris] = bt.hexc(look.get("eyes", "#2a1a12"))
    lid = front & (np.abs(ax - 0.37) < 0.17) & (np.abs(lz - 0.13) < 0.03)
    col[lid] = skin * 0.35
    brow = front & (np.abs(ax - 0.36) < 0.19) & (np.abs(lz - 0.27 - (0.04 - np.abs(ax - 0.36) * 0.3)) < 0.04)
    hairc = C["hair"]
    col[brow] = hairc * 0.85 + skin * 0.15
    # pelo
    hs = look.get("hair_style", "corto")
    if hs == "corto":
        hair = (lz > 0.48 - 0.1 * (ax > 0.5)) | ((ly > -0.15) & (lz > -0.3)) | ((ax > 0.78) & (lz > 0.15) & ~ear)
    elif hs == "flequillo":
        hair = (lz > 0.36) | ((ly > -0.3) & (lz > -0.55)) | ((ax > 0.62) & (lz > -0.4) & ~ear)
    elif hs == "atado":
        hair = (lz > 0.45) | ((ly > -0.1) & (lz > -0.15)) | ((ax > 0.8) & (lz > 0.1) & ~ear)
    elif hs == "rapado":
        hair = (lz > 0.55) | ((ly > 0.05) & (lz > -0.15))
    elif hs == "pelado":
        hair = ((ly > 0.25) & (lz > -0.25) & (lz < 0.5)) | ((ax > 0.82) & (lz > -0.05) & (lz < 0.38) & ~ear)
    else:
        hair = np.zeros(len(P), bool)
    hn = 0.84 + 0.16 * (np.sin(lx * 31 + np.sin(lz * 9) * 2) * 0.5 + 0.5)
    col[hair] = hairc * hn[hair, None]
    if hs == "rapado":
        col[hair] = col[hair] * 0.5 + skin * 0.5
    if "band" in C:
        bm = np.abs(lz - 0.4 + 0.08 * (ly > 0)) < 0.1
        col[bm] = C["band"]
    # orejas encima del pelo
    col[ear] = skin * np.array([0.97, 0.86, 0.82])
    col[ear & (ly < 0.05) & (np.abs(lz + 0.05) < 0.12)] *= 0.8
    return col

# ------------------------------------------------------------------ armado completo de un tipo
def build_kind(kind, col, arm_ob, looks, tex_dir, size=128, head_uv=4.2, tris=None):
    ob = build_body_mesh(kind, col)
    if tris:
        t = bt.tri_count(ob)
        if t > tris: bt.decimate(ob, tris / t)
    bt.smart_uv(ob)
    bt.scale_part_uvs(ob, {1: head_uv})
    images = {}
    for name, look in looks.items():
        im, _ = bt.bake(ob, size, paint(kind, look), "Gente_" + name)
        im.filepath_raw = tex_dir + "Gente_" + name + ".png"; im.file_format = 'PNG'; im.save()
        images[name] = im
    accs = []
    for acc in ACCESSORIES[kind]:
        a = split_part(ob, ACC_PART[acc], kind + "_" + acc)
        accs.append(a)
    for o in [ob] + accs:
        skin_weights(o, arm_ob, kind)
    return ob, accs, images
