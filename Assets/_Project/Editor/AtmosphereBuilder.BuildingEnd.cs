using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 74: el final del capitulo 3. Otra copia de la habitacion 4B, lejos de todo (x 780), con
/// una puerta-portal en el hueco de su puerta. PortalNetwork no la elige nunca hasta que recorriste
/// todos los lugares (feria, callejones, lavanderia, parada) y cruzaste al menos 4 puertas; despues,
/// la proxima puerta que abras da aca: ves tu pieza del otro lado de una puerta de chapa cualquiera.
/// Adentro, BedEnding: la puerta queda con llave, E junto a la cama y el personaje se acuesta.
/// </summary>
public static partial class AtmosphereBuilder
{
    private static readonly Vector3 EndRoomOffset = new Vector3(780f, -2 * FloorH, 300f); // la habitacion queda en y 0
    private const int EndRoomLevel = 10;

    private class EndRoomData
    {
        public PortalDoor door;
        public Bounds room;        // Paso 89
    }

    private static EndRoomData BuildEndRoom(Transform world)
    {
        var data = new EndRoomData();
        Vector3 off = EndRoomOffset;
        Vector3 P(float x, float y, float z) => off + new Vector3(x, y, z);
        float y0 = RoomMin.y;                                         // el piso del cuarto (antes de correrlo)

        Bounds room = BuildRoom4B(world, off, EndRoomLevel, "Habitacion4B_Final", null, out AudioSource unused);
        if (unused != null) Object.DestroyImmediate(unused.gameObject);   // el portazo no se usa aca
        Transform g = FindChildNamed(world, "Habitacion4B_Final");

        // la puerta: en el hueco de la puerta 4B, mirando hacia adentro del cuarto
        // (Paso 89: 2 cm mas adelante y con la pared justa; el marco quedaba al ras del empapelado y titilaba)
        data.door = BuildPortalDoor(g, "Puerta4B_Final", P(-2f, y0, 7.78f), Vector3.back, "4B", Mat("papelhab"), 1.12f, 2.11f, null, 1.2f);
        Transform hinge = FindChildNamed(data.door.transform, "Bisagra");
        if (hinge != null)                                            // el aviso de las reglas, como en la de verdad
        {
            Renderer aviso = BSign(hinge, "Aviso", SignMat("Aviso_Cuarto"), hinge.position + new Vector3(0.5f, 1.45f, -0.04f), new Vector2(0.27f, 0.36f), Vector3.back);
            if (aviso != null) aviso.transform.SetParent(hinge, true);
        }

        // la noche: la luz de la ciudad por la ventana (apagada hasta que se apaga el plafon),
        // la ciudad que se oye y el clic de la luz
        Light night = BLight(g, "LuzCiudadVentana", P(-2f, y0 + 1.5f, 3.55f), new Color(0.5f, 0.58f, 0.85f), 0f, 4.8f);
        AudioSource city = BSound(g, "CiudadNoche", "Edificio_Ciudad", P(-2f, y0 + 1.5f, 3.3f), 0.25f, 2f, 14f, true);
        AudioSource click = BSound(g, "Interruptor", "Habitacion_Interruptor", P(-0.1f, y0 + 1.2f, 7.6f), 0.6f, 1f, 8f, true);
        if (click != null) { click.loop = false; click.playOnAwake = false; }

        // acostado: la cabeza en la almohada (la cabecera da a la ventana), mirando el techo y de
        // costado el ventilador
        Transform bed = FindChildNamed(g, "Cama");
        Transform lamp = FindChildNamed(g, "LuzHabitacion");
        var end = new GameObject("FinalCama").AddComponent<BedEnding>();
        end.transform.SetParent(g, false);
        end.Setup(bed, lamp != null ? lamp.GetComponent<Light>() : null, night, city, click, data.door, room,
            P(-3.72f, y0 + 0.72f, 3.85f), P(-1.1f, y0 + 2.0f, 4.0f));
        BuildRoomMemories(g, P, y0, room);                           // Paso 76
        data.room = room;
        return data;
    }

