using UnityEngine;

/// <summary>
/// Paso 46: la palabra escrita con marcador encima de un afiche del gato. Cuando el jugador la mira
/// de cerca (a menos de 'distance', cerca del centro de la pantalla y sin nada en el medio), avisa
/// a WordTrail una sola vez.
///
/// Va en el plano del dibujo. Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Word.cs).
/// </summary>
public class WordMark : MonoBehaviour
{
    [SerializeField] private float distance = 3.4f;
    [Tooltip("Que tan cerca del centro de la pantalla (0.5 = toda la pantalla).")]
    [SerializeField] private float centerShare = 0.28f;

    private Camera cam;
    private bool seen;
    private float nextCheck;

    private void Start()
    {
        cam = Camera.main;
        nextCheck = Random.value * 0.3f;
    }

    private void Update()
    {
        if (seen || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;
        if (cam == null) { cam = Camera.main; if (cam == null) return; }

        Vector3 p = transform.position;
        Vector3 eye = cam.transform.position;
        if (Vector3.Distance(eye, p) > distance) return;
        Vector3 v = cam.WorldToViewportPoint(p);
        if (v.z <= 0f || Mathf.Abs(v.x - 0.5f) > centerShare || Mathf.Abs(v.y - 0.5f) > centerShare) return;
        // Se mira desde el frente (el Quad se ve desde -Z) y sin nada en el medio. Si lo que se
        // cruza es la caja de choque de la cosa donde esta pegado el afiche (la contiene), vale.
        if (Vector3.Dot(transform.forward, eye - p) > 0f) return;
        if (Physics.Linecast(eye, p - (eye - p).normalized * 0.05f, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
            && Vector3.Distance(hit.point, p) > 0.08f && !hit.collider.bounds.Contains(p)) return;

        seen = true;
        if (WordTrail.Instance != null) WordTrail.Instance.NoticeMark(this);
    }
}
