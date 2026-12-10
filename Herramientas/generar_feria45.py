# -*- coding: utf-8 -*-
"""
Paso 45: pinta tres texturas de la feria, en el mismo estilo que generar_objetos.py (pintado a
4x, reducido, y "usado" con gastar()):

  FeriaPlantas.png    (256 x 256, con alfa)  matas de hojas para los arboles, helecho, hortensia,
                      arbustos, corteza, macetas y tierra. Celdas de 64 px (ver PLANTAS).
  FeriaInteriores.png (512 x 256, con alfa)  lo que se ve detras de los vidrios: las paredes, el piso
                      y el techo de cuatro locales (almacen, tienda, restaurante y farmacia) para la
                      "habitacion falsa" del shader PS1 Interior, el reflejo del vidrio, y las latas,
                      los botones y el fondo de las maquinas expendedoras (ver INTERIORES).
  FeriaFiesta.png     (512 x 256)  los farolitos con kanji, la tela roja y blanca del escenario, el
                      taiko, los precios, la placa del arco, los carteles de los estantes, el enrejado,
                      el tablero y el telon del escenario (ver FIESTA).

Si se mueve una celda aca, hay que moverla en Assets/_Project/Editor/AtmosphereBuilder.FairDetail.cs.

Uso:  python Herramientas/generar_feria45.py      (despues: Callejones > Feria de dia)
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import generar_objetos as G
from generar_objetos import hx, rng, fbm, ruido, desaturar, gastar, texto, vtexto, F

SALIDA = os.path.join(AQUI, "..", "Assets", "_Project", "Textures", "Feria")
S = G.S  # se pinta a 4x

def R(*v): return [x * S for x in v]
def lienzo(w, h, color): return Image.new("RGB", (w * S, h * S), color)
def lienzo_a(w, h): return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
def col(c): return tuple(int(v * 255) for v in c)

def reducir_rgb(im, seed=None, usar=True):
    w, h = im.size[0] // S, im.size[1] // S
    a = np.asarray(im.convert("RGB").resize((w, h), Image.BOX)).astype(np.float32) / 255
    return gastar(a, seed) if usar else a

def reducir_rgba(a4, w, h):
    """De 4x a 1x con alfa por mayoria (recorte duro) y color promedio de lo opaco."""
    H, W = a4.shape[:2]; s = H // h
    a = a4[..., 3].reshape(h, s, w, s).mean(axis=(1, 3))
    c = (a4[..., :3] * a4[..., 3:4]).reshape(h, s, w, s, 3).sum(axis=(1, 3))
    c = c / np.maximum(a4[..., 3].reshape(h, s, w, s).sum(axis=(1, 3))[..., None], 1e-6)
    out = np.zeros((h, w, 4), np.float32); out[..., :3] = np.round(c * 20) / 20; out[..., 3] = (a > 0.45)
    return out

# ======================================================================== PLANTAS

VERDES = [hx("#1E3018"), hx("#2C4624"), hx("#3E6232"), hx("#56803E"), hx("#7AA048"), hx("#A2C060")]
OSCUROS = [hx("#162414"), hx("#22381E"), hx("#30502A"), hx("#466C38"), hx("#628A46"), hx("#84A85A")]
CLAROS = [hx("#2A4020"), hx("#3E5E2A"), hx("#5A8238"), hx("#7AA244"), hx("#A0C054"), hx("#C8DA78")]
GINKGO = [hx("#3A4A1C"), hx("#56682A"), hx("#7C8E34"), hx("#A4B040"), hx("#C8C858"), hx("#E2DC84")]

def mata(w, h, seed, n, verdes=VERDES, forma="mata", flores=None):
    """Mata de hojas pintada: bochas con su luz (arriba a la izquierda), sombra abajo, contorno
    oscuro y algunos huecos de luz en el borde. flores: colores de racimos encima (o None)."""
    W, H = w * S, h * S; r = rng(seed)
    colr = np.zeros((H, W, 3), np.float32); alpha = np.zeros((H, W), np.float32)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    cx, cy = W * 0.5, H * 0.52
    rx, ry, rr = {"mata": (W * 0.26, H * 0.24, 0.19), "alta": (W * 0.2, H * 0.3, 0.16), "baja": (W * 0.32, H * 0.16, 0.18)}[forma]
    if forma == "baja": cy = H * 0.62
    centros = []
    while len(centros) < n:
        a = r.random() * 6.283; d = math.sqrt(r.random())
        centros.append((cx + math.cos(a) * d * rx, cy + math.sin(a) * d * ry))
    centros.sort(key=lambda p: -p[1] + r.random() * H * 0.15)
    hojas = fbm(W, seed + 3, (16, 32, 64), (0.4, 0.35, 0.25), alto=H)
    pal = np.stack(verdes)
    for i, (px, py) in enumerate(centros):
        rad = (rr * 0.75 + r.random() * rr * 0.5) * min(W, H)
        dx, dy = (xx - px) / rad, (yy - py) / rad
        ang = np.arctan2(dy, dx)
        bord = 1.0 + 0.10 * np.sin(ang * (7 + i % 5) + i) + 0.10 * (hojas - 0.5) * 3
        dist = np.sqrt(dx * dx + dy * dy); m = dist < bord
        if not m.any(): continue
        lum = np.clip((dx * 0.6 + dy * 0.8) * -0.55 + 0.45, 0, 1)
        alto_ = np.clip(1.0 - (py - (cy - ry)) / (2 * ry), 0, 1)
        v = lum * 0.7 + alto_ * 0.3 + (hojas - 0.5) * 0.35
        v = np.where(dist > bord - 0.12, v - 0.28, v)
        idx = np.clip((v * len(verdes)).astype(int), 0, len(verdes) - 1)
        colr[m] = pal[idx][m]; alpha[m] = 1
    if flores:
        for k in range(int(n * 0.45)):
            a = r.random() * 6.283; d = math.sqrt(r.random()) * 0.9
            px, py = cx + math.cos(a) * d * rx, cy + math.sin(a) * d * ry - H * 0.03
            rad = min(W, H) * (0.05 + r.random() * 0.03)
            dx, dy = (xx - px) / rad, (yy - py) / rad; dist = np.sqrt(dx * dx + dy * dy)
            m = (dist < 1.0 + 0.25 * (hojas - 0.5) * 4) & (alpha > 0)
            lum = np.clip(-(dx * 0.6 + dy * 0.8) * 0.5 + 0.5, 0, 1)
            c = np.where(lum[..., None] > 0.62, flores[2], np.where(lum[..., None] > 0.3, flores[1], flores[0]))
            colr[m] = c[m]
    dc = np.sqrt(((xx - cx) / (rx * 1.35)) ** 2 + ((yy - cy) / (ry * 1.35)) ** 2)
    alpha[(fbm(W, seed + 11, (8, 16, 32), (0.5, 0.3, 0.2), alto=H) < 0.36) & (dc > 0.75)] = 0
    return reducir_rgba(np.concatenate([colr, alpha[..., None]], -1), w, h)

def helecho(n, seed):
    N = n * S; im = lienzo_a(n, n); d = ImageDraw.Draw(im); r = rng(seed); cx, base = N / 2, N - 3
    fr = []
    for k in range(13):
        ang = math.radians(-152 + k * 10 + r.integers(-4, 5)); fr.append((abs(math.cos(ang)), ang))
    fr.sort(reverse=True)
    for j, (_, ang) in enumerate(fr):
        L = N * (0.80 + r.random() * 0.15) * (0.8 if abs(math.cos(ang)) > 0.7 else 1)
        pts = [(cx + math.cos(ang) * L * t, base + math.sin(ang) * L * t + L * 0.22 * t * t) for t in np.linspace(0, 1, 16)]
        for i in range(1, len(pts)):
            px, py = pts[i]; t = i / len(pts); ln = (1 - t * 0.8) * N * 0.12
            tone = VERDES[2 + (i // 3 + j) % 3] if t > 0.15 else VERDES[1]
            tx, ty = pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]; tn = math.hypot(tx, ty) + 1e-6
            nx, ny = -ty / tn, tx / tn
            for sg in (-1, 1):
                ex, ey = px + nx * ln * sg + tx / tn * ln * 0.6, py + ny * ln * sg + ty / tn * ln * 0.6
                d.polygon([(px, py), (ex, ey), (px + tx / tn * ln * 0.5, py + ty / tn * ln * 0.5)], fill=col(tone) + (255,))
        d.line(pts, fill=col(VERDES[0]) + (255,), width=max(2, S // 2))
    return reducir_rgba(np.asarray(im).astype(np.float32) / 255, n, n)

def ajisai(n, seed):
    N = n * S; im = lienzo_a(n, n); d = ImageDraw.Draw(im); r = rng(seed)
    for k in range(18):
        x, y = r.random() * N * 0.8 + N * 0.1, N * 0.38 + r.random() * N * 0.56; w = N * (0.12 + r.random() * 0.06)
        d.ellipse([x - w, y - w * 0.6, x + w, y + w * 0.6], fill=col(VERDES[1 + r.integers(0, 3)]) + (255,))
        d.line([x - w * 0.8, y, x + w * 0.8, y], fill=col(VERDES[0]) + (255,), width=S // 2 + 1)
    flores = [("#4A64B8", "#7A90D8", "#B8C4EE"), ("#7A4AA8", "#A47AC8", "#D2B8E8"), ("#C86A9A", "#E098BC", "#F2CADC")]
    for k in range(5):
        x, y = N * (0.18 + r.random() * 0.64), N * (0.2 + r.random() * 0.38); Rr = N * (0.12 + r.random() * 0.05)
        pal = flores[(k + seed) % 3]
        for j in range(44):
            a = r.random() * 6.28; dd = math.sqrt(r.random()) * Rr
            px, py = x + math.cos(a) * dd, y + math.sin(a) * dd
            lum = (-(px - x) * 0.6 - (py - y) * 0.8) / Rr * 0.5 + 0.5
            c = pal[2] if lum > 0.7 else pal[1] if lum > 0.35 else pal[0]
            s = S * 1.6; d.rectangle([px - s, py - s, px + s, py + s], fill=c)
    return reducir_rgba(np.asarray(im).astype(np.float32) / 255, n, n)

def hojas_largas(n, seed):
    """Aspidistra: hojas largas y anchas que salen de abajo (macetas de las casas)."""
    N = n * S; im = lienzo_a(n, n); d = ImageDraw.Draw(im); r = rng(seed); cx, base = N / 2, N - 2
    for k in range(11):
        ang = math.radians(-150 + k * 12 + r.integers(-6, 7)); L = N * (0.62 + r.random() * 0.3)
        tip = (cx + math.cos(ang) * L, base + math.sin(ang) * L * 0.95 + L * 0.12)
        mid = (cx + math.cos(ang) * L * 0.5, base + math.sin(ang) * L * 0.5)
        nx, ny = -math.sin(ang), math.cos(ang); w = N * 0.07
        tone = VERDES[2 + k % 3]
        d.polygon([(cx - nx * w * 0.2, base - ny * w * 0.2), (mid[0] + nx * w, mid[1] + ny * w), tip,
                   (mid[0] - nx * w, mid[1] - ny * w), (cx + nx * w * 0.2, base + ny * w * 0.2)], fill=col(tone) + (255,))
        d.line([(cx, base), mid, tip], fill=col(VERDES[min(5, 3 + k % 3)]) + (255,), width=max(1, S // 2))
    return reducir_rgba(np.asarray(im).astype(np.float32) / 255, n, n)

def corteza(w, h, seed, base="#5A3E2A"):
    img = np.zeros((h, w, 3), np.float32); img[:] = hx(base)
    img *= (0.7 + 0.5 * (ruido(w, 6, seed, alto=h) * 0.6 + ruido(w, 12, seed + 1, alto=h) * 0.4))[..., None]
    r = rng(seed)
    for k in range(5):
        xc = r.integers(0, w)
        for y in range(h):
            xc = (xc + r.integers(-1, 2)) % w; img[y, xc] *= 0.55
    for k in range(6):  # marcas horizontales (lenticelas)
        y, x = r.integers(0, h), r.integers(0, w - 4); img[y, x:x + 3] *= 1.25
    return np.round(np.clip(img, 0, 1) * 20) / 20

def maceta(n, base, seed, esmalte=False):
    img = np.zeros((n, n, 3), np.float32); img[:] = hx(base)
    img *= (0.88 + 0.22 * fbm(n, seed))[..., None]
    img[:4] *= 1.12; img[4] *= 0.7
    if esmalte:
        img[n // 2:n // 2 + 2] *= 0.8
        img[:, n // 3] = np.minimum(img[:, n // 3] * 1.35, 1)
    img = G.mugre(img, seed)
    return np.round(np.clip(img, 0, 1) * 20) / 20

def tierra(n, seed):
    img = np.zeros((n, n, 3), np.float32); img[:] = hx("#3A2A1E")
    img *= (0.75 + 0.5 * ruido(n, 16, seed))[..., None]
    return np.round(img * 20) / 20

def con_alfa(a):
    return np.concatenate([a, np.ones(a.shape[:2] + (1,), np.float32)], -1) if a.shape[2] == 3 else a

# (x, y, ancho, alto) en pixeles
PLANTAS = {
    "Mata1": (0, 0, 64, 64), "Mata2": (64, 0, 64, 64), "Mata3": (128, 0, 64, 64), "MataFlor": (192, 0, 64, 64),
    "Helecho": (0, 64, 64, 64), "Hortensia": (64, 64, 64, 64), "Arbusto": (128, 64, 64, 64), "HojasLargas": (192, 64, 64, 64),
    "Corteza": (0, 128, 32, 64), "CortezaClara": (32, 128, 32, 64),
    "Terracota": (64, 128, 32, 32), "Esmalte": (96, 128, 32, 32), "Cemento": (64, 160, 32, 32), "Tierra": (96, 160, 32, 32),
    "MataGinkgo": (128, 128, 64, 64), "MataAlta": (192, 128, 64, 64),
}

def hoja_plantas():
    out = np.zeros((256, 256, 4), np.float32)
    def put(nombre, a):
        x, y, w, h = PLANTAS[nombre]; out[y:y + h, x:x + w] = con_alfa(a)
    put("Mata1", mata(64, 64, 21, 18))
    put("Mata2", mata(64, 64, 91, 16, OSCUROS))
    put("Mata3", mata(64, 64, 33, 17, CLAROS))
    put("MataFlor", mata(64, 64, 45, 17, VERDES, flores=[hx("#B03A6A"), hx("#D8609A"), hx("#F2A8C8")]))
    put("Helecho", helecho(64, 31))
    put("Hortensia", ajisai(64, 41))
    put("Arbusto", mata(64, 64, 55, 22, VERDES, forma="baja"))
    put("HojasLargas", hojas_largas(64, 57))
    put("Corteza", corteza(32, 64, 71)); put("CortezaClara", corteza(32, 64, 73, "#7A6A58"))
    put("Terracota", maceta(32, "#A85A34", 61)); put("Esmalte", maceta(32, "#2E5A8A", 62, esmalte=True))
    put("Cemento", maceta(32, "#9A948A", 63)); put("Tierra", tierra(32, 72))
    put("MataGinkgo", mata(64, 64, 77, 17, GINKGO))
    put("MataAlta", mata(64, 64, 81, 15, OSCUROS, forma="alta"))
    return out

# ======================================================================== INTERIORES

PROD = ["#C8281E", "#2F5A8A", "#E0B040", "#4A9A40", "#D86A28", "#E8E2D0", "#5AB8A8", "#8A3A8A", "#F2C8D0", "#141010"]

def productos(d, x0, y0, x1, y1, seed, alto=6, ancho=(3, 6), pal=PROD):
    r = rng(seed); x = x0
    while x < x1 - 1:
        w = int(r.integers(ancho[0], ancho[1] + 1)); c = pal[r.integers(len(pal))]; h = alto - int(r.integers(0, 3))
        d.rectangle(R(x, y1 - h, min(x + w - 1, x1), y1), fill=c)
        if w >= 4: d.rectangle(R(x + 1, y1 - h + 2, min(x + w - 2, x1), y1 - h + 3), fill="#F2EEE4")
        x += w

def almacen_fondo():
    im = lienzo(64, 64, "#E4E8E0"); d = ImageDraw.Draw(im)
    for f in range(4):
        y = 12 + f * 13
        productos(d, 2, y, 62, y + 9, 300 + f, alto=8)
        d.rectangle(R(0, y + 9, 64, y + 11), fill="#8A8E86")
        for x in (10, 30, 50): d.rectangle(R(x, y + 9, x + 5, y + 11), fill="#E8E040")   # precios
    d.rectangle(R(0, 0, 64, 8), fill="#C8281E"); texto(d, 32, 1, "お弁当", F("jp", 6), "#F2EEE4")
    return im

def almacen_costado():
    im = lienzo(64, 64, "#C4CCC8"); d = ImageDraw.Draw(im)
    for k in range(3):
        x = 1 + k * 21
        d.rectangle(R(x, 6, x + 20, 62), fill="#E8F4F0", outline="#7A8A86", width=S // 2)
        for f in range(5): productos(d, x + 1, 8 + f * 11, x + 19, 16 + f * 11, 400 + k * 9 + f, alto=7, ancho=(2, 3))
        d.rectangle(R(x + 17, 26, x + 18, 40), fill="#B8C4C0")
    d.rectangle(R(0, 0, 64, 5), fill="#2F5A8A"); texto(d, 32, 0.3, "冷たい飲み物", F("jp", 4), "#F2EEE4")
    return im

def piso(base, junta, paso=16):
    im = lienzo(64, 64, base); d = ImageDraw.Draw(im)
    for k in range(0, 64, paso):
        d.line(R(k, 0, k, 64), fill=junta, width=S // 2); d.line(R(0, k, 64, k), fill=junta, width=S // 2)
    return im

def piso_madera():
    im = lienzo(64, 64, "#8A5A34"); d = ImageDraw.Draw(im)
    r = rng(5)
    for k in range(0, 64, 8):
        d.rectangle(R(0, k, 64, k + 8), fill=["#8A5A34", "#7E5230", "#94623A"][r.integers(3)])
        d.line(R(0, k, 64, k), fill="#4A2E1A", width=S // 2)
        x = r.integers(8, 56); d.line(R(x, k, x, k + 8), fill="#4A2E1A", width=S // 2)
    return im

def techo(base, luz, lampara=False):
    im = lienzo(64, 64, base); d = ImageDraw.Draw(im)
    if lampara:
        d.ellipse(R(20, 20, 44, 44), fill=luz); d.ellipse(R(24, 24, 40, 40), fill="#FFFFFF")
        for x in (0, 32): d.rectangle(R(x, 0, x + 3, 64), fill="#4A2E1A")
    else:
        for y in (14, 46): d.rectangle(R(8, y - 2, 56, y + 2), fill=luz)
        for k in range(0, 64, 32): d.line(R(k, 0, k, 64), fill="#C8CCC4", width=S // 2)
    return im

def tienda_fondo():  # estantes con mascaras, abanicos, daruma, kokeshi y cajas
    im = lienzo(64, 64, "#C8A878"); d = ImageDraw.Draw(im)
    r = rng(611)
    for f in range(3):
        y = 20 + f * 15
        d.rectangle(R(0, y, 64, y + 2), fill="#6A4424")
        x = 2
        while x < 60:
            k = r.integers(5)
            if k == 0:   # daruma
                d.ellipse(R(x, y - 9, x + 8, y), fill="#C8281E"); d.ellipse(R(x + 2, y - 7, x + 6, y - 4), fill="#F2E8D8"); x += 10
            elif k == 1:  # kokeshi
                d.rectangle(R(x + 1, y - 9, x + 5, y), fill=["#C8281E", "#2F5A8A", "#E0B040"][r.integers(3)]); d.ellipse(R(x, y - 13, x + 6, y - 7), fill="#F2DCC0")
                d.chord(R(x, y - 13, x + 6, y - 8), 180, 360, fill="#141010"); x += 8
            elif k == 2:  # caja
                c = PROD[r.integers(len(PROD))]; d.rectangle(R(x, y - 8, x + 9, y), fill=c); d.rectangle(R(x + 2, y - 6, x + 7, y - 4), fill="#F2EEE4"); x += 11
            elif k == 3:  # mascara de zorro chica
                d.ellipse(R(x, y - 10, x + 8, y - 1), fill="#F4F0E6"); d.line(R(x + 2, y - 6, x + 3, y - 7), fill="#C8281E", width=S); d.line(R(x + 5, y - 7, x + 6, y - 6), fill="#C8281E", width=S); x += 10
            else:        # abanico (uchiwa)
                d.ellipse(R(x, y - 12, x + 8, y - 4), fill=["#2F5A8A", "#E8E2D0", "#D86A28"][r.integers(3)]); d.line(R(x + 4, y - 4, x + 4, y), fill="#6A4424", width=S); x += 10
    # tenugui colgados arriba
    for k in range(5):
        c = ["#2F5A8A", "#C8281E", "#E8E2D0", "#4A9A40", "#8A3A8A"][k]
        d.rectangle(R(2 + k * 12.5, 1, 11 + k * 12.5, 15), fill=c)
        for j in range(3): d.line(R(3 + k * 12.5, 4 + j * 4, 10 + k * 12.5, 4 + j * 4), fill="#F2EEE4", width=S // 2)
    return im

def tienda_costado():
    im = lienzo(64, 64, "#B89868"); d = ImageDraw.Draw(im); r = rng(612)
    for f in range(4):
        y = 14 + f * 13
        d.rectangle(R(0, y, 64, y + 2), fill="#6A4424")
        productos(d, 1, y - 10, 63, y, 700 + f, alto=9, ancho=(4, 7), pal=["#C8281E", "#2F5A8A", "#E0B040", "#E8E2D0", "#4A9A40", "#6A4424"])
    d.rectangle(R(0, 0, 64, 4), fill="#6A4424")
    return im

def restaurante_fondo():  # pasaplatos con noren, tablitas del menu, mostrador y banquetas
    im = lienzo(64, 64, "#D8C8A8"); d = ImageDraw.Draw(im)
    menu = ["ラーメン", "餃子", "炒飯", "定食", "麦酒", "焼鳥", "冷奴", "枝豆"]
    for k, t in enumerate(menu):
        x = 1 + k * 8
        d.rectangle(R(x, 2, x + 7, 22), fill="#E8DCC0", outline="#6A4424", width=S // 2)
        vtexto(d, x + 3.5, 3, t[:3], F("jp", 5), "#141010", 6)
    d.rectangle(R(16, 24, 48, 44), fill="#2A2420")                       # pasaplatos
    for k in range(3): d.rectangle(R(17 + k * 10.5, 24, 26 + k * 10.5, 34), fill="#2F3A6A")   # noren
    texto(d, 32, 25.5, "らあめん", F("jp", 4), "#F2EEE4")
    d.rectangle(R(0, 44, 64, 50), fill="#8A5A34"); d.rectangle(R(0, 50, 64, 64), fill="#6A4424")  # mostrador
    for k in range(4):                                                   # banquetas
        x = 5 + k * 16
        d.ellipse(R(x, 52, x + 8, 56), fill="#C8281E"); d.rectangle(R(x + 3, 56, x + 5, 64), fill="#3A3A3A")
    return im

def restaurante_costado():
    im = lienzo(64, 64, "#CDBB98"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 18, 64, 20), fill="#6A4424")
    for k in range(9):  # botellas de sake
        x = 3 + k * 7
        d.rectangle(R(x, 8, x + 4, 18), fill=["#2E5A3A", "#6A3A1A", "#E8E2D0"][k % 3]); d.rectangle(R(x + 1, 5, x + 3, 8), fill="#2A2A2A")
        d.rectangle(R(x, 11, x + 4, 14), fill="#F2EEE4")
    d.rectangle(R(6, 26, 28, 52), fill="#E8E2D0", outline="#6A4424", width=S // 2)          # afiche de cerveza
    d.ellipse(R(10, 30, 24, 44), fill="#E0B040"); texto(d, 17, 45, "生", F("jp", 6), "#C8281E")
    d.rectangle(R(36, 28, 60, 46), fill="#141010"); d.rectangle(R(38, 30, 58, 44), fill="#4A6A8A")  # tele
    d.rectangle(R(0, 54, 64, 64), fill="#8A5A34")
    return im

def farmacia_fondo():
    im = lienzo(64, 64, "#EEF0EA"); d = ImageDraw.Draw(im)
    for f in range(4):
        y = 14 + f * 12
        productos(d, 2, y, 62, y + 8, 900 + f, alto=7, ancho=(3, 5), pal=["#FFFFFF", "#4A9A40", "#2F5A8A", "#E0B040", "#F2C8D0", "#5AB8A8"])
        d.rectangle(R(0, y + 8, 64, y + 10), fill="#A8B0A8")
    d.rectangle(R(0, 0, 64, 8), fill="#4A9A40"); texto(d, 32, 1, "くすり", F("jp", 6), "#FFFFFF")
    return im

def farmacia_costado():
    im = lienzo(64, 64, "#E4E8E2"); d = ImageDraw.Draw(im)
    for f in range(5):
        y = 10 + f * 11
        productos(d, 1, y, 63, y + 7, 950 + f, alto=6, ancho=(2, 4), pal=["#FFFFFF", "#4A9A40", "#2F5A8A", "#E0B040", "#D86A28"])
        d.rectangle(R(0, y + 7, 64, y + 9), fill="#A8B0A8")
    return im

def reflejo():  # 64 x 64 con alfa: rayas de luz del vidrio
    a = np.zeros((64, 64, 4), np.float32); a[..., :3] = 1.0
    y, x = np.mgrid[0:64, 0:64]
    for c0, w, k in ((10, 6, 0.3), (24, 2, 0.22), (44, 10, 0.14)):
        a[..., 3] = np.maximum(a[..., 3], (np.abs((x + y * 0.8) - c0 * 1.6) < w) * k)
    a[..., 3] += 0.05
    return a

LATAS = [("#C8281E", "コーラ"), ("#2F5A8A", "ソーダ"), ("#E0B040", "レモン"), ("#4A9A40", "お茶"),
         ("#141010", "珈琲"), ("#E8E2D0", "牛乳"), ("#D86A28", "みかん"), ("#5AB8A8", "天然水")]

def latas():  # 8 latas de 16 x 32 (4 x 2)
    im = lienzo(64, 64, "#808080"); d = ImageDraw.Draw(im)
    for i, (c, t) in enumerate(LATAS):
        x, y = (i % 4) * 16, (i // 4) * 32
        d.rectangle(R(x, y, x + 16, y + 32), fill=c)
        d.rectangle(R(x, y, x + 16, y + 3), fill="#B8B8B4"); d.rectangle(R(x, y + 29, x + 16, y + 32), fill="#8A8A86")
        claro = "#F2EEE4" if c not in ("#E8E2D0", "#E0B040") else "#C8281E"
        d.rectangle(R(x + 2, y + 8, x + 14, y + 22), fill=claro)
        vtexto(d, x + 8, y + 9, t[:2], F("jp", 5), c if claro != "#C8281E" else "#F2EEE4", 6)
        d.line(R(x + 4, y + 4, x + 4, y + 28), fill="#FFFFFF", width=S // 2)
    return im

def botones():  # 4 tiras de 64 x 16: precios y botones
    im = lienzo(64, 64, "#E8E4DA"); d = ImageDraw.Draw(im)
    precios = ["120", "130", "150", "100"]
    for f in range(4):
        y = f * 16
        d.rectangle(R(0, y, 64, y + 16), fill="#2F5A8A" if f < 3 else "#C8281E")
        for k in range(6):
            x = 1 + k * 10.5
            d.rectangle(R(x, y + 3, x + 9, y + 9), fill="#141010"); texto(d, x + 4.5, y + 3.5, precios[(f + k) % 4], F("lat", 4), "#E8E040")
            d.ellipse(R(x + 3, y + 10, x + 6, y + 13), fill="#E8E2D0")
    return im

def fondo_maquina():
    im = lienzo(64, 64, "#F4F2EC"); d = ImageDraw.Draw(im)
    for y in range(0, 64, 2):
        g = int(244 - y * 0.6); d.rectangle(R(0, y, 64, y + 2), fill=(g, g - 2, g - 8))
    d.rectangle(R(0, 0, 64, 3), fill="#FFFFFF")
    return im

INTERIORES = {
    "AlmacenFondo": (0, 0), "AlmacenCostado": (64, 0), "AlmacenPiso": (128, 0), "AlmacenTecho": (192, 0),
    "TiendaFondo": (256, 0), "TiendaCostado": (320, 0), "TiendaPiso": (384, 0), "TiendaTecho": (448, 0),
    "RestauranteFondo": (0, 64), "RestauranteCostado": (64, 64), "RestaurantePiso": (128, 64), "RestauranteTecho": (192, 64),
    "FarmaciaFondo": (256, 64), "FarmaciaCostado": (320, 64), "Reflejo": (384, 64), "Latas": (448, 64),
    "Botones": (0, 128), "FondoMaquina": (64, 128),
}

def hoja_interiores():
    out = np.zeros((256, 512, 4), np.float32); out[..., 3] = 1
    dib = {
        "AlmacenFondo": almacen_fondo, "AlmacenCostado": almacen_costado,
        "AlmacenPiso": lambda: piso("#D0D2C8", "#AEB0A6"), "AlmacenTecho": lambda: techo("#E8ECE4", "#FFFFFF"),
        "TiendaFondo": tienda_fondo, "TiendaCostado": tienda_costado, "TiendaPiso": piso_madera,
        "TiendaTecho": lambda: techo("#C8B08A", "#FFE6B0", lampara=True),
        "RestauranteFondo": restaurante_fondo, "RestauranteCostado": restaurante_costado,
        "RestaurantePiso": lambda: piso("#4A4440", "#2A2622", 32), "RestauranteTecho": lambda: techo("#5A3A22", "#F0B060", lampara=True),
        "FarmaciaFondo": farmacia_fondo, "FarmaciaCostado": farmacia_costado,
        "Latas": latas, "Botones": botones, "FondoMaquina": fondo_maquina,
    }
    for k, (nombre, (x, y)) in enumerate(INTERIORES.items()):
        if nombre == "Reflejo": out[y:y + 64, x:x + 64] = reflejo(); continue
        usar = nombre not in ("AlmacenTecho", "TiendaTecho", "RestauranteTecho", "FondoMaquina", "Botones", "Latas")
        a = reducir_rgb(dib[nombre](), 1200 + k * 13, usar)
        if not usar: a = desaturar(a, 0.08)
        out[y:y + 64, x:x + 64, :3] = a
    return out

# ======================================================================== FIESTA

def farol(papel, tinta, kanji, seed, borde="#141010"):
    """Papel del farolito para envolverlo: el kanji dos veces (adelante y atras), varillas y las
    bandas negras de arriba y de abajo (que tambien tapan los extremos)."""
    im = lienzo(64, 64, papel); d = ImageDraw.Draw(im)
    for y in range(13, 52, 4): d.line(R(0, y, 64, y), fill=tuple(int(c * 0.82) for c in Image.new("RGB", (1, 1), papel).getpixel((0, 0))), width=S // 2)
    f = F("jp_serif", 24)
    for cx in (16, 48): texto(d, cx, 20, kanji, f, tinta, anchor="mt")
    d.rectangle(R(0, 0, 64, 11), fill=borde); d.rectangle(R(0, 53, 64, 64), fill=borde)
    d.line(R(0, 9, 64, 9), fill="#B8902E", width=S // 2); d.line(R(0, 55, 64, 55), fill="#B8902E", width=S // 2)
    a = np.asarray(im.resize((64, 64), Image.BOX)).astype(np.float32) / 255
    y = np.linspace(-1, 1, 64)[:, None]
    a[11:53] *= (1.0 - 0.18 * y[11:53] ** 2)[..., None]       # mas claro en el medio (la luz de adentro)
    return np.clip(desaturar(a * (0.95 + 0.08 * fbm(64, seed)[..., None]), 0.06), 0, 1)

def kohaku():
    im = lienzo(64, 64, "#F2EEE4"); d = ImageDraw.Draw(im)
    for k in range(4):
        if k % 2 == 0: d.rectangle(R(k * 16, 0, k * 16 + 16, 64), fill="#C8281E")
    d.rectangle(R(0, 0, 64, 5), fill="#2A2A3A")
    for x in range(4, 64, 16): d.ellipse(R(x - 1, 1.5, x + 1, 3.5), fill="#C8C8C0")
    a = np.asarray(im.resize((64, 64), Image.BOX)).astype(np.float32) / 255
    x = np.arange(64)[None, :]
    a *= (0.92 + 0.1 * np.sin(x / 64 * np.pi * 8))[..., None]   # pliegues
    return gastar(a, 1501)

def taiko_piel():
    im = lienzo(64, 64, "#3A1E14"); d = ImageDraw.Draw(im)
    d.ellipse(R(2, 2, 62, 62), fill="#5A2E1A")
    for k in range(24):
        a = k / 24 * 6.283; d.ellipse(R(32 + math.cos(a) * 28.5 - 1, 32 + math.sin(a) * 28.5 - 1, 32 + math.cos(a) * 28.5 + 1, 32 + math.sin(a) * 28.5 + 1), fill="#C8A040")
    d.ellipse(R(6, 6, 58, 58), fill="#E2CFA2")
    for k in range(3):  # mitsudomoe
        a = k / 3 * 6.283 - 1.2
        hxp, hyp = 32 + math.cos(a) * 8, 32 + math.sin(a) * 8
        d.ellipse(R(hxp - 6, hyp - 6, hxp + 6, hyp + 6), fill="#C8281E")
        for j in range(12):
            t = j / 12; aa = a + t * 1.9; rr = 8 + t * 7; s = 5 * (1 - t) + 0.8
            px, py = 32 + math.cos(aa) * rr, 32 + math.sin(aa) * rr
            d.ellipse(R(px - s, py - s, px + s, py + s), fill="#C8281E")
    return gastar(np.asarray(im.resize((64, 64), Image.BOX)).astype(np.float32) / 255, 1502)

def taiko_cuerpo():
    im = lienzo(64, 64, "#6A2A1A"); d = ImageDraw.Draw(im)
    for x in range(0, 64, 8): d.line(R(x, 0, x, 64), fill="#5A2214", width=S // 2)
    for y in (4, 60):
        d.rectangle(R(0, y - 3, 64, y + 3), fill="#4A2A1A")
        for x in range(2, 64, 4): d.ellipse(R(x - 1, y - 1, x + 1, y + 1), fill="#D8B050")
    d.ellipse(R(26, 26, 38, 38), outline="#C8A040", width=S)    # argolla
    return gastar(np.asarray(im.resize((64, 64), Image.BOX)).astype(np.float32) / 255, 1503)

def precios():  # 4 etiquetas de 64 x 16
    im = lienzo(64, 64, "#F2EEE4"); d = ImageDraw.Draw(im)
    filas = [("三百円", "#F2EEE4", "#C8281E"), ("五百円", "#F2E8A0", "#141010"), ("千円", "#F2EEE4", "#2F5A8A"), ("特賞", "#C8281E", "#F2E8A0")]
    for k, (t, fondo, tinta) in enumerate(filas):
        y = k * 16
        d.rectangle(R(0, y, 64, y + 16), fill=fondo, outline="#6A4424", width=S)
        texto(d, 32, y + 2, t, F("jp", 11), tinta)
    return im

def placa_arco():  # 256 x 64
    im = lienzo(256, 64, "#5A3A22"); d = ImageDraw.Draw(im)
    for y in range(0, 64, 8): d.line(R(0, y + 3, 256, y + 3), fill="#4E321C", width=S // 2)
    d.rectangle(R(6, 6, 250, 58), fill="#20140E", outline="#B8902E", width=S)
    d.rectangle(R(10, 10, 246, 54), outline="#7A5A2A", width=S // 2)
    texto(d, 128, 9, "夏祭り", F("jp_serif", 40), "#D8B050")
    for x in (28, 228):  # sellos
        d.rectangle(R(x - 9, 22, x + 9, 40), fill="#B02A1E"); texto(d, x, 24.5, "祭", F("jp_serif", 13), "#F2E8D0")
    return im

def cabecera(t, fondo, tinta, borde):  # 128 x 32
    im = lienzo(128, 32, fondo); d = ImageDraw.Draw(im)
    d.rectangle(R(1, 1, 127, 31), outline=borde, width=S)
    texto(d, 64, 3, t, F("jp", 22), tinta)
    return im

def enrejado():
    im = lienzo(64, 64, "#2A1E18"); d = ImageDraw.Draw(im)
    for k in range(0, 64, 16):
        d.rectangle(R(k, 0, k + 3, 64), fill="#A87A4A"); d.rectangle(R(0, k, 64, k + 3), fill="#B8885A")
        d.line(R(k + 3, 0, k + 3, 64), fill="#5A3A22", width=S // 2)
    return im

def tablero():
    im = lienzo(64, 64, "#C8A070"); d = ImageDraw.Draw(im)
    for y in range(3, 64, 6):
        for x in range(3, 64, 6): d.ellipse(R(x - 0.8, y - 0.8, x + 0.8, y + 0.8), fill="#5A3A22")
    for x, y in ((15, 9), (45, 9), (15, 39), (45, 39)): d.line(R(x, y, x, y + 5), fill="#8A8A8A", width=S)
    return im

def telon():  # 256 x 128: olas, sol, nubes y "盆踊り大会"
    im = lienzo(256, 128, "#24306A"); d = ImageDraw.Draw(im)
    d.ellipse(R(150, 10, 230, 90), fill="#C8281E")
    for k, (x, y, w) in enumerate(((78, 34, 60), (124, 14, 46), (200, 72, 56))):   # nubes doradas
        for j in range(4): d.ellipse(R(x + j * w / 4 - 10, y - 6 + (j % 2) * 3, x + j * w / 4 + 14, y + 8 + (j % 2) * 3), fill="#C8A040")
    for row in range(4):  # seigaiha abajo
        y = 96 + row * 9
        for x in range(-8 + (row % 2) * 8, 264, 16):
            for rr, c in ((12, "#E8E2D0"), (9, "#2F5A8A"), (6, "#E8E2D0"), (3, "#2F5A8A")):
                d.pieslice(R(x - rr, y - rr, x + rr, y + rr), 180, 360, fill=c)
    vtexto(d, 26, 6, "盆踊り", F("jp_serif", 17), "#F2EEE4", 19)
    vtexto(d, 50, 14, "大会", F("jp_serif", 14), "#E8C060", 16)
    d.rectangle(R(0, 0, 256, 128), outline="#C8A040", width=2 * S)
    return im

def banderin():  # 256 x 32: el cartel del escenario
    im = lienzo(256, 32, "#F2EEE4"); d = ImageDraw.Draw(im)
    d.rectangle(R(0, 0, 256, 4), fill="#C8281E"); d.rectangle(R(0, 28, 256, 32), fill="#C8281E")
    texto(d, 128, 6, "夏祭り  盆踊り大会", F("jp", 18), "#C8281E")
    for x in (14, 242): d.ellipse(R(x - 8, 8, x + 8, 24), fill="#2F5A8A")
    return im

# (x, y, ancho, alto) en pixeles
FIESTA = {
    "FarolRojo": (0, 0, 64, 64), "FarolBlanco": (64, 0, 64, 64), "FarolAmarillo": (128, 0, 64, 64), "FarolSake": (192, 0, 64, 64),
    "Kohaku": (256, 0, 64, 64), "TaikoPiel": (320, 0, 64, 64), "TaikoCuerpo": (384, 0, 64, 64), "Precios": (448, 0, 64, 64),
    "PlacaArco": (0, 64, 256, 64), "CabeceraOmen": (256, 64, 128, 32), "CabeceraKeihin": (256, 96, 128, 32),
    "Enrejado": (384, 64, 64, 64), "Tablero": (448, 64, 64, 64),
    "Telon": (0, 128, 256, 128), "Banderin": (256, 128, 256, 32),
}

def hoja_fiesta():
    out = np.zeros((256, 512, 3), np.float32); out[:] = 0.5
    def put(nombre, a):
        x, y, w, h = FIESTA[nombre]; out[y:y + h, x:x + w] = a[..., :3]
    put("FarolRojo", farol("#C8402A", "#141010", "祭", 1)); put("FarolBlanco", farol("#F0E6CC", "#C8281E", "祝", 2))
    put("FarolAmarillo", farol("#F0C050", "#6A2A1A", "夏", 3)); put("FarolSake", farol("#B83020", "#F2EEE4", "酒", 4))
    put("Kohaku", kohaku()); put("TaikoPiel", taiko_piel()); put("TaikoCuerpo", taiko_cuerpo())
    put("Precios", reducir_rgb(precios(), 1504))
    put("PlacaArco", reducir_rgb(placa_arco(), 1505))
    put("CabeceraOmen", reducir_rgb(cabecera("お面", "#F2EEE4", "#C8281E", "#6A4424"), 1506))
    put("CabeceraKeihin", reducir_rgb(cabecera("景品", "#C8281E", "#F2EEE4", "#6A1A14"), 1507))
    put("Enrejado", reducir_rgb(enrejado(), 1508)); put("Tablero", reducir_rgb(tablero(), 1509))
    put("Telon", reducir_rgb(telon(), 1510)); put("Banderin", reducir_rgb(banderin(), 1511))
    return out

def guardar(a, ruta):
    a = np.clip(a, 0, 1)
    modo = "RGBA" if a.shape[2] == 4 else "RGB"
    Image.fromarray((a * 255).astype(np.uint8), modo).save(ruta)
    print("  " + os.path.relpath(ruta))

if __name__ == "__main__":
    os.makedirs(SALIDA, exist_ok=True)
    guardar(hoja_plantas(), os.path.join(SALIDA, "FeriaPlantas.png"))
    guardar(hoja_interiores(), os.path.join(SALIDA, "FeriaInteriores.png"))
    guardar(hoja_fiesta(), os.path.join(SALIDA, "FeriaFiesta.png"))
