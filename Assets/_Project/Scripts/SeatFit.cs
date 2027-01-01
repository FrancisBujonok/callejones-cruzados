using UnityEngine;

/// <summary>
/// Paso 91: el que esta sentado queda ARRIBA del asiento. Todos usan la misma animacion "Sentado", pero cada cuerpo tiene su
/// tamano: una senora bajita quedaba con el banco atravesandole las piernas. Una vez, al empezar, se mide a que altura quedo la
/// cadera y se sube o baja a la persona lo que falte.
/// La altura del asiento la busca la herramienta de editor. Lo agrega Callejones > Estilo foto > Capitulo 1 - 1.
/// </summary>
public class SeatFit : MonoBehaviour
{
    [Tooltip("Altura de la tabla del asiento, en el mundo.")]
    [SerializeField] private float seatTop;
    [Tooltip("De la tabla al hueso de la cadera, con escala 1.")]
    [SerializeField] private float hipAbove = 0.115f;

    private int frames;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(float top) => seatTop = top;

    private void LateUpdate()
    {
        if (++frames < 4) return;                     // que la animacion ya este puesta
        enabled = false;
        Animator a = GetComponentInChildren<Animator>();
        Transform hips = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Hips) : null;
        if (hips == null) return;
        float off = seatTop + hipAbove * transform.lossyScale.y - hips.position.y;
        if (Mathf.Abs(off) > 0.25f) return;
        transform.position += Vector3.up * off;
        CounterHands hands = GetComponentInChildren<CounterHands>(); if (hands != null) hands.Shift(Vector3.up * off);
    }
}
