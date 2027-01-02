"""Paso 92: las ruedas de los vehiculos. Una textura con cuatro llantas (auto, chapa, reparto, colectivo) y una malla por tipo."""
import sys
from vehiculos_base import *

TIPOS = ["auto", "chapa", "reparto", "colectivo"]; C = {t: ((i % 2) * 0.4375 + 0.21875, 1 - ((i // 2) * 0.4375 + 0.21875)) for i, t in enumerate(TIPOS)}; RU = 0.212


def textura(n=1024, ss=3):
    N = n * ss; im = Image.new("RGB", (N, N), (26, 26, 28)); ms = Image.new("RGB", (N, N), (30, 0, 0)); d, m = ImageDraw.Draw(im), ImageDraw.Draw(ms)
    for t in TIPOS:
        cx, cy = C[t][0] * N, (1 - C[t][1]) * N; R = RU * N
        def circ(r, c, k=None, x=0.0, y=0.0):
            q = (cx + x * R - r * R, cy + y * R - r * R, cx + x * R + r * R, cy + y * R + r * R); d.ellipse(q, fill=c)
            if k: m.ellipse(q, fill=k)
        circ(1.05, (34, 34, 36), (30, 0, 0)); circ(0.97, (40, 40, 42)); circ(0.90, (33, 33, 35)); circ(0.86, (44, 44, 46)); circ(0.84, (35, 35, 37))
        for i in range(90): a = i * math.pi / 45; d.line((cx + math.cos(a) * R * 0.975, cy + math.sin(a) * R * 0.975, cx + math.cos(a) * R * 1.05, cy + math.sin(a) * R * 1.05), fill=(18, 18, 20), width=ss * 2)
        LL = 0.66; circ(LL + 0.02, (22, 22, 24)); base = {"auto": (168, 170, 174), "chapa": (150, 152, 156), "reparto": (206, 204, 196), "colectivo": (160, 164, 168)}[t]; bri = (170, 0, 0) if t != "reparto" else (110, 0, 0)
        circ(LL, tuple(int(q * 0.86) for q in base), bri); circ(LL * 0.94, tuple(int(q * 0.55) for q in base), bri); circ(LL * 0.90, base, bri)
        if t == "auto":                                                                                        # taza de plastico de 9 rayos
            for i in range(9):
                a = i * 2 * math.pi / 9; w = 0.20
                q = [(cx + math.cos(a + s * w * k) * R * r, cy + math.sin(a + s * w * k) * R * r) for s, k, r in ((-1, 1.0, 0.54), (1, 1.0, 0.54), (1, 0.8, 0.26), (-1, 0.8, 0.26))]; d.polygon(q, fill=(40, 40, 42)); m.polygon(q, fill=(40, 0, 0))
            circ(0.20, (186, 188, 192)); circ(0.17, (150, 152, 156)); circ(0.07, (60, 62, 66))
        else:
            k, h, r0 = {"chapa": (8, 0.060, 0.44), "reparto": (8, 0.055, 0.43), "colectivo": (8, 0.085, 0.45)}[t]
            circ(0.56, tuple(int(q * 0.92) for q in base)); circ(0.34, tuple(min(255, int(q * 1.06)) for q in base)); circ(0.31, tuple(int(q * 0.9) for q in base))
            for i in range(k): a = i * 2 * math.pi / k; circ(h, (24, 24, 26), (30, 0, 0), math.cos(a) * r0, math.sin(a) * r0)
            nt = 10 if t == "colectivo" else 4; rt = 0.255 if t == "colectivo" else 0.20
            for i in range(nt): a = (i + 0.5) * 2 * math.pi / nt; circ(0.036, (70, 72, 76), None, math.cos(a) * rt, math.sin(a) * rt); circ(0.022, (120, 122, 126), None, math.cos(a) * rt, math.sin(a) * rt)
            circ(0.15, (196, 198, 202) if t != "reparto" else (90, 92, 96), (230, 0, 0)); circ(0.11, (140, 142, 146))
    y0 = int(0.885 * N)                                                                                         # la banda de rodamiento
    d.rectangle((0, y0, N, N), fill=(38, 38, 40)); m.rectangle((0, y0, N, N), fill=(25, 0, 0))
    for y in (0.915, 0.94, 0.965): d.rectangle((0, y * N - 3 * ss, N, y * N + 3 * ss), fill=(14, 14, 15))
    for i in range(64): x = i * N / 64; d.line((x, y0, x + N * 0.006, 0.915 * N), fill=(16, 16, 17), width=3 * ss); d.line((x + N * 0.006, 0.965 * N, x, N), fill=(16, 16, 17), width=3 * ss)
    im, ms = im.resize((n, n), Image.LANCZOS), ms.resize((n, n), Image.LANCZOS); a = np.asarray(im).astype(float); g, f = ruido(n, n, 8, 5, 5), ruido(n, n, 90, 6, 3)
    a *= (0.84 + 0.3 * f)[..., None]; k = np.clip((g - 0.46) * 2.6, 0, 1) * 0.4; a = a * (1 - k[..., None]) + np.array([96, 82, 66.0]) * k[..., None]; ms = np.asarray(ms).astype(float); ms[..., 0] *= 1 - 0.7 * k
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), Image.fromarray(ms.astype(np.uint8))


def malla(tipo, r, ancho, lados=20):
    """Acostada sobre X; la cara de afuera mira a +X."""
    M = Malla(); w = ancho / 2; cu, cv = C[tipo]; perfil = [(w * 0.55, 0.0), (w * 0.62, 0.30), (w * 0.30, 0.40), (w * 0.40, 0.60), (w * 0.86, 0.665), (w, 0.82), (w * 0.93, 0.955), (w * 0.66, 1.0), (-w * 0.66, 1.0), (-w * 0.93, 0.955), (-w, 0.8), (-w * 0.6, 0.55), (-w * 0.6, 0.0)]
    for i in range(lados):
        a0, a1 = 2 * math.pi * i / lados, 2 * math.pi * (i + 1) / lados
        for j in range(len(perfil) - 1):
            (x0, r0), (x1, r1) = perfil[j], perfil[j + 1]
            P = lambda x, q, a: (x, q * r * math.sin(a), q * r * math.cos(a))
            if j == 7: uv = [(i / lados * 3, 0.01), ((i + 1) / lados * 3, 0.01), ((i + 1) / lados * 3, 0.105), (i / lados * 3, 0.105)]
            else: uv = [(cu + RU * q * math.cos(a), cv + RU * q * math.sin(a)) for q, a in ((r0, a0), (r0, a1), (r1, a1), (r1, a0))] if j < 10 else [(cu + RU * 0.9, cv)] * 4
            p = [P(x0, r0, a0), P(x0, r0, a1), P(x1, r1, a1), P(x1, r1, a0)]
            if r0 < 1e-6: p, uv = [p[0], p[2], p[3]], [uv[0], uv[2], uv[3]]
            if r1 < 1e-6: p, uv = [p[0], p[1], p[2]], uv[:3]
            M.cara(p, uv, (0, 0, 0) if j > 4 else (-1, 0, 0) if True else None)
    return M


if __name__ == "__main__":
    OUT = sys.argv[1]; c, m = textura(); c.save(OUT + "/Auto_Ruedas.png"); m.save(OUT + "/Auto_Ruedas_m.png")
    for n, t, r, w in (("Rueda_auto", "auto", 0.31, 0.19), ("Rueda_chapa", "chapa", 0.27, 0.15), ("Rueda_furgon", "chapa", 0.32, 0.20), ("Rueda_reparto", "reparto", 0.27, 0.16), ("Rueda_colectivo", "colectivo", 0.50, 0.28)):
        M = malla(t, r, w, 24 if r > 0.4 else 20); np.savez(f"{OUT}/{n}.npz", v=np.array(M.v), uv=np.array(M.uv), f=np.array([list(f) + [-1] * (16 - len(f)) for f in M.f]), mat=np.array(M.mat)); print(n, M.tris())
