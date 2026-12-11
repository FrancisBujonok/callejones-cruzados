using UnityEngine;

/// <summary>
/// Paso 48: quien es el personaje, sin romper el silencio. Arma "Llegada" (ArrivalThoughts): las dos
/// lineas que piensa al bajar del colectivo. Lo demas esta en el bolsillo: la llave y el mapa
/// (FairPocket) y el celular con el mensaje que no sale (BuildPocket, en AtmosphereBuilder.Menus.cs).
///
/// Las lineas se cambian aca o, ya armada la escena, en el componente ArrivalThoughts.
/// Lo arma Callejones > Feria de dia (capitulo 1).
/// </summary>
public static partial class AtmosphereBuilder
{
    private static void BuildFairArrival(Transform world)
    {
        Transform g = Group(world, "Llegada");
        g.gameObject.AddComponent<ArrivalThoughts>().Setup(
            new[] { 3f, 12f },
            new[]
            {
                "Tres días buscando este barrio en el mapa. No figura.",
                "Mamá me preguntó si llegué bien. Todavía no le contesté.",
            });
    }
}
