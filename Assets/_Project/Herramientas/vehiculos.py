"""
Paso 92: autos, taxi, utilitario, camioncito y colectivo de la feria.

Uso: python vehiculos.py <carpeta de salida> [modelo ...]
Modelos genericos de los 90, sin marcas. Cada uno deja <nombre>.npz (malla) y dos texturas: Auto_<nombre>.png (color, con la
pintura en gris claro) y Auto_<nombre>_m.png (mascara: brillo, pintura 1, pintura 2). El color de cada auto lo pone el material.
"""
import sys
from vehiculos_base import *


class Auto:
    def __init__(s, nombre, largo, zocalo, medio, cintura, alto, ruedas, r, techo, caida, costillas, hueco=0.065, lados=1, px=None, doble=0.07):
        s.nombre, s.L, s.zoc, s.w, s.ci, s.al, s.ruedas, s.r, s.techo, s.caida, s.cost, s.hueco, s.lados, s.doble = nombre, largo, zocalo, curva(medio), curva(cintura), curva(alto), ruedas, r, techo, caida, costillas, hueco, lados, doble
        s.H = max(b for _, b in alto); s.W = max(b for _, b in medio); s.px = px
    def base(s, z):
        y = s.zoc; R = s.r + s.hueco
        for zw in s.ruedas:
            if abs(z - zw) < R: y = max(y, s.r + math.sqrt(R * R - (z - zw) ** 2))
        return y
    def cab(s, z): return max(0.0, float(s.al(z)) - float(s.ci(z)))                                             # alto del vidrio en ese corte
    def corte(s, z):
        """Los 10 puntos del corte, de abajo hacia el centro del techo (lado derecho)."""
        w, yb, c, t = float(s.w(z)), s.base(z), float(s.ci(z)), float(s.al(z)); H = max(0.0, t - c); d = s.doble
        x5 = w - d; x6 = max(0.1, x5 - s.caida * 0.9 * H); dr = min(0.07, 0.02 + H * 0.15)
        m = lambda k: yb + (c - yb) * k
        return [(w - 0.10, yb), (w - 0.012, yb + min(0.05, (c - yb) * 0.2)), (w, m(0.42)), (w - 0.004, m(0.70)), (w - d * 0.35, c - min(0.03, (c - yb) * 0.15)), (x5, c),
                (x6, c + 0.90 * H), (x6 - dr, c + 0.975 * H), (max(0.05, x6 - dr) * 0.55, c + 0.995 * H), (0.0, t)]
    def zs(s):
        R = s.r + s.hueco; out = set(round(z, 4) for z in s.cost)
        for zw in s.ruedas:
            out = {z for z in out if abs(z - zw) > R + 0.03}
            for a in (0, 22, 45, 67, 90, 113, 135, 158, 180): out.add(round(zw + R * 0.9999 * math.cos(math.radians(a)), 4))
            out |= {round(zw + R + 0.002, 4), round(zw - R - 0.002, 4)}
        return sorted(out)
    def ventana(s, z0, z1, abajo=0.035, arriba=0.86, corte0=0.0, corte1=0.0):
        """El contorno de un vidrio de costado entre z0 y z1 (sigue la cintura y el techo). corte: cuanto se inclina cada punta arriba."""
        ab, ar = [], []
        for t in np.linspace(0, 1, 15):
            z = z0 + (z1 - z0) * t; ab.append((z, float(s.ci(z)) + abajo)); zz = (z0 + corte0) + ((z1 + corte1) - (z0 + corte0)) * t; y = float(s.ci(zz)) + arriba * s.cab(zz)
            ar.append((zz, max(y, float(s.ci(zz)) + abajo)))
        return ab + ar[::-1]


