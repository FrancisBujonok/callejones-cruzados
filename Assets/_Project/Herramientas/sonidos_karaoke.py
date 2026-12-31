# Paso 79: los sonidos del noraebang.
# - Karaoke_Cancion: loop de 9.6 s (4 compases a 100 bpm). Una balada de karaoke barata, como de
#   aparato viejo: bajo, acordes de colchon (La menor, Fa, Do, Sol), melodia de onda cuadrada y caja
#   de ritmos. Es inventada. Cada compas dura 2.4 s: una linea de la letra (KaraokeZone).
# - Karaoke_Fanfarria: la fanfarria del puntaje, con aplausos grabados (de maquina).
# - Karaoke_Ambiente: loop de 10 s. El zumbido del neon y, ahogado, el bajo de otras salas.
# - Karaoke_Golpe: dos golpes en un vidrio.
# - Karaoke_Pandereta: una pandereta que alguien sacude una vez.
# - Garra_Musica (Paso 84): la cajita de musica de la maquina de garra: la misma melodia de la sala 5,
#   mas lenta y un poco desafinada. Loop de 12.8 s.
# - Karaoke_Soplido (Paso 84): alguien sopla las velas.
# Uso: python sonidos_karaoke.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(79)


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


def note(n):            # n: semitonos desde La 440
    return 440.0 * 2 ** (n / 12)


# ---- la cancion
BAR = 2.4; BEAT = BAR / 4
T = BAR * 4; t = np.arange(int(SR * T)) / SR
song = np.zeros(len(t))
chords = [[-12, -9, -5], [-16, -12, -9], [-21, -17, -14], [-14, -10, -7]]   # Am F C G (graves)
roots = [-24, -28, -33, -26]
for b in range(4):
    s, e = int(b * BAR * SR), int((b + 1) * BAR * SR); tt = t[: e - s]
    for n in chords[b]:                                           # colchon (dientes de sierra suaves)
        f = note(n + 12)
        song[s:e] += 0.12 * (2 * ((tt * f) % 1) - 1) * np.minimum(1, tt / 0.2)
    for k in range(4):                                            # bajo en negras
        bs = s + int(k * BEAT * SR); n_ = int(BEAT * SR * 0.9); tb = np.arange(n_) / SR
        song[bs:bs + n_] += 0.35 * np.sin(2 * np.pi * note(roots[b]) * tb) * np.exp(-tb * 3)
# melodia (cuadrada), una frase por compas
mel = [[0, 3, 7, 5, 3, 0, -2, 0], [-4, -2, 0, -2, -4, -7, -4, -5], [-9, -5, -2, 0, -2, -5, -9, -7], [-2, 0, 2, 3, 2, 0, -2, -5]]
for b in range(4):
    for k, n in enumerate(mel[b]):
        st = int((b * BAR + k * BEAT / 2) * SR); ln = int(BEAT / 2 * SR * 0.85); tm = np.arange(ln) / SR
        f = note(n + 3) * (1 + 0.004 * np.sin(2 * np.pi * 5.5 * tm))   # vibrato
        sq = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR))
        song[st:st + ln] += 0.16 * sq * np.minimum(1, tm / 0.01) * np.exp(-tm * 1.2)
# caja de ritmos: bombo en 1 y 3, tambor en 2 y 4, hi-hat en corcheas
for k in range(16):
    st = int(k * BEAT * SR)
    if k % 2 == 0:
        n_ = int(0.25 * SR); tk = np.arange(n_) / SR
        song[st:st + n_] += 0.6 * np.sin(2 * np.pi * (110 * np.exp(-tk * 18) + 45) * tk) * np.exp(-tk * 10)
    else:
        n_ = int(0.18 * SR); tk = np.arange(n_) / SR
        song[st:st + n_] += 0.3 * rng.normal(0, 1, n_) * np.exp(-tk * 22) + 0.2 * np.sin(2 * np.pi * 190 * tk) * np.exp(-tk * 25)
for k in range(32):
    st = int(k * BEAT / 2 * SR); n_ = int(0.05 * SR); tk = np.arange(n_) / SR
    hh = rng.normal(0, 1, n_); hh = hh - lowpass(hh, 3)
    song[st:st + n_] += 0.12 * hh * np.exp(-tk * 60)
song = np.round(song * 40) / 40                                   # aparato viejo
save(song, "Karaoke_Cancion", 0.7)

