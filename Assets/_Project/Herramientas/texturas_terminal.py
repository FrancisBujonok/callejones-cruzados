# Paso 77: texturas de la terminal (el otro lado del 44) y del reloj de la lavanderia.
# Mismo estilo que texturas_lavanderia.py y texturas_parada.py (mugre en capas, colores apagados).
# La terminal es un lugar comun: piso de granito, azulejo verde agua hasta la mitad, carteles en
# castellano y chino. Lo raro es que no hay nadie y todo sale a las 4:44.
# - Terminal_Piso, Terminal_Pared, Chapa_Acanalada (el techo del anden).
# - Darsena_1..8, Terminal_Cartel, Terminal_Salidas (el tablero), Boleteria_Cerrada.
# - Colectivo_Vacio: el cartel de LEDs del colectivo prendido, sin numero ("- - -").
# - Reloj_Cara, Reloj_Aguja, Reloj_Segundero: el reloj de la lavanderia, ahora con agujas que se mueven.
# Uso: python texturas_terminal.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1]
R = random.Random(77)
NP = np.random.default_rng(77)
LAT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
MONO = "/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf"
CJK = "/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc"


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


S = 256
yy, xx = np.mgrid[0:S, 0:S]

# ---- piso de granito (4 baldosas de 60 cm por textura, tile 1.2 m): gris con pintitas, chicles
img = np.zeros((S, S, 3)) + np.array([0.52, 0.52, 0.5])
img *= (0.9 + 0.15 * fbm(S, 8, 5))[..., None]
speck = NP.random((S, S))
img[speck > 0.93] *= 0.6
img[speck < 0.04] = img[speck < 0.04] * 0.5 + 0.45
joint = (xx % 128 < 2) | (yy % 128 < 2)
img[joint] *= 0.55
img *= (0.8 + 0.25 * fbm(S, 3, 4))[..., None]                     # gastado por donde se camina
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(9):                                                  # chicles pisados
    x, y = R.randrange(S), R.randrange(S); r = R.randrange(2, 5)
    d.ellipse((x - r, y - r, x + r, y + r), fill=(70, 70, 68))
save(im, "Terminal_Piso")

