# Paso 81: texturas del PC bang (cyber coreano de madrugada, vacio, con todas las pantallas prendidas).
# Mismo estilo que texturas_karaoke.py.
# - PCBang_Piso, PCBang_Pared, PCBang_Techo.
# - Pantalla_Login (todas las computadoras), Pantalla_Dormi ("Ahora si. Dormi.").
# - Chat_0..N: el chat de la computadora 44, cuadro por cuadro (mama escribe; despues contestas
#   "estoy bien" y ella cierra con la frase del capitulo 3). La ventana de chat es inventada.
# - PCBang_Neon (brilla), PCBang_Menu, Cartel_Escalera.
# Uso: python texturas_pcbang.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(81)
NP = np.random.default_rng(81)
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





KR = lambda size: ImageFont.truetype(CJK, size, index=1)   # coreano
S = 256
yy, xx = np.mgrid[0:S, 0:S]

# ---- piso de vinilico oscuro en baldosas, pared gris oscura, techo negro con placas
img = np.zeros((S, S, 3)) + np.array([0.16, 0.16, 0.18])
img *= (0.85 + 0.2 * fbm(S, S, 8, 4))[..., None]
img[(xx % 64 < 1) | (yy % 64 < 1)] *= 0.55
img[((xx // 64) + (yy // 64)) % 2 == 0] *= 1.12
save(to_img(img), "PCBang_Piso")
img = np.zeros((S, S, 3)) + np.array([0.3, 0.3, 0.34])
img *= (0.85 + 0.2 * fbm(S, S, 6, 5))[..., None]
img[(yy % 128) < 3] = [0.1, 0.1, 0.12]
save(to_img(img), "PCBang_Pared")
img = np.zeros((S, S, 3)) + 0.05
img *= (0.8 + 0.3 * fbm(S, S, 8, 3))[..., None]
img[(xx % 128 < 2) | (yy % 128 < 2)] = 0.02
save(to_img(img), "PCBang_Techo")

# ---- la pantalla de inicio de sesion (todas las computadoras)
W, H = 384, 216
def gradient(top, bot):
    g = np.linspace(0, 1, H)[:, None, None]
    a = np.array(top) * (1 - g) + np.array(bot) * g
    return np.broadcast_to(a, (H, W, 3)).copy()
im = to_img(gradient((0.05, 0.2, 0.55), (0.02, 0.06, 0.2))); d = ImageDraw.Draw(im)
d.text((W // 2, 46), "PC방", font=KR(44), fill=(255, 255, 255), anchor="mm")
d.text((W // 2, 82), "좌석 번호를 입력하세요", font=KR(16), fill=(170, 210, 255), anchor="mm")
for i, (lab, y) in enumerate((("아이디 · USUARIO", 116), ("비밀번호 · CLAVE", 150))):
    d.rounded_rectangle((W // 2 - 110, y - 13, W // 2 + 110, y + 13), 5, fill=(230, 236, 245))
    d.text((W // 2 - 100, y), lab, font=KR(11), fill=(130, 140, 160), anchor="lm")
d.rounded_rectangle((W // 2 - 50, 176, W // 2 + 50, 200), 5, fill=(60, 140, 255))
d.text((W // 2, 188), "로그인", font=KR(13), fill=(255, 255, 255), anchor="mm")
d.text((W - 8, H - 8), "04:44", font=font(LAT, 11), fill=(170, 200, 255), anchor="rb")
save(im, "Pantalla_Login")

# ---- "Ahora si. Dormi." en todas las pantallas
im = Image.new("RGB", (W, H), (4, 4, 6)); d = ImageDraw.Draw(im)
d.text((W // 2, 96), "Ahora sí. Dormí.", font=font(LAT, 30), fill=(245, 245, 245), anchor="mm")
d.text((W // 2, 140), "이제 자", font=KR(16), fill=(150, 150, 160), anchor="mm")
save(im, "Pantalla_Dormi")

# ---- el chat de la computadora 44: cuadro por cuadro (mama escribe, despues contestas vos)
MSGS = ["¿Llegaste bien?", "Te escribí al celular y no contestás.", "Sé que estás leyendo.", "Escribime algo. Aunque sea un punto."]
def chat(lines, typing=False, draft="", mine=None, final=None):
    """Una ventana de chat oscura (para que no encandile en la pantalla) con letra grande."""
    im = Image.new("RGB", (W, H), (26, 28, 34)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, W, 26), fill=(48, 54, 66))
    d.ellipse((10, 9, 18, 17), fill=(80, 220, 120))
    d.text((26, 13), "엄마  ·  mamá  ·  접속중", font=KR(13), fill=(240, 240, 245), anchor="lm")
    d.text((W - 10, 13), "_ □ ×", font=font(LAT, 11), fill=(200, 200, 210), anchor="rm")
    y = 32
    bubbles = [(t, False) for t in lines] + ([(mine, True)] if mine else []) + ([(final, False)] if final else [])
    bubbles = bubbles[-(3 if typing else 4):]
    f = font(LAT, 15)
    for txt, me in bubbles:
        w = d.textlength(txt, font=f) + 18
        x0 = W - 10 - w if me else 10
        d.rounded_rectangle((x0, y, x0 + w, y + 28), 9, fill=(50, 110, 200) if me else (62, 66, 78))
        d.text((x0 + 9, y + 14), txt, font=f, fill=(245, 245, 250), anchor="lm")
        y += 34
    if typing:
        d.rounded_rectangle((10, y, 62, y + 28), 9, fill=(62, 66, 78))
        for k in range(3): d.ellipse((21 + k * 11, y + 11, 28 + k * 11, y + 18), fill=(190, 190, 200))
    d.rectangle((0, H - 30, W, H), fill=(36, 38, 46))
    d.line((0, H - 30, W, H - 30), fill=(70, 74, 86))
    d.text((12, H - 15), draft + ("|" if draft else "메시지 입력…"), font=KR(13) if not draft else f,
           fill=(245, 245, 250) if draft else (130, 132, 145), anchor="lm")
    return im
frames = [chat([])]
for i in range(len(MSGS)):
    frames.append(chat(MSGS[:i], typing=True))
    frames.append(chat(MSGS[:i + 1]))
for dr in ("e", "est", "estoy b", "estoy bien"):
    frames.append(chat(MSGS, draft=dr))
frames.append(chat(MSGS, mine="estoy bien"))                         # 13: mandado
frames.append(chat(MSGS, mine="estoy bien", typing=True))            # 14: mama escribe
frames.append(chat(MSGS, mine="estoy bien", final="Ahora sí. Dormí."))   # 15: la ultima
for i, fr in enumerate(frames):
    save(fr, f"Chat_{i}")
print("cuadros:", len(frames))

# ---- carteles
im = Image.new("RGB", (384, 112), (8, 10, 16)); d = ImageDraw.Draw(im)
d.rounded_rectangle((4, 4, 379, 107), 14, outline=(60, 160, 255), width=4)
d.text((192, 44), "PC방", font=KR(46), fill=(110, 200, 255), anchor="mm")
d.text((192, 88), "24시 · 무인 · SIN ATENCIÓN", font=KR(17), fill=(255, 120, 200), anchor="mm")
save(im, "PCBang_Neon")
sign("PCBang_Menu", (192, 256), (24, 22, 30), [
    ("메뉴", KR(28), (255, 210, 90), 26), ("MENÚ", font(LAT, 16), (255, 210, 90), 54),
    ("라면  3,000원", KR(18), (235, 235, 240), 96), ("커피  1,500원", KR(18), (235, 235, 240), 126),
    ("1시간  1,200원", KR(18), (120, 220, 255), 166), ("무인 계산", KR(16), (200, 80, 80), 206),
    ("PAGO SIN ATENCIÓN", font(LAT, 12), (200, 80, 80), 230)], border=(255, 210, 90))
sign("Cartel_Escalera", (192, 80), (40, 140, 70), [("비상계단", KR(28), (240, 240, 235), 28), ("ESCALERA", font(LAT, 16), (240, 240, 235), 62)])
