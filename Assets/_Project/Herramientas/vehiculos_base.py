"""
Paso 92: lo comun de los vehiculos de la feria (malla, textura y vista previa).

La idea es la de los autos de PS2: pocos poligonos y una buena foto de cada lado. Cada carroceria se hace con "costillas":
en varios puntos del largo se define un corte (zocalo, puerta, cintura, vidrio, techo) y se unen. La textura se dibuja con las
MISMAS medidas, mirando el auto de costado, de frente, de atras y de arriba, y se proyecta.

Medidas en metros y en los ejes de Unity: x = derecha, y = arriba, z = adelante.
"""
import math, os
import numpy as np
from scipy import ndimage as nd
from scipy.interpolate import PchipInterpolator
from PIL import Image, ImageDraw, ImageFilter, ImageFont

RNG = np.random.default_rng(92)
FUENTE = next(p for p in ("/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc", "/usr/share/fonts/truetype/noto/NotoSansCJK-Bold.ttc",
                          "C:/Windows/Fonts/msgothic.ttc", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf") if os.path.exists(p))


def curva(puntos):
    p = sorted(puntos); return PchipInterpolator([a for a, _ in p], [b for _, b in p], extrapolate=True)


def ruido(n, m, escala, seed, oct=4):
    r = np.random.default_rng(seed); out = np.zeros((n, m)); amp = 1; tot = 0
    for o in range(oct):
        k = max(2, int(escala * 2 ** o)); g = r.random((k + 3, max(2, int(k * m / n)) + 3)); z = nd.zoom(g, (n / (g.shape[0] - 3), m / (g.shape[1] - 3)), order=1)[:n, :m]
        out += amp * z[:n, :m]; tot += amp; amp *= 0.5
    return out / tot


# ------------------------------------------------------------------ malla

class Malla:
    """Triangulos sueltos con posicion, uv y grupo. Las normales las calcula Blender (suaviza los angulos chicos)."""
    def __init__(self): self.v, self.f, self.uv, self.mat = [], [], [], []
    def cara(self, pts, uvs, afuera=None, mat=0):
        p = [np.asarray(q, float) for q in pts]
        if afuera is not None:
            n = np.cross(p[1] - p[0], p[2] - p[0]) if len(p) == 3 else np.cross(p[2] - p[0], p[3] - p[1])
            c = sum(p) / len(p)
            if np.dot(n, c - np.asarray(afuera, float)) > 0: pts, uvs = pts[::-1], uvs[::-1]        # en Unity el frente es horario
        i = len(self.v); self.v += [tuple(map(float, q)) for q in pts]; self.uv += [tuple(map(float, q)) for q in uvs]; self.f.append(tuple(range(i, i + len(pts)))); self.mat.append(mat)
    def caja(self, c, s, uv, bisel=0.0, mat=0, rot=None):
        """Caja con las puntas un poco biseladas. uv: (u0, v0, u1, v1) del parche liso que usa entera."""
        c, h = np.asarray(c, float), np.asarray(s, float) / 2; R = np.eye(3) if rot is None else rot
        for ax in range(3):
            for sg in (-1, 1):
                a, b = (ax + 1) % 3, (ax + 2) % 3; q = []
                for sa, sb in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = np.zeros(3); p[ax] = sg * h[ax]; p[a] = sa * (h[a] - bisel); p[b] = sb * (h[b] - bisel); q.append(c + R @ p)
                u0, v0, u1, v1 = uv; self.cara(q, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], c, mat)
        if bisel > 0:
            for ax in range(3):                                                           # los filos
                a, b = (ax + 1) % 3, (ax + 2) % 3
                for sa in (-1, 1):
                    for sb in (-1, 1):
                        def P(t, qa, qb): p = np.zeros(3); p[ax] = t * (h[ax] - bisel); p[a] = qa; p[b] = qb; return c + R @ p
                        q = [P(-1, sa * h[a], sb * (h[b] - bisel)), P(1, sa * h[a], sb * (h[b] - bisel)), P(1, sa * (h[a] - bisel), sb * h[b]), P(-1, sa * (h[a] - bisel), sb * h[b])]
                        u0, v0, u1, v1 = uv; self.cara(q, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], c, mat)
            for sx in (-1, 1):                                                            # las ocho puntas
                for sy in (-1, 1):
                    for sz in (-1, 1): h_ = h - bisel; u0, v0, u1, v1 = uv; self.cara([c + R @ np.array([sx * h[0], sy * h_[1], sz * h_[2]]), c + R @ np.array([sx * h_[0], sy * h[1], sz * h_[2]]), c + R @ np.array([sx * h_[0], sy * h_[1], sz * h[2]])], [(u0, v0), (u1, v0), (u1, v1)], c, mat)
    def tubo(self, pts, r, uv, lados=6, tapas=True, mat=0):
        """Un cano que pasa por 'pts'. r: un radio o uno por punto."""
        pts = [np.asarray(p, float) for p in pts]; rs = r if hasattr(r, "__len__") else [r] * len(pts); an = []; u0, v0, u1, v1 = uv
        t0 = pts[1] - pts[0]; ref = np.array([0, 1, 0.0]) if abs(t0[1]) < 0.9 * np.linalg.norm(t0) else np.array([1, 0, 0.0]); nrm = np.cross(t0, ref); nrm /= np.linalg.norm(nrm)
        for i, p in enumerate(pts):
            t = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; t /= np.linalg.norm(t); nrm = nrm - t * np.dot(nrm, t); nrm /= np.linalg.norm(nrm); bi = np.cross(t, nrm)
            an.append([p + rs[i] * (math.cos(a) * nrm + math.sin(a) * bi) for a in np.linspace(0, 2 * math.pi, lados, endpoint=False)])
        for i in range(len(pts) - 1):
            m = (pts[i] + pts[i + 1]) / 2
            for k in range(lados):
                a, b = k / lados, (k + 1) / lados; q = [an[i][k], an[i][(k + 1) % lados], an[i + 1][(k + 1) % lados], an[i + 1][k]]
                if rs[i] < 1e-6: q = [an[i][k], an[i + 1][(k + 1) % lados], an[i + 1][k]]
                if rs[i + 1] < 1e-6: q = [an[i][k], an[i][(k + 1) % lados], an[i + 1][k]]
                w = [(u0 + (u1 - u0) * a, v0), (u0 + (u1 - u0) * b, v0), (u0 + (u1 - u0) * b, v1), (u0 + (u1 - u0) * a, v1)][:len(q)]; self.cara(q, w, m, mat)
        if tapas:
            for e, s in ((0, 1), (len(pts) - 1, -1)):
                if rs[e] > 1e-6: self.cara(an[e], [((u0 + u1) / 2, (v0 + v1) / 2)] * lados, pts[e] + (pts[1] - pts[0] if e == 0 else pts[-2] - pts[-1]), mat)
    def disco(self, c, r, uvc, uvr, eje=0, sg=1, lados=20, mat=0):
        c = np.asarray(c, float); a, b = (1, 2); q, w = [], []
        for t in np.linspace(0, 2 * math.pi, lados, endpoint=False):
            p = c.copy(); p[a] += r * math.sin(t); p[b] += r * math.cos(t); q.append(p); w.append((uvc[0] + uvr * math.cos(t) * 1, uvc[1] + uvr * math.sin(t)))
        self.cara(q, w, c - np.array([sg, 0, 0.0]), mat)
    def une(self, otra, mat=None, mover=(0, 0, 0)):
        n = len(self.v); m = np.asarray(mover, float)
        self.v += [tuple(np.asarray(p) + m) for p in otra.v]; self.uv += otra.uv; self.f += [tuple(i + n for i in f) for f in otra.f]; self.mat += [x if mat is None else mat for x in otra.mat]
    def tris(self): return sum(len(f) - 2 for f in self.f)


