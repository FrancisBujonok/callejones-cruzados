# Paso 69: texturas de la lavanderia, con el estilo nuevo.
#
# Estilo nuevo (prueba): como los juegos de PS1/PS2 que imitan foto (Silent Hill 2, Puppet Combo).
# - Mas resolucion (256 px) pero filtradas en "punto": se siguen viendo los pixeles.
# - Mugre en capas: ruido fractal que se repite sin costura, chorreaduras desde arriba, sucio
#   abajo (donde se patea), juntas mas oscuras y un poco de sombra en los bordes de cada placa.
# - Colores apagados, nada saturado salvo los carteles.
#
# Tambien hace las calcomanias ("Calcos/") que usa Blender al hornear los modelos
# (Herramientas/modelos_horneados.py): el panel del lavarropas, la lata, el frente de la
# expendedora de jabon, el cartel de la parada.
#
# Uso: python texturas_lavanderia.py <carpeta Textures/Edificio>
# Letras: Noto Sans CJK y DejaVu (latino y cirilico).
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1]
CALCOS = os.path.join(OUT, "Calcos")
os.makedirs(CALCOS, exist_ok=True)
R = random.Random(69)
NP = np.random.default_rng(69)
CJK = "/usr/share/fonts/opentype/noto/NotoSansCJK-Black.ttc"
CJKR = "/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc"
LAT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
LATR = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
MONO = "/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf"


def font(path, size, index=0):
    try: return ImageFont.truetype(path, size, index=index)
    except Exception: return ImageFont.truetype(LAT, size)


def save(im, name, folder=OUT):
    im.save(os.path.join(folder, name + ".png")); print(name, im.size)


# ---------------------------------------------------------------- ruido que se repite sin costura

def tnoise(size, cells):
    """Ruido suave: una grilla de valores al azar, interpolada, que da la vuelta en los bordes."""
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


