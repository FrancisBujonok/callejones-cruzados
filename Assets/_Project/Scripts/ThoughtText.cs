using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Paso 35: lo que piensa el personaje, una linea abajo de la pantalla (por ejemplo, cuando
/// quiere ir para un lado al que no tiene ganas de ir). Aparece, queda unos segundos y se va.
///
/// Hay uno solo (Instance), en el panel "Pensamiento" de la interfaz. Desde cualquier script:
///   ThoughtText.Show("Recien cruce. No tengo ganas de volver.");
/// Si no hay interfaz (o no esta este panel), no hace nada.
///
/// Paso 52: una fila de espera. Si llega una linea mientras otra esta en pantalla, la nueva espera
/// a que la anterior lleve al menos minSeconds a la vista (asi se alcanza a leer) y despues la
/// reemplaza. Las que esperan mas de maxWait segundos se descartan (ya no vienen al caso), y una
/// linea igual a la que esta en pantalla o en la fila no se repite. Las charlas que empieza el
/// jugador usan ShowNow: salen enseguida y vacian la fila.
///
/// Lo arma Callejones > Menus (y la feria, que usa los mismos menus).
/// </summary>
public class ThoughtText : MonoBehaviour
{
    public static ThoughtText Instance { get; private set; }

    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text label;
    [SerializeField] private float fadeSeconds = 0.4f;
    [Tooltip("Cuanto tiempo minimo queda una linea antes de que la siguiente de la fila la reemplace.")]
    [SerializeField] private float minSeconds = 2.4f;
    [Tooltip("Una linea que espera mas que esto en la fila se descarta.")]
    [SerializeField] private float maxWait = 8f;

    private struct Waiting
    {
        public string line;
        public float seconds, arrived;
    }

    private readonly List<Waiting> queue = new List<Waiting>();
    private float showUntil = -1f, shownAt = -100f;
    private string current = "";

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(CanvasGroup canvasGroup, TMP_Text text)
    {
        group = canvasGroup;
        label = text;
    }

    private void Awake()
    {
        Instance = this;
        if (group != null) group.alpha = 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Muestra una linea durante 'seconds' segundos. Si hay otra en pantalla, espera su turno.</summary>
    public static void Show(string line, float seconds = 3.4f)
    {
        if (Instance == null || Instance.label == null || string.IsNullOrEmpty(line)) return;
        Instance.Add(line, seconds);
    }

    /// <summary>
    /// Para las charlas que el jugador empieza (FairTalk, la adivina): la linea sale ya, sin esperar,
    /// y la fila se vacia (lo que estaba esperando ya no viene al caso).
    /// </summary>
    public static void ShowNow(string line, float seconds = 3.4f)
    {
        if (Instance == null || Instance.label == null || string.IsNullOrEmpty(line)) return;
        Instance.queue.Clear();
        Instance.Display(line, seconds);
    }

    public static bool Visible => Instance != null && Instance.group != null && Instance.group.alpha > 0.01f;

    /// <summary>La linea que esta en pantalla ahora (vacio si no hay ninguna). La lee PasadaDePrueba.</summary>
    public static string CurrentLine => Instance != null && Time.unscaledTime < Instance.showUntil ? Instance.current : "";

    /// <summary>Cuantas lineas esperan su turno (para el F1).</summary>
    public static int WaitingCount => Instance != null ? Instance.queue.Count : 0;

    private void Add(string line, float seconds)
    {
        bool onScreen = Time.unscaledTime < showUntil;
        if (onScreen && line == current) return;
        foreach (Waiting w in queue) if (w.line == line) return;
        if (!onScreen) { Display(line, seconds); return; }
        queue.Add(new Waiting { line = line, seconds = seconds, arrived = Time.unscaledTime });
    }

    private void Display(string line, float seconds)
    {
        label.text = line;
        current = line;
        shownAt = Time.unscaledTime;
        showUntil = Time.unscaledTime + seconds;
    }

    private void Update()
    {
        if (group == null) return;

        // La fila: tira las viejas y pasa la siguiente cuando la de ahora ya se leyo.
        for (int i = queue.Count - 1; i >= 0; i--)
            if (Time.unscaledTime - queue[i].arrived > maxWait) queue.RemoveAt(i);
        bool done = Time.unscaledTime >= showUntil || Time.unscaledTime - shownAt >= minSeconds;
        if (queue.Count > 0 && done && Time.timeScale > 0f)
        {
            Waiting next = queue[0];
            queue.RemoveAt(0);
            Display(next.line, next.seconds);
        }

        bool on = Time.unscaledTime < showUntil && Time.timeScale > 0f;
        float target = on ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeSeconds));
    }
}
