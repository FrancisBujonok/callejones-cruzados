# Paso 83: la pasada de texturas (mas detalle, mismo estilo) y el arreglo del piso de la nieve.
# Todas a 512 y todas empalman por los 4 lados (la vereda nevada vieja tenia costuras: se veia el
# borde de cada baldosa de textura cada 2 m; el script imprime la costura de cada una, que tiene que
# ser tan chica como la diferencia entre dos columnas vecinas).
# - Nieve, Vereda_Nieve (reemplazan las de texturas_lavanderia.py).
# - Pileta_Azulejo, Pileta_Linea, Agua_Pileta, Escuela_Pared (reemplazan las de texturas_escuela.py).
# - Deck_Pileta (el piso de alrededor de la pileta), Paredon, Cartel_Taiso, Cartel_Horario (nuevas).
# Uso: python texturas_mejoras.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(83)
NP = np.random.default_rng(83)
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


def specks(n, size=2, val=0.08):
    a = np.zeros((S, S))
    for _ in range(n):
        x, y = R.randrange(S), R.randrange(S)
        a[y:y + size, x:x + size] += R.uniform(-val, val)
    return a


def seam(name):
    a = np.asarray(Image.open(os.path.join(OUT, name + ".png")).convert("RGB")).astype(float)
    print("   costura", name, round(np.abs(a[:, 0] - a[:, -1]).mean(), 2), round(np.abs(a[0] - a[-1]).mean(), 2))


# ---------------------------------------------------------------- la nieve (el bug: la vereda tenia costuras)
# nieve de la calle: blanca azulada, pisada, con huellas viejas y granitos (empalma por los 4 lados)
img = np.zeros((S, S, 3)) + np.array([0.80, 0.83, 0.88])
img *= (0.90 + 0.12 * fbm(S, S, 4, 6))[..., None]
img += specks(1800, 2, 0.06)[..., None]
old = np.clip((fbm(S, S, 8, 4) - 0.6) * 4, 0, 1)
img *= (1 - 0.14 * old)[..., None]
for _ in range(14):                                                       # pisadas viejas, de a pares
    x, y = R.randrange(S), R.randrange(S)
    for k in range(4):
        px = (x + k * 9) % S; py = (y + k * 26 + (k % 2) * 6) % S
        img[py:py + 14, px:px + 6] *= 0.9
save(to_img(img), "Nieve")
seam("Nieve")
# vereda nevada: baldosas de 50 cm que asoman, con la nieve corrida hacia los bordes
img = np.zeros((S, S, 3)) + np.array([0.5, 0.5, 0.52])
img *= (0.88 + 0.14 * fbm(S, S, 8, 5))[..., None]
cell = (np.floor(xx / 128) * 3 + np.floor(yy / 128) * 5) % 4
img *= (0.95 + 0.03 * cell)[..., None]
img[(xx % 128 < 3) | (yy % 128 < 3)] *= 0.58
snow = np.clip((fbm(S, S, 4, 6) - 0.38) * 3, 0, 1)
edge = np.clip(1 - np.minimum(np.minimum(xx % 128, 127 - xx % 128), np.minimum(yy % 128, 127 - yy % 128)) / 14, 0, 1)
snow = np.clip(snow + edge * 0.35, 0, 1)                                  # en las juntas queda mas nieve
img = img * (1 - snow[..., None]) + np.array([0.81, 0.84, 0.89]) * snow[..., None]
img += specks(1200, 2, 0.05)[..., None]
wet = np.clip((fbm(S, S, 6, 4) - 0.62) * 4, 0, 1) * (1 - snow)
img *= (1 - 0.25 * wet)[..., None]                                        # baldosa mojada, mas oscura
save(to_img(img), "Vereda_Nieve")
seam("Vereda_Nieve")

