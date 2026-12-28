using UnityEngine;

/// <summary>
/// Paso 78: el agua de la pileta. La textura (negra con reflejos claros) se corre despacio en un
/// ocho, para que parezca que el agua se mueve sola sin viento, y la superficie sube y baja un
/// centimetro. Va en la malla del agua. Lo arma AtmosphereBuilder.BuildingPool.cs.
/// </summary>
public class PoolWater : MonoBehaviour
{
    [SerializeField] private Vector2 drift = new Vector2(0.018f, 0.011f); // cuanto se corre por segundo
    [SerializeField] private float sway = 0.06f;                         // el ocho
    [SerializeField] private float bob = 0.01f;

    private Material water;
    private Vector3 basePos;

    private void Start()
    {
        var r = GetComponent<Renderer>();
        if (r != null) water = r.material;    // una copia: no toca el .mat del proyecto
        basePos = transform.localPosition;
    }

    private void Update()
    {
        float t = Time.time;
        if (water != null)
        {
            Vector2 offset = drift * t + new Vector2(Mathf.Sin(t * 0.21f), Mathf.Sin(t * 0.42f) * 0.5f) * sway;
            water.SetTextureOffset("_BaseMap", offset);
        }
        transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t * 0.7f) * bob);
    }
}
