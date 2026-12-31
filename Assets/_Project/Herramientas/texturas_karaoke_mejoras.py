# Paso 84: la pasada del noraebang: texturas a 512 y la decoracion inquietante.
# - Karaoke_Alfombra, Karaoke_Pared, Karaoke_Techo (reemplazan las de texturas_karaoke.py) y Mostrador_Karaoke.
#   La pared ahora mide 2.6 m de alto por textura (toda la altura del local): zocalo de vinilo
#   gastado abajo, varilla dorada y tela acolchada arriba, con nicotina cerca del techo.
# - Poster_1..6: el pasillo como un zootropo. Es la misma cantante inventada (grupo "달안개", "niebla de
#   luna"; cancion "기다림", "La espera") que se va dando vuelta de poster en poster. Poster_Vacio: ya no esta.
# - Fotos_Tablero: seis tiras de fotitos de los mismos amigos; en cada tira, el del fondo esta mas cerca.
# - Planilla_Salas: cuantos entraron y cuantos salieron de cada sala.
# - Libro_Canciones: el libro abierto; despues de la tercera linea es siempre la misma cancion.
# - Calendario_44: un abril de 44 dias.
# - Normas_Local: las reglas de la casa. Empiezan normales.
# - Talisman_Rojo, Manos_Vidrio, Confeti_Piso (con transparencia), Cartel_Garra, Cartel_Cumple.
# Uso: python texturas_karaoke_mejoras.py <carpeta Textures/Edificio>
import sys, os, random, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
R = random.Random(84)
NP = np.random.default_rng(84)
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


def specks(n, size=2, val=0.08, w=S, h=S):
    a = np.zeros((h, w))
    for _ in range(n):
        x, y = R.randrange(w), R.randrange(h)
        a[y:y + size, x:x + size] += R.uniform(-val, val)
    return a


def wrap_blob(img, x, y, r, col, k):
    """Una mancha redonda y blanda que empalma por los 4 lados."""
    dx = np.minimum(np.abs(xx - x), S - np.abs(xx - x)); dy = np.minimum(np.abs(yy - y), S - np.abs(yy - y))
    m = np.clip(1.2 - np.sqrt(dx ** 2 + dy ** 2) / r - 0.5 * (N1 - 0.5), 0, 1) * k
    m = np.minimum(m, k)
    return img * (1 - m[..., None]) + np.array(col) * m[..., None]


N1 = fbm(S, S, 16, 4)

# ---------------------------------------------------------------- alfombra
img = np.zeros((S, S, 3)) + np.array([0.19, 0.09, 0.25])
img *= (0.85 + 0.2 * fbm(S, S, 8, 4))[..., None]
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(30):
    x, y = R.randrange(S), R.randrange(S); kind = R.randrange(5)
    col = R.choice([(44, 176, 182), (214, 184, 46), (206, 64, 146), (110, 90, 210)])
    a0, a1 = R.randrange(360), R.randrange(200, 330)
    for ox in (-S, 0, S):
        for oy in (-S, 0, S):
            X, Y = x + ox, y + oy
            if kind == 0: d.arc((X - 26, Y - 26, X + 26, Y + 26), a0, a0 + a1, fill=col, width=6)
            elif kind == 1: d.line((X - 24, Y + 14, X - 8, Y - 16, X + 8, Y + 14, X + 24, Y - 16), fill=col, width=5)
            elif kind == 2: d.rectangle((X - 9, Y - 9, X + 9, Y + 9), outline=col, width=4)
            elif kind == 3: d.polygon((X, Y - 16, X + 5, Y - 5, X + 16, Y, X + 5, Y + 5, X, Y + 16, X - 5, Y + 5, X - 16, Y, X - 5, Y - 5), fill=col)
            else: d.ellipse((X - 12, Y - 12, X + 12, Y + 12), outline=col, width=4)
