# Paso 43: animaciones de la gente (se ejecuta en Blender). Las rotaciones se escriben en los ejes
# del esqueleto (X: adelante/atras, Y: hacia afuera, Z: girar), relativas a la pose de descanso, y se
# convierten al espacio de cada hueso. Persona mirando hacia -Y; +X es su izquierda.
#   rotX negativo = el brazo o la pierna va hacia adelante; rotX positivo en Pierna = doblar la rodilla;
#   rotX positivo en el torso = inclinarse hacia adelante.
import bpy, math
from mathutils import Euler, Quaternion, Vector

FPS = 24

def _q(rx, ry, rz):
    return Euler((math.radians(rx), math.radians(ry), math.radians(rz)), 'XYZ').to_quaternion()

def arm(s, fwd=0.0, out=0.0, twist=0.0):
    """Para huesos de un lado: fwd (negativo = adelante), out (positivo = separar del cuerpo)."""
    return (fwd, -s * out, s * twist)

def bake_action(rig, name, frames, pose_fn, loop=True):
    act = bpy.data.actions.get(name)
    if act: bpy.data.actions.remove(act)
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    if act.slots: rig.animation_data.action_slot = act.slots[0]
    rest = {b.name: b.matrix_local.to_quaternion() for b in rig.data.bones}
    pbs = rig.pose.bones
    last = frames if loop else frames
    for f in range(0, last + 1):
        t = f / frames
        pose = pose_fn(t, f)
        for pb in pbs:
            pb.rotation_mode = 'QUATERNION'
            r = pose.get(pb.name, (0, 0, 0))
            B = rest[pb.name]
            pb.rotation_quaternion = B.inverted() @ _q(*r) @ B
            pb.keyframe_insert("rotation_quaternion", frame=f)
        loc = pose.get("Cadera_loc", (0, 0, 0))
        pc = pbs["Cadera"]
        pc.location = rest["Cadera"].inverted() @ Vector(loc)
        pc.keyframe_insert("location", frame=f)
    # interpolacion lineal (las muestras ya vienen densas)
    for lay in act.layers:
        for st in lay.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
    return act

S2 = math.sin
def breathing(t, cycles=1):
    return S2(2 * math.pi * t * cycles)

# ------------------------------------------------------------------ poses
def p_quieto(t, f):
    p = 2 * math.pi * t; b = breathing(t, 2)
    d = {"Cadera_loc": (0.008 * S2(p), 0, -0.002 * (1 + b) * 0.5),
         "Cadera": (0, 1.2 * S2(p), 0), "Columna": (0.4 * b, -0.8 * S2(p), 0), "Pecho": (0.8 * b, 0, 0),
         "Cuello": (-0.5 * b, 0, 0), "Cabeza": (0.8 * S2(p + 1.0), 0, 1.5 * S2(p * 0.5))}
    for s, suf in ((1, "Izq"), (-1, "Der")):
        d["Brazo" + suf] = arm(s, -3 + 0.8 * b, 4 + 0.6 * b)
        d["Antebrazo" + suf] = arm(s, -9)
        d["Muslo" + suf] = (0, -1.2 * S2(p), 0)
        d["Pierna" + suf] = (1.0 + 0.8 * max(0.0, s * S2(p)), 0, 0)
    return d

def p_caminar(t, f):
    ph = 2 * math.pi * t
    d = {"Cadera_loc": (0, 0, -0.022 * math.cos(2 * ph) - 0.008),
         "Cadera": (2, 0, 5 * math.cos(ph)), "Columna": (2, 0, -3 * math.cos(ph)), "Pecho": (1, 0, -3 * math.cos(ph)),
         "Cabeza": (-2, 0, 0)}
    for s, suf, off in ((1, "Izq", 0.0), (-1, "Der", math.pi)):
        q = ph + off
        thigh = -24 * math.cos(q)
        knee = 6 + 52 * max(0.0, -math.sin(q)) ** 1.4 + 10 * max(0.0, math.sin(2 * q)) * (math.cos(q) > 0)
        d["Muslo" + suf] = (thigh, 0, 0)
        d["Pierna" + suf] = (knee, 0, 0)
        foot = -(thigh + knee) * 0.55 + (14 * max(0.0, math.sin(q + 0.5)) if math.cos(q) < 0 else 0)
        d["Pie" + suf] = (foot * 0.6, 0, 0)
        d["Brazo" + suf] = arm(s, 16 * math.cos(q), 5)
        d["Antebrazo" + suf] = arm(s, -14 - 8 * max(0.0, -math.cos(q)))
    return d

def _sit_base(t):
    b = breathing(t, 2)
    d = {"Cadera_loc": (0, 0.02, -0.4), "Cadera": (0, 0, 0), "Columna": (-3 + 0.4 * b, 0, 0), "Pecho": (2 + 0.8 * b, 0, 0),
         "Cuello": (3, 0, 0), "Cabeza": (2 + 0.8 * S2(2 * math.pi * t + 1), 0, 0)}
    for s, suf in ((1, "Izq"), (-1, "Der")):
        d["Muslo" + suf] = arm(s, -86, 4)
        d["Pierna" + suf] = (84, 0, 0)
        d["Pie" + suf] = (2, 0, 0)
        d["Brazo" + suf] = arm(s, -24 + 0.6 * b, 8)
        d["Antebrazo" + suf] = arm(s, -48)
        d["Mano" + suf] = (10, 0, 0)
    return d

