# Paso 56: el sonido del mensaje de mamá. Corto (menos de 1 s), limpio y moderno: dos notas de
# campanita FM (como un vibráfono de vidrio) y la segunda sube un poquito al sonar ("bloop"):
# eso es lo que lo hace reconocible. Debajo, un "pop" grave muy corto, como el parlante del celular.
# Uso: python sonido_mensaje.py <carpeta Audio> [variante: gota | doble | tres]
import numpy as np, wave, sys
SR = 44100
OUT = sys.argv[1]
WHICH = sys.argv[2] if len(sys.argv) > 2 else "gota"

def t(sec): return np.arange(int(sec * SR)) / SR

def fm_note(f, dur, amp, bend=0.0, bend_time=0.04, decay=7.0):
    """Campanita FM: portadora f, moduladora 3.5 f con indice que se apaga rapido (el 'tin' del ataque)."""
    tt = t(dur)
    # la nota sube 'bend' semitonos en 'bend_time' segundos y se queda ahi
    semis = bend * np.minimum(1.0, tt / bend_time) ** 0.6
    freq = f * 2 ** (semis / 12)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    index = 2.2 * np.exp(-tt * 28) + 0.25
    x = np.sin(phase + index * np.sin(3.5 * phase))
    x += 0.18 * np.sin(2 * phase) * np.exp(-tt * 12)          # un poco de brillo arriba
    env = np.minimum(1, tt / 0.0025) * np.exp(-tt * decay)
    return x * env * amp

def pop(at_len=0.05):
    tt = t(at_len)
    f = 210 * np.exp(-tt * 18)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt * 70) * 0.35

def place(buf, x, at):
    i = int(at * SR); n = min(len(x), len(buf) - i); buf[i:i + n] += x[:n]

def room(x):
    y = x.copy()
    for d, g in ((0.019, 0.22), (0.031, 0.16), (0.047, 0.11), (0.071, 0.07)):
        k = int(d * SR); y[k:] += x[:-k] * g
    return y

buf = np.zeros(int(0.95 * SR))
place(buf, pop(), 0.0)
if WHICH == "gota":
    place(buf, fm_note(784.0, 0.6, 0.55), 0.0)                 # Sol5
    place(buf, fm_note(1175.0, 0.8, 0.6, bend=0.35), 0.085)     # Re6 que sube un poquito
elif WHICH == "doble":
    place(buf, fm_note(1175.0, 0.5, 0.55, decay=9), 0.0)
    place(buf, fm_note(1175.0 * 2 ** (5 / 12), 0.8, 0.6, bend=0.3), 0.075)
elif WHICH == "tres":
    for i, (f, b) in enumerate(((1318.5, 0), (987.8, 0), (1318.5, 0.35))):
        place(buf, fm_note(f, 0.6, 0.5, bend=b, decay=9), i * 0.065)
buf = room(buf)
fade = np.ones_like(buf); n = int(0.08 * SR); fade[-n:] = np.linspace(1, 0, n)
buf = buf * fade
buf = buf / np.max(np.abs(buf)) * 0.85
name = "Celular_Mensaje.wav" if WHICH == "gota" else "Celular_Mensaje_" + WHICH + ".wav"
with wave.open(OUT + "/" + name, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((buf * 32767).astype(np.int16).tobytes())
print(name, round(len(buf) / SR, 2), "s")