# ---------------------------------------------------------------- la pileta
def pool_tiles(base, name):
    img = np.zeros((S, S, 3)) + np.array(base)
    img *= (0.9 + 0.12 * fbm(S, S, 8, 4))[..., None]
    cell = (np.floor(xx / 32) * 7 + np.floor(yy / 32) * 13) % 6
    img *= (0.95 + 0.018 * cell)[..., None]
    img[(xx % 32 < 2) | (yy % 32 < 2)] *= 0.6
    for _ in range(10):                                                    # azulejos rotos o que faltan
        cx, cy = R.randrange(16) * 32, R.randrange(16) * 32
        img[cy + 2:cy + 32, cx + 2:cx + 32] = img[cy + 2:cy + 32, cx + 2:cx + 32] * 0.55 + np.array([0.25, 0.25, 0.22]) * 0.45
    for _ in range(18):                                                    # rajaduras
        x, y = R.randrange(S), R.randrange(S)
        for k in range(R.randrange(20, 60)):
            x = (x + R.choice((-1, 0, 1))) % S; y = (y + 1) % S
            img[y, x] *= 0.5
    algae = np.clip((fbm(S, S, 4, 6) - 0.42) * 3, 0, 1) * np.clip(yy / S * 1.6, 0, 1)   # mas verdin abajo
    img = img * (1 - algae[..., None] * 0.6) + np.array([0.16, 0.25, 0.13]) * algae[..., None] * 0.6
    lime = np.clip((fbm(S, S, 6, 5) - 0.6) * 5, 0, 1)
    img = img * (1 - lime[..., None] * 0.35) + 0.88 * lime[..., None] * 0.35
    save(to_img(img), name)
pool_tiles([0.55, 0.74, 0.78], "Pileta_Azulejo")
pool_tiles([0.12, 0.2, 0.36], "Pileta_Linea")

