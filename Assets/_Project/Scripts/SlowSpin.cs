using UnityEngine;

/// <summary>Paso 89: da vueltas despacio alrededor de su centro (el pececito de la feria). Cada tanto se apura.</summary>
public class SlowSpin : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 34f;

    private void Update()
    {
        float hurry = Mathf.PerlinNoise(Time.time * 0.35f, 4f);           // de 0 a 1, sin saltos
        transform.Rotate(0f, degreesPerSecond * Mathf.Lerp(0.3f, 2f, hurry * hurry) * Time.deltaTime, 0f, Space.World);
    }
}
