# Paso 81: los sonidos del PC bang.
# - PCBang_Ambiente: loop de 10 s. Cuarenta ventiladores de computadora, el aire acondicionado y,
#   muy bajo, la musica de un juego en algun lado.
# - PCBang_Teclado: loop de 6 s. Alguien que escribe rapido en un teclado mecanico.
# - Chat_Aviso: el sonidito de un mensaje nuevo (inventado: dos notas de campana).
# - Chat_Teclear: el teclado del jugador escribiendo "estoy bien" (corto).
# - Celu_Vibra (Paso 86): varios celulares que vibran adentro de una caja de carton. Loop de 3.2 s.
# Uso: python sonidos_pcbang.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(81)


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


def clicks(T, rate, seed):
    r = np.random.default_rng(seed)
    t = np.arange(int(SR * T)) / SR
    x = np.zeros(len(t)); k = 0.1
    while k < T - 0.1:
        st = int(k * SR); n = int(0.03 * SR); tk = np.arange(n) / SR
        c = r.normal(0, 1, n); c = c - lowpass(c, 3)
        x[st:st + n] += (c * np.exp(-tk * 180) + np.sin(2 * np.pi * r.uniform(1800, 2600) * tk) * np.exp(-tk * 250) * 0.4) * r.uniform(0.5, 1)
        k += r.exponential(1 / rate) if r.random() > 0.06 else r.uniform(0.4, 0.9)   # pausitas
    return x


# ---- ambiente
T = 10.5; t = np.arange(int(SR * T)) / SR
fans = lowpass(rng.normal(0, 1, len(t)), 6) * 0.5 + sum(np.sin(2 * np.pi * f * t) * 0.02 for f in rng.uniform(90, 160, 12))
ac = lowpass(rng.normal(0, 1, len(t)), 40) * 1.2
music = np.zeros(len(t))
for k, n in enumerate([0, 3, 7, 10, 7, 3, 0, -2] * 4):                 # un arpegio de juego, lejos
    st = int(k * 0.32 * SR); ln = int(0.28 * SR); tm = np.arange(ln) / SR
    if st + ln < len(t):
        music[st:st + ln] += np.sign(np.sin(2 * np.pi * 330 * 2 ** (n / 12) * tm)) * np.exp(-tm * 6)
music = lowpass(music, 20) * 0.08
save(loop_fade(fans + ac + music), "PCBang_Ambiente", 0.45)

# ---- teclado
save(loop_fade(clicks(6.5, 9, 3)), "PCBang_Teclado", 0.6)

# ---- aviso de mensaje
T = 0.9; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for st_s, f in ((0.0, 1318.5), (0.12, 1760.0)):
    st = int(st_s * SR); tm = t[: len(t) - st]
    x[st:] += (np.sin(2 * np.pi * f * tm) + 0.3 * np.sin(2 * np.pi * f * 2 * tm)) * np.exp(-tm * 7)
save(x, "Chat_Aviso", 0.5)

# ---- tecleo corto ("estoy bien" + enter)
save(clicks(1.8, 7, 4), "Chat_Teclear", 0.6)

# ---- Paso 86: los celulares de la caja de objetos perdidos
T = 3.2; t = np.arange(int(SR * T)) / SR
x = np.zeros(len(t))
for st_s, f, vol in ((0.0, 152, 1.0), (0.22, 171, 0.7), (0.5, 139, 0.8)):
    st = int(st_s * SR); n_ = int(1.05 * SR); tk = np.arange(n_) / SR
    env = np.minimum(1, tk / 0.03) * np.minimum(1, (1.05 - tk) / 0.05)
    buzz = np.sign(np.sin(2 * np.pi * f * tk)) * 0.5 + np.sin(2 * np.pi * f * 2 * tk) * 0.4
    rattle = rng.normal(0, 1, n_) * (np.sin(2 * np.pi * f * tk) > 0.92) * 0.8          # el carton
    x[st:st + n_] += vol * env * (buzz + rattle)
save(lowpass(x, 5), "Celu_Vibra", 0.5)
