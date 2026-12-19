# Paso 63: el golpe de sonido de los sustos (Edificio_Susto.wav, 2.2 s, 22050 Hz).
# Uso: python sonido_susto.py <carpeta Audio>
# Tres capas: un golpe grave (como un cuerpo que pega en una puerta de chapa), un racimo de notas
# desafinadas que chirrian (cuerdas sinteticas, estilo PS1) y un aire que se corta de golpe.
# No es un grito ni una voz: es el edificio que reacciona.
import sys, numpy as np, wave
OUT = sys.argv[1]; SR = 22050; rng = np.random.default_rng(63)
n = int(2.2 * SR); t = np.arange(n) / SR

# 1) golpe grave: 48 Hz que cae a 30 Hz, con un click al principio
f = 48 - 18 * (1 - np.exp(-t * 6))
hit = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 3.5)
hit += rng.normal(0, 1, n) * np.exp(-t * 60) * 0.6

# 2) racimo desafinado (segundas menores) con tremolo, ataque en 15 ms
cluster = np.zeros(n)
for hz in (622, 659, 698, 932, 988):
    saw = 2 * ((t * hz * (1 + 0.004 * np.sin(2 * np.pi * 5.5 * t))) % 1) - 1
    cluster += saw
cluster *= np.minimum(1, t / 0.015) * np.exp(-t * 1.6) * (0.75 + 0.25 * np.sin(2 * np.pi * 9 * t))
cluster = np.convolve(cluster, np.ones(5) / 5, mode="same")   # un poco menos aspero

# 3) aire que sube y se corta
air = rng.normal(0, 1, n)
air = np.convolve(air, np.ones(8) / 8, mode="same") * np.clip(1 - t / 0.5, 0, 1) * 0.5

x = hit * 1.0 + cluster * 0.22 + air
x[-int(0.05 * SR):] *= np.linspace(1, 0, int(0.05 * SR))
x = x / np.max(np.abs(x)) * 0.92
with wave.open(OUT + "/Edificio_Susto.wav", "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((x * 32767).astype(np.int16).tobytes())
print("ok")
