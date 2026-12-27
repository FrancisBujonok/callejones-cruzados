# Paso 77: los sonidos de la terminal.
# - Terminal_Ambiente: loop de 8 s. El zumbido de los tubos (50 Hz y armonicos), el aire de un
#   lugar grande y vacio, y muy lejos una autopista que no se ve.
# - Terminal_Aviso: el "ding-dong" del altoparlante (dos notas que bajan) sin ninguna voz despues.
# Uso: python sonidos_terminal.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(77)


def lowpass(x, k):
    c = np.cumsum(np.concatenate(([0.0], x)))
    y = (c[k:] - c[:-k]) / k
    return np.concatenate((y, y[: len(x) - len(y)]))


def save(x, name, peak=0.8):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((x * 32767).astype(np.int16).tobytes())
    print(name, round(len(x) / SR, 2), "s")


# ---- ambiente (loop: el largo es multiplo exacto de 50 Hz para que el zumbido empalme)
T = 8.0; t = np.arange(int(SR * T)) / SR
hum = sum(a * np.sin(2 * np.pi * f * t) for f, a in [(50, 0.5), (100, 0.35), (150, 0.12), (200, 0.08)])
buzz = np.sign(np.sin(2 * np.pi * 100 * t)) * 0.03                  # el chicharreo del balasto
air = lowpass(rng.normal(0, 1, len(t)), 60) * 2.0                   # aire de lugar grande
far = lowpass(rng.normal(0, 1, len(t)), 200) * 6.0                  # la autopista lejos
far *= 0.6 + 0.4 * np.sin(2 * np.pi * t / T) ** 2                   # va y viene (empalma)
x = 0.35 * hum + buzz + 0.5 * air + 0.6 * far
n = int(0.5 * SR)                                                   # cruce suave entre punta y punta
x[:n] = x[:n] * np.linspace(0, 1, n) + x[-n:] * np.linspace(1, 0, n)
save(x[:-n], "Terminal_Ambiente", 0.6)

# ---- el aviso: dos notas de campanita electronica, con eco de hall
T = 3.2; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for at, f in [(0.0, 659.3), (0.55, 523.3)]:                          # mi - do
    i = int(at * SR); tt = t[: len(t) - i]
    tone = np.sin(2 * np.pi * f * tt) + 0.3 * np.sin(2 * np.pi * 2 * f * tt) + 0.1 * np.sin(2 * np.pi * 3 * f * tt)
    x[i:] += tone * np.exp(-tt * 2.2) * np.minimum(1, tt / 0.01)
for d, g in [(0.09, 0.35), (0.21, 0.25), (0.37, 0.15), (0.6, 0.08)]:  # el hall
    k = int(d * SR); x[k:] += x[:-k] * g
save(x, "Terminal_Aviso", 0.7)
