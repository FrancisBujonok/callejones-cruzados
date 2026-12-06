# -*- coding: utf-8 -*-
"""
Genera las texturas de los objetos de la feria de Callejones Cruzados (Paso 44).

Estilo: una mezcla de dos. La forma y los colores son "pintados a mano" (tablas con su junta y su
borde con luz, pliegues pintados, letras nitidas, como Shenmue, Boku no Natsuyasumi o Mega Man
Legends) y encima va el uso de todos los dias (mugre, chorreaduras, ruido, un poco menos de color,
como Silent Hill o Fears to Fathom).

Escribe dos archivos en Assets/_Project/Textures/Feria:

    FeriaAtlas.png    128 x 128. Los 16 colores de FeriaPaleta convertidos en materiales de 1 m
                      (32 x 32 pixeles), en el mismo orden: rojo, blanco, azul, amarillo / verde,
                      naranja, rosa, madera / madera oscura, metal, plastico azul, negro / crema,
                      violeta, verde claro, cemento. Las mallas de la feria apuntan a un color con
                      su UV0 y el shader PS1 Lit (palabra _CALLEJONES_ATLAS) repite la textura de
                      ese color cada metro (AtmosphereBuilder.FairAtlas.cs).
    FeriaObjetos.png  512 x 256. Objetos con textura propia (celdas de 64 pixeles): la
                      conservadora, cajones de cerveza, banderas, menus, afiches, cajas de fruta,
                      carteles de precio, las maquinas expendedoras, etiquetas de los frascos, el
                      faldon del carrito y los tachos. Donde va cada uno: OBJETOS, abajo. Si se
                      mueve una celda, hay que moverla tambien en AtmosphereBuilder.FairAtlas.cs.

Uso (desde la carpeta del proyecto):
    pip install pillow numpy
    python Herramientas/generar_objetos.py
Despues, en Unity: Callejones > Feria de dia (capitulo 1).
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.join(AQUI, "..", "Assets", "_Project", "Textures", "Feria")

PALETA = ["#B8301E", "#E8E2D0", "#2F5A8A", "#E0B040", "#4A7A40", "#D86A28", "#D88AA0", "#8A5A34",
          "#4A2E1C", "#5A5A5A", "#3A6ABA", "#141010", "#D8C8A0", "#5A3A6A", "#8AB040", "#9A948A"]

FUENTES = {
    "jp": [(r"C:\Windows\Fonts\YuGothB.ttc", 0), (r"C:\Windows\Fonts\meiryob.ttc", 0),
           ("/usr/share/fonts/opentype/noto/NotoSansCJK-Black.ttc", 0), ("/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc", 0)],
    "jp_serif": [(r"C:\Windows\Fonts\yumindb.ttf", 0), (r"C:\Windows\Fonts\msmincho.ttc", 0),
                 ("/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc", 0)],
    "lat": [(r"C:\Windows\Fonts\arialbd.ttf", 0), ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 0)],
}
_cache = {}

def fuente(tipo, px):
    key = (tipo, px)
    if key in _cache: return _cache[key]
    for ruta, idx in FUENTES[tipo]:
        if os.path.exists(ruta):
            f = ImageFont.truetype(ruta, px, index=idx); _cache[key] = f; return f
    raise SystemExit("No encontre una fuente para " + tipo + ": agregala en FUENTES.")

def hx(h):
    h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)

def rng(seed): return np.random.default_rng(seed)

# ================================================================== ruido

def ruido(n, celdas, seed, alto=None):
    """Ruido de valor que se repite sin cortes."""
    alto = alto or n
    g = rng(seed).random((max(1, celdas * alto // n), celdas)).astype(np.float32)
    def eje(m, c):
        t = (np.arange(m) + 0.5) / m * c
        i0 = np.floor(t).astype(int) % c; i1 = (i0 + 1) % c; f = t - np.floor(t)
        return i0, i1, f * f * (3 - 2 * f)
    xi0, xi1, fx = eje(n, celdas); yi0, yi1, fy = eje(alto, g.shape[0])
    a = g[yi0][:, xi0] * (1 - fx) + g[yi0][:, xi1] * fx
    b = g[yi1][:, xi0] * (1 - fx) + g[yi1][:, xi1] * fx
    return a * (1 - fy)[:, None] + b * fy[:, None]

def fbm(n, seed, oct=(2, 4, 8, 16), pesos=(0.45, 0.25, 0.18, 0.12), alto=None):
    out = 0
    for k, (c, w) in enumerate(zip(oct, pesos)):
        out = out + ruido(n, c, seed + k * 17, alto) * w
    return out

def desaturar(img, k):
    g = img.mean(-1, keepdims=True); return img * (1 - k) + g * k

# ================================================================== materiales (32 x 32 = 1 m)

def madera(n, base, seed, tablas):
    r = rng(seed)
    img = np.zeros((n, n, 3), np.float32); img[:] = base
    h = n // tablas
    y = np.arange(n)[:, None]; x = np.arange(n)[None, :]
    for b in range(tablas):
        filas = slice(b * h, (b + 1) * h)
        off = r.integers(0, n)
        veta = np.sin((x + off) * 0.35 + np.sin((x + off) * 0.11 + b) * 2.5 + (y[filas] - b * h) * 1.7) * 0.5 + 0.5
        img[filas] *= (1 + (r.random() - 0.5) * 0.16) * (0.9 + 0.12 * veta[..., None])
        if r.random() < 0.5:  # nudo
            kx, ky = r.integers(3, n - 3), b * h + h // 2
            img[((x - kx) ** 2 * 0.5 + (y - ky) ** 2 * 2.0) < 3] *= 0.7
        img[b * h] *= 0.45                                    # junta
        img[min(b * h + 1, n - 1)] = np.minimum(img[min(b * h + 1, n - 1)] * 1.15, 1)  # borde con luz
        for cx in (2, n - 3): img[b * h + h // 2, cx] = base * 0.35  # clavos
    return img

def metal(n, base, seed):
    img = np.zeros((n, n, 3), np.float32); img[:] = base
    img *= (0.88 + 0.24 * fbm(n, seed))[..., None]
    r = rng(seed)
    for _ in range(7):
        yy = r.integers(0, n); x0 = r.integers(0, n); L = r.integers(4, 14)
        img[yy, x0:x0 + L] *= 1.2                                                     # rayones
    img[:, n // 2 - 1:n // 2 + 1] *= 1.08                                                # brillo
    oxido = fbm(n, seed + 5, (4, 8, 16), (0.5, 0.3, 0.2)) > 0.64
    img[oxido] = img[oxido] * 0.55 + hx("#7A3A1A") * 0.45
    return img

def cemento(n, base, seed):
    img = np.zeros((n, n, 3), np.float32); img[:] = base
    img *= (0.84 + 0.32 * fbm(n, seed, (4, 8, 16, 32), (0.3, 0.3, 0.2, 0.2)))[..., None]
    r = rng(seed)
    for _ in range(25):
        x, y = r.integers(0, n, 2); img[y, x] *= 0.75 if r.random() < 0.5 else 1.15
    x = r.integers(4, n - 4)
    for y in range(n):                                                                  # grieta
        x = (x + r.integers(-1, 2)) % n
        if r.random() < 0.8: img[y, x] *= 0.62
    return img

def plastico(n, base, seed):
    img = np.zeros((n, n, 3), np.float32); img[:] = base
    img *= (0.95 + 0.1 * fbm(n, seed, (2, 4), (0.6, 0.4)))[..., None]
    for yy in range(0, n, 8):
        img[yy] *= 0.84; img[(yy + 1) % n] *= 1.08                                      # nervaduras
    return img

def tela(n, base, seed):
    img = np.zeros((n, n, 3), np.float32); img[:] = base
    x = np.arange(n)[None, :].astype(np.float32); y = np.arange(n)[:, None].astype(np.float32)
    pl = np.sin(x / n * np.pi * 6 + rng(seed).random() * 6.28 + np.sin(y / n * np.pi * 2) * 0.6)
    img *= np.where(pl > 0.55, 1.07, np.where(pl < -0.45, 0.92, 1.0))[..., None]       # pliegues pintados
    img *= (0.93 + 0.14 * fbm(n, seed))[..., None]
    img[:, ::16] *= 0.88                                                                 # costura
    return img

def mugre(img, seed):
    n = img.shape[0]
    st = fbm(n, seed + 99, (2, 4, 8), (0.5, 0.3, 0.2))
    img = img * (1 - 0.22 * np.clip(st - 0.45, 0, 1)[..., None] * 2)
    r = rng(seed + 7)
    for _ in range(2):
        x = r.integers(0, n); y0 = r.integers(0, n); L = r.integers(6, n)
        img[np.arange(y0, y0 + L) % n, x] *= 0.85                                        # chorreaduras
    return img

def material(i, n=32):
    base = hx(PALETA[i]); seed = 1000 + i * 31
    if i == 7: img = madera(n, base, seed, 4)
    elif i == 8: img = madera(n, base, seed, 3)
    elif i in (9, 11): img = metal(n, base if i == 9 else base * 1.4 + 0.02, seed) * (1 if i == 9 else 0.9)
    elif i == 10: img = plastico(n, base, seed)
    elif i == 15: img = cemento(n, base, seed)
    else: img = tela(n, base, seed)
    img = mugre(img, seed)
    img = desaturar(np.clip(img, 0, 1), 0.12)
    return np.clip(np.round(img * 23) / 23, 0, 1)  # un poco de pintura: 24 niveles

def atlas():
    out = np.zeros((128, 128, 3), np.float32)
    for i in range(16):
        r, c = i // 4, i % 4
        out[r * 32:(r + 1) * 32, c * 32:(c + 1) * 32] = material(i)
    return out

# ================================================================== objetos (se dibujan a 4x)

S = 4

def lienzo(w, h, color): return Image.new("RGB", (w * S, h * S), color)
def F(tipo, px): return fuente(tipo, px * S)
def R(*v): return [x * S for x in v]

def texto(d, x, y, t, f, fill, anchor="mt"):
    d.text((x * S, y * S), t, font=f, fill=fill, anchor=anchor)

def vtexto(d, x, y, t, f, fill, paso):
    for i, ch in enumerate(t): texto(d, x, y + i * paso, ch, f, fill)

def hielera_frente():
    im = lienzo(64, 64, "#3A6ABA"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 64, 5), fill="#2E5698"); d.rectangle(R(0, 58, 64, 64), fill="#2C5090")
    d.rounded_rectangle(R(12, 16, 52, 44), 5 * S, fill="#F2EEE2", outline="#1E3A70", width=S)
    texto(d, 32, 21, "氷", F("jp", 15), "#C8281E"); texto(d, 32, 38, "ICE BOX", F("lat", 5), "#1E3A70")
    d.ellipse(R(52, 50, 57, 55), fill="#E8E2D0", outline="#1E3A70", width=S)
    for x in (4, 60): d.line(R(x, 8, x, 56), fill="#33609F", width=S)
    return im

def hielera_costado():
    im = lienzo(64, 64, "#3A6ABA"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 64, 5), fill="#2E5698"); d.rectangle(R(0, 58, 64, 64), fill="#2C5090")
    d.rounded_rectangle(R(20, 10, 44, 20), 2 * S, fill="#8A8A86", outline="#3A3A3A", width=S)
    d.rectangle(R(22, 13, 42, 16), fill="#5A5A58")
    for y in (28, 36, 44): d.line(R(6, y, 58, y), fill="#33609F", width=S)
    return im

def hielera_tapa():
    im = lienzo(64, 64, "#ECE8DC"); d = ImageDraw.Draw(im)
    d.rectangle(R(6, 6, 58, 58), outline="#C8C2B2", width=2 * S)
    d.ellipse(R(27, 27, 37, 37), fill="#3A6ABA", outline="#1E3A70", width=S)
    return im

def olas(d, y0, color):
    for k in range(3):
        y = y0 + (k % 2) * 3
        for x0 in range(-8, 64, 12):
            d.arc(R(x0 + (k % 2) * 6, y, x0 + (k % 2) * 6 + 12, y + 10), 180, 360, fill=color, width=2 * S)

def bandera_hielo():
    im = lienzo(64, 64, "#F2EEE4"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 63.75, 63.75), outline="#C8281E", width=2 * S)
    texto(d, 32, 6, "氷", F("jp_serif", 40), "#C8281E")
    olas(d, 49, "#2F5A8A"); d.rectangle(R(2, 58, 62, 62), fill="#2F5A8A")
    return im

def bandera_takoyaki():
    im = lienzo(64, 64, "#C8281E"); d = ImageDraw.Draw(im)
    d.rectangle(R(4, 4, 60, 60), fill="#F2EEE4")
    vtexto(d, 44, 8, "たこ焼", F("jp", 13), "#C8281E", 15)
    d.ellipse(R(8, 30, 30, 50), fill="#D86A28", outline="#7A2A14", width=S)                  # el pulpo
    for k in range(4): d.line(R(12 + k * 5, 48, 10 + k * 5, 58), fill="#D86A28", width=2 * S)
    d.ellipse(R(13, 37, 17, 41), fill="#1A1210"); d.ellipse(R(21, 37, 25, 41), fill="#1A1210")
    d.rectangle(R(6, 8, 30, 24), fill="#141010"); texto(d, 18, 10, "名物", F("jp", 9), "#F2C040")
    return im

def bandera_kingyo():
    im = lienzo(64, 64, "#F2EEE4"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 64, 64), fill="#BFE0EC")
    olas(d, 50, "#4A86B0")
    vtexto(d, 50, 6, "金魚", F("jp_serif", 15), "#C8281E", 17)
    vtexto(d, 34, 10, "すくい", F("jp", 10), "#2F5A8A", 12)
    for (cx, cy, s) in ((14, 20, 1.0), (18, 40, 0.8)):  # dos pececitos
        d.ellipse(R(cx - 7 * s, cy - 4 * s, cx + 5 * s, cy + 4 * s), fill="#E8501E")
        d.polygon(R(cx + 4 * s, cy, cx + 10 * s, cy - 5 * s, cx + 10 * s, cy + 5 * s), fill="#E8501E")
        d.ellipse(R(cx - 5 * s, cy - 2 * s, cx - 3 * s, cy), fill="#141010")
    return im

def afiche_ramune():
    im = lienzo(64, 64, "#9AD0E0"); d = ImageDraw.Draw(im)
    for r in range(40, 0, -6): d.ellipse(R(44 - r, 16 - r, 44 + r, 16 + r), outline="#B8E0EA", width=2 * S)
    d.ellipse(R(36, 8, 52, 24), fill="#F2C040")
    d.rounded_rectangle(R(12, 22, 28, 58), 6 * S, fill="#5AB8A8", outline="#2A6A68", width=S)
    d.rectangle(R(16, 12, 24, 24), fill="#5AB8A8", outline="#2A6A68", width=S)
    d.ellipse(R(17, 23, 23, 29), fill="#D8F0F0", outline="#2A6A68", width=S)
    d.rectangle(R(15, 9, 25, 13), fill="#3A6ABA"); d.rectangle(R(13, 38, 27, 46), fill="#F2EEE4")
    texto(d, 20, 39, "ラムネ", F("jp", 4), "#2F5A8A")
    vtexto(d, 46, 28, "ラムネ", F("jp", 9), "#C8281E", 10)
    texto(d, 32, 59, "冷えてます", F("jp", 4), "#2F5A8A")
    d.rectangle(R(0, 0, 63.75, 63.75), outline="#F2EEE4", width=2 * S)
    return im

def afiche_cerveza():
    im = lienzo(64, 64, "#E8C060"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 64, 18), fill="#B02A20"); texto(d, 32, 3, "生ビール", F("jp", 11), "#F2EEE4")
    d.rounded_rectangle(R(16, 24, 40, 58), 3 * S, fill="#E89A20", outline="#7A4A10", width=S)  # el chop
    d.rectangle(R(16, 22, 40, 30), fill="#F8F4EA")
    d.arc(R(36, 32, 50, 48), 270, 90, fill="#7A4A10", width=3 * S)
    for k in range(5): d.ellipse(R(20 + k * 4, 36 + (k % 2) * 8, 22 + k * 4, 38 + (k % 2) * 8), fill="#F8D070")
    texto(d, 54, 26, "冷", F("jp", 9), "#B02A20"); texto(d, 54, 38, "生", F("jp", 9), "#B02A20")
    texto(d, 52, 52, "500円", F("jp", 5), "#5A1A10")
    return im

def cajon_costado():
    im = lienzo(64, 64, "#D89A2A"); d = ImageDraw.Draw(im)
    for y in range(4, 64, 8): d.line(R(0, y, 64, y), fill="#C08420", width=S)
    d.rounded_rectangle(R(22, 4, 42, 12), 3 * S, fill="#3A2410")
    d.rectangle(R(8, 22, 56, 50), fill="#E0A632", outline="#B07818", width=S)
    texto(d, 32, 25, "トラ麦酒", F("jp", 9), "#8A3A10"); texto(d, 32, 39, "TORA BEER", F("lat", 5), "#8A3A10")
    return im

def cajon_punta():
    im = lienzo(64, 64, "#D89A2A"); d = ImageDraw.Draw(im)
    for y in range(4, 64, 8): d.line(R(0, y, 64, y), fill="#C08420", width=S)
    d.rounded_rectangle(R(18, 6, 46, 16), 3 * S, fill="#3A2410")
    texto(d, 32, 30, "20", F("lat", 12), "#B07818")
    return im

def cajon_arriba():
    im = lienzo(64, 64, "#2A1A0E"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 63.75, 63.75), outline="#D89A2A", width=3 * S)
    for i in range(4):
        for j in range(3):
            cx, cy = 10 + i * 14.5, 13 + j * 19
            d.ellipse(R(cx - 5, cy - 5, cx + 5, cy + 5), fill="#4A2A12")
            d.ellipse(R(cx - 3.5, cy - 3.5, cx + 3.5, cy + 3.5), fill="#D8B040", outline="#8A6A20", width=S)
    return im

def caja_fruta(nombre, origen, fruta, hoja):
    im = lienzo(64, 64, "#B8885A"); d = ImageDraw.Draw(im)
    for y in (0, 21, 42): d.rectangle(R(0, y, 64, y + 19), fill="#C49868"); d.line(R(0, y + 19, 64, y + 19), fill="#6A4A2A", width=S)
    d.rectangle(R(6, 8, 58, 56), fill="#F0E6D0", outline="#6A4A2A", width=S)                  # etiqueta pegada
    d.ellipse(R(10, 18, 28, 36), fill=fruta, outline="#3A1A10", width=S)
    d.ellipse(R(17, 13, 25, 19), fill=hoja)
    texto(d, 43, 14, nombre, F("jp", 9), "#B02A20")
    texto(d, 43, 30, origen, F("jp", 6), "#2F3A5A")
    texto(d, 32, 44, "特選", F("jp_serif", 8), "#141010")
    return im

def caja_carton():
    im = lienzo(64, 64, "#B08A5A"); d = ImageDraw.Draw(im)
    for x in range(0, 64, 4): d.line(R(x, 0, x, 64), fill="#A47E50", width=S // 2 or 1)
    d.rectangle(R(0, 28, 64, 36), fill="#C8B490")                                              # cinta
    texto(d, 16, 6, "↑↑", F("lat", 10), "#3A2A1A")
    texto(d, 44, 8, "天地無用", F("jp", 5), "#3A2A1A")
    texto(d, 32, 42, "取扱注意", F("jp", 8), "#B02A20")
    d.rectangle(R(8, 52, 56, 60), outline="#3A2A1A", width=S)
    return im

def cartel_precio(lineas, color):
    im = lienzo(64, 64, "#F4F0E6"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 63.75, 63.75), outline="#8A8070", width=2 * S)
    y = 6
    for t, px, c in lineas:
        texto(d, 32, y, t, F("jp", px), c or color); y += px + 4
    return im

def menu(titulo, items):  # 64 x 128
    im = lienzo(64, 128, "#5A3A22"); d = ImageDraw.Draw(im)
    for y in range(0, 128, 9): d.line(R(0, y, 64, y), fill="#4A2E1A", width=S)
    d.rectangle(R(0, 0, 63.75, 127.75), outline="#2A1A0E", width=3 * S)
    d.rectangle(R(4, 4, 60, 20), fill="#E8DCC0"); texto(d, 32, 6, titulo, F("jp_serif", 10), "#2A1A0E")
    for k, (nombre, precio) in enumerate(items):
        x = 54 - k * 14
        vtexto(d, x, 26, nombre, F("jp", 8), "#F2EEE4", 9)
        vtexto(d, x, 26 + 9 * len(nombre) + 3, precio, F("jp", 6), "#E8A040", 7)
    d.ellipse(R(20, 100, 44, 124), fill="#B02A20", outline="#7A1A14", width=S)
    texto(d, 32, 104, "祭", F("jp_serif", 14), "#F2EEE4")
    return im

def maquina_frente():  # 64 x 128: abajo de la vitrina (que es aparte)
    im = lienzo(64, 128, "#E8E4DA"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 64, 14), fill="#2F5A8A"); texto(d, 32, 3, "つめた～い", F("jp", 7), "#F2EEE4")
    d.rectangle(R(6, 18, 58, 70), fill="#3A3A3A")                                               # hueco de la vitrina
    d.rectangle(R(6, 74, 58, 84), fill="#C8281E"); texto(d, 32, 75, "COLD DRINK", F("lat", 5), "#F2EEE4")
    d.rectangle(R(44, 88, 56, 104), fill="#B8B4AA", outline="#5A5A58", width=S)                 # monedas
    d.rectangle(R(49, 91, 51, 99), fill="#1A1A1A")
    d.rectangle(R(8, 106, 40, 120), fill="#141414", outline="#5A5A58", width=S)                 # salida
    texto(d, 24, 109, "取出口", F("jp", 5), "#B8B4AA")
    return im

def maquina_costado():
    im = lienzo(64, 128, "#E8E4DA"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 30, 64, 52), fill="#2F5A8A"); d.rectangle(R(0, 52, 64, 58), fill="#C8281E")
    vtexto(d, 32, 64, "冷たい", F("jp", 12), "#2F5A8A", 14)
    return im

def vitrina():
    im = lienzo(64, 64, "#F4F2EC"); d = ImageDraw.Draw(im)
    colores = ["#C8281E", "#2F5A8A", "#E0B040", "#4A7A40", "#8A5A34", "#5AB8A8", "#D86A28", "#141010"]
    r = rng(5)
    for fila in range(3):
        y = 4 + fila * 20
        for k in range(6):
            x = 3 + k * 10
            c = colores[r.integers(len(colores))]
            d.rounded_rectangle(R(x, y, x + 8, y + 13), 2 * S, fill=c, outline="#2A2A2A", width=S // 2 or 1)
            d.rectangle(R(x + 1, y + 5, x + 7, y + 8), fill="#F4F2EC")
            d.rectangle(R(x, y + 14, x + 8, y + 17), fill="#2F5A8A" if fila < 2 else "#C8281E")  # つめたい / あたたかい
    return im

def etiquetas():  # 4 tiras de 64 x 16
    im = lienzo(64, 64, "#F2EEE4"); d = ImageDraw.Draw(im)
    tiras = [("いちご", "#C8281E"), ("レモン", "#D8A020"), ("メロン", "#4A9A40"), ("みかん", "#D86A28")]
    for k, (t, c) in enumerate(tiras):
        y = k * 16
        d.rectangle(R(0, y, 64, y + 16), fill="#F2EEE4"); d.rectangle(R(0, y, 64, y + 2), fill=c); d.rectangle(R(0, y + 14, 64, y + 16), fill=c)
        d.ellipse(R(4, y + 4, 12, y + 12), fill=c)
        texto(d, 38, y + 3.5, t, F("jp", 8), c)
    return im

def faldon_yakitori():  # 128 x 32
    im = lienzo(128, 32, "#B02A20"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 26, 128, 32), fill="#7A1A14")
    for k, ch in enumerate("やきとり"):
        d.ellipse(R(8 + k * 30, 2, 30 + k * 30, 24), fill="#F2EEE4")
        texto(d, 19 + k * 30, 4, ch, F("jp", 15), "#B02A20")
    return im

def tachos():  # 64 x 64: arriba "燃えるゴミ" (verde), abajo "カン・ビン" (azul)
    im = lienzo(64, 64, "#F2EEE4"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 64, 32), fill="#F2EEE4"); d.rectangle(R(0, 26, 64, 32), fill="#2E6A3A")
    texto(d, 32, 6, "燃えるゴミ", F("jp", 9), "#2E6A3A")
    d.rectangle(R(0, 32, 64, 64), fill="#F2EEE4"); d.rectangle(R(0, 58, 64, 64), fill="#2F5A8A")
    texto(d, 32, 38, "カン・ビン", F("jp", 9), "#2F5A8A")
    return im

# celda: (columna, fila, ancho, alto) en celdas de 64 px. Lo mismo en AtmosphereBuilder.FairAtlas.cs.
OBJETOS = {
    "HieleraFrente": ((0, 0, 1, 1), hielera_frente), "HieleraCostado": ((1, 0, 1, 1), hielera_costado),
    "HieleraTapa": ((2, 0, 1, 1), hielera_tapa), "BanderaHielo": ((3, 0, 1, 1), bandera_hielo),
    "BanderaTakoyaki": ((4, 0, 1, 1), bandera_takoyaki), "BanderaKingyo": ((5, 0, 1, 1), bandera_kingyo),
    "AficheRamune": ((6, 0, 1, 1), afiche_ramune), "AficheCerveza": ((7, 0, 1, 1), afiche_cerveza),
    "CajonCostado": ((0, 1, 1, 1), cajon_costado), "CajonPunta": ((1, 1, 1, 1), cajon_punta),
    "CajonArriba": ((2, 1, 1, 1), cajon_arriba),
    "CajaManzana": ((3, 1, 1, 1), lambda: caja_fruta("りんご", "青森県産", "#C8281E", "#4A7A40")),
    "CajaMandarina": ((4, 1, 1, 1), lambda: caja_fruta("みかん", "愛媛県産", "#E8801E", "#4A7A40")),
    "CajaCarton": ((5, 1, 1, 1), caja_carton),
    "PrecioFruta": ((6, 1, 1, 1), lambda: cartel_precio([("一盛", 10, "#141010"), ("三百円", 12, "#C8281E"), ("甘いよ！", 7, "#2F5A8A")], "#141010")),
    "PrecioJuego": ((7, 1, 1, 1), lambda: cartel_precio([("一回", 10, "#141010"), ("二百円", 12, "#C8281E"), ("景品あり", 7, "#2F5A8A")], "#141010")),
    "MenuBebidas": ((0, 2, 1, 2), lambda: menu("お品書き", [("ラムネ", "百五十"), ("かき氷", "三百"), ("冷やし飴", "二百"), ("麦酒", "五百")])),
    "MenuComida": ((1, 2, 1, 2), lambda: menu("お品書き", [("焼きそば", "四百"), ("たこ焼", "五百"), ("フランク", "三百"), ("お好み焼", "六百")])),
    "MaquinaFrente": ((2, 2, 1, 2), maquina_frente), "MaquinaCostado": ((3, 2, 1, 2), maquina_costado),
    "Vitrina": ((4, 2, 1, 1), vitrina), "Etiquetas": ((4, 3, 1, 1), etiquetas),
    "FaldonYakitori": ((5, 2, 2, 0.5), faldon_yakitori), "Tachos": ((5, 3, 1, 1), tachos),
    "PrecioGeneral": ((6, 3, 1, 1), lambda: cartel_precio([("全品", 10, "#141010"), ("五百円", 12, "#C8281E"), ("どうぞ", 7, "#2F5A8A")], "#141010")),
}

def gastar(img, seed):
    """Lo pintado, usado: un contorno oscuro, ruido, manchitas y un poco menos de color."""
    h, w = img.shape[:2]
    img = np.round(img * 15) / 15
    img[0] *= 0.7; img[-1] *= 0.7; img[:, 0] *= 0.7; img[:, -1] *= 0.7
    no = fbm(w, seed, alto=h)
    img = img * (0.9 + 0.18 * no[..., None])
    r = rng(seed)
    for _ in range(int(h * w / 420)):
        x, y = r.integers(0, w), r.integers(0, h); img[y, x] *= 0.78
    img[: max(1, h // 32)] *= 0.9; img[-max(1, h // 32):] *= 0.86
    return np.clip(desaturar(img, 0.1), 0, 1)

def hoja_objetos():
    out = np.zeros((256, 512, 3), np.float32); out[:] = 0.5
    for k, (nombre, ((c, f, w, h), dib)) in enumerate(OBJETOS.items()):
        W, H = int(64 * w), int(64 * h)
        im = dib().resize((W, H), Image.BOX)
        arr = gastar(np.asarray(im).astype(np.float32) / 255, 500 + k * 13)
        y0, x0 = int(f * 64), int(c * 64)
        out[y0:y0 + H, x0:x0 + W] = arr
    return out

def guardar(img, ruta):
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(ruta)
    print("  " + os.path.relpath(ruta))

if __name__ == "__main__":
    os.makedirs(SALIDA, exist_ok=True)
    guardar(atlas(), os.path.join(SALIDA, "FeriaAtlas.png"))
    guardar(hoja_objetos(), os.path.join(SALIDA, "FeriaObjetos.png"))