def p_sentado(t, f): return _sit_base(t)

def _counter(t):
    b = breathing(t, 2); p = 2 * math.pi * t
    d = {"Cadera_loc": (0.006 * S2(p), 0, 0), "Cadera": (0, 1 * S2(p), 0), "Columna": (4 + 0.4 * b, 0, 0),
         "Pecho": (2 + 0.8 * b, 0, 0), "Cuello": (-2, 0, 0), "Cabeza": (4 + S2(p + 1), 0, 2 * S2(p * 0.5))}
    for s, suf in ((1, "Izq"), (-1, "Der")):
        d["Brazo" + suf] = arm(s, -28 + 0.6 * b, 6)
        d["Antebrazo" + suf] = arm(s, -58)
        d["Mano" + suf] = (18, 0, 0)
        d["Muslo" + suf] = (0, 0, 0)
        d["Pierna" + suf] = (1, 0, 0)
    return d

def p_mostrador(t, f): return _counter(t)

def _ease(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)

def p_atender(t, f):
    d = _counter(0.0)
    k = _ease(f / 10) * (1 - _ease((f - 28) / 12))
    d["BrazoDer"] = arm(-1, -28 - 50 * k, 6 - 4 * k)
    d["AntebrazoDer"] = arm(-1, -58 + 40 * k)
    d["ManoDer"] = (18 - 30 * k, 0, 0)
    d["Pecho"] = (2 + 2 * k, 0, -4 * k)
    d["Cabeza"] = (4 + 4 * k, 0, 0)
    return d

def p_senalar(t, f):
    d = p_quieto(0.0, 0)
    k = _ease(f / 12) * (1 - _ease((f - 34) / 14))
    d["BrazoDer"] = arm(-1, -3 - 80 * k, 4 + 8 * k)
    d["AntebrazoDer"] = arm(-1, -9 + 6 * k)
    d["ManoDer"] = (-10 * k, 0, 0)
    d["Pecho"] = (0, 0, -6 * k)
    d["Cabeza"] = (-3 * k, 0, -8 * k)
    return d

def p_saludar(t, f):
    d = p_quieto(0.0, 0)
    k = _ease(f / 10) * (1 - _ease((f - 38) / 10))
    wave = S2(2 * math.pi * f / 8) * 20 * k
    d["BrazoDer"] = arm(-1, -3 - 32 * k, 4 + 46 * k)
    d["AntebrazoDer"] = (-9 - 105 * k, wave, 0)
    d["Cabeza"] = (0, 0, 0)
    return d

def p_tambor(t, f):
    ph = 2 * math.pi * t
    d = {"Cadera_loc": (0, 0, -0.01 - 0.008 * abs(S2(ph))), "Columna": (5, 0, 0), "Pecho": (3, 0, 2 * S2(ph)),
         "Cabeza": (4, 0, 0)}
    for s, suf, off in ((1, "Izq", 0.0), (-1, "Der", math.pi)):
        hit = max(0.0, S2(ph + off))
        d["Brazo" + suf] = arm(s, -48 - 22 * hit, 14)
        d["Antebrazo" + suf] = arm(s, -62 - 40 * hit)
        d["Mano" + suf] = (-20 * hit, 0, 0)
        d["Muslo" + suf] = arm(s, -4, 6)
        d["Pierna" + suf] = (8, 0, 0)
    return d

def p_guitarra(t, f):
    d = _sit_base(t)
    strum = S2(2 * math.pi * t * 4)
    d["BrazoIzq"] = arm(1, -38, 30)
    d["AntebrazoIzq"] = arm(1, -62, 0, 20)
    d["ManoIzq"] = (0, -20, 0)
    d["BrazoDer"] = arm(-1, -26, -4)
    d["AntebrazoDer"] = arm(-1, -72 + 10 * strum, 0, 0)
    d["ManoDer"] = (8 * strum, 0, 0)
    d["Cabeza"] = (12, 0, 10)
    return d

ANIMS = [  # nombre, cuadros, funcion, loop
    ("Quieto", 96, p_quieto, True),
    ("Caminar", 24, p_caminar, True),
    ("Sentado", 96, p_sentado, True),
    ("Mostrador", 96, p_mostrador, True),
    ("Atender", 40, p_atender, False),
    ("Senalar", 48, p_senalar, False),
    ("Saludar", 48, p_saludar, False),
    ("Tambor", 24, p_tambor, True),
    ("Guitarra", 24, p_guitarra, True),
]

def bake_all(rig):
    out = []
    for name, n, fn, loop in ANIMS:
        bake_action(rig, name, n, fn, loop); out.append(name)
    rig.animation_data.action = bpy.data.actions["Quieto"]
    return out
