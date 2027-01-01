"""
Estilo "foto": los happi y los yukata estaban dibujados a 512 px sin suavizar y de cerca se les veian los escalones.
Uso: python foto_ropa.py <carpeta con los *_happi_*.png y *_yukata_*.png> <salida: Textures/Foto/Gente>
Agranda a 1024, redondea los bordes y le suma trama de tela.
"""
import sys, os, glob
import numpy as np
from scipy import ndimage as nd
from PIL import Image

for f in glob.glob(os.path.join(sys.argv[1], "*.png")):
    a = np.asarray(Image.open(f).convert("RGB").resize((2048, 2048), Image.BICUBIC)).astype(float)
    b = np.stack([nd.gaussian_filter(nd.median_filter(a[..., c], 9), 3.0) for c in range(3)], -1)
    b = b + (b - np.stack([nd.gaussian_filter(b[..., c], 6) for c in range(3)], -1)) * 1.5            # afila de nuevo el borde ya redondeado
    fino = a.mean(-1) - nd.gaussian_filter(a.mean(-1), 8); lejos = np.abs(nd.gaussian_filter(fino, 4)) < 10     # el grano de la tela, lejos de los bordes
    yy, xx = np.mgrid[0:2048, 0:2048]; trama = 1 + 0.035 * np.sin(xx * 1.05) * np.sin(yy * 1.05)
    o = np.clip((b + (fino * lejos * 0.5)[..., None]) * trama[..., None], 0, 255).astype("u1")
    Image.fromarray(o).resize((1024, 1024), Image.LANCZOS).save(os.path.join(sys.argv[2], os.path.splitext(os.path.basename(f))[0] + ".jpg"), quality=92); print(os.path.basename(f))
