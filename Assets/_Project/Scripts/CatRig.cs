using UnityEngine;

/// <summary>
/// Paso 41: el gato con esqueleto (Manchas, hecho en Blender: Models/Gato/Gato.fbx). Lo usan
/// LeadingCat (los gatos de la feria) y FairEchoes (el de la salida y el de la cornisa).
///
/// Animaciones (Animator "Gato"): Sentado (en loop, respira y mueve la cola), Maullar (levanta la
/// cabeza), Levantarse y Trotar (en loop; su velocidad sigue a la del gato).
///
/// La cabeza puede seguir a algo (el jugador): se gira encima de la animacion, en LateUpdate.
///
/// Va en la raiz del prefab "Gato" (Prefabs/Gato.prefab). Lo arma Callejones > Feria de dia.
/// </summary>
public class CatRig : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("El hueso de la cabeza (Cabeza).")]
    [SerializeField] private Transform head;
    [SerializeField] private SkinnedMeshRenderer body;

    [Header("Trote")]
    [Tooltip("Metros por segundo a los que el trote se ve bien, con escala 1. Mas rapido = patas mas rapidas.")]
    [SerializeField] private float trotSpeed = 0.75f;

    [Header("Mirar")]
    [Tooltip("Cuanto puede girar la cabeza hacia los costados (grados).")]
    [SerializeField] private float maxLookYaw = 70f;
    [Tooltip("Cuanto puede levantar o bajar la cabeza (grados).")]
    [SerializeField] private float maxLookPitch = 25f;

    private static readonly int SpeedParam = Animator.StringToHash("Velocidad");
    private static readonly int SitState = Animator.StringToHash("Sentado");
    private static readonly int MeowState = Animator.StringToHash("Maullar");
    private static readonly int StandState = Animator.StringToHash("Levantarse");

    private Transform lookTarget;
    private float yaw, pitch;
    private bool walking;

    public Transform Head => head;
    public bool Walking => walking;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Animator anim, Transform headBone, SkinnedMeshRenderer mesh)
    {
        animator = anim; head = headBone; body = mesh;
    }

    /// <summary>Cambia el material (el de noche tiene los ojos que brillan).</summary>
    public void SetMaterial(Material m)
    {
        if (body != null && m != null) body.sharedMaterial = m;
    }

    private void OnEnable()
    {
        walking = false;
        yaw = pitch = 0f;
        if (animator != null) animator.Play(SitState, 0, Random.value);
    }

    /// <summary>Sentado otra vez (si estaba caminando).</summary>
    public void Sit()
    {
        walking = false;
        if (animator != null) animator.CrossFadeInFixedTime(SitState, 0.25f);
    }

    /// <summary>Maulla (levanta la cabeza). Solo sentado.</summary>
    public void Meow()
    {
        if (animator == null || walking) return;
        if (animator.IsInTransition(0)) return;
        animator.CrossFadeInFixedTime(MeowState, 0.08f);
    }

    /// <summary>Se levanta y trota. speed: metros por segundo a los que se mueve (en el mundo).</summary>
    public void Walk(float speed)
    {
        if (animator == null) return;
        float scale = Mathf.Max(0.01f, transform.lossyScale.x);
        animator.SetFloat(SpeedParam, Mathf.Clamp(speed / (trotSpeed * scale), 0.3f, 3f));
        if (walking) return;
        walking = true;
        animator.CrossFadeInFixedTime(StandState, 0.08f);
    }

    /// <summary>La cabeza sigue a target (null: mira al frente).</summary>
    public void LookAt(Transform target) => lookTarget = target;

    private void LateUpdate()
    {
        if (head == null) return;
        float wantYaw = 0f, wantPitch = 0f;
        if (lookTarget != null && !walking)
        {
            Vector3 to = lookTarget.position - head.position;
            Vector3 local = transform.InverseTransformDirection(to);
            float flat = new Vector2(local.x, local.z).magnitude;
            wantYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            // detras del gato: no se tuerce, vuelve al frente
            if (Mathf.Abs(wantYaw) > maxLookYaw + 40f) wantYaw = 0f;
            wantYaw = Mathf.Clamp(wantYaw, -maxLookYaw, maxLookYaw);
            wantPitch = Mathf.Clamp(-Mathf.Atan2(local.y, flat) * Mathf.Rad2Deg, -maxLookPitch, maxLookPitch);
        }
        float k = 1f - Mathf.Exp(-5f * Time.deltaTime);
        yaw = Mathf.Lerp(yaw, wantYaw, k);
        pitch = Mathf.Lerp(pitch, wantPitch, k);
        // encima de la pose animada: primero girar (eje vertical del gato), despues inclinar
        head.rotation = Quaternion.AngleAxis(yaw, transform.up) * Quaternion.AngleAxis(pitch, transform.right) * head.rotation;
    }
}
