# Paso 69: sonidos de la lavanderia (hechos con numpy, sin grabaciones).
# - Lavanderia_Lavarropas: el motor (zumbido grave), el agua que golpea adentro del tambor cada
#   vuelta y un tic-tic del panel. Loop de 8 s. Washer.cs le cambia el tono segun la velocidad.
# - Lavanderia_Secadora: ventilador (ruido filtrado) y la ropa que cae dentro del tambor, "pum"
#   blando cada 1.3 s, a veces un boton de metal que pega ("tic"). Loop de 7.8 s.
# - Lavanderia_Nieve: el silencio de afuera cuando nieva: viento muy bajo y lejano.
# Uso: python sonidos_lavanderia.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(69)


def lowpass(x, k):
    """Filtro de promedio movil (k muestras), barato."""
    c = np.cumsum(np.concatenate(([0.0], x)))
    y = (c[k:] - c[:-k]) / k
    return np.concatenate((y, y[: len(x) - len(y)]))


def loopify(x, fade=0.25):
    """Cruza el final con el principio para que el loop no haga click."""
    n = int(SR * fade)
    w = np.linspace(0, 1, n)
    x[:n] = x[:n] * w + x[-n:] * (1 - w)
    return x[:-n]


def save(x, name):
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.8
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((x * 32767).astype(np.int16).tobytes())
    print(name, round(len(x) / SR, 2), "s")


# ---- lavarropas
T = 8.25; t = np.arange(int(SR * T)) / SR
hum = 0.5 * np.sin(2 * np.pi * 50 * t) + 0.25 * np.sin(2 * np.pi * 100 * t) + 0.12 * np.sin(2 * np.pi * 150 * t + 1)
hum *= 0.6 + 0.4 * np.sin(2 * np.pi * 0.9 * t)                      # el motor "respira" con cada vuelta
water = lowpass(rng.normal(0, 1, len(t)), 12)
slosh = np.zeros(len(t))
for k in np.arange(0.2, T, 1.1):                                     # el agua que cae cada vuelta
    i = int(k * SR); n = int(0.5 * SR)
    env = np.exp(-np.linspace(0, 6, n)) * np.sin(np.linspace(0, np.pi, n)) ** 0.5
    slosh[i:i + n] += env[: len(slosh[i:i + n])] * rng.uniform(0.6, 1.0)
x = 0.35 * hum + 0.9 * water * slosh + 0.08 * lowpass(rng.normal(0, 1, len(t)), 3)
for k in np.arange(0.5, T, 2.0):                                     # tic del panel
    i = int(k * SR); x[i:i + 60] += np.hanning(60) * 0.4
save(loopify(x), "Lavanderia_Lavarropas")

# ---- secadora
T = 8.05; t = np.arange(int(SR * T)) / SR
fan = lowpass(rng.normal(0, 1, len(t)), 6) * 0.35 + 0.15 * np.sin(2 * np.pi * 60 * t)
thud = np.zeros(len(t))
for k in np.arange(0.3, T, 1.3):
    i = int(k * SR); n = int(0.25 * SR)
    f = np.linspace(0, 1, n)
    env = np.exp(-f * 9) * np.sin(2 * np.pi * 70 * f * 0.25)
    thud[i:i + n] += env[: len(thud[i:i + n])] * rng.uniform(0.7, 1.0)
    if rng.random() < 0.4:                                           # un boton que pega en el tambor
        j = i + int(0.05 * SR); thud[j:j + 40] += np.hanning(40) * np.sin(np.arange(40) * 1.9) * 0.6
x = fan + 1.3 * lowpass(thud, 4)
save(loopify(x), "Lavanderia_Secadora")

# ---- nieve: viento lejano, casi nada
T = 12.25; t = np.arange(int(SR * T)) / SR
w = lowpass(rng.normal(0, 1, len(t)), 60) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.08 * t) ** 2)
save(loopify(w), "Lavanderia_Nieve")
