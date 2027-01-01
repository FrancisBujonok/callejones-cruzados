"""
Estilo "foto": los carteles y afiches de siempre, con letras de imprenta y papel usado.

Uso: python foto_carteles.py <salida> <carteles.csv> <fotos Poly Haven>
Mismos textos, colores y proporciones que Herramientas/generar_carteles.py (formatos V5, V2, H5, N y K, y el afiche de Manchas).
"""
import sys, os, csv, math
import numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import foto_feria_base as B

OUT = sys.argv[1]; CSV = sys.argv[2]; K = 8
SANS, SERIF = "/usr/share/fonts/opentype/noto/NotoSansCJK-Black.ttc", "/usr/share/fonts/opentype/noto/NotoSerifCJK-Black.ttc"
IDX = {"tw": 3, "jp": 0, "kr": 1, "es": 0}; ESTILOS = {"papel": ("#E6D4AE", "#2A1612"), "rojo": ("#B4281A", "#F2E2C2"), "negro": ("#140C0A", "#D9B45A")}


def f(tam, idi="jp", serif=False):
    for p in ((SERIF, SANS) if serif else (SANS, SERIF)) + ("C:/Windows/Fonts/YuGothB.ttc",):
        if os.path.exists(p): return ImageFont.truetype(p, max(6, int(tam)), index=IDX.get(idi, 0) if p.endswith("ttc") and "noto" in p else 0)
    return ImageFont.load_default()


def guardar(n, im, seed, k=1.0):
    a = B.usado(np.asarray(im.convert("RGB")).astype(float), seed, k); a = np.clip(a + np.random.default_rng(seed).normal(0, 1.2, a.shape[:2])[..., None], 0, 255).astype("u1")
    Image.fromarray(a).save(os.path.join(OUT, n + ".jpg"), quality=92, subsampling=0)


def lineal(n, t, idi, est, vertical, seed):
    """Chapa pintada (rojo, negro) o papel grueso: filete y letras de brocha, parejas."""
    W, H = (28 * K, (132 if "5_" in n else 54) * K); W, H = (W, H) if vertical else (H, W); fo, ti = ESTILOS[est]; im = Image.new("RGB", (W, H), fo); d = ImageDraw.Draw(im); d.rectangle([K, K, W - K, H - K], outline=ti, width=int(K * 0.8)); L = H if vertical else W; c = 23.5 * K; h = (L - len(t) * c) / (len(t) + 1); ft = f(c, idi, est != "papel")
    if est == "rojo":
        for (x, y) in ((3, 3), (-3, 3), (3, -3), (-3, -3)): x, y = x * K % W, y * K % H; d.ellipse([x - 5, y - 5, x + 5, y + 5], fill="#5A4030")
    for i, ch in enumerate(t):
        p = h + i * (c + h) + c / 2
        if vertical and ch == "ー": g = Image.new("L", (int(c), int(c)), 0); ImageDraw.Draw(g).text((c / 2, c / 2), ch, font=ft, fill=255, anchor="mm"); g = g.rotate(90); im.paste(ti, (int(W / 2 - c / 2), int(p - c / 2)), g)
        else: d.text((W / 2, p) if vertical else (p, H / 2), ch, font=ft, fill=ti, anchor="mm")
    guardar(n, im, seed)


def neon(n, t, idi, col, seed):
    """Tubo suelto: fondo transparente, tubo con centro casi blanco y los sujetadores."""
    C = {"rosa": (255, 79, 163), "cian": (71, 230, 255), "verde": (140, 255, 106), "ambar": (255, 179, 71), "rojo": (255, 59, 47)}[col]; W, H = (28 * K, 132 * K) if n.startswith("NV") else (132 * K, 28 * K); m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m); ft = f(22 * K, idi); k = len(t)
    c = 23 * K; L = W if W > H else H; h = (L - k * c) / (k + 1)
    for i, ch in enumerate(t): p = h + i * (c + h) + c / 2; d.text((p, H / 2) if W > H else (W / 2, p), ch, font=ft, fill=255, anchor="mm", stroke_width=0)
    a = np.asarray(m) / 255.0; dist = nd.distance_transform_edt(a > 0.5); ed = nd.distance_transform_edt(a <= 0.5); tubo = np.exp(-(np.where(a > 0.5, 0, ed) / 3.0) ** 2); cen = np.clip(dist / 7.0, 0, 1); out = np.array(C) * (0.55 + 0.45 * cen)[..., None]; out = out * (1 - cen[..., None] * 0.55) + 255 * cen[..., None] * 0.55
    Image.fromarray(np.dstack([np.clip(out, 0, 255), tubo * 255]).astype("u1")).save(os.path.join(OUT, n + ".png"))


