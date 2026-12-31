# Paso 89: el hilo de la remera amarilla.
# - Pie_Izq, Pie_Der (oscuros, para pisos claros) y Pie_Izq_Brillo, Pie_Der_Brillo (el agua brilla, para pisos
#   oscuros): una pisada descalza y chiquita, con alfa. Pie_Punta_Izq / Der: en puntas de pie.
# - Manitos: dos manos chicas apoyadas en un vidrio empañado.
# - Paint_Dibujo: un dibujo hecho en el Paint (그림판) del PC bang: un edificio, lluvia y dos personas de la mano.
# - Rayuela: hecha con tiza. Falta el numero 4.
# - Tambor_Remera: el ojo de la secadora con la remerita adentro (sobre Horneado_TamborVacio.png).
# - Chapita: la placa cosida a la remera. Como las maigo-fuda (迷子札), las placas con el nombre que llevaban los
#   chicos en el Japon de Edo por si se perdian (hay decenas en el Museo Edo-Tokyo).
# - Pececito: el pez de la pileta de la feria.
# Uso: python texturas_remera.py <carpeta Textures/Edificio>
import sys, os, random, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1]
R = random.Random(89)
NP = np.random.default_rng(89)
CJK = "/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc"
LAT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
HAND = "/usr/share/fonts/truetype/google-fonts/ofl/comicrelief/ComicRelief-Bold.ttf"
if not os.path.exists(HAND): HAND = LAT


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))
    print(name, im.size)


def noise(w, h, cell):
    a = NP.random((h // cell + 2, w // cell + 2)) * 255
    im = Image.fromarray(a.astype(np.uint8)).resize((w + cell, h + cell), Image.BICUBIC).crop((0, 0, w, h))
    return np.asarray(im).astype(float) / 255


# ---- las pisadas: 32 x 64, los dedos hacia arriba. K = se dibuja grande y se achica
def foot(left, tip):
    K = 8; W, H = 32 * K, 64 * K
    m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m)
    s = lambda x: x * K if left else W - x * K                              # la derecha es el espejo
    def blob(x, y, rx, ry): d.ellipse((min(s(x - rx), s(x + rx)), (y - ry) * K, max(s(x - rx), s(x + rx)), (y + ry) * K), fill=255)
    blob(16, 25, 9.5, 7.5)                                                  # la almohadilla
    if not tip:
        blob(15, 52, 6.5, 7.5)                                              # el talon
        d.polygon([(s(8.5), 27 * K), (s(9.5), 40 * K), (s(9), 52 * K), (s(17), 52 * K), (s(16.5), 40 * K), (s(22), 27 * K)], fill=255)   # el borde de afuera
    for x, y, r in ((23.5, 11.5, 3.6), (18, 9.5, 2.5), (13.8, 10.5, 2.3), (10, 13, 2.1), (6.8, 16.5, 1.9)): blob(x, y, r, r * 1.15)       # el dedo gordo va adentro
    a = np.asarray(m.resize((32, 64), Image.BOX)).astype(float) / 255
    return a * (0.72 + 0.4 * noise(32, 64, 6))


for left in (True, False):
    side = "Izq" if left else "Der"
    for tip in (False, True):
        a = np.clip(foot(left, tip), 0, 1)
        for bright in (False, True):
            im = np.zeros((64, 32, 4))
            if bright:                                                      # el agua sobre un piso oscuro: el borde brilla
                edge = a - np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))).astype(float) / 255
                im[..., :3] = np.array([150, 172, 190]) + 70 * edge[..., None]; im[..., 3] = 255 * np.clip(a * 0.42 + edge * 0.5, 0, 0.85)
            else:
                im[..., :3] = (24, 26, 30); im[..., 3] = 255 * np.clip(a * 0.72, 0, 0.8)
            save(Image.fromarray(np.clip(im, 0, 255).astype(np.uint8), "RGBA"), "Pie_" + ("Punta_" if tip else "") + side + ("_Brillo" if bright else ""))