a = np.asarray(im).astype(float) / 255
a *= (0.88 + 0.12 * ((xx + yy) % 4 < 2))[..., None]                            # la trama
wear = np.clip((fbm(S, S, 4, 5) - 0.5) * 3, 0, 1)
a = a * (1 - wear[..., None] * 0.4) + np.array([0.16, 0.13, 0.15]) * wear[..., None] * 0.4
for _ in range(5): a = wrap_blob(a, R.randrange(S), R.randrange(S), R.randrange(24, 52), (0.07, 0.04, 0.06), 0.65)   # algo volcado
for _ in range(16):                                                            # quemaduras de cigarrillo
    x, y = R.randrange(6, S - 6), R.randrange(6, S - 6)
    a[y - 3:y + 3, x - 3:x + 3] = [0.03, 0.02, 0.02]; a[y - 1:y + 1, x - 1:x + 1] = [0.25, 0.2, 0.16]
for _ in range(9):                                                             # chicle pisado
    x, y = R.randrange(6, S - 6), R.randrange(6, S - 6); a[y - 4:y + 4, x - 5:x + 5] = a[y - 4:y + 4, x - 5:x + 5] * 0.4 + 0.22
save(to_img(a), "Karaoke_Alfombra")

# ---------------------------------------------------------------- pared (2.6 x 2.6 m)
img = np.zeros((S, S, 3)) + np.array([0.27, 0.2, 0.36])
img *= (0.85 + 0.25 * fbm(S, S, 8, 5))[..., None]
gx, gy = xx % 64, yy % 64
img *= (0.72 + 0.4 * np.sin((gx + 0.5) / 64 * np.pi) * np.sin((gy + 0.5) / 64 * np.pi))[..., None]
img[(gx < 2) | (gy < 2)] *= 0.5
for bx in range(0, S, 64):
    for by in range(0, S, 64):
        ok = R.random() > 0.14                                                  # algun boton falta y queda el hilo
        img[max(0, by - 3):by + 4, max(0, bx - 3):bx + 4] = [0.5, 0.42, 0.3] if ok else [0.05, 0.04, 0.06]
