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
        data.door = BuildPortalDoor(g, "Puerta4B_Final", P(-2f, y0, 7.8f), Vector3.back, "4B", Mat("papelhab"), 1.6f, 2.6f, null, 1.2f);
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
        return data;
    }
}
