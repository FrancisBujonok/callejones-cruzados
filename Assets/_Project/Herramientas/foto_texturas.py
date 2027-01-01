"""
Prueba de estilo "foto" (videoclub): las texturas que se repiten (piso, paredes, chapa, mostrador).

Uso: python foto_texturas.py <salida> [carpeta de cielos .npy] [carpeta con las fotos de Poly Haven]
(necesita numpy, scipy y Pillow)

La idea: una foto se reconoce por tres cosas que un color plano no tiene, y aca se pintan las tres:
1. Detalle en todos los tamanos a la vez (manchas grandes, granito chico): ruido "fbm".
2. Relieve: se arma un mapa de alturas y se le calcula la luz de costado. Queda pintada en el color.
3. Historia: mugre donde se junta (abajo, en las juntas), desgaste donde se toca.
Todas se repiten sin costura porque el ruido se arma con ondas enteras (transformada de Fourier).
"""
import sys, os
import numpy as np
from scipy import ndimage as nd
from PIL import Image

OUT = sys.argv[1] if len(sys.argv) > 1 else "."


def noise(n, m, beta=2.0, seed=0, lo=0, hi=1e9, ax=1.0, ay=1.0):
    """Ruido que se repite, 0..1. beta: 1 = aspero, 3 = nubes. lo/hi: que tamanos de mancha entran."""
    r = np.random.default_rng(seed)
    fy = np.fft.fftfreq(n)[:, None] * n * ay; fx = np.fft.rfftfreq(m)[None, :] * m * ax
    f = np.sqrt(fx ** 2 + fy ** 2); f[0, 0] = 1
    a = f ** (-beta / 2.0) * (f >= lo) * (f <= hi); a[0, 0] = 0
    s = np.fft.irfft2(a * np.exp(2j * np.pi * r.random(f.shape)), s=(n, m))
    s -= s.mean(); s /= s.std() + 1e-9
    return np.clip(s * 0.19 + 0.5, 0, 1)


def step(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)


def worley(n, m, k, seed=0):
    """Distancia al punto mas cercano y al segundo (se repite). Sirve para grietas y piedritas."""
    r = np.random.default_rng(seed); p = r.random((k, 2)) * (n, m)
    p = np.concatenate([p + (i * n, j * m) for i in (-1, 0, 1) for j in (-1, 0, 1)])
    from scipy.spatial import cKDTree
    yy, xx = np.mgrid[0:n, 0:m]
    d, _ = cKDTree(p).query(np.stack([yy.ravel(), xx.ravel()], 1), k=2)
    s = np.sqrt(n * m / k)
    return (d[:, 0] / s).reshape(n, m), (d[:, 1] / s).reshape(n, m)


def light(h, k=1.0, ang=-0.8):
    """La luz de costado sobre un mapa de alturas: 1 = plano."""
    gy = np.roll(h, -1, 0) - np.roll(h, 1, 0); gx = np.roll(h, -1, 1) - np.roll(h, 1, 1)
    return np.clip(1 + k * (gx * np.cos(ang) + gy * np.sin(ang)), 0.35, 1.7)


def mix(a, b, t): return a * (1 - t[..., None]) + np.asarray(b, float) * t[..., None]


def solid(n, m, rgb): return np.ones((n, m, 3)) * np.asarray(rgb, float)


def save(name, a, alpha=None):
    a = np.clip(a, 0, 255)
    a += np.random.default_rng(1).normal(0, 1.2, a.shape[:2])[..., None]          # el grano de una foto
    a = np.clip(a, 0, 255).astype("u1")
    if alpha is not None: a = np.dstack([a, (np.clip(alpha, 0, 1) * 255).astype("u1")])
    Image.fromarray(a).save(os.path.join(OUT, name + ".png")); print(name, a.shape)


