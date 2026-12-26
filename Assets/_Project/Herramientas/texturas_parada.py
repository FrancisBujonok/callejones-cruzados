# Paso 73: texturas de la calle nevada vista de cerca (la parada ahora es un lugar).
# Mismo estilo que texturas_lavanderia.py (256 px, mugre en capas, colores apagados).
# - Persiana_Nieve: la persiana de chapa de los locales cerrados de al lado, con oxido, pintadas
#   tachadas y la nieve juntada abajo.
# - Cartel_Huns / Cartel_Emiin: carteles de los locales vecinos, en cirilico mongol (almacen y
#   farmacia), apagados.
# - Colectivo_44: el cartel de la linea, de LEDs ambar: "44 ТӨВ" (al centro).
# - Puerta_Orc: la chapita de la puerta del bloque: "ОРЦ 3" (entrada 3).
# Uso: python texturas_parada.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1]
R = random.Random(73)
NP = np.random.default_rng(73)
LAT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
MONO = "/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf"
S = 256


def font(path, size):
    return ImageFont.truetype(path, size)


def save(im, name):
    im.save(os.path.join(OUT, name + ".png")); print(name, im.size)


def tnoise(size, cells):
    g = NP.random((cells, cells))
    t = np.arange(size) * cells / size
    i0 = np.floor(t).astype(int); f = t - i0; f = f * f * (3 - 2 * f)
    i1 = (i0 + 1) % cells; i0 = i0 % cells
    a = g[i0][:, i0] * (1 - f)[None, :] + g[i0][:, i1] * f[None, :]
    b = g[i1][:, i0] * (1 - f)[None, :] + g[i1][:, i1] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]


def fbm(size, cells=4, octaves=5):
    out, amp, tot = np.zeros((size, size)), 1.0, 0.0
    for o in range(octaves):
        c = cells * 2 ** o
        if c > size: break
        out += amp * tnoise(size, c); tot += amp; amp *= 0.5
    return out / tot


def to_img(a):
    return Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))


yy, xx = np.mgrid[0:S, 0:S]

# ---- persiana (ocupa toda la imagen: 3.6 m x 2.6 m en Unity)
img = np.zeros((S, S, 3)) + np.array([0.46, 0.47, 0.46])
slat = (yy % 10) / 10.0
img *= (0.78 + 0.3 * np.sin(slat * np.pi))[..., None]               # las tablillas
img[(yy % 10) == 0] *= 0.55
img *= (0.85 + 0.2 * fbm(S, 6, 5))[..., None]
rust = np.clip((fbm(S, 5, 6) - 0.55) * 4, 0, 1) * np.clip((yy - 60) / 196, 0, 1)
img = img * (1 - rust[..., None] * 0.7) + np.array([0.36, 0.20, 0.10]) * rust[..., None] * 0.7
for _ in range(40):                                                 # chorreaduras de oxido
    x = R.randrange(S); y = R.randrange(S // 2); l = R.randrange(30, 140)
    img[y:y + l, x:x + 1] = img[y:y + l, x:x + 1] * 0.75 + np.array([0.3, 0.17, 0.08]) * 0.25
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(3):                                                  # pintadas tachadas con gris
    x, y = R.randrange(10, 150), R.randrange(70, 170)
    col = R.choice([(40, 40, 46), (120, 30, 30), (30, 60, 110)])
    d.text((x, y), R.choice(["ЗАХ", "Б.Б", "44", "ХАЙР", "★"]), font=font(LAT, R.randrange(22, 34)), fill=col)
    d.rectangle((x - 4, y + 2, x + R.randrange(50, 90), y + 30), fill=(105, 106, 104))
d.text((30, 120), "ЗАРНА", font=font(LAT, 26), fill=(170, 40, 30))  # "se vende", lo unico sin tapar
d.rectangle((178, 196, 196, 210), fill=(60, 58, 54))                 # la cerradura
im = np.asarray(im).astype(float) / 255
snow = np.clip((yy - (215 + 18 * tnoise(S, 6))) / 10, 0, 1)          # la nieve juntada abajo
im = im * (1 - snow[..., None]) + np.array([0.82, 0.85, 0.9]) * snow[..., None]
save(to_img(im), "Persiana_Nieve")


def shop_sign(text, sub, bg, fg, name):
    im = Image.new("RGB", (256, 64), bg); d = ImageDraw.Draw(im)
    d.text((10, 4), text, font=font(LAT, 34), fill=fg)
    d.text((12, 44), sub, font=font(LAT, 13), fill=tuple(int(c * 0.8) for c in fg))
    d.rectangle((0, 0, 255, 63), outline=tuple(int(c * 0.6) for c in bg), width=3)
    a = np.asarray(im).astype(float) / 255
    a *= (0.75 + 0.3 * fbm(256, 4, 5)[:64])[..., None]               # sucio y apagado
    a[:8] = a[:8] * 0.4 + np.array([0.82, 0.85, 0.9]) * 0.6           # nieve arriba
    save(to_img(a), name)


shop_sign("ХҮНС  24", "ДЭЛГҮҮР", (150, 40, 34), (250, 235, 200), "Cartel_Huns")
shop_sign("ЭМИЙН САН", "+  АПТЕК", (30, 110, 70), (235, 250, 235), "Cartel_Emiin")

# ---- el cartel del colectivo: LEDs ambar sobre negro (128 x 32)
W, H = 256, 64
im = Image.new("L", (W, H), 0); d = ImageDraw.Draw(im)
d.text((8, 6), "44", font=font(MONO, 50), fill=255)
d.text((92, 12), "ТӨВ", font=font(LAT, 38), fill=255)
small = im.resize((W // 4, H // 4), Image.NEAREST)                  # la grilla de LEDs
dots = np.asarray(small).astype(float) / 255 > 0.4
out = np.zeros((H, W, 3))
for j in range(H // 4):
    for i in range(W // 4):
        c = np.array([1.0, 0.62, 0.12]) if dots[j, i] else np.array([0.08, 0.05, 0.02])
        out[j * 4 + 1:j * 4 + 3, i * 4 + 1:i * 4 + 3] = c
save(to_img(out), "Colectivo_44")

# ---- la chapita del bloque
im = Image.new("RGB", (128, 64), (30, 70, 130)); d = ImageDraw.Draw(im)
d.text((12, 8), "ОРЦ 3", font=font(LAT, 30), fill=(240, 240, 235))
d.text((14, 44), "№ 41-60", font=font(LAT, 12), fill=(200, 210, 225))
d.rectangle((0, 0, 127, 63), outline=(18, 44, 90), width=3)
save(im.filter(ImageFilter.GaussianBlur(0.4)), "Puerta_Orc")
