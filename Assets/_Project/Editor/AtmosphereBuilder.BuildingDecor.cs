using UnityEngine;

/// <summary>
/// Paso 66: mas cosas en las paredes, para que el edificio no se vea vacio. Todo lo que se ve en
/// los edificios viejos de Hong Kong, Taipei o Seul:
///
/// - Galerias: un calentador a gas al lado de cada puerta (con sus caños), un caño de gas amarillo
///   que sube por todos los pisos, cartel de no fumar, tablero de avisos y un matafuego. En la
///   franja oeste, una caja de luz y el balde que junta el agua del aire acondicionado.
/// - Planta baja: maquina de bebidas encendida, una camara con su cartel, cables y caño en el
///   techo del pasillo que cruza, el directorio del edificio (con el hospedaje en el 4F) y
///   pegatinas de cerrajeros, mudanzas y prestamos en el pasillo de entrada.
/// - Patio: caños de desague grises en la pared norte, un caño por piso y rejas en las ventanas
///   (los "鐵窗" de Taipei).
/// - Escalera: un caño en cada esquina, un gabinete de manguera y un cartel de no fumar en cada
///   descanso. Todo igual en todos los pisos, para que el salto de StairLoop no se note.
///
/// Nada de flechas ni carteles que indiquen un camino.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static void BuildDecorations3(Transform world)
    {
        Transform g = BGroup(world, "Decoracion3");
        float[] doorX = { -4.6f, -2.0f, 0.8f };
        Material red = BMat("GabineteRojo", "Hormigon", new Color(0.7f, 0.12f, 0.1f));

        // ---- galerias (2F a 6F)
        for (int k = 1; k <= 4; k++)
        {
            float y = k * FloorH;
            Transform lg = BGroup(g, BuildingFloors[k]);
            foreach (float dx in doorX)
            {
                // el calentador a gas al lado de la puerta, con dos caños al caño del techo y uno a la pared
                float x = dx + 0.98f;
                D("calentador", 1f, k).Box(new Vector3(x - 0.17f, y + 1.45f, 8f), new Vector3(x + 0.17f, y + 2f, 8.17f));
                BSign(lg, "Calentador", SignMat("Calentador"), new Vector3(x, y + 1.72f, 8.175f), new Vector2(0.3f, 0.45f), Vector3.forward);
                D("metal", 1f, k).Box(new Vector3(x - 0.09f, y + 2f, 8.06f), new Vector3(x - 0.065f, y + 2.5f, 8.085f));
                D("gas", 1f, k).Box(new Vector3(x + 0.065f, y + 2f, 8.03f), new Vector3(x + 0.09f, y + 2.45f, 8.055f));
                D("metal", 1f, k).Box(new Vector3(x - 0.01f, y + 1.2f, 8.04f), new Vector3(x + 0.015f, y + 1.45f, 8.065f));
            }
            // el caño de gas que va del montante a los calentadores (por arriba de los numeros de las puertas)
            D("gas", 1f, k).Box(new Vector3(-3.55f, y + 2.42f, 8f), new Vector3(4.7f, y + 2.45f, 8.06f));
            // al este: no fumar, tablero de avisos con marco y matafuego
            BSign(lg, "NoFumar", SignMat("Aviso_NoFumar"), new Vector3(2.6f, y + 1.6f, 8.02f), new Vector2(0.3f, 0.3f), Vector3.forward);
            D("madera", 1f, k).Box(new Vector3(3.22f, y + 1.11f, 8f), new Vector3(4.18f, y + 1.79f, 8.04f));
            BSign(lg, "Tablero", SignMat("Tablero_Avisos"), new Vector3(3.7f, y + 1.45f, 8.045f), new Vector2(0.9f, 0.62f), Vector3.forward);
            Extinguisher(lg, red, new Vector3(5.5f, y, 8.12f), k);
            // franja oeste: caja de luz (no en el 5F, donde esta el barcito) y el balde del aire
            if (k != 3)
            {
                D("maquina", 1f, k).Box(new Vector3(-9f, y + 1.4f, 11.75f), new Vector3(-8.88f, y + 1.9f, 12.25f));
                D("metal", 1f, k).Box(new Vector3(-9f, y + 1.9f, 11.97f), new Vector3(-8.96f, y + 2.7f, 12.03f));
            }
            D("metal", 1f, k).Box(new Vector3(-8.79f, y + 0.36f, 15.53f), new Vector3(-8.76f, y + 2f, 15.56f));
            D("balde", 1f, k).Box(new Vector3(-8.94f, y, 15.37f), new Vector3(-8.6f, y + 0.32f, 15.73f));
        }
        // el montante de gas: sube por todos los pisos, pegado a la pared sur
        D("gas").Box(new Vector3(4.62f, 0f, 8f), new Vector3(4.7f, 15f, 8.07f));

        // ---- planta baja
        Transform pb = BGroup(g, "1F");
        // la maquina de bebidas encendida, en el pasillo que cruza (frente a la escalera)
        D("maquina", 1f, 0).Box(new Vector3(3.05f, 0f, 8f), new Vector3(3.95f, 1.85f, 8.72f));
        BSign(pb, "MaquinaBebidas", BMat("MaquinaBebidasLuz", "Maquina_Bebidas", Color.white, true, 0.75f, true), new Vector3(3.5f, 1.05f, 8.725f), new Vector2(0.78f, 1.3f), Vector3.forward);
        BLight(pb, "LuzMaquina", new Vector3(3.5f, 1.1f, 9.2f), new Color(0.75f, 0.85f, 1f), 0.35f, 2.4f);
        BSound(pb, "Maquina", "Edificio_Aire", new Vector3(3.5f, 0.6f, 8.6f), 0.08f, 0.5f, 4f, true); // el zumbido del compresor
        // la camara y su cartel
        D("maquina", 1f, 0).Box(new Vector3(5.62f, 2.38f, 8f), new Vector3(5.7f, 2.46f, 8.12f));
        D("maquina", 1f, 0).Box(new Vector3(5.56f, 2.3f, 8.1f), new Vector3(5.76f, 2.42f, 8.32f));
        D("luzroja", 1f, 0).Box(new Vector3(5.64f, 2.35f, 8.32f), new Vector3(5.67f, 2.38f, 8.33f));
        BSign(pb, "CCTV", SignMat("Cartel_CCTV"), new Vector3(5.62f, 2.0f, 8.02f), new Vector2(0.32f, 0.18f), Vector3.forward);
        // cables y caño en el techo del pasillo que cruza (como en las galerias)
        D("negro", 1f, 0).Box(new Vector3(-9f, 2.64f, 8.15f), new Vector3(6f, 2.66f, 8.17f));
        D("negro", 1f, 0).Box(new Vector3(-9f, 2.6f, 8.22f), new Vector3(6f, 2.62f, 8.24f));
        D("metal", 1f, 0).Box(new Vector3(-9f, 2.5f, 8.3f), new Vector3(6f, 2.58f, 8.38f));
        Extinguisher(pb, red, new Vector3(-5.3f, 0f, 8.12f), 0);
        // el directorio del edificio y las pegatinas del pasillo de entrada
        D("metal", 1f, 0).Box(new Vector3(-1.2f, 1.13f, 6.84f), new Vector3(-1.17f, 1.97f, 7.46f));
        BSign(pb, "Directorio", SignMat("Directorio"), new Vector3(-1.165f, 1.55f, 7.15f), new Vector2(0.55f, 0.77f), Vector3.right);
        BSign(pb, "Pegatinas", SignMat("Pegatinas"), new Vector3(1.18f, 1.1f, 7.3f), new Vector2(0.4f, 0.5f), Vector3.left);
        BSign(pb, "Pegatinas2", SignMat("Pegatinas"), new Vector3(-1.18f, 0.8f, 3.05f), new Vector2(0.32f, 0.4f), Vector3.right);
        BSign(pb, "Pegatinas3", SignMat("Pegatinas"), new Vector3(1.18f, 1.6f, 2.55f), new Vector2(0.28f, 0.35f), Vector3.left);
        BSign(pb, "NoFumar1F", SignMat("Aviso_NoFumar"), new Vector3(1.18f, 1.75f, 7.4f), new Vector2(0.26f, 0.26f), Vector3.left);

        // ---- patio: caños de desague grises en la pared norte, un caño por piso y rejas
        Transform pt = BGroup(g, "Patio");
        foreach (float x in new[] { -5.95f, -2.95f })
        {
            D("pvc").Box(new Vector3(x - 0.055f, 0f, 15.88f), new Vector3(x + 0.055f, 15f, 16f));
            for (float yy = 1f; yy < 15f; yy += 1.5f) // abrazaderas
                D("metal").Box(new Vector3(x - 0.07f, yy, 15.86f), new Vector3(x + 0.07f, yy + 0.04f, 16f));
        }
        for (int k = 1; k <= 4; k++)
            D("pvc", 1f, k).Box(new Vector3(-9f, k * FloorH + 2.55f, 15.9f), new Vector3(-1.05f, k * FloorH + 2.62f, 15.98f));
        for (int k = 0; k <= 4; k++)
            foreach (float wx in new[] { -7.6f, -4.4f })
            {
                if (k == 0 && wx < -6f) continue; // abajo, la de la recepcion no esta
                float cy = k * FloorH + 1.5f;
                for (int b = 0; b < 6; b++)
                {
                    float bx = wx - 0.5f + b * 0.2f;
                    D("metal", 1f, k).Box(new Vector3(bx - 0.012f, cy - 0.6f, 15.76f), new Vector3(bx + 0.012f, cy + 0.6f, 15.79f));
                }
                D("metal", 1f, k).Box(new Vector3(wx - 0.6f, cy - 0.62f, 15.76f), new Vector3(wx + 0.6f, cy - 0.58f, 15.98f));
                D("metal", 1f, k).Box(new Vector3(wx - 0.6f, cy + 0.58f, 15.76f), new Vector3(wx + 0.6f, cy + 0.62f, 15.98f));
            }

        // ---- escalera: igual en todos los pisos
        Transform es = BGroup(g, "Escalera");
        D("pvc").Box(new Vector3(5.86f, 0f, 15.86f), new Vector3(5.98f, 15f, 15.98f));
        D("metal").Box(new Vector3(3.02f, 0f, 15.9f), new Vector3(3.05f, 15f, 15.94f));
        for (int k = 0; k <= 4; k++)
        {
            float y = k * FloorH, ym = y + 1.5f;
            // gabinete de manguera y no fumar en el descanso del piso (pared este)
            var cab = new BDraft { tile = 1f };
            cab.Box(new Vector3(5.82f, y + 0.9f, 10.35f), new Vector3(6f, y + 1.5f, 10.95f));
            BCommit(es, "Manguera", cab, red, true);
            BSign(es, "MangueraCartel", SignMat("Gabinete_Incendio"), new Vector3(5.815f, y + 1.2f, 10.65f), new Vector2(0.48f, 0.5f), Vector3.left);
            BSign(es, "NoFumarEsc", SignMat("Aviso_NoFumar"), new Vector3(5.98f, y + 1.85f, 11.2f), new Vector2(0.26f, 0.26f), Vector3.left);
            // caja de luz en el descanso del medio (pared norte)
            D("maquina", 1f, k).Box(new Vector3(5.2f, ym + 1.3f, 15.86f), new Vector3(5.6f, ym + 1.8f, 16f));
            D("metal", 1f, k).Box(new Vector3(5.38f, ym + 1.8f, 15.9f), new Vector3(5.42f, ym + 2.6f, 15.94f));
        }
    }

    /// <summary>Matafuego rojo en el piso, contra la pared sur (con su manija negra).</summary>
    private static void Extinguisher(Transform parent, Material red, Vector3 floor, int level)
    {
        var d = new BDraft { tile = 1f };
        d.Box(floor + new Vector3(-0.08f, 0f, -0.08f), floor + new Vector3(0.08f, 0.5f, 0.08f));
        BCommit(parent, "Matafuego", d, red, true);
        D("negro", 1f, level).Box(floor + new Vector3(-0.03f, 0.5f, -0.03f), floor + new Vector3(0.03f, 0.6f, 0.06f));
    }
}
