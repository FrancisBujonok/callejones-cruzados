using UnityEngine;

/// <summary>
/// Paso 91: el agua de la pileta de los peces. La textura trae las rayitas de luz ya dibujadas; aca se la corre muy despacio y
/// con un vaiven, y parece que el agua se mueve. Va en el objeto "Agua" del puesto. Lo agrega Callejones > Estilo foto >
/// Capitulo 1 - 1.
/// </summary>
public class WaterDrift : MonoBehaviour
{
    [Tooltip("Cuanto se corre por segundo (1 = la textura entera).")]
    [SerializeField] private Vector2 drift = new Vector2(0.006f, 0.004f);
    [SerializeField] private float sway = 0.012f;

    private static readonly int MapST = Shader.PropertyToID("_BaseMap_ST");
    private Renderer water; private MaterialPropertyBlock block; private Vector2 scale;

    private void Start() { water = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); scale = water.sharedMaterial.GetTextureScale("_BaseMap"); }

    private void Update()
    {
        if (!water.isVisible) return;
        float t = Time.time;
        block.SetVector(MapST, new Vector4(scale.x, scale.y, drift.x * t + sway * Mathf.Sin(t * 0.7f), drift.y * t + sway * Mathf.Sin(t * 0.53f + 1f)));
        water.SetPropertyBlock(block);
    }
}