    /// <summary>
    /// Paso 76: las marcas del recorrido (RoomMemories): de cada lugar, una cosa que no deberia
    /// estar en la pieza. Cada una con su pensamiento cuando te acercas.
    /// </summary>
    private static void BuildRoomMemories(Transform g, System.Func<float, float, float, Vector3> P, float y0, Bounds room)
    {
        Transform marks = BGroup(g, "Marcas");
        GameObject Mark(string name, Vector3 thoughtAt, Vector3 thoughtSize, string line)
        {
            Transform m = BGroup(marks, name);
            var zone = new GameObject("Pensar").AddComponent<ThoughtZone>();
            zone.transform.SetParent(m, false);
            zone.transform.position = thoughtAt;
            zone.Setup(thoughtSize, new[] { line });
            return m.gameObject;
        }

        // la feria: una campanita de viento colgada del barral, que suena con el ventilador
        GameObject fair = Mark("Feria", P(-1.6f, y0 + 1f, 4.0f), new Vector3(1.6f, 3f, 1.3f),
            "Una campanita de viento, como las de la feria. Yo no la colgué.");
        Transform hook = BGroup(fair.transform, "Gancho");
        hook.position = P(-1.3f, y0 + 2.12f, 3.42f);
        GameObject furin = Prop(hook, "Furin", "Furin", hook.position, 0f, false);
        hook.localScale = Vector3.one * 1.6f;                               // un poco mas grande que la real, para que se lea
        AudioSource chime = BSound(fair.transform, "Campanita", "Habitacion_Furin", hook.position + Vector3.down * 0.1f, 0.5f, 1f, 9f, true);
        if (chime != null) { chime.loop = false; chime.playOnAwake = false; }
        Transform fan = FindChildNamed(g, "Ventilador");
        if (furin != null && fan != null)
            marks.gameObject.AddComponent<FurinSway>().Setup(hook, FindChildNamed(fan, "Cabezal"), fan, chime); // en "Marcas", que nunca se apaga

        // la lavanderia: una media sola sobre la cama
        GameObject laundry = Mark("Lavanderia", P(-3.3f, y0 + 1f, 4.9f), new Vector3(1.6f, 3f, 1.6f),
            "Una media. No es mía. Está tibia, como recién salida de la secadora.");
        Prop(laundry.transform, "Media", "Media", P(-3.62f, y0 + 0.517f, 4.55f), 70f, false);   // sobre la sabana blanca

        // la parada: nieve en las pantuflas, derritiendose, y el charco
        GameObject stop = Mark("Parada", P(-2.9f, y0 + 1f, 7.2f), new Vector3(1.3f, 3f, 1.1f),
            "Las pantuflas tienen nieve. Se está derritiendo.");
        GameObject puddle = Prop(stop.transform, "Charco", "Charco", P(-2.82f, y0 + 0.002f, 7.22f), 20f, false);
        FrontOf(puddle, -2f);
        var snow = new BDraft { tile = 1f };
        snow.Box(P(-3.08f, y0 + 0.05f, 7.33f), P(-2.98f, y0 + 0.1f, 7.43f));
        snow.Box(P(-2.95f, y0 + 0.05f, 7.36f), P(-2.88f, y0 + 0.085f, 7.44f));
        snow.Box(P(-3.03f, y0 + 0.002f, 7.18f), P(-2.96f, y0 + 0.03f, 7.25f));
        BCommit(stop.transform, "Nieve", snow, Mat("nieve"), false);

        // los callejones: pisadas mojadas de la puerta a la cama
        GameObject alley = Mark("Callejones", P(-2f, y0 + 1f, 6.9f), new Vector3(1.4f, 3f, 1.2f),
            "Pisadas mojadas, de la puerta a la cama. Son mías.");
        Vector3 a = P(-2f, y0, 7.55f), b = P(-3.0f, y0, 5.1f);
        Vector3 dir = (b - a).normalized;
        Vector3 sideways = Vector3.Cross(Vector3.up, dir);
        float yaw = Quaternion.LookRotation(dir).eulerAngles.y + 90f;        // el modelo mira a -X
        for (int i = 0; i < 8; i++)
        {
            Vector3 at = Vector3.Lerp(a, b, i / 7f) + sideways * (i % 2 == 0 ? 0.09f : -0.09f) + Vector3.up * 0.002f;
            GameObject step = Prop(alley.transform, "Pisada", "Pisada", at, yaw + (i % 2 == 0 ? 4f : -4f), false);
            FrontOf(step, -2f);
        }

        var memories = new GameObject("Marcas_Recorrido").AddComponent<RoomMemories>();
        memories.transform.SetParent(g, false);
        memories.Setup(new[] { "Feria", "Lavanderia", "Parada", "Callejones" }, new[] { fair, laundry, stop, alley }, room);
    }

    /// <summary>Lo que va pegado al piso se dibuja apenas por delante (si no, titila contra el piso).</summary>
    private static void FrontOf(GameObject go, float offset)
    {
        if (go == null) return;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            foreach (Material m in r.sharedMaterials)
                if (m != null && m.HasProperty("_PS1DepthOffset")) m.SetFloat("_PS1DepthOffset", offset);
    }
}
