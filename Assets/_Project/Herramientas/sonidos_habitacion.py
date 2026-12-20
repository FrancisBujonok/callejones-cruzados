# Paso 65: los sonidos de la habitacion 4B. Un ventilador de pie (en loop) y la puerta que se
# cierra sola (el resorte, el golpe y el pestillo). Nada mas: la pieza es silenciosa a proposito.
# Uso: python sonidos_habitacion.py <carpeta Audio>
import numpy as np, wave, sys
from scipy.signal import butter, lfilter
SR = 22050
OUT = sys.argv[1]
rng = np.random.default_rng(65)

def lp(x, f): b, a = butter(2, f / (SR / 2)); return lfilter(b, a, x)
def bp(x, lo, hi): b, a = butter(2, [lo / (SR / 2), hi / (SR / 2)], 'band'); return lfilter(b, a, x)

def save(name, x, peak):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(OUT + '/' + name, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print(name, round(len(x) / SR, 2), 's')

def loop_save(name, x, peak, fade=0.25):
    """Cruza el final con el principio para que el loop no tenga salto."""
    n = int(fade * SR); x = x.copy(); ramp = np.linspace(0, 1, n)
    x[:n] = x[:n] * ramp + x[-n:] * (1 - ramp)
    save(name, x[:-n], peak)

# 1) Ventilador: el soplido de las aspas (3 aspas a ~13 vueltas por segundo = 39 golpes de aire
#    por segundo), el motor finito y un tiqui-tiqui del cabezal que gira de lado a lado.
dur = 8.25
t = np.arange(int(dur * SR)) / SR
whoosh = lp(rng.standard_normal(len(t)), 1800) * (0.75 + 0.25 * np.sin(2 * np.pi * 39 * t))
motor = 0.08 * np.sin(2 * np.pi * 100 * t) + 0.04 * np.sin(2 * np.pi * 200 * t)
tick = np.zeros_like(t)
for at in np.arange(0.4, dur, 0.9):
    i = int(at * SR); k = np.arange(int(0.006 * SR))
    tick[i:i + len(k)] += bp(rng.standard_normal(len(k)), 2000, 5000) * np.exp(-k / (0.0015 * SR)) * 0.15
whoosh *= 1 + 0.2 * np.sin(2 * np.pi * (1 / 8.25) * t)    # sube y baja cuando el cabezal te apunta
loop_save('Habitacion_Ventilador.wav', whoosh + motor + tick, 0.5)

# 2) La puerta que se cierra sola: el roce del resorte, el golpe sordo y el pestillo.
dur = 1.6
t = np.arange(int(dur * SR)) / SR
x = np.zeros_like(t)
k = t < 0.9
x[k] += bp(rng.standard_normal(k.sum()), 800, 3000) * np.linspace(0, 0.12, k.sum()) * (0.6 + 0.4 * np.sin(2 * np.pi * 7 * t[k]))
i = int(0.95 * SR); n = int(0.4 * SR); kk = np.arange(n)
x[i:i + n] += (lp(rng.standard_normal(n), 300) * 1.2 + np.sin(2 * np.pi * 70 * kk / SR) * 0.8) * np.exp(-kk / (0.06 * SR))
i = int(1.02 * SR); n = int(0.03 * SR); kk = np.arange(n)
x[i:i + n] += bp(rng.standard_normal(n), 2500, 7000) * np.exp(-kk / (0.004 * SR)) * 0.9
save('Habitacion_Puerta.wav', x, 0.7)
