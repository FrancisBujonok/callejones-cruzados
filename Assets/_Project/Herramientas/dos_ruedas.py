"""
Paso 92: la bicicleta de paseo (con canasto, guardabarros y portaequipaje) y el scooter. Genericos, sin marcas.

Uso: python dos_ruedas.py <carpeta de salida>
Bici.png lleva transparencia: los rayos y el canasto son dibujos recortados. Las mascaras (_m) son como las de los autos.
"""
import sys
from types import SimpleNamespace
from vehiculos_base import *
import ruedas
from vehiculos import proyecta, parche, normal, junta, faro, rejilla

# ------------------------------------------------------------------ bicicleta
# Parches de 1/8 en la columna de la derecha de la textura: pintura, cromo, goma, asiento, rojo, ambar, negro brillante, crema
PB = {n: (0.89, 1 - (i + 0.85) / 8, 0.985, 1 - (i + 0.15) / 8) for i, n in enumerate(("pintura", "cromo", "goma", "asiento", "rojo", "blanco", "negro", "corcho"))}


def bici_textura(n=1024, ss=3):
    N = n * ss; im = Image.new("RGB", (N, N), (120, 122, 126)); al = Image.new("L", (N, N), 0); ms = Image.new("RGB", (N, N), (200, 0, 0)); d, a, m = ImageDraw.Draw(im), ImageDraw.Draw(al), ImageDraw.Draw(ms)
    for nom, c, k in (("pintura", (232, 232, 232), (150, 255, 0)), ("cromo", (176, 178, 182), (230, 0, 0)), ("goma", (34, 34, 36), (30, 0, 0)), ("asiento", (52, 40, 34), (70, 0, 0)), ("rojo", (168, 20, 18), (200, 0, 0)), ("blanco", (214, 218, 216), (220, 0, 0)), ("negro", (30, 30, 32), (110, 0, 0)), ("corcho", (120, 84, 54), (25, 0, 0))):
        u0, v0, u1, v1 = PB[nom]; q = ((u0 - 0.015) * N, (1 - v1 - 0.015) * N, (u1 + 0.02) * N, (1 - v0 + 0.015) * N); d.rectangle(q, fill=c); a.rectangle(q, fill=255); m.rectangle(q, fill=k)
    cx, cy, R = 0.43 * N, 0.43 * N, 0.42 * N                                                                       # rueda: llanta y 36 rayos cruzados
    for r0, c, w in ((0.955, (150, 152, 156), 0.045), (0.925, (206, 208, 212), 0.018), (0.985, (26, 26, 28), 0.03)):
        q = (cx - R * r0, cy - R * r0, cx + R * r0, cy + R * r0); d.ellipse(q, outline=c, width=int(R * w)); a.ellipse(q, outline=255, width=int(R * w))
    for i in range(36):
        t = i * 2 * math.pi / 36; s = 1 if i % 4 < 2 else -1; h = t + s * 1.15; q = (cx + math.cos(h) * R * 0.055, cy + math.sin(h) * R * 0.055, cx + math.cos(t) * R * 0.94, cy + math.sin(t) * R * 0.94); c = (190, 192, 196) if i % 2 else (150, 152, 156); d.line(q, fill=c, width=int(ss * 3.0)); a.line(q, fill=255, width=int(ss * 3.0))
    for r0, c in ((0.085, (110, 112, 116)), (0.05, (180, 182, 186))): q = (cx - R * r0, cy - R * r0, cx + R * r0, cy + R * r0); d.ellipse(q, fill=c); a.ellipse(q, fill=255)
    for t in (0.6, 0.6 + math.pi): q = (cx + math.cos(t) * R * 0.66, cy + math.sin(t) * R * 0.66); d.rounded_rectangle((q[0] - R * .05, q[1] - R * .03, q[0] + R * .05, q[1] + R * .03), 8, fill=(226, 130, 30)); a.rounded_rectangle((q[0] - R * .05, q[1] - R * .03, q[0] + R * .05, q[1] + R * .03), 8, fill=255)
    y0, y1 = 0.875 * N, 0.995 * N                                                                                # canasto: una franja de alambre tejido
    for i in range(61): x = 0.01 * N + i * 0.0141 * N; d.line((x, y0, x, y1), fill=(178, 180, 184) if i % 2 else (140, 142, 146), width=int(ss * 2.6)); a.line((x, y0, x, y1), fill=255, width=int(ss * 2.6))
    for i in range(8): y = y0 + i * (y1 - y0) / 7; w = int(ss * (6 if i in (0, 7) else 2.6)); d.line((0.008 * N, y, 0.86 * N, y), fill=(190, 192, 196), width=w); a.line((0.008 * N, y, 0.86 * N, y), fill=255, width=w)
    im, al, ms = im.resize((n, n), Image.LANCZOS), al.resize((n, n), Image.LANCZOS), ms.resize((n, n), Image.LANCZOS); c = np.asarray(im).astype(float); g, f = ruido(n, n, 9, 3, 5), ruido(n, n, 110, 4, 3); c *= (0.86 + 0.26 * f)[..., None]; k = (np.clip((g - 0.5) * 3, 0, 1) * 0.45)[..., None]; c = c * (1 - k) + np.array([126, 74, 42.0]) * k
    im = Image.fromarray(np.clip(c, 0, 255).astype(np.uint8)); im.putalpha(al); return im, ms


