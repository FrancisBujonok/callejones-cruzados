"""
Prueba de estilo "foto": tapa las marcas reales que traian los modelos bajados y pone inventadas.

Uso: python foto_marcas.py <carpeta Textures/Foto>     (lee y pisa PH_Television_01, PH_cassette_player_body y PH_boombox)
"""
import sys, os
import numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFont

D = sys.argv[1]


def font(size, cjk=False):
    n = ("/usr/share/fonts/opentype/noto/NotoSerifCJK-Black.ttc", "C:/Windows/Fonts/msmincho.ttc") if cjk else ("/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf", "C:/Windows/Fonts/arialbd.ttf")
    for p in n:
        if os.path.exists(p): return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def patch(im, box, text, ink, size, turn=0, cjk=False):
    """Rellena la caja con el color de sus bordes (con su mismo grano) y escribe arriba."""
    x0, y0, x1, y1 = box; a = np.asarray(im).astype(float).copy(); r = a[y0:y1, x0:x1]
    edge = np.concatenate([r[0], r[-1], r[:, 0], r[:, -1]]); a[y0:y1, x0:x1] = np.median(edge, 0) + np.random.default_rng(4).normal(0, 2.0, r.shape[:2])[..., None]
    out = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); w, h = (x1 - x0, y1 - y0) if turn % 180 == 0 else (y1 - y0, x1 - x0)
    lab = Image.new("RGBA", (w * 4, h * 4)); ImageDraw.Draw(lab).text((w * 2, h * 2), text, font=font(size * 4, cjk), fill=ink, anchor="mm"); lab = lab.resize((w, h), Image.LANCZOS).rotate(turn, expand=True)
    out.paste(lab, (x0, y0), lab); return out


t = Image.open(D + "/PH_Television_01.jpg").convert("RGB")
t = patch(t, (379, 710, 476, 730), "MAREA", (245, 245, 240, 255), 15); t = patch(t, (511, 760, 533, 846), "MAREA", (232, 232, 226, 255), 17, 90); t.save(D + "/PH_Television_01.jpg", quality=94)

c = Image.open(D + "/PH_cassette_player_body.jpg").convert("RGB")
patch(c, (380, 796, 538, 816), "LUNAR  R-44", (24, 24, 24, 255), 13, 180).save(D + "/PH_cassette_player_body.jpg", quality=94)

b = Image.open(D + "/PH_boombox.jpg").convert("RGB"); a = np.asarray(b).astype(float).copy(); box = (slice(380, 512), slice(550, 682))
a[box] = a[548:680, 550:682] if a[548:680, 550:682].std() < 30 else np.median(a[box], (0, 1)); b = Image.fromarray(a.astype(np.uint8))
s = Image.new("RGBA", (400, 400)); d = ImageDraw.Draw(s); d.ellipse((20, 20, 380, 380), fill=(226, 214, 186, 255)); d.ellipse((38, 38, 362, 362), outline=(176, 40, 30, 255), width=9); d.text((200, 200), "彼", font=font(210, True), fill=(176, 40, 30, 255), anchor="mm")
k = np.asarray(s).astype(float).copy(); rub = nd.gaussian_filter(np.random.default_rng(9).random((400, 400)), 7); k[..., 3] *= rub > np.percentile(rub, 9); s = Image.fromarray(k.astype(np.uint8)).rotate(-14, resample=Image.BICUBIC).resize((104, 104), Image.LANCZOS)
b.paste(s, (562, 394), s); b.save(D + "/PH_boombox.jpg", quality=94); print("marcas tapadas")
