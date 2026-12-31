# Paso 89: los sonidos de la remera amarilla.
# - Pasito_1..4: un pie descalzo y mojado, corriendo. En dos de ellos suena, bajito, la chapita cosida a la
#   remera (como el cascabel de un gato): cuando la encontras en la secadora, ya la habias escuchado.
# - Chapita: la chapita sola, cuando la mirás.
# - Secadora_Fin: la secadora que termina (tres notas que bajan y el tambor que se frena).
# - Secadora_Abre: el pestillo y la puerta.
# Uso: python sonidos_remera.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(89)


def lowpass(x, k):
    c = np.cumsum(np.concatenate(([0.0], x))); y = (c[k:] - c[:-k]) / k
    return np.concatenate((y, y[: len(x) - len(y)]))


def reverb(x, taps):
    y = x.copy()
    for d, g in taps:
        k = int(d * SR); y[k:] += x[:-k] * g
    return y


def save(x, name, peak=0.8):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype(np.int16).tobytes())
    print(name, round(len(x) / SR, 2), "s")


def tink(t, start, f, g):                                     # laton chiquito: parciales que no son multiplos
    u = np.clip(t - start, 0, None); on = t >= start
    return on * g * sum(np.sin(2 * np.pi * f * r * u) * np.exp(-u * d) * a for r, d, a in ((1, 26, 1), (2.76, 38, 0.6), (5.4, 60, 0.3)))


for n in range(4):
    t = np.arange(int(0.3 * SR)) / SR
    f = 150 + 22 * n
    slap = np.sin(2 * np.pi * (f * t - 160 * t ** 2)) * np.exp(-t * 48) * 0.9 + lowpass(rng.normal(0, 1, len(t)), 3) * np.exp(-t * 70) * 1.4
    wet = lowpass(rng.normal(0, 1, len(t)), 2) * np.exp(-((t - 0.055) / 0.02) ** 2) * 0.35            # el agua que se despega
    x = slap + wet
    if n in (1, 3): x = x + tink(t, 0.03, 2350 + 180 * n, 0.12)
    save(reverb(x, ((0.03, 0.22), (0.07, 0.1))), "Pasito_%d" % (n + 1), 0.7)

t = np.arange(int(1.6 * SR)) / SR
x = tink(t, 0.02, 2530, 1) + tink(t, 0.21, 2890, 0.6) + tink(t, 0.34, 2530, 0.35) + tink(t, 0.62, 2710, 0.18)
save(reverb(x, ((0.05, 0.25), (0.11, 0.12))), "Chapita", 0.6)

t = np.arange(int(4.2 * SR)) / SR
x = np.zeros(len(t))
for k, (st, f) in enumerate(((0.0, 1318), (0.42, 1175), (0.84, 880))):
    u = np.clip(t - st, 0, None); x += (t >= st) * np.sin(2 * np.pi * f * u) * np.exp(-u * 5) * 0.7 + (t >= st) * np.sin(2 * np.pi * f * 3 * u) * np.exp(-u * 9) * 0.12
spin = np.clip(1 - t / 3.8, 0, 1); ph = 2 * np.pi * np.cumsum(2.2 * spin) / SR             # el tambor: cada vuelta, un golpe de tela
thump = (np.sin(ph) > 0.985) * 1.0
x += lowpass(np.convolve(thump * rng.normal(1, 0.3, len(t)), np.exp(-np.arange(900) / 180) * np.sin(2 * np.pi * 70 * np.arange(900) / SR), "same"), 4) * 0.05 + lowpass(rng.normal(0, 1, len(t)), 40) * spin ** 2 * 1.3
save(x, "Secadora_Fin", 0.7)

t = np.arange(int(0.9 * SR)) / SR
def hit(st, f, d, g): u = np.clip(t - st, 0, None); return (t >= st) * g * (np.sin(2 * np.pi * f * u) * np.exp(-u * d) + lowpass(rng.normal(0, 1, len(t)), 3) * np.exp(-u * d * 2.2))
x = hit(0.0, 520, 60, 0.9) + hit(0.06, 210, 34, 0.8) + lowpass(rng.normal(0, 1, len(t)), 12) * np.exp(-((t - 0.36) / 0.16) ** 2) * 0.5 + hit(0.6, 120, 26, 0.35)
save(reverb(x, ((0.04, 0.2),)), "Secadora_Abre", 0.75)
