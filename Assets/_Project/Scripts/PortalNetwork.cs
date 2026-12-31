using UnityEngine;

/// <summary>
/// Paso 68: las puertas que no deberian estar. Lleva la lista de puertas-portal y decide a donde da
/// cada una cuando se abre.
///
/// - Una puerta puede tener un destino fijo para la primera vez (la de las campanitas del callejon
///   siempre da a la feria la primera vez: es lo que se escuchaba del otro lado).
/// - Despues, al azar: casi siempre a una puerta de OTRO lugar, y a veces (sameChance) a otra puerta
///   del mismo lugar, para que no se pueda aprender el mapa.
/// - La primera vez que llegas a cada lugar, el personaje dice algo.
///
/// Lo arma AtmosphereBuilder.BuildingPortals.cs.
/// </summary>
public class PortalNetwork : MonoBehaviour
{
    [SerializeField] private PortalDoor[] doors;
    [SerializeField] private PortalDoor firstFrom;      // la primera vez que se abre esta...
    [SerializeField] private PortalDoor firstTo;        // ...da a esta
    [SerializeField, Range(0f, 1f)] private float sameChance = 0.3f;
    [SerializeField] private float unseenWeight = 2.5f; // Paso 69: un lugar donde todavia no estuviste pesa mas
    [SerializeField] private string[] places;           // nombre de cada lugar...
    [SerializeField] private string[] firstThoughts;    // ...y lo que dice el personaje la primera vez

    [Header("Paso 74: el final")]
    [SerializeField] private PortalDoor finalDoor;      // la 4B: no sale nunca hasta que...
    [SerializeField] private int crossingsBeforeEnd = 4; // ...cruzaste tantas puertas y estuviste en todos lados

    [Header("Paso 89: la remera amarilla")]
    [SerializeField] private PortalDoor lastStop;       // la lavanderia: la ultima parada antes de la 4B
    [SerializeField] private YellowShirt shirt;

    private bool firstUsed;
    private int crossings;
    private readonly System.Collections.Generic.HashSet<string> visited = new System.Collections.Generic.HashSet<string>();

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(PortalDoor[] all, PortalDoor fromFirst, PortalDoor toFirst, string[] placeNames, string[] thoughts)
    {
        doors = all; firstFrom = fromFirst; firstTo = toFirst; places = placeNames; firstThoughts = thoughts;
    }

    /// <summary>Paso 74: lo usa la herramienta de editor.</summary>
    public void SetFinal(PortalDoor door, int minCrossings)
    {
        finalDoor = door; crossingsBeforeEnd = minCrossings;
    }

    /// <summary>Paso 89: lo usa la herramienta de editor.</summary>
    public void SetLastStop(PortalDoor door, YellowShirt yellowShirt)
    {
        lastStop = door; shirt = yellowShirt;
    }

    /// <summary>Paso 74: ya recorriste todo (cada lugar menos la 4B) y cruzaste suficientes puertas.</summary>
    public bool ReadyForEnd
    {
        get
        {
            if (finalDoor == null || crossings < crossingsBeforeEnd) return false;
            foreach (string p in places)
                if (p != finalDoor.Place && !visited.Contains(p)) return false;
            return true;
        }
    }

    private void Start()
    {
        // Paso 69: al lugar de la primera puerta (los callejones) se llega caminando, no por una
        // puerta: ya cuenta como visto, si no las puertas te devolverian ahi una y otra vez.
        if (firstFrom != null) visited.Add(firstFrom.Place);
    }

    /// <summary>A donde da la puerta 'from' esta vez.</summary>
    public PortalDoor Pick(PortalDoor from)
    {
        if (!firstUsed && from == firstFrom && firstTo != null) { firstUsed = true; return firstTo; }
        if (from != finalDoor && ReadyForEnd)                      // Paso 74: la proxima puerta da a tu pieza
        {
            // Paso 89: pero antes, a la lavanderia, a buscar la remera. Si ya estas ahi y no la agarraste, te deja seguir.
            if (lastStop != null && shirt != null && !shirt.Taken && from.Place != lastStop.Place) return lastStop;
            if (shirt != null) shirt.PrepareHome();
            return finalDoor;
        }
        float total = 0f;
        foreach (PortalDoor d in doors) total += Weight(from, d);
        if (total <= 0f) return null;
        float r = Random.value * total;
        foreach (PortalDoor d in doors)
        {
            r -= Weight(from, d);
            if (r <= 0f) return d;
        }
        return null;
    }

    private float Weight(PortalDoor from, PortalDoor d)
    {
        if (d == null || d == from || d == finalDoor) return 0f;  // Paso 74: la 4B solo al final
        if (d.Place == from.Place) return sameChance;
        return visited.Contains(d.Place) ? 1f : unseenWeight; // Paso 69: los lugares nuevos salen mas
    }

    /// <summary>Paso 82: avisa a quien quiera saber por que puerta llego el jugador (las pantuflas del sentō).</summary>
    public static System.Action<PortalDoor> ArrivedAt;

    /// <summary>El jugador acaba de salir por la puerta 'door'.</summary>
    public void Arrived(PortalDoor door)
    {
        if (ArrivedAt != null) ArrivedAt(door);                    // Paso 82
        crossings++;                                                // Paso 74
        if (door == null || visited.Contains(door.Place)) return;
        visited.Add(door.Place);
        for (int i = 0; places != null && i < places.Length; i++)
            if (places[i] == door.Place && firstThoughts != null && i < firstThoughts.Length && !string.IsNullOrEmpty(firstThoughts[i]))
                ThoughtText.Show(firstThoughts[i], 4f);
    }

    /// <summary>Paso 76: si ya estuviste en ese lugar (RoomMemories lo usa para las marcas de la 4B).</summary>
    public bool HasVisited(string place) => visited.Contains(place);

    /// <summary>Paso 68: para marcar que ya estuvo en un lugar sin pasar por una puerta (los callejones, por la 4B).</summary>
    public void MarkVisited(string place) => visited.Add(place);
}
