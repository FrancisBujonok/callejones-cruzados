"""
Prueba de estilo "foto" (videoclub): todo lo impreso. Tapas, lomos, afiches, carteles y calcomanias.

Uso: python foto_graficas.py <carpeta de salida> <carpeta con capturas del juego>

Las tapas no usan peliculas reales: son fotos de los lugares de Callejones Cruzados (las capturas de
las pruebas), recortadas, tenidas y con titulos inventados. En el videoclub hay una pelicula de cada
lugar por donde pasaste. Nadie lo dice: hay que darse cuenta.
"""
import sys, os, glob, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance, ImageOps

OUT, CAP = sys.argv[1], sys.argv[2]
DEC = os.path.join(OUT, "Calcos"); os.makedirs(DEC, exist_ok=True)
R = random.Random(44)
N = "/usr/share/fonts/opentype/noto/"
F = {"anton": "Anton", "cjk": N + "NotoSansCJK-Black.ttc", "serif": N + "NotoSerifCJK-Black.ttc", "lib": "LiberationSans-Bold", "narrow": "LiberationSansNarrow-Bold",
     "mono": "LiberationMono-Bold", "bitter": "Lora", "thai": "Loma-Bold", "mont": "Montserrat"}


def path_of(name):
    if name.startswith("/"): return name
    for root in ("/usr/share/fonts", os.path.expanduser("~/.fonts"), "/usr/local/share/fonts"):
        for d, _, fs in os.walk(root):
            for f in fs:
                if f.lower().startswith(name.lower()) and f.lower().endswith((".ttf", ".otf", ".ttc")): return os.path.join(d, f)
    return N + "NotoSansCJK-Bold.ttc"


PATHS = {k: path_of(v) for k, v in F.items()}
def font(k, s): return ImageFont.truetype(PATHS[k], int(s))


def fit(d, text, k, w, s):
    while s > 6 and d.textlength(text, font(k, s)) > w: s -= 1
    return font(k, s)