# ------------------------------------------------------------------ lienzo: dibujar en metros

class Lienzo:
    """Color y mascara del mismo tamano. Mascara: R = brillo, G = pintura (color 1), B = pintura (color 2)."""
    def __init__(self, n=2048, ss=2):
        self.n, self.ss = n, ss; N = n * ss
        self.c = Image.new("RGB", (N, N), (30, 30, 32)); self.m = Image.new("RGB", (N, N), (25, 0, 0)); self.dc, self.dm = ImageDraw.Draw(self.c), ImageDraw.Draw(self.m); self.vistas = {}
    def vista(self, nombre, x, y, w, h, a0, b0, s, espejo=False):
        """Una vista ocupa el rectangulo (x, y, w, h) en pixeles; a0, b0: los metros de su esquina de abajo a la izquierda; s: pixeles por metro."""
        self.vistas[nombre] = (x, y, w, h, a0, b0, s)
    def px(self, v, a, b): x, y, w, h, a0, b0, s = self.vistas[v]; return ((x + (a - a0) * s) * self.ss, (y + h - (b - b0) * s) * self.ss)
    def uv(self, v, a, b):
        x, y = self.px(v, a, b); N = self.n * self.ss; return (x / N, 1 - y / N)
    def _pts(self, v, pts): return [self.px(v, a, b) for a, b in pts]
    def poli(self, v, pts, color=None, masc=None):
        q = self._pts(v, pts)
        if color is not None: self.dc.polygon(q, fill=tuple(color))
        if masc is not None: self.dm.polygon(q, fill=tuple(masc))
    def linea(self, v, pts, ancho, color=None, masc=None):
        q = self._pts(v, pts); w = max(1, int(round(ancho * self.vistas[v][6] * self.ss)))
        for d, c in ((self.dc, color), (self.dm, masc)):
            if c is None: continue
            d.line(q, fill=tuple(c), width=w, joint="curve")
            if w > 3:
                for x, y in (q[0], q[-1]): d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=tuple(c))
    def rect(self, v, a0, b0, a1, b1, r=0.0, color=None, masc=None):
        x0, y0 = self.px(v, min(a0, a1), max(b0, b1)); x1, y1 = self.px(v, max(a0, a1), min(b0, b1)); rr = r * self.vistas[v][6] * self.ss
        if color is not None: self.dc.rounded_rectangle((x0, y0, x1, y1), rr, fill=tuple(color))
        if masc is not None: self.dm.rounded_rectangle((x0, y0, x1, y1), rr, fill=tuple(masc))
    def circ(self, v, a, b, r, color=None, masc=None): self.rect(v, a - r, b - r, a + r, b + r, r, color, masc)
    def texto(self, v, a, b, alto, t, color, masc=None, ancho=None, espejo=False):
        """Texto centrado en (a, b), de 'alto' metros."""
        s = self.vistas[v][6] * self.ss; f = ImageFont.truetype(FUENTE, max(8, int(alto * s * 1.25))); x0, y0, x1, y1 = f.getbbox(t); im = Image.new("L", (x1 - x0 + 4, y1 - y0 + 4)); ImageDraw.Draw(im).text((2 - x0, 2 - y0), t, font=f, fill=255)
        W = int((ancho * s) if ancho else im.width * alto * s / im.height); im = im.resize((max(1, W), max(1, int(alto * s))), Image.LANCZOS)
        if espejo: im = im.transpose(Image.FLIP_LEFT_RIGHT)
        x, y = self.px(v, a, b); p = (int(x - im.width / 2), int(y - im.height / 2)); self.c.paste(tuple(color), p, im)
        if masc is not None: self.m.paste(tuple(masc), p, im)
    def suave(self, v, pts, color, masc=None, radio=0.01, fuerza=1.0):
        """Un poligono con el borde difuminado (sombras, reflejos)."""
        q = self._pts(v, pts); s = self.vistas[v][6] * self.ss; r = radio * s; xs = [a for a, _ in q]; ys = [b for _, b in q]; pad = int(r * 3) + 2
        x0, y0 = int(min(xs)) - pad, int(min(ys)) - pad; im = Image.new("L", (int(max(xs)) + pad - x0, int(max(ys)) + pad - y0)); ImageDraw.Draw(im).polygon([(a - x0, b - y0) for a, b in q], fill=int(255 * fuerza)); im = im.filter(ImageFilter.GaussianBlur(r))
        self.c.paste(tuple(color), (x0, y0), im)
        if masc is not None: self.m.paste(tuple(masc), (x0, y0), im)
    def listo(self):
        return self.c.resize((self.n, self.n), Image.LANCZOS), self.m.resize((self.n, self.n), Image.LANCZOS)


