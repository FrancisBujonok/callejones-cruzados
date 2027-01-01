"""
Estilo "foto" para el capitulo 1 (la feria): las mismas texturas de siempre, en alta y gastadas.

Uso: python foto_feria.py <salida> <fotos Poly Haven> <carpeta con generar_objetos.py y generar_feria45.py> <carpeta con las texturas viejas>

Que hace:
- superficies(): 16 materiales (madera, chapa, tela, revoque...) en GRIS MEDIO. No traen color: el color lo sigue
  poniendo la paleta de siempre, y el shader los multiplica. Asi un puesto rojo sigue siendo rojo, pero de madera.
- baldosas(), asfalto(), fachadas(), toldos(), ladrillo(), piedra(), pasto(): las que se repiten.
- hojas(), interiores(): FeriaFiesta, FeriaObjetos y FeriaInteriores. Los scripts viejos ya las dibujaban en grande y las achicaban;
  aca no se achican, y se les suma desgaste de foto.
- plantas(): hojas de verdad (miles), no bochas.
- suaves(): lo que se pinto pixel por pixel (peluches, gato) agrandado sin escalones y con pelo.
"""
import sys, os, math
import numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFont, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
_argv, sys.argv = sys.argv, [sys.argv[0], sys.argv[1]]
import foto_texturas as T
from foto_texturas import noise, step, worley, light, mix, solid
sys.argv = _argv
OUT, PH, HER, VIEJAS = sys.argv[1:5]
LUM = np.array([0.3, 0.59, 0.11])


