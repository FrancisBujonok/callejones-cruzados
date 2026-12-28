# Paso 80: texturas de la azotea (un techo de edificio de Taipei/Hong Kong, de noche, entre carteles
# de neon). Mismo estilo que texturas_karaoke.py.
# - Azotea_Piso, Azotea_Pared (azulejitos de fachada), Edificio_Noche y Edificio_Noche2 (fachadas con
#   ventanas prendidas, brillan), Cielo_Ciudad (domo con el resplandor naranja).
# - Neon_Masaje (按摩), Neon_Hotel (旅館), Neon_Fideos (牛肉麵), Neon_KTV, Neon_Empeno (當舖).
# - Cartel_Azotea (頂樓 AZOTEA) y Puerta_RF (la chapita de la puerta de abajo de la escalera).
# Uso: python texturas_azotea.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(80)
NP = np.random.default_rng(80)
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




TC = lambda size: ImageFont.truetype(CJK, size, index=3)   # chino tradicional (Taipei, Hong Kong)
S = 256
yy, xx = np.mgrid[0:S, 0:S]

# ---- piso de la azotea: cemento con parches de brea, manchas de agua y verdin en las juntas
img = np.zeros((S, S, 3)) + np.array([0.46, 0.45, 0.42])
img *= (0.82 + 0.25 * fbm(S, S, 6, 5))[..., None]
tar = np.clip((fbm(S, S, 3, 5) - 0.62) * 6, 0, 1)
img = img * (1 - tar[..., None] * 0.7) + np.array([0.08, 0.08, 0.09]) * tar[..., None] * 0.7
img[(xx % 128 < 2) | (yy % 128 < 2)] *= 0.6
moss = np.clip((fbm(S, S, 8, 4) - 0.55) * 4, 0, 1) * ((xx % 128 < 6) | (yy % 128 < 6))
img = img * (1 - moss[..., None] * 0.6) + np.array([0.2, 0.28, 0.14]) * moss[..., None] * 0.6
save(to_img(img), "Azotea_Piso")

# ---- pared: azulejitos de fachada (los de Taipei), blancos sucios con chorreaduras negras
img = np.zeros((S, S, 3)) + np.array([0.74, 0.72, 0.66])
img *= (0.85 + 0.2 * fbm(S, S, 8, 4))[..., None]
img[(xx % 16 < 1) | (yy % 8 < 1)] *= 0.7
for _ in range(40):
    x = R.randrange(S); l = R.randrange(40, 200)
    img[0:l, x:x + R.randrange(2, 6)] *= 0.72
img *= (0.75 + 0.3 * fbm(S, S, 3, 4))[..., None]
save(to_img(img), "Azotea_Pared")

# ---- fachadas de noche: grilla de ventanas (4 x 4 por textura), algunas prendidas, aires afuera
for name, seed, lit_p, warm in (("Edificio_Noche", 1, 0.35, True), ("Edificio_Noche2", 2, 0.25, False)):
    rr = random.Random(seed)
    im = Image.new("RGB", (S, S), (30, 30, 34)); d = ImageDraw.Draw(im)
    for fy in range(4):
        for fx in range(4):
            x0, y0 = fx * 64 + 10, fy * 64 + 14
            if rr.random() < lit_p:
                col = rr.choice([(240, 190, 110), (250, 210, 150), (200, 220, 255), (150, 230, 210)] if warm else [(190, 210, 255), (230, 230, 220), (240, 180, 120)])
                d.rectangle((x0, y0, x0 + 42, y0 + 30), fill=col)
                if rr.random() < 0.5:                                   # cortina a medias
                    d.rectangle((x0, y0, x0 + rr.randrange(10, 30), y0 + 30), fill=tuple(c // 2 for c in col))
            else:
                d.rectangle((x0, y0, x0 + 42, y0 + 30), fill=(14, 15, 20))
            d.rectangle((x0 - 2, y0 + 32, x0 + 44, y0 + 35), fill=(60, 60, 64))   # el balconcito
            if rr.random() < 0.45:                                       # aire acondicionado colgado
                d.rectangle((x0 + 30, y0 + 38, x0 + 48, y0 + 50), fill=(150, 150, 146))
            if rr.random() < 0.3:                                        # reja de hierro
                for k in range(x0, x0 + 44, 6): d.line((k, y0, k, y0 + 30), fill=(40, 40, 40))
    a = np.asarray(im).astype(float) / 255
    a *= (0.75 + 0.3 * fbm(S, S, 4, 4))[..., None]
    save(to_img(a), name)

# ---- el cielo de ciudad (domo 512x256): azul oscuro arriba, el resplandor naranja de la ciudad abajo
W, H = 512, 256
y2 = np.mgrid[0:H, 0:W][0] / H                                          # 0 arriba, 1 abajo
glow = np.clip((y2 - 0.25) / 0.25, 0, 1) ** 1.6
c = fbm(W, H, 4, 5)
img = np.stack([0.04 + 0.32 * glow, 0.04 + 0.17 * glow, 0.08 + 0.06 * glow], -1)
img *= (0.8 + 0.35 * c)[..., None]
img[y2 > 0.52] *= 0.35                                                  # abajo del horizonte
save(to_img(img), "Cielo_Ciudad")

# ---- carteles de neon verticales (brillan): texto en chino tradicional, uno por caracter
def neon(name, chars, col, size=(96, 320)):
    im = Image.new("RGB", size, (10, 8, 12)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((3, 3, size[0] - 4, size[1] - 4), 10, outline=col, width=4)
    n = len(chars); step = (size[1] - 30) / n
    for i, ch in enumerate(chars):
        d.text((size[0] // 2, int(18 + step * (i + 0.5))), ch, font=TC(int(min(64, step * 0.85))), fill=col, anchor="mm")
    save(im, name)

neon("Neon_Masaje", "按摩", (255, 90, 200))
neon("Neon_Hotel", "旅館", (90, 220, 255))
neon("Neon_Fideos", "牛肉麵", (255, 200, 60))
neon("Neon_KTV", "KTV", (120, 255, 140), (96, 256))
neon("Neon_Empeno", "當舖", (255, 70, 60))

sign("Cartel_Azotea", (192, 96), (40, 60, 50), [("頂樓", TC(34), (235, 235, 225), 34), ("AZOTEA", font(LAT, 20), (235, 235, 225), 74)])
sign("Puerta_RF", (128, 64), (200, 196, 186), [("RF", font(LAT, 30), (40, 40, 40), 24), ("頂樓", TC(16), (40, 40, 40), 50)], border=(40, 40, 40))