def streaks(size, count, length=(0.2, 0.7), strength=0.5):
    """Chorreaduras verticales (hacia abajo, y = 0 arriba en la imagen)."""
    m = np.zeros((size, size))
    for _ in range(count):
        x = R.randrange(size); y = R.randrange(size); l = int(size * R.uniform(*length))
        w = R.choice((1, 1, 2, 3)); s = R.uniform(0.3, 1.0) * strength
        for k in range(l):
            fade = 1 - k / l
            for dx in range(w):
                m[(y + k) % size, (x + dx + (k // 40)) % size] += s * fade
    return np.clip(m, 0, 1)


def to_img(a):
    return Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))


def specks(size, count, dark=True):
    m = np.zeros((size, size))
    for _ in range(count):
        m[R.randrange(size), R.randrange(size)] = R.uniform(0.3, 1)
    return m


# ---------------------------------------------------------------- 1) piso: ceramica beige de 30 cm
# 256 px = 1.2 m = 4 x 4 baldosas de 64 px. Junta de 2 px, cada baldosa con su tono, puntitos de la
# ceramica, un poco mas oscura en los bordes (la junta se come la luz), mugre grande y raspones.
S = 256
base = np.array([0.74, 0.69, 0.58])
img = np.zeros((S, S, 3))
tone = NP.normal(0, 0.035, (4, 4))
for i in range(4):
    for j in range(4):
        tile = base * (1 + tone[i, j]) + NP.normal(0, 0.01, 3)
        img[j * 64:(j + 1) * 64, i * 64:(i + 1) * 64] = tile
yy, xx = np.mgrid[0:S, 0:S]
edge = np.minimum(np.minimum(xx % 64, 63 - xx % 64), np.minimum(yy % 64, 63 - yy % 64))
img *= (0.86 + 0.14 * np.clip(edge / 6.0, 0, 1))[..., None]
grout = (edge < 1)
img[grout] = [0.36, 0.33, 0.28]
img *= (0.93 + 0.12 * tnoise(S, 64))[..., None]                 # grano de la ceramica
dirt = fbm(S, 4, 5)
img = img * (1 - 0.35 * np.clip((dirt - 0.45) * 2.2, 0, 1))[..., None] + np.array([0.20, 0.17, 0.12]) * 0.35 * np.clip((dirt - 0.45) * 2.2, 0, 1)[..., None]
img *= (1 - 0.5 * specks(S, 260))[..., None]
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(14):                                              # raspones de goma (zapatillas)
    x, y = R.randrange(S), R.randrange(S); a = R.uniform(0, 6.28); l = R.randint(4, 12)
    d.line((x, y, x + l * np.cos(a), y + l * np.sin(a)), fill=(118, 108, 92), width=1)
save(im, "Lav_Piso")

# ---------------------------------------------------------------- 2) pared: revoque pintado crema
# 256 px = 3 m de alto (la textura cubre la pared entera de arriba a abajo, v = altura/3).
# Abajo un zocalo gris de 12 cm con golpes; arriba de el, la mugre de las patadas y los carritos;
# desde el techo, manchas amarillas y chorreaduras.
img = np.zeros((S, S, 3)) + np.array([0.80, 0.77, 0.67])
img *= (0.95 + 0.08 * fbm(S, 8, 5))[..., None]                   # el revoque no es parejo
img *= (0.96 + 0.05 * tnoise(S, 128))[..., None]
v = (np.arange(S) / S)[:, None]                                  # 0 = techo (arriba de la imagen)
top = np.clip(1 - v / 0.25, 0, 1) * (0.5 + 0.5 * fbm(S, 4, 4))
img = img * (1 - 0.25 * top[..., None]) + np.array([0.55, 0.47, 0.30]) * 0.25 * top[..., None]
st = streaks(S, 26, (0.2, 0.8), 0.35)
img = img * (1 - 0.35 * st[..., None]) + np.array([0.42, 0.37, 0.27]) * 0.35 * st[..., None]
low = np.clip((v - 0.70) / 0.26, 0, 1) * (0.4 + 0.6 * fbm(S, 8, 4))
img = img * (1 - 0.30 * low[..., None]) + np.array([0.30, 0.27, 0.22]) * 0.30 * low[..., None]
z0 = int(S * (1 - 0.12 / 3))                                     # zocalo
img[z0:] = np.array([0.40, 0.40, 0.38]) * (0.9 + 0.15 * tnoise(S, 32)[z0:])[..., None]
img[z0:z0 + 1] = [0.25, 0.25, 0.24]
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(10):                                              # golpes en el zocalo
    x = R.randrange(S); d.line((x, z0 + 2, x + R.randint(2, 8), z0 + R.randint(3, 9)), fill=(150, 150, 145))
save(im, "Lav_Pared")

# ---------------------------------------------------------------- 3) techo: placas de 60 cm
# 256 px = 1.2 m = 2 x 2 placas, perfil de aluminio en T, la placa con agujeritos y fisuras,
# alguna mancha de agua (aureola marron).
img = np.zeros((S, S, 3)) + np.array([0.80, 0.79, 0.74])
img *= (0.94 + 0.08 * fbm(S, 8, 5))[..., None]
fis = np.zeros((S, S))
for _ in range(900):                                             # fisuras: gusanitos oscuros
    x, y = R.randrange(S), R.randrange(S)
    for k in range(R.randint(2, 5)):
        fis[y % S, x % S] = 1; x += R.choice((-1, 0, 1)); y += R.choice((-1, 0, 1))
img *= (1 - 0.28 * fis)[..., None]
for _ in range(2):                                               # manchas de agua
    cx, cy, r = R.randrange(S), R.randrange(S), R.randint(18, 40)
    dx = np.minimum(abs(xx - cx), S - abs(xx - cx)); dy = np.minimum(abs(yy - cy), S - abs(yy - cy))
    dist = np.sqrt(dx ** 2 + dy ** 2) / r
    ring = np.clip(1 - abs(dist - 0.9) * 6, 0, 1) * 0.5 + np.clip(1 - dist, 0, 1) * 0.18
    img = img * (1 - ring[..., None]) + np.array([0.55, 0.42, 0.25]) * ring[..., None]
grid = (xx % 128 < 3) | (yy % 128 < 3)
img[grid] = [0.70, 0.70, 0.68]
img[(xx % 128 == 2) | (yy % 128 == 2)] = [0.48, 0.48, 0.46]
img *= (0.88 + 0.12 * np.clip(np.minimum(np.minimum(xx % 128, 127 - xx % 128), np.minimum(yy % 128, 127 - yy % 128)) / 10, 0, 1))[..., None]
save(to_img(img), "Lav_Techo")

# ---------------------------------------------------------------- 4) nieve y vereda nevada
img = np.zeros((S, S, 3)) + np.array([0.80, 0.83, 0.88])
img *= (0.90 + 0.12 * fbm(S, 4, 6))[..., None]
img += 0.06 * specks(S, 500)[..., None]
img *= (1 - 0.15 * np.clip((fbm(S, 8, 3) - 0.6) * 4, 0, 1))[..., None]   # pisadas viejas, grises
save(to_img(img), "Nieve")
img = np.zeros((S, S, 3)) + np.array([0.52, 0.52, 0.53])        # vereda: baldosas de 50 cm asomando
img *= (0.9 + 0.12 * fbm(S, 8, 5))[..., None]
img[(xx % 64 < 2) | (yy % 64 < 2)] *= 0.6
snow = np.clip((fbm(S, 4, 6) - 0.35) * 3, 0, 1)
img = img * (1 - snow[..., None]) + np.array([0.80, 0.83, 0.88]) * snow[..., None]
save(to_img(img), "Vereda_Nieve")

# ---------------------------------------------------------------- 5) bloque de paneles (afuera)
# Como los bloques de Ulan Bator o de Harbin: paneles de hormigon gris con juntas oscuras, una
# ventana por panel, manchas de humedad bajo cada ventana. 256 px = 4 ventanas x 4 pisos (12 m).
img = np.zeros((S, S, 3)) + np.array([0.55, 0.54, 0.50])
img *= (0.88 + 0.16 * fbm(S, 8, 5))[..., None]
img[(xx % 64 < 2) | (yy % 64 < 2)] *= 0.55
for i in range(4):
    for j in range(4):
        x0, y0 = i * 64 + 18, j * 64 + 16
        img[y0:y0 + 30, x0:x0 + 28] = [0.10, 0.11, 0.13]          # vidrio oscuro
        img[y0:y0 + 30, x0 + 13:x0 + 15] = [0.42, 0.40, 0.36]     # marco del medio
        img[y0 + 30:y0 + 32, x0 - 2:x0 + 30] = [0.66, 0.65, 0.62]  # alfeizar
        if R.random() < 0.4:                                      # cortina
            img[y0:y0 + 30, x0:x0 + 12] = np.array([0.35, 0.28, 0.22]) * R.uniform(0.6, 1.1)
        stain = np.zeros((S, S)); stain[y0 + 32:y0 + 60, x0 + 2:x0 + 26] = 1
        stain *= np.clip(1 - (yy - (y0 + 32)) / 28, 0, 1) * (0.5 + 0.5 * tnoise(S, 64))
        img *= (1 - 0.3 * stain)[..., None]
save(to_img(img), "Bloque_Panel")

# ---------------------------------------------------------------- 6) carteles de la lavanderia


def plate(name, lines, bg, fg, size=(128, 64)):
    im = Image.new("RGB", size, bg); d = ImageDraw.Draw(im)
    h = size[1] // len(lines)
    for k, (txt, fnt, fs) in enumerate(lines):
        f = font(fnt, fs); w = d.textlength(txt, font=f)
        d.text(((size[0] - w) / 2, k * h + (h - fs) / 2 - 2), txt, font=f, fill=fg)
    d.rectangle((0, 0, size[0] - 1, size[1] - 1), outline=tuple(int(c * 0.7) for c in bg), width=2)
    for _ in range(6):                                            # tornillos y mugre
        pass
    d.ellipse((3, 3, 7, 7), fill=(90, 90, 90)); d.ellipse((size[0] - 8, 3, size[0] - 4, 7), fill=(90, 90, 90))
    return im.filter(ImageFilter.GaussianBlur(0.4))

save(plate("", [("従業員専用", CJK, 22), ("STAFF ONLY", LAT, 14)], (200, 196, 186), (40, 40, 40)), "Puerta_Personal")
save(plate("", [("お手洗い", CJK, 22), ("WC", LAT, 16)], (196, 206, 214), (30, 50, 90)), "Puerta_Bano")

# cartel de adentro, sobre los lavarropas
im = Image.new("RGB", (256, 64), (24, 70, 140)); d = ImageDraw.Draw(im)
d.text((10, 6), "コインランドリー", font=font(CJK, 30), fill=(250, 250, 245))
d.text((10, 42), "COIN LAUNDRY  24H", font=font(LAT, 14), fill=(250, 220, 80))
d.rectangle((0, 0, 255, 63), outline=(14, 40, 90), width=3)
save(im, "Lav_Cartel")

# reglas y avisos pegados con cinta
im = Image.new("RGB", (128, 160), (236, 232, 216)); d = ImageDraw.Draw(im)
d.text((8, 4), "ご利用案内", font=font(CJK, 18), fill=(20, 20, 20))
rows = [("洗濯機", "¥300"), ("乾燥機 10分", "¥100"), ("洗剤", "¥50")]
for k, (a, b) in enumerate(rows):
    d.text((8, 34 + k * 22), a, font=font(CJKR, 14), fill=(30, 30, 30))
    d.text((88, 34 + k * 22), b, font=font(LAT, 13), fill=(160, 20, 20))
d.line((8, 104, 120, 104), fill=(120, 120, 120))
d.text((8, 110), "忘れ物は", font=font(CJKR, 12), fill=(30, 30, 30))
d.text((8, 126), "お早めに", font=font(CJKR, 12), fill=(30, 30, 30))
d.text((8, 142), "AM 0:00-6:00 無人", font=font(CJKR, 10), fill=(120, 20, 20))
d.rectangle((48, -4, 80, 6), fill=(220, 210, 160))               # la cinta
save(im.rotate(1.5, fillcolor=(236, 232, 216)), "Lav_Avisos")

# el papelito de "se busca": una media que se perdio
im = Image.new("RGB", (96, 96), (240, 238, 228)); d = ImageDraw.Draw(im)
d.text((6, 4), "靴下", font=font(CJK, 20), fill=(20, 20, 20))
d.text((50, 8), "片方", font=font(CJKR, 14), fill=(20, 20, 20))
d.rectangle((30, 34, 50, 70), outline=(40, 40, 40), width=2); d.rectangle((30, 62, 62, 76), outline=(40, 40, 40), width=2)
d.text((6, 78), "4B の方へ", font=font(CJKR, 12), fill=(150, 20, 20))
save(im.rotate(-3, fillcolor=(240, 238, 228)), "Lav_Media")

# ---------------------------------------------------------------- 7) calcomanias para hornear


def panel():
    """El panel del lavarropas: visor verde con el tiempo, botones, ranura de monedas, precio."""
    im = Image.new("RGBA", (256, 64), (60, 62, 64, 255)); d = ImageDraw.Draw(im)
    d.rectangle((8, 10, 70, 40), fill=(20, 30, 22)); d.text((12, 12), "00:32", font=font(MONO, 20), fill=(90, 230, 120))
    for k, c in enumerate([(200, 60, 50), (220, 200, 60), (70, 140, 210)]):
        d.ellipse((84 + k * 22, 16, 100 + k * 22, 32), fill=c, outline=(20, 20, 20))
    d.text((84, 38), "標準  ソフト  強", font=font(CJKR, 10), fill=(220, 220, 215))
    d.rectangle((160, 10, 200, 52), fill=(120, 122, 124), outline=(30, 30, 30))
    d.rectangle((176, 16, 184, 40), fill=(15, 15, 15))            # ranura
    d.text((206, 10), "¥300", font=font(LAT, 16), fill=(255, 230, 120))
    d.text((206, 32), "洗濯", font=font(CJK, 16), fill=(240, 240, 240))
    return im

def panel_dryer():
    im = Image.new("RGBA", (256, 48), (60, 62, 64, 255)); d = ImageDraw.Draw(im)
    d.rectangle((8, 8, 60, 34), fill=(30, 20, 18)); d.text((12, 10), "10", font=font(MONO, 20), fill=(240, 120, 60))
    d.text((70, 6), "乾燥 10分 ¥100", font=font(CJK, 16), fill=(240, 240, 235))
    d.rectangle((200, 8, 236, 40), fill=(120, 122, 124), outline=(30, 30, 30)); d.rectangle((214, 12, 220, 34), fill=(15, 15, 15))
    return im

def can():
    """La etiqueta de la lata, entera (da la vuelta al cilindro): cafe frio, generico."""
    im = Image.new("RGBA", (256, 128), (150, 20, 24, 255)); d = ImageDraw.Draw(im)
    d.rectangle((0, 90, 255, 104), fill=(240, 236, 228))
    d.text((20, 18), "珈琲", font=font(CJK, 44), fill=(250, 246, 236))
    d.text((140, 30), "BLACK", font=font(LAT, 22), fill=(250, 210, 90))
    d.text((140, 58), "COFFEE", font=font(LAT, 18), fill=(250, 246, 236))
    d.text((20, 90), "190g  微糖", font=font(CJKR, 11), fill=(60, 20, 20))
    return im

def soap():
    """El frente de la expendedora de jabon: cajitas de colores detras del vidrio, botones, precio."""
    im = Image.new("RGBA", (128, 192), (210, 214, 216, 255)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 127, 26), fill=(30, 110, 180)); d.text((8, 2), "洗剤・柔軟剤", font=font(CJK, 16), fill=(255, 255, 255))
    d.rectangle((10, 34, 117, 128), fill=(40, 46, 52))
    cols = [(230, 90, 60), (70, 160, 220), (240, 220, 80), (120, 200, 120), (220, 120, 200), (250, 250, 250)]
    for r in range(3):
        for c in range(3):
            x0, y0 = 16 + c * 34, 40 + r * 30
            col = cols[(r * 3 + c) % len(cols)]
            d.rectangle((x0, y0, x0 + 26, y0 + 22), fill=col, outline=(20, 20, 20))
            d.rectangle((x0 + 4, y0 + 6, x0 + 22, y0 + 12), fill=(255, 255, 255))
            d.ellipse((x0 + 8, y0 + 24, x0 + 16, y0 + 29), fill=(200, 40, 30))
    d.text((14, 136), "各 ¥50", font=font(CJK, 18), fill=(30, 30, 30))
    d.rectangle((86, 140, 110, 180), fill=(140, 142, 144), outline=(30, 30, 30)); d.rectangle((96, 146, 100, 170), fill=(15, 15, 15))
    d.rectangle((14, 166, 70, 184), fill=(25, 25, 25))
    return im

