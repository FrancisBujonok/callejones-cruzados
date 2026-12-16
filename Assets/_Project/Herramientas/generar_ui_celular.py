# Paso 54: las piezas blancas de la interfaz del celular (se tiñen en Unity con Image.color).
# Salen al doble de tamano (2 px por unidad de interfaz) y con bordes suaves: esta interfaz va nitida.
# Uso: python generar_ui_celular.py <carpeta Textures/UI>
import sys
from PIL import Image, ImageDraw, ImageFilter
OUT = sys.argv[1]
S = 4  # se dibuja 4 veces mas grande y se achica: bordes suaves

def rounded(name, w, h, radii):
    """radii = (arriba-izq, arriba-der, abajo-der, abajo-izq) en px de la imagen final."""
    big = Image.new("L", (w * S, h * S), 0)
    d = ImageDraw.Draw(big)
    tl, tr, br, bl = [r * S for r in radii]
    W, H = w * S, h * S
    d.rectangle((0, 0, W, H), fill=255)
    for (cx, cy, r, box) in ((tl, tl, tl, (0, 0)), (W - tr, tr, tr, (W - tr, 0)), (W - br, H - br, br, (W - br, H - br)), (bl, H - bl, bl, (0, H - bl))):
        if r == 0:
            continue
        d.rectangle((box[0], box[1], box[0] + r, box[1] + r), fill=0)
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=255)
    mask = big.resize((w, h), Image.LANCZOS)
    im = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    im.putalpha(mask)
    im.save(OUT + "/" + name + ".png")
    print(name, w, h)

rounded("UI_Cel_Burbuja_Ella", 72, 72, (8, 28, 28, 28))
rounded("UI_Cel_Burbuja_Yo", 72, 72, (28, 8, 28, 28))
rounded("UI_Cel_Redondo", 48, 48, (16, 16, 16, 16))
rounded("UI_Cel_Pantalla", 120, 120, (56, 56, 56, 56))   # radio 28 de interfaz

# circulo (avatar)
big = Image.new("L", (128 * S, 128 * S), 0)
ImageDraw.Draw(big).ellipse((0, 0, 128 * S - 1, 128 * S - 1), fill=255)
c = Image.new("RGBA", (128, 128), (255, 255, 255, 0)); c.putalpha(big.resize((128, 128), Image.LANCZOS))
c.save(OUT + "/UI_Cel_Circulo.png"); print("UI_Cel_Circulo")

# brillo del vidrio: una franja diagonal muy suave, arriba a la izquierda (se usa con alfa bajo)
w, h = 316, 656
g = Image.new("L", (w, h), 0)
d = ImageDraw.Draw(g)
d.polygon([(-40, 120), (190, -40), (300, -40), (-40, 330)], fill=255)
d.polygon([(-40, 380), (330, 30), (340, 70), (-40, 430)], fill=110)
g = g.filter(ImageFilter.GaussianBlur(28))
b = Image.new("RGBA", (w, h), (255, 255, 255, 0)); b.putalpha(g)
b.save(OUT + "/UI_Cel_Brillo.png"); print("UI_Cel_Brillo")

# sombra suave para el celular (se pone debajo de la carcasa)
w, h = 460, 800
s = Image.new("L", (w, h), 0)
ImageDraw.Draw(s).rounded_rectangle((60, 60, w - 60, h - 60), 60, fill=255)
s = s.filter(ImageFilter.GaussianBlur(30))
sh = Image.new("RGBA", (w, h), (0, 0, 0, 0)); sh.putalpha(s)
sh.save(OUT + "/UI_Cel_Sombra.png"); print("UI_Cel_Sombra")