# ------------------------------------------------------------------ las fotos
# (carpeta/captura, titulo, bajada, genero)
FILMS = [
 ("p46/03_la_dicen_mirando_para_alla", "迷津", "EL VADO DE LOS PERDIDOS", "drama"), ("p46/05_un_vendedor_me_la_dice", "NO COMPRES NADA", "Lo que se paga se queda", "terror"),
 ("p47/02_dejo_la_mascara", "LA MÁSCARA DEL ALTAR", "Alguien la usó antes", "terror"), ("p49/02_reloj_040", "LAS SIETE Y CUARENTA", "Siempre las siete y cuarenta", "drama"),
 ("p50/03_los_puestos_solos", "空店", "PUESTOS VACÍOS", "terror"), ("p51/05_bailando_c", "LA QUE BAILA AL FINAL", "Con orquesta en vivo", "musical"),
 ("p52/05_noche_despues_a", "FERIA SIN NADIE", "Segunda parte", "terror"), ("p53/03_musico_1", "EL HOMBRE DEL BANCO", "Una historia de amor", "drama"),
 ("p53/06_me_mira", "CUIDADO CON LOS CHICOS PERDIDOS", "迷子に注意", "policial"), ("p53/08_calle_variada", "마지막 장날", "EL ÚLTIMO DÍA DE FERIA", "drama"),
 ("p57/06_escalera_bajando", "BAJAR Y BAJAR", "No hay cuarto piso", "terror"), ("p57/08_barcito_5F", "포장마차", "UNA MESA PARA UNO", "comedia"),
 ("p58/p58_galeria", "2B", "La puerta de al lado", "terror"), ("p59/p59_play_mostrador", "LUZ ROJA", "Recepción abierta toda la noche", "policial"),
 ("p60/p60_calle_este", "CALLE DE UNA SOLA MANO", "Nadie vuelve por donde vino", "accion"), ("p60/p60_play_calle", "TAXI A NINGÚN LADO", "無線計程車", "accion"),
 ("p61/p61_barrendero_cerca", "EL BARRENDERO", "Barre de noche. ¿Qué barre?", "terror"), ("p62/a06_fideos", "FIDEOS A LAS CUATRO", "拉麵午夜", "comedia"),
 ("p62/b09_patio_final", "LA VENTANA DE ENFRENTE", "Te está mirando", "terror"), ("p62/b11_tienda_final", "24 HORAS", "24H 便利商店", "comedia"),
 ("p63/c04_susto_llave", "SE TE CAYÓ LA LLAVE", "Gracias. ¿Cómo sabías cuál era?", "terror"), ("p64/p64_01_pocha", "NARANJA", "주황색", "drama"),
 ("p65/p65_05_habitacion_final", "PIEZA POR HORA", "Cama, ventilador, una tele", "drama"), ("p66/p66_01_susto", "DETRÁS TUYO", "뒤에 있어", "terror"),
 ("p67/p67_02_afuera_sintelon", "CALLEJONES CRUZADOS", "La película", "terror"), ("p67/p67_05_puerta_cerrada", "LA PUERTA ESTABA ACÁ", "Ahora hay una pared", "terror"),
 ("p68/02_llegada_feria", "FAROLITO", "Un corto de cuarenta y cuatro minutos", "infantil"), ("p69/01_lavarropas", "CENTRIFUGADO", "コインランドリー", "terror"),
 ("p69/07_de_cerca", "ALGO DA VUELTAS", "No la abras mientras anda", "terror"), ("p70/J_taxi", "AMARILLO", "Persecución en la ciudad sin mapa", "accion"),
 ("p70/H_4B_cama", "4B", "Todo está como lo dejaste", "terror"), ("p71/7_sombras_baranda", "TERCER PISO, FONDO", "Se oye pasar a alguien", "policial"),
 ("p73/limite", "NIEVE DE ENERO", "Не остановился", "drama"), ("p73/w1", "ÚLTIMO COLECTIVO", "La línea 44 no frena", "terror"),
 ("p75/sentado", "SENTADO ATRÁS", "El que se baja, pierde", "drama"), ("p75/paro_puertas", "PUERTAS QUE ABREN SOLAS", "Suba. No pregunte.", "terror"),
 ("p76/media", "DORMIR AFUERA", "Ganadora de nada", "drama"), ("p77/apagado", "TERMINAL", "Todos los micros salieron", "drama"),
 ("p84/11_garra", "인형뽑기", "TRES INTENTOS", "infantil"), ("p84/24_cumple", "CUMPLEAÑOS EN LA SALA 3", "Vinieron todos menos vos", "terror"),
 ("p84/17_pasillo", "노래방", "LA QUE CANTA EN LA SALA 6", "musical"), ("p85/12_general", "LA PILETA DE ATRÁS", "Nadie nada solo", "terror"),
 ("p85/14_tiza", "RAYUELA", "Falta el cuatro", "infantil"), ("p85/18_manos", "MANOS EN LA PARED", "Tercera entrega", "terror"),
 ("p86/f_torres", "NOCHE LARGA", "피시방 24시", "accion"), ("p86/n06_campera", "CREÍ QUE ERA ALGUIEN", "Era una campera", "terror"),
 ("p87/n01_soga", "ROPA TENDIDA", "Una talla para cada uno", "drama"), ("p87/n02_tacho", "PAPEL QUEMADO", "Lo que se manda, llega", "drama"),
 ("p88/n10_agua", "NO HAY NADIE EN EL AGUA", "銭湯", "terror"), ("p88/n12_mural1", "EL QUE CAMINA A LA MONTAÑA", "Pintado a mano", "drama"),
 ("p88/n02_locker", "LOCKER 14", "Gotea", "terror"), ("p89/c_Escuela", "CIELO", "Las pisadas no llegan", "infantil"),
 ("p89e/2_pecera", "UN PECECITO", "金魚すくい", "infantil"), ("p89d/3_mano1", "SI ME PIERDO, 4B", "迷子札", "drama"),
 ("p46/01_afiche_con_la_palabra", "SE BUSCA: MANCHAS", "Un gato. Una ciudad.", "infantil"), ("p89b/c_Karaoke_0", "CONEJOS", "Todos miran para el mismo lado", "terror"),
]
STYLE = {  # sombras, luces, color del titulo
 "terror": [((8, 10, 16), (196, 214, 206), (200, 30, 24)), ((20, 4, 4), (236, 150, 110), (240, 236, 224)), ((4, 14, 12), (150, 206, 170), (228, 226, 60))],
 "drama": [((22, 16, 34), (250, 206, 168), (250, 244, 230)), ((10, 24, 38), (232, 220, 196), (246, 238, 214)), ((36, 20, 14), (252, 222, 170), (255, 250, 236))],
 "policial": [((6, 12, 28), (180, 206, 236), (250, 206, 40)), ((16, 16, 16), (222, 222, 216), (214, 36, 30))],
 "accion": [((30, 8, 4), (255, 190, 80), (255, 232, 60)), ((6, 14, 34), (120, 200, 255), (255, 84, 20))],
 "comedia": [((60, 24, 16), (255, 240, 190), (255, 80, 60)), ((20, 50, 70), (255, 246, 210), (255, 214, 40))],
 "musical": [((50, 8, 50), (255, 190, 210), (255, 236, 120)), ((20, 10, 60), (250, 170, 230), (255, 255, 255))],
 "infantil": [((20, 60, 90), (255, 244, 190), (255, 90, 120)), ((70, 30, 60), (255, 236, 200), (90, 220, 200))],
}


