using UnityEngine;

/// <summary>
/// Paso 53: para la vitrina de la gente nueva (Callejones > Gente nueva). Hace su animacion y,
/// si es un gesto que termina (senalar, saludar), lo repite cada tantos segundos.
/// Es solo para mirar las personas; el juego no lo usa.
/// </summary>
public class VitrinaGesto : MonoBehaviour
{
    [SerializeField] private string state = "Quieto";
    [SerializeField] private float every = 4f;

    private Animator animator;
    private float next;

    public void Setup(string stateName) => state = stateName;

    private void Start()
    {
        animator = GetComponent<Animator>();
        if (animator != null) animator.Play(state, 0, Random.value);
        next = Time.time + every;
    }

    private void Update()
    {
        if (animator == null || Time.time < next) return;
        next = Time.time + every;
        if (state == "Senalar" || state == "Saludar") animator.CrossFadeInFixedTime(state, 0.2f, 0, 0f);
    }
}
