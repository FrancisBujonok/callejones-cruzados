# Paso 87: la pasada de la azotea.
# - Azotea_Piso, Azotea_Pared a 512 y Edificio_Noche, Edificio_Noche2 a 512 (reemplazan las de texturas_azotea.py).
#   Los edificios ahora miden 10 m por textura (4 x 4 ventanas de 2.5 m): antes los pisos eran de 1 m.
# - Ventana_Figura y Ventana_Figura2: una ventana prendida con alguien parado, la mano apoyada en el vidrio.
#   Van justo encima de una ventana de la fachada.
# - Ojos_0, Ojos_1, Ojos_2: el cartel de la clinica de ojos, que se va despertando.
# - Cara_Papel_A y Cara_Papel_B: las caras de los chicos de papel.
# Uso: python texturas_azotea_mejoras.py <carpeta Textures/Edificio>
import sys, os, random, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(87)
NP = np.random.default_rng(87)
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

# ---- piso: losas de 1 m con brea, charcos secos y verdin (4 m por textura)
img = np.zeros((S, S, 3)) + np.array([0.52, 0.5, 0.47])
img *= (0.8 + 0.3 * fbm(S, S, 6, 6))[..., None]
cell = (np.floor(xx / 128) * 3 + np.floor(yy / 128) * 5) % 4
img *= (0.93 + 0.04 * cell)[..., None]
for _ in range(5): img = blob(img, R.randrange(S), R.randrange(S), R.randrange(24, 60), (0.13, 0.13, 0.14), 0.42, N1)      # parches de brea
for _ in range(4): img = blob(img, R.randrange(S), R.randrange(S), R.randrange(40, 80), (0.42, 0.38, 0.3), 0.35, N1)
joint = (xx % 128 < 3) | (yy % 128 < 3); img[joint] *= 0.5
moss = np.clip((fbm(S, S, 8, 4) - 0.5) * 4, 0, 1) * ((xx % 128 < 9) | (yy % 128 < 9))
img = img * (1 - moss[..., None] * 0.6) + np.array([0.2, 0.3, 0.14]) * moss[..., None] * 0.6
img = scratches(img, 90, 0, S - 2, [0.7, 0.68, 0.64], 0.25)
save(to_img(img), "Azotea_Piso")

# ---- pared de azulejitos
img = np.zeros((S, S, 3)) + np.array([0.78, 0.75, 0.68])
img *= (0.84 + 0.22 * fbm(S, S, 8, 5))[..., None]
tile = (np.floor(xx / 20) * 7 + np.floor(yy / 10) * 11) % 9; img *= (0.94 + 0.012 * tile)[..., None]
img[(xx % 20 < 1) | (yy % 10 < 1)] *= 0.68
for _ in range(26):                                                            # azulejitos que se cayeron
    x, y = R.randrange(24) * 20, R.randrange(50) * 10; img[y + 1:y + 10, x + 1:x + 20] = np.array([0.4, 0.38, 0.35]) * (0.8 + 0.3 * R.random())