# ---- las manitos en el vidrio: el vaho del aliento y dos manos que lo borraron
W, H = 160, 128
yy, xx = np.mgrid[0:H, 0:W]
fog = np.clip(1.25 - np.hypot((xx - 80) / 62, (yy - 40) / 44), 0, 1) ** 0.8 * (0.6 + 0.6 * noise(W, H, 16))
K = 6; m = Image.new("L", (W * K, H * K), 0); d = ImageDraw.Draw(m)
for cx, sg, rot in ((42, 1, -8), (117, -1, 10)):
    h = Image.new("L", (64 * K, 64 * K), 0); q = ImageDraw.Draw(h)
    q.ellipse((22 * K, 30 * K, 42 * K, 50 * K), fill=255)
    for ang, l in ((-26, 19), (-8, 22), (9, 21), (26, 17)):
        a = math.radians(ang); x0, y0 = 32 + 8 * math.sin(a), 38 - 6 * math.cos(a)
        q.line((x0 * K, y0 * K, (32 + l * 1.1 * math.sin(a) + 4 * math.sin(a)) * K, (38 - l * 1.05 * math.cos(a)) * K), fill=255, width=int(4.6 * K))
        q.ellipse(((32 + (l * 1.1 + 4) * math.sin(a) - 2.4) * K, (38 - l * 1.05 * math.cos(a) - 2.4) * K, (32 + (l * 1.1 + 4) * math.sin(a) + 2.4) * K, (38 - l * 1.05 * math.cos(a) + 2.4) * K), fill=255)
    tx = 32 + sg * 15; q.line(((32 + sg * 5) * K, 42 * K, tx * K, 35 * K), fill=255, width=int(5 * K)); q.ellipse(((tx - 2.6) * K, 32.4 * K, (tx + 2.6) * K, 37.6 * K), fill=255)
    h = h.rotate(rot, resample=Image.BICUBIC).resize((96 * K, 96 * K), Image.BICUBIC); m.paste(255, ((cx - 48) * K, 28 * K), h)
hand = np.asarray(m.resize((W, H), Image.BOX)).astype(float) / 255
drip = np.zeros((H, W))
for x in (33, 42, 50, 108, 117, 125): drip[102:102 + R.randrange(8, 24), x:x + 2] = 0.5
alpha = np.clip(fog * 0.34 + hand * (0.55 + 0.4 * noise(W, H, 5)) + drip, 0, 0.92)
im = np.zeros((H, W, 4)); im[..., :3] = (214, 224, 230); im[..., 3] = 255 * alpha
save(Image.fromarray(im.astype(np.uint8), "RGBA"), "Manitos")

