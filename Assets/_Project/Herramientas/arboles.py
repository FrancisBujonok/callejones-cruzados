"""
Paso 92: los arboles de la vereda, del parque y del templo, y un arbusto.

Uso: python arboles.py <carpeta de salida> <carpeta con las fotos de Poly Haven "tree_small_02" (CC0, de Rico Cilliers)>
- corteza(): una tira de la foto del tronco, emparejada para que se repita.
- hojas(): recorta 14 hojas de la foto y arma con ellas cuatro ramitas (cartas con transparencia).
- arbol(): las ramas crecen buscando luz ("space colonization", Runions 2007): se tiran puntos en la copa y cada rama avanza
  hacia los que tiene cerca. Por eso no parece un palo con bochas. En las puntas van las cartas de hojas.
En el color de cada vertice: R = sombra (adentro de la copa es mas oscuro), A = cuanto lo mueve el viento.
"""
import sys
from vehiculos_base import *

HOJAS = [(92, 75, 46, 27, 25), (210, 68, 38, 16, 8), (80, 178, 57, 34, -18), (103, 280, 56, 32, -16), (225, 243, 37, 27, 25), (244, 350, 60, 32, 6), (97, 382, 48, 26, -12), (262, 447, 59, 34, -8), (90, 493, 56, 33, -20), (116, 595, 56, 33, -12),
         (266, 618, 56, 33, 8), (100, 696, 45, 27, -8), (275, 712, 56, 34, -5), (476, 152, 50, 28, 28), (480, 255, 42, 28, 25), (482, 360, 45, 28, 4), (484, 435, 40, 22, 4), (592, 176, 56, 36, -48), (600, 302, 50, 29, -12), (595, 400, 43, 25, -14)]


def corteza(ph, n=1024, m=512):
    B = 110; a = Image.open(ph + "/tree_small_02_diff.png").convert("RGB").crop((14, 300, 270, 1000)).resize((m + B, n + 160), Image.LANCZOS); a = np.asarray(a).astype(float)
    b = np.stack([nd.gaussian_filter(a[..., i], 70) for i in range(3)], -1); a = a / b * b.mean((0, 1))                            # sin manchas grandes: se repite sin que se note
    t = np.linspace(0, 1, 160)[:, None, None]; o = a[:n].copy(); o[:160] = a[n:n + 160] * (1 - t) + a[:160] * t
    t = np.linspace(0, 1, B)[None, :, None]; q = o[:, :m].copy(); q[:, :B] = o[:, m:m + B] * (1 - t) + o[:, :B] * t; return Image.fromarray(np.clip(q * 1.02, 0, 255).astype(np.uint8))


def sprites(ph):
    a = Image.open(ph + "/tree_small_02_leaves_diff.png").convert("RGB").resize((1536, 1536), Image.LANCZOS); out = []
    for x, y, la, lb, g in HOJAS:
        x, y, la, lb = [2 * q for q in (x, y, la, lb)]; c = a.crop((x - 130, y - 130, x + 130, y + 130)).rotate(g, Image.BICUBIC); q = c.crop((int(130 - la), int(130 - lb), int(130 + la), int(130 + lb))).resize((160, 88), Image.LANCZOS)
        yy, xx = np.mgrid[0:88, 0:160]; u = (xx - 79.5) / 78; v = (yy - 43.5) / 42; m = np.clip((0.93 * np.clip(1 - np.abs(u) ** 2.2, 0, 1) ** 0.72 - np.abs(v)) * 14, 0, 1); q = np.asarray(q).astype(float); l = q.mean(-1); q = np.where((l > 150)[..., None], q[40:48, 60:100].mean((0, 1)), q); out.append((q, m))
    return out


