# Paso 61: sonidos de lo que hace la gente del edificio. Uso: python sonidos_gente.py <carpeta Audio>
# - Edificio_Golpes: tres golpes con los nudillos en una puerta de chapa (con un poco de eco).
# - Edificio_Lata: una lata que cae en la bandeja de una maquina expendedora.
# - Edificio_Escoba: una escoba de paja barriendo baldosa, en loop (2.4 s).
import sys, numpy as np, wave
OUT = sys.argv[1]; SR = 22050; rng = np.random.default_rng(61)

def write(name, x):
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.8
    with wave.open(OUT + "/" + name + ".wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())

def knock(t0, total, amp):
    n = int(0.25 * SR); t = np.arange(n) / SR
    body = np.sin(2 * np.pi * 180 * t) * np.exp(-t * 38) + 0.6 * np.sin(2 * np.pi * 410 * t) * np.exp(-t * 55)
    metal = np.sin(2 * np.pi * 1230 * t) * np.exp(-t * 20) * 0.25           # la chapa que vibra
    click = rng.normal(0, 1, n) * np.exp(-t * 400) * 0.5
    s = (body + metal + click) * amp
    i = int(t0 * SR); total[i:i + n] += s[:len(total) - i]

x = np.zeros(int(2.2 * SR))
for k, t0 in enumerate([0.05, 0.42, 0.78]): knock(t0, x, 1.0 - k * 0.08)
echo = np.zeros_like(x); d = int(0.11 * SR); echo[d:] = x[:-d] * 0.3       # el pasillo devuelve el golpe
write("Edificio_Golpes", x + echo)

n = int(1.2 * SR); t = np.arange(n) / SR; x = np.zeros(n)
for t0, a in [(0.0, 1.0), (0.09, 0.5), (0.16, 0.25)]:                       # cae y rebota
    i = int(t0 * SR); tt = t[:n - i]
    x[i:] += a * (np.sin(2 * np.pi * 620 * tt) + 0.7 * np.sin(2 * np.pi * 1530 * tt) + 0.4 * np.sin(2 * np.pi * 2710 * tt)) * np.exp(-tt * 30)
    x[i:] += a * rng.normal(0, 1, n - i) * np.exp(-tt * 120) * 0.6
write("Edificio_Lata", x)

n = int(2.4 * SR); t = np.arange(n) / SR
noise = rng.normal(0, 1, n)
k = np.ones(6) / 6; noise = np.convolve(noise, k, mode="same") - np.convolve(noise, np.ones(40) / 40, mode="same")  # sin graves ni agudos
env = np.clip(np.sin(2 * np.pi * t / 1.2) * 1.2, 0, 1) ** 1.5                 # dos pasadas de escoba por loop
x = noise * (0.15 + env)
fade = int(0.05 * SR); x[:fade] *= np.linspace(0, 1, fade); x[-fade:] *= np.linspace(1, 0, fade)
write("Edificio_Escoba", x)
print("ok")