PAL = {"feria": ("#1A1C3A", "#F2C850", "#E6D2AA"), "fuegos": ("#100C1E", "#FF78B4", "#DCDCF0"), "fideos": ("#ECDEB8", "#B0241A", "#B0241A"), "te": ("#ECC0B4", "#6E3C28", "#6E3C28"), "alquiler": ("#F0EEE6", "#BE1E18", "#281E1A"), "banda": ("#140E0E", "#E63C28", "#DCC8BE"), "adivina": ("#3A1C48", "#E6BE5A", "#D2B4DC"), "linternas": ("#781A14", "#F6CE60", "#F6DCAA"),
       "perro": ("#E8D6B0", "#2A1410", "#2A1410"), "carnaval": ("#163A42", "#FADC78", "#E6E6D2"), "mahjong": ("#185634", "#F6F0DC", "#DCF0DC"), "matsuri": ("#F4F0E6", "#C41E22", "#3C2828"), "karaoke": ("#0E0A14", "#FF4FA3", "#47E6FF"), "oferta": ("#F4D440", "#C81818", "#3C1E0A")}


def afiche(n, t, idi, est, seed):
    """54 x 72 de los viejos, a 10 veces: titulo, dibujo y letra chica en los mismos lugares."""
    Q = 10; W, H = 54 * Q, 72 * Q; fo, ti, ch = PAL[est]; im = Image.new("RGB", (W, H), fo); d = ImageDraw.Draw(im); r = np.random.default_rng(seed); tit, sub = (t.split("|") + [""])[:2]; e = lambda *v: [x * Q for x in v]
    gr = np.asarray(im).astype(float) * (1.10 - 0.28 * np.linspace(0, 1, H))[:, None, None]; im = Image.fromarray(np.clip(gr, 0, 255).astype("u1")); d = ImageDraw.Draw(im); d.rectangle(e(1, 1, 53, 71), outline=ti, width=6); cz = min(23.5, 48.0 / max(1, len(tit))); d.text((W / 2, 14 * Q), tit, font=f(cz * Q, idi), fill=ti, anchor="mm"); cx, y = 27, 25.5
    if est == "feria":
        for i in range(6): x = 5 + i * 9; yy = y + 2 + 3 * math.sin(i / 5 * math.pi); d.line(e(x - 4.5, yy - 1, x + 4.5, yy - 1), fill="#786E5A", width=3); d.ellipse(e(x - 2.6, yy, x + 2.6, yy + 6), fill="#DC3224"); d.ellipse(e(x - 1.2, yy + 1, x + 0.6, yy + 4.4), fill="#FF9A5A")
        for i in range(3):
            x = 4 + i * 16
            for k in range(7): d.polygon(e(x + k * 2, y + 13, x + k * 2 + 2, y + 13, x + k * 2 + 2, y + 18, x + k * 2 + 1, y + 19, x + k * 2, y + 18), fill="#E63C32" if k % 2 == 0 else "#F0E6D2")
            d.rectangle(e(x + 1, y + 19, x + 13, y + 27), fill="#3C3228"); d.rectangle(e(x + 2.5, y + 20.5, x + 11.5, y + 24.5), fill="#FAC86E")
    elif est == "fideos":
        b = y + 14
        for i in range(3): d.line([((cx - 8 + i * 8 + 1.5 * math.sin(k * 0.5)) * Q, (y - 1 + k * 0.5) * Q) for k in range(18)], fill="#C8BCA8", width=6)
        d.chord(e(cx - 17, b - 9, cx + 17, b + 15), 0, 180, fill="#96201A"); d.chord(e(cx - 15, b - 4, cx + 15, b + 10), 0, 180, fill="#B02A20"); d.ellipse(e(cx - 17, b + 0, cx + 17, b + 6.5), fill="#5A1A14"); d.ellipse(e(cx - 15, b + 0.8, cx + 15, b + 5.6), fill="#D89A48")
        for k in range(26): a = r.random() * 6.28; x0, y0 = cx + math.cos(a) * 11 * r.random(), b + 3.2 + math.sin(a) * 1.6; d.arc(e(x0 - 3, y0 - 1, x0 + 3, y0 + 1.4), 180, 360, fill="#F2D682", width=4)
        d.ellipse(e(cx + 3, b + 0.6, cx + 9.5, b + 4.6), fill="#FAF6EA"); d.ellipse(e(cx + 4.8, b + 1.4, cx + 7.8, b + 3.6), fill="#F2A028")
        for q in (0, 2.4): d.line(e(cx - 15 + q, b - 11 - q * 0.6, cx + 5 + q, b + 2), fill="#7A5028", width=9)
    elif est == "te":
        o = y + 3; d.polygon(e(cx - 9.5, o + 4, cx + 9.5, o + 4, cx + 7, o + 31, cx - 7, o + 31), fill="#D0A06C"); d.polygon(e(cx - 9.5, o + 4, cx - 5.5, o + 4, cx - 4.6, o + 31, cx - 7, o + 31), fill="#E2BC8C"); d.rounded_rectangle(e(cx - 10.5, o + 1.4, cx + 10.5, o + 4.6), 12, fill="#F4F0E8"); d.line(e(cx + 4, o - 6, cx + 1, o + 22), fill="#E0485A", width=24)
        for _ in range(34): x, yy = cx + (r.random() - 0.5) * 11.5, o + 23 + r.random() * 6.6; d.ellipse(e(x - 1, yy - 1, x + 1, yy + 1), fill="#2A1A14"); d.ellipse(e(x - 0.5, yy - 0.6, x, yy - 0.1), fill="#7A5A48")
    elif est == "alquiler":
        d.rectangle(e(cx - 10, y + 9, cx + 10, y + 23), fill="#FAF8F0", outline="#281E1A", width=8); d.polygon(e(cx - 13, y + 10.5, cx, y, cx + 13, y + 10.5), fill="#BE1E18"); d.rectangle(e(cx - 2.4, y + 14.5, cx + 2.4, y + 23), fill="#281E1A"); d.rectangle(e(cx - 8, y + 13, cx - 4.4, y + 17), fill="#8AB0C8", outline="#281E1A", width=4); d.rectangle(e(cx + 4.4, y + 13, cx + 8, y + 17), fill="#8AB0C8", outline="#281E1A", width=4); renglones(d, e, y + 26, 2, "#787468")
    elif est == "banda":
        q = np.zeros((30 * Q, 46 * Q, 3)) + (166, 32, 24); yy, xx = np.mgrid[0:30 * Q, 0:46 * Q]; q *= (1.25 - 0.9 * np.hypot((xx / Q - 26) / 30, (yy / Q - 10) / 24))[..., None].clip(0.2, 1.3); g = Image.fromarray(q.clip(0, 255).astype("u1")); k = ImageDraw.Draw(g); z = lambda *v: [x * Q for x in v]; ne = "#120A0A"
        k.ellipse(z(19, 2.6, 26.4, 11), fill=ne); k.polygon(z(12, 30, 15, 13.5, 20, 11, 26, 11, 31, 14, 34, 30), fill=ne); k.line(z(9, 24, 42, 12.5), fill=ne, width=17); k.ellipse(z(6, 18.5, 19, 30), fill=ne); k.rectangle(z(40, 10, 45, 13.5), fill=ne); k.line(z(30, 16, 35, 21, 30, 19), fill=ne, width=26); gg = np.asarray(g).astype(float); pu = r.random((30 * Q, 46 * Q)); gg = np.where((nd.gaussian_filter(pu, 1.2) > 0.57)[..., None], gg * 0.55, gg); im.paste(Image.fromarray(gg.astype("u1")), (4 * Q, int(y * Q))); d = ImageDraw.Draw(im)
    elif est == "adivina":
        o = y + 14
        for a in range(0, 360, 15): g = math.radians(a); k = 16.5 if a % 30 == 0 else 13; d.line(e(cx + 10.5 * math.cos(g), o + 9 * math.sin(g), cx + k * math.cos(g), o + k * 0.95 * math.sin(g)), fill=ti, width=7 if a % 30 == 0 else 4)
        d.pieslice(e(cx - 11, o - 9.5, cx + 11, o + 12.5), 210, 330, fill="#F0E6D2"); d.ellipse(e(cx - 9.6, o - 5.2, cx + 9.6, o + 5.2), fill="#F0E6D2", outline=ti, width=7); d.ellipse(e(cx - 4.6, o - 4.6, cx + 4.6, o + 4.6), fill="#5A286E"); d.ellipse(e(cx - 2.3, o - 2.3, cx + 2.3, o + 2.3), fill="#0A060C"); d.ellipse(e(cx - 2, o - 3, cx - 0.4, o - 1.4), fill="#FFFFFF")
    elif est == "linternas":
        o = y + 1; d.line(e(cx, o - 1, cx, o + 3), fill="#3C1E14", width=6); d.ellipse(e(cx - 13, o + 3, cx + 13, o + 27), fill="#E0661E"); d.ellipse(e(cx - 8, o + 5, cx + 5, o + 24), fill="#F59038"); d.ellipse(e(cx - 5, o + 9, cx + 1, o + 20), fill="#FFC46A")
        for k in (-9, -5, 0, 5, 9): d.arc(e(cx - abs(k) - 0.3, o + 3, cx + abs(k) + 0.3, o + 27), 270 if k > 0 else 90, 90 if k > 0 else 270, fill="#B04410", width=4)
        for b in (1.6, 25.4): d.rounded_rectangle(e(cx - 6.5, o + b, cx + 6.5, o + b + 2.4), 8, fill="#F6CE60")
        for k in range(-3, 4): d.line(e(cx + k * 0.5, o + 27.8, cx + k * 0.75, o + 34), fill="#F6CE60", width=4)
    elif est == "mahjong":
        for i, (c, s) in enumerate((("#C81E1E", "中"), ("#1E783C", "發"), ("#1E3C96", "八"), ("#C81E1E", "東"))): x = 4.6 + i * 11.4; d.rounded_rectangle(e(x, y + 4, x + 10, y + 20), 14, fill="#C8A63C"); d.rounded_rectangle(e(x, y + 3, x + 10, y + 17.6), 14, fill="#F8F2E0"); d.text(((x + 5) * Q, (y + 10.3) * Q), s, font=f(8.6 * Q, "tw", True), fill=c, anchor="mm")
        renglones(d, e, y + 25, 5, "#96C8A0")
    elif est == "karaoke":
        o = y + 2; d.ellipse(e(cx - 7.5, o, cx + 7.5, o + 15), fill="#10323C", outline="#47E6FF", width=9)
        for k in range(-3, 4): d.line(e(cx - 6.6, o + 7.5 + k * 1.9, cx + 6.6, o + 7.5 + k * 1.9), fill="#2A98AC", width=4); d.line(e(cx + k * 1.9, o + 1.2, cx + k * 1.9, o + 13.8), fill="#2A98AC", width=4)
        d.polygon(e(cx - 3, o + 15, cx + 3, o + 15, cx + 1.8, o + 31, cx - 1.8, o + 31), fill="#C8C8D2"); d.rectangle(e(cx - 4, o + 14, cx + 4, o + 16.4), fill="#47E6FF")
        for x, yy in ((8, o + 4), (42, o + 9), (11, o + 20)): d.ellipse(e(x - 2, yy + 5, x + 2.4, yy + 8.4), fill="#FF4FA3"); d.line(e(x + 2, yy - 2, x + 2, yy + 7), fill="#FF4FA3", width=7); d.line(e(x + 2, yy - 2, x + 6, yy + 1), fill="#FF4FA3", width=9)
    elif est == "oferta": d.text((W / 2, (y + 12) * Q), sub, font=f(19 * Q, "jp"), fill="#C81818", anchor="mm"); d.rectangle(e(6, y + 25, 48, y + 26.4), fill="#C81818"); renglones(d, e, y + 30, 3, "#785A1E"); sub = ""
    elif est == "fuegos":
        for fx, fy, R, c in ((16, y + 10, 12, "#FF78B4"), (38, y + 8, 10, "#6EE6FF"), (28, y + 23, 10, "#FFD25A")):
            for a in range(0, 360, 12): g = math.radians(a); R2 = R * (0.8 + 0.2 * r.random()); d.line(e(fx + 2 * math.cos(g), fy + 2 * math.sin(g), fx + R2 * math.cos(g), fy + R2 * math.sin(g)), fill=c, width=3); x, yy = fx + R2 * math.cos(g), fy + R2 * math.sin(g); d.ellipse(e(x - 0.5, yy - 0.5, x + 0.5, yy + 0.5), fill="#FFFFF0")
    elif est == "matsuri":
        for i in range(5): x = 6 + i * 10.4; d.line(e(x - 5.4, y, x + 5.4, y), fill="#3C2828", width=4); d.ellipse(e(x - 3.4, y + 1, x + 3.4, y + 10), fill="#DC2828" if i % 2 == 0 else "#FAF6EC", outline="#961E1E", width=4)
        d.line(e(cx, y + 28, cx, y + 34.5), fill="#966E3C", width=22); d.ellipse(e(cx - 11, y + 12, cx + 11, y + 32), fill="#285AAA"); d.ellipse(e(cx - 4.6, y + 17, cx + 4.6, y + 26.4), fill="#F4F0E6")
    elif est == "carnaval":
        o = y + 2; d.polygon(e(cx, o, cx - 18, o + 22, cx + 18, o + 22), fill="#F0ECDC")
        for k in range(-3, 4): d.polygon(e(cx, o, cx + k * 6 - 1.5, o + 22, cx + k * 6 + 1.5, o + 22), fill="#DC3228")
        d.rectangle(e(cx - 18, o + 22, cx + 18, o + 31), fill="#DC3228"); d.polygon(e(cx, o + 21, cx - 4, o + 31, cx + 4, o + 31), fill="#140E0C")
    elif est == "perro":                                                                            # foto pegada: un perro marron sentado
        d.rectangle(e(8, y + 1, 46, y + 33), fill="#F4EEDC"); d.rectangle(e(9.5, y + 2.5, 44.5, y + 31.5), fill="#7E8C84"); d.rectangle(e(9.5, y + 23, 44.5, y + 31.5), fill="#A89C7C"); m, o = "#8A5A30", "#5E3A1E"; q = y + 4
        d.polygon(e(17, y + 31.5, 19, q + 15, 24, q + 11, 31, q + 11, 35, q + 16, 37, y + 31.5), fill=m); d.polygon(e(22, y + 31.5, 24, q + 15, 30, q + 15, 32, y + 31.5), fill="#D8C09A"); d.ellipse(e(19.5, q + 0.5, 34.5, q + 14.5), fill=m); d.ellipse(e(23, q + 6.6, 31, q + 14.6), fill="#D8C09A")
        d.polygon(e(20.5, q + 4, 16.2, q + 9, 17.6, q + 14, 21.5, q + 10), fill=o); d.polygon(e(33.5, q + 4, 37.8, q + 9, 36.4, q + 14, 32.5, q + 10), fill=o)
        for s in (-1, 1): d.ellipse(e(cx + s * 3.4 - 1, q + 5, cx + s * 3.4 + 1, q + 7), fill="#160E0A"); d.ellipse(e(cx + s * 3.4 - 0.5, q + 5.3, cx + s * 3.4, q + 5.8), fill="#F0E8DC")
        d.ellipse(e(cx - 1.7, q + 7.6, cx + 1.7, q + 9.8), fill="#160E0A"); d.arc(e(cx - 2.8, q + 9, cx, q + 12.4), 20, 120, fill="#3A2416", width=5); d.arc(e(cx, q + 9, cx + 2.8, q + 12.4), 60, 160, fill="#3A2416", width=5); d.rectangle(e(22, q + 14.4, 32, q + 15.8), fill="#B02A20"); renglones(d, e, y + 35.5, 3, "#5A4432"); sub = ""
    if sub: d.text((W / 2, (65 if est != "alquiler" else 62) * Q), sub, font=f(min(8.6, 46.0 / max(1, len(sub) * 0.62)) * Q, idi), fill=ch, anchor="mm")
    guardar(n, im, seed, 0.9)