def hojas(ph, n=2048):
    """Cuatro ramitas. Cada una: un tallo que sale de abajo, tallitos a los costados y hojas alternadas, de atras hacia adelante."""
    sp = sprites(ph); col = np.zeros((n, n, 3)) + np.array([52, 74, 34.0]); alf = np.zeros((n, n)); c = n // 2; r = np.random.default_rng(7)
    for i in range(4):
        C = np.zeros((c, c, 3)) + np.array([52, 74, 34.0]); A = np.zeros((c, c)); ox, oy = (i % 2) * c, (i // 2) * c; im = Image.new("RGBA", (c, c)); d = ImageDraw.Draw(im); tal = []
        def rama(x, y, g, largo, ancho, nivel):
            pts = [(x, y)]; k = int(largo / 22)
            for j in range(k):
                g += r.normal(0, 0.045); x += math.cos(g) * 22; y -= math.sin(g) * 22; t = (j + 1) / k
                if not (78 < x < c - 78 and y > 84): break                                                                   # no se sale de la carta
                pts.append((x, y))
                if nivel < 2 and j > 1 and r.random() < (0.66 if nivel == 0 else 0.22): rama(x, y, g + r.choice((-1, 1)) * r.uniform(0.5, 1.0), largo * r.uniform(0.40, 0.66) * (1.15 - t * 0.55), ancho * 0.6, nivel + 1)
                if nivel > 0 or j > k * 0.35:
                    for s in ((-1, 1) if r.random() < 0.34 else (r.choice((-1, 1)),)):
                        if r.random() < 0.55: tal.append((x, y, g + s * r.uniform(0.5, 1.15), r.random()))
            tal.append((pts[-1][0], pts[-1][1], g, r.random())); d.line([(a, b) for a, b in pts], fill=(92, 78, 54, 255), width=max(2, int(ancho)), joint="curve")
        rama(c / 2, c - 6, math.pi / 2 + r.normal(0, 0.04), c * 0.80, 13, 0); q = np.asarray(im).astype(float); C = np.where(q[..., 3:] > 0, q[..., :3], C); A = np.maximum(A, q[..., 3] / 255)
        r.shuffle(tal); tal = sorted(tal, key=lambda t: t[3])
        for k, (x, y, g, z) in enumerate(tal):
            s, m = sp[r.integers(len(sp))]; e = r.uniform(0.44, 0.70); w, h = int(160 * e), int(88 * e * r.uniform(0.7, 1.0)); luz = 0.62 + 0.62 * k / len(tal); S = np.clip(s * luz * np.array([0.98 + r.uniform(-0.06, 0.14), 0.93, 0.82 + r.uniform(-0.1, 0.1)]), 0, 255)
            b = np.zeros((88, 340, 4), np.uint8); med = S[30:58, 30:130].mean((0, 1)); b[..., :3] = med; b[:, 174:334, :3] = S; b[:, 174:334, 3] = m * 255; b[:, 166:174, :3] = S[44, 4]; b[41:47, 168:178] = (96, 112, 58, 255)
            b = Image.fromarray(b).resize((int(340 * e), h), Image.LANCZOS).rotate(math.degrees(g), Image.BICUBIC, expand=True, fillcolor=(int(med[0]), int(med[1]), int(med[2]), 0)); x0, y0 = int(x - b.width / 2), int(y - b.height / 2); X0, Y0, X1, Y1 = max(0, x0), max(0, y0), min(c, x0 + b.width), min(c, y0 + b.height)
            if X1 <= X0 or Y1 <= Y0: continue
            b = np.asarray(b).astype(float)[Y0 - y0:Y1 - y0, X0 - x0:X1 - x0]; a = b[..., 3] / 255; som = nd.gaussian_filter(a, 5); D = C[Y0:Y1, X0:X1] * (1 - 0.35 * som[..., None]); C[Y0:Y1, X0:X1] = D * (1 - a[..., None]) + b[..., :3] * a[..., None]; A[Y0:Y1, X0:X1] = np.maximum(A[Y0:Y1, X0:X1], a)
        A[:4] = A[-3:] = 0; A[:, :4] = A[:, -4:] = 0; col[oy:oy + c, ox:ox + c] = C; alf[oy:oy + c, ox:ox + c] = A
    ok = alf > 0.5; idx = nd.distance_transform_edt(~ok, return_distances=False, return_indices=True); bord = col[idx[0], idx[1]]; col = np.where((alf > 0.9)[..., None], col, bord)          # el color sigue por abajo del borde: sin halo
    im = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)); im.putalpha(Image.fromarray((alf * 255).astype(np.uint8))); return im


