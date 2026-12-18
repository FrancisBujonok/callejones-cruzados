# Paso 58: el sonido del edificio (capitulo 3). Nada de gente: tubos fluorescentes, un aire
# acondicionado y la ciudad lejos. Todo en loop sin cortes (empieza y termina igual).
# Uso: python sonidos_edificio.py <carpeta Audio>
import numpy as np, wave, sys
from scipy.signal import butter, lfilter
SR = 22050
OUT = sys.argv[1]
rng = np.random.default_rng(58)

def lp(x, f): b, a = butter(2, f / (SR / 2)); return lfilter(b, a, x)
def bp(x, lo, hi): b, a = butter(2, [lo / (SR / 2), hi / (SR / 2)], 'band'); return lfilter(b, a, x)

def loop_save(name, x, peak, fade=0.25):
    """Cruza el final con el principio para que el loop no tenga salto."""
    n = int(fade * SR)
    x = x.copy()
    ramp = np.linspace(0, 1, n)
    x[:n] = x[:n] * ramp + x[-n:] * (1 - ramp)
    x = x[:-n]
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(OUT + '/' + name, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print(name, round(len(x) / SR, 2), 's')

# 1) Tubo fluorescente: zumbido de 50 Hz y sus armonicos (la red de aca), un siseo fino
#    del balasto y, cada tanto, un "tic" de la luz que titila.
dur = 6.25
t = np.arange(int(dur * SR)) / SR
hum = (0.55 * np.sin(2 * np.pi * 100 * t) + 0.3 * np.sin(2 * np.pi * 50 * t)
       + 0.2 * np.sin(2 * np.pi * 150 * t) + 0.12 * np.sin(2 * np.pi * 200 * t + 0.4)
       + 0.06 * np.sign(np.sin(2 * np.pi * 100 * t)))      # un poco de "aspereza"
hum *= 1 + 0.08 * np.sin(2 * np.pi * 0.37 * t)            # respira, apenas
hiss = bp(rng.standard_normal(len(t)), 5500, 9000) * 0.05
ticks = np.zeros_like(t)
for at in (1.3, 1.36, 4.7):                                # titileos
    i = int(at * SR); k = np.arange(int(0.012 * SR))
    ticks[i:i + len(k)] += bp(rng.standard_normal(len(k)), 1500, 6000) * np.exp(-k / (0.003 * SR)) * 0.9
loop_save('Edificio_Fluorescente.wav', lp(hum, 2500) + hiss + ticks, 0.6)

# 2) Aire acondicionado de patio: un motor grave que late despacio y un viento de rejilla.
dur = 8.25
t = np.arange(int(dur * SR)) / SR
motor = np.sin(2 * np.pi * 47 * t) * 0.6 + np.sin(2 * np.pi * 94 * t) * 0.25 + np.sin(2 * np.pi * 141 * t) * 0.1
motor *= 1 + 0.15 * np.sin(2 * np.pi * 0.5 * t)
air = lp(rng.standard_normal(len(t)), 700) * 0.6
rattle = bp(rng.standard_normal(len(t)), 300, 1200) * (0.5 + 0.5 * np.sin(2 * np.pi * 23.5 * t)) * 0.08
loop_save('Edificio_Aire.wav', motor + air + rattle, 0.5)

# 3) La ciudad lejos: un rumor grave sin nada reconocible (sin voces, sin bocinas).
dur = 12.25
t = np.arange(int(dur * SR)) / SR
city = lp(rng.standard_normal(len(t)), 220) * 1.4 + lp(rng.standard_normal(len(t)), 900) * 0.15
city *= 1 + 0.25 * np.sin(2 * np.pi * 0.08 * t + 1.0)
loop_save('Edificio_Ciudad.wav', city, 0.45)
