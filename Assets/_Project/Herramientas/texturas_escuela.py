# Paso 78: texturas de la pileta de la escuela (la zona liminal: una pileta de colegio japones al
# aire libre, a la tarde, nublado, sin nadie). Mismo estilo que texturas_terminal.py.
# - Pileta_Azulejo (celeste con mugre), Pileta_Linea (azul oscuro, las lineas del fondo),
#   Agua_Pileta (verde oscuro con brillos), Cielo_Nublado (el domo), Escuela_Pared, Escuela_Ventana.
# - Carteles: Cartel_Pileta, Cartel_Varones, Cartel_Mujeres, Cartel_Ducha, Cartel_Salida,
#   Bloque_1..6 (los numeros de los bancos de largada), Corchera (rojo y blanco).
# Uso: python texturas_escuela.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(78)
NP = np.random.default_rng(78)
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


S = 256
yy, xx = np.mgrid[0:S, 0:S]

# ---- azulejo de la pileta: celeste, juntas grises, mugre verde abajo y manchas de cal
for name, base in (("Pileta_Azulejo", (0.55, 0.74, 0.78)), ("Pileta_Linea", (0.12, 0.2, 0.36))):
    img = np.zeros((S, S, 3)) + np.array(base)
    img *= (0.9 + 0.12 * fbm(S, S, 8, 4))[..., None]
    img[(xx % 32 < 2) | (yy % 32 < 2)] *= 0.62
    algae = np.clip((fbm(S, S, 4, 6) - 0.45) * 3, 0, 1)
    img = img * (1 - algae[..., None] * 0.55) + np.array([0.16, 0.24, 0.14]) * algae[..., None] * 0.55
    lime = np.clip((fbm(S, S, 6, 5) - 0.62) * 5, 0, 1)
    img = img * (1 - lime[..., None] * 0.4) + 0.85 * lime[..., None] * 0.4
    save(to_img(img), name)

# ---- agua: verde oscuro con brillos de olitas (empalma para que se pueda correr)
w = fbm(S, S, 4, 5)
ripple = np.abs(np.sin((w * 9 + fbm(S, S, 8, 3) * 3) * np.pi))
img = np.zeros((S, S, 3)) + np.array([0.05, 0.09, 0.085])
img *= (0.8 + 0.5 * w)[..., None]
hi = np.clip((ripple - 0.88) * 8, 0, 1) * np.clip((fbm(S, S, 4, 3) - 0.35) * 3, 0, 1)
img += np.array([0.35, 0.4, 0.38]) * hi[..., None]
save(to_img(img), "Agua_Pileta")

# ---- el cielo nublado (domo, 512x256): gris, nubes pesadas, mas claro hacia el horizonte
W, H = 512, 256
y2 = np.mgrid[0:H, 0:W][0] / H
c = fbm(W, H, 4, 6)
c2 = fbm(W, H, 8, 4)
sky = 0.22 + 0.25 * c + 0.1 * c2
sky += 0.12 * np.clip(1 - np.abs(y2 - 0.5) * 4, 0, 1)                # el horizonte (v = 0.5) mas claro
sky *= np.where(y2 > 0.55, 0.5, 1.0)                                # abajo del horizonte, oscuro
img = np.stack([sky * 0.95, sky * 0.96, sky * 1.02], -1)
save(to_img(img), "Cielo_Nublado")

# ---- pared de la escuela (3 m de alto): abajo verde oscuro, arriba crema descascarado
img = np.zeros((S, S, 3)) + np.array([0.76, 0.73, 0.62])
img *= (0.88 + 0.14 * fbm(S, S, 4, 5))[..., None]
low = yy > int(S * 0.62)
img[low] = np.array([0.22, 0.34, 0.27]) * (0.85 + 0.2 * fbm(S, S, 6, 4))[low][:, None]
img[(yy > int(S * 0.62) - 3) & (yy <= int(S * 0.62))] = [0.15, 0.22, 0.18]
peel = np.clip((fbm(S, S, 6, 6) - 0.6) * 6, 0, 1) * (~low)
img = img * (1 - peel[..., None] * 0.6) + np.array([0.5, 0.5, 0.48]) * peel[..., None] * 0.6
for _ in range(30):                                                 # chorreaduras
    x = R.randrange(S); y = R.randrange(0, S // 2); l = R.randrange(20, 90)
    img[y:y + l, x:x + 2] *= 0.82
save(to_img(img), "Escuela_Pared")

# ---- ventana de aula: marco de aluminio, vidrio oscuro con reflejo, un vidrio roto
im = Image.new("RGB", (128, 128), (150, 152, 150)); d = ImageDraw.Draw(im)
for x0 in (6, 66):
    for y0 in (6, 66):
        d.rectangle((x0, y0, x0 + 55, y0 + 55), fill=(28, 34, 38))
        d.line((x0 + 8, y0 + 50, x0 + 40, y0 + 6), fill=(60, 68, 72), width=3)   # reflejo
d.polygon([(70, 70), (110, 74), (92, 100), (120, 118), (70, 118)], fill=(8, 8, 10))   # el roto
a = np.asarray(im).astype(float) / 255
a *= (0.85 + 0.2 * fbm(128, 128, 4, 4))[..., None]
save(to_img(a), "Escuela_Ventana")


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


sign("Cartel_Pileta", (256, 160), (235, 232, 222), [
    ("プール", font(CJK, 40), (30, 70, 140), 36),
    ("PILETA", font(LAT, 26), (30, 70, 140), 76),
    ("飛び込み禁止", font(CJK, 22), (170, 30, 25), 112),
    ("PROHIBIDO TIRARSE · NO CORRER", font(LAT, 13), (170, 30, 25), 140)], border=(30, 70, 140))
sign("Cartel_Varones", (192, 96), (30, 70, 140), [("男子更衣室", font(CJK, 28), (240, 240, 235), 34), ("VARONES", font(LAT, 22), (240, 240, 235), 72)])
sign("Cartel_Mujeres", (192, 96), (160, 40, 40), [("女子更衣室", font(CJK, 28), (240, 240, 235), 34), ("MUJERES", font(LAT, 22), (240, 240, 235), 72)])
sign("Cartel_Ducha", (192, 64), (235, 232, 222), [("シャワー · DUCHA", font(CJK, 19), (30, 70, 140), 32)], border=(30, 70, 140))
sign("Cartel_Salida", (192, 80), (40, 120, 60), [("出口 SALIDA", font(CJK, 30), (240, 240, 235), 40)])
for n in range(1, 7):
    sign(f"Bloque_{n}", (96, 96), (235, 232, 222), [(str(n), font(LAT, 64), (25, 25, 30), 50)], border=(25, 25, 30))

# ---- la corchera: segmentos rojos y blancos (tile a lo largo)
im = Image.new("RGB", (128, 16), (230, 230, 225)); d = ImageDraw.Draw(im)
for x in range(0, 128, 32):
    d.rectangle((x, 0, x + 15, 15), fill=(190, 35, 30))
for x in range(0, 128, 8):
    d.line((x, 0, x, 15), fill=(120, 120, 118))
save(im, "Corchera")