def arco(M, c, R, a0, a1, ancho, uv, pasos=12, alto=0.012):
    """Guardabarros: una cinta curva que sigue la rueda."""
    for i in range(pasos):
        q = []
        for t in (a0 + (a1 - a0) * i / pasos, a0 + (a1 - a0) * (i + 1) / pasos): t = math.radians(t); q.append((c[1] + R * math.sin(t), c[2] + R * math.cos(t), math.sin(t), math.cos(t)))
        (y0, z0, sy0, sz0), (y1, z1, sy1, sz1) = q; u0, v0, u1, v1 = uv
        for x0, x1, h0, h1 in ((-ancho, -ancho * 0.5, -alto, 0.004), (-ancho * 0.5, ancho * 0.5, 0.004, 0.004), (ancho * 0.5, ancho, 0.004, -alto)):
            p = [(c[0] + x0, y0 + sy0 * h0, z0 + sz0 * h0), (c[0] + x1, y0 + sy0 * h1, z0 + sz0 * h1), (c[0] + x1, y1 + sy1 * h1, z1 + sz1 * h1), (c[0] + x0, y1 + sy1 * h0, z1 + sz1 * h0)]; w = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]; M.cara(p, w, c); M.cara([tuple(np.add(e, (0, -sy0 * 0.002, -sz0 * 0.002))) for e in p], w, tuple(np.array(c) + np.array([0, sy0, sz0]) * 9))


def toro(M, c, R, r, uv, n=22, k=6):
    for i in range(n):
        for j in range(k):
            P = lambda a, b: (c[0] + r * math.sin(b), c[1] + (R + r * math.cos(b)) * math.sin(a), c[2] + (R + r * math.cos(b)) * math.cos(a)); a0, a1, b0, b1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n, 2 * math.pi * j / k, 2 * math.pi * (j + 1) / k; am = (a0 + a1) / 2; u0, v0, u1, v1 = uv
            M.cara([P(a0, b0), P(a0, b1), P(a1, b1), P(a1, b0)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], (c[0], c[1] + R * math.sin(am), c[2] + R * math.cos(am)))


