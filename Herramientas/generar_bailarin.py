"""
Paso 51: genera la vestimenta de la bailarina del escenario.

    python generar_bailarin.py <Gente_YukataRoja.png> <Gente_Bailarin.png>

Toma Gente_YukataRoja.png (128 px, la UV del cuerpo Yukata), la agranda a 256 px (pixeles
duplicados) y repinta lo que era tela roja con lunares:
  1. tela negra azulada con una trama fina y un poco de ruido;
  2. huellas de gato color crema (almohadilla y cuatro deditos) en una grilla escalonada (cell);
  3. un ribete rojo de 2 pixeles donde termina la tela (cuello, mangas, ruedo);
  4. el obi (lo que era amarillo): rojo con hilos dorados.
La piel, el pelo y la cara quedan igual. Necesita numpy y Pillow.
"""
import sys, numpy as np
from PIL import Image
src, out = sys.argv[1], sys.argv[2]
base = Image.open(src).convert("RGB")
a = np.asarray(base).astype(np.int32)
r,g,b = a[...,0],a[...,1],a[...,2]
red = (r>110)&(g<75)&(b<85)
yel = (r>170)&(g>130)&(b<90)
light = (r>190)&(g>140)&(b>140)&~yel
nb = sum(np.roll(np.roll(red,dy,0),dx,1) for dy in (-1,0,1) for dx in (-1,0,1))
cloth = red | (light & (nb>=3))
def grow(m,k):
  o=m.copy()
  for dy in range(-k,k+1):
    for dx in range(-k,k+1): o|=np.roll(np.roll(m,dy,0),dx,1)
  return o
def shrink(m,k): return ~grow(~m,k)
closed = shrink(grow(cloth,2),2)
# los puntos claros que quedaron encerrados por la tela (no la piel): si estan cerca de rojo
cloth = cloth | (closed & ~yel & ((light) | red | (nb>=2)))
S = 2
big = np.asarray(base.resize((128*S,128*S), Image.NEAREST)).astype(np.float32)
cl = np.kron(cloth, np.ones((S,S),bool)); ob = np.kron(yel, np.ones((S,S),bool))
H = W = 128*S
rng = np.random.default_rng(51)
yy, xx = np.mgrid[0:H,0:W]
def hexc(h): return np.array([int(h[i:i+2],16) for i in (1,3,5)],np.float32)
# 1. tela: negro azulado con trama (lineas finas) y ruido
tela = hexc("#1B1822")[None,None,:] * (0.92 + 0.10*rng.random((H,W,1)))
tela *= (1.0 + 0.06*((yy % 3)==0)[...,None] - 0.04*((xx % 4)==0)[...,None])
# 2. huellas de gato color crema, en grilla escalonada
paw = np.zeros((H,W),bool)
cell = 22
for gy in range(-1, H//cell+2):
  for gx in range(-1, W//cell+2):
    cx = gx*cell + (cell//2 if gy%2 else 0) + rng.integers(-2,3)
    cy = gy*cell + rng.integers(-2,3)
    paw |= ((xx-cx)**2/9.0 + (yy-(cy+2))**2/6.0) <= 1.0          # almohadilla
    for dx,dy in ((-4,-3),(-1.5,-5),(1.5,-5),(4,-3)):               # deditos
      paw |= ((xx-(cx+dx))**2 + (yy-(cy+dy))**2) <= 2.2
crema = hexc("#E6DCC4")
tela = np.where(paw[...,None], crema*(0.93+0.07*rng.random((H,W,1))), tela)
# 3. ribete rojo donde termina la tela (cuello, mangas, ruedo)
inner = cl.copy()
for dy,dx in ((1,0),(-1,0),(0,1),(0,-1),(2,0),(-2,0),(0,2),(0,-2)):
  inner &= np.roll(np.roll(cl,dy,0),dx,1)
borde = cl & ~inner
rojo = hexc("#B0281E")
tela = np.where(borde[...,None], rojo*(0.9+0.1*rng.random((H,W,1))), tela)
out_px = np.where(cl[...,None], tela, big)
# 4. obi: rojo con dos hilos dorados y una franja oscura al medio
obi = rojo[None,None,:]*(0.9+0.1*rng.random((H,W,1)))
oby = np.where(ob.any(1))[0]
hilo = ((yy % 8)==1)|((yy % 8)==6)
obi = np.where(hilo[...,None], hexc("#D8A838"), obi)
out_px = np.where(ob[...,None], obi, out_px)
Image.fromarray(np.clip(out_px,0,255).astype(np.uint8)).save(out)
