"""
Paso 92: las texturas de las zonas que se arreglaron: el panel de la parada de colectivo y las luces de los semaforos.

Uso: python zonas.py <carpeta Textures/FotoFeria>
- Parada.jpg: arriba el lado de la peatonal (vidrio, recorrido del 44 y el afiche de la fiesta); abajo el lado de la calle (horarios).
- Semaforo.png: cuatro cuadros: la lente de un semaforo de autos (puntitos de LED), la persona quieta, la que camina y la lente apagada.
"""
import sys, math, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from vehiculos_base import ruido
OUT = sys.argv[1]
def F(t, n="Bold"): return ImageFont.truetype(f"/usr/share/fonts/opentype/noto/NotoSansCJK-{n}.ttc", t)

W, H = 2048, 1024; PX, PY = W / 2.7, H / 1.8
def vidrio(seed):
    """Vidrio sucio visto con poca luz: gris verdoso, mas claro arriba, con chorreaduras, tierra abajo y dos reflejos cruzados."""
    y, x = np.mgrid[0:H, 0:W]; b = np.array([118, 138, 138.0]) * (1.12 - 0.42 * (y / H)[..., None]); b *= (0.90 + 0.20 * ruido(H, W, 260, seed))[..., None]
    for c, a in ((0.30, 0.10), (0.42, 0.05), (0.83, 0.08)): b += (255 - b) * (a * np.clip(1 - np.abs((x + y * 0.55) / W - c) * 16, 0, 1))[..., None]
    ch = ruido(H, W, 30, seed + 1); ch = np.repeat(ch[:1], H, 0) * np.clip(y / H * 1.3, 0, 1); b *= (1 - 0.16 * np.clip(ch * 2 - 0.9, 0, 1))[..., None]; s = np.clip((y / H - 0.80) * 5, 0, 1) * (0.4 + 0.6 * ruido(H, W, 90, seed + 2)); b = b * (1 - 0.45 * s[..., None]) + np.array([92, 80, 62]) * 0.45 * s[..., None]
    return Image.fromarray(np.clip(b, 0, 255).astype(np.uint8))