def bicicleta(giro=0.0, canasto=True):
    """giro: grados que tiene doblado el manubrio."""
    M, F = Malla(), Malla(); r = 0.33; T = lambda G, pts, rr, u, l=6: G.tubo(pts, rr, PB[u], l); H, D = (0, r, -0.53), (0, r, 0.56)
    def rueda(G, c):
        toro(G, c, r - 0.016, 0.0175, PB["goma"])
        for x, s in ((0.004, 1), (-0.004, -1)):
            q = [(c[0] + x, c[1] + (r - 0.02) * math.sin(t), c[2] + (r - 0.02) * math.cos(t)) for t in np.linspace(0, 2 * math.pi, 22, endpoint=False)]; w = [(0.43 + 0.415 * math.cos(t) * s, 1 - 0.43 + 0.415 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 22, endpoint=False)]; G.cara(q, w, (c[0] - x * 99, c[1], c[2]))
        G.tubo([(c[0] - 0.05, c[1], c[2]), (c[0] + 0.05, c[1], c[2])], 0.014, PB["cromo"], 6)
    rueda(M, H); B, S = (0, 0.285, -0.09), (0, 0.76, -0.255)
    T(M, [(0, 0.70, 0.372), (0, 0.56, 0.31), (0, 0.38, 0.14), B], 0.0165, "pintura", 7); T(M, [(0, 0.79, 0.35), (0, 0.66, 0.24), (0, 0.49, 0.03), (0, 0.46, -0.15)], 0.0135, "pintura", 7); T(M, [B, S], 0.0155, "pintura", 7); T(M, [(0, 0.67, 0.377), (0, 0.85, 0.337)], 0.021, "pintura", 7); T(M, [(-0.04, 0.285, -0.09), (0.04, 0.285, -0.09)], 0.026, "pintura", 8)
    for s in (1, -1): T(M, [(s * 0.02, 0.285, -0.11), (s * 0.055, 0.30, -0.25), (s * 0.055, r, -0.53)], 0.0095, "pintura", 5); T(M, [(s * 0.018, 0.66, -0.225), (s * 0.055, 0.55, -0.36), (s * 0.055, r, -0.53)], 0.0085, "pintura", 5)
    T(M, [S, (0, 0.90, -0.305)], 0.0125, "cromo"); u = PB["asiento"]
    for (z0, w0, h0), (z1, w1, h1) in zip([(-0.44, 0.03, 0.02), (-0.42, 0.085, 0.045), (-0.34, 0.10, 0.045), (-0.25, 0.065, 0.035), (-0.17, 0.028, 0.028)], [(-0.42, 0.085, 0.045), (-0.34, 0.10, 0.045), (-0.25, 0.065, 0.035), (-0.17, 0.028, 0.028), (-0.155, 0.012, 0.012)]):
        P = lambda z, w, h, t: (w * math.cos(t), 0.915 + h * max(-0.45, math.sin(t)) + (0.02 if z < -0.3 else 0.0), z); ts = np.linspace(0, 2 * math.pi, 9)
        for t0, t1 in zip(ts[:-1], ts[1:]): M.cara([P(z0, w0, h0, t0), P(z0, w0, h0, t1), P(z1, w1, h1, t1), P(z1, w1, h1, t0)], [(u[0], u[1]), (u[2], u[1]), (u[2], u[3]), (u[0], u[3])], (0, 0.91, (z0 + z1) / 2))
    for s in (1, -1): T(M, [(s * 0.05, 0.885, -0.40), (s * 0.03, 0.875, -0.28)], 0.02, "cromo", 6)                # resortes
    arco(M, H, r + 0.026, 62, 205, 0.03, PB["cromo"])
    for s in (1, -1): T(M, [(s * 0.065, 0.735, -0.30), (s * 0.072, 0.735, -0.55), (s * 0.06, 0.735, -0.80), (0, 0.735, -0.82)], 0.006, "cromo", 5); T(M, [(s * 0.07, 0.735, -0.62), (s * 0.06, r, -0.53)], 0.005, "cromo", 4)
    for z in (-0.40, -0.50, -0.60, -0.70): T(M, [(-0.07, 0.735, z), (0.07, 0.735, z)], 0.005, "cromo", 4)
    M.caja((0, 0.70, -0.83), (0.05, 0.05, 0.02), PB["rojo"], 0.006)
    M.caja((0.052, 0.305, -0.30), (0.012, 0.075, 0.50), PB["pintura"], 0.004); q = [(0.060, 0.285 + 0.085 * math.sin(t), -0.09 + 0.085 * math.cos(t)) for t in np.linspace(0, 2 * math.pi, 14, endpoint=False)]; M.cara(q, [(PB["cromo"][0], PB["cromo"][1])] * 14, (-9, 0.28, -0.09))
    for s, g in ((1, 1), (-1, -1)): e = (s * 0.085, 0.285 + g * 0.11, -0.09 - g * 0.12); T(M, [(s * 0.07, 0.285, -0.09), e], [0.012, 0.008], "cromo", 5); M.caja((s * 0.135, e[1], e[2]), (0.085, 0.022, 0.07), PB["goma"], 0.004)
    for s in (1, -1): T(M, [(s * 0.065, r, -0.53), (s * 0.085, 0.02, -0.66), (s * 0.02, 0.015, -0.67)], 0.008, "cromo", 5)           # la pata de atras
    # ---- todo lo que dobla con el manubrio
    rueda(F, D)
    for s in (1, -1): T(F, [(0, 0.665, 0.378), (s * 0.05, 0.64, 0.385), (s * 0.052, 0.48, 0.44), (s * 0.05, r, 0.56)], 0.0105, "pintura", 6)
    arco(F, D, r + 0.026, 15, 150, 0.03, PB["cromo"]); T(F, [(0, 0.85, 0.337), (0, 0.985, 0.305), (0, 1.0, 0.33)], 0.0125, "cromo")
    for s in (1, -1): T(F, [(0, 1.0, 0.33), (s * 0.10, 1.02, 0.335), (s * 0.22, 1.045, 0.27), (s * 0.27, 1.03, 0.12)], 0.0105, "cromo"); T(F, [(s * 0.265, 1.032, 0.155), (s * 0.28, 1.022, 0.02)], 0.017, "corcho", 7); T(F, [(s * 0.235, 1.03, 0.25), (s * 0.25, 1.0, 0.14)], 0.005, "cromo", 4)
    F.tubo([(-0.14, 1.055, 0.315), (-0.14, 1.085, 0.315)], [0.028, 0.016], PB["cromo"], 8); F.tubo([(0.045, 0.70, 0.60), (0.045, 0.70, 0.66)], [0.022, 0.038], PB["cromo"], 8); F.cara([(0.045 + 0.036 * math.cos(t), 0.70 + 0.036 * math.sin(t), 0.661) for t in np.linspace(0, 2 * math.pi, 10, endpoint=False)], [(PB["blanco"][0], PB["blanco"][1])] * 10, (0.045, 0.70, 0))
    if canasto:
        a, b, y0, y1, z0, z1 = 0.13, 0.18, 0.80, 1.03, 0.42, 0.66; e = 0.05; V = lambda x, t: (0.01 + 0.85 * x, 0.007 + 0.116 * t)
        b0, b1 = [(-a, y0, z0), (a, y0, z0), (a, y0, z1), (-a, y0, z1)], [(-b, y1, z0 - 0.01), (b, y1, z0 - 0.01), (b, y1, z1 + e), (-b, y1, z1 + e)]; L_ = [0, 0.3, 0.5, 0.8, 1.0]
        for i in range(4):
            p = [b0[i], b0[(i + 1) % 4], b1[(i + 1) % 4], b1[i]]; w = [V(L_[i], 0), V(L_[i + 1], 0), V(L_[i + 1], 1), V(L_[i], 1)]; F.cara(p, w, (0, 0.9, 0.54)); F.cara(p, w, tuple(np.array((0, 0.9, 0.54)) + 50 * (np.mean(p, 0) - np.array((0, 0.9, 0.54)))))
        F.cara(b0, [V(0, 0), V(0.3, 0), V(0.3, 1), V(0, 1)], (0, 9, 0.5)); F.cara(b0, [V(0, 0), V(0.3, 0), V(0.3, 1), V(0, 1)], (0, -9, 0.5)); F.tubo(b1 + [b1[0]], 0.0065, PB["cromo"], 4, False); T(F, [(0.0, 0.80, 0.45), (0.0, 0.70, 0.40)], 0.008, "cromo", 4)
    eje = np.array([0, 0.18, -0.04]); eje = eje / np.linalg.norm(eje); c0 = np.array([0, 0.76, 0.357]); t = math.radians(giro); K = np.array([[0, -eje[2], eje[1]], [eje[2], 0, -eje[0]], [-eje[1], eje[0], 0]]); R = np.eye(3) + math.sin(t) * K + (1 - math.cos(t)) * K @ K
    F.v = [tuple(c0 + R @ (np.array(p) - c0)) for p in F.v]; M.une(F); return M