PINTURA, VIDRIO, GOMA, CROMO, NEGRO, LUZ = (150, 255, 0), (255, 0, 0), (35, 0, 0), (230, 0, 0), (60, 0, 0), (220, 0, 0)
PINTURA2 = (150, 0, 255)


def junta(L, v, pts, ancho=0.009):
    """La luz entre dos chapas: una linea oscura con un filo claro al lado."""
    L.linea(v, [(a + 0.004, b - 0.004) for a, b in pts], ancho, (214, 214, 214), None); L.linea(v, pts, ancho, (38, 38, 40), (30, 90, 0))


def patente(L, v, a, b, texto="津 33", numero="44-04", amarilla=False, w=0.33, h=0.165):
    fondo, letra = ((226, 190, 40), (30, 30, 28)) if amarilla else ((226, 226, 218), (34, 74, 52))
    L.rect(v, a - w / 2 - 0.008, b - h / 2 - 0.008, a + w / 2 + 0.008, b + h / 2 + 0.008, 0.012, (40, 40, 42), NEGRO); L.rect(v, a - w / 2, b - h / 2, a + w / 2, b + h / 2, 0.01, fondo, (70, 0, 0))
    L.texto(v, a, b + h * 0.29, h * 0.24, texto, letra); L.texto(v, a, b - h * 0.13, h * 0.46, numero, letra, ancho=w * 0.84)


