# Paso 74: el clic del interruptor de la 4B (cuando el personaje se acuesta y apaga la luz).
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
