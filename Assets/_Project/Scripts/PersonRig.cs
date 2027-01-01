using UnityEngine;

/// <summary>
/// Paso 43: el cuerpo de Blender de una persona de la feria (esqueleto y animaciones). Lo usan
/// FairPerson y FairWalker en vez de mover a mano la cabeza, los brazos y las piernas de cajas.
///
/// - Estado de base: lo que hace cuando no hace otra cosa ("Quieto", "Sentado", "Mostrador" para
///   los vendedores, "Guitarra" para el musico). Lo pone la herramienta de editor (DefaultBase) y
///   los scripts lo pueden cambiar un rato con SetBase (el del tambor pasa a "Tambor").
/// - Walk / Stop: caminar al paso que se le pide (la animacion se acelera o frena para que los pies
///   no patinen).
/// - Gesture: un gesto corto ("Atender", "Senalar", "Saludar"); despues vuelve a la base.
/// - SetLook: cuanto gira y baja la cabeza (en grados, respecto del cuerpo). Se suma encima de la
///   animacion en LateUpdate, asi el que mira al jugador lo sigue mirando mientras respira.
///
/// Lo arma Callejones > Feria de dia (capitulo 1) o Callejones > Gente (cuerpos de Blender).
/// </summary>
public class PersonRig : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Transform head;
    [SerializeField] private string defaultBase = "Quieto";
    [Tooltip("A cuantos metros por segundo camina la animacion Caminar a velocidad 1 (con escala 1).")]
    [SerializeField] private float walkClipSpeed = 1.5f; // Paso 91: medido en la animacion (antes 1,22: los pies iban 20% mas rapido que el cuerpo)

    private string baseState, current;
    private float gestureEnd = -1f, lookYaw, lookPitch;
    private bool walking;
    private float ownPace = 1f; // que tan rapido respira y gesticula cada uno

    public Transform Head => head;
    public string DefaultBase => defaultBase;
    public bool IsSeated => defaultBase == "Sentado" || defaultBase == "Guitarra";
    public bool Gesturing => gestureEnd > 0f;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Animator anim, Transform headBone, string baseStateName)
    {
        animator = anim;
        head = headBone;
        defaultBase = baseStateName;
    }

    private void OnEnable()
    {
        baseState = defaultBase;
        if (animator == null) return;
        // Cada uno arranca en otro momento de su animacion, para que no respiren todos juntos.
        animator.Play(baseState, 0, Random.value);
        current = baseState;
        ownPace = Random.Range(0.9f, 1.1f);
        animator.speed = ownPace;
    }

    /// <summary>Cambia lo que hace cuando no camina ni hace un gesto.</summary>
    public void SetBase(string state)
    {
        if (baseState == state) return;
        baseState = state;
        if (!walking && !Gesturing) Cross(baseState, 0.3f);
    }

    public void ResetBase() => SetBase(defaultBase);

    public void Walk(float metersPerSecond)
    {
        if (animator == null) return;
        float scale = Mathf.Max(0.1f, transform.lossyScale.y);
        animator.SetFloat("Velocidad", metersPerSecond / (walkClipSpeed * scale));
        gestureEnd = -1f;
        animator.speed = 1f; // Paso 91: caminando no va el ritmo propio (hasta 10% de diferencia: los pies patinaban)
        if (!walking) { walking = true; Cross("Caminar", 0.25f); }
    }

    public void Stop()
    {
        if (!walking) return;
        walking = false;
        animator.speed = ownPace;
        Cross(baseState, 0.3f);
    }

    /// <summary>Un gesto corto. No interrumpe la caminata.</summary>
    public void Gesture(string state, float seconds)
    {
        if (walking || animator == null || string.IsNullOrEmpty(state)) return;
        animator.CrossFadeInFixedTime(state, 0.15f, 0, 0f); // desde el principio, aunque ya lo este haciendo
        current = state;
        gestureEnd = Time.time + seconds;
    }

    /// <summary>Corta el gesto que este haciendo y vuelve a la base.</summary>
    public void CancelGesture()
    {
        if (!Gesturing) return;
        gestureEnd = -1f;
        Cross(baseState, 0.25f);
    }

    /// <summary>Giro (yaw) y cabeceo (pitch, positivo = hacia abajo) de la cabeza, en grados.</summary>
    public void SetLook(float yaw, float pitch)
    {
        lookYaw = yaw;
        lookPitch = pitch;
    }

    private void Cross(string state, float fade)
    {
        if (animator == null || current == state) return;
        animator.CrossFadeInFixedTime(state, fade, 0);
        current = state;
    }

    private void Update()
    {
        if (gestureEnd > 0f && Time.time >= gestureEnd)
        {
            gestureEnd = -1f;
            Cross(walking ? "Caminar" : baseState, 0.3f);
        }
    }

    private void LateUpdate()
    {
        if (head == null || (Mathf.Abs(lookYaw) < 0.01f && Mathf.Abs(lookPitch) < 0.01f)) return;
        Transform body = transform;
        head.rotation = Quaternion.AngleAxis(lookYaw, body.up) * Quaternion.AngleAxis(lookPitch, body.right) * head.rotation;
    }
}