# el agua: negra verdosa con brillos, y hojas secas flotando
w = fbm(S, S, 4, 5)
ripple = np.abs(np.sin((w * 9 + fbm(S, S, 8, 3) * 3) * np.pi))
img = np.zeros((S, S, 3)) + np.array([0.05, 0.09, 0.085])
img *= (0.8 + 0.5 * w)[..., None]
hi = np.clip((ripple - 0.88) * 8, 0, 1) * np.clip((fbm(S, S, 4, 3) - 0.35) * 3, 0, 1)
img += np.array([0.35, 0.4, 0.38]) * hi[..., None]
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(26):
    x, y = R.randrange(S), R.randrange(S); r = R.randrange(4, 9)
    col = R.choice([(70, 50, 25), (90, 65, 30), (55, 45, 25)])
    d.ellipse((x - r, y - r // 2, x + r, y + r // 2), fill=col)
save(im, "Agua_Pileta")

# el piso de alrededor: losas de cemento con juntas, manchas de agua, verdin y rejillas
img = np.zeros((S, S, 3)) + np.array([0.6, 0.6, 0.57])
img *= (0.85 + 0.2 * fbm(S, S, 6, 5))[..., None]
img[(xx % 256 < 3) | (yy % 256 < 3)] *= 0.5
wet = np.clip((fbm(S, S, 3, 5) - 0.55) * 3, 0, 1)
img *= (1 - 0.3 * wet)[..., None]
moss = np.clip((fbm(S, S, 8, 4) - 0.5) * 4, 0, 1) * ((xx % 256 < 10) | (yy % 256 < 10))
img = img * (1 - moss[..., None] * 0.55) + np.array([0.22, 0.3, 0.15]) * moss[..., None] * 0.55
img += specks(2500, 2, 0.05)[..., None]
save(to_img(img), "Deck_Pileta")

# el paredon: bloques de cemento con chorreaduras y verdin abajo
img = np.zeros((S, S, 3)) + np.array([0.62, 0.61, 0.58])
img *= (0.88 + 0.16 * fbm(S, S, 6, 5))[..., None]
row = (yy // 64) % 2
img[(yy % 64) < 3] *= 0.6
img[((xx + row * 64) % 128) < 3] *= 0.6
for _ in range(50):
    x = R.randrange(S); y = R.randrange(0, S // 3); l = R.randrange(60, 300)
    img[y:y + l, x:x + R.randrange(2, 5)] *= 0.8
base = np.clip((yy / S - 0.7) * 3.3, 0, 1) * (0.6 + 0.4 * fbm(S, S, 6, 4))
img = img * (1 - base[..., None] * 0.6) + np.array([0.2, 0.27, 0.15]) * base[..., None] * 0.6
save(to_img(img), "Paredon")

# la pared de la escuela con mas detalle: arriba crema descascarado, abajo verde, chorreaduras de oxido
img = np.zeros((S, S, 3)) + np.array([0.76, 0.73, 0.62])
img *= (0.88 + 0.14 * fbm(S, S, 4, 6))[..., None]
low = yy > int(S * 0.62)
img[low] = np.array([0.22, 0.34, 0.27]) * (0.85 + 0.2 * fbm(S, S, 6, 4))[low][:, None]
img[(yy > int(S * 0.62) - 5) & (yy <= int(S * 0.62))] = [0.15, 0.22, 0.18]
peel = np.clip((fbm(S, S, 6, 6) - 0.6) * 6, 0, 1) * (~low)
img = img * (1 - peel[..., None] * 0.6) + np.array([0.5, 0.5, 0.48]) * peel[..., None] * 0.6
for _ in range(45):
    x = R.randrange(S); y = R.randrange(0, S // 2); l = R.randrange(40, 200)
    img[y:y + l, x:x + 3] = img[y:y + l, x:x + 3] * 0.75 + np.array([0.45, 0.28, 0.12]) * 0.25
img += specks(2000, 2, 0.04)[..., None]
save(to_img(img), "Escuela_Pared")

# carteles nuevos de la pileta
sign("Cartel_Taiso", (192, 256), (235, 232, 222), [
    ("準備体操", font(CJK, 30), (30, 70, 140), 30), ("ANTES DE NADAR", font(LAT, 13), (30, 70, 140), 60),
    ("1  首・肩", font(CJK, 18), (40, 40, 40), 100), ("2  腕・背中", font(CJK, 18), (40, 40, 40), 130),
    ("3  足・膝", font(CJK, 18), (40, 40, 40), 160), ("4  深呼吸", font(CJK, 18), (40, 40, 40), 190),
    ("RESPIRAR HONDO", font(LAT, 13), (170, 30, 25), 228)], border=(30, 70, 140))
sign("Cartel_Horario", (256, 128), (235, 232, 222), [
    ("水泳の授業", font(CJK, 24), (30, 70, 140), 28), ("CLASE DE NATACIÓN", font(LAT, 11), (30, 70, 140), 54),
    ("3年2組  16:00", font(CJK, 18), (40, 40, 40), 84), ("中止 · SUSPENDIDA", font(CJK, 13), (170, 30, 25), 110)], border=(30, 70, 140))

# calcos del piso (con transparencia): charcos y hojas secas que el viento junto contra las paredes
a = np.clip((fbm(256, 256, 3, 4) - 0.25) * 4, 0, 1)
yy2, xx2 = np.mgrid[0:256, 0:256]
r = np.sqrt(((xx2 - 128) / 120.0) ** 2 + ((yy2 - 128) / 90.0) ** 2)
a = a * np.clip((1 - r) * 4, 0, 1)
col = np.zeros((256, 256, 3)) + np.array([0.24, 0.27, 0.3])
col += 0.25 * np.clip((fbm(256, 256, 6, 3) - 0.6) * 3, 0, 1)[..., None]     # el reflejo del cielo
rgba = np.dstack([np.clip(col, 0, 1), a * 0.85])
save(Image.fromarray((rgba * 255).astype(np.uint8), "RGBA"), "Charco_Piso")
im = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for _ in range(70):
    x, y = R.gauss(128, 55), R.gauss(128, 40); w = R.randrange(6, 13); h = w // 2
    col = R.choice([(96, 66, 30), (120, 84, 38), (78, 58, 30), (130, 104, 52)])
    d.ellipse((x - w, y - h, x + w, y + h), fill=col + (255,))
    d.line((x - w, y, x + w, y), fill=(50, 36, 18, 255), width=1)
save(im, "Hojas_Piso")

# el salvavidas colgado de una tabla (浮き輪), con el nombre de la escuela borroneado
im = Image.new("RGB", (128, 128), (110, 84, 52)); d = ImageDraw.Draw(im)
for yk in range(0, 128, 16): d.line((0, yk, 128, yk), fill=(90, 68, 42))
for k in range(8):
    d.pieslice((14, 14, 114, 114), k * 45, k * 45 + 45, fill=(205, 40, 30) if k % 2 == 0 else (230, 225, 215))
d.ellipse((40, 40, 88, 88), fill=(110, 84, 52))
d.line((14, 64, 40, 64), fill=(200, 195, 180), width=2); d.line((88, 64, 114, 64), fill=(200, 195, 180), width=2)
d.text((50, 116), "救命", font=font(CJK, 10), fill=(230, 225, 215))
img = np.asarray(im).astype(float) / 255 * (0.85 + 0.2 * fbm(128, 128, 4, 3))[..., None]
save(to_img(img), "Salvavidas")