def piso(n=1024):
    """Cemento viejo de feria, 4 metros: barro seco, manchas de aceite, parches claros gastados."""
    big, mid, fine, grit = noise(n, n, 2.6, 1), noise(n, n, 1.9, 2, 6), noise(n, n, 1.1, 3, 40), noise(n, n, 0.3, 4, 160)
    d1, d2 = worley(n, n, 9000, 5)
    peb = 1 - step(d1, 0.12, 0.34)
    c1, c2 = worley(n, n, 26, 6)
    wob = (noise(n, n, 2.0, 7, 4) - 0.5) * 0.12
    crack = (1 - step(c2 - c1 + wob * 0.6, 0.0, 0.018)) * step(noise(n, n, 2.2, 8), 0.45, 0.62)
    h = big * 0.4 + mid * 0.5 + fine * 0.25 + peb * 0.06 * step(mid, 0.4, 0.7) - crack * 0.22
    col = solid(n, n, (104, 98, 86))
    col = mix(col, (66, 60, 50), step(big, 0.42, 0.66) * 0.9)                      # tierra pisada
    col = mix(col, (150, 144, 130), step(noise(n, n, 2.0, 9, 3), 0.60, 0.74) * step(fine, 0.35, 0.6) * 0.85)   # gastado
    col = mix(col, (78, 80, 62), step(noise(n, n, 2.3, 10, 2), 0.58, 0.76) * 0.5)  # verdin
    col = mix(col, (34, 32, 30), step(noise(n, n, 2.8, 11, 2), 0.66, 0.78) * 0.75) # aceite
    col = mix(col, (128, 122, 108), peb * step(grit, 0.5, 0.7) * 0.45)
    col = mix(col, (28, 26, 23), crack * 0.85)
    col *= light(nd.gaussian_filter(h, 1.5, mode="wrap"), 8)[..., None]
    col = mix(col, (172, 166, 150), step(noise(n, n, 1.9, 13, 3), 0.66, 0.80) * step(mid, 0.45, 0.7) * 0.6)      # polvo claro
    col *= (0.86 + 0.28 * fine)[..., None] * (0.93 + 0.14 * grit)[..., None]
    wet = step(noise(n, n, 2.9, 12, 1), 0.56, 0.68)                                # charquitos: mas oscuro y brillante
    col *= (1 - 0.35 * wet)[..., None]
    save("Piso", col, 0.10 + 0.72 * wet + 0.14 * fine)                             # el brillo va en el canal alfa


def ranurado(n=1024):
    """El panel con ranuras donde se cuelgan los estantes. 1.2 m: ranura cada 10 cm, junta cada 60."""
    y = np.arange(n)[:, None] / n * 12 % 1.0; x = np.arange(n)[None, :] / n * 2 % 1.0
    groove = (1 - step(np.abs(y - 0.5), 0.05, 0.085)) * np.ones((1, n)); seam = (1 - step(np.minimum(x, 1 - x), 0.002, 0.006)) * np.ones((n, 1))
    lip = np.exp(-((y - 0.62) / 0.05) ** 2) * np.ones((1, n))
    fine, mid = noise(n, n, 1.0, 21, 60), noise(n, n, 2.0, 22, 3)
    drip = noise(n, n, 1.7, 23, 3, ax=0.16, ay=5.0)
    col = solid(n, n, (186, 183, 172))
    col = mix(col, (150, 140, 116), step(mid, 0.42, 0.75) * 0.55)
    col = mix(col, (112, 100, 78), step(drip, 0.58, 0.80) * 0.45)
    col = mix(col, (96, 88, 74), np.exp(-((y - 0.70) / 0.14) ** 2) * np.ones((1, n)) * (0.25 + 0.5 * mid))      # mugre abajo de cada ranura
    chip = step(noise(n, n, 1.6, 24, 12), 0.70, 0.76)
    col = mix(col, (92, 74, 54), chip * 0.7)
    col = mix(col, (30, 28, 25), groove * 0.94); col = mix(col, (214, 210, 198), lip * 0.35); col = mix(col, (52, 48, 42), seam * 0.85)
    col *= (0.95 + 0.10 * fine)[..., None]
    save("Ranurado", col)


