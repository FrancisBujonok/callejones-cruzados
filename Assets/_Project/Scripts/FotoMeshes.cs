using UnityEngine;

/// <summary>
/// Paso 91: la caja donde quedan guardadas las mallas de una escena en estilo "foto" (con las coordenadas que necesita la
/// luz horneada). Antes estaban adentro de la escena como texto: 41 MB. Aca van en binario.
/// </summary>
[PreferBinarySerialization]
public class FotoMeshes : ScriptableObject
{
    [TextArea] public string note;
}
