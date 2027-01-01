using UnityEngine;

/// <summary>
/// Prueba de estilo "foto": la tele del mostrador muestra el local, en vivo, desde la camara de seguridad.
/// Es el mismo local y el mismo momento. Pero no hay nadie: la camara no dibuja la capa de la gente.
///
/// No se avisa ni suena nada. El que mira la tele y despues mira alrededor, se da cuenta solo.
/// Inspiracion: Lost Highway (David Lynch, 1997) y Caché (Michael Haneke, 2005): el video de tu propia casa.
///
/// Para que cueste poco, dibuja pocas veces por segundo, como las camaras de verdad.
/// </summary>
public class ClosedCircuit : MonoBehaviour
{
    [SerializeField] private Camera eye;
    [SerializeField] private Renderer screen;
    [SerializeField] private Light glow;
    [SerializeField] private float framesPerSecond = 10f;

    private RenderTexture picture;
    private float next, baseGlow;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Camera cam, Renderer tube, Light light) { eye = cam; screen = tube; glow = light; }

    private void Start()
    {
        picture = new RenderTexture(320, 240, 16) { name = "Circuito", filterMode = FilterMode.Bilinear };
        eye.targetTexture = picture;
        eye.enabled = false;                                  // la dibujamos a mano, cuando toca
        var block = new MaterialPropertyBlock();
        screen.GetPropertyBlock(block);
        block.SetTexture("_BaseMap", picture); block.SetTexture("_EmissionMap", picture);
        screen.SetPropertyBlock(block);
        if (glow != null) baseGlow = glow.intensity;
    }

    private void Update()
    {
        if (glow != null) glow.intensity = baseGlow * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 7f, 0.3f));
        if (Time.time < next) return;
        next = Time.time + 1f / framesPerSecond;
        eye.enabled = true;                                   // un solo cuadro: LateUpdate del siguiente la apaga
        on = Time.frameCount;
    }

    private int on = -1;
    private void LateUpdate() { if (on >= 0 && Time.frameCount > on) { eye.enabled = false; on = -1; } }

    private void OnDestroy() { if (picture != null) picture.Release(); }
}
