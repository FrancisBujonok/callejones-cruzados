# Paso 88: la pasada del sento.
# - Sento_Pared (nueva: revoque crema con zocalo de madera y humedad), Sento_Piso, Sento_Azulejo y Sento_Madera a
#   512 (reemplazan las de texturas_sento.py).
# - Espejo_Vaho, Espejo_A_1..5 ("NO HAY NADIE EN EL AGUA") y Espejo_B_1..5 ("YA SALIO SE LLEVO TUS PANTUFLAS"):
#   lo que alguien escribe con el dedo en los espejos empañados.
# - Mural_Fuji_1..3: el mismo mural con alguien que se va caminando hacia la montaña (usa Mural_Fuji.png).
# - Locker_Adentro, Locker_Puerta, Pelo_Mojado, Chorreadura (el locker 14 que gotea) y Aviso_Sento.
# Uso: python texturas_sento_mejoras.py <carpeta Textures/Edificio>
import sys, os, random, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(88)
NP = np.random.default_rng(88)
LAT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
CJK = "/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc"


def font(path, size):
    return ImageFont.truetype(path, size)


def save(im, name):
    im.save(os.path.join(OUT, name + ".png")); print(name, im.size)


def tnoise(w, h, cells):
    g = NP.random((cells + 1, cells + 1))
    g[-1, :] = g[0, :]; g[:, -1] = g[:, 0]
    ty = np.arange(h) * cells / h; tx = np.arange(w) * cells / w
    iy = np.floor(ty).astype(int); fy = ty - iy; fy = fy * fy * (3 - 2 * fy)
    ix = np.floor(tx).astype(int); fx = tx - ix; fx = fx * fx * (3 - 2 * fx)
    a = g[iy][:, ix] * (1 - fx)[None, :] + g[iy][:, ix + 1] * fx[None, :]
    b = g[iy + 1][:, ix] * (1 - fx)[None, :] + g[iy + 1][:, ix + 1] * fx[None, :]
    return a * (1 - fy)[:, None] + b * fy[:, None]


def fbm(w, h, cells=4, octaves=5):
    out, amp, tot = np.zeros((h, w)), 1.0, 0.0
    for o in range(octaves):
        c = cells * 2 ** o
        if c > min(w, h): break
        out += amp * tnoise(w, h, c); tot += amp; amp *= 0.5
    return out / tot


def to_img(a):
    return Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))