def photo(key, w, h, i):
    fs = glob.glob(os.path.join(CAP, key + "*.png"))
    im = Image.open(fs[0]).convert("RGB")
    W, H = im.size; im = im.crop((int(W * 0.03), 0, int(W * 0.97), int(H * 0.79)))        # sin los textos de abajo
    W, H = im.size; r = w / h; cw = min(W, H * r); ch = cw / r
    x = (W - cw) * (0.5 + 0.35 * R.uniform(-1, 1)); y = (H - ch) * R.random()
    im = im.crop((int(x), int(y), int(x + cw), int(y + ch))).filter(ImageFilter.GaussianBlur(1.0)).resize((w, h), Image.LANCZOS)
    im = ImageOps.autocontrast(im, cutoff=(1, 2)); g = np.asarray(im).astype(float).mean()
    return ImageEnhance.Brightness(im).enhance(min(1.9, 118 / max(g, 30))).filter(ImageFilter.UnsharpMask(3, 60, 2))


def grade(im, dark, lite, keep):
    a = np.asarray(im).astype(float) / 255; l = (a @ [0.3, 0.59, 0.11])[..., None]
    duo = np.array(dark) / 255 * (1 - l) + np.array(lite) / 255 * l
    return Image.fromarray((np.clip(a * keep + duo * (1 - keep), 0, 1) * 255).astype("u1"))


def shade(im, top, bot):
    w, h = im.size; v = np.linspace(0, 1, h)[:, None, None]
    k = 1 - top * np.clip(1 - v * 3, 0, 1) - bot * np.clip(v * 2.4 - 1.4, 0, 1)
    return Image.fromarray((np.asarray(im) * np.clip(k, 0, 1)).astype("u1"))