# ------------------------------------------------------------------ scooter

def loft(M, L, secs, lados=14, tapas=(True, True), uvf=None, mat=0):
    """Une ovalos cuadrados. Cada seccion: (y, z, medio ancho, medio alto, angulo del 'alto' en grados desde arriba hacia adelante, exponente)."""
    an = []
    for y, z, a, b, g, e in secs:
        g = math.radians(g); n = np.array([0, math.cos(g), math.sin(g)]); c = np.array([0, y, z]); s = lambda v: math.copysign(abs(v) ** (2 / e), v); an.append([c + np.array([a * s(math.cos(t)), 0, 0]) + n * b * s(math.sin(t)) for t in np.linspace(0, 2 * math.pi, lados, endpoint=False) + math.pi / lados])
    A = SimpleNamespace(lados=1); f = uvf or (lambda p, n: proyecta(A, L, p, n))
    for i in range(len(secs) - 1):
        c = (np.mean(an[i], 0) + np.mean(an[i + 1], 0)) / 2
        for k in range(lados):
            p = [an[i][k], an[i][(k + 1) % lados], an[i + 1][(k + 1) % lados], an[i + 1][k]]; n = normal(p, c)
            if n is not None: M.cara(p, f(p, n), c, mat)
    for e, o in ((0, 1), (-1, -2)):
        if tapas[0 if e == 0 else 1]: c = np.mean(an[o], 0); n = normal(an[e], c); M.cara(an[e], f(an[e], n), c, mat)