def marco(im, cortes):
    d = ImageDraw.Draw(im); g = 26
    for x in cortes: d.rectangle([x - g // 2, 0, x + g // 2, H], fill=(112, 112, 108)); d.line([x - g // 2, 0, x - g // 2, H], fill=(168, 168, 162), width=4); d.line([x + g // 2, 0, x + g // 2, H], fill=(58, 58, 58), width=4)
    d.rectangle([0, 0, W - 1, H - 1], outline=(112, 112, 108), width=24); d.rectangle([20, 20, W - 21, H - 21], outline=(58, 58, 58), width=4); return im

def papel(w, h, fondo, seed):
    a = np.zeros((h, w, 3)) + np.array(fondo, float); a *= (0.93 + 0.12 * ruido(h, w, 120, seed))[..., None]; return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

def recorrido(w, h):
    im = papel(w, h, (232, 228, 212), 3); d = ImageDraw.Draw(im); d.rectangle([0, 0, w, 120], fill=(24, 78, 58)); d.text((30, 16), "44", font=F(80, "Black"), fill=(244, 240, 224)); d.text((170, 34), "路線図", font=F(52), fill=(244, 240, 224)); d.text((w - 30, 62), "ROUTE 44", font=F(30), fill=(200, 216, 200), anchor="rm")
    P = ["迷津駅", "魚市場", "三番埠頭", "大橋", "寺町", "夜市", "終点"]; n = len(P); x0 = 110; ys = [170 + i * (h - 330) / (n - 1) for i in range(n)]
    d.line([(x0, ys[0]), (x0, ys[3]), (x0 + 46, ys[3] + 46), (x0 + 46, ys[-1])], fill=(190, 48, 34), width=20, joint="curve")
    for i, (p, y) in enumerate(zip(P, ys)):
        x = x0 + (46 if i > 3 else 0); y = y if i <= 3 else max(y, ys[3] + 46); d.ellipse([x - 20, y - 20, x + 20, y + 20], fill=(244, 240, 224), outline=(40, 36, 34), width=7); d.text((x + 52, y), p, font=F(44), fill=(44, 38, 36), anchor="lm")
        if p == "夜市": d.rounded_rectangle([x + 170, y - 24, x + 330, y + 24], 10, fill=(190, 48, 34)); d.text((x + 250, y), "ここ", font=F(32), fill=(250, 244, 226), anchor="mm")
        if p == "終点": d.line([x + 44, y + 2, x + 150, y - 3], fill=(60, 50, 48), width=7)                       # alguien la tacho
    d.text((w / 2, h - 60), "迷津巴士", font=F(40), fill=(24, 78, 58), anchor="mm"); d.text((w / 2, h - 24), "44番は止まりません 04:44", font=F(20), fill=(120, 110, 100), anchor="mm"); return im

def fiesta(w, h):
    """El afiche de la fiesta: un farol grande sobre olas, de noche."""
    y, x = np.mgrid[0:h, 0:w]; c = np.array([24, 30, 62.0]) * (1 - y / h)[..., None] + np.array([150, 44, 40.0]) * (y / h)[..., None]; im = Image.fromarray(np.clip(c, 0, 255).astype(np.uint8)).convert("RGBA"); d = ImageDraw.Draw(im); r = np.random.default_rng(4)
    for _ in range(60): a, b = r.integers(0, w), r.integers(0, int(h * 0.5)); d.ellipse([a, b, a + 3, b + 3], fill=(240, 226, 190, 255))
    cx, cy, rx, ry = w / 2, h * 0.43, w * 0.27, h * 0.20; g = Image.new("RGBA", (w, h)); ImageDraw.Draw(g).ellipse([cx - rx * 1.7, cy - ry * 1.7, cx + rx * 1.7, cy + ry * 1.7], fill=(255, 170, 80, 120)); im = Image.alpha_composite(im, g.filter(ImageFilter.GaussianBlur(60))); d = ImageDraw.Draw(im)
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(206, 50, 34, 255))
    for k in range(-4, 5): z = k / 5 * ry; q = rx * math.sqrt(1 - (z / ry) ** 2); d.arc([cx - q, cy + z - 14, cx + q, cy + z + 14], 0, 180, fill=(120, 22, 20, 255), width=4)
    for s in (-1, 1): d.rectangle([cx - rx * 0.5, cy + s * ry - 16, cx + rx * 0.5, cy + s * ry + 16], fill=(30, 22, 24, 255))
    d.text((cx, cy), "祭", font=F(int(ry * 1.15), "Black"), fill=(250, 232, 196, 255), anchor="mm")
    for k, (col, b) in enumerate((((40, 84, 110, 255), 0.72), ((28, 62, 92, 255), 0.78), ((18, 42, 70, 255), 0.84))):
        for j in range(-1, 9):
            q = w / 7; a = j * q + (k % 2) * q / 2
            for m, t in enumerate((1.0, 0.72, 0.44)): e = q * 0.62 * t; d.ellipse([a - e, h * b - e * 0.9, a + e, h * b + e * 0.9], fill=col if m % 2 == 0 else (196, 206, 196, 255))
    d.rectangle([0, int(h * 0.865), w, h], fill=(18, 20, 34, 255)); d.text((w / 2, h * 0.905), "夏祭り", font=F(74, "Black"), fill=(250, 226, 178, 255), anchor="mm"); d.text((w / 2, h * 0.965), "夜市・盆踊り・花火", font=F(32), fill=(230, 150, 90, 255), anchor="mm")
    d.text((w - 84, 130), "今夜", font=F(54, "Black"), fill=(250, 226, 178, 255), anchor="mm"); return im.convert("RGB")

def horarios(w, h):
    im = papel(w, h, (236, 234, 224), 8); d = ImageDraw.Draw(im); d.rectangle([0, 0, w, 104], fill=(24, 78, 58)); d.text((26, 52), "時刻表  44番", font=F(50), fill=(244, 240, 224), anchor="lm"); r = np.random.default_rng(5); y = 130
    for hh in list(range(6, 24)) + [4]:
        k = (h - 180) / 19; d.line([20, y, w - 20, y], fill=(190, 186, 176), width=2); d.text((40, y + k / 2), f"{hh:02d}", font=F(30, "Black"), fill=(24, 78, 58), anchor="lm")
        ms = [44] if hh == 4 else sorted(r.choice(np.arange(3, 59, 2), 3 if 7 <= hh <= 20 else 2, replace=False))
        for j, m in enumerate(ms): d.text((150 + j * 88, y + k / 2), f"{m:02d}", font=F(30), fill=(170, 36, 30) if hh == 4 else (56, 52, 50), anchor="lm")
        y += k
    return im

def pega(im, p, x, y, g=0.0):
    p = p.convert("RGBA"); s = Image.new("RGBA", im.size); q = Image.new("RGBA", p.size, (0, 0, 0, 120)); s.paste(q, (x + 8, y + 10)); im = Image.alpha_composite(im.convert("RGBA"), s.filter(ImageFilter.GaussianBlur(8))); im.paste(p, (x, y), p); return im.convert("RGB")

A = vidrio(1); A = pega(A, recorrido(520, 840).resize((520, 840)), 90, 92); A = pega(A, fiesta(600, 900), 1368, 62); A = marco(A, [700, 1300])
d = ImageDraw.Draw(A)
for t, x, y, c in (("チラシ\n禁止", 1010, 250, (238, 232, 214)),): d.rectangle([x - 90, y - 70, x + 90, y + 70], fill=c, outline=(180, 40, 30), width=8); d.multiline_text((x, y), t, font=F(44), fill=(180, 40, 30), anchor="mm", align="center")
B = vidrio(6); B = pega(B, horarios(470, 860).resize((404, 740), Image.LANCZOS), 1604, 130); B = marco(B, [1024])
def envejece(im, seed):
    a = np.asarray(im).astype(float); a *= (0.90 + 0.14 * ruido(H, W, 200, seed))[..., None]; y = np.mgrid[0:H, 0:W][0] / H; a *= (1 - 0.18 * np.clip(y - 0.7, 0, 1) / 0.3)[..., None]; return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
o = Image.new("RGB", (W, H * 2)); o.paste(envejece(A, 11), (0, 0)); o.paste(envejece(B, 12), (0, H)); o.save(OUT + "/Parada.jpg", quality=92)

# ---- semaforos
n = 256; s = Image.new("L", (n * 4 * 4, n * 4)); d = ImageDraw.Draw(s); N = n * 4
def led(ox, mascara, paso=52, r=19):
    for j in range(40):
        for i in range(40):
            x, y = paso * (i + 0.5 * (j % 2)), paso * 0.87 * j
            if mascara(x / N * 2 - 1, y / N * 2 - 1): d.ellipse([ox + x - r, y - r, ox + x + r, y + r], fill=255)
led(0, lambda x, y: x * x + y * y < 0.80)
im = Image.new("L", (512, 512)); q = ImageDraw.Draw(im)                                                            # la persona quieta
q.ellipse([218, 50, 294, 126], fill=255); q.rounded_rectangle([196, 140, 316, 300], 30, fill=255); q.rectangle([206, 280, 250, 460], fill=255); q.rectangle([262, 280, 306, 460], fill=255)
quieta = np.asarray(im) > 0; im = Image.new("L", (512, 512)); q = ImageDraw.Draw(im)                                # la que camina
q.ellipse([236, 44, 312, 120], fill=255); q.line([(268, 140), (252, 290)], fill=255, width=92)
for p in ([(276, 160), (348, 226), (400, 232)], [(250, 160), (188, 226), (150, 290)], [(262, 280), (326, 360), (340, 462)], [(244, 280), (204, 372), (120, 452)]): q.line(p, fill=255, width=42, joint="curve"); [q.ellipse([a - 21, b - 21, a + 21, b + 21], fill=255) for a, b in p]
camina = np.asarray(im) > 0
def mk(a): return lambda x, y: 0 <= (x + 1) * 256 < 512 and 0 <= (y + 1) * 256 < 512 and a[int((y + 1) * 256), int((x + 1) * 256)]
led(N, mk(quieta), 38, 15); led(N * 2, mk(camina), 38, 15)
g = np.asarray(s.resize((n * 4, n), Image.LANCZOS)).astype(float) / 255; h = np.asarray(s.resize((n * 4, n), Image.LANCZOS).filter(ImageFilter.GaussianBlur(9))).astype(float) / 255; v = np.clip(g * 0.85 + h * 0.55, 0, 1)
yy, xx = np.mgrid[0:n, 0:n] / n * 2 - 1; lente = np.clip(0.16 - 0.10 * (yy + 0.2) + 0.22 * np.exp(-((xx + 0.35) ** 2 + (yy + 0.45) ** 2) * 18), 0, 1); v[:, n * 3:] = lente
Image.fromarray((v * 255).astype(np.uint8)).save(OUT + "/Semaforo.png"); print("listo")
