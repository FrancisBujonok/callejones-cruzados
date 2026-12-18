using UnityEngine;

/// <summary>
/// Paso 57 (capitulo 3, prototipo): la charla de un barcito que se corta cuando el jugador se
/// asoma, y vuelve despacio cuando se va. Nadie dice nada; simplemente se callan.
/// Va en un objeto con AudioSource (en loop). Lo arma AtmosphereBuilder.Building.cs.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BarChatter : MonoBehaviour
{
    [Tooltip("A cuantos metros (en el piso) se callan.")]
    [SerializeField] private float quietRadius = 2.4f;
    [Tooltip("Segundos que tardan en callarse.")]
    [SerializeField] private float hushTime = 0.6f;
    [Tooltip("Segundos que tardan en volver a hablar.")]
    [SerializeField] private float backTime = 4f;

    private AudioSource source;
    private Transform player;
    private float volume;

    private void Start()
    {
        source = GetComponent<AudioSource>();
        volume = source.volume;
        var c = FindFirstObjectByType<FirstPersonController>();
        if (c != null) player = c.transform;
    }

    private void Update()
    {
        if (player == null) return;
        Vector3 d = player.position - transform.position;
        bool near = Mathf.Abs(d.y) < 2.5f && new Vector2(d.x, d.z).magnitude < quietRadius;
        float target = near ? 0f : volume;
        float speed = volume / (near ? hushTime : backTime);
        source.volume = Mathf.MoveTowards(source.volume, target, speed * Time.deltaTime);
    }
}
