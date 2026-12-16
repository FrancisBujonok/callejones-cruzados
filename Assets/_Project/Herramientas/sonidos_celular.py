# Paso 54: los sonidos del celular (mensaje de mamá, mandar, no enviado, sacar y guardar).
# Uso: python sonidos_celular.py <carpeta Audio>. Sintesis simple con numpy y scipy; salen a 22050 Hz mono, 16 bits.
import numpy as np, wave, sys
from scipy.signal import butter, lfilter
SR = 22050
OUT = sys.argv[1]
rng = np.random.default_rng(54)

def t(sec): return np.arange(int(sec * SR)) / SR
def lp(x, f): b, a = butter(2, f / (SR / 2)); return lfilter(b, a, x)
def hp(x, f): b, a = butter(2, f / (SR / 2), 'high'); return lfilter(b, a, x)
def bp(x, lo, hi): b, a = butter(2, [lo / (SR / 2), hi / (SR / 2)], 'band'); return lfilter(b, a, x)
def place(buf, x, at):
    i = int(at * SR); n = min(len(x), len(buf) - i); buf[i:i + n] += x[:n]
def lofi(x, bits=11):
    q = 2 ** (bits - 1); return np.round(x * q) / q
def room(x, amt=0.25):
    y = x.copy()
    for d, g in ((0.031, 0.5), (0.047, 0.38), (0.073, 0.27), (0.11, 0.18), (0.16, 0.1)):
        k = int(d * SR); y[k:] += x[:-k] * g * amt * 2
    return y
def save(name, x, peak=0.85):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(OUT + '/' + name, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print(name, round(len(x) / SR, 2), 's')

def buzz(dur):
    tt = t(dur)
    f = 168 + 6 * np.sin(2 * np.pi * 31 * tt)            # el motorcito no es perfecto
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.tanh(3.2 * np.sin(ph)) * 0.7 + 0.3 * rng.standard_normal(len(tt)) * (0.5 + 0.5 * np.sin(ph))
    env = np.minimum(1, tt / 0.012) * np.minimum(1, (dur - tt) / 0.02)
    return lp(x * env, 1400) * 0.55

def bell(f0, dur, amp):
    # campanita de vidrio (furin): parciales que no son armonicos, cada uno se apaga a su ritmo
    tt = t(dur)
    wob = 1 + 0.0025 * np.sin(2 * np.pi * 5.3 * tt)     # un poco de cinta gastada
    x = np.zeros_like(tt)
    for ratio, g, dec in ((1.0, 1.0, 2.8), (2.76, 0.42, 6.5), (5.40, 0.18, 11), (8.93, 0.07, 18)):
        x += g * np.sin(2 * np.pi * f0 * ratio * np.cumsum(wob) / SR) * np.exp(-dec * tt)
    strike = np.exp(-tt / 0.004) * rng.standard_normal(len(tt)) * 0.25
    return (x + hp(strike, 3000)) * amp * np.minimum(1, tt / 0.002)

# 1) Mensaje de mama: dos vibraciones y dos campanitas que bajan (Mi6 -> Si5), con un eco corto.
n = np.zeros(int(1.6 * SR))
place(n, buzz(0.15), 0.0)
place(n, buzz(0.15), 0.24)
place(n, bell(1318.5, 1.3, 0.55), 0.06)
place(n, bell(987.8, 1.3, 0.48), 0.30)
place(n, bell(1318.5 * 1.004, 0.9, 0.12), 0.31)          # un fantasma apenas desafinado
n = lofi(lp(room(n, 0.3), 6500))
save('Celular_Mensaje.wav', n)

# 2) Mandar: un toque chico y un "fsst" que sube.
s = np.zeros(int(0.32 * SR))
tt = t(0.22)
sweep = bp(rng.standard_normal(len(tt)), 900, 5000) * np.sin(np.pi * tt / 0.22) ** 2 * 0.5
place(s, sweep, 0.03)
tk = t(0.03); place(s, np.sin(2 * np.pi * 2100 * tk) * np.exp(-tk / 0.006) * 0.6, 0.0)
save('Celular_Enviar.wav', lofi(lp(s, 7000)), 0.6)

# 3) No enviado: dos golpecitos sordos que bajan.
e = np.zeros(int(0.42 * SR))
for at, f in ((0.0, 330.0), (0.14, 247.0)):
    tt = t(0.11)
    place(e, np.tanh(2 * np.sin(2 * np.pi * f * tt)) * np.exp(-tt / 0.045), at)
save('Celular_NoEnviado.wav', lofi(lp(e, 2200)), 0.6)

# 4) Sacar el celular del bolsillo: tela que roza y el click del plastico.
p = np.zeros(int(0.5 * SR))
tt = t(0.36)
rust = bp(rng.standard_normal(len(tt)), 600, 4200)
grains = np.clip(np.convolve(rng.random(len(tt)) > 0.985, np.ones(180) / 60, 'same'), 0, 1)
place(p, rust * (0.25 + grains) * np.sin(np.pi * tt / 0.36) * 0.5, 0.0)
ck = t(0.025); place(p, hp(rng.standard_normal(len(ck)), 2500) * np.exp(-ck / 0.003), 0.38)
save('Celular_Sacar.wav', lofi(p), 0.55)

# 5) Guardarlo: lo mismo, mas corto y al reves (primero el click).
g = np.zeros(int(0.4 * SR))
place(g, hp(rng.standard_normal(len(ck)), 2500) * np.exp(-ck / 0.003) * 0.7, 0.0)
tt = t(0.3); place(g, bp(rng.standard_normal(len(tt)), 500, 3500) * np.sin(np.pi * tt / 0.3) * 0.4, 0.04)
save('Celular_Guardar.wav', lofi(g), 0.5)
