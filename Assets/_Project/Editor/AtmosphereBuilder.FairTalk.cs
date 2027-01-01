using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 38 (provisorio): la adivina y la gente con la que se puede hablar.
///
/// - La adivina (puesto N12): FortuneTeller, con una luz en la bola de cristal y las campanillas.
/// - Paso 46: ya no hay duena del gato. Ocho personas que ya estaban (la de la parada, el del
///   almacen, la senora del banco, el musico, una chica que lo escucha, un senor en las mesas, uno
///   de los trabajadores de atras del escenario y el del kiosco): FairTalk, con lineas cortas.
///   Cada uno cuenta algo distinto del gato (que vuelve, que es del templo, que es una plaga, que
///   el afiche es viejo) y algunos dicen la palabra de la feria (FairWord).
///
/// Las lineas son provisorias: se cambian aca o, ya armada la escena, en el componente FairTalk de
/// cada persona. Lo arma Callejones > Feria de dia (capitulo 1), despues de la gente.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static void BuildFairTalk(Transform world, FairMats f)
    {
        // 1. La adivina.
        Transform stall = FindDeep(world, "Puesto_N12_Adivina");
        if (stall != null)
        {
            Transform seat = Group(stall, "DondeSeSienta");
            seat.localPosition = new Vector3(0f, 0f, 0.55f);
            seat.localRotation = Quaternion.Euler(0f, 180f, 0f); // mirandola

            var lightGo = new GameObject("LuzBola");
            lightGo.transform.SetParent(stall, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.05f, -0.75f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.65f, 0.75f, 1f);
            light.range = 2.6f;
            light.intensity = 1.2f;
            light.shadows = LightShadows.None;

            AudioClip[] bells = LoadRealSounds("Campanillas");
            AudioSource chimes = null;
            if (bells.Length > 0)
            {
                chimes = NewSource(stall, "CampanillasAdivina", bells[0], false, 80);
                chimes.volume = 0.5f;
                Make3D(chimes, 1.5f, 10f);
            }
            stall.gameObject.AddComponent<FortuneTeller>().Setup(seat, light, chimes);
        }
        else Debug.LogWarning("[Callejones] No encontre el puesto de la adivina (Puesto_N12_Adivina).");

        // 2. Paso 46: ya no hay duena del gato (nadie es dueno del gato). La gente cuenta cosas del
        //    gato que no coinciden entre si, y algunos dicen la palabra de la feria ({palabra}, ver
        //    FairWord). Las voces: 0 hombre, 1 mujer, 2 senora, 3 nene (-1 = segun el nombre).
        Talk(world, "Parada", new Vector3(-65.9f, 0f, -4.7f), new[]
        {
            "Mira el reloj y después la calle. Espera el colectivo.",
            "Le señalo el afiche del gato. Niega con la cabeza, como quien ya lo vio mil veces.",
        }, "Sigue mirando la calle.", "Me mira fijo. El colectivo no viene.");
        Talk(world, "Almacen", new Vector3(-49f, 0f, 9.9f), new[]
        {
            "Me saluda desde la puerta del almacén.",
            "Me muestra el afiche del gato que tiene pegado en la vidriera y hace un círculo con el dedo.",
            "¿Que vuelve? ¿Que da vueltas? Se ríe y se mete adentro.",
        }, "Me vuelve a saludar.", "Está en la puerta, quieto. Ya no me saluda.");
        Talk(world, "Banco", new Vector3(-17.3f, 0f, -4.6f), new[]
        {
            "Una señora mayor. Me señala el banco para que me siente.",
            "Le señalo el afiche del gato del farol. Dice «{palabra}» y se persigna.",
            "Después me cuenta algo largo, riéndose, como si no hubiera pasado nada.",
        }, "Me palmea el brazo.", "Ya no se ríe. Me mira las manos.", 2);
        Talk(world, "Musico", new Vector3(-4f, 0f, -4.6f), new[]
        {
            "Me hace un gesto con la cabeza sin dejar de tocar.",
            "Canta algo. En el medio, clarito: «{palabra}». Después sigue como si nada.",
        }, "Sigue tocando.", "Toca la misma canción otra vez. Me mira mientras toca.", 0);
        Talk(world, "Escucha", new Vector3(-4.95f, 0f, -3.5f), new[]
        {
            "Una chica que escucha al músico. Ve que miro los afiches del gato.",
            "Señala el afiche del farol, después el templo de enfrente, y junta las manos.",
            "¿El gato es del templo? Ella asiente, muy seria.",
        }, "Me sonríe y sigue escuchando.", "Deja de escuchar al músico. Me mira a mí.");
        Talk(world, "Mesa", new Vector3(-18.0f, 0f, 4.9f), new[]
        {
            "Un señor come en una mesa plegable. Le pregunto por el gato del afiche, con señas.",
            "Hace como que algo le saca un pescado del plato y lo echa con la mano. Como a una plaga.",
            "Después se ríe y me ofrece de su plato.",
        }, "Me vuelve a ofrecer de su plato.", "Dejó de comer. Me mira.");
        Talk(world, "Trabajador", new Vector3(39f, 0f, 5.6f), new[]
        {
            "Me hace señas: por acá no se puede pasar.",
            "Señala el escenario y levanta dos dedos. ¿A las dos? ¿En dos horas?",
        }, "Me vuelve a hacer señas para que me vaya.", "Deja de hablar con los otros y me mira.");
        Talk(world, "Kiosco", new Vector3(88.3f, 0f, 7.7f), new[]
        {
            "Me ofrece un diario. No entiendo nada de la tapa.",
            "Es viejo: el papel está amarillo. En una esquina, una foto chiquita del gato. La misma del afiche.",
        }, "Me vuelve a ofrecer el diario.", "Tiene el diario abierto en la página del gato. Me lo muestra.");
    }

    /// <summary>Le pone FairTalk a la persona cuyo nombre empieza con 'prefix' mas cercana a 'near'.</summary>
    private static void Talk(Transform world, string prefix, Vector3 near, string[] lines, string again, string uneasy, int voice = -1)
    {
        FairPerson best = null;
        float bestD = 3f;
        foreach (FairPerson p in world.GetComponentsInChildren<FairPerson>(true))
        {
            if (!p.name.StartsWith(prefix)) continue;
            float d = Vector3.Distance(p.transform.position, near);
            if (d < bestD) { bestD = d; best = p; }
        }
        if (best == null) { Debug.LogWarning("[Callejones] No encontre a '" + prefix + "' para hablar."); return; }
        best.gameObject.AddComponent<FairTalk>().Setup(lines, again, uneasy, "", voice);
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform c in root)
        {
            Transform r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }
}