sp = NP.random((S, S)) > 0.9985
img[sp] = [0.75, 0.65, 0.9]
for _ in range(2):                                                             # tajos con la espuma afuera
    x, y = R.randrange(30, S - 60), R.randrange(60, 260); l = R.randrange(18, 40)
    for k in range(l):
        w = int(4 * math.sin(k / l * math.pi)) + 1
        img[y + k, x + k // 3:x + k // 3 + w] = [0.5, 0.43, 0.3]
nic = np.clip(1 - yy / 110, 0, 1) * (0.5 + 0.5 * fbm(S, S, 6, 4))               # nicotina arriba
img = img * (1 - 0.45 * nic[..., None]) + np.array([0.3, 0.22, 0.1]) * 0.45 * nic[..., None]
for _ in range(16):                                                            # chorreaduras
    x = R.randrange(S - 4); y = R.randrange(0, 120); l = R.randrange(60, 220)
    img[y:y + l, x:x + R.randrange(2, 4)] *= 0.72
top = int(S * (1 - 0.95 / 2.6))                                                # el zocalo de vinilo, hasta 0.95 m
low = np.zeros((S, S, 3)) + np.array([0.13, 0.08, 0.15])
low *= (0.8 + 0.35 * fbm(S, S, 8, 5))[..., None]
low[(xx % 128) < 3] *= 0.45
for _ in range(150):                                                           # raspones de zapatos y sillas
    x, y = R.randrange(S - 30), R.randrange(top + 40, S - 2); l = R.randrange(6, 28)
    low[y:y + 1, x:x + l] = low[y:y + 1, x:x + l] * 0.6 + 0.18
grime = np.clip((yy - (S - 70)) / 70, 0, 1) * (0.5 + 0.5 * fbm(S, S, 8, 4))
low *= (1 - 0.6 * grime)[..., None]
img[top:] = low[top:]
img[top - 7:top] = np.array([0.62, 0.48, 0.2]) * (0.6 + 0.6 * fbm(S, S, 16, 3))[top - 7:top][..., None]   # la varilla dorada
img[top:top + 3] *= 0.4
save(to_img(img), "Karaoke_Pared")

# ---------------------------------------------------------------- techo
img = np.zeros((S, S, 3)) + np.array([0.08, 0.075, 0.09])
img *= (0.8 + 0.35 * fbm(S, S, 8, 4))[..., None]
sp = NP.random((S, S)) > 0.997
img[sp] = [0.62, 0.56, 0.78]
for _ in range(3): img = wrap_blob(img, R.randrange(S), R.randrange(S), R.randrange(50, 90), (0.2, 0.14, 0.07), 0.6)      # humedad
img[(xx % 128 < 3) | (yy % 128 < 3)] = [0.17, 0.16, 0.18]
save(to_img(img), "Karaoke_Techo")

# ---------------------------------------------------------------- mostrador: laca bordo rayada
M = 256
img = np.zeros((M, M, 3)) + np.array([0.36, 0.13, 0.12])
grain = fbm(M, M, 4, 6)
img *= (0.75 + 0.45 * grain)[..., None]
my, mx = np.mgrid[0:M, 0:M]
img[(mx % 64) < 2] *= 0.5
for _ in range(70):
    x, y = R.randrange(M - 40), R.randrange(M); l = R.randrange(8, 38)
    img[y, x:x + l] = img[y, x:x + l] * 0.6 + 0.24
img[M - 40:] *= np.linspace(1, 0.45, 40)[:, None, None]
save(to_img(img), "Mostrador_Karaoke")

# ---------------------------------------------------------------- los posters: la cantante que se da vuelta
W, H, K = 128, 192, 4                                                          # se dibuja a 4x y se achica


def singer(d, cx, base, s, ang, last=False):
    """La cantante. 'ang': 180 = de espaldas, 0 = de frente. s = tamaño. Se dibuja con pocas formas."""
    skin, hair, dress, dark = (214, 200, 205), (14, 11, 18), (206, 204, 222), (150, 146, 172)
    a = math.radians(ang); c, sn = math.cos(a), math.sin(a)
    X = lambda v: cx + v * s
    Y = lambda v: base - v * s
    # vestido blanco, campana
    d.polygon([(X(-0.16), Y(1.3)), (X(0.16), Y(1.3)), (X(0.22), Y(0.95)), (X(0.42), Y(0.05)), (X(-0.42), Y(0.05)), (X(-0.22), Y(0.95))], fill=dress)
    for k in (-0.24, -0.08, 0.1, 0.26): d.line((X(k * 0.6), Y(0.9), X(k * 1.35), Y(0.07)), fill=dark, width=max(1, int(s * 0.02)))
    # brazo con el microfono: se ve segun el angulo
    side = 1 if sn >= 0 else -1
    if ang < 120:
        hx = 0.13 * sn * 1.4 + 0.05
        d.line((X(0.2 * side), Y(1.22), X(0.3 * side), Y(0.98), X(hx), Y(1.33)), fill=skin, width=int(s * 0.08), joint="curve")
        d.line((X(hx), Y(1.27), X(hx), Y(1.4)), fill=(60, 60, 66), width=int(s * 0.05))
        d.ellipse((X(hx - 0.045), Y(1.47), X(hx + 0.045), Y(1.38)), fill=(30, 30, 34))
    else:
        d.line((X(-0.19), Y(1.24), X(-0.27), Y(0.75)), fill=skin, width=int(s * 0.075)); d.line((X(0.19), Y(1.24), X(0.27), Y(0.75)), fill=skin, width=int(s * 0.075))
    # pelo largo (atras de la cara)
    d.rounded_rectangle((X(-0.21), Y(1.8), X(0.21), Y(1.02 if ang > 60 else 1.12)), radius=int(s * 0.17), fill=hair)
    # la cara: se corre y se angosta con el angulo
    if c > -0.45:
        fw = 0.15 * max(0.18, (c + 0.45) / 1.45); fx = 0.13 * sn
        d.ellipse((X(fx - fw), Y(1.73), X(fx + fw), Y(1.36)), fill=skin)
        if ang < 70:
            for e in (-0.42, 0.42):                                            # ojos cerrados... o no
                ex = fx + e * fw
                if last: d.ellipse((X(ex - 0.034), Y(1.6), X(ex + 0.034), Y(1.5)), fill=(6, 4, 8))
                else: d.line((X(ex - 0.028), Y(1.555), X(ex + 0.028), Y(1.545)), fill=(40, 26, 36), width=max(1, int(s * 0.014)))
            if last:
                d.ellipse((X(fx - 0.05), Y(1.485), X(fx + 0.05), Y(1.37)), fill=(6, 3, 6))        # la boca, demasiado abierta
                for e in (-0.42, 0.42):                                        # lo negro que baja de los ojos
                    d.line((X(fx + e * fw), Y(1.52), X(fx + e * fw * 1.05), Y(1.3)), fill=(20, 14, 22), width=max(1, int(s * 0.018)))
            else: d.ellipse((X(fx - 0.022), Y(1.45), X(fx + 0.022), Y(1.42)), fill=(120, 50, 66))
        d.pieslice((X(-0.21), Y(1.82), X(0.21), Y(1.48)), 180, 360, fill=hair)                    # el flequillo
        d.rectangle((X(fx - fw), Y(1.66), X(fx + fw), Y(1.62)), fill=hair)


def poster(name, ang=None, s=0.36, last=False):
    im = Image.new("RGB", (W * K, H * K)); d = ImageDraw.Draw(im)
    for y in range(H * K):
        g = y / (H * K); d.line((0, y, W * K, y), fill=(int(24 + 60 * g), int(18 + 24 * g), int(66 + 60 * g)))
    d.ellipse((W * K * 0.16, H * K * 0.17, W * K * 0.84, H * K * 0.17 + W * K * 0.68), fill=(226, 214, 190))   # la luna
    d.ellipse((W * K * 0.3, H * K * 0.26, W * K * 0.42, H * K * 0.34), fill=(206, 192, 168)); d.ellipse((W * K * 0.55, H * K * 0.36, W * K * 0.73, H * K * 0.46), fill=(208, 194, 170))
    base = H * K * 0.84
    if ang is not None: singer(d, W * K * 0.5, base + (s - 0.36) * W * K * 1.35, s * W * K * 1.25, ang, last)
    else:                                                                      # solo el pie del microfono, y nadie
        d.line((W * K * 0.5, base, W * K * 0.5, base - 210), fill=(46, 44, 54), width=8); d.ellipse((W * K * 0.42, base - 8, W * K * 0.58, base + 10), fill=(46, 44, 54))
        d.line((W * K * 0.5, base - 210, W * K * 0.55, base - 236), fill=(46, 44, 54), width=8); d.ellipse((W * K * 0.53, base - 262, W * K * 0.6, base - 226), fill=(24, 22, 28))
    a = np.asarray(im.resize((W, H), Image.BOX)).astype(float) / 255
    fog = np.clip((np.arange(H) / H - 0.72) * 5, 0, 1)[:, None] * (0.45 + 0.6 * fbm(W, H, 4, 4))   # la niebla de abajo
    a = a * (1 - fog[..., None] * 0.7) + np.array([0.62, 0.56, 0.72]) * fog[..., None] * 0.7
    im = to_img(a); d = ImageDraw.Draw(im)
    d.text((W // 2, 17), "달안개", font=font(CJK, 24), fill=(250, 240, 250), anchor="mm")
    d.text((W // 2, 170), "기다림", font=font(CJK, 17), fill=(255, 214, 120), anchor="mm")
    d.text((W // 2, 184), "SINGLE · 4444", font=font(LAT, 8), fill=(240, 236, 246), anchor="mm")
    a = np.asarray(im).astype(float) / 255
    a *= (0.8 + 0.25 * fbm(W, H, 4, 5))[..., None]
    for fx in (W // 2,): a[:, fx:fx + 1] *= 0.75                                 # el doblez
    a[H // 2:H // 2 + 1] *= 0.8
    for (x, y) in ((0, 0), (W - 14, 0), (0, H - 10), (W - 14, H - 10)): a[y:y + 10, x:x + 14] = a[y:y + 10, x:x + 14] * 0.5 + np.array([0.7, 0.66, 0.5]) * 0.5   # la cinta
    for _ in range(3):                                                         # un pedacito arrancado
        x, y = R.randrange(W - 12), R.choice((0, H - 6)); a[y:y + R.randrange(3, 7), x:x + R.randrange(5, 14)] = [0.5, 0.47, 0.44]
    save(to_img(a), name)


for i, (ang, s) in enumerate([(180, 0.36), (128, 0.39), (90, 0.43), (52, 0.48), (22, 0.55), (0, 0.72)]):
    poster("Poster_%d" % (i + 1), ang, s, last=(i == 5))
poster("Poster_Vacio")

# ---------------------------------------------------------------- las fotitos: seis tiras de cuatro
im = Image.new("RGB", (384, 288), (120, 84, 52)); d = ImageDraw.Draw(im)
cork = np.asarray(im).astype(float) / 255 * (0.75 + 0.5 * NP.random((288, 384)))[..., None]
im = to_img(cork); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 383, 287), outline=(60, 38, 22), width=6)
FRIENDS = [((226, 120, 120), 0), ((120, 170, 226), 1), ((236, 206, 110), 2), ((150, 210, 150), 3)]
for strip in range(6):
    x0 = 14 + strip * 61; y0 = 30 + R.randrange(-6, 7)
    d.rectangle((x0, y0, x0 + 50, y0 + 236), fill=(238, 236, 232))
    for cut in range(4):
        cx0, cy0 = x0 + 4, y0 + 5 + cut * 54
        cell = Image.new("RGB", (42, 50), [(206, 188, 220), (190, 214, 226), (232, 206, 196), (200, 220, 196), (214, 206, 180), (150, 140, 160)][strip])
        c = ImageDraw.Draw(cell)
        n = strip * 4 + cut                                                    # 0..23: cuanto se acerco el del fondo
        h = 12 + n * 1.35; gx0 = 33 - n * 0.55
        c.ellipse((gx0 - h * 0.2, 50 - h * 1.15 - 6, gx0 + h * 0.2, 50 - h * 0.7 - 6), fill=(18, 14, 20))
        c.polygon((gx0 - h * 0.32, 50, gx0 - h * 0.18, 50 - h * 0.76 - 4, gx0 + h * 0.18, 50 - h * 0.76 - 4, gx0 + h * 0.32, 50), fill=(18, 14, 20))
        if strip < 5:                                                          # los amigos: cada vez menos
            alive = [f for f in FRIENDS if f[1] < 4 - max(0, strip - 2)]
            for (col, k) in alive:
                fx = 7 + k * 9.5; fy = 30 + (k % 2) * 3 + R.randrange(-1, 2)
                c.rectangle((fx - 5, fy + 6, fx + 5, 50), fill=col)
                c.ellipse((fx - 5, fy - 6, fx + 5, fy + 6), fill=(232, 200, 176)); c.pieslice((fx - 5.5, fy - 7, fx + 5.5, fy + 4), 180, 360, fill=(40, 28, 24))
                c.point((fx - 2, fy + 1), fill=(20, 16, 16)); c.point((fx + 2, fy + 1), fill=(20, 16, 16)); c.line((fx - 2, fy + 4, fx + 2, fy + 4), fill=(150, 50, 50))
        im.paste(cell, (cx0, cy0))
    d.text((x0 + 25, y0 + 229), ["10.31", "11.07", "11.14", "11.21", "11.28", "12.05"][strip], font=font(LAT, 9), fill=(90, 80, 90), anchor="mm")
    d.ellipse((x0 + 21, y0 - 6, x0 + 29, y0 + 2), fill=R.choice([(200, 40, 40), (40, 90, 200), (220, 180, 40)]))
d.rectangle((110, 3, 274, 24), fill=(244, 226, 120)); d.text((192, 13), "추억 · RECUERDOS", font=font(CJK, 14), fill=(60, 40, 40), anchor="mm")
save(im, "Fotos_Tablero")

# ---------------------------------------------------------------- la planilla de la noche (pizarra blanca)
im = Image.new("RGB", (320, 240), (226, 228, 226)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 319, 239), outline=(120, 122, 126), width=7)
blue, red = (34, 50, 130), (190, 26, 26)
for x, (kr, es) in zip((62, 162, 262), (("방", "SALA"), ("입장", "ENTRARON"), ("퇴장", "SALIERON"))):
    d.text((x, 26), kr, font=font(CJK, 18), fill=blue, anchor="mm"); d.text((x, 44), es, font=font(LAT, 10), fill=blue, anchor="mm")
d.line((14, 56, 306, 56), fill=blue, width=2)
for k, row in enumerate([("1", "3", "3"), ("2", "2", "2"), ("3", "4", "4"), ("4", "1", ""), ("5", "4", "5"), ("6", "2", "2")]):
    y = 72 + k * 27
    for x, t in zip((62, 162, 262), row): d.text((x + R.randrange(-3, 4), y + R.randrange(-2, 3)), t, font=font(CJK, 22), fill=blue, anchor="mm")
    if row[0] == "4":
        for q in range(5): d.line((20 + R.randrange(8), y - 9 + q * 4, 300 - R.randrange(8), y - 7 + q * 4 + R.randrange(-3, 4)), fill=red, width=2)
    if row[0] == "5":
        for q in range(3): d.ellipse((242 - q, y - 15 - q, 283 + q * 2, y + 13 + q), outline=red, width=1)
        d.text((299, y - 2), "?", font=font(LAT, 18), fill=red, anchor="mm")
a = np.asarray(im).astype(float) / 255 * (0.85 + 0.2 * fbm(320, 240, 3, 4))[..., None]
save(to_img(a), "Planilla_Salas")

# ---------------------------------------------------------------- el libro de canciones, abierto
im = Image.new("RGB", (320, 224), (232, 226, 208)); d = ImageDraw.Draw(im)
rows = [("1021", "봄비 오는 역"), ("2210", "마지막 버스"), ("3307", "여름 창문")] + [("4444", "기다림")] * 19
for k, (num, title) in enumerate(rows):
    page = 0 if k < 11 else 1; y = 22 + (k % 11) * 18; x = 12 + page * 160
    col = (30, 28, 34) if k < 3 else (30 + min(150, k * 8), 28, 34)
    d.text((x, y), num, font=font(LAT, 11), fill=col, anchor="lm"); d.text((x + 46, y), title, font=font(CJK, 13), fill=col, anchor="lm")
    d.line((x, y + 9, x + 136, y + 9), fill=(196, 188, 170))
a = np.asarray(im).astype(float) / 255
sh = 1 - 0.5 * np.exp(-np.abs(np.arange(320) - 160) / 9.0); a *= sh[None, :, None]
a *= (0.82 + 0.22 * fbm(320, 224, 4, 5))[..., None]
save(to_img(a), "Libro_Canciones")

# ---------------------------------------------------------------- un abril de 44 dias
im = Image.new("RGB", (192, 256), (238, 234, 222)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 191, 46), fill=(170, 34, 34)); d.text((96, 23), "4월 · ABRIL", font=font(CJK, 22), fill=(250, 240, 230), anchor="mm")
for k, t in enumerate("일월화수목금토"): d.text((18 + k * 26, 60), t, font=font(CJK, 12), fill=(170, 34, 34) if k == 0 else (50, 50, 60), anchor="mm")
for day in range(1, 45):
    c, r = (day + 2) % 7, (day + 2) // 7
    x, y = 18 + c * 26, 82 + r * 25
    d.text((x, y), str(day), font=font(LAT, 12), fill=(170, 34, 34) if c == 0 else (50, 50, 60), anchor="mm")
    if day < 44:
        d.line((x - 9, y - 8, x + 9, y + 8), fill=(40, 40, 120), width=1); d.line((x - 9, y + 8, x + 9, y - 8), fill=(40, 40, 120), width=1)
    else: d.ellipse((x - 12, y - 11, x + 12, y + 11), outline=(200, 20, 20), width=2)
a = np.asarray(im).astype(float) / 255 * (0.82 + 0.22 * fbm(192, 256, 4, 5))[..., None]
save(to_img(a), "Calendario_44")

# ---------------------------------------------------------------- las normas del local
im = Image.new("RGB", (288, 352), (236, 232, 220)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 287, 351), outline=(60, 40, 90), width=6); d.rectangle((6, 6, 281, 54), fill=(60, 40, 90))
d.text((144, 20), "이용 수칙", font=font(CJK, 20), fill=(250, 236, 200), anchor="mm"); d.text((144, 42), "NORMAS DEL LOCAL", font=font(LAT, 13), fill=(250, 236, 200), anchor="mm")
RULES = [["Máximo seis personas", "por sala."], ["No entre a cantar solo."], ["La sala 4 está vacía."], ["Si la sala 4 pide un tema,", "no lo cargue."],
         ["Si alguien más canta con", "usted, no corte la canción."], ["Cuente a los suyos", "antes de salir."]]
y = 78
for k, rule in enumerate(RULES):
    d.text((18, y), str(k + 1) + ".", font=font(LAT, 15), fill=(170, 30, 40) if k >= 2 else (40, 36, 60), anchor="lm")
    for line in rule: d.text((44, y), line, font=font(LAT, 14), fill=(40, 36, 60), anchor="lm"); y += 19
    y += 17
a = np.asarray(im).astype(float) / 255 * (0.8 + 0.25 * fbm(288, 352, 4, 5))[..., None]
save(to_img(a), "Normas_Local")

# ---------------------------------------------------------------- calcos con transparencia
# talisman (부적): papel amarillo con trazos rojos INVENTADOS (no es un texto real)
im = Image.new("RGBA", (64, 160), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rectangle((3, 2, 60, 157), fill=(214, 178, 70, 255))
r = (176, 26, 20, 255)
d.line((32, 10, 32, 150), fill=r, width=3)
for y in range(18, 146, 16):
    w = R.randrange(10, 24); d.arc((32 - w, y - 8, 32 + w, y + 10), R.choice((0, 180)), R.choice((0, 180)) + 180, fill=r, width=3)
    if R.random() > 0.5: d.rectangle((32 - w // 2, y, 32 + w // 2, y + 7), outline=r, width=2)
d.ellipse((18, 60, 46, 88), outline=r, width=3); d.ellipse((28, 70, 36, 78), fill=r)
a = np.asarray(im).astype(float) / 255
a[..., :3] *= (0.75 + 0.35 * fbm(64, 160, 4, 4))[..., None]
save(Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8), "RGBA"), "Talisman_Rojo")


def hand(d, x, y, s, rot, col, right=True):
    """Una mano abierta apoyada: palma y cinco dedos."""
    def pt(u, v):
        if not right: u = -u
        c, q = math.cos(rot), math.sin(rot)
        return (x + (u * c - v * q) * s, y + (u * q + v * c) * s)
    px, py = pt(0, 0); d.ellipse((px - 9 * s, py - 10 * s, px + 9 * s, py + 10 * s), fill=col)
    for (u0, v0, u1, v1) in ((-7, -6, -9, -22), (-2.5, -9, -3, -27), (2.5, -9, 3.5, -26), (7, -6, 10, -20), (8, 2, 17, -7)):
        a, b = pt(u0, v0), pt(u1, v1); d.line((a, b), fill=col, width=int(4.6 * s)); d.ellipse((b[0] - 2.3 * s, b[1] - 2.3 * s, b[0] + 2.3 * s, b[1] + 2.3 * s), fill=col)


# las manos del lado de adentro del vidrio de la 4 (0.8 x 1.92 m): una llega casi hasta arriba
im = Image.new("RGBA", (128, 307), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
c = (214, 220, 232)
hand(d, 40, 130, 0.95, -0.15, c + (190,), False); hand(d, 88, 126, 0.95, 0.12, c + (190,))
hand(d, 86, 30, 1.0, 0.25, c + (150,))
hand(d, 30, 232, 0.6, -0.3, c + (170,), False); hand(d, 60, 240, 0.6, 0.2, c + (170,))
hand(d, 96, 196, 0.95, 0.5, c + (120,))
a = np.asarray(im).astype(float)
for (x0, x1, y0) in ((30, 50, 138), (78, 98, 134), (76, 96, 40)):               # se arrastraron para abajo
    for k in range(70):
        a[y0 + k, x0:x1, :3] = c; a[y0 + k, x0:x1, 3] = np.maximum(a[y0 + k, x0:x1, 3], (90 - k * 1.25) * (NP.random(x1 - x0) > 0.35))
a[..., 3] *= 0.65 + 0.5 * fbm(128, 307, 6, 4)
save(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), "Manos_Vidrio")

im = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for _ in range(110):
    x, y = R.gauss(128, 52), R.gauss(128, 52); w, h = R.randrange(2, 6), R.randrange(2, 4)
    d.rectangle((x, y, x + w, y + h), fill=R.choice([(230, 70, 120), (240, 200, 70), (80, 190, 220), (230, 230, 236), (150, 110, 220)]) + (255,))
for _ in range(3):                                                             # serpentinas
    x, y = R.randrange(60, 190), R.randrange(60, 190); pts = [(x + k * 5, y + 9 * math.sin(k * 0.9)) for k in range(12)]
    d.line(pts, fill=R.choice([(230, 70, 120), (80, 190, 220), (240, 200, 70)]) + (255,), width=3)
save(im, "Confeti_Piso")

# ---------------------------------------------------------------- carteles
im = Image.new("RGB", (256, 80), (40, 10, 46)); d = ImageDraw.Draw(im)
d.rounded_rectangle((3, 3, 252, 76), 12, outline=(255, 190, 70), width=4)
d.text((128, 30), "인형뽑기", font=font(CJK, 32), fill=(255, 140, 190), anchor="mm"); d.text((128, 62), "SACÁ UN AMIGO · 500원", font=font(CJK, 13), fill=(255, 230, 140), anchor="mm")
save(im, "Cartel_Garra")
im = Image.new("RGB", (384, 56), (236, 228, 214)); d = ImageDraw.Draw(im)
for k in range(12): d.rectangle((k * 32, 0, k * 32 + 31, 55), fill=[(226, 96, 130), (244, 208, 96), (110, 190, 214)][k % 3])
d.text((192, 20), "생 일  축 하 해", font=font(CJK, 26), fill=(255, 255, 255), anchor="mm", stroke_width=2, stroke_fill=(70, 30, 60)); d.text((192, 45), "FELIZ CUMPLE", font=font(LAT, 13), fill=(70, 30, 60), anchor="mm")
a = np.asarray(im).astype(float) / 255 * (0.82 + 0.22 * fbm(384, 56, 3, 4))[..., None]
save(to_img(a), "Cartel_Cumple")