class Arbol(Malla):
    def __init__(s): super().__init__(); s.n, s.col = [], []
    def q(s, pts, uvs, ns, cols, mat):
        i = len(s.v); s.v += [tuple(p) for p in pts]; s.uv += uvs; s.n += [tuple(x) for x in ns]; s.col += cols; s.f.append(tuple(range(i, i + len(pts)))); s.mat.append(mat)
    def carta(s, base, d, lado, largo, ancho, celda, cen, R, esp, viento=(0.35, 1.0)):
        """Una carta de hojas, doblada al medio (dos tramos) para que no se note plana."""
        d = d / np.linalg.norm(d); lado = lado - d * np.dot(lado, d); lado /= np.linalg.norm(lado); nn = np.cross(d, lado); cx, cy = (celda % 2) * 0.5, (1 - celda // 2) * 0.5; fila = []
        for t, curva_ in ((0, 0), (0.5, 0.07), (1, -0.04)):
            p = base + d * largo * t + nn * largo * curva_; fila.append([p - lado * ancho / 2, p + lado * ancho / 2])
        for k in range(2):
            t0, t1 = k * 0.5, (k + 1) * 0.5; p = [fila[k][0], fila[k][1], fila[k + 1][1], fila[k + 1][0]]; u = [(0.004, t0), (0.496, t0), (0.496, t1), (0.004, t1)]
            if esp: u = [(0.5 - a, b) for a, b in u]
            uvs = [(cx + a, cy + 0.003 + b * 0.494) for a, b in u]; ns, cs = [], []
            for x, (a, b) in zip(p, u):
                w = (x - cen) / R; l = np.linalg.norm(w); n = w / max(l, 1e-6) * 0.8 + np.array([0, 0.35, 0]); ns.append(n / np.linalg.norm(n)); cs.append((min(1, 0.34 + 0.62 * min(1, l) ** 1.6 + 0.10 * (x[1] - cen[1]) / R[1]), 1, 1, viento[0] + (viento[1] - viento[0]) * b))
            s.q(p, uvs, ns, cs, 1)


def arbol(seed, alto=4.9, tronco=1.75, R=(1.65, 1.40, 1.65), base=0.135, nc=88, tam=0.80):
    r = np.random.default_rng(seed); M = Arbol(); R = np.array(R); cen = np.array([r.normal(0, 0.12), alto - R[1] * 1.02, r.normal(0, 0.12)]); P = []
    while len(P) < 520:
        q = r.uniform(-1, 1, 3); l = np.linalg.norm(q)
        if l < 1 and (l > 0.45 or r.random() < 0.35) and q[1] > -0.80 and not (q[1] < -0.3 and l < 0.55): P.append(cen + q * R * (0.90 + 0.10 * math.sin(3 * math.atan2(q[2], q[0]) + seed)))
    P = np.array(P); N, padre = [np.zeros(3)], [-1]; d = np.array([0, 1.0, 0]); inc = r.normal(0, 0.045, 2)
    while N[-1][1] < tronco: d = d + np.array([inc[0] + r.normal(0, 0.05), 0, inc[1] + r.normal(0, 0.05)]) * 0.5; d[1] = 1; N.append(N[-1] + d / np.linalg.norm(d) * 0.15); padre.append(len(N) - 2); d *= 0.6
    vivos = np.ones(len(P), bool); paso = 0.15
    for _ in range(90):
        X = np.array(N); D = np.linalg.norm(P[vivos][:, None] - X[None], axis=2)
        if not len(D): break
        i = D.argmin(1); m = D.min(1); nuevo = {}
        for k, (a, b) in enumerate(zip(i, m)):
            if b < 1.5: v = P[vivos][k] - X[a]; nuevo.setdefault(a, []).append(v / np.linalg.norm(v))
        if not nuevo: break
        ant = len(N)
        for a, vs in nuevo.items():
            v = np.sum(vs, 0) + r.normal(0, 0.12, 3); pd = X[a] - X[padre[a]] if padre[a] >= 0 else np.array([0, 1.0, 0]); v = v / np.linalg.norm(v) * 0.75 + pd / np.linalg.norm(pd) * 0.45; v /= np.linalg.norm(v); q = X[a] + v * paso
            if min(np.linalg.norm(q - np.array(N[ant:]), axis=1)) > 0.05 if len(N) > ant else True: N.append(q); padre.append(a)
        D = np.linalg.norm(P[:, None] - np.array(N[ant:])[None], axis=2).min(1) if len(N) > ant else np.full(len(P), 9); vivos &= D > 0.30
        if len(N) > 1600: break
    X = np.array(N); hijos = [[] for _ in N]
    for k, p in enumerate(padre):
        if p >= 0: hijos[p].append(k)
    e = 2.35; rad = np.zeros(len(N))
    for k in range(len(N) - 1, -1, -1): rad[k] = 0.0062 if not hijos[k] else sum(rad[h] ** e for h in hijos[k]) ** (1 / e)
    rad = rad * (base / rad[0]) ** np.clip(rad / rad[0], 0.25, 1)
    def tubo(cad, rs):
        lados = 9 if rs[0] > 0.07 else 6 if rs[0] > 0.03 else 4 if rs[0] > 0.014 else 3; an = []; nrm = np.array([1.0, 0, 0.1]); largo = 0
        for j, p in enumerate(cad):
            t = cad[min(j + 1, len(cad) - 1)] - cad[max(j - 1, 0)]; t = t / np.linalg.norm(t); nrm = nrm - t * np.dot(nrm, t); nrm /= np.linalg.norm(nrm); bi = np.cross(t, nrm)
            if j: largo += np.linalg.norm(p - cad[j - 1])
            fl = 1 + (0.75 * max(0, 1 - p[1] / 0.30) ** 2 if rs[0] > 0.07 else 0); ring = []
            for k in range(lados + 1):
                a = 2 * math.pi * k / lados; n = math.cos(a) * nrm + math.sin(a) * bi; z = rs[j] * fl * (1 + (0.10 * math.sin(3 * a + seed) + 0.05 * math.sin(5 * a + p[1] * 2)) * (1 if rs[0] > 0.07 else 0)); ring.append((p + n * z, n, k / lados * max(1, round(rs[0] * 2 * math.pi / 0.42)), largo / 0.95))
            an.append(ring)
        for j in range(len(cad) - 1):
            for k in range(lados):
                c = [an[j][k], an[j][k + 1], an[j + 1][k + 1], an[j + 1][k]]; ns = [x[1] for x in c]; cs = [(min(1, 0.55 + 0.45 * float(x[1][1] * 0.3 + 0.7)) * (1.0 if x[0][1] < tronco else 0.72), 1, 1, min(0.35, (x[0][1] / 5) ** 2 * 0.3)) for x in c]; c, ns, cs = c[::-1], ns[::-1], cs[::-1]; M.q([x[0] for x in c], [(x[2], x[3]) for x in c], ns, cs, 0)
    pila = [(0, None)]
    while pila:
        k, pre = pila.pop(); cad = [k]
        while hijos[cad[-1]]: h = sorted(hijos[cad[-1]], key=lambda q: -rad[q]); cad.append(h[0]); pila += [(q, cad[-2]) for q in h[1:]]
        full = ([pre] if pre is not None else []) + cad
        if rad[k] < 0.0068 and pre is not None: continue
        sel = full[:1] + full[1:-1][::2 if rad[k] > 0.03 else 3] + full[-1:] if len(full) > 3 else full
        if len(sel) < 2: continue
        rs = [min(rad[q], rad[k] * 1.15) for q in sel]; rs[-1] *= 0.5; tubo([X[q] for q in sel], rs)
    punt = [k for k in range(len(N)) if not hijos[k]] + [k for k in range(len(N)) if hijos[k] and rad[k] < 0.0125 and r.random() < 0.3]; r.shuffle(punt); el = []
    for k in punt:                                                                                              # cartas repartidas: ninguna pegada a otra
        if all(np.linalg.norm(X[k] - X[q]) > 0.27 for q in el): el.append(k)
        if len(el) >= nc: break
    for k in el:
        pd = X[k] - X[padre[k]]; w = (X[k] - cen) / R; v = pd / np.linalg.norm(pd) * 0.55 + w / max(0.2, np.linalg.norm(w)) * 0.6 + np.array([0, 0.12, 0]) + r.normal(0, 0.28, 3); v /= np.linalg.norm(v); l = r.uniform(0.80, 1.08) * tam; la = np.cross(v, r.normal(0, 1, 3)); b = X[k] - v * l * 0.30
        for j in range(2): M.carta(b, v + r.normal(0, 0.16, 3), la if j == 0 else np.cross(v, la), l, l * 0.98, int(r.integers(4)), cen, R * 1.25, r.random() < 0.5)
    return M, cen


def arbusto(seed, R=(0.52, 0.55, 0.52), nc=30, alto=0.0):
    r = np.random.default_rng(seed); M = Arbol(); R = np.array(R); cen = np.array([0, alto + R[1] * 0.55, 0])
    for i in range(nc):
        t = (i + 0.5) / nc; y = -0.35 + 1.33 * t; a = i * 2.39996; q = math.sqrt(max(0, 1 - y * y)); v = np.array([q * math.cos(a), y, q * math.sin(a)]); l = r.uniform(0.44, 0.56) * R[1] / 0.55; p = cen + v * R * 0.42; la = np.cross(v, [0, 1, 0.01])
        for j in range(2): M.carta(p, v + r.normal(0, 0.16, 3) + np.array([0, 0.25, 0]), la if j == 0 else np.cross(v, la), l, l, int(r.integers(4)), cen, R * 1.1, r.random() < 0.5, (0.1, 0.45))
    return M, cen


if __name__ == "__main__":
    OUT, PH = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True); corteza(PH).save(OUT + "/Arbol_Corteza.jpg", quality=92); hojas(PH).save(OUT + "/Arbol_Hojas.png")
    for n, (M, c) in {"ArbolA": arbol(3), "ArbolB": arbol(11, 5.1, 1.85, (1.55, 1.50, 1.60)), "ArbolC": arbol(29, 4.6, 1.6, (1.75, 1.25, 1.70)), "Arbusto": arbusto(5)}.items():
        np.savez(f"{OUT}/{n}.npz", v=np.array(M.v), uv=np.array(M.uv), f=np.array([list(f) for f in M.f]), mat=np.array(M.mat), n=np.array(M.n), col=np.array(M.col)); print(n, M.tris(), "triangulos;", sum(1 for m in M.mat if m == 1), "caras de hojas; alto", round(max(p[1] for p in M.v), 2))