def bus_stop():
    """El cartel de la parada: Mongolia (cirilico) y chino abajo; numeros de lineas."""
    im = Image.new("RGBA", (128, 128), (245, 245, 240, 255)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 127, 40), fill=(20, 80, 150))
    d.text((8, 4), "АВТОБУСНЫ", font=font(LAT, 14), fill=(255, 255, 255))
    d.text((8, 20), "БУУДАЛ", font=font(LAT, 14), fill=(255, 255, 255))
    d.text((8, 46), "公交车站", font=font(CJK, 20), fill=(20, 20, 20))
    for k, n in enumerate(["7", "22", "44"]):
        d.rectangle((8 + k * 40, 80, 40 + k * 40, 112), fill=(250, 200, 40), outline=(30, 30, 30))
        d.text((14 + k * 40, 84), n, font=font(LAT, 18), fill=(20, 20, 20))
    return im

for f, n in [(panel, "Calco_Panel"), (panel_dryer, "Calco_PanelSecadora"), (can, "Calco_Lata"), (soap, "Calco_Jabon"), (bus_stop, "Calco_Parada")]:
    save(f(), n, CALCOS)


# ---------------------------------------------------------------- 8) el tambor visto por el vidrio
# Lo usan los hijos "Vidrio" del lavarropas y la secadora (UV de 0 a 1 en el circulo). Unity los
# gira: si el tambor tiene ropa, la ropa da vueltas.