# ---- fanfarria del puntaje + aplausos de maquina
T = 3.6; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for i, (n, d) in enumerate([(3, 0.15), (3, 0.15), (3, 0.15), (7, 0.45), (10, 0.3), (15, 1.2)]):
    st = int(sum(dd for _, dd in [(3, 0.15), (3, 0.15), (3, 0.15), (7, 0.45), (10, 0.3), (15, 1.2)][:i]) * SR)
    ln = int(d * SR); tm = np.arange(ln) / SR; f = note(n)
    brass = sum(np.sin(2 * np.pi * f * h * tm) / h for h in range(1, 6))
    x[st:st + ln] += 0.3 * brass * np.minimum(1, tm / 0.02) * np.exp(-tm * 0.8)
clap = np.zeros(len(t))
for k in range(140):
    st = int(rng.uniform(0.5, 3.4) * SR); n_ = int(0.02 * SR)
    clap[st:st + n_] += rng.normal(0, 1, n_) * np.exp(-np.arange(n_) / SR * 150)
x += 0.25 * (clap - lowpass(clap, 4))
save(x, "Karaoke_Fanfarria", 0.75)

# ---- ambiente: zumbido de neon y el bajo ahogado de otras salas
T = 10.5; t = np.arange(int(SR * T)) / SR
hum = 0.08 * np.sin(2 * np.pi * 120 * t) + 0.03 * np.sin(2 * np.pi * 240 * t) + 0.02 * rng.normal(0, 1, len(t))
thump = np.zeros(len(t))
k = 0.0
while k < T - 0.3:
    st = int(k * SR); n_ = int(0.3 * SR); tk = np.arange(n_) / SR
    thump[st:st + n_] += np.sin(2 * np.pi * (70 * np.exp(-tk * 10) + 40) * tk) * np.exp(-tk * 7) * rng.uniform(0.5, 1)
    k += 0.6 if rng.random() > 0.08 else 1.2                       # a veces se saltea un golpe
thump *= 0.5 + 0.5 * np.sin(2 * np.pi * t / 10.5) ** 2
x = hum + 0.35 * lowpass(thump, 30)
n = int(0.5 * SR)
x[:n] = x[:n] * np.linspace(0, 1, n) + x[-n:] * np.linspace(1, 0, n)
save(x[:-n], "Karaoke_Ambiente", 0.5)

# ---- dos golpes en un vidrio
T = 1.4; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for st_s in (0.05, 0.45):
    st = int(st_s * SR); n_ = int(0.35 * SR); tk = np.arange(n_) / SR
    knock = lowpass(rng.normal(0, 1, n_), 6) * np.exp(-tk * 40) * 2 + np.sin(2 * np.pi * 180 * tk) * np.exp(-tk * 30)
    knock += sum(np.sin(2 * np.pi * f * tk) for f in (1900, 2700)) * np.exp(-tk * 45) * 0.15
    x[st:st + n_] += knock
save(x, "Karaoke_Golpe", 0.8)

# ---- pandereta
T = 0.9; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for st_s in (0.0, 0.12, 0.2):
    st = int(st_s * SR); n_ = int(0.5 * SR); tk = np.arange(n_) / SR
    jing = rng.normal(0, 1, n_); jing = jing - lowpass(jing, 2)
    x[st:st + n_] += jing * np.exp(-tk * 9) * (1 + 0.5 * np.sin(2 * np.pi * 37 * tk))
save(x, "Karaoke_Pandereta", 0.6)

# ---- Paso 84: la cajita de musica de la maquina de garra (la melodia de la cancion 4444, sin nadie)
STEP = 0.4; T = STEP * 32; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t) + SR * 2)
for b in range(4):
    for k, n in enumerate(mel[b]):
        if k % 2 == 1 and b % 2 == 1: continue                       # le faltan dientes al peine
        st = int((b * 8 + k) * STEP * SR); n_ = int(1.6 * SR); tm = np.arange(n_) / SR
        f = note(n + 15) * (1 + rng.uniform(-0.007, 0.007))          # apenas desafinada
        x[st:st + n_] += 0.3 * (np.sin(2 * np.pi * f * tm) + 0.35 * np.sin(2 * np.pi * f * 3.01 * tm) * np.exp(-tm * 6)) * np.exp(-tm * 3.2)
x[:SR * 2] += x[len(t):]                                             # la cola vuelve al principio: empalma
save(x[:len(t)], "Garra_Musica", 0.5)

# ---- Paso 84: el soplido de las velas
T = 1.1; t = np.arange(int(SR * T)) / SR
x = lowpass(rng.normal(0, 1, len(t)), 5) - lowpass(rng.normal(0, 1, len(t)), 60)
x *= np.minimum(1, t / 0.12) * np.exp(-np.maximum(0, t - 0.35) * 7)
save(x, "Karaoke_Soplido", 0.55)
