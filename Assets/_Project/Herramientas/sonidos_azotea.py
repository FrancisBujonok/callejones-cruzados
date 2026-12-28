# Paso 80: los sonidos de la azotea.
# - Azotea_Ciudad: loop de 12 s. El zumbido grave de una ciudad grande de noche, autos lejos, una
#   moto que pasa, una bocina perdida y el viento en los cables.
# - Azotea_Viento: loop de 8 s de viento solo (sube mientras respiras en la silla).
# - Azotea_Respiro: cuando por fin paras: un acorde suave que crece y unas campanitas de viento.
# Uso: python sonidos_azotea.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(80)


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


def loop_fade(x):
    n = int(0.5 * SR)
    x[:n] = x[:n] * np.linspace(0, 1, n) + x[-n:] * np.linspace(1, 0, n)
    return x[:-n]


# ---- la ciudad
T = 12.5; t = np.arange(int(SR * T)) / SR
rumble = lowpass(rng.normal(0, 1, len(t)), 120) * 6
traffic = lowpass(rng.normal(0, 1, len(t)), 18) * (0.6 + 0.4 * np.sin(2 * np.pi * t / 6.2) ** 2)
moto = np.zeros(len(t))
st = int(3.0 * SR); n = int(4.0 * SR); tm = np.arange(n) / SR
f = 95 + 40 * np.sin(np.pi * tm / 4.0)                                  # se acerca y se va
moto[st:st + n] = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)) * np.sin(np.pi * tm / 4.0) ** 2 * 0.25
moto = lowpass(moto, 8)
horn = np.zeros(len(t))
st = int(8.4 * SR); n = int(0.5 * SR); tm = np.arange(n) / SR
horn[st:st + n] = (np.sin(2 * np.pi * 410 * tm) + np.sin(2 * np.pi * 520 * tm)) * np.minimum(1, tm / 0.02) * np.exp(-tm * 2) * 0.12
for d, g in [(0.2, 0.4), (0.45, 0.25)]:                                 # rebota entre los edificios
    k = int(d * SR); horn[k:] += horn[:-k] * g
wind = lowpass(rng.normal(0, 1, len(t)), 30) * (0.4 + 0.6 * np.abs(np.sin(2 * np.pi * t / 9.0)))
whistle = np.sin(2 * np.pi * (620 + 30 * np.sin(2 * np.pi * t / 3)) * t) * 0.012 * np.abs(np.sin(2 * np.pi * t / 9.0))
save(loop_fade(rumble + 0.8 * traffic + moto + horn + 0.5 * wind + whistle), "Azotea_Ciudad", 0.55)

# ---- viento solo
T = 8.5; t = np.arange(int(SR * T)) / SR
w = lowpass(rng.normal(0, 1, len(t)), 22) * (0.5 + 0.5 * np.sin(2 * np.pi * t / 8.0) ** 2)
w += lowpass(rng.normal(0, 1, len(t)), 6) * 0.15
save(loop_fade(w), "Azotea_Viento", 0.5)

# ---- el respiro: acorde (Re mayor 9) que crece y campanitas
T = 7.0; t = np.arange(int(SR * T)) / SR
env = np.clip(t / 2.5, 0, 1) * np.clip((T - t) / 2.5, 0, 1)
x = np.zeros(len(t))
for fr in (146.8, 220.0, 293.7, 370.0, 329.6):
    x += np.sin(2 * np.pi * fr * t + 0.3 * np.sin(2 * np.pi * 0.2 * t)) * 0.18
x *= env
for k in range(14):
    st = int(rng.uniform(1.0, 5.5) * SR); n = int(1.2 * SR); tm = np.arange(n) / SR
    fr = rng.choice([1174.7, 1480.0, 1760.0, 2217.5, 2349.3])
    x[st:st + n] += (np.sin(2 * np.pi * fr * tm) + 0.3 * np.sin(2 * np.pi * fr * 2.76 * tm)) * np.exp(-tm * 3.5) * 0.12
save(x, "Azotea_Respiro", 0.6)
