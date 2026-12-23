# Paso 70: las texturas de superficie del capitulo 3, rehechas con el estilo nuevo (el de la
# lavanderia, Paso 69): 256 px filtradas en punto, mugre en capas, sin costura al repetirse.
#
# Reemplaza (mismos nombres, misma escala) las que hacia texturas_edificio.py, asi Unity no cambia
# nada: cada textura sigue cubriendo los mismos metros que antes.
#   Azulejo_Blanco   1 m   16 x 16 azulejitos de 6 cm (pasillos, escalera, recepcion)
#   Baldosa_Amarilla 1 m   8 x 8 baldosas ocre de 12.5 cm (pisos de los pasillos)
#   Techo_Placa      1 m   2 x 2 placas de 50 cm
#   Hormigon         2 m   losas, escalones; y la base gris que se tiñe para metal, madera, etc.
#   Asfalto          4 m   la calle
#   Vereda           1 m   4 x 4 baldosones de 25 cm
#   Puerta_Chapa     1x2 m la puerta de departamento (mismo dibujo: ranura, mirilla, picaporte)
#   Piso_Vinilico    1.5 m el piso de la 4B (tablas de imitacion madera)
#   Papel_Habitacion 1.2 m el papel de la 4B
#   Azulejo_Rojo     1 m   el zocalo del barcito de fideos
#   Lona_Naranja     1 m   la carpa de la pocha
#
# Uso: python texturas_estilo_nuevo.py <carpeta Textures/Edificio>
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
R = random.Random(70)
NP = np.random.default_rng(70)
S = 256
yy, xx = np.mgrid[0:S, 0:S]


# ---------------------------------------------------------------- herramientas (las mismas del Paso 69)

def tnoise(size, cells):
    """Ruido suave que da la vuelta en los bordes (para que la textura se repita sin costura)."""
    g = NP.random((cells, cells))
    t = np.arange(size) * cells / size
    i0 = np.floor(t).astype(int); f = t - i0; f = f * f * (3 - 2 * f)
    i1 = (i0 + 1) % cells; i0 = i0 % cells
    a = g[i0][:, i0] * (1 - f)[None, :] + g[i0][:, i1] * f[None, :]
    b = g[i1][:, i0] * (1 - f)[None, :] + g[i1][:, i1] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]


def fbm(size, cells=4, octaves=5):
    out, amp, tot = np.zeros((size, size)), 1.0, 0.0
    for o in range(octaves):
        c = cells * 2 ** o
        if c > size: break
        out += amp * tnoise(size, c); tot += amp; amp *= 0.5
    return out / tot


