# Paso 79: texturas del noraebang (karaoke coreano de subsuelo, vacio, con las salas prendidas).
# Mismo estilo que texturas_escuela.py.
# - Karaoke_Alfombra, Karaoke_Pared, Karaoke_Techo, Vidrio_Esmerilado.
# - Carteles: Karaoke_Neon (brilla), Karaoke_Precios, Karaoke_Helado, Karaoke_Emergencia, Sala_1..6.
# - Pantallas 256x144: Pantalla_Espera, Pantalla_Estatica, Pantalla_Puntaje y Letra_<linea>_<etapa>
#   (8 lineas x 3 etapas: la cancion de la sala 5, que a mitad de camino se vuelve los mensajes de mama).
#   La cancion ("기다림", "La espera") es inventada.
# Uso: python texturas_karaoke.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(79)
NP = np.random.default_rng(79)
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



S = 256
yy, xx = np.mgrid[0:S, 0:S]

# ---- alfombra de los 90: violeta oscuro con figuras turquesa y amarillas (como en los cines viejos)
img = np.zeros((S, S, 3)) + np.array([0.17, 0.08, 0.22])
img *= (0.85 + 0.2 * fbm(S, S, 8, 4))[..., None]
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(26):
    x, y = R.randrange(S), R.randrange(S)
    kind = R.randrange(3)
    col = R.choice([(40, 170, 175), (210, 180, 40), (200, 60, 140)])
    for ox in (-S, 0, S):                                        # que empalme
        for oy in (-S, 0, S):
            X, Y = x + ox, y + oy
            if kind == 0: d.arc((X - 14, Y - 14, X + 14, Y + 14), R.randrange(360), R.randrange(360), fill=col, width=3)
            elif kind == 1: d.line((X - 12, Y + 8, X, Y - 10, X + 12, Y + 8), fill=col, width=3)
            else: d.rectangle((X - 4, Y - 4, X + 4, Y + 4), outline=col, width=2)
a = np.asarray(im).astype(float) / 255
wear = np.clip((fbm(S, S, 4, 5) - 0.55) * 3, 0, 1)
a = a * (1 - wear[..., None] * 0.35)
save(to_img(a), "Karaoke_Alfombra")

# ---- pared: tela acolchada oscura (paneles de 64 px con botones), con brillitos
img = np.zeros((S, S, 3)) + np.array([0.21, 0.17, 0.27])
img *= (0.85 + 0.25 * fbm(S, S, 8, 4))[..., None]
gx, gy = xx % 64, yy % 64
img *= (0.8 + 0.25 * np.sin(gx / 64 * np.pi) * np.sin(gy / 64 * np.pi))[..., None]
img[(gx < 2) | (gy < 2)] *= 0.55
btn = ((gx - 0) ** 2 + (gy - 0) ** 2 < 9)
img[btn] = [0.3, 0.28, 0.32]
sp = NP.random((S, S)) > 0.997
img[sp] = [0.7, 0.6, 0.8]
save(to_img(img), "Karaoke_Pared")

# ---- techo: placas negras con estrellitas
img = np.zeros((S, S, 3)) + 0.06
img *= (0.8 + 0.3 * fbm(S, S, 8, 3))[..., None]
img[(xx % 128 < 2) | (yy % 128 < 2)] = 0.03
sp = NP.random((S, S)) > 0.996
img[sp] = [0.6, 0.55, 0.75]
save(to_img(img), "Karaoke_Techo")

# ---- vidrio esmerilado de las puertas: claro, con vetas
img = 0.72 + 0.18 * fbm(128, 256, 8, 5)
img = np.stack([img * 0.96, img * 0.95, img * 1.0], -1)
save(to_img(img), "Vidrio_Esmerilado")

# ---- el cartel de neon de la entrada (brilla): 노래방 · KARAOKE
im = Image.new("RGB", (384, 112), (12, 6, 16)); d = ImageDraw.Draw(im)
d.rounded_rectangle((4, 4, 379, 107), 14, outline=(230, 60, 200), width=4)
d.text((192, 44), "노래방", font=font(CJK, 46), fill=(255, 120, 230), anchor="mm")
d.text((192, 88), "KARAOKE  ·  24 HS", font=font(LAT, 20), fill=(90, 230, 255), anchor="mm")
save(im, "Karaoke_Neon")

# ---- la lista de precios del mostrador
sign("Karaoke_Precios", (192, 256), (24, 20, 30), [
    ("요금표", font(CJK, 28), (255, 210, 90), 26),
    ("PRECIOS", font(LAT, 16), (255, 210, 90), 54),
    ("1시간  15,000원", font(CJK, 18), (235, 235, 240), 96),
    ("30분    8,000원", font(CJK, 18), (235, 235, 240), 126),
    ("음료 · 아이스크림", font(CJK, 16), (120, 220, 255), 166),
    ("무료 GRATIS", font(CJK, 18), (120, 220, 255), 192),
    ("새벽 4시 44분까지", font(CJK, 14), (200, 80, 80), 230)], border=(255, 210, 90))
