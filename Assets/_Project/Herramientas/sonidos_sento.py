# Paso 82: los sonidos del sentō. Todo con el eco largo de los azulejos.
# - Sento_Ambiente: loop de 10 s. Gotas que caen, el agua que entra a la pileta, el zumbido de los tubos.
# - Sento_Canilla: loop de 4 s. Una canilla abierta que llena un balde.
# - Sento_Balde: el "kaaan" de un balde de plastico contra el piso de azulejo (el sonido de los sentō).
# - Sento_Agua: alguien que se mueve en el agua de la pileta grande.
# - Locker_Gotea (Paso 88): gotas que caen en un charco adentro del vestuario. Loop de 4 s.
# - Locker_Golpe (Paso 88): la puerta de chapa del locker que se cierra sola.
# Uso: python sonidos_sento.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(82)


def lowpass(x, k):
    c = np.cumsum(np.concatenate(([0.0], x)))
    y = (c[k:] - c[:-k]) / k
    return np.concatenate((y, y[: len(x) - len(y)]))


def reverb(x, taps=((0.07, 0.5), (0.13, 0.4), (0.21, 0.3), (0.34, 0.22), (0.5, 0.15), (0.75, 0.1))):
    y = x.copy()
    for d, g in taps:
        k = int(d * SR)
        y[k:] += x[:-k] * g
    return y


def save(x, name, peak=0.8):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((x * 32767).astype(np.int16).tobytes())
    print(name, round(len(x) / SR, 2), "s")


def loop_fade(x):
    n = int(0.5 * SR)
    x[:n] = x[:n] * np.linspace(0, 1, n) + x[-n:] * np.linspace(1, 0, n)
    return x[:-n]


def drop(n_s=0.12):
    n = int(n_s * SR); t = np.arange(n) / SR
    f = rng.uniform(900, 1800)
    return np.sin(2 * np.pi * f * t * (1 + t * 12)) * np.exp(-t * 40)


# ---- ambiente
T = 10.5; t = np.arange(int(SR * T)) / SR
flow = lowpass(rng.normal(0, 1, len(t)), 4) * 0.35 + lowpass(rng.normal(0, 1, len(t)), 30) * 0.6
hum = np.sin(2 * np.pi * 120 * t) * 0.03
drops = np.zeros(len(t))
for k in range(16):
    st = int(rng.uniform(0, T - 0.2) * SR); d = drop()
    drops[st:st + len(d)] += d * rng.uniform(0.3, 1)
save(loop_fade(reverb(flow * 0.5 + hum + drops * 0.6)), "Sento_Ambiente", 0.5)

# ---- canilla
T = 4.5; t = np.arange(int(SR * T)) / SR
x = rng.normal(0, 1, len(t)); x = x - lowpass(x, 3)
x = lowpass(x, 2) * (0.8 + 0.2 * np.sin(2 * np.pi * 7 * t)) + lowpass(rng.normal(0, 1, len(t)), 12) * 0.6
save(loop_fade(reverb(x)), "Sento_Canilla", 0.5)

# ---- el balde
T = 2.4; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for f, dec in ((420, 9), (610, 11), (1150, 14), (1890, 18)):
    x += np.sin(2 * np.pi * f * t) * np.exp(-t * dec)
x += rng.normal(0, 1, len(t)) * np.exp(-t * 60) * 0.6
save(reverb(x * 0.6), "Sento_Balde", 0.8)

# ---- agua que se mueve
T = 3.0; t = np.arange(int(SR * T)) / SR
x = lowpass(rng.normal(0, 1, len(t)), 25) * np.sin(np.pi * t / T) ** 2 * 2
for k in range(20):
    st = int(rng.uniform(0.2, 2.6) * SR); d = drop(0.05)
    x[st:st + len(d)] += d * 0.4
save(reverb(x), "Sento_Agua", 0.7)

# ---- Paso 88: el locker que gotea y el portazo
T = 4.0; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for st_s, f in ((0.1, 820), (0.95, 700), (1.7, 910), (2.15, 760), (3.05, 850)):
    st = int(st_s * SR); n_ = int(0.16 * SR); tk = np.arange(n_) / SR
    x[st:st + n_] += np.sin(2 * np.pi * (f * tk + 900 * tk ** 2)) * np.exp(-tk * 34) + 0.12 * rng.normal(0, 1, n_) * np.exp(-tk * 90)
save(reverb(x, ((0.05, 0.3), (0.11, 0.18), (0.19, 0.1))), "Locker_Gotea", 0.6)
T = 1.6; t = np.arange(int(SR * T)) / SR
x = lowpass(rng.normal(0, 1, len(t)), 4) * np.exp(-t * 28) * 1.6 + np.sin(2 * np.pi * 96 * t) * np.exp(-t * 14)
x += sum(np.sin(2 * np.pi * f * t) * np.exp(-t * d) * g for f, d, g in ((412, 9, 0.35), (655, 12, 0.25), (1130, 16, 0.18), (1870, 22, 0.1)))
save(reverb(x), "Locker_Golpe", 0.85)