for _ in range(70):
    x = R.randrange(S - 6); y = R.randrange(0, S // 2); l = R.randrange(60, 300); img[y:y + l, x:x + R.randrange(2, 5)] *= 0.78
rust = np.clip((fbm(S, S, 5, 5) - 0.62) * 5, 0, 1); img = img * (1 - rust[..., None] * 0.4) + np.array([0.45, 0.27, 0.14]) * rust[..., None] * 0.4
save(to_img(img), "Azotea_Pared")

# ---- fachadas de noche: cada celda de 128 px son 2.5 m; la ventana va de 24 a 104 y de 26 a 90
for name, seed, lit_p, warm in (("Edificio_Noche", 5, 0.38, True), ("Edificio_Noche2", 9, 0.3, False)):
    rr = random.Random(seed)
    im = Image.new("RGB", (S, S), (44, 42, 48) if warm else (36, 40, 50)); d = ImageDraw.Draw(im)
    for fy in range(4):
        d.rectangle((0, fy * 128, S, fy * 128 + 5), fill=(28, 27, 32))
        for fx in range(4):
            x0, y0 = fx * 128 + 24, fy * 128 + 26
            on = rr.random() < lit_p
            if on:
                col = rr.choice([(246, 196, 116), (250, 214, 156), (255, 178, 96), (150, 226, 206)] if warm else [(186, 206, 255), (232, 232, 222), (244, 190, 126), (140, 160, 255)])
                d.rectangle((x0, y0, x0 + 80, y0 + 64), fill=col)
                kind = rr.randrange(4)
                dark = tuple(int(c * 0.45) for c in col)
                if kind == 0: d.rectangle((x0, y0, x0 + 26, y0 + 64), fill=dark); d.rectangle((x0 + 58, y0, x0 + 80, y0 + 64), fill=dark)   # cortinas
                elif kind == 1:                                                # ropa colgada adentro
                    for q in range(3): d.rectangle((x0 + 8 + q * 24, y0 + 6, x0 + 24 + q * 24, y0 + 34), fill=dark)
                elif kind == 2: d.rectangle((x0 + 10, y0 + 40, x0 + 44, y0 + 64), fill=dark); d.rectangle((x0 + 54, y0 + 18, x0 + 72, y0 + 64), fill=dark)   # muebles
                else:
                    for q in range(0, 64, 7): d.line((x0, y0 + q, x0 + 80, y0 + q), fill=dark, width=2)      # persiana
            else: d.rectangle((x0, y0, x0 + 80, y0 + 64), fill=(15, 16, 22)); d.line((x0 + 8, y0 + 56, x0 + 34, y0 + 8), fill=(28, 30, 40), width=4)
            d.rectangle((x0 + 39, y0, x0 + 41, y0 + 64), fill=(26, 26, 30)); d.rectangle((x0, y0, x0 + 80, y0 + 64), outline=(70, 68, 74), width=2)
            d.rectangle((x0 - 6, y0 + 66, x0 + 86, y0 + 71), fill=(74, 72, 78))
            if rr.random() < 0.5:                                              # aire acondicionado con su chorreadura
                ax = x0 + rr.choice((0, 50)); d.rectangle((ax, y0 + 74, ax + 32, y0 + 94), fill=(120, 120, 118)); d.ellipse((ax + 6, y0 + 76, ax + 22, y0 + 92), fill=(60, 60, 62)); d.line((ax + 26, y0 + 94, ax + 26, y0 + 126), fill=(26, 25, 28), width=3)
            if rr.random() < 0.35:
                for k in range(x0, x0 + 82, 10): d.line((k, y0, k, y0 + 64), fill=(34, 32, 34), width=2)   # reja
    a = np.asarray(im).astype(float) / 255 * (0.74 + 0.36 * fbm(S, S, 4, 5))[..., None]
    save(to_img(a), name)


# ---- la ventana con alguien: siempre la misma pose (parado, una mano abierta contra el vidrio)
def window(name, col):
    K = 4; W, H = 160, 128
    im = Image.new("RGB", (W * K, H * K), col); d = ImageDraw.Draw(im); dk = tuple(int(c * 0.5) for c in col); bl = (8, 6, 10)
    d.rectangle((0, 0, 22 * K, H * K), fill=dk); d.rectangle(((W - 22) * K, 0, W * K, H * K), fill=dk)
    for q in (6, 12, 18): d.line((q * K, 0, q * K, H * K), fill=tuple(int(c * 0.4) for c in col), width=K); d.line(((W - q) * K, 0, (W - q) * K, H * K), fill=tuple(int(c * 0.4) for c in col), width=K)
    cx = 74 * K
    d.ellipse((cx - 14 * K, 26 * K, cx + 14 * K, 62 * K), fill=bl); d.rectangle((cx - 5 * K, 56 * K, cx + 5 * K, 72 * K), fill=bl)      # cabeza y cuello
    d.rounded_rectangle((cx - 27 * K, 68 * K, cx + 27 * K, 150 * K), 12 * K, fill=bl)
    d.line((cx + 22 * K, 78 * K, cx + 42 * K, 92 * K, cx + 46 * K, 58 * K), fill=bl, width=11 * K, joint="curve")   # el brazo levantado
    hx, hy = cx + 46 * K, 50 * K; d.ellipse((hx - 7 * K, hy - 7 * K, hx + 7 * K, hy + 8 * K), fill=bl)
    for k, (dx, dy) in enumerate(((-9, -14), (-4, -19), (2, -19), (7, -15), (13, -3))): d.line((hx, hy, hx + dx * K, hy + dy * K), fill=bl, width=int(3.6 * K))
    d.rectangle((78 * K, 0, 82 * K, H * K), fill=(26, 26, 30)); d.rectangle((0, 0, W * K - 1, H * K - 1), outline=(70, 68, 74), width=4 * K)
    save(im.resize((W, H), Image.BOX), name)


window("Ventana_Figura", (250, 206, 132)); window("Ventana_Figura2", (196, 214, 255))


# ---- el cartel de la clinica de ojos: cerrados, a medias, abiertos
def eyes(name, open_k):
    W, H, K = 352, 176, 3
    im = Image.new("RGB", (W * K, H * K), (214, 206, 186)); d = ImageDraw.Draw(im); ink = (30, 36, 52)
    for cx in (100, 252):
        for m in range(1, 6):                                                  # las pestañas y la ceja
            a = math.pi * (m / 6); d.line(((cx - 52 * math.cos(a)) * K, (84 - 26 * open_k * math.sin(a)) * K, (cx - 64 * math.cos(a)) * K, (84 - (26 * open_k + (10 if open_k > 0 else -10)) * math.sin(a) - (4 if open_k > 0 else 0)) * K), fill=ink, width=2 * K)
        d.arc(((cx - 62) * K, 28 * K, (cx + 62) * K, 92 * K), 205, 335, fill=(90, 70, 60), width=7 * K)
        if open_k > 0:
            h = 30 * open_k; d.ellipse(((cx - 54) * K, (84 - h) * K, (cx + 54) * K, (84 + h) * K), fill=(244, 242, 234), outline=ink, width=3 * K)
            mask = Image.new("L", im.size, 0); ImageDraw.Draw(mask).ellipse(((cx - 52) * K, (84 - h + 1) * K, (cx + 52) * K, (84 + h - 1) * K), fill=255)
            iris = im.copy(); q = ImageDraw.Draw(iris); iy = 84 + 6                # miran un poco para abajo: a la azotea
            q.ellipse(((cx - 25) * K, (iy - 25) * K, (cx + 25) * K, (iy + 25) * K), fill=(70, 120, 130), outline=ink, width=3 * K); q.ellipse(((cx - 11) * K, (iy - 11) * K, (cx + 11) * K, (iy + 11) * K), fill=(8, 8, 12)); q.ellipse(((cx - 9) * K, (iy - 15) * K, (cx - 1) * K, (iy - 7) * K), fill=(250, 250, 250))
            im.paste(iris, (0, 0), mask); d = ImageDraw.Draw(im)
        else: d.arc(((cx - 54) * K, 60 * K, (cx + 54) * K, 98 * K), 10, 170, fill=ink, width=4 * K)
    d.rectangle((0, 130 * K, W * K, H * K), fill=(24, 60, 92)); d.text((W * K // 2, 153 * K), "明月眼科 · OJOS · 24 H", font=TC(24 * K), fill=(246, 236, 204), anchor="mm")
    im = im.resize((W, H), Image.BOX); a = np.asarray(im).astype(float) / 255 * (0.78 + 0.28 * fbm(W, H, 4, 5))[..., None]
    for x in (117, 234): a[:, x:x + 2] *= 0.6                                    # las chapas del cartel
    rst = np.clip((fbm(W, H, 6, 5) - 0.66) * 6, 0, 1); a = a * (1 - rst[..., None] * 0.6) + np.array([0.4, 0.22, 0.1]) * rst[..., None] * 0.6
    save(to_img(a), name)


eyes("Ojos_0", 0); eyes("Ojos_1", 0.42); eyes("Ojos_2", 1.0)

# ---- las caras de los chicos de papel (las figuras que se queman como ofrenda)
for name, hair in (("Cara_Papel_A", False), ("Cara_Papel_B", True)):
    im = Image.new("RGB", (64, 64), (240, 234, 222)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 64, 14 if not hair else 18), fill=(20, 18, 22))
    if hair: d.rectangle((0, 0, 8, 46), fill=(20, 18, 22)); d.rectangle((56, 0, 64, 46), fill=(20, 18, 22))
    for x in (20, 44):
        d.arc((x - 8, 20, x + 8, 32), 200, 340, fill=(20, 18, 22), width=2); d.ellipse((x - 4, 27, x + 4, 35), fill=(12, 10, 14))
        d.ellipse((x - 9 + (-3 if x < 32 else 3), 37, x + 7 + (-3 if x < 32 else 3), 51), fill=(236, 120, 130))
    d.ellipse((27, 47, 37, 54), fill=(200, 24, 34)); d.line((32, 38, 32, 43), fill=(200, 180, 164), width=1)
    save(aged(im, 64, 64, 0.88, 0.16), name)
