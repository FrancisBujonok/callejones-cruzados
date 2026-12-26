# Paso 74: el clic del interruptor de la 4B. Paso 76: la campanita de viento (furin).
# Dos golpecitos de plastico muy juntos (la tecla baja y el resorte) y un poco de eco del cuarto.
# Uso: python sonidos_final.py <carpeta Audio>
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(74)
t = np.arange(int(SR * 0.5)) / SR
x = np.zeros(len(t))
for at, amp, f in [(0.02, 1.0, 3200), (0.034, 0.6, 2400)]:
    i = int(at * SR); n = int(0.012 * SR)
    env = np.exp(-np.linspace(0, 9, n))
    x[i:i + n] += amp * env * (np.sin(2 * np.pi * f * t[:n]) * 0.6 + rng.normal(0, 0.5, n))
room = np.zeros(len(x))                                  # eco corto (un cuarto chico)
for d, g in [(0.011, 0.3), (0.023, 0.18), (0.041, 0.1)]:
    k = int(d * SR); room[k:] += x[:-k] * g
x = x + room
x = x / np.max(np.abs(x)) * 0.8
with wave.open(os.path.join(OUT, "Habitacion_Interruptor.wav"), "wb") as f:
    f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
    f.writeframes((x * 32767).astype(np.int16).tobytes())
print("Habitacion_Interruptor", round(len(x) / SR, 2), "s")

# Paso 76: la campanita de viento (furin) de la 4B: vidrio fino, un golpe del badajo y parciales
# que no son armonicos (por eso suena a vidrio y no a nota de piano), que se apagan lento.
t = np.arange(int(SR * 2.6)) / SR
x = np.zeros(len(t))
for f, a, d in [(2210, 1.0, 1.6), (3460, 0.55, 2.2), (5170, 0.35, 3.0), (6830, 0.2, 4.0), (1130, 0.15, 1.2)]:
    x += a * np.sin(2 * np.pi * f * t + rng.uniform(0, 6)) * np.exp(-t * d)
x *= 1 + 0.08 * np.sin(2 * np.pi * 5.5 * t)                          # el vidrio tiembla
n = int(0.006 * SR)
x[:n] += rng.normal(0, 0.8, n) * np.exp(-np.linspace(0, 6, n))        # el golpecito
x[:int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR))
x = x / np.max(np.abs(x)) * 0.7
with wave.open(os.path.join(OUT, "Habitacion_Furin.wav"), "wb") as f:
    f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
    f.writeframes((x * 32767).astype(np.int16).tobytes())
print("Habitacion_Furin", round(len(x) / SR, 2), "s")
