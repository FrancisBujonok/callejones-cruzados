# Paso 57: texturas del edificio del capitulo 3 (prototipo). Chicas y con ruido, como el resto del juego.
# Uso: python texturas_edificio.py <carpeta Textures/Edificio>
# Letras: Noto Sans CJK (chino, japones y coreano) y DejaVu (latino, para el vietnamita).
import sys, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = sys.argv[1]
R = random.Random(57)
CJK = "/usr/share/fonts/opentype/noto/NotoSansCJK-Black.ttc"
LAT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

def font(path, size, index=0):
    try: return ImageFont.truetype(path, size, index=index)
    except Exception: return ImageFont.truetype(LAT, size)

def jitter(c, a):
    """Mas claro o mas oscuro, sin cambiar el color (si no, el azulejo sale de colores)."""
    k = R.randint(-a, a)
    return tuple(max(0, min(255, v + k + R.randint(-2, 2))) for v in c)

def save(im, name): im.save(OUT + "/" + name + ".png"); print(name, im.size)

def grime(im, amount=0.35, streaks=True):
    """Mugre: manchas suaves y chorreaduras hacia abajo."""
    w, h = im.size
    g = Image.new("L", (w, h), 0); d = ImageDraw.Draw(g)
    for _ in range(int(14 * amount * 3)):
        x, y, r = R.randint(0, w), R.randint(0, h), R.randint(4, w // 5)
        d.ellipse((x - r, y - r, x + r, y + r), fill=R.randint(20, 70))
    if streaks:
        for _ in range(int(10 * amount * 3)):
            x = R.randint(0, w); y = R.randint(0, h // 2); l = R.randint(h // 6, h // 2)
            d.line((x, y, x + R.randint(-2, 2), y + l), fill=R.randint(30, 80), width=R.randint(1, 3))
    g = g.filter(ImageFilter.GaussianBlur(3))
    dark = Image.new("RGB", (w, h), (70, 62, 48))
    return Image.composite(dark, im, g.point(lambda v: int(v * amount * 2)))

# 1) azulejo blanco chiquito (mosaico), 1 m de pared = 256 px = 16 azulejos
im = Image.new("RGB", (256, 256), (150, 146, 136)); d = ImageDraw.Draw(im)
for i in range(16):
    for j in range(16):
        c = jitter((222, 220, 210), 10)
        d.rectangle((i * 16 + 1, j * 16 + 1, i * 16 + 14, j * 16 + 14), fill=c)
        d.line((i * 16 + 2, j * 16 + 2, i * 16 + 13, j * 16 + 2), fill=jitter((238, 236, 228), 6))
save(grime(im, 0.3), "Azulejo_Blanco")

# 2) baldosa del piso: ocre/amarillo gastado, 1 m = 4 baldosas
im = Image.new("RGB", (256, 256), (90, 80, 60)); d = ImageDraw.Draw(im)
for i in range(4):
    for j in range(4):
        c = jitter((176, 150, 92), 14)
        d.rectangle((i * 64 + 2, j * 64 + 2, i * 64 + 61, j * 64 + 61), fill=c)
        for _ in range(40):
            x, y = i * 64 + R.randint(4, 58), j * 64 + R.randint(4, 58)
            d.point((x, y), fill=jitter(c, 25))
save(grime(im, 0.4, False), "Baldosa_Amarilla")

# 3) hormigon (losas, escaleras), 2 m
im = Image.new("RGB", (256, 256)); px = im.load()
for x in range(256):
    for y in range(256):
        v = 118 + R.randint(-14, 14); px[x, y] = (v, v - 2, v - 6)
im = im.filter(ImageFilter.GaussianBlur(0.8))
d = ImageDraw.Draw(im)
for _ in range(6):
    x, y = R.randint(0, 256), R.randint(0, 256)
    d.line((x, y, x + R.randint(-60, 60), y + R.randint(-20, 20)), fill=(84, 80, 74), width=1)
save(grime(im, 0.35), "Hormigon")

# 4) asfalto y vereda
im = Image.new("RGB", (256, 256)); px = im.load()
for x in range(256):
    for y in range(256):
        v = 44 + R.randint(-10, 10); px[x, y] = (v, v, v + 2)
save(grime(im, 0.25, False), "Asfalto")
im = Image.new("RGB", (256, 256), (100, 98, 94)); d = ImageDraw.Draw(im)
for i in range(4):
    for j in range(4):
        d.rectangle((i * 64 + 1, j * 64 + 1, i * 64 + 62, j * 64 + 62), fill=jitter((132, 128, 120), 8))
save(grime(im, 0.3, False), "Vereda")

# 5) puerta de chapa (1 x 2 m)
im = Image.new("RGB", (128, 256), (92, 104, 106)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 127, 255), outline=(50, 56, 58), width=4)
d.rectangle((14, 20, 113, 120), outline=(70, 80, 82), width=2)
d.rectangle((14, 136, 113, 236), outline=(70, 80, 82), width=2)
d.rectangle((96, 124, 110, 134), fill=(170, 160, 120))  # picaporte
d.rectangle((52, 60, 76, 66), fill=(30, 30, 30))       # mirilla
save(grime(im, 0.45), "Puerta_Chapa")

# 6) ventanas: oscura, con luz calida y con cortina
def window(name, glass, glow=None, curtain=None):
    im = Image.new("RGB", (128, 128), (60, 62, 64)); d = ImageDraw.Draw(im)
    d.rectangle((8, 8, 119, 119), fill=glass)
    if curtain: d.rectangle((8, 8, 70, 119), fill=curtain)
    d.line((64, 8, 64, 119), fill=(50, 52, 54), width=4)
    d.line((8, 64, 119, 64), fill=(50, 52, 54), width=3)
    save(grime(im, 0.25, False), name)
window("Ventana_Oscura", (22, 26, 32))
window("Ventana_Luz", (236, 190, 120), curtain=(200, 120, 80))
window("Ventana_Fria", (170, 200, 210), curtain=(120, 140, 150))

# 7) carteles con letras: (nombre, texto, tamano, fondo, letra, fuente)
def sign(name, text, size, bg, fg, fnt, fsize, vertical=False):
    im = Image.new("RGB", size, bg); d = ImageDraw.Draw(im)
    f = font(fnt, fsize)
    if vertical:
        h = sum(d.textbbox((0, 0), ch, font=f)[3] for ch in text) + 4 * len(text)
        y = (size[1] - h) // 2
        for ch in text:
            b = d.textbbox((0, 0), ch, font=f)
            d.text(((size[0] - (b[2] - b[0])) // 2 - b[0], y - b[1]), ch, font=f, fill=fg)
            y += b[3] - b[1] + 6
    else:
        b = d.textbbox((0, 0), text, font=f)
        d.text(((size[0] - (b[2] - b[0])) // 2 - b[0], (size[1] - (b[3] - b[1])) // 2 - b[1]), text, font=f, fill=fg)
    save(im, name)

sign("Placa_Edificio", "福祥大樓 第二", (256, 64), (196, 186, 160), (40, 36, 30), CJK, 34)
for label in ["1F", "2F", "3F", "5F", "6F", "4F"]:
    sign("Piso_" + label, label, (128, 64), (30, 92, 70) if label != "4F" else (90, 30, 28), (236, 232, 220), LAT, 42)
for floor in ["2", "3", "5", "6", "4"]:
    for letter in "ABCD":
        sign("Puerta_" + floor + letter, floor + letter, (64, 32), (210, 204, 186), (30, 30, 30), LAT, 22)
sign("Noren_Pocha", "포장마차", (256, 128), (44, 64, 120), (240, 236, 226), CJK, 54)
sign("Noren_Fideos", "牛肉麵", (256, 128), (150, 36, 30), (246, 236, 214), CJK, 62)
sign("Cartel_Pho", "PHỞ 24H", (256, 64), (240, 200, 60), (120, 20, 20), LAT, 40)
sign("Cartel_Tienda", "24H 便利商店", (512, 64), (236, 240, 236), (20, 110, 80), CJK, 44)
sign("Cartel_Karaoke", "노래방", (64, 256), (30, 20, 40), (250, 120, 200), CJK, 48, vertical=True)
sign("Cartel_Hotel", "旅館", (64, 192), (240, 230, 200), (160, 30, 30), CJK, 50, vertical=True)
sign("Cartel_Rejas", "关 / 立入禁止", (256, 64), (200, 190, 60), (20, 20, 20), CJK, 30)