def text(d, xy, t, f, fill, anchor="mm", stroke=0, sf=(0, 0, 0)):
    x, y = xy; d.text((x + max(1, f.size // 22), y + max(1, f.size // 22)), t, font=f, fill=(0, 0, 0), anchor=anchor, stroke_width=stroke)
    d.text((x, y), t, font=f, fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=sf)


def cjk(t): return any(ord(c) > 0x2E7F for c in t)


def lines(t, n):
    ws, out = t.split(), [""]
    for w in ws:
        if len(out[-1]) + len(w) + 1 > n and out[-1]: out.append(w)
        else: out[-1] = (out[-1] + " " + w).strip()
    return out


def cover(i, w, h, variant=0):
    """Una tapa (o un afiche). Seis maquetas, como las de un videoclub de los noventa."""
    key, title, sub, gen = FILMS[i]; R.seed(i * 97 + variant * 13)
    dark, lite, tc = R.choice(STYLE[gen]); lay = R.choice([0, 1, 2, 3, 4, 5]) if not cjk(title) else R.choice([1, 2, 5])
    im = grade(photo(key, w, h, i), dark, lite, R.choice([0.25, 0.45, 0.7])); d = ImageDraw.Draw(im); s = w / 100
    k = "serif" if gen in ("drama", "musical") else "cjk" if cjk(title) else R.choice(["anton", "anton", "cjk", "serif"])
    if lay in (0, 5) or not cjk(title) and lay == 2:                                         # foto entera, titulo abajo
        im = shade(im, 0.55, 0.85); d = ImageDraw.Draw(im); ls = lines(title, 11); f = fit(d, max(ls, key=len), k, w * 0.88, s * (24 if len(ls) < 3 else 17))
        y = h * 0.90 - (len(ls) - 1) * f.size * 1.02
        for l in ls: text(d, (w / 2, y), l, f, tc); y += f.size * 1.02
        text(d, (w / 2, h * 0.06), sub, fit(d, sub, "cjk", w * 0.86, s * 6), (236, 232, 220))
    elif lay == 1:                                                                           # titulo enorme arriba, franja abajo
        im = shade(im, 0.7, 0.5); d = ImageDraw.Draw(im); ls = lines(title, 9); f = fit(d, max(ls, key=len), k, w * 0.90, s * (36 if len(ls) < 2 else 22)); y = h * 0.05 + f.size * 0.55
        for l in ls: text(d, (w / 2, y), l, f, tc); y += f.size * 1.0
        d.rectangle((0, h * 0.90, w, h), fill=dark); text(d, (w / 2, h * 0.95), sub, fit(d, sub, "cjk", w * 0.9, s * 7), lite)
    elif lay == 2:                                                                           # titulo vertical
        im = shade(im, 0.3, 0.4); d = ImageDraw.Draw(im); f = font("serif", min(s * 34, h * 0.8 / max(1, len(title)) * 0.95)); y = h * 0.08 + f.size / 2
        for c in title: text(d, (w * (0.80 if i % 2 else 0.20), y), c, f, tc); y += f.size * 1.02
        text(d, (w / 2, h * 0.95), sub, fit(d, sub, "cjk", w * 0.9, s * 7), (240, 236, 224))
    elif lay == 3:                                                                           # marco de color
        b = int(w * 0.07); fr = Image.new("RGB", (w, h), tuple(int(c * 0.8) for c in tc)); fr.paste(im.resize((w - 2 * b, int(h * 0.66))), (b, b)); im = fr; d = ImageDraw.Draw(im)
        ls = lines(title, 13); f = fit(d, max(ls, key=len), k, w * 0.86, s * 17); y = h * 0.80 - (len(ls) - 1) * f.size * 0.4
        for l in ls: d.text((w / 2, y), l, font=f, fill=dark, anchor="mm"); y += f.size
        d.text((w / 2, h * 0.955), sub, font=fit(d, sub, "cjk", w * 0.86, s * 6), fill=dark, anchor="mm")
    else:                                                                                    # partida al medio
        a = grade(photo(FILMS[(i * 7 + 3) % len(FILMS)][0], w, h // 2, i), lite, dark, 0.2); im.paste(a, (0, 0)); d = ImageDraw.Draw(im)
        d.rectangle((0, h * 0.41, w, h * 0.60), fill=dark); ls = lines(title, 14); f = fit(d, max(ls, key=len), k, w * 0.92, s * (22 if len(ls) < 2 else 13)); y = h * 0.505 - (len(ls) - 1) * f.size * 0.5
        for l in ls: d.text((w / 2, y), l, font=f, fill=tc, anchor="mm"); y += f.size
        text(d, (w / 2, h * 0.95), sub, fit(d, sub, "cjk", w * 0.9, s * 6), (240, 236, 224))
    if lay in (0, 3, 4, 5) and R.random() < 0.7:                                             # el cartelito de formato y la edad
        x, y = w * R.choice([0.14, 0.86]), h * 0.15; d.rectangle((x - s * 7, y - s * 3.5, x + s * 7, y + s * 3.5), fill=(236, 234, 226)); d.text((x, y), R.choice(["VCD", "VHS", "18", "44", "PAL"]), font=font("lib", s * 6), fill=(20, 20, 20), anchor="mm")
    a = np.asarray(im).astype(float) + np.random.default_rng(i).normal(0, 4, (h, w, 1))
    return Image.fromarray(np.clip(a, 0, 255).astype("u1")), dark, lite, tc, title


def atlas_tapas():
    """70 tapas en 10 x 7 (Tapas.png) y sus 70 lomos en 70 x 1 (Lomos.png)."""
    cw, ch = 204, 292; A = Image.new("RGB", (2048, 2048), (20, 20, 22)); sw, sh = 29, 512; S = Image.new("RGB", (2048, 512), (20, 20, 22))
    for i in range(70):
        im, dark, lite, tc, title = cover(i % len(FILMS), cw * 2, ch * 2, i // len(FILMS)); im = im.resize((cw, ch), Image.LANCZOS)
        A.paste(im, ((i % 10) * cw + 4, (i // 10) * ch + 2))
        R.seed(i); bg = R.choice([dark, tc, lite, (230, 228, 220), (24, 24, 26), (190, 30, 26), (30, 70, 130), (20, 96, 70)]); fg = (240, 238, 230) if sum(bg) < 360 else (24, 22, 24)
        sp = Image.new("RGB", (sh * 2, sw * 2), tuple(bg)); d = ImageDraw.Draw(sp); d.rectangle((0, 0, sw * 2.2, sw * 2), fill=tuple(dark)); sp.paste(im.crop((0, 0, cw, cw)).resize((sw * 2, sw * 2)), (0, 0))
        f = fit(d, title, "cjk" if cjk(title) else R.choice(["anton", "narrow", "cjk"]), sh * 1.35, sw * 1.35); d.text((sw * 2.9, sw), title, font=f, fill=fg, anchor="lm")
        d.rectangle((sh * 2 - sw * 2.4, 4, sh * 2 - 8, sw * 2 - 5), outline=fg, width=2); d.text((sh * 2 - sw * 1.3, sw), "VCD", font=font("lib", sw * 0.75), fill=fg, anchor="mm")
        S.paste(sp.rotate(-90, expand=True).resize((sw, sh), Image.LANCZOS), (i * sw + 9, 0))
    A.save(os.path.join(OUT, "Tapas.png")); S.save(os.path.join(OUT, "Lomos.png")); print("Tapas, Lomos")


def atlas_afiches():
    """12 afiches grandes, 4 x 3."""
    ids = [24, 0, 48, 27, 33, 41, 5, 14, 53, 20, 9, 54]; w, h = 512, 682; A = Image.new("RGB", (2048, 2048))
    for k, i in enumerate(ids):
        im = cover(i, w, h, 3 + k)[0]; d = ImageDraw.Draw(im)
        a = np.asarray(im).astype(float); r = np.random.default_rng(k)
        for _ in range(3):                                                                   # dobleces del papel
            p = r.integers(60, (h if _ % 2 else w) - 60); ax = 0 if _ % 2 else 1; q = np.abs(np.arange(h if ax == 0 else w) - p); fold = 1 + 0.16 * np.exp(-(q / 1.5) ** 2) - 0.12 * np.exp(-((q - 3) / 3.0) ** 2)
            a *= fold[:, None, None] if ax == 0 else fold[None, :, None]
        A.paste(Image.fromarray(np.clip(a, 0, 255).astype("u1")), ((k % 4) * w, (k // 4) * h))
    A.save(os.path.join(OUT, "Afiches.png")); print("Afiches")


# ------------------------------------------------------------------ carteles
def worn(im, k=1.0, seed=0):
    """Gastado: polvo, sol y algun raspon. Sin esto un cartel parece un archivo, no una cosa."""
    w, h = im.size; r = np.random.default_rng(seed); a = np.asarray(im.convert("RGB")).astype(float)
    n = np.asarray(Image.fromarray((r.random((max(3, h // 24), max(3, w // 24))) * 255).astype("u1")).resize((w, h), Image.BICUBIC)).astype(float) / 255
    f = np.asarray(Image.fromarray((r.random((h // 2, w // 2)) * 255).astype("u1")).resize((w, h), Image.BILINEAR)).astype(float) / 255
    a = a * (1 - 0.16 * k * n[..., None]) + 16 * k * f[..., None]; v = np.linspace(0, 1, h)[:, None, None]; a *= 1 - 0.18 * k * v ** 3
    return Image.fromarray(np.clip(a, 0, 255).astype("u1"))


def sign(name, w, h, bg, parts, seed=0):
    im = Image.new("RGB", (w * 2, h * 2), bg); d = ImageDraw.Draw(im)
    for t, k, s, x, y, c in parts: d.text((x * w * 2, y * h * 2), t, font=fit(d, t, k, w * 1.94, s * 2), fill=c, anchor="mm")
    worn(im.resize((w, h), Image.LANCZOS), 1, seed).save(os.path.join(OUT, name + ".png")); print(name)


def carteles():
    red, cream, ink, teal, yel = (164, 30, 26), (238, 232, 214), (22, 20, 22), (24, 92, 84), (240, 196, 40)
    sign("Cartel_Local", 1024, 176, (14, 14, 16), [("彼岸影視", "serif", 80, 0.185, 0.47, (214, 40, 34)), ("VIDEO OTRA ORILLA", "anton", 84, 0.665, 0.40, cream), ("VCD · CASETES · ALQUILER · 24 H", "narrow", 30, 0.665, 0.80, (190, 184, 168))], 1)
    sign("Cartel_Local_B", 768, 384, cream, [("彼岸影視", "serif", 150, 0.5, 0.36, red), ("VIDEO OTRA ORILLA", "anton", 92, 0.5, 0.76, ink)], 2)
    for i, (n, a, b) in enumerate([("Devolucion", "DEVOLUCIÓN", "還片處 · 반납"), ("Alquiler", "ALQUILER", "出租 · 대여"), ("Terror", "TERROR", "恐怖片 · 공포"), ("Estrenos", "ESTRENOS", "新片 · 新作"), ("Drama", "DRAMA", "文藝片 · 드라마"), ("Oferta", "3 x 2", "大特價 · 할인")]):
        sign("Cartel_" + n, 512, 160, red if i != 5 else yel, [(a, "anton", 92, 0.5, 0.40, cream if i != 5 else red), (b, "cjk", 36, 0.5, 0.83, cream if i != 5 else ink)], 10 + i)
    sign("Cartel_Caja", 256, 256, cream, [("收銀", "serif", 96, 0.5, 0.36, red), ("CAJA", "anton", 60, 0.5, 0.76, ink)], 20)
    # el aviso de la heladera
    sign("Cartel_Frio", 512, 128, (26, 88, 150), [("冰凍 · COLD · BIEN FRÍO", "cjk", 52, 0.5, 0.5, cream)], 21)
    # revistas: dos filas de cuatro tapas chicas en una lamina
    M = Image.new("RGB", (1024, 512), (230, 226, 214))
    for k in range(8): M.paste(cover((k * 5 + 2) % len(FILMS), 256, 256, 9)[0], ((k % 4) * 256, (k // 4) * 256))
    M.save(os.path.join(OUT, "Revistas.png"))
    # etiquetas de precio: 4 x 4
    P = Image.new("RGB", (512, 256), cream); d = ImageDraw.Draw(P)
    for k in range(16):
        x, y = (k % 4) * 128, (k // 4) * 64; d.rectangle((x, y, x + 127, y + 63), fill=cream if k % 3 else yel, outline=(120, 110, 96)); d.rectangle((x, y, x + 127, y + 15), fill=red)
        d.text((x + 64, y + 40), "$" + str(R.choice([44, 144, 440, 4, 404, 1444, 444])), font=font("lib", 32), fill=ink, anchor="mm")
    worn(P, 0.6, 5).save(os.path.join(OUT, "Precios.png"))


# ------------------------------------------------------------------ calcomanias para los modelos (con transparencia)
def decal(name, w, h, draw, bg=None):
    im = Image.new("RGBA", (w * 2, h * 2), bg or (0, 0, 0, 0)); draw(ImageDraw.Draw(im), w * 2, h * 2); im.resize((w, h), Image.LANCZOS).save(os.path.join(DEC, name + ".png"))


def calcos():
    def keys(d, w, h):                                                                       # teclado de la registradora
        cols = [(226, 222, 206)] * 9 + [(190, 60, 50), (60, 110, 170), (90, 150, 90)]
        for r in range(4):
            for c in range(7):
                x, y = (c + 0.12) * w / 7, (r + 0.12) * h / 4; d.rounded_rectangle((x, y, x + w / 7 * 0.76, y + h / 4 * 0.76), 6, fill=R.choice(cols) if c > 3 else cols[0], outline=(70, 68, 62), width=2)
                if c < 3: d.text((x + w / 14 * 0.76, y + h / 8 * 0.76), "789456123·0,"[r * 3 + c], font=font("lib", h / 9), fill=(30, 30, 30), anchor="mm")
    decal("Foto_Teclas", 256, 144, keys, (54, 54, 52, 255))
    def lcd(d, w, h):
        for k, t in enumerate(["ARTICULO        CANT", "VCD  LOCKER 14     1", "VCD  4B            1", "VCD  CENTRIFUGADO  1", "", "TOTAL         $ 4,44", "", "SOCIO 044   AL DIA"]):
            d.text((w * 0.05, h * (0.1 + k * 0.11)), t, font=font("mono", h * 0.085), fill=(120, 230, 140), anchor="lm")
    decal("Foto_Monitor", 256, 192, lcd, (8, 22, 14, 255))
    def vcr(d, w, h):
        d.rectangle((0, 0, w, h), fill=(26, 26, 28, 255)); d.rectangle((w * .06, h * .18, w * .55, h * .55), fill=(12, 12, 13), outline=(70, 70, 72), width=3)
        d.rectangle((w * .60, h * .2, w * .92, h * .55), fill=(6, 10, 12)); d.text((w * .76, h * .38), "0:44", font=font("mono", h * .30), fill=(90, 230, 220), anchor="mm")
        for k in range(8): d.rounded_rectangle((w * (.07 + k * .058), h * .70, w * (.115 + k * .058), h * .84), 4, fill=(120, 120, 122))
        d.text((w * .76, h * .76), "ORILLA  VHS HQ", font=font("narrow", h * .14), fill=(190, 190, 186), anchor="mm")
    decal("Foto_Videocasetera", 512, 112, vcr)
    def boom(d, w, h):
        d.rectangle((0, 0, w, h), fill=(92, 94, 98, 255))
        for cx in (.18, .82):
            for r in range(20, 1, -1): d.ellipse((cx * w - r * w * .0075, h * .60 - r * w * .0075, cx * w + r * w * .0075, h * .60 + r * w * .0075), fill=(30 + (r % 2) * 22,) * 3)
        d.rounded_rectangle((w * .36, h * .42, w * .64, h * .88), 10, fill=(28, 28, 30), outline=(150, 150, 152), width=4); d.rectangle((w * .41, h * .52, w * .59, h * .72), fill=(74, 66, 58))
        for cx in (.455, .545): d.ellipse((cx * w - 14, h * .62 - 14, cx * w + 14, h * .62 + 14), fill=(220, 216, 200))
        d.rectangle((w * .08, h * .08, w * .92, h * .26), fill=(206, 200, 178)); [d.line((w * (.1 + k * .02), h * .10, w * (.1 + k * .02), h * (.24 if k % 5 == 0 else .17)), fill=(40, 40, 40), width=3) for k in range(41)]; d.line((w * .54, h * .08, w * .54, h * .26), fill=(210, 40, 30), width=6)
    decal("Foto_Radio", 512, 256, boom)
    def bag(d, w, h):
        d.text((w / 2, h * .34), "彼岸影視", font=font("serif", h * .30), fill=(196, 30, 26, 235), anchor="mm"); d.text((w / 2, h * .66), "VIDEO OTRA ORILLA", font=fit(d, "VIDEO OTRA ORILLA", "anton", w * .96, h * .26), fill=(26, 24, 26, 235), anchor="mm"); d.text((w / 2, h * .90), "gracias · vuelva", font=font("lib", h * .10), fill=(26, 24, 26, 220), anchor="mm")
    decal("Foto_Bolsa", 256, 160, bag)
    def phone(d, w, h):
        d.rectangle((0, 0, w, h), fill=(150, 154, 160, 255)); d.rounded_rectangle((w * .12, h * .06, w * .88, h * .40), 8, fill=(40, 60, 70)); d.text((w / 2, h * .23), "22:44", font=font("mono", h * .11), fill=(170, 220, 220), anchor="mm")
        for r in range(4):
            for c in range(3): d.rounded_rectangle((w * (.14 + c * .26), h * (.50 + r * .115), w * (.34 + c * .26), h * (.58 + r * .115)), 5, fill=(196, 200, 204), outline=(80, 84, 90))
    decal("Foto_Telefono", 96, 192, phone)
    def deck(d, w, h):
        d.rectangle((0, 0, w, h), fill=(196, 198, 202, 255)); d.ellipse((w * .08, h * .10, w * .92, h * .92), outline=(120, 122, 126), width=6); d.ellipse((w * .40, h * .42, w * .60, h * .60), fill=(70, 72, 76)); d.text((w / 2, h * .80), "VCD", font=font("anton", h * .10), fill=(60, 62, 70), anchor="mm")
    decal("Foto_VCD", 192, 192, deck)


def arbol_y_ciudad():
    """Siluetas de atras: arboles (ramas que se dividen) y edificios con pocas ventanas prendidas."""
    w, h = 1024, 512; im = Image.new("RGBA", (w * 2, h * 2), (10, 9, 12, 0)); d = ImageDraw.Draw(im); r = random.Random(9)
    import math
    def branch(x, y, a, L, t):
        if t < 1.2 or L < 7:
            for _ in range(5): q = r.uniform(3, 9); px, py = x + r.uniform(-20, 20), y + r.uniform(-16, 16); d.ellipse((px - q, py - q * .7, px + q, py + q * .7), fill=(14, 15, 14, 255))
            return
        nx, ny = x + math.cos(a) * L, y - math.sin(a) * L; d.line((x, y, nx, ny), fill=(12, 11, 12, 255), width=max(1, int(t)))
        for _ in range(2 if r.random() < .75 else 3): branch(nx, ny, a + r.uniform(-.62, .62), L * r.uniform(.68, .88), t * .66)
    for k in range(9): branch(r.uniform(.05, .95) * w * 2, h * 2, math.pi / 2 + r.uniform(-.15, .15), r.uniform(100, 190), r.uniform(20, 34))
    im.resize((w, h), Image.LANCZOS).save(os.path.join(OUT, "Arboles.png"))
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im); x = -20
    while x < w:
        bw, bh = r.randint(60, 150), r.randint(180, 470); base = r.randint(16, 26); d.rectangle((x, h - bh, x + bw, h), fill=(base, base - 2, base + 6, 255))
        for yy in range(h - bh + 14, h - 10, 20):
            for xx in range(x + 9, x + bw - 12, 17):
                on = r.random(); d.rectangle((xx, yy, xx + 8, yy + 11), fill=(224, 170, 96, 255) if on < .07 else (150, 180, 190, 255) if on < .09 else (base + 8, base + 7, base + 14, 255))
        if r.random() < .6: d.rectangle((x + bw * .3, h - bh - 24, x + bw * .5, h - bh), fill=(base, base - 2, base + 4, 255)); d.line((x + bw * .7, h - bh, x + bw * .7, h - bh - 50), fill=(20, 18, 24, 255), width=2)
        x += bw + r.randint(-14, 8)
    im.save(os.path.join(OUT, "Ciudad.png")); print("Arboles, Ciudad")


def aclarar():
    """Las fotos del juego son oscuras y una tapa impresa no: se levantan los medios tonos y el color."""
    for n in ("Tapas", "Afiches", "Revistas"):
        im = Image.open(os.path.join(OUT, n + ".png")).convert("RGB"); im = im.point([min(255, int(255 * (i / 255) ** 0.70 * 1.06)) for i in range(256)] * 3)
        ImageEnhance.Color(im).enhance(1.18).save(os.path.join(OUT, n + ".png"))


if __name__ == "__main__":
    calcos(); carteles(); atlas_tapas(); atlas_afiches(); arbol_y_ciudad()
    aclarar()
