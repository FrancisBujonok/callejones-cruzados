# Paso 82: texturas del sentō (baño publico japones, de madrugada, vacio, con vapor).
# Mismo estilo que texturas_pcbang.py.
# - Sento_Piso (mosaiquito), Sento_Azulejo (pared celeste), Sento_Madera (vestuario).
# - Getabako (zapateras), Locker_Sento, Noren_Otoko (男 ゆ) y Noren_Onna (女 ゆ).
# - Mural_Fuji: una montaña nevada sobre el mar, pintada como los murales de los sentō (original).
# - Grifo_Sento (espejo, canillas y ducha), Cartel_Sento, Precios_Sento, Heladera_Leche.
# Uso: python texturas_sento.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(82)
NP = np.random.default_rng(82)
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






JP = lambda size: ImageFont.truetype(CJK, size, index=0)   # japones
S = 256
yy, xx = np.mgrid[0:S, 0:S]

def tiles(base, size, grout=0.62, var=0.08):
    img = np.zeros((S, S, 3)) + np.array(base)
    img *= (1 - var + 2 * var * fbm(S, S, 8, 3))[..., None]
    cell = (np.floor(xx / size) * 7 + np.floor(yy / size) * 13) % 5
    img *= (0.96 + 0.02 * cell)[..., None]
    img[(xx % size < 2) | (yy % size < 2)] *= grout
    stain = np.clip((fbm(S, S, 4, 5) - 0.6) * 3, 0, 1)
    img = img * (1 - stain[..., None] * 0.25) + np.array([0.55, 0.5, 0.4]) * stain[..., None] * 0.25
    return img

save(to_img(tiles([0.86, 0.87, 0.86], 16)), "Sento_Piso")                 # mosaiquito del piso
img = tiles([0.62, 0.78, 0.84], 32)                                        # azulejo celeste de la pared
img[(yy > 200) & (yy < 216)] = img[(yy > 200) & (yy < 216)] * np.array([0.55, 0.65, 1.0])
save(to_img(img), "Sento_Azulejo")
img = np.zeros((S, S, 3)) + np.array([0.55, 0.4, 0.25])                    # tablas de madera
img *= (0.8 + 0.3 * fbm(S, S, 3, 5))[..., None]
img *= (0.9 + 0.1 * np.sin(xx / 3.0 + fbm(S, S, 4, 3) * 8))[..., None]
img[(yy % 32) < 2] *= 0.5
save(to_img(img), "Sento_Madera")

# ---- el getabako (zapateras de madera con las llavecitas numeradas) y los lockers
def grid(name, cols, rows, base, plate, start, size=(256, 192)):
    W, H = size
    im = Image.new("RGB", size, base); d = ImageDraw.Draw(im)
    cw, ch = W / cols, H / rows
    n = start
    for r in range(rows):
        for c in range(cols):
            x0, y0 = int(c * cw) + 3, int(r * ch) + 3
            d.rectangle((x0, y0, int((c + 1) * cw) - 3, int((r + 1) * ch) - 3), outline=tuple(int(v * 0.6) for v in base), width=2)
            px, py = x0 + int(cw / 2) - 10, y0 + 6
            if name == "Getabako" and n == 44:                         # la 44: falta la llave
                d.rectangle((px, py, px + 20, py + 14), fill=(30, 22, 15))
            else:
                d.rectangle((px, py, px + 20, py + 14), fill=plate)
                d.text((px + 10, py + 7), str(n), font=font(LAT, 10), fill=(40, 30, 20), anchor="mm")
            n += 1
    a = np.asarray(im).astype(float) / 255
    a *= (0.8 + 0.25 * fbm(W, H, 4, 4))[..., None]
    save(to_img(a), name)
grid("Getabako", 8, 6, (120, 85, 50), (225, 205, 160), 1)
grid("Locker_Sento", 10, 4, (150, 140, 120), (240, 235, 220), 1, (320, 128))

# ---- las cortinas (noren): 男 azul y 女 roja, con ゆ
for name, col, ch in (("Noren_Otoko", (25, 40, 90), "男"), ("Noren_Onna", (150, 30, 40), "女")):
    im = Image.new("RGB", (192, 128), col); d = ImageDraw.Draw(im)
    d.line((96, 20, 96, 128), fill=tuple(int(v * 0.6) for v in col), width=3)   # el corte del medio
    d.text((48, 64), ch, font=JP(56), fill=(240, 238, 230), anchor="mm")
    d.text((144, 64), "ゆ", font=JP(56), fill=(240, 238, 230), anchor="mm")
    a = np.asarray(im).astype(float) / 255
    a *= (0.85 + 0.2 * fbm(192, 128, 4, 4))[..., None]
    save(to_img(a), name)