def laminado(n=512):
    """La tapa del mostrador: formica gris con granito, anillos de vasos y rayones. 1.5 m."""
    fine, mid = noise(n, n, 0.4, 31, 60), noise(n, n, 2.2, 32, 2)
    col = solid(n, n, (158, 156, 150)); col *= (0.88 + 0.24 * fine)[..., None]
    d1, _ = worley(n, n, 5000, 33); col = mix(col, (92, 90, 86), (1 - step(d1, 0.10, 0.22)) * 0.45)
    col = mix(col, (118, 108, 92), step(mid, 0.5, 0.8) * 0.5)
    r = np.random.default_rng(34); yy, xx = np.mgrid[0:n, 0:n]
    for _ in range(7):                                                               # vasos
        cy, cx, R = r.random() * n, r.random() * n, r.uniform(15, 20)
        dy, dx = (yy - cy + n / 2) % n - n / 2, (xx - cx + n / 2) % n - n / 2
        ring = np.exp(-((np.hypot(dy, dx) - R) / 1.3) ** 2) * (0.4 + 0.6 * step(np.sin(np.arctan2(dy, dx) * 1.0 + r.random() * 6), -0.4, 0.5))
        col = mix(col, (96, 76, 52), ring * 0.55)
    im = np.zeros((n, n))
    for _ in range(150):                                                             # rayones
        a = r.uniform(-0.6, 0.6) + (np.pi / 2 if r.random() < 0.2 else 0); L = int(r.uniform(20, 160)); y0, x0 = r.random() * n, r.random() * n
        t = np.arange(L); im[((y0 + t * np.sin(a)).astype(int)) % n, ((x0 + t * np.cos(a)).astype(int)) % n] += r.uniform(0.2, 0.7)
    col = mix(col, (206, 204, 198), np.clip(im, 0, 1) * 0.5)
    save("Laminado", col)


def revoque(n=1024):
    """Pared de revoque gris, 3 m: humedad que baja, pintura saltada, manchas de cinta."""
    big, mid, fine = noise(n, n, 2.5, 41), noise(n, n, 1.8, 42, 8), noise(n, n, 0.8, 43, 60)
    drip = noise(n, n, 1.8, 44, 2, ax=0.2, ay=4.0)
    peel = step(noise(n, n, 1.9, 45, 4), 0.62, 0.645)
    h = mid * 0.4 + fine * 0.3 - peel * 0.10
    col = solid(n, n, (138, 136, 126)); col = mix(col, (104, 102, 92), step(big, 0.4, 0.75) * 0.7)
    col = mix(col, (70, 66, 54), step(drip, 0.55, 0.82) * 0.65); col = mix(col, (84, 96, 80), step(noise(n, n, 2.4, 46, 2), 0.62, 0.8) * 0.4)
    col = mix(col, (166, 158, 142), peel * 0.8)
    rim = np.clip(nd.gaussian_filter(peel, 2.0, mode="wrap") - peel, 0, 1) * 2; col = mix(col, (52, 48, 42), rim * 0.7)
    col *= light(nd.gaussian_filter(h, 2.2, mode="wrap"), 7)[..., None] * (0.92 + 0.16 * fine)[..., None]
    save("Revoque", col)