sign("Karaoke_Helado", (192, 64), (230, 240, 250), [("아이스크림 무료", font(CJK, 18), (30, 90, 170), 22), ("HELADO GRATIS", font(LAT, 14), (30, 90, 170), 46)], border=(30, 90, 170))
sign("Karaoke_Emergencia", (192, 80), (40, 140, 70), [("비상구", font(CJK, 30), (240, 240, 235), 28), ("SALIDA DE EMERGENCIA", font(LAT, 12), (240, 240, 235), 62)])
for n in range(1, 7):
    sign(f"Sala_{n}", (96, 64), (30, 24, 40), [(f"{n}번방", font(CJK, 22), (255, 200, 90), 22), (f"SALA {n}", font(LAT, 13), (220, 220, 230), 48)], border=(255, 200, 90))

# ---- las pantallas (256x144): la de espera, la estatica, el puntaje y la letra
def screen(bg_top, bg_bot):
    g = np.linspace(0, 1, 144)[:, None, None]
    img = np.array(bg_top) * (1 - g) + np.array(bg_bot) * g
    img = np.broadcast_to(img, (144, 256, 3)).copy()
    img[::3] *= 0.82                                             # lineas de tele
    return img

im = to_img(screen((0.05, 0.15, 0.5), (0.02, 0.05, 0.25))); d = ImageDraw.Draw(im)
d.text((128, 44), "노래방", font=font(CJK, 34), fill=(255, 255, 255), anchor="mm")
d.text((128, 88), "곡 번호를 입력하세요", font=font(CJK, 16), fill=(255, 230, 120), anchor="mm")
d.text((128, 114), "INGRESE EL NÚMERO", font=font(LAT, 12), fill=(200, 220, 255), anchor="mm")
save(im, "Pantalla_Espera")

st = NP.random((72, 128))
st = np.kron(st, np.ones((2, 2)))
img = np.stack([st, st, st * 1.05], -1) * 0.7
img[::3] *= 0.6
save(to_img(img), "Pantalla_Estatica")

im = to_img(screen((0.35, 0.05, 0.4), (0.1, 0.02, 0.2))); d = ImageDraw.Draw(im)
d.text((128, 30), "점수 · PUNTAJE", font=font(CJK, 18), fill=(255, 230, 120), anchor="mm")
d.text((128, 82), "100", font=font(LAT, 64), fill=(255, 255, 255), anchor="mm")
d.text((128, 126), "축하합니다!", font=font(CJK, 16), fill=(120, 230, 255), anchor="mm")
save(im, "Pantalla_Puntaje")

# la letra: cada linea en tres etapas (el color avanza de izquierda a derecha, como en el karaoke)
LINES = [
    ("비가 오는 밤에 너를 기다려", "esa noche de lluvia te esperé"),
    ("불이 꺼진 창문 아래서", "bajo la ventana sin luz"),
    ("돌아오는 길을 잊지 마", "no te olvides del camino de vuelta"),
    ("나는 여기 있을게", "yo voy a estar acá"),
    ("¿Llegaste bien?", ""),
    ("Avisame cuando llegues.", ""),
    ("Aunque sea un punto.", ""),
    ("Te estoy esperando despierta.", ""),
]
for i, (top, sub) in enumerate(LINES):
    for stage in range(3):
        im = to_img(screen((0.08, 0.06, 0.25), (0.02, 0.02, 0.1))); d = ImageDraw.Draw(im)
        size = 22
        while d.textlength(top, font=font(CJK, size)) > 236: size -= 1   # que entre en la pantalla
        f = font(CJK, size)
        d.text((128, 70), top, font=f, fill=(255, 255, 255), anchor="mm")
        if stage > 0:                                            # la parte "cantada", en celeste
            hl = Image.new("RGB", (256, 144), (0, 0, 0)); dh = ImageDraw.Draw(hl)
            dh.text((128, 70), top, font=f, fill=(80, 200, 255), anchor="mm")
            box = d.textbbox((128, 70), top, font=f, anchor="mm")
            cut = int(box[0] + (box[2] - box[0]) * (0.5 if stage == 1 else 1.0))
            mask = Image.new("L", (256, 144), 0); ImageDraw.Draw(mask).rectangle((0, 0, cut, 144), fill=255)
            mask = Image.composite(mask, Image.new("L", (256, 144), 0), hl.convert("L").point(lambda v: 255 if v > 30 else 0))
            im.paste(hl, (0, 0), mask)
        if sub: d.text((128, 104), sub, font=font(LAT, 11), fill=(190, 190, 210), anchor="mm")
        d.text((128, 18), "♪ 4444  ·  기다림", font=font(CJK, 11), fill=(255, 220, 120), anchor="mm")
        save(im, f"Letra_{i + 1}_{stage}")