def lum(a): return a @ LUM
def ph(n, s=1024): return np.asarray(Image.open(os.path.join(PH, n + ".jpg")).convert("RGB").resize((s, s), Image.LANCZOS)).astype(float)
def grano(n, k=36, s=1024): g = lum(ph(n, s)); return g / (nd.gaussian_filter(g, k, mode="wrap") + 1e-6)     # solo el detalle fino de una foto
def rgb(h): h = h.lstrip("#"); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def save(name, a, alpha=None, jpg=False, grain=1.0):
    a = np.clip(a + np.random.default_rng(1).normal(0, grain, a.shape[:2])[..., None], 0, 255).astype("u1")
    if alpha is not None: a = np.dstack([a, (np.clip(alpha, 0, 1) * 255).astype("u1")])
    im = Image.fromarray(a); jpg = jpg or alpha is None; p = os.path.join(OUT, name + (".jpg" if jpg else ".png"))
    im.save(p, quality=92, subsampling=0) if jpg else im.save(p); print(name, a.shape, os.path.getsize(p) // 1024, "KB")


# ======================================================================== superficies

def gris(a, top=2.4):
    """Lleva una foto a gris medio: promedio 0.4 en luz (lineal). El shader multiplica por 2.5."""
    lin = (np.clip(a, 1, 255) / 255) ** 2.2; lin = lin / lin.mean((0, 1)).mean() * 0.4
    return (np.clip(lin, 0, 1) ** (1 / 2.2)) * 255


def tablas(n, k, seed, vertical=True, junta=0.5, tono=0.10):
    """Tablas: tono por tabla, junta oscura con su canto iluminado."""
    r = np.random.default_rng(seed); x = np.arange(n) / n * k; i = x.astype(int); f = x - i
    t = 1 + (r.random(k) - 0.5)[i % k] * 2 * tono; d = np.minimum(f, 1 - f) * (n / k); l = 1 - junta * np.exp(-(d / 2.2) ** 2) + 0.10 * np.exp(-((f * n / k - 5) / 2.5) ** 2)
    a = np.tile((t * l)[None, :], (n, 1)); return a if vertical else a.T


def superficies():
    n = 1024; w = ph("dark_wooden_planks"); wl = lum(w); m = ph("rusty_metal_03"); ml = lum(m); c = ph("dirty_concrete"); p = ph("painted_plaster_wall"); dc = ph("damaged_concrete_floor")
    veta = grano("dark_wooden_planks", 26); veta = veta if np.abs(np.diff(veta, axis=0)).mean() < np.abs(np.diff(veta, axis=1)).mean() else veta.T          # veta a lo largo
    capas = []
    # 0 madera pintada: se ve la veta debajo, saltada en los cantos
    t = tablas(n, 10, 3, True, 0.55, 0.09); salt = step(noise(n, n, 1.7, 5, 3, ax=0.5, ay=1.6) * 0.6 + noise(n, n, 1.0, 6, 30) * 0.4 + (1 - t) * 0.5, 0.60, 0.70)
    a = solid(n, n, (150, 150, 150)) * (0.72 + 0.28 * np.clip(veta, 0.4, 1.5))[..., None] * t[..., None]; a *= (0.86 + 0.28 * noise(n, n, 2.2, 7))[..., None]; a = mix(a, (74, 64, 56), salt * 0.7); capas.append(a)
    # 1 madera al natural, 2 madera oscura
    a = solid(n, n, (150, 138, 124)) * (0.45 + 0.55 * np.clip(veta, 0.3, 1.7))[..., None] * tablas(n, 8, 13, True, 0.6, 0.16)[..., None]; capas.append(a * (0.85 + 0.3 * noise(n, n, 2.4, 14))[..., None])
    a = (w if veta is not None else w) * 1.0; capas.append(a * tablas(n, 6, 23, True, 0.35, 0.10)[..., None])
    # 3 chapa pintada, 4 chapa oxidada
    pint = step(m[..., 1] / (m[..., 0] + 1e-6), 0.44, 0.58); rust = (m * 0.30 + ml[..., None] * 0.70) * np.array((1.06, 0.96, 0.90))
    a = solid(n, n, (150, 150, 150)) * np.clip(ml / 150, 0.6, 1.3)[..., None]; capas.append(a * (0.35 + 0.65 * pint)[..., None] + rust * 0.65 * (1 - pint[..., None])); capas.append(rust)
    # 5 persiana: chorreado vertical y rayones
    ch = noise(n, n, 1.6, 51, 3, ax=0.25, ay=4.0); ra = noise(n, n, 0.8, 52, 50, ax=2.5, ay=0.2); a = solid(n, n, (150, 148, 142)) * (0.72 + 0.36 * ch + 0.18 * ra)[..., None]; a = mix(a, (104, 84, 66), step(noise(n, n, 2.0, 53, 2, ax=0.4, ay=2), 0.60, 0.78) * 0.5); capas.append(a * np.clip(grano("rusty_metal_03", 20), 0.8, 1.2)[..., None])
    # 6 plastico
    a = solid(n, n, (150, 150, 150)) * (0.90 + 0.14 * noise(n, n, 2.6, 61) + 0.08 * noise(n, n, 0.7, 62, 60, ax=0.3, ay=2))[..., None]; capas.append(mix(a, (96, 92, 84), step(noise(n, n, 1.9, 63, 3), 0.62, 0.85) * 0.35))
    # 7 tela: trama, pliegues suaves y manchas
    yy, xx = np.mgrid[0:n, 0:n]; tr = 0.5 + 0.25 * np.sin(xx * 2 * np.pi / 5.12) + 0.25 * np.sin(yy * 2 * np.pi / 5.12); pl = nd.gaussian_filter(noise(n, n, 2.2, 71, 2, 40, ax=0.5, ay=5.0), 6, mode="wrap")
    a = solid(n, n, (150, 148, 144)) * (0.62 + 0.10 * tr + 0.62 * pl)[..., None]; capas.append(mix(a, (110, 96, 78), step(noise(n, n, 2.2, 72, 2), 0.58, 0.82) * 0.3))
    # 8 revoque, 9 hormigon
    drip = noise(n, n, 1.8, 84, 2, ax=0.25, ay=4.0); a = p * 0.4 + lum(p)[..., None] * 0.6; a = mix(a, (88, 84, 74), step(drip, 0.54, 0.84) * 0.5); capas.append(mix(a, (70, 74, 64), step(noise(n, n, 2.5, 81), 0.5, 0.85) * 0.35))
    a = c * 0.5 + lum(c)[..., None] * 0.5; capas.append(mix(a, (70, 68, 62), step(noise(n, n, 2.2, 91, 2), 0.52, 0.8) * 0.4))
    # 10 asfalto / goma
    g = lum(dc); d1, _ = worley(n, n, 14000, 101); a = solid(n, n, (120, 120, 120)) * (0.72 + 0.34 * (1 - step(d1, 0.1, 0.5)) * noise(n, n, 0.4, 102, 60) + 0.24 * noise(n, n, 2.0, 103))[..., None]; capas.append(a * np.clip(g / nd.gaussian_filter(g, 30, mode="wrap"), 0.75, 1.3)[..., None])
    # 11 papel y carton
    fib = noise(n, n, 0.9, 111, 40, ax=0.5, ay=2); dobl = noise(n, n, 2.0, 112, 2, 14); a = solid(n, n, (152, 148, 140)) * (0.86 + 0.12 * fib)[..., None] * light(dobl * 9, 0.9)[..., None]; capas.append(mix(a, (112, 92, 66), step(noise(n, n, 2.3, 113, 2), 0.58, 0.8) * 0.3))
    # 12 hojas
    capas.append(follaje(n))
    # 13 cuero / tela lisa
    a = solid(n, n, (150, 150, 150)) * (0.80 + 0.22 * noise(n, n, 1.2, 131, 16) + 0.20 * noise(n, n, 2.4, 132, 2))[..., None]; capas.append(a)
    # 14 tejas
    k = 12; y = np.arange(n) / n * k; fy = (y % 1)[:, None]; x = np.arange(n) / n * k; fx = (x % 1)[None, :]; rr = np.random.default_rng(141).random((k, k)); ton = rr[(y.astype(int) % k)][:, (x.astype(int) % k)]
    a = solid(n, n, (130, 126, 122)) * ((0.55 + 0.55 * np.sin(fx * np.pi) ** 0.7) * (0.55 + 0.5 * fy) * (0.8 + 0.4 * ton) * (0.8 + 0.4 * noise(n, n, 1.6, 142, 4)))[..., None]; capas.append(a)
    # 15 casi liso
    capas.append(solid(n, n, (150, 150, 150)) * (0.94 + 0.12 * noise(n, n, 2.2, 151))[..., None])
    sheet = np.zeros((4 * n, 4 * n, 3))
    for i, a in enumerate(capas): sheet[(i // 4) * n:(i // 4 + 1) * n, (i % 4) * n:(i % 4 + 1) * n] = gris(a)
    save("Superficies", sheet, jpg=True, grain=0.8)


def follaje(n):
    r = np.random.default_rng(120); im = Image.new("RGB", (n, n), (34, 40, 24)); d = ImageDraw.Draw(im)
    for i in range(5200):
        t = i / 5200; x, y = r.random(2) * n; a = r.random() * 6.28; L = n * (0.018 + r.random() * 0.016); w = L * 0.45; v = 46 + 110 * t * (0.6 + 0.4 * r.random()); c = (int(v * 0.86), int(v), int(v * 0.56))
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                if -L < x + ox < n + L and -L < y + oy < n + L: hoja(d, x + ox, y + oy, a, L, w, c)
    a = np.asarray(im).astype(float); return a * 0.25 + lum(a)[..., None] * 0.75


def hoja(d, x, y, a, L, w, c):
    ca, sa = math.cos(a), math.sin(a); p = [(-1, 0), (-0.4, 0.8), (0.3, 0.75), (1, 0), (0.3, -0.75), (-0.4, -0.8)]
    d.polygon([(x + (u * L * 0.5) * ca - (v * w * 0.5) * sa, y + (u * L * 0.5) * sa + (v * w * 0.5) * ca) for u, v in p], fill=c)
    d.line([(x - L * 0.45 * ca, y - L * 0.45 * sa), (x + L * 0.45 * ca, y + L * 0.45 * sa)], fill=tuple(int(k * 1.18) for k in c), width=1)


# ======================================================================== lo que se repite

def losas(n, k, base, junta, seed, ancho=5.0, var=0.10):
    """k x k baldosas: cada una con su tono, su giro de foto, el canto gastado y la junta con tierra."""
    r = np.random.default_rng(seed); c = ph("dirty_concrete", n); g = lum(c); g = g / (nd.gaussian_filter(g, n / 30, mode="wrap") + 1e-6); s = n // k; out = np.zeros((n, n, 3)); yy, xx = np.mgrid[0:s, 0:s]
    d = np.minimum(np.minimum(xx, s - 1 - xx), np.minimum(yy, s - 1 - yy)).astype(float); d += (noise(s, s, 1.4, seed + 9, 6) - 0.5) * 9
    for j in range(k):
        for i in range(k):
            ox, oy = r.integers(0, n - s, 2); t = np.rot90(g[oy:oy + s, ox:ox + s], r.integers(4)); ton = 1 + (r.random() - 0.5) * 2 * var; tint = 1 + (r.random(3) - 0.5) * 0.05
            out[j * s:(j + 1) * s, i * s:(i + 1) * s] = rgb(base) * tint * ton * (0.55 + 0.45 * np.clip(t, 0.5, 1.5))[..., None] * (1 + 0.10 * np.exp(-((d - ancho * 1.9) / 3) ** 2) - 0.22 * np.exp(-(d / (ancho * 1.4)) ** 2))[..., None]
            if r.random() < 0.13:                                                       # una rajadura
                x, y = r.random() * s, 0.0; pts = []
                while 0 <= y < s: pts.append((x, y)); x += r.normal(0, 5); y += 6
                im = Image.new("L", (s, s), 0); ImageDraw.Draw(im).line(pts, fill=255, width=2); q = np.asarray(im) / 255.0; q = np.rot90(q, r.integers(4)); out[j * s:(j + 1) * s, i * s:(i + 1) * s] *= (1 - 0.55 * nd.gaussian_filter(q, 0.8))[..., None]
            out[j * s:(j + 1) * s, i * s:(i + 1) * s] = mix(out[j * s:(j + 1) * s, i * s:(i + 1) * s], rgb(junta), 1 - step(d, ancho * 0.35, ancho * 0.9))
    return out


def baldosas():
    n = 2048; a = losas(n, 8, "#B4A894", "#564C40", 61, 7.0, 0.09)
    a = mix(a, (74, 64, 52), step(noise(n, n, 2.2, 62, 2), 0.54, 0.80) * 0.42); a = mix(a, (52, 46, 40), step(noise(n, n, 1.9, 63, 5), 0.66, 0.78) * 0.45)           # pisadas y derrames
    r = np.random.default_rng(64); ch = Image.new("L", (n, n), 0); d = ImageDraw.Draw(ch)
    for _ in range(46): x, y = r.random(2) * n; s = 7 + r.random() * 9; d.ellipse([x - s, y - s * 0.8, x + s, y + s * 0.8], fill=int(110 + r.random() * 110))                         # chicles
    a = mix(a, (48, 44, 40), nd.gaussian_filter(np.asarray(ch) / 255.0, 1.6)); save("Baldosas", a, jpg=True)


def asfalto():
    n = 1024; d1, _ = worley(n, n, 12000, 11); pie = 1 - step(d1, 0.12, 0.5); ton = noise(n, n, 0.3, 12, 120); a = solid(n, n, (62, 60, 58)) * (0.62 + 0.9 * pie * ton + 0.35 * noise(n, n, 2.2, 13))[..., None]
    c1, c2 = worley(n, n, 9, 14); wob = (noise(n, n, 1.9, 15, 4) - 0.5) * 0.18; gr = (1 - step(c2 - c1 + wob, 0, 0.022)) * step(noise(n, n, 2.2, 16), 0.42, 0.6); a *= (1 - 0.6 * nd.gaussian_filter(gr, 0.8))[..., None]
    a = mix(a, (30, 29, 29), step(noise(n, n, 2.6, 17, 1), 0.60, 0.72) * 0.55); save("Asfalto", a, jpg=True)


def ladrillo():
    n = 1024; fil, col = 16, 8; r = np.random.default_rng(31); y = np.arange(n) / n * fil; j = y.astype(int); out = np.zeros((n, n, 3)); g = np.clip(grano("rusty_metal_03", 18), 0.7, 1.35); wob = (noise(n, n, 1.4, 32, 20) - 0.5) * 0.06
    xx = np.arange(n)[None, :] / n * col + (j[:, None] % 2) * 0.5; i = xx.astype(int) % col; fx = xx % 1; fy = (y % 1)[:, None] * np.ones((1, n)); dx = np.minimum(fx, 1 - fx) * 2.0 + wob; dy = np.minimum(fy, 1 - fy) + wob; d = np.minimum(dx, dy)
    ton = r.random((fil, col))[j % fil][np.arange(n)[:, None], i]; base = np.array([124, 82, 68.]) * (0.66 + 0.5 * ton)[..., None] * g[..., None]; base[..., 0] *= 1 + 0.06 * ton; out = mix(base, (128, 120, 108), 1 - step(d, 0.05, 0.11))
    rev = step(noise(n, n, 2.3, 33, 1) * 0.75 + noise(n, n, 1.3, 34, 12) * 0.25, 0.545, 0.575); borde = np.clip(nd.gaussian_filter(rev, 5, mode="wrap") - rev, 0, 1); out *= (1 - 0.55 * borde)[..., None]                       # pedazos de revoque que quedan, con sombra
    p = ph("painted_plaster_wall"); q = (p * 0.3 + lum(p)[..., None] * 0.7) * 0.86; out = out * (1 - rev[..., None]) + q * rev[..., None]; out = mix(out, (60, 54, 48), step(noise(n, n, 1.9, 35, 2, ax=0.25, ay=4.0), 0.54, 0.84) * 0.5); save("Ladrillo", out, jpg=True)


def piedra(): a = losas(1024, 4, "#6A645C", "#211E1B", 71, 6.0, 0.14); a = mix(a, (30, 32, 30), step(noise(1024, 1024, 2.3, 72, 1), 0.55, 0.75) * 0.6); save("Piedra", a)


def pasto():
    n = 1024; r = np.random.default_rng(41); im = Image.new("RGB", (n, n), (40, 46, 22)); d = ImageDraw.Draw(im)
    for i in range(26000):
        t = i / 26000; x, y = r.random(2) * n; a = -1.57 + r.normal(0, 0.55); L = 14 + r.random() * 26; v = 52 + 92 * t * (0.55 + 0.45 * r.random()); seco = r.random() < 0.12; c = (int(v * 1.15), int(v * 0.98), int(v * 0.5)) if seco else (int(v * 0.72), int(v), int(v * 0.36))
        for ox in (0, n) if x < 40 else (0,):
            for oy in (0, n) if y < 50 else (0,): d.line([(x + ox, y + oy), (x + ox + math.cos(a) * L, y + oy + math.sin(a) * L)], fill=c, width=2)
    save("Pasto", np.asarray(im).astype(float), jpg=True)


def toldos():
    """4 rayas de color y 4 claras, como las de siempre: lona con pliegues, costuras y lluvia vieja."""
    h, w = 512, 1024; yy, xx = np.mgrid[0:h, 0:w]; tr = 0.94 + 0.06 * np.sin(xx * 2.1) * np.sin(yy * 2.1); pl = noise(h, w, 2.2, 21, 2, 60, ax=0.35, ay=5.0)
    for name, c in (("Rojo", "#B02A1C"), ("Azul", "#2B5484"), ("Verde", "#37693A"), ("Amarillo", "#D09828")):
        s = (xx // (w // 8)) % 2; a = np.where(s[..., None] == 0, rgb(c), rgb("#DDD4BE")); f = (xx % (w // 8)) / (w / 8.0); cost = np.exp(-(np.minimum(f, 1 - f) * 40) ** 2); a = a * (tr * (0.72 + 0.5 * pl))[..., None] * (1 - 0.30 * cost)[..., None]
        a = mix(a, (96, 84, 62), step(noise(h, w, 2.0, 22, 2, ax=0.3, ay=3.0), 0.55, 0.84) * 0.45); a = mix(a, (58, 54, 42), step(noise(h, w, 1.5, 23, 8), 0.70, 0.86) * 0.5); save("ToldoRayas" + name, a, jpg=True)


# ======================================================================== fachadas

def fachadas():
    """4 paredes x 4 ventanas. Mismo dibujo que siempre (celda de 3 m), a 512 px: la ventana ocupa 18 x 15 de 32."""
    C = 512; u = C / 32.0; A = np.zeros((4 * C, 4 * C, 3)); L = np.zeros_like(A); pl = ph("painted_plaster_wall", C * 2); co = ph("dirty_concrete", C * 2)
    for f in range(4):
        for k in range(4):
            p = pared(f, C, 400 + f * 7 + k, pl, co); v, a, e = ventana(k, C, u, 90 + f * 11 + k)
            som = nd.gaussian_filter(np.roll(a, (9, 7), (0, 1)), 7); p = p * (1 - 0.55 * som * (1 - a))[..., None]; y1 = int(21 * u)                                       # sombra del marco
            p[y1:y1 + 14, int(5.6 * u):int(25.4 * u)] = np.array((116, 112, 104.)) * (1 - np.linspace(0, 0.45, 14))[:, None, None]; cae = np.zeros((C, C))
            r = np.random.default_rng(f * 9 + k)
            for _ in range(9): x = int((6 + r.random() * 19) * u); lg = int((2 + r.random() * 7) * u); cae[y1 + 14:min(C, y1 + 14 + lg), x:x + 3 + r.integers(8)] += np.linspace(0.9, 0, lg)[:max(0, min(C - y1 - 14, lg)), None]      # lo que chorrea del alfeizar
            p = mix(p, (44, 40, 34), np.clip(nd.gaussian_filter(cae, (4, 3)), 0, 1) * 0.65); im = p * (1 - a[..., None]) + v * a[..., None]; im[-16:] = np.array((84, 80, 74.)) * (0.8 + 0.3 * noise(16, C, 1.5, f + 1))[..., None]; im[-20:-16] *= 0.55; im[:3] *= 0.8
            A[f * C:(f + 1) * C, k * C:(k + 1) * C] = im; L[f * C:(f + 1) * C, k * C:(k + 1) * C] = e
    save("Fachadas", A, jpg=True); save("Fachadas_Luz", np.maximum(L, 0), jpg=True, grain=0)


def pared(f, C, seed, pl, co):
    r = np.random.default_rng(seed); ox, oy = r.integers(0, C, 2); q = pl[oy:oy + C, ox:ox + C]; det = lum(q); det = np.clip(det / nd.gaussian_filter(det, 30), 0.75, 1.3); w = lum(co[oy:oy + C, ox:ox + C]); w = np.clip(w / nd.gaussian_filter(w, 40), 0.7, 1.35)
    if f in (0, 3):                                                                                             # azulejitos
        k = 32 if f == 0 else 24; s = C / k; yy, xx = np.mgrid[0:C, 0:C]; i, j = (xx / s).astype(int), (yy / s).astype(int); g = np.random.default_rng(f + 5).random((k + 1, k + 1))[j, i]; dx, dy = (xx / s) % 1, (yy / s) % 1; d = np.minimum(np.minimum(dx, 1 - dx), np.minimum(dy, 1 - dy)) * s
        b = rgb("#6E9482") if f == 0 else rgb("#AC9F7A"); a = b * (0.80 + 0.36 * g)[..., None] * (1 + 0.16 * (1 - dy))[..., None]; a = mix(a, rgb("#4C5C50") if f == 0 else rgb("#6E664E"), 1 - step(d, 0.7, 1.9)); falta = (np.random.default_rng(seed + 3).random((k + 1, k + 1)) < 0.014)[j, i]; a = np.where(falta[..., None], np.array((112, 106, 96.)) * w[..., None], a)
    elif f == 1: a = np.array((126, 118, 106.)) * w[..., None] ** 1.4; yy = np.arange(C)[:, None]; a *= (1 - 0.25 * np.exp(-((yy % 170) / 2.0) ** 2))[..., None]                       # encofrado
    else:                                                                                                       # pintura rosa que se cae
        a = rgb("#96665E") * det[..., None] ** 1.5; cae = step(noise(C, C, 2.1, seed + 1, 2) * 0.7 + noise(C, C, 1.2, seed + 2, 14) * 0.3, 0.57, 0.595); b = np.clip(nd.gaussian_filter(cae, 3) - cae, 0, 1); a = a * (1 - 0.5 * b)[..., None]; a = a * (1 - cae[..., None]) + np.array((158, 142, 124.)) * w[..., None] * cae[..., None]
    a = mix(a, (52, 48, 40), step(noise(C, C, 1.9, seed + 5, 2, ax=0.28, ay=4.0), 0.54, 0.86) * 0.52); return a * (0.86 + 0.24 * noise(C, C, 2.4, seed + 6))[..., None]


def ventana(tipo, C, u, seed):
    """Aluminio, vidrio y lo que hay detras. Devuelve color, mascara y luz propia."""
    x0, x1, y0, y1 = int(7 * u), int(25 * u), int(6 * u), int(21 * u); h, w = y1 - y0, x1 - x0; r = np.random.default_rng(seed); yy, xx = np.mgrid[0:h, 0:w]; t, s = yy / h, xx / w; luz = np.zeros((h, w, 3))
    if tipo == 0:
        v = np.ones((h, w, 3)) * (22, 26, 30); cort = step(0.30 - s + 0.03 * np.sin(t * 9), 0, 0.02); v = mix(v, (66, 60, 54), cort * (0.55 + 0.35 * np.sin(s * 90) ** 2))
    elif tipo == 1:
        v = np.stack([236 - 62 * t, 178 - 70 * t, 96 - 44 * t], -1); g = np.exp(-(((s - 0.72) / 0.28) ** 2 + ((t - 0.30) / 0.34) ** 2)); v = v * (0.50 + 0.75 * g)[..., None]; pant = (np.abs(s - 0.72) < 0.055 + 0.04 * (t - 0.34) / 0.12) & (t > 0.34) & (t < 0.48); v[pant] = (255, 226, 160); v[(np.abs(s - 0.72) < 0.008) & (t >= 0.48)] = (70, 42, 24)
        mue = (t > 0.66 + 0.02 * np.sin(s * 30)) & (s > 0.34) & (s < 0.62); v[mue] *= 0.35; cort = step(0.27 - s + 0.015 * np.sin(t * 7), 0, 0.012); v = mix(v, (150, 78, 42), cort * (0.7 + 0.3 * np.sin(s * 110))); cu = (np.abs(s - 0.50) < 0.055) & (np.abs(t - 0.30) < 0.10); v[cu] *= 0.45; luz = v.copy()
    elif tipo == 2:
        v = np.stack([50 - 20 * t, 80 - 34 * t, 122 - 50 * t], -1); g = np.exp(-(((s - 0.70) / 0.24) ** 2 + ((t - 0.66) / 0.30) ** 2)); v = v * (0.55 + 1.15 * g)[..., None]; tv = (s > 0.60) & (s < 0.83) & (t > 0.52) & (t < 0.76); v[tv] = (150, 196, 236); marco = (s > 0.585) & (s < 0.845) & (t > 0.50) & (t < 0.79) & ~tv; v[marco] = (18, 18, 22)
        cab = (((s - 0.27) / 0.055) ** 2 + ((t - 0.60) / 0.075) ** 2 < 1) | ((np.abs(s - 0.27) < 0.10) & (t > 0.70)); v[cab] = (12, 15, 22); luz = v.copy()
    else:
        fo = 0.5 + 0.5 * np.sin(s * 120 + np.sin(t * 5) * 0.6); v = np.stack([92 * (0.55 + 0.45 * fo), 42 * (0.55 + 0.45 * fo), 36 * (0.55 + 0.45 * fo)], -1); g = np.exp(-(((s - 0.18) / 0.20) ** 2 + ((t - 0.74) / 0.26) ** 2)); v += g[..., None] * (165, 40, 26); luz = v * 0.55; q = ((s - 0.18) / 0.018) ** 2 + ((t - 0.76) / 0.03) ** 2 < 1; v[q] = (255, 120, 90); luz[q] = (255, 110, 80)
    ref = np.clip(1 - np.abs((s * 1.2 + t * 0.9) - 0.62) * 7, 0, 1) * 0.16 + np.clip(1 - np.abs((s * 1.2 + t * 0.9) - 1.25) * 12, 0, 1) * 0.10; v = mix(v, (196, 176, 168), ref * (1.0 if tipo in (0, 3) else 0.45)); v *= (0.90 + 0.16 * noise(h, w, 2.0, seed, 2))[..., None]; v[:int(0.05 * h)] *= 0.5
    m = np.zeros((h, w)); e = int(0.62 * u)
    for a, b in ((0, e), (w - e, w), (int(w * 0.5) - e // 2, int(w * 0.5) + e // 2)): m[:, a:b] = 1
    for a, b in ((0, e), (h - e, h), (int(h * 0.30) - e // 2, int(h * 0.30) + e // 2)): m[a:b] = 1
    bis = light(nd.gaussian_filter(m, 1.3) * 3, 0.5); al = np.array((150, 148, 140.)) * bis[..., None] * (0.84 + 0.26 * noise(h, w, 1.5, seed + 1, 3))[..., None]; v = v * (1 - m[..., None]) + al * m[..., None]; luz *= (1 - m)[..., None]
    col, mk, lz = np.zeros((C, C, 3)), np.zeros((C, C)), np.zeros((C, C, 3)); col[y0:y1, x0:x1] = v; mk[y0:y1, x0:x1] = 1; lz[y0:y1, x0:x1] = luz; return col, mk, lz


# ======================================================================== los atlas de siempre, en grande

def usado(a, seed, k=1.0):
    """Lo impreso o pintado, usado: grano de foto, mugre en los bordes y el color un poco lavado. a: 0..255"""
    h, w = a.shape[:2]; r = np.random.default_rng(seed); g = np.clip(grano("painted_plaster_wall", 24, 2048), 0.8, 1.2); oy, ox = r.integers(0, 2048 - h), r.integers(0, 2048 - w); g = g[oy:oy + h, ox:ox + w]
    yy, xx = np.mgrid[0:h, 0:w]; d = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)) / (min(h, w) * 0.5); a = a * (1 - 0.06 * k) + lum(a)[..., None] * 0.06 * k
    a = a * g[..., None] ** (0.8 * k) * (1 - 0.34 * k * np.exp(-(d / 0.075) ** 2))[..., None] * (0.92 + 0.16 * noise(h, w, 2.3, seed + 1))[..., None]; return mix(a, (88, 74, 54), step(noise(h, w, 2.0, seed + 2, 2), 0.60, 0.85) * 0.34 * k)


def hojas():
    sys.path.insert(0, HER); import generar_objetos as G, generar_feria45 as F
    K, B = 4, 8; N = 64 * K; G.S = F.S = B; sz = lambda im: np.asarray(im.convert("RGB").resize((im.width * K // B, im.height * K // B), Image.LANCZOS)).astype(float)
    # FeriaObjetos
    out = np.zeros((256 * K, 512 * K, 3)) + 110
    for k, (nom, ((c, f, w, h), dib)) in enumerate(G.OBJETOS.items()):
        a = usado(sz(dib()), 500 + k * 13); y, x = int(f * 64) * K, int(c * 64) * K; out[y:y + a.shape[0], x:x + a.shape[1]] = a
    save("FeriaObjetos", out)
    # FeriaFiesta
    out = np.zeros((256 * K, 512 * K, 3)) + 110
    def put(nom, a): x, y, w, h = [v * K for v in F.FIESTA[nom]]; out[y:y + h, x:x + w] = a[:h, :w]
    for nom, pap, tin, kan, s in (("FarolRojo", "#C8402A", "#141010", "祭", 1), ("FarolBlanco", "#F0E6CC", "#C8281E", "祝", 2), ("FarolAmarillo", "#F0C050", "#6A2A1A", "夏", 3), ("FarolSake", "#B83020", "#F2EEE4", "酒", 4)): put(nom, farol(pap, tin, kan, s, N))
    for nom, fn, s in (("Precios", F.precios, 1504), ("PlacaArco", F.placa_arco, 1505), ("CabeceraOmen", lambda: F.cabecera("お面", "#F2EEE4", "#C8281E", "#6A4424"), 1506), ("CabeceraKeihin", lambda: F.cabecera("景品", "#C8281E", "#F2EEE4", "#6A1A14"), 1507), ("Enrejado", F.enrejado, 1508), ("Tablero", F.tablero, 1509), ("Telon", F.telon, 1510), ("Banderin", F.banderin, 1511)): put(nom, usado(sz(fn()), s))
    chico = lambda fn: captura(fn, N)
    put("Kohaku", pliegues(usado(chico(F.kohaku), 1501), 4)); put("TaikoPiel", usado(chico(F.taiko_piel), 1502)); put("TaikoCuerpo", usado(chico(F.taiko_cuerpo), 1503)); save("FeriaFiesta", out)


# ======================================================================== locales (lo que se ve por las vidrieras)

PRODUCTO = ["#B8281E", "#2F5A8A", "#D8A838", "#4A8A42", "#CC6428", "#DDD6C4", "#4FA294", "#7C3A7E", "#DFA8B4", "#2A2424"]


def producto(d, x0, y0, x1, y1, c, tipo, r):
    """Un producto dibujado en pixeles: caja, botella, lata, bolsa o vaso. Con volumen: el costado oscuro y un brillo."""
    c = rgb(c); w, h = x1 - x0, y1 - y0; clar = lambda k: tuple(int(v) for v in np.clip(c * k, 0, 255)); pap = (236, 230, 214) if c.mean() < 190 else (150, 40, 32); t2 = tuple(int(v) for v in rgb(PRODUCTO[r.integers(5)]))
    if tipo == 0:
        d.rectangle([x0, y0, x1, y1], fill=clar(1)); d.rectangle([x0, y0, x0 + w * 0.10, y1], fill=clar(1.22)); d.rectangle([x1 - w * 0.13, y0, x1, y1], fill=clar(0.70)); d.rectangle([x0, y1 - h * 0.05, x1, y1], fill=clar(0.6))
        d.rectangle([x0 + w * 0.16, y0 + h * 0.16, x1 - w * 0.2, y0 + h * 0.50], fill=pap); d.ellipse([x0 + w * 0.34, y0 + h * 0.21, x0 + w * 0.60, y0 + h * 0.21 + w * 0.26], fill=t2)
        for k in range(3): d.rectangle([x0 + w * 0.18, y0 + h * (0.60 + k * 0.10), x0 + w * (0.72 - 0.14 * k), y0 + h * (0.63 + k * 0.10)], fill=clar(1.5 if c.mean() < 150 else 0.55))
        return
    for px in range(int(x0), int(x1) + 1):                                             # cilindros: una columna a la vez
        t = (px - x0) / max(1.0, w); k = 0.52 + 0.62 * max(0.0, math.sin(math.pi * min(1.0, t * 0.92 + 0.04))) ** 0.8 + (0.35 if 0.22 < t < 0.30 else 0); col = clar(k); e = tuple(int(v * min(1.1, k)) for v in pap)
        if tipo == 1:
            b = abs(t - 0.5) * 2; cu = y0 + h * (0.14 if b < 0.34 else 0.14 + 0.24 * ((b - 0.34) / 0.66) ** 0.7)
            d.line([px, cu, px, y1], fill=col)
            if b < 0.38: d.line([px, y0, px, y0 + h * 0.13], fill=tuple(int(v * k) for v in t2))
            d.line([px, y0 + h * 0.50, px, y0 + h * 0.80], fill=e); d.line([px, y0 + h * 0.60, px, y0 + h * 0.68], fill=tuple(int(v * min(1, k)) for v in t2))
        elif tipo == 2: d.line([px, y0 + h * 0.18, px, y1], fill=col); d.line([px, y0 + h * 0.13, px, y0 + h * 0.19], fill=tuple(int(210 * min(1.1, k)) for _ in "abc")); d.line([px, y0 + h * 0.42, px, y0 + h * 0.74], fill=e)
        elif tipo == 3: o = h * 0.05 * math.sin(t * 9); d.line([px, y0 + h * 0.10 + o, px, y1], fill=clar(0.75 + 0.4 * abs(math.sin(t * 5 + 1)))); d.line([px, y0 + h * 0.10 + o, px, y0 + h * 0.18 + o], fill=clar(1.3)); d.line([px, y0 + h * 0.38, px, y0 + h * 0.66], fill=e) if 0.18 < t < 0.82 else None
        else:
            o = abs(t - 0.5) * 2; d.line([px, y0 + h * 0.22, px, y0 + h * 0.30], fill=(232, 228, 216))
            if o < 0.96: d.line([px, y0 + h * 0.30, px, y1 - max(0.0, (o - 0.78) / 0.18) * h * 0.66], fill=col)
            if o < 0.8: d.line([px, y0 + h * 0.48, px, y0 + h * 0.74], fill=e)
    if tipo in (1, 2): d.ellipse([x0 + w * 0.36, y0 + h * 0.55, x0 + w * 0.64, y0 + h * 0.55 + w * 0.28], fill=t2)


def interiores():
    """FeriaInteriores a 512 px por pared. Los estantes ya no son bloques de color: cada producto esta repetido de a tres, como en un estante de verdad."""
    sys.path.insert(0, HER); import generar_feria45 as F, generar_objetos as G
    K, B = 8, 16; F.S = G.S = B; sz = lambda im: np.asarray(im.convert("RGB").resize((im.width * K // B, im.height * K // B), Image.LANCZOS)).astype(float)
    def estante(d, x0, y0, x1, y1, seed, alto=6, ancho=(3, 6), pal=PRODUCTO):
        r = np.random.default_rng(seed); pal = pal if len(pal) < 8 else PRODUCTO
        for k in range(int((alto + 1.5) * B)): v = 92 + 92 * (k / ((alto + 1.5) * B)) ** 0.7; d.line([x0 * B, y1 * B - k, x1 * B, y1 * B - k], fill=(int(v), int(v * 1.0), int(v * 0.96)))      # el fondo del estante, oscuro arriba... y claro abajo
        x = x0 + 0.15
        while x < x1 - 1.2:
            w = r.uniform(ancho[0], ancho[1]) * 0.62; tipo = [0, 0, 1, 2, 3, 4][r.integers(6)]; h = alto * r.uniform(0.66, 0.98) * (0.72 if tipo == 2 else 1); c = pal[r.integers(len(pal))]
            for _ in range(int(r.integers(2, 5))):
                if x + w > x1 - 0.1: x = x1; break
                if r.random() < 0.94: producto(d, x * B, (y1 - h) * B, (x + w) * B, y1 * B - 1, c, tipo, np.random.default_rng(seed + tipo))
                x += w + 0.12
            x += 0.2
    F.productos = estante
    out = np.zeros((256 * K, 512 * K, 3)); al = np.ones((256 * K, 512 * K)); N = 64 * K
    dib = {"AlmacenFondo": F.almacen_fondo, "AlmacenCostado": F.almacen_costado, "AlmacenPiso": lambda: F.piso("#D0D2C8", "#AEB0A6"), "AlmacenTecho": lambda: F.techo("#E8ECE4", "#FFFFFF"), "TiendaFondo": F.tienda_fondo, "TiendaCostado": F.tienda_costado, "TiendaPiso": F.piso_madera, "TiendaTecho": lambda: F.techo("#C8B08A", "#FFE6B0", lampara=True),
           "RestauranteFondo": F.restaurante_fondo, "RestauranteCostado": F.restaurante_costado, "RestaurantePiso": lambda: F.piso("#4A4440", "#2A2622", 32), "RestauranteTecho": lambda: F.techo("#5A3A22", "#F0B060", lampara=True), "FarmaciaFondo": F.farmacia_fondo, "FarmaciaCostado": F.farmacia_costado, "Latas": F.latas, "Botones": F.botones, "FondoMaquina": F.fondo_maquina}
    for k, (nom, (x, y)) in enumerate(F.INTERIORES.items()):
        x, y = x * K, y * K
        if nom == "Reflejo":
            yy, xx = np.mgrid[0:N, 0:N] / float(N) * 64; q = np.zeros((N, N)) + 0.05
            for c0, w, kk in ((10, 6, 0.26), (24, 2, 0.18), (44, 10, 0.12)): q = np.maximum(q, 0.05 + kk * step(w + 2.5 - np.abs((xx + yy * 0.8) - c0 * 1.6), 0, 4))
            out[y:y + N, x:x + N] = 255; al[y:y + N, x:x + N] = q; continue
        a = sz(dib[nom]()); liso = nom in ("AlmacenTecho", "TiendaTecho", "RestauranteTecho", "FondoMaquina", "Botones", "Latas"); out[y:y + N, x:x + N] = usado(a, 1200 + k * 13, 0.25 if liso else 0.7)
    save("FeriaInteriores", out, al)


def maquina():
    """El frente iluminado de la tercera maquina (era un rectangulo blanco): vasos de fideos, con precio y boton."""
    n = 512; im = Image.new("RGB", (n, n), (226, 236, 238)); d = ImageDraw.Draw(im); f = fuente(44, 0, False); g = fuente(22, 0, False); d.rectangle([0, 0, n, 78], fill="#B8281E"); d.text((n / 2, 38), "あったか〜い", font=f, fill="#F6EEDC", anchor="mm"); r = np.random.default_rng(5)
    for j in range(2):
        y = 104 + j * 200; d.rectangle([14, y + 140, n - 14, y + 150], fill="#8A9296")
        for i in range(4):
            x = 26 + i * 118; producto(d, x, y, x + 100, y + 140, ["#CC6428", "#2F5A8A", "#4A8A42", "#D8A838", "#7C3A7E", "#B8281E", "#2A2424", "#DDD6C4"][j * 4 + i], 4 if j == 0 else 1, r); d.rectangle([x + 8, y + 154, x + 92, y + 182], fill="#16181A"); d.text((x + 36, y + 168), ["180", "200", "180", "220", "130", "120", "150", "110"][j * 4 + i], font=g, fill="#F2D838", anchor="mm"); d.ellipse([x + 68, y + 158, x + 88, y + 178], fill="#E04030")
    save("MaquinaLuz", usado(np.asarray(im).astype(float), 77, 0.25))


def captura(fn, N):
    """Estas funciones viejas dibujan en grande y achican solas: se les agarra el dibujo antes de que lo achiquen."""
    got = []; old = Image.Image.resize
    def resize(self, size, *a, **k):
        if not got: got.append(self.copy())
        return old(self, size, *a, **k)
    Image.Image.resize = resize
    try: fn()
    finally: Image.Image.resize = old
    return np.asarray(got[0].convert("RGB").resize((N, N), Image.LANCZOS)).astype(float)


def pliegues(a, k): x = np.linspace(0, 1, a.shape[1])[None, :]; return a * (0.84 + 0.20 * np.sin(x * np.pi * 2 * k * 2) + 0.06 * np.sin(x * np.pi * 2 * k * 5))[..., None]


def fuente(tam, i=0, serif=True):
    for p in (("/usr/share/fonts/opentype/noto/NotoSerifCJK-Black.ttc", "/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc", "C:/Windows/Fonts/msmincho.ttc") if serif else ("/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc", "C:/Windows/Fonts/YuGothB.ttc")):
        if os.path.exists(p): return ImageFont.truetype(p, int(tam), index=i)
    return ImageFont.load_default()


def farol(papel, tinta, kanji, seed, N):
    """Papel con costillas y fibra. El kanji dos veces y las bandas negras con filete, en el mismo lugar de siempre."""
    yy, xx = np.mgrid[0:N, 0:N] / float(N); fib = nd.gaussian_filter(np.random.default_rng(seed).random((N, N)), (0.7, 4)); fib = (fib - fib.mean()) / fib.std(); cos = ((yy * 64 - 11) / 4.0) % 1; a = rgb(papel) * (0.96 + 0.05 * fib)[..., None] * (1 - 0.30 * np.exp(-(np.minimum(cos, 1 - cos) / 0.11) ** 2) + 0.05 * np.sin(cos * np.pi))[..., None]
    ink = Image.new("L", (N, N), 0); d = ImageDraw.Draw(ink); f = fuente(N * 0.40)
    for cx in (0.25, 0.75): d.text((N * cx, N * 0.5), kanji, font=f, fill=255, anchor="mm")
    m = nd.gaussian_filter(np.asarray(ink) / 255.0, 0.9) * np.clip(0.93 + 0.10 * fib, 0, 1); a = mix(a, rgb(tinta), m); b = step(np.abs(yy - 0.5), 0.325, 0.332); a = mix(a, (22, 17, 16), b); fil = np.exp(-((np.abs(yy - 0.5) - 0.352) / 0.006) ** 2); a = mix(a, (176, 140, 54), fil)
    return a * (1.04 - 0.22 * ((yy - 0.5) / 0.34) ** 2 * (1 - b))[..., None] * (0.94 + 0.12 * noise(N, N, 2.2, seed + 3))[..., None]


# ======================================================================== plantas

def mata(N, seed, pal, forma="mata", flores=None, n=2600):
    """Una mata de hojas sueltas: primero las de adentro (oscuras), arriba las que agarran luz."""
    r = np.random.default_rng(seed); S = 2; im = Image.new("RGBA", (N * S, N * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); rx, ry, cy = {"mata": (0.40, 0.38, 0.52), "alta": (0.33, 0.43, 0.52), "baja": (0.45, 0.28, 0.64)}[forma]; P = [rgb(c) for c in pal]
    bul = [(0.5 + math.cos(a) * rx * 0.55 * q, cy + math.sin(a) * ry * 0.55 * q, 0.16 + 0.10 * s) for a, q, s in zip(r.random(16) * 6.28, np.sqrt(r.random(16)), r.random(16))] + [(0.5, cy, 0.20)]
    hs = []
    for i in range(n):
        bx, by, br = bul[r.integers(len(bul))]; a, q = r.random() * 6.28, r.random() ** 0.42; x, y = bx + math.cos(a) * br * q, by + math.sin(a) * br * q
        if x < 0.02 or x > 0.98 or y < 0.02 or y > 0.985: continue
        luz = -math.cos(a) * 0.25 * q - math.sin(a) * 0.55 * q + 0.42 + (cy - y) * 0.6; hs.append((q + r.random() * 0.35 - (y - cy) * 0.3, x, y, a, luz + (r.random() - 0.5) * 0.30))
    hs.sort()
    for z, x, y, a, l in hs:
        v = np.clip(l * (0.35 + 0.65 * min(1, z)), 0, 0.999) * (len(P) - 1); j = int(v); c = P[j] + (P[j + 1] - P[j]) * (v - j); L = N * S * (0.030 + 0.022 * r.random()); hoja(d, x * N * S, y * N * S, a + r.normal(0, 0.9), L, L * 0.52, tuple(int(k) for k in c))
    if flores:
        for _ in range(26):
            bx, by, br = bul[r.integers(len(bul))]; a, q = r.random() * 6.28, r.random() ** 0.5; x, y = (bx + math.cos(a) * br * q) * N * S, (by + math.sin(a) * br * q - 0.02) * N * S
            for k in range(5): t = k * 1.257 + a; R = N * S * 0.017; d.ellipse([x + math.cos(t) * R - R * 0.8, y + math.sin(t) * R - R * 0.8, x + math.cos(t) * R + R * 0.8, y + math.sin(t) * R + R * 0.8], fill=tuple(int(v) for v in rgb(flores[(k + _) % 3])) + (255,))
            d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=(244, 214, 120, 255))
    return recorte(im, N)


def hortensia(N, seed):
    """Hojas anchas abajo y cuatro pompones de florcitas de cuatro petalos."""
    r = np.random.default_rng(seed); S = 2; M = N * S; im = Image.new("RGBA", (M, M), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for k in range(64): t = k / 64; x, y = (0.10 + 0.80 * r.random()) * M, (0.96 - 0.52 * t + 0.06 * r.random()) * M; v = 40 + 70 * t * (0.6 + 0.4 * r.random()); hoja(d, x, y, r.random() * 6.28, M * (0.16 + 0.07 * r.random()), M * 0.10, (int(v * 0.62), int(v), int(v * 0.46)))
    pal = [("#3E56A8", "#7088D0", "#B4C0EC"), ("#6C3E9C", "#9A70C0", "#D0B6E6"), ("#B85A8C", "#D88AB0", "#F0C6DA")]
    for k, (bx, by, br) in enumerate(((0.30, 0.42, 0.17), (0.68, 0.34, 0.18), (0.50, 0.24, 0.15), (0.82, 0.56, 0.12), (0.16, 0.62, 0.11))):
        P = [rgb(c) for c in pal[(k + 1) % 3]]
        for _ in range(230):
            a, q = r.random() * 6.28, r.random() ** 0.5; x, y = (bx + math.cos(a) * br * q) * M, (by + math.sin(a) * br * q * 0.88) * M; l = np.clip(0.55 - math.sin(a) * 0.5 * q - math.cos(a) * 0.2 * q + (r.random() - 0.5) * 0.35, 0, 0.999) * 2; j = int(l); c = tuple(int(v) for v in P[j] + (P[j + 1] - P[j]) * (l - j)); R = M * 0.012; g = r.random() * 1.57
            for h in range(4): px, py = x + math.cos(g + h * 1.57) * R, y + math.sin(g + h * 1.57) * R; d.ellipse([px - R * 0.85, py - R * 0.85, px + R * 0.85, py + R * 0.85], fill=c)
            d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(236, 232, 190, 255))
    return recorte(im, N)


def recorte(im, N):
    a = np.asarray(im.resize((N, N), Image.LANCZOS)).astype(float); al = a[..., 3] / 255; col = a[..., :3]; m = al > 0.5                                      # el color se estira por debajo del borde: sin halo negro
    i = nd.distance_transform_edt(~m, return_distances=False, return_indices=True); col = col[i[0], i[1]]; return col, al


VER = ["#141C0E", "#243418", "#3A5226", "#567434", "#7C9A48", "#AABE66"]; OSC = ["#0E160C", "#1A2A14", "#2C4422", "#46622E", "#688644", "#8EA65C"]; CLA = ["#1E2C12", "#34501E", "#54782C", "#789C3C", "#A2BE54", "#CCDC80"]; GIN = ["#2C3210", "#4C5418", "#767C26", "#A29E36", "#CCC052", "#E8DC84"]


def plantas():
    sys.path.insert(0, HER); import generar_objetos as G, generar_feria45 as F
    K = 4; N = 64 * K; out = np.zeros((256 * K, 256 * K, 3)); al = np.zeros((256 * K, 256 * K))
    def put(nom, col, a=None): x, y, w, h = [v * K for v in F.PLANTAS[nom]]; out[y:y + h, x:x + w] = col[:h, :w]; al[y:y + h, x:x + w] = 1 if a is None else a[:h, :w]
    for nom, s, p, f, fl in (("Mata1", 21, VER, "mata", None), ("Mata2", 91, OSC, "mata", None), ("Mata3", 33, CLA, "mata", None), ("MataFlor", 45, VER, "mata", ["#B03A6A", "#D8609A", "#F2A8C8"]), ("Arbusto", 55, VER, "baja", None), ("MataGinkgo", 77, GIN, "mata", None), ("MataAlta", 81, OSC, "alta", None)): put(nom, *mata(N, s, p, f, fl))
    G.S = F.S = 8; red = F.reducir_rgba
    def grande(a4, w, h): im = Image.fromarray((np.clip(a4, 0, 1) * 255).astype("u1"), "RGBA"); grande.r = recorte(im, N); return np.zeros((h, w, 4), np.float32)
    F.reducir_rgba = grande
    for nom, fn in (("Helecho", lambda: F.helecho(64, 31)), ("HojasLargas", lambda: F.hojas_largas(64, 57))): fn(); c, a = grande.r; put(nom, c * (0.84 + 0.30 * noise(N, N, 1.6, 9, 4))[..., None], a)
    put("Hortensia", *hortensia(N, 41)); F.reducir_rgba = red; c = ph("dirty_concrete", 512); w = ph("dark_wooden_planks", 512); cl = np.clip(lum(c)[:256, :256] / lum(c).mean(), 0.6, 1.4)
    for nom, b, s in (("Corteza", "#4E3826", 71), ("CortezaClara", "#746654", 73)):
        g = noise(256, 128, 1.5, s, 3, ax=0.35, ay=2.2); q = rgb(b) * (0.35 + 1.25 * g)[..., None] * light(g * 7, 0.9)[..., None]; put(nom, mix(q, (64, 72, 44), step(noise(256, 128, 2.2, s + 1), 0.58, 0.8) * 0.5))
    for nom, b, s in (("Terracota", "#A05A38", 61), ("Esmalte", "#2C5480", 62), ("Cemento", "#948C80", 63)):
        q = rgb(b) * cl[:128, :128, None] * (1 - 0.35 * np.linspace(0, 1, 128) ** 2)[:, None, None]; q[:14] *= 1.16; q[14:19] *= 0.5; put(nom, mix(q, (170, 160, 140), step(noise(128, 128, 1.8, s, 3), 0.60, 0.8) * (0.1 if nom == "Esmalte" else 0.4)))
    d1, _ = worley(128, 128, 420, 72); put("Tierra", rgb("#3A2A1E") * (0.55 + 0.9 * (1 - step(d1, 0.1, 0.6)) * noise(128, 128, 0.6, 73))[..., None]); save("FeriaPlantas", out, al)


# ======================================================================== pixeles sueltos, sin escalones

def suave(a, k, filo=0.9):
    """Agranda un dibujo de pocos pixeles sin que queden escalones ni que se empaste: agranda de a 2, redondea y afila."""
    q = Image.fromarray(a.astype("u1")).quantize(28, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE); pal = np.array(q.getpalette()[:28 * 3], float).reshape(-1, 3); i = np.asarray(q); n, m = i.shape[0] * k, i.shape[1] * k
    num, den = np.zeros((n, m, 3)), np.zeros((n, m, 1))                                        # cada color por separado, y despues gana el que mas pesa
    for c in range(len(pal)):
        w = (i == c).astype(float)
        if not w.any(): continue
        w = nd.zoom(w, k, order=1, mode="grid-wrap", grid_mode=True); w = np.clip(nd.gaussian_filter(w, k * 0.42 * filo), 0, 1)[..., None] ** 9; num += w * pal[c]; den += w
    return num / np.maximum(den, 1e-12)


def pelo(n, seed, ang=1.2, k=1.0):
    r = np.random.default_rng(seed).random((n, n)); g = np.zeros((n, n)); yy, xx = np.mgrid[0:n, 0:n]; w = (noise(n, n, 2.4, seed + 1, 1) - 0.5) * 2.4
    acc = np.zeros((n, n))
    for t in range(-9, 10): acc += r[((yy + np.round(np.sin(ang + w) * t)).astype(int)) % n, ((xx + np.round(np.cos(ang + w) * t)).astype(int)) % n]
    acc = (acc - acc.mean()) / acc.std(); return 1 + 0.10 * k * acc


def suaves():
    v = lambda n: np.asarray(Image.open(os.path.join(VIEJAS, n + ".png")).convert("RGBA")).astype(float)
    g = v("Gato")[..., :3]; a = suave(g, 16, 1.0); save("Gato", a * pelo(1024, 3, 1.4, 0.8)[..., None])
    o = v("Objetos")[..., :3]; a = suave(o, 8, 0.8); p = np.ones((1024, 1024)); p[0:256, 0:512] = pelo(1024, 5)[0:256, 0:512]; p[512:768] = pelo(1024, 7)[512:768]; p[768:1024, 512:] = pelo(1024, 8)[768:1024, 512:]; save("Objetos", a * p[..., None] * (0.92 + 0.16 * noise(1024, 1024, 2.0, 9))[..., None])
    for n, c in (("Palabra_Marcador", (150, 26, 24)), ("Palabra_Tallada", (26, 12, 8))):
        q = v(n); m = Image.fromarray(q[..., 3].astype("u1")).resize((512, 512), Image.BICUBIC).filter(ImageFilter.GaussianBlur(7)); m = step(np.asarray(m) / 255.0 + (noise(512, 512, 1.4, 4, 10, ax=0.4, ay=1.6) - 0.5) * 0.34, 0.46, 0.54); save(n, np.array(c, float) * (0.75 + 0.5 * noise(512, 512, 1.0, 6, 12))[..., None], m)


def agua():
    """La pileta de los peces: el fondo celeste de la bandeja y las rayitas de luz que hace el agua (el borde entre celdas
    de un Worley, deformado). Se repite, para poder correrla despacio (WaterDrift)."""
    n = 1024; a = solid(n, n, rgb("#3F7F96")) * (0.86 + 0.28 * noise(n, n, 2.4, 301, 2))[..., None]
    dx, dy = [nd.gaussian_filter(noise(n, n, 2.2, q, 3) - 0.5, 14, mode="wrap") * 170 for q in (302, 303)]; yy, xx = np.mgrid[0:n, 0:n]; luz = np.zeros((n, n))
    for k, seed, w, f in ((110, 304, 0.17, 1.0), (330, 305, 0.15, 0.45)):
        d1, d2 = worley(n, n, k, seed); raya = np.clip(1 - (d2 - d1) / w, 0, 1) ** 2
        luz += f * nd.map_coordinates(raya, [(yy + dy) % n, (xx + dx) % n], order=1, mode="wrap")
    luz = nd.gaussian_filter(luz, 1.3, mode="wrap") * (0.35 + 0.9 * step(nd.gaussian_filter(noise(n, n, 1.8, 306, 3), 24, mode="wrap"), 0.42, 0.58))
    save("AguaPecera", mix(a, (196, 226, 224), np.clip(luz * 0.62, 0, 0.8)), jpg=True)


if __name__ == "__main__":
    que = sys.argv[5].split(",") if len(sys.argv) > 5 else ["superficies", "baldosas", "asfalto", "ladrillo", "piedra", "pasto", "toldos", "fachadas", "hojas", "interiores", "maquina", "plantas", "suaves", "agua"]
    for q in que: globals()[q]()
