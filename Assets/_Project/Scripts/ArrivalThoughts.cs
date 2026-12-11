using UnityEngine;

/// <summary>
/// Paso 48: lo que piensa el personaje al bajar del colectivo, antes de que pase nada. Dos lineas
/// cortas que dicen quien es sin decirlo: busco este barrio y no esta en el mapa; la madre le
/// pregunto si llego bien y todavia no le contesto (el mensaje esta en el celular, en el bolsillo).
///
/// Cada linea sale una sola vez, a los 'seconds' segundos de estar jugando (no cuenta la tarjeta del
/// capitulo). Si en ese momento hay otro pensamiento en pantalla, espera a que termine.
///
/// Va en el objeto "Llegada". Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Arrival.cs).
/// </summary>
public class ArrivalThoughts : MonoBehaviour
{
    [SerializeField] private float[] seconds = { 3f, 12f };
    [SerializeField] private string[] lines =
    {
        "Tres días buscando este barrio en el mapa. No figura.",
        "Mamá me preguntó si llegué bien. Todavía no le contesté.",
    };
    [SerializeField] private float lineSeconds = 4.5f;

    private float played;
    private int next;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(float[] when, string[] thoughts) { seconds = when; lines = thoughts; }

    private void Update()
    {
        if (lines == null || next >= lines.Length || next >= seconds.Length) return;
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;
        played += Time.deltaTime;
        if (played < seconds[next] || ThoughtText.Visible) return;
        ThoughtText.Show(lines[next], lineSeconds);
        next++;
    }
}
