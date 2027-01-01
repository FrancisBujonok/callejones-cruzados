"""
Prueba de estilo "foto": el papel encendido de los faroles y del pez.

Uso: python foto_papel.py <salida>
Un farol no es un color que brilla: es papel fino con una lamparita adentro. Por eso hay tres cosas pintadas:
el centro mas claro que los bordes, las costillas de alambre que tapan la luz, y la fibra del papel.
"""
import sys, os
import numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
rng = np.random.default_rng(44)


def font(size):
    for p in ("/usr/share/fonts/opentype/noto/NotoSerifCJK-Black.ttc", "/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc", "C:/Windows/Fonts/msmincho.ttc"):
        if os.path.exists(p): return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def fibre(h, w):
    a = nd.gaussian_filter(rng.random((h, w)), (0.6, 5), mode="wrap") + nd.gaussian_filter(rng.random((h, w)), (5, 0.6), mode="wrap") * 0.7
    b = nd.gaussian_filter(rng.random((h, w)), 14, mode="wrap"); n = lambda x: (x - x.mean()) / x.std()
    return n(a) * 0.035 + n(b) * 0.05


def ramp(t, stops):
    """Degrade entre colores. t: 0..1, stops: [(t, (r, g, b)), ...]"""
    ts = [s[0] for s in stops]; return np.stack([np.interp(t, ts, [s[1][k] for s in stops]) for k in range(3)], -1)


def save(name, a): Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".png")); print(name)


def farol(w=1024, h=512):
    y, x = np.mgrid[0:h, 0:w]; v = 1 - y / h                                      # v 0 abajo, 1 arriba
    glow = np.exp(-((v - 0.42) / 0.30) ** 2) + fibre(h, w)                        # la lamparita cuelga un poco abajo del medio
    col = ramp(np.clip(glow, 0, 1), [(0, (0.34, 0.045, 0.02)), (0.35, (0.66, 0.13, 0.04)), (0.7, (0.93, 0.33, 0.10)), (1, (1.0, 0.62, 0.27))])
    rib = np.abs(((v * 12 + 0.5) % 1) - 0.5) * 2; col *= (1 - 0.42 * np.exp(-(rib / 0.16) ** 2))[..., None]
    ink = Image.new("L", (w, h), 0); d = ImageDraw.Draw(ink)
    for k, ch in enumerate(("彼", "岸", "彼", "岸")): d.text((w * (k + 0.5) / 4, h * 0.5), ch, font=font(168), fill=255, anchor="mm")
    m = nd.gaussian_filter(np.asarray(ink) / 255.0, 1.0) * (0.86 + fibre(h, w) * 1.5); col = col * (1 - np.clip(m, 0, 1) * 0.88)[..., None]
    save("PapelFarol", col)


def pez(w=1024, h=512):
    """De costado: la cabeza a la izquierda. Escamas pintadas con pincel y panza clara."""
    y, x = np.mgrid[0:h, 0:w]; v, u = 1 - y / h, x / w
    glow = np.exp(-(((u - 0.45) / 0.36) ** 2 + ((v - 0.46) / 0.42) ** 2)) + fibre(h, w)
    col = ramp(np.clip(glow, 0, 1), [(0, (0.40, 0.07, 0.02)), (0.4, (0.78, 0.20, 0.05)), (0.75, (0.96, 0.42, 0.12)), (1, (1.0, 0.68, 0.30))])
    belly = np.clip((0.36 - v) / 0.22, 0, 1)[..., None]; col = col * (1 - belly * 0.75) + np.array((0.98, 0.76, 0.48)) * belly * 0.75
    r = 30; row = (y // (r * 0.8)).astype(int); sx = (x + (row % 2) * r) % (2 * r) - r; sy = y % (r * 0.8) + r * 0.2; dist = np.hypot(sx, sy)
    arc = np.exp(-((dist - r * 0.93) / 2.4) ** 2) * ((u > 0.26) & (u < 0.93)) * np.clip((v - 0.16) / 0.1, 0, 1); col *= (1 - 0.50 * arc)[..., None]
    gill = np.exp(-((np.hypot((u - 0.10) * 2, v - 0.5) - 0.30) / 0.012) ** 2) * (u > 0.12); col *= (1 - 0.6 * np.clip(gill, 0, 1))[..., None]
    for k in range(1, 7): col *= (1 - 0.34 * np.exp(-((u - k / 7.0) / 0.004) ** 2))[..., None]      # alambres
    save("PapelPez", col)


def aleta(w=512, h=512):
    y, x = np.mgrid[0:h, 0:w]; u, v = x / w, 1 - y / h; rays = 0.5 + 0.5 * np.sin((v * 0.8 + u * 0.35) * 150 + np.sin(u * 9) * 1.2)
    glow = np.clip(0.62 + fibre(h, w) - 0.18 * rays ** 3, 0, 1); save("PapelAleta", ramp(glow, [(0, (0.55, 0.14, 0.05)), (0.5, (0.90, 0.40, 0.16)), (1, (1.0, 0.70, 0.38))]))


if __name__ == "__main__":
    farol(); pez(); aleta()
