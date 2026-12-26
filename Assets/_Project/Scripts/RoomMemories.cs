using UnityEngine;

/// <summary>
/// Paso 76: las marcas del recorrido en la 4B del final. Cada marca es de un lugar (la campanita
/// de viento de la feria, la media de la lavanderia, la nieve en las pantuflas de la parada, las
/// pisadas mojadas de los callejones) y aparece solo si estuviste ahi. Nadie las nombra: la pieza
/// "se acuerda" del viaje. Es el cuarto de Solaris (Tarkovski) que trae cosas de la memoria, y los
/// objetos que cambian de lugar en la casa de P.T. (Kojima): lo conocido, apenas corrido.
///
/// Se decide hasta que entras a la pieza (asi tambien se ven desde el otro lado de la puerta).
/// Lo arma AtmosphereBuilder.BuildingEnd.cs.
/// </summary>
public class RoomMemories : MonoBehaviour
{
    [SerializeField] private string[] places;       // el lugar de cada marca...
    [SerializeField] private GameObject[] marks;    // ...y la marca (con su ThoughtZone adentro)
    [SerializeField] private Bounds room;

    private PortalNetwork network;
    private Transform player;
    private bool settled;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(string[] placeNames, GameObject[] markObjects, Bounds roomBox)
    {
        places = placeNames; marks = markObjects; room = roomBox;
    }

    private void Start()
    {
        network = FindAnyObjectByType<PortalNetwork>();
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
        Refresh();
    }

    private void Update()
    {
        if (settled) return;
        Refresh();
        if (player != null && room.Contains(player.position)) settled = true;   // ya llegaste: quedan asi
    }

    private void Refresh()
    {
        for (int i = 0; i < marks.Length && i < places.Length; i++)
            if (marks[i] != null) marks[i].SetActive(network != null && network.HasVisited(places[i]));
    }
}
