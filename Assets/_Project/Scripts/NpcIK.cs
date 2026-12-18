using UnityEngine;

/// <summary>
/// Paso 61: las manos y la mirada de una persona del edificio, por IK (cinematica inversa).
/// Va en el mismo objeto que el Animator (el "Modelo" de la persona): Unity llama a
/// OnAnimatorIK despues de la animacion, y aca se le dice donde poner cada mano y adonde mirar.
/// Lo agrega BuildingNPC solo; los valores los pone BuildingNPC en cada cuadro.
///
/// Para que funcione, la capa del controlador tiene que tener "IK Pass" prendido (lo prende
/// AtmosphereBuilder.BuildingLife.cs en GenteNueva.controller).
/// </summary>
[RequireComponent(typeof(Animator))]
public class NpcIK : MonoBehaviour
{
    public Vector3 right, left, look;
    public float rightW, leftW, lookW;

    private Animator animator;

    private void Awake() => animator = GetComponent<Animator>();

    private void OnAnimatorIK(int layer)
    {
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, rightW);
        animator.SetIKPosition(AvatarIKGoal.RightHand, right);
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, leftW);
        animator.SetIKPosition(AvatarIKGoal.LeftHand, left);
        // cuerpo apenas, cabeza casi toda, ojos no (los modelos PS1 no tienen), y un limite de giro
        animator.SetLookAtWeight(lookW, 0.15f, 0.9f, 0f, 0.55f);
        animator.SetLookAtPosition(look);
    }
}
