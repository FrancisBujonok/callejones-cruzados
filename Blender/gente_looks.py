# Paso 43: las vestimentas de la gente. nombre -> (cuerpo, categoria, accesorios, look)
# categorias (las usa AtmosphereBuilder.People.cs): vendedor, vendedora, hombre, mujer, yukata, nene,
# nena, viejo, vieja, trabajador, especial
S = ["#e2bf9e", "#d8ad88", "#c99a74", "#b07a56", "#8a5a3c"]  # pieles
NEGRO, CASTANO, CASTANO_OSC, CANOSO, TENIDO = "#17110e", "#4a3020", "#2c1c14", "#a39f98", "#7a4a2a"

def L(kind, cat, acc, **k):
    return (kind, cat, acc, k)

LOOKS = {
    # --- vendedores (happi, delantal, vincha)
    "VendedorHappiAzul": L("Hombre", "vendedor", [], sleeves="mid", neck="v", happi=True, pattern="kasuri", hair_style="corto",
        colors=dict(skin=S[1], hair=NEGRO, top="#26406c", trim="#e8e2d4", bottom="#24221f", shoes="#3a2a1e", band="#e8e2d4", belt="#a83226")),
    "VendedorHappiRojo": L("Hombre", "vendedor", [], sleeves="mid", neck="v", happi=True, pattern="kasuri", hair_style="rapado", beard=True,
        colors=dict(skin=S[2], hair=NEGRO, top="#9a2a22", trim="#ece4d2", bottom="#2a2826", shoes="#2a201a", belt="#1e1c1a")),
    "VendedorHappiNegro": L("Hombre", "vendedor", [], sleeves="mid", neck="v", happi=True, pattern="kasuri", hair_style="corto",
        colors=dict(skin=S[0], hair=CASTANO_OSC, top="#1e1e22", trim="#d8d0bc", bottom="#3a3a3a", shoes="#1a1a1a", band="#b0302a", belt="#d8d0bc")),
    "VendedorDelantal": L("Hombre", "vendedor", ["Gorra"], sleeves="short", neck="round", hair_style="corto",
        colors=dict(skin=S[1], hair=NEGRO, top="#8a8a86", bottom="#2a2c34", shoes="#d0ccc4", apron="#1e2a48", cap="#1e2a48")),
    "VendedorCamisa": L("Hombre", "vendedor", [], sleeves="mid", neck="shirt", hair_style="pelado", waist_z=0.98,
        colors=dict(skin=S[2], hair=CANOSO, top="#5a7290", collar="#6a82a0", bottom="#2c2a28", shoes="#2a1e16", apron="#e2ddd2", band="#e2ddd2", belt="#1a1816")),
    "VendedoraDelantal": L("Mujer", "vendedora", ["Rodete"], sleeves="short", neck="round", hair_style="atado",
        colors=dict(skin=S[0], hair=NEGRO, top="#c47a8a", bottom="#b8a682", shoes="#e0dcd4", apron="#f0ece2")),
    "VendedoraHappi": L("Mujer", "vendedora", ["Rodete"], sleeves="mid", neck="v", happi=True, pattern="kasuri", hair_style="atado",
        colors=dict(skin=S[1], hair=CASTANO_OSC, top="#2e4a78", trim="#ece6d8", bottom="#22201e", shoes="#2a201a", band="#e8e2d4", belt="#c89a3a")),
    "Tambor": L("Hombre", "especial", [], sleeves="none", neck="v", happi=True, hair_style="rapado",
        colors=dict(skin=S[2], hair=NEGRO, top="#b02a20", trim="#f0e8d6", bottom="#f0e8d6", shoes="#e8e0cc", band="#f0e8d6", belt="#1e1c1a")),
    # --- hombres
    "HombreRemeraGris": L("Hombre", "hombre", [], sleeves="short", neck="round", jeans=True, hair_style="corto", waist_z=0.98,
        colors=dict(skin=S[1], hair=NEGRO, top="#9a9892", bottom="#34486a", shoes="#d8d4cc", belt="#2a1e16")),
    "HombreCuadros": L("Hombre", "hombre", [], sleeves="long", neck="shirt", pattern="cuadros", jeans=True, hair_style="corto", waist_z=0.98,
        colors=dict(skin=S[0], hair=CASTANO, top="#8a2a24", trim="#1c1c22", collar="#8a2a24", bottom="#3c4e6a", shoes="#5a3e2a", belt="#2a1e16")),
    "HombrePolo": L("Hombre", "hombre", [], sleeves="short", neck="shirt", hair_style="corto", waist_z=0.98,
        colors=dict(skin=S[3], hair=NEGRO, top="#3e6a46", collar="#4a7a52", bottom="#b8a682", shoes="#4a3424", belt="#3a2a1e")),
    "HombreCampera": L("Hombre", "hombre", ["Gorra"], sleeves="long", neck="round", hair_style="corto",
        colors=dict(skin=S[1], hair=NEGRO, top="#1e2a44", inner="#d8d4cc", bottom="#1e1e20", shoes="#e0dcd4", cap="#8a2a24")),
    "HombreCamisaBlanca": L("Hombre", "hombre", [], sleeves="long", neck="shirt", hair_style="corto", waist_z=0.98,
        colors=dict(skin=S[0], hair=NEGRO, top="#dcd8ce", collar="#e8e4da", bottom="#4a4c50", shoes="#151515", belt="#151515")),
    "HombreJinbei": L("Hombre", "hombre", [], sleeves="mid", neck="v", shorts=True, pattern="rayas", hair_style="corto",
        colors=dict(skin=S[2], hair=TENIDO, top="#6a8aa8", trim="#5a7a98", bottom="#6a8aa8", shoes="#8a6a44", belt="#6a8aa8")),
    "HombreRemeraNegra": L("Hombre", "hombre", [], sleeves="short", neck="round", hair_style="flequillo", waist_z=0.98,
        colors=dict(skin=S[1], hair=TENIDO, top="#1c1c1e", bottom="#6a6862", shoes="#d0ccc4", belt="#1c1c1e")),
    # --- mujeres
    "MujerBlusa": L("Mujer", "mujer", ["PeloLargo"], sleeves="short", neck="round", jeans=True, hair_style="flequillo", waist_z=0.98,
        colors=dict(skin=S[0], hair=NEGRO, top="#d4b24a", bottom="#3c4e6a", shoes="#e0dcd4", belt="#6a4a2a")),
    "MujerCamisa": L("Mujer", "mujer", ["PeloLargo"], sleeves="mid", neck="shirt", hair_style="flequillo", waist_z=0.98,
        colors=dict(skin=S[1], hair=CASTANO, top="#e2ded4", collar="#ece8de", bottom="#2a2c34", shoes="#1a1a1a", belt="#1a1a1a")),
    "MujerRemeraRosa": L("Mujer", "mujer", ["Rodete"], sleeves="short", neck="round", hair_style="atado", waist_z=0.98,
        colors=dict(skin=S[0], hair=CASTANO_OSC, top="#d48a96", bottom="#c4b490", shoes="#e8e4dc", belt="#c4b490")),
    "MujerBuzo": L("Mujer", "mujer", [], sleeves="long", neck="hood", hair_style="flequillo",
        colors=dict(skin=S[2], hair=NEGRO, top="#7a7a78", bottom="#1e1e20", shoes="#d8d4cc")),
    "MujerVestido": L("Yukata", "mujer", ["PeloLargo"], sleeves="short", neck="round", onepiece=True, hair_style="flequillo",
        colors=dict(skin=S[0], hair=CASTANO, top="#7aa0c0", bottom="#7aa0c0", shoes="#e8e4dc", belt="#e8e4dc")),
    # --- yukatas
    "YukataAzul": L("Yukata", "yukata", ["Rodete"], sleeves="long", neck="v", onepiece=True, pattern="flores", geta=True, hair_style="atado",
        colors=dict(skin=S[0], hair=NEGRO, top="#26324e", trim="#e6dcc8", trim2="#c89a3a", bottom="#26324e", shoes="#d8cbb0", belt="#c89a3a")),
    "YukataRoja": L("Yukata", "yukata", ["Rodete"], sleeves="long", neck="v", onepiece=True, pattern="flores", geta=True, hair_style="atado",
        colors=dict(skin=S[1], hair=NEGRO, top="#9a2630", trim="#e8c4c8", trim2="#f0e0c0", bottom="#9a2630", shoes="#d8cbb0", belt="#e0b84a")),
    "YukataBlanca": L("Yukata", "yukata", ["PeloLargo"], sleeves="long", neck="v", onepiece=True, pattern="flores", geta=True, hair_style="flequillo",
        colors=dict(skin=S[0], hair=CASTANO_OSC, top="#e0dccf", trim="#3a5a8a", trim2="#2a3a5a", bottom="#e0dccf", shoes="#d8cbb0", belt="#a83236")),
    "YukataVioleta": L("Yukata", "yukata", ["Rodete"], sleeves="long", neck="v", onepiece=True, pattern="flores", geta=True, hair_style="atado",
        colors=dict(skin=S[1], hair=NEGRO, top="#4a3460", trim="#d890b0", trim2="#f0d0e0", bottom="#4a3460", shoes="#d8cbb0", belt="#d890b0")),
    "Adivina": L("Yukata", "especial", ["PeloLargo"], sleeves="long", neck="v", onepiece=True, hair_style="flequillo",
        colors=dict(skin=S[0], hair=CANOSO, top="#16141a", trim="#3a2a4a", bottom="#16141a", shoes="#16141a", belt="#4a2a5a")),
    "DuenaDelGato": L("Yukata", "especial", ["Rodete"], sleeves="long", neck="round", hair_style="atado", waist_z=1.06,
        colors=dict(skin=S[1], hair=CANOSO, top="#b8a27e", bottom="#6e6e6e", shoes="#3a2a1e", belt="#6e6e6e")),
    # --- nenes
    "NeneRayas": L("Nene", "nene", [], sleeves="short", neck="round", shorts=True, pattern="rayas", hair_style="corto",
        colors=dict(skin=S[0], hair=NEGRO, top="#d4a43a", trim="#e4e0d6", bottom="#3a5a3a", shoes="#a83226")),
    "NeneGorra": L("Nene", "nene", ["Gorra"], sleeves="short", neck="round", shorts=True, hair_style="corto",
        colors=dict(skin=S[1], hair=NEGRO, top="#b0302a", bottom="#2e4a78", shoes="#e0dcd4", cap="#2e4a78")),
    "NeneJinbei": L("Nene", "nene", [], sleeves="mid", neck="v", shorts=True, pattern="rayas", hair_style="rapado",
        colors=dict(skin=S[1], hair=NEGRO, top="#4a7ab0", trim="#3a6aa0", bottom="#4a7ab0", shoes="#8a6a44", belt="#4a7ab0")),
    "NenaRosa": L("Nene", "nena", ["PeloLargo"], sleeves="short", neck="round", shorts=True, hair_style="flequillo",
        colors=dict(skin=S[0], hair=NEGRO, top="#e09aa8", bottom="#f0ece2", shoes="#c84a5a")),
    "NenaLunares": L("Nene", "nena", ["PeloLargo"], sleeves="short", neck="round", shorts=True, pattern="lunares", hair_style="flequillo",
        colors=dict(skin=S[1], hair=CASTANO_OSC, top="#3a6a9a", trim="#f0ece2", bottom="#3a6a9a", shoes="#e8e4dc")),
    # --- mayores
    "Viejo": L("Hombre", "viejo", [], sleeves="long", neck="v", hair_style="pelado", waist_z=0.98,
        colors=dict(skin=S[2], hair=CANOSO, top="#a89070", trim="#d8d0c0", bottom="#5a5a58", shoes="#2a1e16", belt="#2a1e16")),
    "Vieja": L("Mujer", "vieja", ["Rodete"], sleeves="long", neck="round", hair_style="atado", waist_z=0.98,
        colors=dict(skin=S[1], hair=CANOSO, top="#6a4a6a", bottom="#26262a", shoes="#1a1a1a", belt="#26262a")),
    # --- los que trabajan en la feria
    "TrabajadorMameluco": L("Hombre", "trabajador", ["Gorra"], sleeves="long", neck="shirt", onepiece=True, hair_style="corto",
        colors=dict(skin=S[3], hair=NEGRO, top="#3a4a5a", collar="#46586a", bottom="#3a4a5a", shoes="#2a2420", cap="#6e6e6e", gloves="#c8c0a8"), gloves=True),
    "TrabajadorRemera": L("Hombre", "trabajador", [], sleeves="short", neck="round", hair_style="rapado", beard=True,
        colors=dict(skin=S[2], hair=NEGRO, top="#26262a", bottom="#4a4a3a", shoes="#2a2420", band="#e0dcd2")),
}
