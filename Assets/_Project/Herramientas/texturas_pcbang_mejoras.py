# Paso 86: la pasada del PC bang.
# - PCBang_Pared, PCBang_Piso, PCBang_Techo a 512 (reemplazan las de texturas_pcbang.py). La pared mide
#   2.8 m por textura (toda la altura): alfombra acustica abajo, paneles con ranuras arriba.
# - Ranking_1 y Ranking_2: el ranking de horas conectadas. Primera: 엄마 (mama), 44 dias. En la 2 se desconecto.
# - Poster_Luna y Poster_Torneo (juegos inventados), Cartel_Silencio, Cartel_Perdidos, Celu_Mama.
# Uso: python texturas_pcbang_mejoras.py <carpeta Textures/Edificio>
import sys, os, random, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(86)
NP = np.random.default_rng(86)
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

# ---- pared
img = np.zeros((S, S, 3)) + np.array([0.3, 0.32, 0.42])
img *= (0.85 + 0.25 * fbm(S, S, 6, 5))[..., None]
for x0 in range(0, S, 128):                                                    # paneles con una ranura en diagonal
    img[:, x0:x0 + 3] *= 0.4
    for k in range(150): img[60 + k, min(S - 1, x0 + 20 + k // 2):min(S, x0 + 23 + k // 2)] *= 0.5
img[(yy > 40) & (yy < 45)] *= 0.45
for _ in range(9):                                                             # restos de afiches arrancados
    x, y = R.randrange(S - 60), R.randrange(60, 240); w, h = R.randrange(20, 56), R.randrange(16, 60)
    m = N1[y:y + h, x:x + w] > 0.5; img[y:y + h, x:x + w][m] = img[y:y + h, x:x + w][m] * 0.5 + 0.28
for _ in range(14):
    x = R.randrange(S - 4); l = R.randrange(60, 220); img[:l, x:x + 2] *= 0.75
top = int(S * (1 - 1.05 / 2.8))                                                # alfombra acustica, hasta 1.05 m
low = np.zeros((S, S, 3)) + np.array([0.13, 0.13, 0.17])
low *= (0.7 + 0.6 * NP.random((S, S)) * 0.6 + 0.25 * fbm(S, S, 8, 4))[..., None]
low[(xx % 64) < 2] *= 0.6
low = scratches(low, 120, top + 60, S - 2, [0.3, 0.3, 0.34])
img[top:] = low[top:]; img[top - 6:top] = np.array([0.5, 0.52, 0.6]) * (0.6 + 0.5 * N1[top - 6:top])[..., None]
save(to_img(img), "PCBang_Pared")

# ---- piso: vinilico en tablones, con cinta tapando cables, gaseosa pegoteada y el camino gastado
img = np.zeros((S, S, 3)) + np.array([0.24, 0.23, 0.26])
img *= (0.8 + 0.35 * fbm(S, S, 4, 6))[..., None]
row = yy // 64
img *= (0.9 + 0.05 * ((row * 7) % 5))[..., None]
img[(yy % 64) < 2] *= 0.45; img[((xx + row * 170) % 256) < 2] *= 0.45
for _ in range(4): img = blob(img, R.randrange(S), R.randrange(S), R.randrange(24, 54), (0.1, 0.06, 0.05), 0.6, N1)
img[:, 300:322] = img[:, 300:322] * 0.35 + np.array([0.42, 0.4, 0.12]) * 0.65 * (0.7 + 0.5 * N1[:, 300:322])[..., None]   # la cinta
for q in range(0, S, 36):                                                      # franjas negras de la cinta
    for k in range(18): img[(q + k) % S, 300 + k:322] *= 0.35 if k < 12 else 1
img = scratches(img, 160, 0, S - 2, [0.42, 0.42, 0.46], 0.3)
save(to_img(img), "PCBang_Piso")

# ---- techo
img = np.zeros((S, S, 3)) + 0.085
img *= (0.8 + 0.4 * fbm(S, S, 8, 3))[..., None]
img[(xx % 128 < 3) | (yy % 128 < 3)] = 0.16
for _ in range(3): img = blob(img, R.randrange(S), R.randrange(S), R.randrange(40, 80), (0.17, 0.13, 0.08), 0.55, N1)
for cx in (64, 320):                                                           # rejillas del aire
    for k in range(20, 108, 8): img[k:k + 4, cx + 12:cx + 116 - 12] = 0.03
save(to_img(img), "PCBang_Techo")


# ---- el ranking de horas conectadas (pantalla de leds)
def ranking(name, online):
    W, H = 352, 232
    im = Image.new("RGB", (W, H), (6, 8, 16)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, W, 34), fill=(18, 40, 96))
    d.text((W // 2, 17), "접속 시간 랭킹 · RANKING DE HORAS", font=KR(16), fill=(255, 220, 110), anchor="mm")
    rows = [("1", "엄마", "44일 04:44", "44"), ("2", "sin_nombre", "12일 07:10", "15"), ("3", "토끼_달", "3일 22:05", "27"),
            ("4", "", "", ""), ("5", "noche_larga", "0일 09:31", "08"), ("6", "INVITADO", "0일 00:00", "--")]
    for k, (n, who, t, seat) in enumerate(rows):
        y = 52 + k * 29
        if k == 0: d.rectangle((6, y - 14, W - 6, y + 14), fill=(60, 44, 10) if online else (22, 22, 26))
        c = (255, 210, 90) if k == 0 and online else ((120, 120, 128) if k == 0 else (150, 200, 255))
        d.text((22, y), n, font=font(LAT, 16), fill=c, anchor="mm"); d.text((44, y), who, font=KR(18 if k == 0 else 15), fill=c, anchor="lm")
        d.text((250, y), t, font=KR(16), fill=c, anchor="rm"); d.text((284, y), seat, font=font(LAT, 14), fill=c, anchor="mm")
        if who and k < 5:
            on = online if k == 0 else False
            d.ellipse((308, y - 5, 318, y + 5), fill=(70, 240, 110) if on else (70, 72, 80))
        if k == 5: d.text((313, y), "VOS", font=font(LAT, 11), fill=(255, 130, 170), anchor="mm")
    d.text((W // 2, H - 10), "접속중 · EN LÍNEA: 1" if online else "접속중 · EN LÍNEA: 0", font=KR(12), fill=(110, 230, 140) if online else (130, 130, 138), anchor="mm")
    a = np.asarray(im).astype(float); a[::3] *= 0.78
    save(Image.fromarray(a.astype(np.uint8)), name)


ranking("Ranking_1", True); ranking("Ranking_2", False)

# ---- afiches (juegos inventados). El conejo de la luna es el mismo peluche del karaoke
im = Image.new("RGB", (192, 272), (16, 18, 48)); d = ImageDraw.Draw(im)
for y in range(272): d.line((0, y, 192, y), fill=(14 + y // 8, 16 + y // 16, 50 + y // 5))
d.ellipse((26, 50, 166, 190), fill=(232, 224, 196)); d.ellipse((50, 80, 74, 100), fill=(212, 202, 172)); d.ellipse((122, 130, 150, 152), fill=(212, 202, 172))
F = (56, 48, 66)                                                               # el conejo, de atras, sentado en la luna
d.ellipse((72, 124, 120, 176), fill=F); d.ellipse((78, 96, 114, 134), fill=F); d.ellipse((80, 52, 92, 104), fill=F); d.ellipse((100, 52, 112, 104), fill=F)
d.text((96, 26), "달빛 온라인", font=KR(28), fill=(250, 244, 214), anchor="mm")
d.text((96, 208), "MOONLIGHT ONLINE", font=font(LAT, 12), fill=(190, 210, 255), anchor="mm")
d.text((96, 232), "아무도 로그아웃하지 않는다", font=KR(12), fill=(255, 200, 120), anchor="mm"); d.text((96, 250), "NADIE SE DESCONECTA", font=font(LAT, 10), fill=(255, 200, 120), anchor="mm")
save(aged(im, 192, 272), "Poster_Luna")
im = Image.new("RGB", (288, 200), (120, 20, 34)); d = ImageDraw.Draw(im)
for k in range(-6, 12): d.polygon((k * 48, 200, k * 48 + 24, 200, k * 48 + 104, 0, k * 48 + 80, 0), fill=(142, 28, 42))
d.text((144, 20), "목요 대회 · TORNEO DE LOS JUEVES", font=KR(15), fill=(255, 226, 120), anchor="mm")
for k in range(5):                                                             # el equipo: el cuarto no tiene cara
    x = 34 + k * 55; hy = 78 + (k % 2) * 6
    d.rounded_rectangle((x - 22, hy + 24, x + 22, 170), 8, fill=(28, 30, 40)); d.text((x, hy + 52), str(k + 1), font=font(LAT, 16), fill=(255, 226, 120), anchor="mm")
    d.ellipse((x - 16, hy - 16, x + 16, hy + 24), fill=(226, 192, 168)); d.pieslice((x - 18, hy - 20, x + 18, hy + 14), 180, 360, fill=(26, 20, 22))
    if k != 3:
        d.rectangle((x - 9, hy + 2, x - 5, hy + 5), fill=(20, 14, 14)); d.rectangle((x + 5, hy + 2, x + 9, hy + 5), fill=(20, 14, 14)); d.line((x - 5, hy + 14, x + 5, hy + 14), fill=(150, 60, 60), width=2)
d.rectangle((0, 174, 288, 200), fill=(20, 16, 22)); d.text((144, 187), "SE BUSCA CUARTO JUGADOR", font=font(LAT, 12), fill=(240, 236, 230), anchor="mm")
save(aged(im, 288, 200), "Poster_Torneo")
sign("Cartel_Silencio", (256, 144), (236, 232, 220), [("조용히 해주세요", KR(28), (40, 50, 110), 32), ("SILENCIO", font(LAT, 22), (40, 50, 110), 68),
     ("자는 사람이 있습니다", KR(15), (90, 90, 100), 98), ("HAY GENTE DURMIENDO", font(LAT, 14), (90, 90, 100), 120)], border=(40, 50, 110))
sign("Cartel_Perdidos", (224, 80), (240, 214, 120), [("분실물", KR(26), (60, 40, 20), 26), ("OBJETOS PERDIDOS", font(LAT, 14), (60, 40, 20), 58)], border=(60, 40, 20))

# ---- el celular de la caja: 엄마 llamando
im = Image.new("RGB", (56, 112), (10, 12, 22)); d = ImageDraw.Draw(im)
d.ellipse((14, 14, 42, 42), fill=(70, 80, 110)); d.ellipse((22, 19, 34, 31), fill=(170, 176, 196)); d.pieslice((17, 30, 39, 52), 180, 360, fill=(170, 176, 196))
d.text((28, 56), "엄마", font=KR(16), fill=(255, 255, 255), anchor="mm"); d.text((28, 71), "llamando", font=font(LAT, 8), fill=(170, 190, 230), anchor="mm")
d.ellipse((6, 86, 24, 104), fill=(230, 50, 50)); d.ellipse((32, 86, 50, 104), fill=(50, 210, 90))
save(im, "Celu_Mama")
