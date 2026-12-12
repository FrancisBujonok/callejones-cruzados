using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 52: Callejones > Pasada de prueba. Con la feria en Play, le agrega PasadaDePrueba al jugador:
/// camina solo por todo el capitulo y anota que pasa y cuando (Temp/PasadaDePrueba.txt).
/// </summary>
public static class PasadaDePruebaMenu
{
    [MenuItem("Callejones/Pasada de prueba/Curiosa (se para a mirar)", priority = 60)]
    private static void Curiosa() => Start(PasadaDePrueba.Manera.Curiosa);

    [MenuItem("Callejones/Pasada de prueba/Directa (solo el gato)", priority = 61)]
    private static void Directa() => Start(PasadaDePrueba.Manera.Directa);

    [MenuItem("Callejones/Pasada de prueba/Curiosa (se para a mirar)", true)]
    [MenuItem("Callejones/Pasada de prueba/Directa (solo el gato)", true)]
    private static bool OnlyInPlay() => Application.isPlaying;

    private static void Start(PasadaDePrueba.Manera how)
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) { Debug.LogWarning("[Callejones] No encontre al jugador (tag Player)."); return; }
        if (player.GetComponent<PasadaDePrueba>() != null) { Debug.LogWarning("[Callejones] Ya hay una pasada andando."); return; }
        player.AddComponent<PasadaDePrueba>().Begin(how);
    }
}