def drum(with_clothes):
    S2 = 128
    yy2, xx2 = np.mgrid[0:S2, 0:S2]
    r = np.sqrt((xx2 - 63.5) ** 2 + (yy2 - 63.5) ** 2) / 64.0
    ang = np.arctan2(yy2 - 63.5, xx2 - 63.5)
    img = np.zeros((S2, S2, 3)) + np.array([0.20, 0.21, 0.22])
    holes = ((np.sin(ang * 36) > 0.85) & (np.sin(r * 60) > 0.6) & (r > 0.35) & (r < 0.9))
    img[holes] *= 0.35                                            # agujeritos del tambor
    img[(r > 0.55) & (r < 0.6)] *= 0.6
    for k in range(3):                                            # las paletas del tambor
        a = k * 2 * np.pi / 3
        m = (abs(np.sin(ang - a)) < 0.12) & (np.cos(ang - a) > 0) & (r > 0.6) & (r < 0.95)
        img[m] = [0.30, 0.31, 0.32]
    if with_clothes:
        cols = [(0.75, 0.15, 0.12), (0.15, 0.25, 0.55), (0.85, 0.82, 0.75), (0.25, 0.45, 0.30), (0.80, 0.65, 0.20)]
        lab = np.zeros((S2, S2))
        for k in range(34):
            cx, cy = R.uniform(20, 108), R.uniform(55, 118)
            rr = R.uniform(7, 16)
            m = ((xx2 - cx) ** 2 / rr ** 2 + (yy2 - cy) ** 2 / (rr * 0.6) ** 2 < 1) & (r < 0.92)
            img[m] = np.array(cols[k % len(cols)]) * R.uniform(0.7, 1.0)
            lab[m] = 1
        img *= (0.85 + 0.2 * tnoise(S2, 16))[..., None]
        img = img * 1.0 + np.array([0.25, 0.15, 0.05]) * 0.5        # luz calida de adentro
    img *= np.clip(1.15 - r, 0.2, 1)[..., None]                    # mas oscuro en el borde
    shine = (r > 0.62) & (r < 0.78) & (ang > -2.6) & (ang < -1.7)  # reflejo del vidrio
    img[shine] = img[shine] * 0.4 + 0.55
    return to_img(img)

save(drum(False), "Horneado_TamborVacio")
save(drum(True), "Horneado_TamborRopa")
