# Paso 73: los sonidos del colectivo que pasa y no frena (hechos con numpy, sin grabaciones).
# - Colectivo_Nieve: loop de 4 s (Colectivo_Motor ya existe: es el de la feria del capitulo 1). Diesel grave (las explosiones del motor a ~12 por segundo, con
#   armonicos), el silbido del turbo y las ruedas en la nieve con barro (ruido filtrado, "chsss").
#   PassingBus.cs le sube y baja el tono con la velocidad; Unity le pone el efecto Doppler.
# - Colectivo_Freno: el "pfffs" del freno de aire cuando afloja frente a la parada (y no para).
# Uso: python sonidos_colectivo.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(73)


def lowpass(x, k):
    c = np.cumsum(np.concatenate(([0.0], x)))
    y = (c[k:] - c[:-k]) / k
    return np.concatenate((y, y[: len(x) - len(y)]))


def loopify(x, fade=0.3):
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


# ---- motor
T = 4.3; t = np.arange(int(SR * T)) / SR
f0 = 12.0                                                            # explosiones por segundo
phase = 2 * np.pi * f0 * t
pulses = np.maximum(0, np.sin(phase)) ** 6                           # golpes cortos del diesel
rumble = sum(a * np.sin(k * phase + rng.uniform(0, 6)) for k, a in [(3, 0.6), (4, 0.4), (6, 0.3), (8, 0.15)])
body = lowpass(rng.normal(0, 1, len(t)), 30) * pulses * 3.0          # el "tac" de cada explosion
turbo = np.sin(2 * np.pi * 1450 * t + 3 * np.sin(2 * np.pi * 0.7 * t)) * 0.03
slush = lowpass(rng.normal(0, 1, len(t)), 4) - lowpass(rng.normal(0, 1, len(t)), 40)
slush *= 0.7 + 0.3 * lowpass(rng.normal(0, 1, len(t)), 2000) * 8    # la nieve no suena pareja
x = 0.45 * rumble * (0.7 + 0.3 * pulses) + 0.5 * body + turbo + 0.35 * slush
save(loopify(x), "Colectivo_Nieve")

# ---- freno de aire
T = 1.6; t = np.arange(int(SR * T)) / SR
hiss = rng.normal(0, 1, len(t)) - lowpass(rng.normal(0, 1, len(t)), 6)
env = np.minimum(1, t / 0.04) * np.exp(-t * 2.2)
squeal = np.sin(2 * np.pi * (2100 - 300 * t) * t) * np.exp(-t * 5) * 0.08
save(hiss * env + squeal, "Colectivo_Freno")
