using UnityEngine;

/// <summary>
/// Paso 91: la luz horneada de la feria que no entra en los mapas de luz: lo que le llega a la gente y a los autos
/// (light probes), una vez con la luz del cielo y otra con la de los faroles. 27 numeros por punto.
/// Lo llena Callejones > Estilo foto > Capitulo 1 - 2 y lo lee FairLightmaps. Se guarda en binario (si no, pesa 10 veces mas).
/// </summary>
[PreferBinarySerialization]
public class FairLightData : ScriptableObject
{
    public Vector3[] points;
    public float[] sky;
    public float[] lamps;
}