# ---- el dibujo del Paint
W, H = 384, 216
im = Image.new("RGB", (W, H), (192, 192, 196)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, W, 15), fill=(20, 52, 140)); d.text((6, 7), "제목 없음 - 그림판", font=ImageFont.truetype(CJK, 11, index=1), fill=(255, 255, 255), anchor="lm")
d.rectangle((W - 15, 3, W - 5, 12), fill=(192, 192, 196)); d.text((W - 10, 7), "x", font=ImageFont.truetype(LAT, 9), fill=(0, 0, 0), anchor="mm")
for k in range(8): d.rectangle((5 + (k % 2) * 13, 24 + (k // 2) * 13, 16 + (k % 2) * 13, 35 + (k // 2) * 13), outline=(110, 110, 114))
pal = [(0, 0, 0), (255, 255, 255), (120, 120, 120), (190, 30, 30), (250, 210, 30), (40, 140, 60), (40, 90, 200), (150, 60, 160), (240, 130, 40), (120, 200, 230)]
for k, c in enumerate(pal): d.rectangle((40 + k * 14, H - 15, 51 + k * 14, H - 4), fill=c, outline=(80, 80, 84))
d.rectangle((36, 20, W - 6, H - 20), fill=(255, 255, 255))


def mouse(pts, c, w):                                                       # una linea hecha con el mouse: tiembla
    out = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(2, int(math.hypot(x1 - x0, y1 - y0) / 6))
        out += [(x0 + (x1 - x0) * t / n + R.uniform(-1.1, 1.1), y0 + (y1 - y0) * t / n + R.uniform(-1.1, 1.1)) for t in range(n)]
    out.append(pts[-1]); d.line(out, fill=c, width=w)


def circle(cx, cy, r, c, w): mouse([(cx + r * math.cos(a / 9 * math.tau), cy + r * math.sin(a / 9 * math.tau)) for a in range(10)], c, w)


for k in range(46):                                                         # la lluvia
    x, y = R.randrange(44, W - 14), R.randrange(24, 150); mouse([(x, y), (x - 3, y + R.randrange(7, 13))], (90, 140, 220), 1)
mouse([(262, 178), (262, 44), (352, 44), (352, 178)], (70, 70, 74), 3)       # el edificio, con una ventana prendida
for r_ in range(4):
    for c_ in range(3):
        x, y = 272 + c_ * 26, 54 + r_ * 30; lit = r_ == 0 and c_ == 1
        if lit: d.rectangle((x, y, x + 16, y + 17), fill=(250, 210, 30))
        mouse([(x, y), (x + 16, y), (x + 16, y + 17), (x, y + 17), (x, y)], (70, 70, 74), 2)
d.text((309, 38), "4", font=ImageFont.truetype(HAND, 17), fill=(190, 30, 30), anchor="mm")
mouse([(40, 180), (W - 10, 180)], (40, 140, 60), 3)
circle(120, 84, 15, (20, 20, 24), 3); mouse([(120, 99), (120, 142), (106, 178)], (20, 20, 24), 3); mouse([(120, 142), (134, 178)], (20, 20, 24), 3)   # el grande
mouse([(120, 110), (100, 130)], (20, 20, 24), 3); mouse([(120, 110), (149, 141)], (20, 20, 24), 3)
circle(174, 128, 11, (20, 20, 24), 3); d.polygon([(163, 141), (185, 141), (188, 163), (160, 163)], fill=(250, 210, 30))                              # el chico
mouse([(168, 163), (166, 179)], (20, 20, 24), 3); mouse([(180, 163), (182, 179)], (20, 20, 24), 3); mouse([(164, 145), (149, 141)], (20, 20, 24), 3); mouse([(185, 145), (196, 158)], (20, 20, 24), 3)
for x in (170, 178): d.rectangle((x, 126, x + 1, 128), fill=(20, 20, 24))
mouse([(169, 132), (174, 135), (179, 132)], (190, 30, 30), 2)
save(im, "Paint_Dibujo")

# ---- la rayuela de tiza: 160 x 640, la TIERRA abajo y el CIELO arriba (4.6 m: 7 filas de 57 cm y el cielo)
W, H = 160, 640
ink = Image.new("L", (W, H), 0); d = ImageDraw.Draw(ink); f = ImageFont.truetype(HAND, 40)
ROW = 80


def chalk(p, w=5):
    out = []
    for (x0, y0), (x1, y1) in zip(p, p[1:]):
        n = max(2, int(math.hypot(x1 - x0, y1 - y0) / 14)); out += [(x0 + (x1 - x0) * t / n + R.uniform(-1.5, 1.5), y0 + (y1 - y0) * t / n + R.uniform(-1.5, 1.5)) for t in range(n)]
    out.append(p[-1]); d.line(out, fill=255, width=w)


def box(x0, y0, x1, y1, t):
    chalk([(x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0)])
    if t: d.text(((x0 + x1) / 2, (y0 + y1) / 2), t, font=f, fill=235, anchor="mm")


rows = ["1", "23", "_", "56", "7", "89"]                                      # el 4 no tiene numero
for k, r_ in enumerate(rows):
    y1 = H - 40 - k * ROW; y0 = y1 - ROW
    if len(r_) == 1: box(42, y0, 118, y1, "" if r_ == "_" else r_)
    else: box(6, y0, 80, y1, r_[0]); box(80, y0, 154, y1, r_[1])
top = H - 40 - len(rows) * ROW
chalk([(6, top)] + [(80 - 74 * math.cos(a), top - 104 * math.sin(a)) for a in np.linspace(0.12, math.pi - 0.12, 12)] + [(154, top)])
d.text((80, top - 46), "CIELO", font=ImageFont.truetype(HAND, 34), fill=235, anchor="mm"); d.text((80, H - 19), "TIERRA", font=ImageFont.truetype(HAND, 26), fill=210, anchor="mm")
a = np.asarray(ink).astype(float) / 255 * (0.35 + 0.95 * noise(W, H, 3)) * (0.6 + 0.6 * noise(W, H, 40))
im = np.zeros((H, W, 4)); im[..., :3] = (238, 236, 228); im[..., 3] = 255 * np.clip(a, 0, 0.92)
save(Image.fromarray(im.astype(np.uint8), "RGBA"), "Rayuela")

# ---- el ojo de la secadora, con la remerita adentro
base = Image.open(os.path.join(OUT, "Horneado_TamborVacio.png")).convert("RGB"); S = base.width; K = 4
sh = Image.new("RGBA", (S * K, S * K), (0, 0, 0, 0)); d = ImageDraw.Draw(sh); y = (232, 196, 52)
P = lambda *p: [((64 + q[0]) * K, (78 + q[1]) * K) for q in p]
d.polygon(P((-20, -16), (-8, -20), (0, -15), (9, -21), (21, -15), (37, 2), (27, 11), (19, 3), (21, 25), (2, 29), (-19, 24), (-17, 2), (-28, 9), (-36, -2)), fill=(*y, 255))
d.polygon(P((-8, -20), (0, -15), (9, -21), (6, -12), (-5, -12)), fill=(150, 118, 20, 255))
for q in (((-14, 4), (-6, 14), (-12, 23)), ((4, -4), (10, 10), (5, 26)), ((-4, -10), (2, 2), (-2, 12))): d.line(P(*q), fill=(178, 142, 28, 255), width=2 * K)
d.ellipse((*P((12, 14))[0], *P((18, 21))[0]), fill=(205, 170, 90, 255))        # la chapita, que brilla
sh = sh.rotate(24, resample=Image.BICUBIC, center=(64 * K, 78 * K)).resize((S, S), Image.BOX)
arr = np.asarray(base).astype(float); s_ = np.asarray(sh).astype(float); al = s_[..., 3:] / 255
arr = np.clip(arr * 1.25, 0, 255) * (1 - al) + s_[..., :3] * al
save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "Tambor_Remera")

# ---- la chapita: laton gastado, grabada. Arriba 迷子札 (maigo-fuda); abajo, a mano
W, H = 192, 240
yy, xx = np.mgrid[0:H, 0:W]
b = np.zeros((H, W, 3)) + np.array([176, 142, 78]); b *= (0.72 + 0.34 * noise(W, H, 30) + 0.18 * noise(W, H, 4))[..., None]
b *= (1.12 - 0.3 * np.hypot((xx - 70) / 190, (yy - 60) / 260))[..., None]
im = Image.fromarray(np.clip(b, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
for _ in range(60): x, y0 = R.randrange(W), R.randrange(H); a = R.uniform(0, 6.28); l = R.randrange(6, 26); d.line((x, y0, x + l * math.cos(a), y0 + l * math.sin(a)), fill=(206, 176, 112) if R.random() < 0.5 else (124, 96, 48))
dark, lite = (58, 42, 20), (222, 192, 126)


def grab(xy, t, f, sp=0):
    for o, c in ((1.6, lite), (0, dark)): d.multiline_text((xy[0] + o, xy[1] + o), t, font=f, fill=c, anchor="mm", align="center", spacing=sp)


for o, c in ((1, lite), (0, dark)): d.rounded_rectangle((10 + o, 10 + o, W - 11 + o, H - 11 + o), 14, outline=c, width=3)
d.ellipse((86, 18, 106, 38), fill=(26, 20, 12), outline=lite, width=2)
grab((96, 62), "迷子札", ImageFont.truetype(CJK, 30, index=0))
d.line((34, 84, 158, 84), fill=dark, width=2)
grab((96, 124), "SI ME\nPIERDO", ImageFont.truetype(HAND, 34), 2)
grab((96, 191), "4 B", ImageFont.truetype(HAND, 56))
save(im, "Chapita")

# ---- el pececito naranja (visto de arriba), con alfa
K = 6; m = Image.new("RGBA", (64 * K, 32 * K), (0, 0, 0, 0)); d = ImageDraw.Draw(m)
d.polygon([(6 * K, 6 * K), (22 * K, 16 * K), (6 * K, 26 * K), (11 * K, 16 * K)], fill=(250, 150, 70, 235)); d.polygon([(34 * K, 9 * K), (28 * K, 3 * K), (42 * K, 9 * K)], fill=(250, 150, 70, 220)); d.polygon([(34 * K, 23 * K), (28 * K, 29 * K), (42 * K, 23 * K)], fill=(250, 150, 70, 220))
d.ellipse((17 * K, 9 * K, 57 * K, 23 * K), fill=(238, 96, 30, 255)); d.ellipse((26 * K, 12 * K, 44 * K, 20 * K), fill=(255, 176, 110, 255))
for y0 in (10.5, 19.5): d.ellipse((49 * K, y0 * K, 52 * K, (y0 + 3) * K), fill=(15, 12, 12, 255))
save(m.resize((64, 32), Image.BOX), "Pececito")
