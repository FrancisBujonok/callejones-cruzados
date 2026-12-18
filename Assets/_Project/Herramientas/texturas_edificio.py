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

# 1) azulejo blanco chiquito (mosaico), 1 m de pared = 256 px = 16 azulejos de 6 cm.
#    Paso 58: mas parecido al edificio del video: junta gris, cada azulejo con un brillo arriba y una
#    sombra abajo (esmaltado), algunos amarillentos o rajados, y chorreaduras de oxido.
im = Image.new("RGB", (256, 256), (128, 126, 120)); d = ImageDraw.Draw(im)
for i in range(16):
    for j in range(16):
        x0, y0 = i * 16 + 1, j * 16 + 1
        r = R.random()
        base = (214, 214, 206) if r > 0.12 else (206, 200, 178) if r > 0.04 else (186, 184, 176)
        c = jitter(base, 6)
        d.rectangle((x0, y0, x0 + 13, y0 + 13), fill=c)
        d.line((x0, y0, x0 + 13, y0), fill=jitter((236, 236, 230), 3))           # brillo arriba
        d.line((x0, y0, x0, y0 + 13), fill=jitter((230, 230, 224), 3))
        d.line((x0, y0 + 13, x0 + 13, y0 + 13), fill=tuple(v - 22 for v in c))   # sombra abajo
        if R.random() < 0.025:                                                  # rajado
            d.line((x0 + R.randint(0, 6), y0, x0 + R.randint(6, 13), y0 + 13), fill=(110, 108, 100))
for _ in range(3):                                                              # oxido que chorrea
    x = R.randint(0, 255); y = R.randint(0, 120)
    for k in range(R.randint(40, 120)):
        a = max(0, 90 - k)
        px = im.getpixel((x % 256, (y + k) % 256))
        im.putpixel((x % 256, (y + k) % 256), tuple(int(v * (1 - a / 400) + rc * a / 400) for v, rc in zip(px, (120, 80, 40))))
save(grime(im, 0.22), "Azulejo_Blanco")

# 2) baldosa del piso: ocre, 8 por metro (12.5 cm), junta marron, gastada en el medio.
im = Image.new("RGB", (256, 256), (92, 78, 56)); d = ImageDraw.Draw(im)
for i in range(8):
    for j in range(8):
        c = jitter((182, 152, 88), 7)
        d.rectangle((i * 32 + 1, j * 32 + 1, i * 32 + 30, j * 32 + 30), fill=c)
        d.line((i * 32 + 2, j * 32 + 2, i * 32 + 29, j * 32 + 2), fill=tuple(min(255, v + 14) for v in c))
        for _ in range(14):
            d.point((i * 32 + R.randint(3, 28), j * 32 + R.randint(3, 28)), fill=jitter(c, 20))
save(grime(im, 0.32, False), "Baldosa_Amarilla")

# 2b) techo: placas pintadas de 50 cm con agujeritos y una mancha de humedad.
im = Image.new("RGB", (256, 256), (150, 148, 140)); d = ImageDraw.Draw(im)
for i in range(2):
    for j in range(2):
        d.rectangle((i * 128 + 2, j * 128 + 2, i * 128 + 125, j * 128 + 125), fill=jitter((206, 204, 194), 5))
        for _ in range(160):
            d.point((i * 128 + R.randint(6, 121), j * 128 + R.randint(6, 121)), fill=(150, 148, 140))
mask = Image.new("L", (256, 256), 0); ImageDraw.Draw(mask).ellipse((150, 30, 230, 95), fill=90)
mask = mask.filter(ImageFilter.GaussianBlur(9))
im = Image.composite(Image.new("RGB", (256, 256), (150, 120, 80)), im, mask)
ImageDraw.Draw(im).ellipse((150, 30, 230, 95), outline=(140, 110, 75))
save(im, "Techo_Placa")

# 2c) baranda de reja (con transparencia): pasamanos, zocalo y barrotes cada 8 cm.
im = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
paint = (62, 78, 72, 255)
d.rectangle((0, 0, 255, 14), fill=paint); d.rectangle((0, 236, 255, 255), fill=paint)
for x in range(4, 256, 21):
    d.rectangle((x, 14, x + 4, 236), fill=paint)
for _ in range(60):                                       # pintura saltada (oxido)
    x, y = R.randint(0, 255), R.randint(0, 255)
    if im.getpixel((x, y))[3] > 0: d.rectangle((x, y, x + 2, y + 1), fill=(120, 70, 40, 255))
save(im, "Baranda_Reja")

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

# 5) puerta de chapa (1 x 2 m): pintada de verde gris, ranura para cartas, mirilla, picaporte
#    y oxido abajo (Paso 58).
im = Image.new("RGB", (128, 256), (96, 110, 108)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 127, 255), outline=(52, 58, 58), width=4)
d.rectangle((10, 14, 117, 242), outline=(82, 94, 92), width=2)
d.rectangle((40, 150, 88, 158), fill=(40, 42, 42)); d.rectangle((40, 150, 88, 152), fill=(130, 130, 120))  # ranura
d.ellipse((60, 58, 68, 66), fill=(30, 30, 30)); d.ellipse((62, 60, 66, 64), fill=(160, 160, 150))         # mirilla
d.rectangle((98, 118, 112, 124), fill=(176, 166, 128)); d.rectangle((104, 124, 108, 136), fill=(150, 140, 110))
d.rectangle((24, 40, 52, 52), fill=(214, 208, 188))                                                      # etiqueta vieja
for _ in range(120):
    x, y = R.randint(4, 123), R.randint(215, 252)
    d.point((x, y), fill=(126, 78, 46))
im = im.filter(ImageFilter.GaussianBlur(0.3))
save(grime(im, 0.35), "Puerta_Chapa")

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