def ensucia(im, masc, seed, suelo=None, fuerza=1.0):
    """Tierra, polvo y rayitas. suelo: lista de (y0, y1) en pixeles: las franjas que estan cerca del piso."""
    a = np.asarray(im).astype(float); m = np.asarray(masc).astype(float) / 255; n = a.shape[0]; pint = np.clip(m[..., 1] + m[..., 2], 0, 1)
    g = ruido(n, n, 5, seed, 6); f = ruido(n, n, 60, seed + 1, 4); a *= (1 - 0.16 * fuerza * np.clip((g - 0.42) * 3, 0, 1) * (0.35 + 0.65 * pint))[..., None]; a *= (0.95 + 0.10 * f)[..., None]
    if suelo:
        for y0, y1 in suelo:                                                                                             # barro que sube desde abajo
            yy = np.clip((np.arange(n) - y0) / (y1 - y0), 0, 1)[:, None]; on = ((np.arange(n) >= y0 - 200) & (np.arange(n) <= y1))[:, None]; k = np.clip(yy * 1.5 - 0.95 + (f - 0.5) * 0.9 + (g - 0.5) * 0.9, 0, 1) * 0.55 * fuerza * on
            a = a * (1 - k[..., None]) + np.array([104, 90, 74.0]) * k[..., None]; m[..., 0] *= 1 - 0.8 * k
    r = np.random.default_rng(seed + 2); ray = Image.new("L", (n, n)); d = ImageDraw.Draw(ray)
    for _ in range(int(140 * fuerza)):
        x, y, L_, t = r.random() * n, r.random() * n, r.random() * 60 + 8, r.random() * 0.5 - 0.25; d.line((x, y, x + L_, y + L_ * t), fill=int(60 + 120 * r.random()), width=1)
    ray = np.asarray(ray).astype(float)[..., None] / 255 * pint[..., None] * 0.35; a = a * (1 - ray) + 236 * ray
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), Image.fromarray(np.clip(m * 255, 0, 255).astype(np.uint8))