def lienzo(a, n=2048, margen=0.06):
    """Ubica las vistas: costado(s), de arriba (medio), frente y atras."""
    LL, HH, WW = a.L + 2 * margen + 0.1, a.H + 2 * margen, 2 * a.W + 2 * margen + 0.1
    s = min((n - 8) / LL, (n - 16) / (HH * a.lados + WW / 2 + HH), (n - 90) / (2 * WW)); L = Lienzo(n); w, h, t, f = int(LL * s), int(HH * s), int(WW / 2 * s), int(WW * s); y = 2
    for k in range(a.lados): L.vista("lado%d" % k, 2, y, w, h, -LL / 2, -margen, s); y += h + 4
    L.vista("arriba", 2, y, w, t, -LL / 2, 0.0, s); y += t + 4
    L.vista("frente", 2, y, f, h, -WW / 2, -margen, s); L.vista("atras", f + 6, y, f, h, -WW / 2, -margen, s)
    L.vista("parche", 2 * f + 12, y, 70, 280, 0, 0, 70)                                                         # colores lisos: de a 0.5 x 0.5
    for i, (c, m) in enumerate((((26, 26, 28), NEGRO), ((232, 232, 232), PINTURA), ((170, 172, 176), CROMO), ((52, 60, 68), VIDRIO), ((44, 84, 132), (90, 0, 0)), ((126, 92, 58), (25, 0, 0)), ((146, 42, 34), (90, 0, 0)), ((58, 82, 64), (45, 0, 0)))): L.rect("parche", (i % 2) * 0.5, (i // 2) * 0.5, (i % 2) * 0.5 + 0.5, (i // 2) * 0.5 + 0.5, 0, c, m)
    L.suelo = [(L.vistas[v][1] + int((a.H * 0.35) * s), L.vistas[v][1] + h) for v in (["lado%d" % k for k in range(a.lados)] + ["frente"])]
    return L


def parche(L, i):
    u0, v0 = L.uv("parche", (i % 2) * 0.5 + 0.12, (i // 2) * 0.5 + 0.12); u1, v1 = L.uv("parche", (i % 2) * 0.5 + 0.38, (i // 2) * 0.5 + 0.38); return (u0, v0, u1, v1)


def proyecta(a, L, pts, n):
    """La uv de una cara segun para donde mira."""
    c = sum(np.asarray(p) for p in pts) / len(pts); ax, ay, az = abs(n)
    if ax >= 0.85 * max(ay, az): k = "lado%d" % (1 if a.lados == 2 and c[0] < 0 else 0); sg = -1 if k == "lado1" else 1; return [L.uv(k, sg * p[2], p[1]) for p in pts]
    if az > ay: return [L.uv("frente", -p[0], p[1]) for p in pts] if n[2] > 0 else [L.uv("atras", p[0], p[1]) for p in pts]
    if n[1] > 0: return [L.uv("arriba", p[2], abs(p[0])) for p in pts]
    u0, v0, u1, v1 = parche(L, 0); return [(u0 + (u1 - u0) * (i in (1, 2)), v0 + (v1 - v0) * (i in (2, 3))) for i in range(len(pts))]


def normal(p, centro):
    p = [np.asarray(q, float) for q in p]; n = np.cross(p[2] - p[0], p[-1] - p[1]) if len(p) > 3 else np.cross(p[1] - p[0], p[2] - p[0]); l = np.linalg.norm(n)
    if l < 1e-9: return None
    n = n / l; return n if np.dot(n, sum(p) / len(p) - centro) > 0 else -n


def casco(a, L, z0=None, z1=None, M=None):
    """La carroceria: une los cortes, tapa las puntas y hace el hueco de las ruedas."""
    M = M or Malla(); zs = [z for z in a.zs() if (z0 is None or z >= z0 - 1e-6) and (z1 is None or z <= z1 + 1e-6)]; cs = [a.corte(z) for z in zs]; nr = parche(L, 0)
    def quad(p, centro):
        q = []                                                                                                 # sin puntos repetidos (el centro del techo)
        for x in p:
            if not q or np.linalg.norm(np.subtract(x, q[-1])) > 1e-5: q.append(x)
        if len(q) > 2 and np.linalg.norm(np.subtract(q[0], q[-1])) < 1e-5: q.pop()
        if len(q) < 3: return
        n = normal(q, centro)
        if n is not None: M.cara(q, proyecta(a, L, q, n), centro)
    for i in range(len(zs) - 1):
        zc = (zs[i] + zs[i + 1]) / 2
        for k in range(9):
            for sg in (1, -1):
                p = [(sg * cs[i][k][0], cs[i][k][1], zs[i]), (sg * cs[i + 1][k][0], cs[i + 1][k][1], zs[i + 1]), (sg * cs[i + 1][k + 1][0], cs[i + 1][k + 1][1], zs[i + 1]), (sg * cs[i][k + 1][0], cs[i][k + 1][1], zs[i])]
                quad(p, np.array([0, min(a.al(zc) * 0.55, a.H * 0.45), zc]))
        for sg in (1, -1):                                                                                     # por dentro del zocalo y de la rueda: negro
            x0, x1 = cs[i][0][0], cs[i + 1][0][0]; p = [(sg * x0, cs[i][0][1], zs[i]), (sg * x1, cs[i + 1][0][1], zs[i + 1]), (sg * (x1 - 0.28), cs[i + 1][0][1], zs[i + 1]), (sg * (x0 - 0.28), cs[i][0][1], zs[i])]
            M.cara(p, [(nr[0], nr[1]), (nr[2], nr[1]), (nr[2], nr[3]), (nr[0], nr[3])], (0, 99, zc))
    for e, sg in ((0, -1), (-1, 1)):
        c, z = cs[e], zs[e]
        for k in range(9): quad([(c[k][0], c[k][1], z), (-c[k][0], c[k][1], z), (-c[k + 1][0], c[k + 1][1], z), (c[k + 1][0], c[k + 1][1], z)], np.array([0, a.H * 0.4, z - sg * 1.0]))
    for z in a.ruedas:                                                                                         # el fondo del hueco
        if zs[0] < z < zs[-1]:
            for sg in (1, -1):
                x = sg * (float(a.w(z)) - 0.38); R = a.r + a.hueco; M.cara([(x, 0.02, z - R), (x, 0.02, z + R), (x, a.r + R, z + R), (x, a.r + R, z - R)], [(nr[0], nr[1]), (nr[2], nr[1]), (nr[2], nr[3]), (nr[0], nr[3])], (0, 0.3, z))
    M.cara([(-a.W + 0.3, a.zoc + 0.01, zs[0] + 0.1), (a.W - 0.3, a.zoc + 0.01, zs[0] + 0.1), (a.W - 0.3, a.zoc + 0.01, zs[-1] - 0.1), (-a.W + 0.3, a.zoc + 0.01, zs[-1] - 0.1)], [(nr[0], nr[1]), (nr[2], nr[1]), (nr[2], nr[3]), (nr[0], nr[3])], (0, 99, 0))
    return M


def paragolpes(a, L, M, y0, y1, sale, sg, z_lado, redondo=0.16, negro=True):
    """La tira que da la vuelta a la trompa (sg = 1) o a la cola (-1)."""
    zt = sg * a.L / 2; w = float(a.w(zt)) + 0.03; W = float(a.w(z_lado)) + 0.018; plan = [(W, z_lado)]
    zc = zt + sg * (sale - redondo)
    plan.append((float(a.w(zc)) + 0.03, zc))
    for t in (30, 60, 90): plan.append((w - redondo * (1 - math.cos(math.radians(90 - t))), zt + sg * (sale - redondo + redondo * math.sin(math.radians(t)))))
    plan += [(w * 0.5, zt + sg * (sale + 0.015)), (0.0, zt + sg * (sale + 0.02))]; plan += [(-x, z) for x, z in plan[-2::-1]]
    perfil = [(0.06, y0), (0.0, y0 + 0.035), (0.0, y1 - 0.03), (0.035, y1)]                                     # cuanto entra, altura
    def P(i, j):
        x, z = plan[i]; e, y = perfil[j]; d = np.array([x, (z - (zt - sg * 0.6))]); d = d / np.linalg.norm(d); return (x - d[0] * e, y, z - d[1] * e)
    for i in range(len(plan) - 1):
        for j in range(3):
            p = [P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)]; c = np.array([0, (y0 + y1) / 2, zt - sg * 0.6]); n = normal(p, c)
            if n is None: continue
            M.cara(p, proyecta(a, L, p, n) if n[1] > -0.6 else [(parche(L, 0)[0], parche(L, 0)[1])] * 4, c)
        p = [P(i, 3), P(i + 1, 3)]; q = [(x * 0.9, y1, z - sg * 0.12) for x, _, z in p]; M.cara([p[0], p[1], q[1], q[0]], [parche(L, 0 if negro else 1)[:2]] * 4, (0, -5, zt))


def espejos(a, L, M, z, y, x, s=(0.20, 0.13, 0.09), negro=True):
    for sg in (1, -1):
        M.caja((sg * (x + s[0] / 2), y, z), s, parche(L, 0 if negro else 1), 0.022); M.caja((sg * (x + 0.01), y - s[1] * 0.3, z), (0.06, 0.04, 0.05), parche(L, 0), 0.005)
        b = parche(L, 3); h = [(sg * (x + 0.03), y - s[1] * 0.36), (sg * (x + s[0] - 0.02), y - s[1] * 0.36), (sg * (x + s[0] - 0.02), y + s[1] * 0.36), (sg * (x + 0.03), y + s[1] * 0.36)]
        M.cara([(p, q, z - s[2] / 2 - 0.002) for p, q in h], [(b[0], b[1]), (b[2], b[1]), (b[2], b[3]), (b[0], b[3])], (0, y, z + 1))


# ------------------------------------------------------------------ piezas del dibujo

def vidrio(L, v, pts, claro=0.0, goma=0.014, cromo=False):
    L.linea(v, pts + [pts[0]], goma * 2, (18, 18, 20), GOMA); L.poli(v, pts, (20, 24, 28), VIDRIO)
    ys = [b for _, b in pts]; xs = [a for a, _ in pts]; y0, y1, x0, x1 = min(ys), max(ys), min(xs), max(xs)
    return (x0, x1, y0, y1)


def adentro(L, v, pts, asientos, techo=True):
    """Lo que se adivina atras del vidrio: los respaldos, el techo claro. Se dibuja y se recorta con el vidrio."""
    N = L.n * L.ss; m = Image.new("L", (N, N)); ImageDraw.Draw(m).polygon(L._pts(v, pts), fill=255); bb = m.getbbox(); cap = L.c.crop(bb); d = ImageDraw.Draw(cap); s = L.vistas[v][6] * L.ss
    def q(a, b): x, y = L.px(v, a, b); return (x - bb[0], y - bb[1])
    ys = [b for _, b in pts]; y0, y1 = min(ys), max(ys)
    if techo: a0, b0 = q(min(a for a, _ in pts), y1); a1, b1 = q(max(a for a, _ in pts), y1 - (y1 - y0) * 0.3); d.rectangle((a0, b0, a1, b1), fill=(44, 46, 48))
    for z, w, alto in asientos:
        a0, b0 = q(z - w / 2, y0 + alto); a1, b1 = q(z + w / 2, y0 - 0.2); d.rounded_rectangle((a0, b0, a1, b1), 0.05 * s, fill=(50, 46, 44)); a0, b0 = q(z - w * 0.3, y0 + alto + 0.13); a1, b1 = q(z + w * 0.3, y0 + alto - 0.02); d.rounded_rectangle((a0, b0, a1, b1), 0.03 * s, fill=(56, 52, 50))
    cap = cap.filter(ImageFilter.GaussianBlur(0.012 * s)); L.c.paste(cap, bb[:2], m.crop(bb))


def reflejo(L, v, pts, color=(120, 134, 146), fuerza=0.28):
    """Dos franjas claras cruzadas sobre el vidrio."""
    N = L.n * L.ss; m = Image.new("L", (N, N)); ImageDraw.Draw(m).polygon(L._pts(v, pts), fill=255); bb = m.getbbox(); g = Image.new("L", (bb[2] - bb[0], bb[3] - bb[1])); d = ImageDraw.Draw(g); w, h = g.size
    for c, e in ((0.3, 0.16), (0.52, 0.05), (0.85, 0.1)): x = c * w; d.polygon([(x, 0), (x + e * w, 0), (x + e * w - h * 0.7, h), (x - h * 0.7, h)], fill=int(255 * fuerza))
    g = g.filter(ImageFilter.GaussianBlur(h * 0.03)); k = np.asarray(g).astype(float) * np.linspace(1, 0.25, h)[:, None] * (np.asarray(m.crop(bb)) > 0); L.c.paste(color, bb[:2], Image.fromarray(k.astype(np.uint8)))


def pinta(L, a):
    """La base: toda la chapa, con una sombra suave hacia abajo."""
    for v in list(L.vistas):
        if v == "parche": continue
        x, y, w, h, a0, b0, s = L.vistas[v]; L.rect(v, a0, b0, a0 + w / s, b0 + h / s, 0, (232, 232, 232), PINTURA)
    for v in L.vistas:
        if v.startswith("lado") or v in ("frente", "atras"):
            x, y, w, h, a0, b0, s = L.vistas[v]
            for t in np.linspace(0, 1, 26): yy = a.zoc - 0.1 + t * a.H * 0.34; k = int(232 - 70 * (1 - t) ** 1.6); L.rect(v, a0, yy, a0 + w / s, yy + a.H * 0.016, 0, (k, k, k), PINTURA)


def faro(L, v, a0, b0, a1, b1, tipo="blanco", r=0.025):
    L.rect(v, a0 - 0.012, b0 - 0.012, a1 + 0.012, b1 + 0.012, r + 0.01, (24, 24, 26), NEGRO); c = {"blanco": (206, 212, 214), "ambar": (208, 116, 28), "rojo": (150, 18, 16)}[tipo]; L.rect(v, a0, b0, a1, b1, r, c, LUZ)
    w, h = abs(a1 - a0), abs(b1 - b0); x0 = min(a0, a1); y0 = min(b0, b1); osc = tuple(int(q * 0.72) for q in c); cla = tuple(min(255, int(q * 1.25 + 14)) for q in c)
    n = max(3, int(w / 0.022))
    for i in range(1, n): L.linea(v, [(x0 + w * i / n, y0 + h * 0.1), (x0 + w * i / n, y0 + h * 0.9)], 0.004, osc)
    for i in range(1, 4): L.linea(v, [(x0 + w * 0.04, y0 + h * i / 4), (x0 + w * 0.96, y0 + h * i / 4)], 0.003, osc)
    L.rect(v, x0 + w * 0.08, y0 + h * 0.72, x0 + w * 0.92, y0 + h * 0.84, 0.01, cla)
    if tipo == "blanco": L.circ(v, x0 + w * 0.5, y0 + h * 0.48, min(w, h) * 0.24, (236, 236, 228), LUZ); L.circ(v, x0 + w * 0.5, y0 + h * 0.48, min(w, h) * 0.12, (176, 180, 180), LUZ)


def rejilla(L, v, a0, b0, a1, b1, n, r=0.02, cromo=True):
    if cromo: L.rect(v, a0 - 0.014, b0 - 0.014, a1 + 0.014, b1 + 0.014, r + 0.012, (186, 188, 190), CROMO)
    L.rect(v, a0, b0, a1, b1, r, (16, 16, 18), NEGRO)
    for i in range(1, n): y = b0 + (b1 - b0) * i / n; L.linea(v, [(a0 + 0.012, y), (a1 - 0.012, y)], 0.007, (92, 94, 98) if cromo else (44, 44, 48), (140, 0, 0))


def manija(L, v, a, b): L.rect(v, a - 0.085, b - 0.022, a + 0.085, b + 0.026, 0.016, (30, 30, 32), NEGRO); L.rect(v, a - 0.062, b - 0.004, a + 0.07, b + 0.018, 0.01, (120, 122, 126), CROMO)


def arcos(L, v, a, sg=1):
    """El labio oscuro del guardabarros y la sombra de la rueda."""
    for zw in a.ruedas:
        R = a.r + a.hueco; c = [(sg * zw + (R + 0.012) * math.cos(t), a.r + (R + 0.012) * math.sin(t)) for t in np.linspace(-0.3, math.pi + 0.3, 40)]
        L.suave(v, [(sg * zw + (R + 0.05) * math.cos(t), a.r + (R + 0.05) * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 40)], (120, 120, 120), None, 0.03, 0.5); L.linea(v, c, 0.022, (196, 196, 196), PINTURA); L.linea(v, [(sg * zw + (R - 0.004) * math.cos(t), a.r + (R - 0.004) * math.sin(t)) for t in np.linspace(-0.3, math.pi + 0.3, 40)], 0.02, (30, 30, 32), NEGRO)


# ------------------------------------------------------------------ los modelos

def luces(M, a, faros, colas, mat0=1):
    """Cuadraditos apenas por delante de cada optica: son los que brillan. La uv es de Auto_Luces.png (ver luces_textura)."""
    for lista, sg, u in ((faros, 1, 0.0), (colas, -1, 0.25)):
        for x0, y0, x1, y1, *redondo in lista:
            for s in (1, -1):
                z = sg * (a.L / 2 + 0.006)
                if redondo:
                    ts = np.linspace(0, 2 * math.pi, 12, endpoint=False); M.cara([(s * ((x0 + x1) / 2 + (x1 - x0) / 2 * math.cos(t)), (y0 + y1) / 2 + (y1 - y0) / 2 * math.sin(t), z) for t in ts], [(u + 0.125 + 0.11 * math.cos(t), 0.75 + 0.22 * math.sin(t)) for t in ts], (0, (y0 + y1) / 2, 0), mat0 if sg > 0 else mat0 + 1); continue
                p = [(s * x0, y0, z), (s * x1, y0, z), (s * x1, y1, z), (s * x0, y1, z)]
                M.cara(p, [(u + 0.01, 0.52), (u + 0.24, 0.52), (u + 0.24, 0.98), (u + 0.01, 0.98)], (0, (y0 + y1) / 2, 0), mat0 if sg > 0 else mat0 + 1)


def sedan(taxi=False):
    a = Auto("Taxi" if taxi else "Sedan", 4.40, 0.20, [(2.2, 0.72), (2.1, 0.785), (1.8, 0.83), (1.0, 0.85), (-1.0, 0.85), (-1.8, 0.825), (-2.1, 0.785), (-2.2, 0.73)],
             [(2.2, 0.655), (1.9, 0.735), (1.0, 0.845), (0, 0.885), (-1.3, 0.915), (-2.05, 0.885), (-2.2, 0.80)],
             [(2.2, 0.685), (2.12, 0.755), (1.7, 0.835), (1.12, 0.895), (0.98, 0.935), (0.66, 1.16), (0.36, 1.335), (0.05, 1.40), (-0.5, 1.405), (-0.85, 1.375), (-1.12, 1.235), (-1.38, 1.02), (-1.48, 0.975), (-2.05, 0.935), (-2.2, 0.83)],
             (1.35, -1.32), 0.31, 0.56, 0.42, [2.2, 2.14, 2.02, 1.85, 1.12, 0.98, 0.82, 0.66, 0.5, 0.36, 0.2, 0.05, -0.25, -0.5, -0.7, -0.85, -0.98, -1.12, -1.25, -1.38, -1.48, -1.8, -2.05, -2.14, -2.2], lados=2 if taxi else 1)
    L = lienzo(a); pinta(L, a)
    for k in range(a.lados):
        v = "lado%d" % k; g = (lambda p: [(-z, y) for z, y in p]) if k else (lambda p: p)
        arcos(L, v, a, -1 if k else 1)
        L.poli(v, g([(1.74, 0.16), (2.4, 0.16), (2.4, 0.535), (1.74, 0.535)]), (62, 62, 65), NEGRO); L.poli(v, g([(-1.71, 0.16), (-2.4, 0.16), (-2.4, 0.555), (-1.71, 0.555)]), (62, 62, 65), NEGRO)
        L.linea(v, g([(z, 0.50) for z in (0.93, -0.90)]), 0.045, (34, 34, 36), NEGRO); L.linea(v, g([(z, 0.50) for z in (2.0, 1.76)]), 0.045, (34, 34, 36), NEGRO); L.linea(v, g([(z, 0.50) for z in (-1.74, -2.05)]), 0.045, (34, 34, 36), NEGRO)
        L.linea(v, g([(z, float(a.ci(z)) - 0.10) for z in np.linspace(2.0, -2.1, 30)]), 0.006, (186, 186, 186), None)                                        # el pliegue de la chapa
        if taxi: L.poli(v, g([(z, 0.60) for z in np.linspace(2.1, -2.1, 20)] + [(z, 0.69) for z in np.linspace(-2.1, 2.1, 20)]), (236, 236, 236), PINTURA2)
        d0 = [(0.92, 0.24)] + [(0.92, y) for y in (0.5, 0.7)] + [(0.95, float(a.ci(0.95)))]; junta(L, v, g(d0)); junta(L, v, g([(-0.06, 0.23), (-0.06, 0.89)])); junta(L, v, g([(0.92, 0.235), (-0.86, 0.235)]))
        junta(L, v, g([(-0.86, 0.235), (-0.90, 0.40), (-1.02, 0.60), (-1.10, 0.74), (-1.12, 0.91)])); junta(L, v, g([(1.9, 0.62), (2.05, 0.68)]), 0.006)
        for z in (0.10, -0.90): manija(L, v, -z if k else z, 0.795)
        L.rect(v, *([1.52, 0.70, 1.68, 0.83] if k else [-1.68, 0.70, -1.52, 0.83]), 0.02, None); junta(L, v, g([(-1.50, 0.72), (-1.66, 0.72), (-1.66, 0.84), (-1.50, 0.84), (-1.50, 0.72)]), 0.005)
        for z0, z1, c0, c1, asi in ((-0.02, 0.84, 0.0, 0.0, [(0.22, 0.42, 0.16)]), (-0.90, -0.10, 0.0, 0.0, [(-0.62, 0.45, 0.14)]), (-1.20, -0.955, 0.0, 0.0, [])):
            p = a.ventana(z0, z1, 0.035, 0.84); p = g(p); vidrio(L, v, p); adentro(L, v, p, [(-z if k else z, w, h) for z, w, h in asi]); reflejo(L, v, p)
        L.linea(v, g([(z, float(a.ci(z)) + 0.018) for z in np.linspace(0.9, -1.22, 20)]), 0.014, (176, 178, 182), CROMO)
        faro(L, v, *([-2.19, 0.565, -2.03, 0.675] if k else [2.03, 0.565, 2.19, 0.675]), tipo="ambar"); faro(L, v, *([2.02, 0.62, 2.19, 0.80] if k else [-2.19, 0.62, -2.02, 0.80]), tipo="rojo")
        if taxi: L.texto(v, 0.44 if not k else -0.44, 0.385, 0.13, "迷津タクシー", (38, 38, 40)); L.texto(v, -0.46 if not k else 0.46, 0.385, 0.12, "44-4444", (38, 38, 40))
    v = "frente"
    rejilla(L, v, -0.34, 0.575, 0.34, 0.675, 5); L.circ(v, 0, 0.625, 0.03, (190, 192, 196), CROMO)
    for s in (1, -1): faro(L, v, s * 0.385, 0.565, s * 0.66, 0.68); faro(L, v, s * 0.675, 0.565, s * 0.78, 0.675, "ambar")
    L.rect(v, -0.9, 0.18, 0.9, 0.53, 0, (62, 62, 65), NEGRO); rejilla(L, v, -0.42, 0.24, 0.42, 0.33, 3, cromo=False); patente(L, v, 0, 0.40, amarilla=False)
    for s in (1, -1): L.rect(v, s * 0.52, 0.255, s * 0.70, 0.325, 0.02, (196, 120, 40), LUZ)
    L.linea(v, [(-0.66, 0.72), (0.66, 0.72)], 0.008, (40, 40, 42), None)
    v = "atras"
    junta(L, v, [(-0.62, 0.90), (-0.60, 0.60), (0.60, 0.60), (0.62, 0.90)])
    for s in (1, -1): faro(L, v, s * 0.36, 0.62, s * 0.76, 0.80, "rojo"); L.rect(v, s * 0.50, 0.635, s * 0.60, 0.685, 0.008, (214, 214, 208), LUZ); L.rect(v, s * 0.38, 0.635, s * 0.49, 0.685, 0.008, (212, 122, 30), LUZ)
    L.rect(v, -0.35, 0.62, 0.35, 0.80, 0.015, (52, 52, 55), NEGRO); patente(L, v, 0, 0.71, numero="44-04" if not taxi else "44-44", amarilla=taxi)
    L.rect(v, -0.9, 0.18, 0.9, 0.55, 0, (62, 62, 65), NEGRO); L.linea(v, [(-0.8, 0.44), (0.8, 0.44)], 0.01, (40, 40, 42)); L.circ(v, 0.5, 0.215, 0.035, (20, 20, 20), NEGRO)
    v = "arriba"
    junta(L, v, [(2.11, 0.0), (2.10, 0.62), (1.9, 0.69), (1.06, 0.74)]); junta(L, v, [(1.06, 0.74), (1.02, 0.0)], 0.02); L.linea(v, [(2.0, 0.42), (1.1, 0.50)], 0.012, (206, 206, 206), None); L.linea(v, [(1.15, 0.1), (1.15, 0.45)], 0.03, (40, 40, 42), NEGRO)
    for p in ([(0.94, 0.0), (0.94, 0.66), (0.40, 0.565), (0.37, 0.0)], [(-0.89, 0.0), (-0.91, 0.545), (-1.36, 0.67), (-1.37, 0.0)]): vidrio(L, v, p, goma=0.018); reflejo(L, v, p, fuerza=0.22)
    adentro(L, v, [(0.94, 0.0), (0.94, 0.66), (0.40, 0.565), (0.37, 0.0)], [], False); L.linea(v, [(0.90, 0.02), (0.86, 0.50)], 0.014, (14, 14, 15), NEGRO); L.linea(v, [(0.90, 0.56), (0.62, 0.50)], 0.010, (14, 14, 15), NEGRO)
    for i in range(8): L.linea(v, [(-0.95 - i * 0.05, 0.0), (-0.95 - i * 0.05, 0.50 + i * 0.012)], 0.004, (92, 70, 48), None)
    junta(L, v, [(-1.52, 0.0), (-1.53, 0.68), (-2.12, 0.66), (-2.15, 0.0)]); L.linea(v, [(0.3, 0.535), (-0.85, 0.52)], 0.012, (150, 150, 150), None)
    M = casco(a, L); paragolpes(a, L, M, 0.24, 0.52, 0.055, 1, 1.35 + 0.385); paragolpes(a, L, M, 0.26, 0.545, 0.055, -1, -1.32 - 0.385)
    if taxi:
        for s in (1, -1): M.caja((s * 0.70, 0.90, 1.62), (0.13, 0.085, 0.05), parche(L, 2), 0.015); M.caja((s * 0.70, 0.845, 1.60), (0.025, 0.06, 0.025), parche(L, 2))      # espejos en el guardabarros
        M.caja((0, 1.43, -0.28), (0.52, 0.05, 0.20), parche(L, 0), 0.01)
    else: espejos(a, L, M, 0.76, 0.945, float(a.w(0.76)) - 0.06)
    faros, colas = [(0.395, 0.575, 0.65, 0.67)], [(0.61, 0.63, 0.75, 0.79)]; luces(M, a, faros, colas)
    if taxi:                                                                                                    # el cartel del techo brilla con los faros
        M2 = Malla(); M2.caja((0, 1.52, -0.28), (0.46, 0.14, 0.15), (0.90, 0.56, 0.93, 0.60), 0.02)
        for s in (1, -1): z = -0.28 + s * 0.0765; M2.cara([(-s * -0.20, 1.465, z), (-s * 0.20, 1.465, z), (-s * 0.20, 1.575, z), (-s * -0.20, 1.575, z)], [(0.52, 0.54), (0.88, 0.54), (0.88, 0.96), (0.52, 0.96)], (0, 1.52, -0.28))
        M.une(M2, 1)
    return a, L, M


def compacto():
    a = Auto("Compacto", 3.40, 0.19, [(1.7, 0.62), (1.6, 0.68), (1.3, 0.72), (0.6, 0.74), (-1.0, 0.74), (-1.5, 0.72), (-1.7, 0.66)],
             [(1.7, 0.70), (1.45, 0.79), (1.0, 0.86), (0.2, 0.90), (-1.2, 0.93), (-1.7, 0.90)],
             [(1.7, 0.735), (1.62, 0.815), (1.3, 0.89), (1.0, 0.95), (0.9, 0.985), (0.62, 1.24), (0.36, 1.43), (0.1, 1.50), (-0.6, 1.52), (-1.2, 1.49), (-1.42, 1.42), (-1.55, 1.28), (-1.66, 1.05), (-1.7, 0.95)],
             (1.10, -1.10), 0.27, 0.57, 0.20, [1.7, 1.64, 1.55, 1.42, 1.0, 0.9, 0.76, 0.62, 0.48, 0.36, 0.22, 0.1, -0.25, -0.6, -0.9, -1.2, -1.35, -1.42, -1.55, -1.62, -1.66, -1.7], hueco=0.055)
    L = lienzo(a); pinta(L, a); v = "lado0"; arcos(L, v, a)
    L.linea(v, [(0.74, 0.47), (-0.74, 0.47)], 0.04, (34, 34, 36), NEGRO); L.linea(v, [(z, float(a.ci(z)) - 0.11) for z in np.linspace(1.5, -1.6, 24)], 0.006, (186, 186, 186))
    junta(L, v, [(0.74, 0.23), (0.74, 0.6), (0.80, float(a.ci(0.8)))]); junta(L, v, [(-0.10, 0.22), (-0.10, 0.91)]); junta(L, v, [(0.74, 0.225), (-0.72, 0.225)]); junta(L, v, [(-0.72, 0.225), (-0.78, 0.45), (-0.90, 0.60), (-0.96, 0.75), (-0.97, 0.93)])
    for z in (0.05, -0.80): manija(L, v, z, 0.81)
    for z0, z1, asi in ((-0.06, 0.74, [(0.16, 0.38, 0.2)]), (-0.90, -0.14, [(-0.62, 0.4, 0.18)]), (-1.46, -0.97, [])): p = a.ventana(z0, z1, 0.035, 0.85); vidrio(L, v, p); adentro(L, v, p, asi); reflejo(L, v, p)
    faro(L, v, 1.52, 0.60, 1.70, 0.72, "ambar"); faro(L, v, -1.70, 0.74, -1.58, 1.02, "rojo")
    v = "frente"; rejilla(L, v, -0.26, 0.60, 0.26, 0.67, 3, cromo=False); L.circ(v, 0, 0.635, 0.026, (190, 192, 196), CROMO)
    for s in (1, -1): faro(L, v, s * 0.33, 0.59, s * 0.60, 0.73, r=0.05); L.rect(v, s * 0.48, 0.30, s * 0.60, 0.36, 0.02, (196, 120, 40), LUZ)
    L.rect(v, -0.8, 0.17, 0.8, 0.25, 0, (52, 52, 55), NEGRO); rejilla(L, v, -0.36, 0.25, 0.36, 0.335, 3, cromo=False); patente(L, v, 0, 0.40, numero="4-044", amarilla=True); L.linea(v, [(-0.7, 0.54), (0.7, 0.54)], 0.008, (60, 60, 62))
    v = "atras"; w0 = [(-0.56, 1.0), (0.56, 1.0), (0.50, 1.36), (-0.50, 1.36)]; vidrio(L, v, w0); adentro(L, v, w0, [(-0.3, 0.36, 0.14), (0.3, 0.36, 0.14)]); reflejo(L, v, w0); L.linea(v, [(0.1, 1.02), (-0.34, 1.10)], 0.014, (14, 14, 15), NEGRO)
    junta(L, v, [(-0.58, 1.44), (-0.60, 0.9), (-0.56, 0.50), (0.56, 0.50), (0.60, 0.9), (0.58, 1.44)])
    for s in (1, -1): faro(L, v, s * 0.56, 0.74, s * 0.69, 1.02, "rojo", 0.02); L.rect(v, s * 0.575, 0.75, s * 0.675, 0.81, 0.01, (212, 122, 30), LUZ); L.rect(v, s * 0.575, 0.82, s * 0.675, 0.86, 0.01, (214, 214, 208), LUZ)
    L.rect(v, -0.24, 0.68, 0.24, 0.90, 0.02, (196, 196, 196), PINTURA); patente(L, v, 0, 0.78, numero="4-044", amarilla=True); L.linea(v, [(-0.7, 0.46), (0.7, 0.46)], 0.01, (60, 60, 62)); L.rect(v, -0.8, 0.17, 0.8, 0.25, 0, (52, 52, 55), NEGRO)
    v = "arriba"; junta(L, v, [(1.62, 0.0), (1.60, 0.5), (1.44, 0.60), (0.96, 0.645)]); junta(L, v, [(0.96, 0.645), (0.94, 0.0)], 0.018); L.poli(v, [(0.945, 0.0), (0.945, 0.60), (0.86, 0.60), (0.86, 0.0)], (34, 34, 36), NEGRO)
    p = [(0.87, 0.0), (0.86, 0.60), (0.40, 0.545), (0.38, 0.0)]; vidrio(L, v, p, goma=0.018); reflejo(L, v, p, fuerza=0.22); L.linea(v, [(0.84, 0.02), (0.80, 0.44)], 0.013, (14, 14, 15), NEGRO)
    for z in (0.0, -0.45, -0.9, -1.25): L.linea(v, [(z, 0.0), (z, 0.42)], 0.01, (206, 206, 206))
    M = casco(a, L); paragolpes(a, L, M, 0.22, 0.52, 0.04, 1, 1.10 + 0.335, negro=False); paragolpes(a, L, M, 0.22, 0.48, 0.04, -1, -1.10 - 0.335, negro=False); espejos(a, L, M, 0.66, 0.985, float(a.w(0.66)) - 0.06, (0.17, 0.12, 0.08)); luces(M, a, [(0.345, 0.605, 0.585, 0.72)], [(0.575, 0.87, 0.675, 1.01)])
    return a, L, M


def furgon():
    a = Auto("Furgon", 4.70, 0.24, [(2.35, 0.76), (2.25, 0.82), (2.0, 0.86), (1.4, 0.875), (-2.0, 0.875), (-2.25, 0.86), (-2.35, 0.83)],
             [(2.35, 0.94), (2.2, 1.0), (1.8, 1.04), (-2.35, 1.05)], [(2.35, 0.965), (2.28, 1.045), (2.18, 1.20), (2.0, 1.50), (1.82, 1.77), (1.68, 1.87), (1.4, 1.93), (0, 1.96), (-1.9, 1.95), (-2.2, 1.92), (-2.35, 1.84)],
             (1.58, -1.50), 0.32, 0.76, 0.10, [2.35, 2.28, 2.18, 2.0, 1.82, 1.68, 1.4, 1.15, 0.6, 0.0, -0.6, -1.2, -1.9, -2.1, -2.2, -2.28, -2.35], lados=2)
    L = lienzo(a); pinta(L, a)
    for k in range(2):
        v = "lado%d" % k; g = (lambda p: [(-z, y) for z, y in p]) if k else (lambda p: p); s1 = -1 if k else 1; arcos(L, v, a, s1)
        L.poli(v, g([(2.0, 0.2), (2.5, 0.2), (2.5, 0.585), (2.0, 0.585)]), (66, 66, 70), NEGRO); L.poli(v, g([(-1.9, 0.2), (-2.5, 0.2), (-2.5, 0.555), (-1.9, 0.555)]), (66, 66, 70), NEGRO); L.poli(v, g([(2.3, 0.86), (-2.33, 0.86), (-2.33, 0.95), (2.3, 0.95)]), (236, 236, 236), PINTURA2); L.linea(v, g([(1.18, 0.52), (-1.10, 0.52)]), 0.05, (34, 34, 36), NEGRO); pass
        junta(L, v, g([(1.20, 0.27), (1.20, 0.6), (1.98, 0.95), (1.80, 1.76)][:2] + [(1.34, 0.72), (1.34, 0.72)])); junta(L, v, g([(0.95, 0.27), (0.95, 1.84)])); junta(L, v, g([(0.95, 1.84), (1.60, 1.83)]), 0.007)
        junta(L, v, g([(-0.25, 0.27), (-0.25, 1.86)])); junta(L, v, g([(0.95, 1.865), (-1.6, 1.865)]), 0.007); junta(L, v, g([(0.95, 0.265), (-1.08, 0.265)])); L.linea(v, g([(-0.25, 0.74), (-1.7, 0.74)]), 0.018, (60, 60, 62), NEGRO)
        manija(L, v, s1 * 1.07, 0.80); manija(L, v, s1 * 0.78, 0.80)
        p = g(a.ventana(1.0, 2.06, 0.05, 0.82)); vidrio(L, v, p); adentro(L, v, p, [(s1 * 1.28, 0.42, 0.28)]); reflejo(L, v, p)
        for z0, z1 in ((-0.20, 0.90), (-1.98, -0.32)):
            p = g(a.ventana(z0, z1, 0.05, 0.80)); L.poli(v, p, (222, 222, 222), PINTURA); junta(L, v, p + [p[0]], 0.006)
        L.texto(v, s1 * -0.95, 1.43, 0.34, "渡船貨運", (52, 84, 124), (110, 0, 0)); L.texto(v, s1 * 0.34, 1.40, 0.15, "44-4444", (52, 84, 124), (110, 0, 0))
        faro(L, v, *([s1 * 2.14, 0.66, s1 * 2.33, 0.80]), tipo="ambar"); faro(L, v, *([s1 * -2.34, 0.72, s1 * -2.20, 1.14]), tipo="rojo")
    v = "frente"; rejilla(L, v, -0.42, 0.66, 0.42, 0.80, 6, cromo=False); L.circ(v, 0, 0.73, 0.035, (190, 192, 196), CROMO)
    for s in (1, -1): faro(L, v, s * 0.47, 0.655, s * 0.70, 0.81); faro(L, v, s * 0.715, 0.66, s * 0.81, 0.80, "ambar")
    L.rect(v, -1, 0.2, 1, 0.58, 0, (66, 66, 70), NEGRO); rejilla(L, v, -0.5, 0.29, 0.5, 0.39, 3, cromo=False); patente(L, v, 0, 0.49, numero="44-14"); p = [(-0.73, 1.12), (0.73, 1.12), (0.68, 1.76), (-0.68, 1.76)]; vidrio(L, v, p, goma=0.02); adentro(L, v, p, [(-0.38, 0.42, 0.26), (0.38, 0.42, 0.26)]); reflejo(L, v, p)
    for s in (0.62, 0.02): L.linea(v, [(s, 1.13), (s - 0.46, 1.20)], 0.016, (14, 14, 15), NEGRO)
    L.linea(v, [(-0.74, 1.03), (0.74, 1.03)], 0.01, (50, 50, 52))
    v = "atras"; junta(L, v, [(-0.70, 1.84), (-0.72, 0.56), (0.72, 0.56), (0.70, 1.84)]); p = [(-0.60, 1.18), (0.60, 1.18), (0.56, 1.70), (-0.56, 1.70)]; vidrio(L, v, p, goma=0.02); adentro(L, v, p, []); reflejo(L, v, p); L.linea(v, [(0.1, 1.2), (-0.38, 1.3)], 0.014, (14, 14, 15), NEGRO)
    for s in (1, -1): faro(L, v, s * 0.74, 0.72, s * 0.86, 1.14, "rojo", 0.02); L.rect(v, s * 0.75, 0.74, s * 0.85, 0.82, 0.01, (214, 214, 208), LUZ); L.rect(v, s * 0.75, 0.83, s * 0.85, 0.93, 0.01, (212, 122, 30), LUZ)
    L.poli(v, [(-0.72, 0.86), (0.72, 0.86), (0.72, 0.95), (-0.72, 0.95)], (236, 236, 236), PINTURA2); patente(L, v, 0, 0.70, numero="44-14"); manija(L, v, 0, 1.06); L.rect(v, -1, 0.2, 1, 0.55, 0, (66, 66, 70), NEGRO)
    v = "arriba"
    for z in np.arange(-1.9, 1.3, 0.42): L.linea(v, [(z, 0.0), (z, 0.62)], 0.014, (204, 204, 204)); L.linea(v, [(z + 0.02, 0.0), (z + 0.02, 0.62)], 0.008, (244, 244, 244))
    L.linea(v, [(1.5, 0.72), (-2.1, 0.74)], 0.016, (120, 120, 122))
    M = casco(a, L); paragolpes(a, L, M, 0.28, 0.58, 0.05, 1, 1.58 + 0.395); paragolpes(a, L, M, 0.30, 0.55, 0.05, -1, -1.50 - 0.395); espejos(a, L, M, 2.02, 1.20, float(a.w(2.02)) - 0.05, (0.15, 0.26, 0.07)); luces(M, a, [(0.48, 0.67, 0.69, 0.80)], [(0.75, 0.95, 0.85, 1.13)])
    return a, L, M


def camioneta_lado(a, L, k):
    v = "lado%d" % k; s1 = -1 if k else 1; g = (lambda p: [(-z, y) for z, y in p]) if k else (lambda p: p); R = lambda z0, y0, z1, y1, *r: L.rect(v, s1 * z0, y0, s1 * z1, y1, *r)
    arcos(L, v, a, s1); junta(L, v, g([(0.55, 0.30), (0.55, 1.70), (1.14, 1.70)])); junta(L, v, g([(0.55, 0.50), (0.72, 0.56)])); manija(L, v, s1 * 0.68, 0.86)
    p = g(a.ventana(0.60, 1.48, 0.045, 0.80)); vidrio(L, v, p); adentro(L, v, p, [(s1 * 0.72, 0.3, 0.3)]); reflejo(L, v, p); faro(L, v, s1 * 1.52, 0.66, s1 * 1.69, 0.78, "ambar"); R(1.36, 0.2, 1.9, 0.565, 0, (70, 70, 74), NEGRO)
    R(-1.72, 0.70, 0.40, 1.01, 0.0, (226, 226, 226), PINTURA2)                                                            # baranda
    for y in (0.78, 0.86, 0.94): L.linea(v, g([(-1.68, y), (0.36, y)]), 0.022, (196, 196, 196)); L.linea(v, g([(-1.68, y + 0.016), (0.36, y + 0.016)]), 0.008, (246, 246, 246))
    for z in (-1.66, -0.66, 0.34): R(z - 0.03, 0.69, z + 0.03, 1.0, 0.005, (120, 122, 126), CROMO)
    L.texto(v, s1 * -0.18, 0.86, 0.13, "夜市", (150, 40, 34), (110, 0, 0)); junta(L, v, g([(-1.7, 0.70), (0.4, 0.70)]), 0.012); R(-1.68, 0.40, -1.36, 0.69, 0, (30, 30, 32), NEGRO); R(-0.72, 0.36, 0.60, 0.69, 0, (34, 34, 36), NEGRO)


def camioneta():
    """El camioncito de reparto: cabina corta y caja abierta con barandas que se bajan."""
    a = Auto("Camioneta", 3.40, 0.26, [(1.7, 0.66), (1.62, 0.70), (1.4, 0.725), (0.42, 0.735), (-1.7, 0.735)], [(1.7, 0.92), (1.58, 0.98), (1.2, 1.01), (0.42, 1.02), (-1.7, 1.02)],
             [(1.7, 0.945), (1.64, 1.02), (1.54, 1.20), (1.40, 1.48), (1.26, 1.69), (1.12, 1.76), (0.8, 1.79), (0.5, 1.78), (0.42, 1.74), (-1.7, 1.74)], (1.05, -1.05), 0.27, 0.62, 0.12, [1.7, 1.64, 1.54, 1.40, 1.26, 1.12, 0.8, 0.5, 0.45, 0.42], hueco=0.05, lados=2)
    L = lienzo(a); pinta(L, a)
    for k in range(2): camioneta_lado(a, L, k)
    v = "frente"; rejilla(L, v, -0.34, 0.66, 0.34, 0.74, 3, cromo=False); L.circ(v, 0, 0.84, 0.03, (190, 192, 196), CROMO)
    for s in (1, -1): faro(L, v, s * 0.40, 0.64, s * 0.62, 0.79, r=0.07); L.rect(v, s * 0.45, 0.40, s * 0.60, 0.47, 0.02, (196, 120, 40), LUZ)
    L.rect(v, -1, 0.2, 1, 0.56, 0, (70, 70, 74), NEGRO); rejilla(L, v, -0.36, 0.30, 0.36, 0.38, 3, cromo=False); patente(L, v, 0, 0.44, numero="4-404", amarilla=True); p = [(-0.62, 1.08), (0.62, 1.08), (0.57, 1.62), (-0.57, 1.62)]; vidrio(L, v, p, goma=0.02); adentro(L, v, p, [(-0.3, 0.36, 0.28), (0.3, 0.36, 0.28)]); reflejo(L, v, p); L.linea(v, [(0.5, 1.09), (0.06, 1.16)], 0.014, (14, 14, 15), NEGRO)
    v = "atras"; L.rect(v, -0.75, 0.70, 0.75, 1.01, 0, (226, 226, 226), PINTURA2)
    for y in (0.78, 0.86, 0.94): L.linea(v, [(-0.70, y), (0.70, y)], 0.022, (196, 196, 196)); L.linea(v, [(-0.70, y + 0.016), (0.70, y + 0.016)], 0.008, (246, 246, 246))
    for s in (1, -1): faro(L, v, s * 0.44, 0.56, s * 0.70, 0.66, "rojo", 0.01); L.rect(v, s * 0.45, 0.57, s * 0.53, 0.65, 0.005, (212, 122, 30), LUZ); L.rect(v, s * 0.66, 0.70, s * 0.72, 1.0, 0.005, (120, 122, 126), CROMO)
    L.rect(v, -0.44, 0.30, 0.44, 0.69, 0, (34, 34, 36), NEGRO); patente(L, v, 0, 0.60, numero="4-404", amarilla=True); L.rect(v, -0.60, 1.10, 0.60, 1.60, 0.03, (20, 24, 28), VIDRIO); reflejo(L, v, [(-0.60, 1.10), (0.60, 1.10), (0.60, 1.60), (-0.60, 1.60)])
    for x in np.linspace(-0.55, 0.55, 9): L.linea(v, [(x, 1.08), (x, 1.62)], 0.012, (120, 122, 126), CROMO)
    v = "arriba"; L.rect(v, -1.72, 0, 0.41, 0.9, 0, (118, 92, 66), (30, 0, 0))                                                    # el piso de la caja, de madera
    for x in np.arange(0.0, 0.9, 0.12): L.linea(v, [(-1.72, x), (0.41, x)], 0.008, (50, 38, 28))
    for z in (-1.2, -0.4): L.linea(v, [(z, 0), (z, 0.8)], 0.03, (96, 98, 102), CROMO)
    for z in (0.6, 0.78, 0.96): L.linea(v, [(z, 0.0), (z, 0.48)], 0.012, (204, 204, 204))
    M = casco(a, L, 0.42, 1.7); n0 = parche(L, 0)
    for z in (-1.05,):                                                                                         # el chasis
        M.caja((0, 0.52, -0.64), (0.9, 0.22, 2.1), n0)
    def tabla(c, s, v):                                                                                        # una tabla de la caja, con la textura proyectada
        c, h = np.array(c, float), np.array(s, float) / 2
        for ax in range(3):
            for sg in (-1, 1):
                b0, b1 = (ax + 1) % 3, (ax + 2) % 3; q = []
                for p0, p1 in ((-1, -1), (1, -1), (1, 1), (-1, 1)): p = c.copy(); p[ax] += sg * h[ax]; p[b0] += p0 * h[b0]; p[b1] += p1 * h[b1]; q.append(p)
                n = np.zeros(3); n[ax] = sg; adentro_ = ax == 0 and c[0] * sg < 0; M.cara(q, [L.uv("atras", (p[2] + 0.66) * 0.55, p[1]) for p in q] if adentro_ else proyecta(a, L, q, n), c)
    tabla((0, 0.67, -0.66), (1.46, 0.06, 2.10), 0)
    for s in (1, -1): tabla((s * 0.725, 0.86, -0.66), (0.03, 0.30, 2.10), 0)
    tabla((0, 0.86, -1.695), (1.46, 0.30, 0.03), 0); tabla((0, 0.86, 0.375), (1.46, 0.30, 0.03), 0)
    for x in (-0.66, 0.66): M.caja((x, 1.28, 0.36), (0.035, 0.58, 0.035), parche(L, 2))
    M.caja((0, 1.56, 0.36), (1.36, 0.035, 0.035), parche(L, 2)); M.caja((0, 1.28, 0.36), (1.30, 0.025, 0.025), parche(L, 2))
    for c, t, i in (((-0.36, 0.84, -0.30), (0.56, 0.28, 0.38), 4), ((-0.36, 1.13, -0.31), (0.56, 0.28, 0.38), 4), ((0.34, 0.84, -0.34), (0.50, 0.28, 0.40), 6), ((0.30, 0.82, -1.25), (0.62, 0.24, 0.42), 5)):      # la carga: cajones
        M.caja(c, t, parche(L, i), 0.012)
        for q in (-0.3, 0.3): M.caja((c[0], c[1] + q * t[1], c[2]), (t[0] + 0.02, 0.03, t[2] + 0.02), parche(L, i), 0.004)
    M.tubo([(-0.62, 0.76, -1.1), (-0.60, 0.80, -1.45), (-0.2, 0.78, -1.52)], [0.07, 0.09, 0.06], parche(L, 7), 7)                # una lona enrollada
    for x in (-0.52, 0.52): M.cara([(x - 0.13, 0.20, -1.40), (x + 0.13, 0.20, -1.40), (x + 0.13, 0.42, -1.40), (x - 0.13, 0.42, -1.40)], [n0[:2]] * 4, (0, 0.3, 0))
    paragolpes(a, L, M, 0.34, 0.56, 0.04, 1, 1.05 + 0.33, 0.12); espejos(a, L, M, 1.42, 1.14, float(a.w(1.42)) - 0.04, (0.14, 0.24, 0.06)); luces(M, a, [(0.41, 0.650, 0.61, 0.780, 1)], [(0.54, 0.57, 0.69, 0.65)])
    return a, L, M


def colectivo():
    a = Auto("Colectivo", 10.50, 0.34, [(5.25, 1.10), (5.17, 1.17), (5.0, 1.22), (4.7, 1.25), (-4.8, 1.25), (-5.1, 1.22), (-5.25, 1.14)], [(5.25, 1.20), (-5.25, 1.20)], [(5.25, 2.93), (5.12, 3.0), (4.8, 3.05), (-4.9, 3.05), (-5.15, 3.0), (-5.25, 2.94)],
             (3.05, -2.75), 0.50, 1.1, 0.028, [5.25, 5.2, 5.1, 4.95, 4.7, 4.2, 2.0, 1.0, 0.0, -1.0, -1.8, -3.6, -4.8, -4.95, -5.1, -5.2, -5.25], hueco=0.08, lados=2, doble=0.03)
    L = lienzo(a); pinta(L, a)
    for k in range(2):
        v = "lado%d" % k; s1 = -1 if k else 1; g = (lambda p: [(-z, y) for z, y in p]) if k else (lambda p: p)
        L.poli(v, g([(5.25, 0.30), (-5.25, 0.30), (-5.25, 1.02), (5.25, 1.02)]), (232, 232, 232), PINTURA2)
        for t in np.linspace(0, 1, 14): c = int(232 - 60 * (1 - t) ** 1.5); L.poli(v, g([(5.25, 0.30 + t * 0.66), (-5.25, 0.30 + t * 0.66), (-5.25, 0.36 + t * 0.66), (5.25, 0.36 + t * 0.66)]), (c, c, c), PINTURA2)
        L.poli(v, g([(5.25, 1.06), (-5.25, 1.06), (-5.25, 1.12), (5.25, 1.12)]), (236, 236, 236), PINTURA2); arcos(L, v, a, s1)
        L.linea(v, g([(z, 0.66) for z in (5.2, -5.2)]), 0.03, (150, 152, 156), CROMO)
        for z in np.arange(-4.4, 5.0, 0.86): junta(L, v, g([(z, 0.36), (z, 1.18)]), 0.012)
        puertas = [(3.72, 4.78), (-0.95, 0.25)] if k == 1 else []                                              # se sube por la izquierda (mano japonesa)
        z = 4.72 if not puertas else 3.55
        libres = [(4.86, 3.98), (3.9, 2.55), (2.47, 1.12), (1.04, -0.31), (-0.39, -1.74), (-1.82, -3.17), (-3.25, -4.6)] if k == 0 else [(3.58, 2.46), (2.38, 1.35), (1.27, 0.36), (-1.06, -2.4), (-2.48, -3.55), (-3.63, -4.7)]
        for z1, z0 in libres:
            p = g([(z0, 1.28), (z1, 1.28), (z1, 2.34), (z0, 2.34)]); L.rect(v, s1 * z0, 1.28, s1 * z1, 2.34, 0.06, None, None); vidrio(L, v, p, goma=0.03); adentro(L, v, p, [(s1 * q, 0.42, 0.42) for q in np.arange(z0 + 0.3, z1, 0.74)]); reflejo(L, v, p, fuerza=0.22)
            L.linea(v, g([(z0, 1.98), (z1, 1.98)]), 0.03, (30, 30, 32), GOMA); L.linea(v, g([((z0 + z1) / 2, 1.98), ((z0 + z1) / 2, 2.34)]), 0.024, (30, 30, 32), GOMA)
        for z0, z1 in puertas:
            L.rect(v, s1 * z0, 0.42, s1 * z1, 2.44, 0.05, (28, 28, 30), NEGRO)
            for q in range(2): a0 = z0 + 0.05 + q * (z1 - z0 - 0.05) / 2; a1 = a0 + (z1 - z0) / 2 - 0.075; p = g([(a0, 0.62), (a1, 0.62), (a1, 2.36), (a0, 2.36)]); vidrio(L, v, p, goma=0.014); adentro(L, v, p, [], False); reflejo(L, v, p); L.linea(v, g([(a0 + 0.06, 1.0), (a0 + 0.06, 1.6)]), 0.025, (196, 168, 60), CROMO)
        L.texto(v, s1 * (2.2 if not k else -2.0), 2.66, 0.22, "迷津巴士", (40, 92, 70), (110, 0, 0)); L.texto(v, s1 * -3.6, 2.66, 0.16, "44", (40, 92, 70), (110, 0, 0))
        x0 = -2.35 if k == 0 else 2.75
        if k == 0: L.rect(v, -1.9, 0.72 - 0.3, 1.9, 1.0, 0.02, (224, 214, 190), (60, 0, 0)); L.rect(v, -1.84, 0.46, 1.84, 0.96, 0.01, (150, 36, 32), (60, 0, 0)); L.texto(v, -0.55, 0.71, 0.30, "夏祭り", (244, 232, 206)); L.texto(v, 1.0, 0.71, 0.17, "盆踊り大会", (244, 210, 120))
        faro(L, v, s1 * 5.08, 0.74, s1 * 5.22, 0.92, "ambar"); faro(L, v, s1 * -5.22, 0.78, s1 * -5.10, 1.02, "rojo"); L.linea(v, g([(5.2, 2.96), (-5.2, 2.96)]), 0.03, (150, 152, 156), CROMO)
    v = "frente"; L.poli(v, [(-1.4, 0.3), (1.4, 0.3), (1.4, 1.02), (-1.4, 1.02)], (226, 226, 226), PINTURA2); p = [(-1.06, 1.26), (1.06, 1.26), (1.04, 2.46), (-1.04, 2.46)]; vidrio(L, v, p, goma=0.03); adentro(L, v, p, [(0.62, 0.44, 0.42)]); reflejo(L, v, p, fuerza=0.2); L.linea(v, [(0, 1.26), (0, 2.46)], 0.03, (24, 24, 26), GOMA)
    for s in (0.9, -0.12): L.linea(v, [(s, 1.28), (s - 0.74, 1.44)], 0.022, (14, 14, 15), NEGRO)
    L.rect(v, -0.92, 2.54, 0.92, 2.84, 0.03, (16, 16, 18), VIDRIO)
    for s in (1, -1): L.circ(v, s * 0.86, 0.80, 0.115, (186, 188, 190), CROMO); faro(L, v, s * 0.77, 0.71, s * 0.95, 0.89, r=0.09); L.circ(v, s * 0.60, 0.80, 0.085, (186, 188, 190), CROMO); faro(L, v, s * 0.535, 0.735, s * 0.665, 0.865, r=0.065); faro(L, v, s * 0.99, 0.72, s * 1.08, 0.90, "ambar")
    rejilla(L, v, -0.42, 0.72, 0.42, 0.90, 5); L.texto(v, 0, 1.13, 0.13, "迷津巴士", (40, 92, 70), (110, 0, 0)); L.rect(v, -1.4, 0.28, 1.4, 0.64, 0, (70, 72, 76), NEGRO); patente(L, v, 0, 0.47, numero="4-444", w=0.44, h=0.2)
    v = "atras"; L.poli(v, [(-1.4, 0.3), (1.4, 0.3), (1.4, 1.02), (-1.4, 1.02)], (226, 226, 226), PINTURA2); p = [(-0.90, 1.55), (0.90, 1.55), (0.88, 2.44), (-0.88, 2.44)]; vidrio(L, v, p, goma=0.03); adentro(L, v, p, [(-0.5, 0.44, 0.2), (0.0, 0.44, 0.2), (0.5, 0.44, 0.2)]); reflejo(L, v, p, fuerza=0.2); rejilla(L, v, -0.80, 0.72, 0.80, 1.28, 12, cromo=False)
    for s in (1, -1):
        for i, t in enumerate(("rojo", "ambar", "blanco")): faro(L, v, s * 0.95, 1.02 - i * 0.14, s * 1.10, 1.14 - i * 0.14, t)
    L.texto(v, 0, 2.68, 0.2, "44 迷津", (40, 92, 70), (110, 0, 0)); L.rect(v, -1.4, 0.28, 1.4, 0.62, 0, (70, 72, 76), NEGRO); patente(L, v, 0, 0.47, numero="4-444", w=0.44, h=0.2)
    v = "arriba"
    for z in np.arange(-5, 5.1, 0.7): L.linea(v, [(z, 0), (z, 1.1)], 0.02, (200, 200, 200))
    M = casco(a, L); paragolpes(a, L, M, 0.34, 0.64, 0.05, 1, 3.05 + 0.62, 0.14); paragolpes(a, L, M, 0.34, 0.62, 0.05, -1, -2.75 - 0.62, 0.14)
    for z, l in ((1.6, 1.9), (-2.4, 1.9)): M.caja((0, 3.13, z), (1.5, 0.2, l), parche(L, 1), 0.05)               # el aire del techo
    for s in (1, -1): M.tubo([(s * 1.16, 2.55, 5.18), (s * 1.34, 2.60, 5.40), (s * 1.36, 2.35, 5.44)], 0.018, parche(L, 0), 5); M.caja((s * 1.36, 2.12, 5.44), (0.20, 0.42, 0.08), parche(L, 0), 0.03)
    luces(M, a, [(0.78, 0.72, 0.94, 0.88, 1), (0.545, 0.745, 0.655, 0.855, 1)], [(0.955, 1.025, 1.095, 1.135)])
    M2 = Malla(); z = 5.262; M2.cara([(-0.90, 2.56, z), (0.90, 2.56, z), (0.90, 2.82, z), (-0.90, 2.82, z)], [(0.99, 0.02), (0.01, 0.02), (0.01, 0.48), (0.99, 0.48)], (0, 2.7, 0)); M.une(M2, 1)          # el cartel del recorrido
    return a, L, M


def luces_textura(out):
    """Auto_Luces.png: arriba, el faro, la luz de atras y el cartel del taxi; abajo, el cartel del recorrido del colectivo. Es lo que brilla."""
    n, m = 1024, 512; im = Image.new("RGB", (n, m), (255, 236, 196)); d = ImageDraw.Draw(im); yy, xx = np.mgrid[0:256, 0:256] / 255.0 - 0.5; r = np.hypot(xx, yy * 0.8)
    f = np.clip(1.25 - r * 1.5, 0.3, 1)[..., None] * np.array([255, 240, 206.0]) * (0.86 + 0.14 * np.cos(xx * 90))[..., None]; c = np.clip(1.1 - r * 1.2, 0.35, 1)[..., None] * np.array([255, 34, 22.0]) * (0.86 + 0.14 * np.cos(xx * 90) * np.cos(yy * 90))[..., None]
    im.paste(Image.fromarray(np.clip(f, 0, 255).astype(np.uint8)), (0, 0)); im.paste(Image.fromarray(np.clip(c, 0, 255).astype(np.uint8)), (256, 0))
    def t(x, y, w, h, txt, col):
        q = ImageFont.truetype(FUENTE, 200); b = q.getbbox(txt); g = Image.new("L", (b[2] - b[0], b[3] - b[1])); ImageDraw.Draw(g).text((-b[0], -b[1]), txt, font=q, fill=255); im.paste(col, (x, y), g.resize((w, h), Image.LANCZOS))
    t(560, 60, 310, 130, "TAXI", (150, 24, 20)); d.rectangle((0, 256, n, m), fill=(36, 26, 14))
    for x in range(0, n, 8): d.line((x, 256, x, m), fill=(26, 18, 10))
    d.rectangle((24, 284, 250, 484), fill=(255, 150, 40)); t(50, 312, 174, 146, "44", (30, 20, 10)); t(290, 300, 480, 168, "迷津 → 夜市", (255, 176, 70)); t(810, 320, 180, 128, "終點", (255, 120, 50)); im.save(out + "/Auto_Luces.png")


MODELOS = {"Sedan": sedan, "Taxi": lambda: sedan(True), "Compacto": compacto, "Furgon": furgon, "Camioneta": camioneta, "Colectivo": colectivo}

if __name__ == "__main__":
    OUT = sys.argv[1]; que = sys.argv[2:] or list(MODELOS); os.makedirs(OUT, exist_ok=True)
    luces_textura(OUT)
    for i, n in enumerate(que):
        a, L, M = MODELOS[n](); c, m = L.listo(); c, m = ensucia(c, m, 100 + i * 10, L.suelo, 1.0); c.save(f"{OUT}/Auto_{n}.png"); m.save(f"{OUT}/Auto_{n}_m.png")
        np.savez(f"{OUT}/{n}.npz", v=np.array(M.v), uv=np.array(M.uv), f=np.array([list(f) + [-1] * (16 - len(f)) for f in M.f]), mat=np.array(M.mat), ruedas=np.array([(float(a.w(z)) - 0.085, a.r, z) for z in a.ruedas]), largo=a.L, alto=a.H)
        print(n, M.tris(), "triangulos", flush=True)