def chapa(n=1024):
    """Chapa galvanizada con oxido, 2.4 m. La forma de onda la tiene el modelo; aca va el color."""
    big, mid, fine = noise(n, n, 2.4, 51), noise(n, n, 1.7, 52, 8), noise(n, n, 0.7, 53, 80)
    drip = noise(n, n, 1.8, 54, 2, ax=0.18, ay=5.0)
    spang, _ = worley(n, n, 1500, 55)
    col = solid(n, n, (138, 142, 142)); col *= (0.90 + 0.2 * spang.clip(0, 1))[..., None]
    rust = step(big * 0.55 + drip * 0.55 + mid * 0.18, 0.62, 0.86)
    col = mix(col, (118, 70, 40), rust * 0.85); col = mix(col, (74, 40, 24), step(rust * mid, 0.42, 0.72) * 0.8)
    col = mix(col, (60, 58, 54), step(noise(n, n, 2.2, 56, 3), 0.6, 0.8) * 0.5)
    y = np.arange(n)[:, None] / n; seam = np.exp(-(((y * 2) % 1.0 - 0.5) / 0.006) ** 2) * np.ones((1, n)); col = mix(col, (36, 32, 28), seam * 0.7)
    r = np.random.default_rng(57); yy, xx = np.mgrid[0:n, 0:n]
    for i in range(16):                                                              # clavos con su lagrima de oxido
        cx = (i + 0.5) / 16 * n; cy = (0.25 if i % 2 else 0.75) * n + r.uniform(-6, 6)
        dx, dy = (xx - cx + n / 2) % n - n / 2, yy - cy
        col = mix(col, (70, 38, 22), np.exp(-(dx / 5) ** 2) * (dy > 0) * np.exp(-np.clip(dy, 0, None) / 60) * 0.7); col = mix(col, (44, 40, 36), (np.hypot(dx, dy) < 5) * 0.9)
    save("Chapa", col * (0.93 + 0.14 * fine)[..., None])


def pintado(name, rgb, seed, n=512):
    """Metal pintado y saltado (columnas, puertas): abajo asoma oxido."""
    mid, fine, big = noise(n, n, 1.8, seed, 6), noise(n, n, 0.8, seed + 1, 60), noise(n, n, 2.4, seed + 2)
    chip = step(noise(n, n, 1.7, seed + 3, 5) * 0.6 + noise(n, n, 2.6, seed + 5, 1) * 0.55, 0.735, 0.75)   # saltada en pocos lugares, juntos
    col = solid(n, n, rgb); col = mix(col, np.array(rgb) * 0.55, step(big, 0.42, 0.8) * 0.7); col = mix(col, np.array(rgb) * 1.25 + 12, step(mid, 0.6, 0.8) * 0.4)
    col = mix(col, (108, 66, 42), chip * 0.9); rim = np.clip(nd.gaussian_filter(chip, 1.5, mode="wrap") - chip, 0, 1) * 2; col = mix(col, (24, 22, 20), rim * 0.6)
    drip = noise(n, n, 1.8, seed + 4, 2, ax=0.2, ay=5.0); col = mix(col, (44, 38, 30), step(drip, 0.6, 0.85) * 0.5)
    save(name, col * light(nd.gaussian_filter(mid * 0.12 - chip * 0.10, 1.6, mode="wrap"), 6)[..., None] * (0.94 + 0.12 * fine)[..., None])


def madera(n=512):
    """Tablas oscuras, 1.2 m: cuatro tablas con su veta y clavos."""
    col = np.zeros((n, n, 3)); w = n // 4
    for i in range(4):
        warp = noise(n, w, 3.0, 60 + i, 0, ay=3.0)
        ring = np.sin((np.arange(w)[None, :] / w * 5 + warp * 6 + i) * 2 * np.pi) * 0.5 + 0.5
        fib = noise(n, w, 1.0, 70 + i, 4, ax=0.35, ay=6.0)
        b = np.array((104, 74, 50)) * (0.78 + 0.13 * i % 0.4)
        c = np.ones((n, w, 3)) * b; c = mix(c, b * 0.6, ring * 0.5); c *= (0.55 + 0.9 * fib)[..., None]
        e = np.minimum(np.arange(w), w - 1 - np.arange(w))[None, :]; c = mix(c, (18, 13, 9), (1 - step(e, 0, 3)) * np.ones((n, 1)))
        col[:, i * w:(i + 1) * w] = c
    save("Madera", mix(col, (40, 32, 26), step(noise(n, n, 2.2, 80, 2), 0.55, 0.8) * 0.5))