def sign(name, size, bg, lines, border=(240, 240, 235)):
    im = Image.new("RGB", size, bg); d = ImageDraw.Draw(im)
    d.rectangle((2, 2, size[0] - 3, size[1] - 3), outline=border, width=3)
    for (txt, f, fill, y) in lines:
        d.text((size[0] // 2, y), txt, font=f, fill=fill, anchor="mm")
    a = np.asarray(im).astype(float) / 255
    a *= (0.78 + 0.25 * fbm(size[0], size[1], 4, 5))[..., None]
    rust = np.clip((fbm(size[0], size[1], 6, 5) - 0.68) * 5, 0, 1)
    a = a * (1 - rust[..., None] * 0.5) + np.array([0.4, 0.24, 0.12]) * rust[..., None] * 0.5
    save(to_img(a), name)



S = 512
yy, xx = np.mgrid[0:S, 0:S]
KR = lambda size: ImageFont.truetype(CJK, size, index=1)   # coreano
JP = lambda size: ImageFont.truetype(CJK, size, index=0)   # japones
TC = lambda size: ImageFont.truetype(CJK, size, index=3)   # chino tradicional


def blob(img, x, y, r, col, k, n):
    """Una mancha blanda que empalma por los 4 lados."""
    dx = np.minimum(np.abs(xx - x), S - np.abs(xx - x)); dy = np.minimum(np.abs(yy - y), S - np.abs(yy - y))
    m = np.minimum(np.clip(1.2 - np.sqrt(dx ** 2 + dy ** 2) / r - 0.6 * (n - 0.5), 0, 1), 1) * k
    return img * (1 - m[..., None]) + np.array(col) * m[..., None]


def scratches(img, n, y0, y1, col, a=0.4):
    for _ in range(n):
        x, y = R.randrange(S - 30), R.randrange(y0, y1); l = R.randrange(6, 28)
        img[y:y + 1, x:x + l] = img[y:y + 1, x:x + l] * (1 - a) + np.array(col) * a
    return img


def aged(im, w, h, lo=0.8, hi=0.25):
    return to_img(np.asarray(im.convert("RGB")).astype(float) / 255 * (lo + hi * fbm(w, h, 4, 5))[..., None])


def rgba(a):
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


N1 = fbm(S, S, 16, 4)

HAND = "/usr/share/fonts/truetype/google-fonts/ofl/comicrelief/ComicRelief-Bold.ttf"
if not os.path.exists(HAND): HAND = LAT

# ---- revoque crema con zocalo de madera (3 m por textura)
img = np.zeros((S, S, 3)) + np.array([0.82, 0.77, 0.64])
img *= (0.86 + 0.2 * fbm(S, S, 6, 6))[..., None]
for _ in range(5): img = blob(img, R.randrange(S), R.randrange(0, 200), R.randrange(36, 80), (0.52, 0.45, 0.3), 0.45, N1)       # humedad
mold = np.clip((fbm(S, S, 10, 4) - 0.58) * 6, 0, 1) * np.clip((150 - yy) / 150, 0, 1); img = img * (1 - mold[..., None] * 0.6) + np.array([0.2, 0.23, 0.17]) * mold[..., None] * 0.6
for _ in range(7):                                                             # rajaduras
    x, y = R.randrange(S), R.randrange(20, 260)
    for k in range(R.randrange(40, 120)): x = (x + R.choice((-1, 0, 1))) % S; img[min(S - 1, y + k), x] *= 0.55
top = int(S * (1 - 1.0 / 3.0))
wood = np.zeros((S, S, 3)) + np.array([0.42, 0.27, 0.15]); wood *= (0.72 + 0.5 * tnoise(S, S, 64) * 0.4 + 0.3 * fbm(S, S, 4, 5))[..., None]
wood[(xx % 51) < 2] *= 0.4
img[top:] = wood[top:]; img[top:top + 10] = np.array([0.34, 0.2, 0.11]) * (0.8 + 0.4 * N1[top:top + 10])[..., None]; img[top + 10:top + 13] *= 0.4
save(to_img(img), "Sento_Pared")


def tiles(base, size, grout, broken, blend):
    img = np.zeros((S, S, 3)) + np.array(base)
    img *= (0.9 + 0.16 * fbm(S, S, 8, 4))[..., None]
    c = (np.floor(xx / size) * 7 + np.floor(yy / size) * 13 + np.floor(xx / size) * np.floor(yy / size)) % 7
    img *= (0.94 + 0.018 * c)[..., None]
    for _ in range(broken):
        x, y = R.randrange(S // size) * size, R.randrange(S // size) * size; img[y + 1:y + size, x + 1:x + size] *= np.array([0.72, 0.7, 0.64])
    img[(xx % size < 2) | (yy % size < 2)] *= grout
    st = np.clip((fbm(S, S, 4, 6) - 0.52) * 3, 0, 1)
    return img * (1 - st[..., None] * blend) + np.array([0.5, 0.44, 0.32]) * st[..., None] * blend


save(to_img(tiles([0.86, 0.88, 0.86], 16, 0.6, 60, 0.35)), "Sento_Piso")          # 2 m por textura
img = tiles([0.6, 0.79, 0.85], 32, 0.6, 14, 0.25)
band = (yy >= 384) & (yy < 416); img[band] *= np.array([0.5, 0.62, 1.0])
for _ in range(22):
    x = R.randrange(S - 4); y = R.randrange(0, 300); l = R.randrange(60, 200); img[y:y + l, x:x + 3] *= np.array([0.86, 0.84, 0.78])
save(to_img(img), "Sento_Azulejo")
img = np.zeros((S, S, 3)) + np.array([0.58, 0.41, 0.25])                         # tablas de 12.5 cm (1 m por textura)
row = yy // 64
grain = np.sin((yy + 9 * fbm(S, S, 4, 4)) * 0.9 + row * 2.1) * 0.5 + 0.5
img *= (0.74 + 0.2 * grain * fbm(S, S, 8, 4) + 0.24 * fbm(S, S, 3, 6))[..., None]
img *= (0.88 + 0.06 * ((row * 5) % 4))[..., None]
img[(yy % 64) < 3] *= 0.38; img[((xx + row * 197) % 512) < 3] *= 0.45
for _ in range(9):                                                             # nudos
    x, y = R.randrange(12, S - 12), R.randrange(8) * 64 + 32; img[y - 5:y + 5, x - 8:x + 8] *= 0.6
save(to_img(img), "Sento_Madera")

# ---- los espejos empañados
MW, MH = 176, 160


def fog_base():
    f = 0.66 + 0.16 * fbm(MW, MH, 4, 5); a = np.stack([f * 0.94, f, f * 1.02], -1)
    for _ in range(12):                                                        # gotas que bajaron
        x = R.randrange(MW - 2); y = R.randrange(0, 90); l = R.randrange(20, 70); a[y:y + l, x:x + 2] *= 0.62
    return a


def mirror(name, text):
    a = fog_base()
    if text:
        longest = max(len(t) for t in text.split("\n"))
        size = 78 if longest < 4 else (48 if longest < 6 else 27)
        f = ImageFont.truetype(HAND, size); m = Image.new("L", (MW, MH), 0); q = ImageDraw.Draw(m)
        q.text((MW // 2 + R.randrange(-3, 4), MH // 2 - 6 + R.randrange(-5, 6)), text, font=f, fill=255, anchor="mm", stroke_width=2 if size > 40 else 1, stroke_fill=255, align="center", spacing=2)
        k = np.asarray(m.rotate(R.uniform(-5, 5), fillcolor=0)).astype(float) / 255
        cols = np.where(k.max(0) > 0.6)[0]
        for x in R.sample(list(cols), min(7, len(cols))):                          # cada letra chorrea
            y = np.where(k[:, x] > 0.6)[0].max(); l = R.randrange(14, 48); k[y:min(MH, y + l), x:x + 2] = 1
        a = a * (1 - k[..., None]) + np.array([0.1, 0.14, 0.17]) * k[..., None]
    a[:3] *= 0.6; a[-3:] *= 0.6; a[:, :3] *= 0.6; a[:, -3:] *= 0.6
    save(to_img(a), name)


mirror("Espejo_Vaho", "")
for k, t in enumerate(["NO", "HAY", "NADIE", "EN EL", "AGUA"]): mirror("Espejo_A_%d" % (k + 1), t)
for k, t in enumerate(["YA\nSALIÓ", "SE", "LLEVÓ", "TUS", "PANTUFLAS"]): mirror("Espejo_B_%d" % (k + 1), t)

# ---- el mural con alguien que se va (de cuerpo entero, de espaldas, sin luz propia en la pintura)
base = Image.open(os.path.join(OUT, "Mural_Fuji.png")).convert("RGB")
W, H = base.size
for k, (x, foot, h) in enumerate(((430, 296, 92), (560, 214, 34), (520, 104, 12))):
    im = base.copy(); K = 4; w4, h4 = int(h * 0.6) * K, int(h * 1.05) * K
    fig = Image.new("L", (w4, h4), 0); d = ImageDraw.Draw(fig); u = h * K / 100.0; c = w4 / 2
    d.ellipse((c - 8 * u, 2 * u, c + 8 * u, 21 * u), fill=255); d.rounded_rectangle((c - 14 * u, 20 * u, c + 14 * u, 62 * u), 6 * u, fill=255)
    d.line((c - 13 * u, 26 * u, c - 18 * u, 60 * u), fill=255, width=max(1, int(5 * u))); d.line((c + 13 * u, 26 * u, c + 18 * u, 60 * u), fill=255, width=max(1, int(5 * u)))
    d.line((c - 6 * u, 60 * u, c - 9 * u, 99 * u), fill=255, width=max(1, int(9 * u))); d.line((c + 6 * u, 60 * u, c + 7 * u, 97 * u), fill=255, width=max(1, int(9 * u)))
    fig = fig.resize((max(1, w4 // K), max(1, h4 // K)), Image.BOX)
    im.paste(Image.new("RGB", fig.size, (16, 18, 28)), (x - fig.width // 2, foot - fig.height), fig)
    save(im, "Mural_Fuji_%d" % (k + 1))

# ---- el locker 14: la cavidad, la puerta, el pelo y el agua
im = Image.new("RGB", (128, 88), (10, 11, 12)); d = ImageDraw.Draw(im)
d.polygon((0, 88, 14, 74, 114, 74, 128, 88), fill=(26, 28, 28))
for _ in range(60): x = R.randrange(30, 92); d.line((x, 40 + R.randrange(8), x + R.randrange(-6, 7), 86), fill=(6, 5, 7), width=1)
save(im, "Locker_Adentro")
im = Image.new("RGB", (128, 88), (150, 140, 120)); d = ImageDraw.Draw(im)
d.rectangle((3, 3, 124, 84), outline=(90, 84, 72), width=3); d.rectangle((48, 12, 80, 32), fill=(240, 235, 220)); d.text((64, 22), "14", font=font(LAT, 15), fill=(40, 30, 20), anchor="mm")
for q in range(3): d.line((44, 58 + q * 6, 84, 58 + q * 6), fill=(90, 84, 72), width=2)
save(aged(im, 128, 88, 0.72, 0.34), "Locker_Puerta")
im = Image.new("RGBA", (96, 192), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for _ in range(120):                                                           # pelo largo, mojado, en mechones
    x = R.gauss(48, 17); L = R.randrange(90, 188) - abs(x - 48) * 1.3; x2 = 48 + (x - 48) * 0.7 + R.uniform(-7, 7)
    if 2 < x < 94 and L > 20: d.line([(x, 0), ((x + x2) / 2 + R.uniform(-4, 4), L * 0.5), (x2, L)], fill=(R.randrange(8, 24), R.randrange(7, 18), R.randrange(10, 24), 255), width=R.choice((1, 2, 2)))
save(im, "Pelo_Mojado")
a = np.zeros((192, 96, 4)); a[..., :3] = (24, 28, 30)
for _ in range(9):
    x = R.randrange(20, 76); l = R.randrange(80, 190); w = R.randrange(2, 5); a[:l, x:x + w, 3] = np.maximum(a[:l, x:x + w, 3], np.linspace(200, 60, l)[:, None])
a[..., 3] *= 0.7 + 0.4 * fbm(96, 192, 6, 3)
save(rgba(a), "Chorreadura")

# ---- los avisos del baño
im = Image.new("RGB", (272, 304), (240, 234, 220)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 271, 303), outline=(30, 40, 90), width=5); d.text((136, 26), "入浴の心得", font=JP(26), fill=(30, 40, 90), anchor="mm"); d.text((136, 52), "AVISOS DEL BAÑO", font=font(LAT, 14), fill=(30, 40, 90), anchor="mm")
y = 86
for k, rule in enumerate([["Lávese antes de entrar."], ["No meta la toalla en el agua."], ["No se lave el pelo con", "los ojos cerrados."], ["Si el agua se mueve sola,", "espere a que termine."]]):
    d.text((16, y), str(k + 1) + ".", font=font(LAT, 14), fill=(170, 30, 30) if k > 1 else (40, 40, 50), anchor="lm")
    for line in rule: d.text((40, y), line, font=font(LAT, 13), fill=(40, 40, 50), anchor="lm"); y += 20
    y += 24
save(aged(im, 272, 304, 0.8, 0.24), "Aviso_Sento")
