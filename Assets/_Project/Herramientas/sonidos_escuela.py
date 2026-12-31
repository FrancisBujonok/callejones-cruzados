# Paso 78: los sonidos de la pileta de la escuela.
# - Piscina_Ambiente: loop de 10 s. Viento que va y viene, el agua que golpea despacio contra el
#   borde, y de vez en cuando el alambre/portón que tintinea.
# - Piscina_Silbato: el silbato del profesor de gimnasia, una vez, lejos.
# - Piscina_Chapuzon: algo grande que cae al agua (y las olas que vuelven).
# - Escuela_Timbre: el timbre de las escuelas japonesas (la melodia de Westminster, de dominio
#   publico), en una campana electronica vieja.
# - Llave_Agarrar: el ruidito del llavero.
# - Pelota_Pique (Paso 85): una pelota de goma que pica tres veces y rueda.
# Uso: python sonidos_escuela.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(78)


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


# ---- ambiente
T = 10.5; t = np.arange(int(SR * T)) / SR
wind = lowpass(rng.normal(0, 1, len(t)), 25) - lowpass(rng.normal(0, 1, len(t)), 300)
wind *= 0.5 + 0.5 * np.sin(2 * np.pi * t / 10.0) ** 2 + 0.2 * np.sin(2 * np.pi * t / 3.3)
lap = np.zeros(len(t))
for k in range(9):                                                  # el agua contra el borde
    i = int(rng.uniform(0, T - 1) * SR); n = int(0.5 * SR)
    lap[i:i + n] += lowpass(rng.normal(0, 1, n), 40) * np.sin(np.linspace(0, np.pi, n)) * rng.uniform(0.5, 1)
chain = np.zeros(len(t))
for k in range(3):                                                  # el porton que tintinea
    i = int(rng.uniform(0, T - 1) * SR); n = int(0.25 * SR); tt = np.arange(n) / SR
    chain[i:i + n] += sum(np.sin(2 * np.pi * f * tt) for f in (2300, 3100, 4200)) * np.exp(-tt * 18) * 0.15
x = 0.6 * wind + 1.4 * lap + chain
n = int(0.5 * SR)
x[:n] = x[:n] * np.linspace(0, 1, n) + x[-n:] * np.linspace(1, 0, n)
save(x[:-n], "Piscina_Ambiente", 0.55)

# ---- silbato (lejos: con eco de pared)
T = 2.2; t = np.arange(int(SR * T)) / SR
env = np.clip(t / 0.03, 0, 1) * np.clip((0.9 - t) / 0.08, 0, 1)
trill = 1 + 0.08 * np.sign(np.sin(2 * np.pi * 28 * t))               # la bolita del silbato
x = np.sin(2 * np.pi * 2800 * np.cumsum(trill) / SR) * env + rng.normal(0, 0.15, len(t)) * env
x = lowpass(x, 3)
for d, g in [(0.12, 0.4), (0.27, 0.25), (0.5, 0.12)]:
    k = int(d * SR); x[k:] += x[:-k] * g
save(x, "Piscina_Silbato", 0.6)

# ---- chapuzon
T = 3.5; t = np.arange(int(SR * T)) / SR
hit = rng.normal(0, 1, len(t)) * np.exp(-t * 6)
body = lowpass(rng.normal(0, 1, len(t)), 12) * np.exp(-t * 2.5) * 3
bubbles = np.zeros(len(t))
for k in range(40):
    i = int(rng.uniform(0.1, 2.5) * SR); n = int(0.03 * SR); tt = np.arange(n) / SR
    f = rng.uniform(400, 1200)
    bubbles[i:i + n] += np.sin(2 * np.pi * f * tt * (1 + tt * 8)) * np.exp(-tt * 80) * 0.3
waves = lowpass(rng.normal(0, 1, len(t)), 60) * np.clip((t - 0.6) / 0.5, 0, 1) * np.exp(-t * 0.8) * 2
save(0.6 * hit + body + bubbles + waves, "Piscina_Chapuzon", 0.8)

# ---- timbre de escuela (Westminster: cuatro frases de cuatro notas)
notes = {"mi": 329.6, "do": 261.6, "re": 293.7, "sol": 196.0}
melody = ["mi", "do", "re", "sol", "sol", "re", "mi", "do", "mi", "re", "do", "sol", "sol", "re", "mi", "do"]
step = 0.62
T = step * len(melody) + 2.5; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for i, nname in enumerate(melody):
    f = notes[nname] * 2
    s = int(i * step * SR); tt = t[: len(t) - s]
    tone = np.sin(2 * np.pi * f * tt) + 0.4 * np.sin(2 * np.pi * 2.01 * f * tt) + 0.15 * np.sin(2 * np.pi * 3 * f * tt)
    x[s:] += tone * np.exp(-tt * 1.6) * np.minimum(1, tt / 0.005) * (0.9 if i % 4 else 1.0)
x = np.round(x * 24) / 24                                           # parlante viejo, pocos bits
for d, g in [(0.15, 0.35), (0.33, 0.2), (0.6, 0.1)]:
    k = int(d * SR); x[k:] += x[:-k] * g
save(x, "Escuela_Timbre", 0.6)

# ---- llavero
T = 0.7; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for k in range(6):
    i = int(rng.uniform(0, 0.35) * SR); n = int(0.18 * SR); tt = np.arange(n) / SR
    x[i:i + n] += sum(np.sin(2 * np.pi * f * tt) for f in rng.uniform(3000, 7000, 3)) * np.exp(-tt * 30)
save(x, "Llave_Agarrar", 0.6)

# ---- Paso 85: la pelota que pica y rueda
T = 2.4; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for st_s, vol in ((0.05, 1.0), (0.62, 0.65), (1.02, 0.4), (1.28, 0.22), (1.44, 0.12)):
    st = int(st_s * SR); n_ = int(0.22 * SR); tk = np.arange(n_) / SR
    x[st:st + n_] += vol * (np.sin(2 * np.pi * (150 * np.exp(-tk * 25) + 85) * tk) * np.exp(-tk * 24) + 0.25 * np.sin(2 * np.pi * 620 * tk) * np.exp(-tk * 45) + 0.15 * rng.normal(0, 1, n_) * np.exp(-tk * 90))
roll = lowpass(rng.normal(0, 1, len(t)), 45) * np.clip((t - 1.4) * 4, 0, 1) * np.clip((2.4 - t) / 0.9, 0, 1)
save(x + 0.5 * roll, "Pelota_Pique", 0.8)