def cielo(hd):
    """El cielo: dos fotos HDR de Poly Haven (CC0): el atardecer violeta y las nubes de Venecia."""
    a, b = np.load(os.path.join(hd, "dawn.npy")).astype(float), np.load(os.path.join(hd, "venice.npy")).astype(float)
    n, m = 512, 1024
    up = lambda q: np.stack([nd.zoom(np.nan_to_num(q[..., k]), (n / q.shape[0], m / q.shape[1]), order=1, mode="nearest") for k in range(3)], -1)
    a, b = up(a), up(b)
    lum = np.clip(b @ [0.3, 0.6, 0.1], 0, 4); cl = lum / (nd.gaussian_filter(lum, 60, mode="wrap") + 1e-6)          # solo las nubes
    cl[int(n * 0.40):] = 1 + (cl[int(n * 0.40)] - 1)[None] * np.linspace(1, 0, n - int(n * 0.40))[:, None] ** 8                 # sin los edificios de la foto
    a = np.clip(a / np.percentile(a[:n // 2], 80), 0, 2.2) ** 0.75
    v = np.linspace(0, 1, n)[:, None]; hor = np.exp(-((v - 0.47) / 0.10) ** 2)[..., None]
    grey = a.mean(-1, keepdims=True); a = a * 0.45 + grey * 0.55
    col = a * np.array((50, 40, 58)) + hor * np.array((104, 44, 30)) * np.clip(a.mean(-1, keepdims=True), 0.3, 1.4)
    col *= np.clip(0.55 + 0.45 * np.roll(cl, 300, 1), 0.4, 1.5)[..., None]
    col[int(n * 0.5):] = col[int(n * 0.5) - 1][None] * np.linspace(1, 0.15, n - int(n * 0.5))[:, None, None]
    k = np.clip((v - 0.30) / 0.12, 0, 1)[..., None]                                                                   # cerca del horizonte, sin las torres borrosas de la foto
    col = col * (1 - k) + nd.gaussian_filter1d(col, 90, axis=1, mode="wrap") * k
    col = col * 0.62 + col.mean(-1, keepdims=True) * 0.38                                                              # menos violeta: el protagonista es el local
    nube = step(nd.gaussian_filter(noise(n, m, 2.6, 61, 2, ax=2.6, ay=0.4), (2, 7), mode="wrap"), 0.46, 0.80) * np.clip((0.49 - v) / 0.05, 0, 1); borde = nube * (1 - nube) * 4   # nubes finas, encendidas en el borde
    col = col * (1 - 0.45 * nube)[..., None] + borde[..., None] * hor * np.array((46, 16, 6)); col *= 1 + hor * (np.array((1.06, 0.80, 0.62)) - 1)
    save("Cielo", nd.gaussian_filter(col, (1.2, 1.2, 0)) * np.array((1.06, 0.95, 0.96)))


# ------------------------------------------------------------------ con fotos de verdad
def foto(carpeta, nombre, n=1024):
    """Una textura de Poly Haven (CC0), ya bajada a 'carpeta'."""
    return np.asarray(Image.open(os.path.join(carpeta, nombre + ".jpg")).convert("RGB").resize((n, n), Image.LANCZOS)).astype(float)


def con_fotos(c):
    """Rehace las texturas grandes mezclando fotos reales con las manchas de arriba. Las fotos ponen el
    detalle que no se puede inventar; las manchas, la historia de este lugar en particular."""
    n = 1024; lum = lambda a: (a @ [0.3, 0.59, 0.11])
    oscuro, claro = foto(c, "damaged_concrete_floor"), foto(c, "dirty_concrete")
    parche = step(noise(n, n, 2.1, 9, 2) * 0.7 + noise(n, n, 1.6, 2, 10) * 0.3, 0.50, 0.66)                       # gastado: asoma el cemento claro
    col = oscuro * 1.45; col = mix(col, claro * np.array((0.80, 0.78, 0.70)), parche * 0.72)
    col = mix(col, (40, 40, 30), step(noise(n, n, 2.4, 10, 2), 0.58, 0.80) * 0.45); wet = step(noise(n, n, 2.9, 12, 1), 0.56, 0.68)
    col *= (1 - 0.38 * wet)[..., None]; col = col * 0.55 + lum(col)[..., None] * 0.45 * np.array((1.0, 1.01, 0.95))                    # casi gris
    moho = step(noise(n, n, 2.0, 77, 3) * 0.6 + noise(n, n, 1.3, 78, 14) * 0.4, 0.50, 0.62); clara = step(noise(n, n, 2.2, 79, 3), 0.58, 0.74)
    col *= (1.12 - 0.50 * moho + 0.42 * clara * (1 - moho))[..., None]; col[..., 1] *= 1 + 0.05 * moho                        # moho negro y manchas gastadas: el contraste del video
    save("Piso", np.clip(col, 0, 235), 0.10 + 0.74 * wet + 0.16 * lum(col) / 255)

    y = foto(c, "painted_plaster_wall"); g = lum(y); det = g / (nd.gaussian_filter(g, 40, mode="wrap") + 1e-6)     # solo el grano de la pared
    drip = noise(n, n, 1.8, 44, 2, ax=0.2, ay=4.0); hum = step(noise(n, n, 2.5, 41), 0.45, 0.8)
    col = (y * 0.35 + g[..., None] * 0.65) * np.array((0.80, 0.80, 0.74)); col = mix(col, (92, 88, 74), step(drip, 0.52, 0.82) * 0.55); col = mix(col, (86, 90, 78), hum * 0.45); save("Revoque", col)
    r = np.asarray(Image.open(os.path.join(OUT, "Ranurado.png")).convert("RGB")).astype(float); save("Ranurado", r * np.clip(det, 0.7, 1.3)[..., None] ** 1.6)
    save("Madera", foto(c, "dark_wooden_planks") * np.array((1.05, 0.92, 0.80)))

    m = foto(c, "rusty_metal_03"); hue = (m[..., 0] - m[..., 2]) / (m.max(-1) + 1e-6); paint = step(m[..., 1] / (m[..., 0] + 1e-6), 0.44, 0.58)                     # donde la chapa sigue siendo amarilla
    sh = lum(m) / 150.0; rust = (m * 0.6 + lum(m)[..., None] * 0.4) * np.array((0.86, 0.76, 0.72))
    for name, rgb in (("Pintado_Verde", (44, 96, 88)), ("Pintado_Gris", (122, 122, 116)), ("Pintado_Rojo", (134, 36, 30))):
        q = np.array(rgb)[None, None] * np.clip(sh, 0.5, 1.35)[..., None]; save(name, rust * (1 - paint[..., None]) + q * paint[..., None])
    ch = np.asarray(Image.open(os.path.join(OUT, "Chapa.png")).convert("RGB")).astype(float); save("Chapa", mix(ch, rust, (1 - paint) * 0.6) * np.clip(sh / nd.gaussian_filter(sh, 30, mode="wrap"), 0.75, 1.25)[..., None])
    print("con fotos de Poly Haven")


if __name__ == "__main__":
    piso(); ranurado(); laminado(); revoque(); chapa(); madera()
    pintado("Pintado_Verde", (38, 92, 84), 91); pintado("Pintado_Gris", (112, 112, 108), 101); pintado("Pintado_Rojo", (128, 32, 26), 111)
    if len(sys.argv) > 2: cielo(sys.argv[2])
    if len(sys.argv) > 3: con_fotos(sys.argv[3])