# ---- pared: azulejo verde agua hasta 1.5 m, pintura crema arriba (la textura mide 3 m de alto)
img = np.zeros((S, S, 3)) + np.array([0.80, 0.77, 0.66])
img *= (0.9 + 0.12 * fbm(S, 4, 5))[..., None]
low = yy > S // 2
tile = np.array([0.55, 0.70, 0.66])
img[low] = tile * (0.92 + 0.1 * fbm(S, 6, 4))[low][:, None]
img[low & ((xx % 16 < 1) | (yy % 16 < 1))] *= 0.6
img[(yy > S // 2 - 3) & (yy <= S // 2)] = [0.3, 0.42, 0.4]          # la guarda
for _ in range(25):                                                 # chorreaduras y manos
    x = R.randrange(S); y = R.randrange(S // 2, S - 20); l = R.randrange(10, 50)
    img[y:y + l, x:x + 2] *= 0.85
img *= (0.85 + 0.2 * fbm(S, 3, 3))[..., None]
save(to_img(img), "Terminal_Pared")

# ---- chapa acanalada (el techo del anden, visto de abajo)
img = np.zeros((S, S, 3)) + np.array([0.55, 0.56, 0.55])
img *= (0.75 + 0.3 * np.sin(xx / S * np.pi * 16) ** 2)[..., None]
rust = np.clip((fbm(S, 5, 6) - 0.6) * 4, 0, 1)
img = img * (1 - rust[..., None] * 0.6) + np.array([0.35, 0.22, 0.12]) * rust[..., None] * 0.6
img *= (0.8 + 0.2 * fbm(S, 4, 4))[..., None]
save(to_img(img), "Chapa_Acanalada")

# ---- carteles de darsena (azul, numero grande, castellano y chino)
for n in range(1, 9):
    im = Image.new("RGB", (128, 160), (24, 62, 120)); d = ImageDraw.Draw(im)
    d.rectangle((3, 3, 124, 156), outline=(230, 230, 225), width=3)
    d.text((64, 70), str(n), font=font(LAT, 92), fill=(245, 245, 240), anchor="mm")
    d.text((64, 128), "DÁRSENA", font=font(LAT, 15), fill=(230, 230, 225), anchor="mm")
    d.text((64, 145), f"{n}号站台", font=font(CJK, 13), fill=(210, 215, 225), anchor="mm")
    a = np.asarray(im).astype(float) / 255
    a *= (0.82 + 0.22 * fbm(160, 4, 4)[:, :128])[..., None]
    save(to_img(a), f"Darsena_{n}")

# ---- el cartel grande de la terminal (sobre la entrada del hall)
im = Image.new("RGB", (512, 96), (28, 30, 34)); d = ImageDraw.Draw(im)
d.text((16, 12), "TERMINAL DE ÓMNIBUS", font=font(LAT, 33), fill=(235, 232, 220))
d.text((18, 58), "客运总站  ·  BUS TERMINAL", font=font(CJK, 26), fill=(205, 60, 50))
a = np.asarray(im).astype(float) / 255
a *= (0.8 + 0.25 * fbm(512, 4, 5)[:96])[..., None]
save(to_img(a), "Terminal_Cartel")

# ---- el tablero de salidas: LEDs ambar sobre negro
W, H = 512, 256
im = Image.new("L", (W, H), 0); d = ImageDraw.Draw(im)
f1, f2 = font(MONO, 22), font(MONO, 19)
d.text((10, 6), "PRÓXIMAS SALIDAS", font=font(LAT, 24), fill=255)
d.text((330, 4), "出发", font=font(CJK, 26), fill=255)
rows = [("44", "TERMINAL ", "04:44", "4", "ARRIBÓ    "),
        ("7 ", "--------", "--:--", "-", "CANCELADO "),
        ("22", "--------", "--:--", "-", "CANCELADO "),
        ("19", "--------", "--:--", "-", "CANCELADO "),
        ("--", "--------", "04:44", "8", "EMBARCANDO")]
d.text((10, 44), "LÍNEA DESTINO   HORA  DÁR ESTADO", font=f2, fill=170)
for i, (l, dest, t, dar, st) in enumerate(rows):
    d.text((14, 74 + i * 34), f"{l}   {dest} {t}  {dar}  {st}", font=f1, fill=255)
small = im.resize((W // 2, H // 2), Image.BILINEAR)
dots = np.asarray(small).astype(float) / 255
out = np.zeros((H, W, 3))
for j in range(H // 2):
    for i in range(W // 2):
        v = dots[j, i]
        c = np.array([1.0, 0.62, 0.12]) * v if v > 0.35 else np.array([0.06, 0.04, 0.02])
        out[j * 2:j * 2 + 2, i * 2:i * 2 + 1] = c
save(to_img(out), "Terminal_Salidas")

# ---- boleteria cerrada: ventanilla con persiana baja
im = Image.new("RGB", (256, 192), (180, 176, 160)); d = ImageDraw.Draw(im)
d.rectangle((20, 40, 236, 150), fill=(120, 124, 126))
for y in range(42, 150, 6):
    d.line((20, y, 236, y), fill=(95, 98, 100), width=2)
d.rectangle((14, 150, 242, 170), fill=(90, 70, 50))                 # el mostrador
d.rectangle((60, 4, 196, 32), fill=(24, 62, 120))
d.text((128, 18), "BOLETERÍA  售票", font=font(CJK, 17), fill=(240, 240, 235), anchor="mm")
d.rectangle((80, 80, 176, 110), fill=(230, 225, 200))
d.text((128, 95), "CERRADO 休息", font=font(CJK, 15), fill=(160, 30, 25), anchor="mm")
a = np.asarray(im).astype(float) / 255
a *= (0.82 + 0.22 * fbm(256, 4, 5)[:192])[..., None]
save(to_img(a), "Boleteria_Cerrada")

# ---- el cartel del colectivo prendido: sin numero
W2, H2 = 256, 64
im = Image.new("L", (W2, H2), 0); d = ImageDraw.Draw(im)
for x0 in (40, 108, 176):
    d.rectangle((x0, 26, x0 + 40, 38), fill=255)                     # tres guiones
small = im.resize((W2 // 4, H2 // 4), Image.NEAREST)
dots = np.asarray(small).astype(float) / 255 > 0.4
out = np.zeros((H2, W2, 3))
for j in range(H2 // 4):
    for i in range(W2 // 4):
        c = np.array([1.0, 0.62, 0.12]) if dots[j, i] else np.array([0.08, 0.05, 0.02])
        out[j * 4 + 1:j * 4 + 3, i * 4 + 1:i * 4 + 3] = c
save(to_img(out), "Colectivo_Vacio")

# ---- el reloj de la lavanderia: la cara sin agujas y las agujas sueltas
S2 = 256
im = Image.new("RGB", (S2, S2), (30, 30, 30)); d = ImageDraw.Draw(im)
d.ellipse((6, 6, S2 - 6, S2 - 6), fill=(214, 208, 190), outline=(60, 58, 54), width=10)
c = S2 / 2
for k in range(60):
    a = np.radians(k * 6)
    r0 = 100 if k % 5 else 88
    d.line((c + np.sin(a) * r0, c - np.cos(a) * r0, c + np.sin(a) * 112, c - np.cos(a) * 112),
           fill=(40, 40, 40), width=6 if k % 5 == 0 else 2)
for h in range(1, 13):
    a = np.radians(h * 30)
    d.text((c + np.sin(a) * 70, c - np.cos(a) * 70), str(h), font=font(LAT, 22), fill=(40, 40, 40), anchor="mm")
a = np.asarray(im).astype(float) / 255
a *= (0.88 + 0.14 * fbm(S2, 4, 4))[..., None]
save(to_img(a), "Reloj_Cara")
save(Image.new("RGB", (16, 128), (22, 22, 22)), "Reloj_Aguja")
im = Image.new("RGB", (8, 128), (190, 30, 25)); save(im, "Reloj_Segundero")