def scooter(caja=False):
    L = Lienzo(2048); S = 720; L.vista("lado0", 2, 2, 1370, 864, -0.98, -0.02, S); L.vista("arriba", 2, 870, 1370, 260, -0.98, 0.0, S); L.vista("frente", 2, 1136, 576, 864, -0.4, -0.02, S); L.vista("atras", 582, 1136, 576, 864, -0.4, -0.02, S); L.vista("parche", 1164, 1136, 140, 280, 0, 0, 140)
    for v in ("lado0", "arriba", "frente", "atras"): x, y, w, h, a0, b0, s = L.vistas[v]; L.rect(v, a0, b0, a0 + w / s, b0 + h / s, 0, (232, 232, 232), (150, 255, 0))
    cols = (((28, 28, 30), (60, 0, 0)), ((232, 232, 232), (150, 255, 0)), ((176, 178, 182), (230, 0, 0)), ((52, 60, 68), (255, 0, 0)), ((40, 34, 32), (80, 0, 0)), ((70, 72, 76), (110, 0, 0)), ((206, 200, 186), (60, 0, 0)), ((150, 40, 34), (90, 0, 0)))
    for i, (c, m) in enumerate(cols): L.rect("parche", (i % 2) * 0.5, (i // 2) * 0.5, (i % 2) * 0.5 + 0.5, (i // 2) * 0.5 + 0.5, 0, c, m)
    U = lambda i: parche(L, i); plano = lambda i: (lambda p, n: [(U(i)[0] + (U(i)[2] - U(i)[0]) * (q % 2), U(i)[1] + (U(i)[3] - U(i)[1]) * (q // 2 % 2)) for q in range(len(p))]); N = (60, 0, 0)
    v = "lado0"                                                                                                # dibujo de costado: juntas, toma de aire, moldura
    junta(L, v, [(-0.06, 0.60), (-0.35, 0.655), (-0.80, 0.66)], 0.007); junta(L, v, [(-0.10, 0.34), (-0.30, 0.42), (-0.52, 0.47), (-0.84, 0.53)], 0.007); junta(L, v, [(-0.36, 0.44), (-0.40, 0.65)], 0.006); L.linea(v, [(-0.14, 0.545), (-0.78, 0.60)], 0.016, (36, 36, 38), N); rejilla(L, v, -0.34, 0.455, -0.20, 0.51, 4, 0.012, False);
    junta(L, v, [(0.36, 0.30), (0.40, 0.60), (0.37, 0.84)], 0.006); v = "frente"; junta(L, v, [(-0.13, 0.80), (-0.09, 0.40), (0.09, 0.40), (0.13, 0.80)], 0.006); rejilla(L, v, -0.06, 0.52, 0.06, 0.60, 4, 0.012, False); L.circ(v, 0, 0.70, 0.022, (196, 198, 202), (230, 0, 0))
    for s in (1, -1): faro(L, v, s * 0.13, 0.72, s * 0.20, 0.78, "ambar", 0.015)
    L.circ(v, 0, 0.955, 0.088, (190, 192, 196), (230, 0, 0)); faro(L, v, -0.072, 0.883, 0.072, 1.027, r=0.072)
    v = "atras"; faro(L, v, -0.085, 0.585, 0.085, 0.645, "rojo", 0.02)
    for s in (1, -1): faro(L, v, s * 0.095, 0.585, s * 0.135, 0.64, "ambar", 0.01)
    v = "arriba"; junta(L, v, [(-0.84, 0.05), (-0.70, 0.11)], 0.006)
    M = Malla(); r = 0.215; zt, zd = -0.60, 0.63
    for z, s in ((zt, 1), (zd, 1)): w = ruedas.malla("chapa", r, 0.10, 16); M.une(w, 1, (0, r, z)); w = ruedas.malla("chapa", r, 0.10, 16); w.v = [(-x, y, -q) for x, y, q in w.v]; M.une(w, 1, (0, r, z))
    loft(M, L, [(0.44, -0.02, 0.10, 0.10, 0, 3), (0.49, -0.08, 0.135, 0.155, 0, 3), (0.535, -0.25, 0.158, 0.145, 0, 3), (0.565, -0.45, 0.160, 0.12, 0, 3), (0.59, -0.66, 0.140, 0.085, 0, 3), (0.612, -0.82, 0.10, 0.045, 0, 3), (0.615, -0.865, 0.07, 0.03, 0, 3)])
    loft(M, L, [(0.69, -0.01, 0.09, 0.03, 0, 2.6), (0.71, -0.06, 0.125, 0.05, 0, 2.6), (0.72, -0.24, 0.14, 0.055, 0, 2.6), (0.745, -0.40, 0.145, 0.062, 0, 2.6), (0.755, -0.58, 0.14, 0.055, 0, 2.6), (0.745, -0.70, 0.10, 0.03, 0, 2.6)], uvf=plano(4))
    loft(M, L, [(0.27, 0.35, 0.15, 0.03, 60, 3), (0.40, 0.385, 0.195, 0.038, 80, 3), (0.60, 0.41, 0.215, 0.045, 90, 3), (0.76, 0.395, 0.20, 0.05, 97, 3), (0.86, 0.375, 0.13, 0.05, 100, 3)], uvf=lambda p, n: plano(1)(p, n) if n[2] < -0.3 else proyecta(SimpleNamespace(lados=1), L, p, n))
    loft(M, L, [(0.285, 0.36, 0.17, 0.022, 0, 4), (0.27, 0.20, 0.18, 0.025, 0, 4), (0.27, -0.06, 0.17, 0.03, 0, 4)], uvf=plano(5)); loft(M, L, [(0.985, 0.30, 0.10, 0.05, 0, 3), (0.965, 0.38, 0.135, 0.08, 0, 3), (0.955, 0.45, 0.115, 0.088, 0, 2.4), (0.955, 0.475, 0.09, 0.085, 0, 2)])
    M.tubo([(0, 0.86, 0.38), (0, 0.93, 0.36)], 0.035, U(0), 8); arco(M, (0, r, zd), r + 0.03, 10, 150, 0.06, (L.uv("parche", 0.6, 0.12)[0], L.uv("parche", 0.6, 0.12)[1], L.uv("parche", 0.9, 0.38)[0], L.uv("parche", 0.9, 0.38)[1]), 12, 0.035)
    for s in (1, -1):
        M.tubo([(s * 0.066, r, zd), (s * 0.066, 0.36, 0.56), (s * 0.05, 0.47, 0.49)], 0.016, U(2), 6); M.tubo([(s * 0.06, 1.0, 0.34), (s * 0.20, 1.035, 0.30), (s * 0.33, 1.03, 0.22)], 0.012, U(2), 6); M.tubo([(s * 0.22, 1.037, 0.288), (s * 0.34, 1.029, 0.214)], 0.018, U(0), 8); M.tubo([(s * 0.18, 1.03, 0.345), (s * 0.30, 1.02, 0.285)], 0.006, U(2), 4)
        M.tubo([(s * 0.17, 1.035, 0.31), (s * 0.20, 1.15, 0.30), (s * 0.24, 1.21, 0.31)], 0.006, U(0), 5); M.caja((s * 0.265, 1.235, 0.31), (0.12, 0.075, 0.03), U(0), 0.012); b = U(3); M.cara([(s * 0.265 - 0.05, 1.205, 0.294), (s * 0.265 + 0.05, 1.205, 0.294), (s * 0.265 + 0.05, 1.265, 0.294), (s * 0.265 - 0.05, 1.265, 0.294)], [(b[0], b[1]), (b[2], b[1]), (b[2], b[3]), (b[0], b[3])], (0, 1.2, 9))
    M.caja((0, 0.30, -0.36), (0.20, 0.16, 0.34), U(5), 0.02); M.caja((0.10, 0.235, -0.50), (0.07, 0.11, 0.34), U(5), 0.02); M.tubo([(-0.09, 0.27, -0.30), (-0.12, 0.25, -0.42), (-0.125, 0.25, -0.50)], 0.018, U(2), 6); M.tubo([(-0.125, 0.25, -0.50), (-0.125, 0.265, -0.56), (-0.125, 0.30, -0.80)], [0.03, 0.05, 0.045], U(0), 9)
    for s in (1, -1): M.tubo([(s * 0.05, 0.24, -0.28), (s * 0.13, 0.01, -0.36)], 0.011, U(2), 5); M.tubo([(s * 0.10, 0.70, -0.60), (s * 0.095, 0.705, -0.88), (0, 0.705, -0.90)], 0.010, U(2), 6)
    for z in (-0.74, -0.82): M.tubo([(-0.098, 0.705, z), (0.098, 0.705, z)], 0.007, U(2), 5)
    M.caja((0, 0.50, -0.845), (0.17, 0.11, 0.008), U(6)); M.caja((0, 0.44, -0.80), (0.12, 0.20, 0.012), U(0))
    if caja:                                                                                                   # el baul de reparto
        M.caja((0, 0.90, -0.74), (0.40, 0.36, 0.40), U(7), 0.03); M.caja((0, 1.09, -0.74), (0.42, 0.04, 0.42), U(6), 0.012); M.caja((0, 0.90, -0.945), (0.07, 0.03, 0.012), U(2), 0.004)
    ts = np.linspace(0, 2 * math.pi, 14, endpoint=False); M.cara([(0.068 * math.cos(t), 0.955 + 0.068 * math.sin(t), 0.482) for t in ts], [(0.125 + 0.11 * math.cos(t), 0.75 + 0.22 * math.sin(t)) for t in ts], (0, 0.955, 0), 2)
    M.cara([(-0.078, 0.59, -0.872), (0.078, 0.59, -0.872), (0.078, 0.64, -0.872), (-0.078, 0.64, -0.872)], [(0.26, 0.52), (0.49, 0.52), (0.49, 0.98), (0.26, 0.98)], (0, 0.6, 0), 3)
    return L, M


if __name__ == "__main__":
    from vehiculos import ensucia
    OUT = sys.argv[1]; guarda = lambda n, M: (np.savez(f"{OUT}/{n}.npz", v=np.array(M.v), uv=np.array(M.uv), f=np.array([list(f) + [-1] * (24 - len(f)) for f in M.f]), mat=np.array(M.mat)), print(n, M.tris()))
    c, m = bici_textura(); c.save(OUT + "/Bici.png"); m.save(OUT + "/Bici_m.png"); guarda("BiciA", bicicleta(18)); guarda("BiciB", bicicleta(-24)); guarda("BiciC", bicicleta(4, False))
    L, M = scooter(); c, m = L.listo(); c, m = ensucia(c, m, 400, None, 0.8); c.resize((1024, 1024), Image.LANCZOS).save(OUT + "/Scooter.png"); m.resize((1024, 1024), Image.LANCZOS).save(OUT + "/Scooter_m.png"); guarda("Scooter", M); guarda("ScooterReparto", scooter(True)[1])