# ---- el mural: una montaña nevada sobre el mar, pintada a mano (como los de los sentō)
W, H = 1024, 320
y2, x2 = np.mgrid[0:H, 0:W]
sky = np.zeros((H, W, 3)) + np.array([0.45, 0.68, 0.9])
sky = sky * (0.75 + 0.35 * (y2 / H))[..., None]
cl = np.clip((fbm(W, H, 6, 5) - 0.55) * 4, 0, 1) * (y2 < H * 0.45)
img = sky * (1 - cl[..., None]) + 0.96 * cl[..., None]
peak_x, peak_y = W * 0.5, H * 0.12
slope = np.abs(x2 - peak_x) / (W * 0.42)
mount = y2 > peak_y + slope * H * 0.62 + (fbm(W, H, 8, 3) - 0.5) * 8
img[mount] = np.array([0.25, 0.38, 0.62]) * (0.9 + 0.15 * fbm(W, H, 8, 4))[mount][:, None]
snow = mount & (y2 < peak_y + H * 0.22 + (np.sin(x2 / 9.0) * 6))
img[snow] = np.array([0.95, 0.96, 0.98])
sea = y2 > H * 0.72
img[sea] = np.array([0.15, 0.4, 0.65]) * (0.85 + 0.25 * np.sin(x2 / 6.0 + y2 / 2.0))[sea][:, None]
im = to_img(img); d = ImageDraw.Draw(im)
for k in range(9):                                                         # pinos en la costa
    bx = 30 + k * 34 if k < 5 else W - 40 - (k - 5) * 38
    d.polygon([(bx, H * 0.74), (bx + 20, H * 0.55 - (k % 3) * 8), (bx + 40, H * 0.74)], fill=(30, 70, 45))
    d.line((bx + 20, H * 0.74, bx + 20, H * 0.8), fill=(70, 50, 30), width=4)
a = np.asarray(im).astype(float) / 255
a *= (0.85 + 0.2 * fbm(W, H, 4, 4))[..., None]
stain = np.clip((fbm(W, H, 4, 5) - 0.65) * 3, 0, 1)
a = a * (1 - stain[..., None] * 0.3) + np.array([0.6, 0.55, 0.4]) * stain[..., None] * 0.3
save(to_img(a), "Mural_Fuji")

# ---- el lugar para lavarse: espejo arriba, dos canillas (roja y azul) y la ducha
im = Image.new("RGB", (128, 192), (170, 205, 215)); d = ImageDraw.Draw(im)
d.rectangle((14, 10, 114, 100), fill=(120, 140, 150), outline=(220, 220, 220), width=3)   # espejo empañado
d.line((30, 90, 90, 20), fill=(150, 170, 180), width=6)
d.rectangle((10, 120, 118, 126), fill=(200, 200, 205))                     # el estante
for x, col in ((36, (200, 50, 40)), (92, (40, 80, 200))):
    d.ellipse((x - 10, 136, x + 10, 156), fill=(210, 210, 215), outline=(120, 120, 125))
    d.ellipse((x - 5, 141, x + 5, 151), fill=col)
d.line((64, 104, 64, 140), fill=(190, 190, 195), width=4)
d.ellipse((56, 100, 72, 112), fill=(200, 200, 205))
a = np.asarray(im).astype(float) / 255
a *= (0.85 + 0.2 * fbm(128, 192, 4, 4))[..., None]
save(to_img(a), "Grifo_Sento")

# ---- carteles
sign("Cartel_Sento", (256, 112), (235, 228, 210), [("銭湯", JP(40), (30, 40, 90), 38), ("SENTŌ · BAÑO PÚBLICO", font(LAT, 14), (30, 40, 90), 86)], border=(30, 40, 90))
sign("Precios_Sento", (192, 256), (240, 234, 220), [
    ("入浴料", JP(26), (30, 30, 30), 26), ("ENTRADA", font(LAT, 14), (30, 30, 30), 52),
    ("大人  520円", JP(18), (30, 30, 30), 92), ("中人  200円", JP(18), (30, 30, 30), 122),
    ("小人  100円", JP(18), (30, 30, 30), 152), ("営業 4:44 まで", JP(16), (170, 30, 30), 200),
    ("ABIERTO HASTA 4:44", font(LAT, 11), (170, 30, 30), 226)], border=(30, 30, 30))
im = Image.new("RGB", (128, 192), (30, 40, 50)); d = ImageDraw.Draw(im)                 # la heladera de leche
for r in range(3):
    d.rectangle((8, 20 + r * 56, 120, 22 + r * 56), fill=(200, 200, 205))
    for c in range(6):
        x = 14 + c * 18; y = 30 + r * 56
        col = [(245, 245, 240), (190, 140, 90), (240, 200, 210)][(r + c) % 3]
        d.rectangle((x, y, x + 12, y + 30), fill=col); d.rectangle((x + 2, y - 4, x + 10, y), fill=(220, 60, 50))
d.text((64, 10), "牛乳 · LECHE", font=JP(12), fill=(220, 230, 240), anchor="mm")
save(im, "Heladera_Leche")