def streaks(size, count, length=(0.2, 0.7), strength=0.5, h=None):
    """Chorreaduras verticales hacia abajo (y = 0 es arriba en la imagen)."""
    h = h or size
    m = np.zeros((h, size))
    for _ in range(count):
        x = R.randrange(size); y = R.randrange(h); l = int(h * R.uniform(*length))
        w = R.choice((1, 1, 2, 3)); s = R.uniform(0.3, 1.0) * strength
        for k in range(l):
            fade = 1 - k / l
            for dx in range(w):
                m[(y + k) % h, (x + dx + (k // 40)) % size] += s * fade
    return np.clip(m, 0, 1)


def specks(shape, count):
    m = np.zeros(shape)
    for _ in range(count):
        m[R.randrange(shape[0]), R.randrange(shape[1])] = R.uniform(0.3, 1)
    return m


def mix(img, mask, color, k=1.0):
    """Mezcla 'color' sobre img donde mask (0..1) lo dice."""
    m = np.clip(mask * k, 0, 1)[..., None]
    return img * (1 - m) + np.array(color) * m


def dirt(img, amount=0.35, streak=0.0, dark=(0.20, 0.17, 0.12), cells=4):
    """La mugre en capas del estilo nuevo: manchas grandes + grano fino + chorreaduras."""
    h, w = img.shape[:2]
    blot = np.clip((fbm(w, cells, 5)[:h] - 0.45) * 2.2, 0, 1)
    img = mix(img, blot, dark, amount)
    img = img * (0.94 + 0.10 * tnoise(w, 64)[:h])[..., None]
    if streak > 0:
        img = mix(img, streaks(w, 24, (0.2, 0.8), 0.4, h), (0.35, 0.30, 0.22), streak)
    return img


def to_img(a):
    return Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))


def save(a, name):
    im = to_img(a) if isinstance(a, np.ndarray) else a
    im.save(os.path.join(OUT, name + ".png")); print(name, im.size)


def tile_grid(n, grout, gap=1):
    """Mascaras de una grilla de n x n placas: 'edge' (distancia al borde de la placa, px), 'g' (junta)."""
    c = S // n
    e = np.minimum(np.minimum(xx % c, c - 1 - xx % c), np.minimum(yy % c, c - 1 - yy % c))
    return e, (e < gap), c


# ---------------------------------------------------------------- 1) azulejo blanco chiquito (1 m = 16 x 16)
# Esmaltados: brillo arriba a la izquierda, sombra abajo; algunos amarillentos o rajados; junta gris
# que junta mugre; oxido que chorrea desde arriba.
e, g, c = tile_grid(16, None, 1)
img = np.zeros((S, S, 3))
tone = NP.random((16, 16))
for i in range(16):
    for j in range(16):
        r = tone[j, i]
        base = np.array([0.84, 0.84, 0.81]) if r > 0.12 else np.array([0.80, 0.77, 0.66]) if r > 0.04 else np.array([0.71, 0.70, 0.67])
        img[j * c:(j + 1) * c, i * c:(i + 1) * c] = base * (1 + NP.normal(0, 0.02))
lx, ly = xx % c, yy % c
img[(ly == 1) | (lx == 1)] *= 1.08                                   # brillo del esmalte
img[(ly == c - 2)] *= 0.88                                           # sombra abajo
img *= (0.9 + 0.1 * np.clip(e / 3, 0, 1))[..., None]
gm = fbm(S, 8, 4)
img[g] = (np.array([0.46, 0.45, 0.42]) * (0.75 + 0.5 * gm[g])[:, None])  # la junta, sucia a manchas
for _ in range(10):                                                  # rajaduras
    i, j = R.randrange(16), R.randrange(16)
    x0, y0 = i * c + R.randint(2, 7), j * c + 1
    for k in range(c - 2):
        img[(y0 + k) % S, (x0 + k // 3) % S] *= 0.8
img = dirt(img, 0.28, 0.35, (0.42, 0.30, 0.18))
rust = streaks(S, 6, (0.3, 0.7), 0.7)
img = mix(img, rust, (0.50, 0.32, 0.16), 0.5)
save(img, "Azulejo_Blanco")

# ---------------------------------------------------------------- 2) baldosa ocre (1 m = 8 x 8)
e, g, c = tile_grid(8, None, 1)
img = np.zeros((S, S, 3))
for i in range(8):
    for j in range(8):
        img[j * c:(j + 1) * c, i * c:(i + 1) * c] = np.array([0.71, 0.60, 0.35]) * (1 + NP.normal(0, 0.04))
img *= (0.86 + 0.14 * np.clip(e / 4, 0, 1))[..., None]
img *= (0.92 + 0.14 * tnoise(S, 64))[..., None]                       # grano
img = mix(img, specks((S, S), 700), (0.42, 0.34, 0.20), 0.7)          # piedritas del granito
img = mix(img, specks((S, S), 300), (0.85, 0.78, 0.6), 0.6)
img[g | (e < 2) & ((xx % c == 0) | (yy % c == 0))] = [0.30, 0.24, 0.16]
wear = fbm(S, 2, 4)                                                    # gastado (mas claro y opaco)
img = mix(img, np.clip((wear - 0.55) * 3, 0, 1), (0.66, 0.60, 0.46), 0.5)
img = dirt(img, 0.38, 0.0, (0.22, 0.17, 0.10))
save(img, "Baldosa_Amarilla")

# ---------------------------------------------------------------- 3) techo: placas de 50 cm (1 m = 2 x 2)
img = np.zeros((S, S, 3)) + np.array([0.79, 0.78, 0.73])
img *= (0.94 + 0.08 * fbm(S, 8, 5))[..., None]
holes = specks((S, S), 2600)
img *= (1 - 0.35 * (holes > 0))[..., None]
for _ in range(2):                                                    # manchas de humedad
    cx, cy, r = R.randrange(S), R.randrange(S), R.randint(20, 46)
    dx = np.minimum(abs(xx - cx), S - abs(xx - cx)); dy = np.minimum(abs(yy - cy), S - abs(yy - cy))
    dist = np.sqrt(dx ** 2 + dy ** 2) / r
    ring = np.clip(1 - abs(dist - 0.9) * 6, 0, 1) * 0.5 + np.clip(1 - dist, 0, 1) * 0.2
    img = mix(img, ring, (0.55, 0.42, 0.25))
e = np.minimum(np.minimum(xx % 128, 127 - xx % 128), np.minimum(yy % 128, 127 - yy % 128))
img *= (0.86 + 0.14 * np.clip(e / 10, 0, 1))[..., None]
img[e < 2] = [0.62, 0.62, 0.60]
img[e == 2] = [0.45, 0.45, 0.43]
save(img, "Techo_Placa")

# ---------------------------------------------------------------- 4) hormigon (2 m)
# Gris medio (se tiñe para metal, madera, zocalo...), con poros, manchas de encofrado, fisuras.
img = np.zeros((S, S, 3)) + np.array([0.47, 0.46, 0.44])
img *= (0.80 + 0.30 * fbm(S, 4, 6))[..., None]
img *= (0.93 + 0.12 * tnoise(S, 128))[..., None]
img = mix(img, specks((S, S), 1200), (0.22, 0.21, 0.20), 0.6)        # poros
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(4):                                                    # fisuras
    x, y = R.randrange(S), R.randrange(S)
    for k in range(R.randint(20, 60)):
        nx, ny = x + R.choice((-1, 0, 1, 1)), y + R.choice((-1, 0, 1))
        if 0 < nx < S - 1 and 0 < ny < S - 1: d.line((x, y, nx, ny), fill=(88, 86, 82))
        x, y = nx % S, ny % S
img = np.asarray(im).astype(float) / 255
img = dirt(img, 0.35, 0.4)
save(img, "Hormigon")

# ---------------------------------------------------------------- 5) asfalto (4 m)
img = np.zeros((S, S, 3)) + np.array([0.19, 0.19, 0.20])
img *= (0.78 + 0.35 * fbm(S, 4, 6))[..., None]
img = mix(img, specks((S, S), 3000), (0.42, 0.41, 0.40), 0.5)         # piedritas
img = mix(img, specks((S, S), 1500), (0.08, 0.08, 0.08), 0.6)
oil = np.clip((fbm(S, 4, 4) - 0.6) * 4, 0, 1)                          # manchas de aceite
img = mix(img, oil, (0.07, 0.07, 0.08), 0.6)
im = to_img(img); d = ImageDraw.Draw(im)
for _ in range(5):                                                    # grietas con brea
    x, y = R.randrange(S), R.randrange(S)
    for k in range(R.randint(30, 90)):
        nx, ny = x + R.choice((-1, 0, 1, 1)), y + R.choice((-1, 0, 1))
        if 0 < nx < S - 1 and 0 < ny < S - 1: d.line((x, y, nx, ny), fill=(20, 20, 21))
        x, y = nx % S, ny % S
save(im, "Asfalto")

# ---------------------------------------------------------------- 6) vereda (1 m = 4 x 4 baldosones)
e, g, c = tile_grid(4, None, 2)
img = np.zeros((S, S, 3))
for i in range(4):
    for j in range(4):
        img[j * c:(j + 1) * c, i * c:(i + 1) * c] = np.array([0.53, 0.52, 0.49]) * (1 + NP.normal(0, 0.05))
img *= (0.88 + 0.12 * np.clip(e / 5, 0, 1))[..., None]
img *= (0.88 + 0.2 * fbm(S, 16, 4))[..., None]
img = mix(img, specks((S, S), 900), (0.30, 0.29, 0.27), 0.5)
img[g] = [0.25, 0.24, 0.22]
img = dirt(img, 0.4, 0.0, (0.16, 0.15, 0.13))
for _ in range(6):                                                    # chicles pisados
    x, y = R.randrange(S), R.randrange(S); img[y:y + 3, x:x + 3] = [0.30, 0.29, 0.28]
save(img, "Vereda")

# ---------------------------------------------------------------- 7) puerta de chapa (128 x 256 = 1 x 2 m)
# El mismo dibujo de antes (los carteles y el picaporte en 3D estan alineados con el), mas mugre:
# manos alrededor del picaporte, oxido abajo, rayones, pintura saltada en los bordes.
W2, H2 = 128, 256
img = np.zeros((H2, W2, 3)) + np.array([0.38, 0.43, 0.42])
gy, gx = np.mgrid[0:H2, 0:W2]
img *= (0.88 + 0.18 * fbm(256, 8, 5)[:H2, :W2])[..., None]
frame = (gx < 4) | (gx > W2 - 5) | (gy < 4) | (gy > H2 - 5)
img[frame] = [0.20, 0.22, 0.22]
inner = ((abs(gx - 10) < 2) | (abs(gx - 117) < 2)) & (gy > 13) & (gy < 243) | ((abs(gy - 14) < 2) | (abs(gy - 242) < 2)) & (gx > 9) & (gx < 118)
img[inner] *= 0.78
hand = np.exp(-(((gx - 104) / 14.0) ** 2 + ((gy - 124) / 22.0) ** 2))   # donde se agarra
img = mix(img, hand * (0.6 + 0.4 * fbm(256, 16, 3)[:H2, :W2]), (0.18, 0.17, 0.15), 0.8)
low = np.clip((gy - 205) / 50, 0, 1) * (0.5 + 0.5 * fbm(256, 16, 4)[:H2, :W2])
img = mix(img, low, (0.48, 0.28, 0.14), 0.8)                            # oxido abajo
img = mix(img, streaks(W2, 10, (0.1, 0.4), 0.5, H2), (0.30, 0.27, 0.22), 0.4)
chip = (fbm(256, 32, 3)[:H2, :W2] > 0.68) & (frame | inner)             # pintura saltada
img[chip] = [0.50, 0.33, 0.20]
im = to_img(img); d = ImageDraw.Draw(im)
d.rectangle((40, 150, 88, 158), fill=(40, 42, 42)); d.rectangle((40, 150, 88, 152), fill=(130, 130, 120))   # ranura
d.ellipse((60, 58, 68, 66), fill=(30, 30, 30)); d.ellipse((62, 60, 66, 64), fill=(160, 160, 150))          # mirilla
d.rectangle((98, 118, 112, 124), fill=(176, 166, 128)); d.rectangle((104, 124, 108, 136), fill=(150, 140, 110))
d.rectangle((24, 40, 52, 52), fill=(200, 194, 172)); d.line((26, 46, 48, 46), fill=(150, 140, 120))       # etiqueta vieja
for _ in range(14):                                                                                        # rayones
    x, y = R.randint(8, 120), R.randint(20, 240)
    d.line((x, y, x + R.randint(-10, 10), y + R.randint(-3, 3)), fill=(140, 150, 146))
save(im, "Puerta_Chapa")

# ---------------------------------------------------------------- 8) piso vinilico de la 4B (1.5 m)
# Tablas de imitacion madera (8 hileras), veta en bandas, juntas, gastado donde se pisa.
img = np.zeros((S, S, 3))
rows = 8; rh = S // rows
for r in range(rows):
    off = R.randrange(S); base = np.array([0.48, 0.34, 0.22]) * (1 + NP.normal(0, 0.06))
    band = img[r * rh:(r + 1) * rh]
    xs = (np.arange(S) + off) % S
    grain = tnoise(S, 64)[r * rh:(r + 1) * rh] * 0.5 + np.sin((yy[:rh] * 0.9 + 6 * tnoise(S, 8)[:rh, xs]) * 2.2) * 0.25
    band[:] = base * (0.85 + 0.25 * grain)[..., None]
    for k in range(0, S, 128):                                          # junta entre tablas
        jx = (k + off) % S; band[:, jx:jx + 1] = base * 0.45
    band[0:1] = base * 0.5
img = dirt(img, 0.3, 0.0, (0.18, 0.12, 0.08))
wear = np.exp(-(((xx - 170) / 60.0) ** 2 + ((yy - 180) / 50.0) ** 2))
img = mix(img, wear, (0.55, 0.45, 0.34), 0.35)
save(img, "Piso_Vinilico")

# ---------------------------------------------------------------- 9) papel de pared de la 4B (1.2 m)
img = np.zeros((S, S, 3)) + np.array([0.76, 0.69, 0.55])
img *= (0.94 + 0.08 * fbm(S, 8, 5))[..., None]
stripe = (xx % 32 < 2)
img[stripe] *= 0.94
for x in range(0, S, 32):                                              # florcitas desteñidas
    for y in range(16, S, 48):
        cy = y + (x // 32 % 2) * 24
        m = ((xx - (x + 16)) ** 2 + (yy - cy % S) ** 2) < 16
        img[m] = img[m] * 0.9 + np.array([0.62, 0.50, 0.42]) * 0.1
hum = np.clip((fbm(S, 2, 5) - 0.55) * 3, 0, 1)                         # manchas de humedad
img = mix(img, hum, (0.60, 0.50, 0.33), 0.5)
img = dirt(img, 0.25, 0.4, (0.40, 0.32, 0.20))
seam = (xx % 128 < 1)                                                  # union de los paños
img[seam] *= 0.8
save(img, "Papel_Habitacion")

# ---------------------------------------------------------------- 10) azulejo rojo (1 m = 4 x 4) y lona naranja (1 m)
e, g, c = tile_grid(4, None, 2)
img = np.zeros((S, S, 3))
for i in range(4):
    for j in range(4):
        img[j * c:(j + 1) * c, i * c:(i + 1) * c] = np.array([0.58, 0.15, 0.12]) * (1 + NP.normal(0, 0.07))
img *= (0.85 + 0.15 * np.clip(e / 5, 0, 1))[..., None]
img[(yy % c == 3)] *= 1.15
img[g] = [0.20, 0.16, 0.15]
img = dirt(img, 0.35, 0.2, (0.18, 0.10, 0.08))
save(img, "Azulejo_Rojo")
img = np.zeros((S, S, 3))
fold = np.abs(((xx % 32) - 16) / 16.0)                                 # pliegues verticales
img[:] = np.array([0.84, 0.41, 0.16])
img *= (1 - 0.22 * fold)[..., None]
img *= (0.9 + 0.15 * fbm(S, 8, 4))[..., None]
for y in (80, 208): img[y:y + 3] *= 0.7                                # costuras
img = dirt(img, 0.3, 0.5, (0.30, 0.16, 0.08))
save(img, "Lona_Naranja")
