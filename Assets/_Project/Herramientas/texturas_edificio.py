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

# ---------------------------------------------------------------------------------------------
# Paso 59: el hospedaje (recepcion del 1F) y lo que cuelga de las paredes para que el edificio
# no se vea vacio. Papeles con texto de varios paises; nada que indique un camino.

def paper(name, size, bg, lines, title=None, title_font=CJK, title_size=40, title_color=(20, 20, 20), drawing=None):
    """Un aviso de papel: titulo grande, renglones (texto o rayitas) y una cinta arriba."""
    w, h = size
    im = Image.new("RGB", size, bg); d = ImageDraw.Draw(im)
    y = 14
    if title:
        f = font(title_font, title_size)
        b = d.textbbox((0, 0), title, font=f)
        d.text(((w - (b[2] - b[0])) // 2 - b[0], y - b[1]), title, font=f, fill=title_color)
        y += b[3] - b[1] + 14
    if drawing: y = drawing(d, y, w)
    for text, fnt, size_ in lines:
        if text is None:  # renglon "escrito" que no se lee: rayitas
            x = 18
            while x < w - 30:
                L = R.randint(10, 34)
                d.line((x, y + 5, min(x + L, w - 18), y + 5), fill=(70, 70, 70), width=3)
                x += L + 6
            y += 16
        else:
            f = font(fnt, size_)
            b = d.textbbox((0, 0), text, font=f)
            d.text(((w - (b[2] - b[0])) // 2 - b[0], y - b[1]), text, font=f, fill=(30, 30, 30))
            y += b[3] - b[1] + 10
    d.rectangle((w // 2 - 24, 0, w // 2 + 24, 10), fill=(200, 196, 160))     # cinta
    im = im.filter(ImageFilter.GaussianBlur(0.4))
    save(grime(im, 0.12, False), name)

def cat(d, y, w):
    """Un gato dibujado a mano (como en los carteles de la feria)."""
    cx = w // 2
    d.ellipse((cx - 46, y + 30, cx + 46, y + 96), fill=(40, 40, 40))       # cuerpo
    d.ellipse((cx - 28, y, cx + 28, y + 50), fill=(40, 40, 40))            # cabeza
    d.polygon([(cx - 26, y + 14), (cx - 20, y - 12), (cx - 6, y + 4)], fill=(40, 40, 40))
    d.polygon([(cx + 26, y + 14), (cx + 20, y - 12), (cx + 6, y + 4)], fill=(40, 40, 40))
    d.ellipse((cx - 30, y + 46, cx - 6, y + 66), fill=(236, 232, 220))     # mancha blanca
    d.line((cx + 44, y + 80, cx + 70, y + 40), fill=(40, 40, 40), width=8)  # cola
    return y + 112

paper("Aviso_Gato", (256, 320), (236, 232, 214), [("02-2718-?", LAT, 22), (None, 0, 0), (None, 0, 0)], "尋貓", title_size=56, drawing=cat)
paper("Aviso_Agua", (256, 320), (232, 236, 238), [("12/20  09:00-17:00", LAT, 20), (None, 0, 0), (None, 0, 0), (None, 0, 0), (None, 0, 0)], "停水通知", title_size=46, title_color=(170, 30, 30))
paper("Aviso_Alquiler", (256, 256), (240, 226, 120), [("Cho thuê phòng", LAT, 26), ("0909 ··· ···", LAT, 22), (None, 0, 0)], None)
paper("Aviso_Reciclaje", (256, 320), (220, 236, 222), [(None, 0, 0), (None, 0, 0), (None, 0, 0), (None, 0, 0)], "분리수거", title_size=48, title_color=(30, 110, 60))
paper("Aviso_Checkin", (256, 320), (240, 238, 230), [("自助入住", CJK, 30), ("셀프 체크인", CJK, 28), ("Tự nhận phòng", LAT, 22), (None, 0, 0), ("4F", LAT, 34)], "SELF CHECK-IN", title_font=LAT, title_size=28)

# Recepcion del hospedaje (un cartel de luz arriba de la ventanilla).
sign("Recepcion_Cartel", "旅館 · 민박 · NHÀ NGHỈ · 4F", (512, 64), (236, 226, 196), (120, 30, 30), CJK, 34)
# el vietnamita con DejaVu: se rehace encima con las dos fuentes
im = Image.new("RGB", (512, 64), (236, 226, 196)); d = ImageDraw.Draw(im)
parts = [("旅館", CJK), (" · ", LAT), ("민박", CJK), (" · ", LAT), ("NHÀ NGHỈ", LAT), (" · 4F", LAT)]
fs = [font(p[1], 34) for p in parts]
ws = [d.textbbox((0, 0), p[0], font=f)[2] for p, f in zip(parts, fs)]
x = (512 - sum(ws)) // 2
for (t, _), f, w_ in zip(parts, fs, ws):
    b = d.textbbox((0, 0), t, font=f); d.text((x, (64 - (b[3] - b[1])) // 2 - b[1]), t, font=f, fill=(120, 30, 30)); x += w_
save(im, "Recepcion_Cartel")

# Tablero de llaves del hospedaje: 4A 4B 4C 4D. La 4B va aparte (se la lleva el jugador).
im = Image.new("RGB", (256, 128), (120, 82, 50)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 255, 127), outline=(70, 46, 28), width=5)
for _ in range(400): d.point((R.randint(0, 255), R.randint(0, 127)), fill=jitter((120, 82, 50), 18))
fl = font(LAT, 20)
for i, L in enumerate("ABCD"):
    x = 32 + i * 62
    d.text((x - 12, 12), "4" + L, font=fl, fill=(236, 220, 180))
    d.ellipse((x - 3, 46, x + 3, 52), fill=(200, 190, 150))                 # gancho
    if L != "B":
        d.rectangle((x - 9, 60, x + 9, 96), fill=(200, 60, 50))              # llavero
        d.text((x - 9, 68), "4" + L, font=font(LAT, 11), fill=(250, 240, 230))
        d.line((x, 52, x, 60), fill=(190, 180, 140), width=2)
save(grime(im, 0.2, False), "Tablero_Llaves")
im = Image.new("RGB", (32, 64), (200, 60, 50)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 31, 63), outline=(150, 40, 30), width=2)
d.text((4, 22), "4B", font=font(LAT, 14), fill=(250, 240, 230))
d.rectangle((13, 0, 18, 8), fill=(190, 180, 140))
save(im, "Llave_4B")

# Pared y puertas: fu, talisman, medidor de luz, gabinete de incendio, buzones (sin fila del 4).
im = Image.new("RGB", (128, 128), (200, 30, 30)); d = ImageDraw.Draw(im)
d.rectangle((4, 4, 123, 123), outline=(230, 180, 60), width=4)
f = font(CJK, 78); b = d.textbbox((0, 0), "福", font=f)
d.text(((128 - (b[2] - b[0])) // 2 - b[0], (128 - (b[3] - b[1])) // 2 - b[1]), "福", font=f, fill=(30, 20, 10))
save(im, "Fu")   # se cuelga en rombo: el builder lo gira 45 grados
sign("Talisman", "敕令", (48, 160), (236, 206, 80), (190, 30, 30), CJK, 34, vertical=True)
im = Image.new("RGB", (96, 128), (150, 152, 150)); d = ImageDraw.Draw(im)
d.rectangle((2, 2, 93, 125), outline=(90, 92, 92), width=3)
d.rectangle((18, 22, 78, 62), fill=(40, 46, 44)); d.rectangle((24, 30, 72, 46), fill=(210, 206, 180))
for i in range(5): d.text((26 + i * 9, 30), str(R.randint(0, 9)), font=font(LAT, 13), fill=(20, 20, 20))
d.ellipse((40, 78, 56, 94), outline=(60, 60, 60), width=3)
save(grime(im, 0.35, False), "Medidor")
sign("Gabinete_Incendio", "消火栓", (128, 160), (180, 30, 26), (246, 240, 230), CJK, 34)
im = Image.new("RGB", (256, 128), (130, 136, 134)); d = ImageDraw.Draw(im)
rows = ["2", "3", "5", "6"]
for r, fl_ in enumerate(rows):
    for c, L in enumerate("ABCD"):
        x0, y0 = 8 + c * 62, 6 + r * 30
        d.rectangle((x0, y0, x0 + 56, y0 + 26), fill=jitter((150, 156, 154), 10), outline=(80, 84, 84))
        d.rectangle((x0 + 18, y0 + 4, x0 + 38, y0 + 8), fill=(40, 40, 40))
        d.text((x0 + 4, y0 + 12), fl_ + L, font=font(LAT, 11), fill=(30, 30, 30))
        if R.random() < 0.3: d.rectangle((x0 + 40, y0 + 2, x0 + 54, y0 + 10), fill=(236, 232, 220))  # papel asomando
save(grime(im, 0.3, False), "Buzones")
im = Image.new("RGB", (128, 160), (240, 238, 232)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, 127, 40), fill=(190, 40, 36))
f = font(CJK, 28); d.text((30, 4), "12月", font=f, fill=(250, 240, 230))
for i in range(31):
    x, y = 8 + (i % 7) * 17, 48 + (i // 7) * 21
    d.text((x, y), str(i + 1), font=font(LAT, 9), fill=(190, 30, 30) if i % 7 == 0 else (30, 30, 30))
save(im, "Calendario")
sign("Altar", "福德正神", (64, 224), (150, 24, 20), (236, 196, 90), CJK, 30, vertical=True)
im = Image.new("RGB", (64, 48)); px = im.load()
for y in range(48):
    for x in range(64):
        v = R.randint(40, 220); px[x, y] = (v, v, v + 10)
save(im, "TV_Estatica")
im = Image.new("RGB", (128, 64), (90, 70, 50)); d = ImageDraw.Draw(im)
for y in range(0, 64, 4): d.line((0, y, 127, y), fill=jitter((100, 78, 56), 12))
d.rectangle((0, 0, 127, 63), outline=(60, 46, 32), width=4)
save(grime(im, 0.4, False), "Felpudo")

# ---------------------------------------------------------------------------------------------
# Paso 60: la calle de enfrente (la tienda 24 h por dentro, locales cerrados), lo que sigue a lo
# lejos y algunas mejoras de lo que ya habia (ventanas, persianas, maquinas expendedoras).
R2 = random.Random(60)

def rgb(c, a=10):
    k = R2.randint(-a, a); return tuple(max(0, min(255, v + k)) for v in c)

# Ventanas nuevas: con persiana americana (luz detras) y con cosas en el balcon.
im = Image.new("RGB", (128, 128), (60, 62, 64)); d = ImageDraw.Draw(im)
d.rectangle((8, 8, 119, 119), fill=(220, 200, 150))
for y in range(10, 118, 6): d.line((8, y, 119, y), fill=(160, 140, 100), width=2)
d.line((64, 8, 64, 119), fill=(50, 52, 54), width=4)
save(grime(im, 0.2, False), "Ventana_Persiana")
im = Image.new("RGB", (128, 128), (60, 62, 64)); d = ImageDraw.Draw(im)
d.rectangle((8, 8, 119, 119), fill=(26, 30, 36))
d.rectangle((14, 30, 60, 100), fill=(70, 90, 110))                      # ropa colgada
d.rectangle((70, 70, 112, 119), fill=(80, 80, 76))                       # cajas
for x in range(8, 120, 8): d.line((x, 60, x, 119), fill=(90, 96, 96), width=2)  # reja
d.line((8, 60, 119, 60), fill=(90, 96, 96), width=3)
save(grime(im, 0.25, False), "Ventana_Reja")

# Persiana metalica de local cerrado: chapas, un candado, un grafiti tímido y un aviso.
im = Image.new("RGB", (256, 160), (120, 124, 126)); d = ImageDraw.Draw(im)
for y in range(0, 160, 8):
    d.rectangle((0, y, 255, y + 6), fill=rgb((124, 128, 130), 6)); d.line((0, y + 7, 255, y + 7), fill=(80, 84, 86))
d.rectangle((120, 150, 136, 159), fill=(60, 60, 60))
x = R2.randint(20, 120)
for i in range(6):
    d.arc((x + i * 14, 60, x + i * 14 + 26, 96), R2.randint(0, 180), R2.randint(181, 360), fill=(40, 60, 140), width=4)
d.rectangle((190, 40, 236, 98), fill=(236, 232, 214))
for yy in range(50, 92, 8): d.line((196, yy, 230, yy), fill=(80, 80, 80), width=2)
save(grime(im, 0.4), "Persiana_Local")

# Maquina expendedora: filas de bebidas con botones (va con luz propia).
im = Image.new("RGB", (128, 192), (230, 232, 236)); d = ImageDraw.Draw(im)
colors = [(200, 40, 40), (40, 120, 200), (240, 200, 40), (60, 160, 80), (240, 240, 240), (120, 60, 30)]
for r in range(4):
    y = 10 + r * 30
    d.rectangle((6, y, 121, y + 26), fill=(250, 250, 250))
    for c in range(7):
        x = 10 + c * 16
        d.rectangle((x, y + 3, x + 10, y + 20), fill=colors[R2.randrange(len(colors))])
        d.rectangle((x + 2, y + 22, x + 8, y + 25), fill=(250, 70, 50))
d.rectangle((6, 132, 121, 186), fill=(60, 64, 70)); d.rectangle((90, 140, 116, 152), fill=(30, 30, 30))
d.rectangle((14, 160, 80, 180), fill=(20, 20, 24))
save(im, "Maquina_Bebidas")

# Interior de la tienda 24 h.
im = Image.new("RGB", (256, 128), (210, 212, 214)); d = ImageDraw.Draw(im)
for r in range(4):
    y = 4 + r * 31
    d.rectangle((0, y + 26, 255, y + 30), fill=(150, 152, 156))           # estante
    x = 2
    while x < 250:
        w = R2.randint(8, 18); h = R2.randint(12, 24)
        d.rectangle((x, y + 26 - h, x + w, y + 26), fill=rgb(colors[R2.randrange(len(colors))], 30))
        if R2.random() < 0.5: d.rectangle((x + 2, y + 26 - h + 3, x + w - 2, y + 26 - h + 7), fill=(250, 250, 250))
        x += w + 2
    d.rectangle((0, y + 30, 255, y + 31), fill=(250, 220, 60))            # cartelitos de precio
save(im, "Estante_Productos")
im = Image.new("RGB", (256, 128), (40, 44, 50)); d = ImageDraw.Draw(im)
for c in range(4):
    x0 = 4 + c * 63
    d.rectangle((x0, 4, x0 + 58, 123), fill=(200, 230, 240))
    for r in range(5):
        y = 10 + r * 23
        for k in range(5):
            d.rectangle((x0 + 4 + k * 11, y, x0 + 12 + k * 11, y + 18), fill=colors[R2.randrange(len(colors))])
        d.line((x0, y + 20, x0 + 58, y + 20), fill=(160, 180, 190), width=2)
    d.line((x0 + 58, 4, x0 + 58, 123), fill=(60, 64, 70), width=3)
save(im, "Heladera_Bebidas")
im = Image.new("RGB", (256, 96), (230, 230, 226)); d = ImageDraw.Draw(im)
for i in range(14):
    x = 4 + i * 18
    d.rectangle((x, 8 + R2.randint(0, 8), x + 15, 92), fill=rgb(colors[R2.randrange(len(colors))], 40))
    d.rectangle((x + 2, 20, x + 13, 30), fill=(250, 250, 250))
save(im, "Revistas")
paper("Poster_Oferta", (256, 320), (250, 220, 40), [("$39", LAT, 60), ("1+1", LAT, 40)], "特價", title_size=80, title_color=(200, 20, 20))
im = Image.new("RGB", (96, 160), (70, 90, 110)); d = ImageDraw.Draw(im)
d.rectangle((14, 14, 82, 64), fill=(120, 200, 230)); d.text((20, 30), "ATM", font=font(LAT, 22), fill=(20, 40, 60))
for r in range(3):
    for c in range(3): d.rectangle((24 + c * 18, 80 + r * 14, 36 + c * 18, 90 + r * 14), fill=(200, 200, 196))
d.rectangle((20, 130, 76, 136), fill=(20, 20, 20))
save(im, "Cajero_ATM")

# Carteles de la calle de enfrente.
im = Image.new("RGB", (256, 64), (30, 120, 70)); d = ImageDraw.Draw(im)
d.rectangle((12, 14, 48, 50), fill=(250, 250, 250)); d.rectangle((24, 18, 36, 46), fill=(30, 160, 80)); d.rectangle((16, 26, 44, 38), fill=(30, 160, 80))
f = font(CJK, 40); b = d.textbbox((0, 0), "藥局", font=f); d.text((150 - (b[2] - b[0]) // 2 - b[0], 32 - (b[3] - b[1]) // 2 - b[1]), "藥局", font=f, fill=(250, 250, 250))
save(im, "Cartel_Farmacia")
sign("Cartel_Lavanderia", "コインランドリー", (512, 64), (40, 110, 180), (250, 250, 250), CJK, 38)
sign("Cartel_Bun", "BÁNH MÌ", (256, 64), (220, 60, 40), (250, 236, 200), LAT, 36)
sign("Cartel_Hof", "치킨 · 호프", (256, 64), (250, 190, 40), (60, 30, 20), CJK, 36)

# Obras: barrera de rayas y su cartel (asi la calle "sigue", pero no se puede pasar).
im = Image.new("RGB", (256, 64), (240, 240, 236)); d = ImageDraw.Draw(im)
for x in range(-64, 256, 32): d.polygon([(x, 0), (x + 16, 0), (x + 80, 64), (x + 64, 64)], fill=(220, 50, 30))
d.rectangle((0, 0, 255, 63), outline=(40, 40, 40), width=3)
save(im, "Barrera_Obras")
sign("Cartel_Obras", "施工中 · 공사중", (256, 64), (250, 200, 30), (20, 20, 20), CJK, 36)

# La ciudad lejos: edificios oscuros con algunas ventanas prendidas (va lejos, en la niebla).
im = Image.new("RGB", (256, 256), (16, 18, 24)); d = ImageDraw.Draw(im)
for y in range(6, 250, 12):
    for x in range(4, 250, 10):
        r = R2.random()
        if r < 0.16: d.rectangle((x, y, x + 5, y + 6), fill=rgb((230, 190, 120), 20))
        elif r < 0.22: d.rectangle((x, y, x + 5, y + 6), fill=rgb((170, 200, 220), 20))
save(im, "Ciudad_Lejos")
sign("Cartel_Lejos", "大 福 銀 行", (512, 96), (20, 20, 30), (240, 60, 60), CJK, 64)

# Detalles del edificio: reloj parado en las 4:44 y los menus de los barcitos.
im = Image.new("RGB", (96, 96), (40, 40, 40)); d = ImageDraw.Draw(im)
d.ellipse((4, 4, 91, 91), fill=(236, 232, 220), outline=(30, 30, 30), width=4)
import math
for i in range(12):
    a = math.radians(i * 30); d.line((48 + 36 * math.sin(a), 48 - 36 * math.cos(a), 48 + 41 * math.sin(a), 48 - 41 * math.cos(a)), fill=(30, 30, 30), width=3)
for ang, L, w in [((4 + 44 / 60) * 30, 22, 5), (44 * 6, 34, 3)]:
    a = math.radians(ang); d.line((48, 48, 48 + L * math.sin(a), 48 - L * math.cos(a)), fill=(20, 20, 20), width=w)
save(im, "Reloj_444")
paper("Menu_Pocha", (256, 320), (40, 40, 44), [("떡볶이  5,000", CJK, 22), ("순대  6,000", CJK, 22), ("오뎅  4,000", CJK, 22), ("소주  5,000", CJK, 22)], "메뉴", title_size=46, title_color=(250, 220, 80))
paper("Menu_Fideos", (256, 320), (236, 226, 200), [("牛肉麵  180", CJK, 24), ("滷肉飯  60", CJK, 24), ("餛飩湯  70", CJK, 24), ("燙青菜  40", CJK, 24)], "菜單", title_size=46, title_color=(160, 30, 30))

# ---------------------------------------------------------------------------------------------
# Paso 62: el vidrio de los locales se ve. Reflejos en diagonal (con transparencia: el resto del
# vidrio no se dibuja) y la franja de seguridad a la altura de las manos.
im = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for x0, w, c in [(40, 2, 92), (47, 1, 84), (172, 2, 88)]:  # pocos y finitos: el vidrio cubre todo el frente
    # alfa 255: el material es "cutout" (lo que tiene menos de la mitad no se dibuja)
    d.polygon([(x0, 0), (x0 + w, 0), (x0 + w - 70, 255), (x0 - 70, 255)], fill=(c, c + 12, c + 20, 255))

im.save(OUT + "/Vidrio_Reflejo.png")
im = Image.new("RGB", (256, 16), (215, 222, 226)); d = ImageDraw.Draw(im)
for x in range(4, 256, 12): d.ellipse((x, 5, x + 6, 11), fill=(150, 160, 168))
save(im, "Vidrio_Franja")

# ---------------------------------------------------------------------------------------------
# Paso 64: los dos barcitos se distinguen. La pocha coreana tiene la lona naranja de las carpas
# de la calle (pliegues verticales y costuras); los fideos taiwaneses, zocalo de azulejo rojo.
# Y el humo / vapor: un circulito difuso para las particulas.
im = Image.new("RGB", (128, 128), (214, 104, 40)); d = ImageDraw.Draw(im)
for x in range(0, 128, 16):
    for i in range(16):
        k = int(28 * abs(i - 8) / 8)                      # pliegue: claro en el medio, oscuro en el borde
        d.line((x + i, 0, x + i, 127), fill=(214 - k, 104 - k // 2, 40 - k // 3))
for y in (40, 104): d.line((0, y, 127, y), fill=(150, 70, 30), width=2)  # costuras
save(grime(im, 0.25, False), "Lona_Naranja")
im = Image.new("RGB", (128, 128), (40, 30, 30)); d = ImageDraw.Draw(im)
for y in range(0, 128, 32):
    for x in range(0, 128, 32):
        d.rectangle((x + 2, y + 2, x + 30, y + 30), fill=jitter((150, 38, 32), 14))
save(grime(im, 0.3, False), "Azulejo_Rojo")
im = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for r in range(30, 0, -1):
    a = int(255 * (1 - r / 30) ** 1.6)
    d.ellipse((32 - r, 32 - r, 32 + r, 32 + r), fill=(255, 255, 255, a))
im.filter(ImageFilter.GaussianBlur(2)).save(OUT + "/Humo.png")

# ---------------------------------------------------------------------------------------------
# Paso 65: la habitacion 4B. Piso vinilico que imita madera (tablas con vetas y una mancha de
# humedad), papel de pared beige gastado, cortina floreada descolorida y el aviso de la puerta
# (las reglas del hospedaje en chino, coreano, ingles y castellano).
im = Image.new("RGB", (128, 128), (120, 86, 56)); d = ImageDraw.Draw(im)
for y in range(0, 128, 16):
    off = R.randint(0, 127)
    for x in range(128):
        c = jitter((124, 88, 58), 10) if (x + off) % 64 else (70, 50, 34)   # la junta de la tabla
        d.point((x, y + R.randint(1, 14)), fill=c)
    d.line((0, y, 127, y), fill=(78, 56, 38))
    for _ in range(3):                                                  # vetas
        yy = y + R.randint(3, 13); x0 = R.randint(0, 100)
        d.line((x0, yy, x0 + R.randint(14, 40), yy), fill=(98, 70, 46))
d.ellipse((70, 80, 118, 116), fill=(114, 82, 54))  # gastado donde se pisa
save(grime(im, 0.3, False), "Piso_Vinilico")
im = Image.new("RGB", (128, 128), (196, 176, 140)); d = ImageDraw.Draw(im)
for x in range(0, 128, 16):
    d.line((x, 0, x, 127), fill=(186, 166, 130))
    for y in range(8, 128, 24): d.ellipse((x + 6, y, x + 10, y + 4), fill=(178, 158, 124))
d.ellipse((10, 90, 60, 127), fill=(188, 168, 132))                     # mancha de humedad
save(grime(im, 0.3), "Papel_Habitacion")
im = Image.new("RGB", (64, 128), (150, 132, 112)); d = ImageDraw.Draw(im)
for x in range(0, 64, 8): d.line((x, 0, x, 127), fill=(132, 116, 98))  # pliegues
for _ in range(14):
    x, y = R.randint(4, 58), R.randint(4, 122)
    d.ellipse((x - 3, y - 3, x + 3, y + 3), fill=(158, 104, 92)); d.point((x, y), fill=(120, 140, 90))
save(grime(im, 0.2, False), "Cortina")
paper("Aviso_Cuarto", (192, 256), (232, 228, 214), [
    ("退房 Check-out 10:00", CJK, 15), ("퇴실 10:00", CJK, 15), ("禁止吸煙  금연", CJK, 15),
    ("No fumar", LAT, 14), (None, None, None), (None, None, None), ("熱水 23:00 前", CJK, 14), (None, None, None)],
    "房客須知", title_size=26)

# ---------------------------------------------------------------------------------------------
# Paso 66: mas cosas en las paredes. Cartel de no fumar, pegatinas de servicios (cerrajero,
# mudanzas, prestamos: las que tapan las paredes de los edificios de Hong Kong y Taipei), un
# tablero de avisos, el directorio del edificio (con el hospedaje en el 4F, que no existe), el
# aviso de camaras y la chapita de los calentadores a gas que hay al lado de cada puerta.
im = Image.new("RGB", (128, 128), (236, 234, 226)); d = ImageDraw.Draw(im)
d.ellipse((14, 8, 114, 108), outline=(200, 30, 30), width=9)
d.rectangle((34, 52, 94, 64), fill=(40, 40, 40)); d.rectangle((88, 52, 94, 64), fill=(230, 120, 40))
d.line((28, 92, 100, 24), fill=(200, 30, 30), width=9)
f = font(CJK, 16); b = d.textbbox((0, 0), "禁止吸煙 금연", font=f)
d.text(((128 - (b[2] - b[0])) // 2 - b[0], 110 - b[1]), "禁止吸煙 금연", font=f, fill=(30, 30, 30))
save(grime(im, 0.15, False), "Aviso_NoFumar")

im = Image.new("RGB", (128, 160), (210, 206, 196)); d = ImageDraw.Draw(im)
pegas = [("開鎖", (240, 220, 60)), ("搬屋", (90, 160, 220)), ("借錢", (240, 240, 240)), ("通渠", (120, 200, 120)),
         ("수리", (250, 170, 60)), ("開鎖", (240, 240, 240)), ("冷氣", (180, 220, 240)), ("借錢", (240, 200, 200))]
for i, (txt, col) in enumerate(pegas):
    x, y = 6 + (i % 2) * 60 + R.randint(-4, 4), 6 + (i // 2) * 38 + R.randint(-3, 3)
    d.rectangle((x, y, x + 52, y + 32), fill=col)
    f = font(CJK, 15); d.text((x + 4, y + 2), txt, font=f, fill=(20, 20, 20))
    d.text((x + 4, y + 19), "%d %d" % (R.randint(5000, 9999), R.randint(1000, 9999)), font=font(LAT, 9), fill=(20, 20, 20))
save(grime(im, 0.35, False), "Pegatinas")

im = Image.new("RGB", (192, 128), (150, 112, 70)); d = ImageDraw.Draw(im)
for _ in range(9):
    x, y = R.randint(4, 150), R.randint(4, 90)
    w, h = R.randint(28, 44), R.randint(30, 40)
    c = R.choice([(236, 232, 220), (240, 236, 200), (220, 230, 236), (246, 220, 220)])
    d.rectangle((x, y, x + w, y + h), fill=c)
    for yy in range(y + 6, y + h - 4, 6): d.line((x + 4, yy, x + w - 4, yy), fill=(110, 110, 110))
    d.ellipse((x + w // 2 - 2, y + 1, x + w // 2 + 2, y + 5), fill=(200, 40, 40))   # chinche
save(grime(im, 0.2, False), "Tablero_Avisos")

im = Image.new("RGB", (160, 224), (30, 34, 40)); d = ImageDraw.Draw(im)
f = font(CJK, 20); d.text((22, 8), "福祥大樓", font=f, fill=(220, 200, 120))
filas = [("6F", "住宅"), ("5F", "住宅  飲食"), ("4F", "旅館 HOSTEL"), ("3F", "住宅"), ("2F", "住宅"), ("1F", "麵 · 포차 · 管理處")]
for i, (piso, txt) in enumerate(filas):
    y = 46 + i * 29
    d.rectangle((8, y, 152, y + 24), fill=(48, 52, 60))
    d.text((14, y + 3), piso, font=font(LAT, 14), fill=(230, 230, 220))
    d.text((48, y + 4), txt, font=font(CJK, 13), fill=(230, 230, 220))
save(grime(im, 0.15, False), "Directorio")

im = Image.new("RGB", (128, 72), (236, 200, 40)); d = ImageDraw.Draw(im)
d.rectangle((8, 16, 40, 40), fill=(30, 30, 30)); d.polygon([(40, 22), (52, 16), (52, 40), (40, 34)], fill=(30, 30, 30))
d.text((60, 8), "24H", font=font(LAT, 18), fill=(30, 30, 30))
d.text((58, 32), "監控中", font=font(CJK, 16), fill=(30, 30, 30))
d.text((8, 50), "CCTV 녹화중", font=font(CJK, 13), fill=(30, 30, 30))
save(grime(im, 0.2, False), "Cartel_CCTV")

im = Image.new("RGB", (64, 96), (214, 212, 204)); d = ImageDraw.Draw(im)
d.rectangle((8, 10, 56, 30), fill=(60, 64, 70)); d.text((12, 13), "福泉", font=font(CJK, 13), fill=(240, 240, 240))
d.ellipse((26, 46, 38, 58), fill=(80, 80, 80)); d.ellipse((29, 49, 35, 55), fill=(200, 60, 40))   # el piloto
d.text((10, 70), "熱水器", font=font(CJK, 12), fill=(40, 40, 40))
save(grime(im, 0.3, False), "Calentador")

# ---------------------------------------------------------------------------------------------
# Paso 68: la feria cerrada. Carteles verticales de los puestos (como los noren y nobori de los
# matsuri: pesca de pececitos, tiro al blanco, takoyaki, algodon de azucar), el estandarte de la
# fiesta y los papelitos pegados en las persianas: "en preparacion" y "hoy cerrado".
def nobori(name, txt, bg, fg, size=(64, 192)):
    w, h = size
    im = Image.new("RGB", size, bg); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, w - 1, 10), fill=fg); d.rectangle((0, h - 11, w - 1, h - 1), fill=fg)
    f = font(CJK, 30); y = 20
    for ch in txt:
        b = d.textbbox((0, 0), ch, font=f)
        d.text(((w - (b[2] - b[0])) // 2 - b[0], y - b[1]), ch, font=f, fill=fg)
        y += b[3] - b[1] + 8
    save(grime(im, 0.3, True), name)
nobori("Nobori_Kingyo", "金魚すくい", (230, 236, 240), (30, 70, 160), (64, 256))
nobori("Nobori_Shateki", "射的", (240, 220, 60), (180, 30, 30))
nobori("Nobori_Takoyaki", "たこ焼", (200, 40, 40), (245, 240, 230))
nobori("Nobori_Wata", "綿菓子", (240, 200, 220), (60, 60, 140))
nobori("Nobori_Matsuri", "祭", (180, 30, 30), (245, 240, 230), (64, 128))
paper("Aviso_Preparacion", (128, 96), (236, 232, 218), [(None, None, None)], "準備中", title_size=34)
paper("Aviso_HoyCerrado", (128, 96), (236, 232, 218), [(None, None, None)], "本日休業", title_size=28)