def renglones(d, e, y, n, c):
    for k in range(n): d.rectangle(e(6, y + k * 3.4, 48 - (k % 3) * 5, y + k * 3.4 + 1.1), fill=c)


def manchas(n):
    """El afiche de Hugo. Una fotocopia de verdad: la foto del gato, toner disparejo, tiritas con el telefono."""
    Q = 8; W, H = 108 * Q, 144 * Q; r = np.random.default_rng(2511); im = Image.new("L", (W, H), 228); d = ImageDraw.Draw(im); es = lambda t: ImageFont.truetype("/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf", int(t * Q)) if os.path.exists("/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf") else f(t * Q)
    d.text((W / 2, 13 * Q), "SE BUSCA", font=es(17), fill=24, anchor="mm"); x0, y0, x1, y1 = 14 * Q, 24 * Q, 94 * Q, 80 * Q; w, h = x1 - x0, y1 - y0; g = Image.new("L", (w, h), 74); k = ImageDraw.Draw(g); k.rectangle([0, int(h * 0.80), w, h], fill=116); p = lambda *v: [v[i] * (w if i % 2 == 0 else h) for i in range(len(v))]
    k.line(p(0.69, 0.93, 0.80, 0.90, 0.85, 0.74, 0.80, 0.56), fill=214, width=int(w * 0.045), joint="curve"); k.polygon(p(0.33, 1.0, 0.345, 0.70, 0.40, 0.46, 0.60, 0.46, 0.66, 0.70, 0.69, 1.0), fill=226); k.ellipse(p(0.52, 0.66, 0.74, 1.04), fill=216); k.ellipse(p(0.355, 0.12, 0.645, 0.50), fill=232)
    k.polygon(p(0.365, 0.27, 0.375, 0.02, 0.475, 0.15), fill=232); k.polygon(p(0.635, 0.27, 0.625, 0.02, 0.525, 0.15), fill=232); k.polygon(p(0.385, 0.19, 0.388, 0.075, 0.44, 0.15), fill=150); k.polygon(p(0.615, 0.19, 0.612, 0.075, 0.56, 0.15), fill=150)
    for cx, cy, rx, ry in ((0.575, 0.20, 0.065, 0.085), (0.405, 0.62, 0.055, 0.10), (0.62, 0.80, 0.075, 0.09), (0.47, 0.90, 0.05, 0.06), (0.825, 0.66, 0.03, 0.05), (0.39, 0.17, 0.03, 0.05)): k.ellipse(p(cx - rx, cy - ry, cx + rx, cy + ry), fill=34)
    for ex in (0.44, 0.56): k.ellipse(p(ex - 0.030, 0.265, ex + 0.030, 0.345), fill=176); k.ellipse(p(ex - 0.010, 0.272, ex + 0.010, 0.338), fill=10)
    k.polygon(p(0.482, 0.375, 0.518, 0.375, 0.50, 0.405), fill=70); k.arc(p(0.455, 0.37, 0.50, 0.44), 10, 120, fill=70, width=4); k.arc(p(0.50, 0.37, 0.545, 0.44), 60, 170, fill=70, width=4)
    for s in (-1, 1):
        for a in (-0.02, 0.015, 0.05): k.line(p(0.5 + s * 0.06, 0.395 + a * 0.4, 0.5 + s * 0.22, 0.38 + a), fill=200, width=2)
    k.ellipse(p(0.37, 0.93, 0.47, 1.03), fill=236); k.ellipse(p(0.52, 0.93, 0.62, 1.03), fill=236); q = np.asarray(g.filter(ImageFilter.GaussianBlur(3))).astype(float) * (0.88 + 0.24 * B.noise(h, w, 1.2, 7, 12)) + 26 * (B.pelo_rect(h, w, 9) - 1) * 4; q = 255 * B.step(q + r.normal(0, 24, q.shape), 70, 190); im.paste(Image.fromarray(q.clip(18, 236).astype("u1")), (x0, y0)); d = ImageDraw.Draw(im); d.rectangle([x0 - 3, y0 - 3, x1 + 3, y1 + 3], outline=24, width=5)
    d.text((W / 2, 91 * Q), "MANCHAS", font=es(14.5), fill=24, anchor="mm"); d.text((W / 2, 103.5 * Q), "GATO BLANCO Y NEGRO", font=es(6.6), fill=24, anchor="mm"); d.text((W / 2, 112.5 * Q), "SE PERDIÓ CERCA DEL PUERTO", font=es(5.6), fill=24, anchor="mm"); ty = 123 * Q; paso = (W - 4 * Q) / 7.0
    for i in range(7):
        a, b = 2 * Q + i * paso, 2 * Q + (i + 1) * paso
        if i in (2, 5): d.polygon([(a, H)] + [(a + (b - a) * u / 8, ty + 6 + r.random() * 16) for u in range(9)] + [(b, H)], fill=52); continue
        for yy in range(ty, H, 14): d.line([b, yy, b, yy + 6], fill=130, width=2)
        t = Image.new("L", (H - ty - 8, int(b - a) - 8), 228); ImageDraw.Draw(t).text((t.width / 2, t.height / 2), "555-0144", font=es(4.3), fill=30, anchor="mm"); im.paste(t.rotate(90, expand=True), (int(a + 4), ty + 5))
    d.line([2 * Q, ty, W - 2 * Q, ty], fill=130, width=2); a = np.asarray(im).astype(float); ton = B.noise(H, W, 1.6, 21, 3, ax=0.2, ay=3); a = a + (128 - a) * 0.16 * B.step(ton, 0.5, 0.8); a = np.where(r.random((H, W)) > 0.9988, 50, a); a[:, int(W * 0.63):int(W * 0.63) + 5] += 20; out = np.repeat(nd.gaussian_filter(a, 0.7)[..., None], 3, -1) * np.array((1.0, 0.985, 0.94))
    for cx in (7, 101): x = cx * Q; out[:7 * Q, max(0, x - 7 * Q):x + 7 * Q] = out[:7 * Q, max(0, x - 7 * Q):x + 7 * Q] * 0.5 + np.array((226, 210, 160)) * 0.5
    guardar(n, Image.fromarray(out.clip(0, 255).astype("u1")), 2511, 0.55)


if __name__ == "__main__":
    c = 0
    for i, q in enumerate(csv.DictReader(open(CSV, encoding="utf-8-sig"))):
        n, fm, idi, t = q["archivo"][:-4], q["formato"], q["idioma"], q["texto"]; est = n.split("_")[-1]
        if fm in ("V5", "V2", "H5") and est in ESTILOS: lineal(n, t, idi, est, fm[0] == "V", 100 + i)
        elif fm.startswith("N") and est.startswith("neon-"): neon(n, t, idi, est[5:], i)
        elif fm == "K" and est in PAL: afiche(n, t, idi, est, 300 + i)
        elif n == "P_es_01_fotocopia": manchas(n)
        else: continue
        c += 1
    print(c, "carteles")
