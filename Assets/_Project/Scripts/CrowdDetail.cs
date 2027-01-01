using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso 91: las cejas, las pestanas y los ojos de cada persona son tres objetos aparte, y a quince metros no se ven. Con 106
/// personas son mas de 300 objetos que la placa dibuja para nada. Aca se apagan de lejos y vuelven al acercarse.
/// Lo mismo con la sombra del sol: es dibujar a cada persona de nuevo, hasta cuatro veces. De lejos alcanza con la mancha
/// suave que tienen en los pies, y de noche el sol ya casi no hace sombra.
/// Revisa unas pocas personas por cuadro. Va en el objeto "Gente".
/// </summary>
public class CrowdDetail : MonoBehaviour
{
    [SerializeField] private float near = 12f;
    [Tooltip("Margen para que no prenda y apague justo en el borde.")]
    [SerializeField] private float margin = 1.5f;
    [SerializeField] private int perFrame = 22;
    [Tooltip("Hasta cuantos metros hacen sombra con el sol.")]
    [SerializeField] private float shadowNear = 13f;
    [Tooltip("Con el sol mas bajo que esto, la gente no hace sombra.")]
    [SerializeField] private float shadowSun = 0.25f;

    private class Face { public Transform body; public List<Renderer> parts = new List<Renderer>(), casters = new List<Renderer>(); public bool on = true, shadow = true; }
    private readonly List<Face> faces = new List<Face>();
    private Transform cam;
    private int next;

    private void Start()
    {
        cam = Camera.main != null ? Camera.main.transform : null;
        foreach (Animator a in FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var f = new Face { body = a.transform };
            foreach (SkinnedMeshRenderer r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string m = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                if (r.enabled && (m.Contains("eyebrow") || m.Contains("eyelashes") || m.Contains("ojos"))) f.parts.Add(r);
                else if (r.enabled && r.shadowCastingMode != ShadowCastingMode.Off) f.casters.Add(r);
            }
            if (f.parts.Count > 0 || f.casters.Count > 0) faces.Add(f);
        }
    }

    private void Update()
    {
        if (cam == null || faces.Count == 0) return;
        bool day = RenderSettings.sun == null || RenderSettings.sun.intensity > shadowSun;
        for (int i = 0; i < perFrame; i++)
        {
            Face f = faces[next]; next = (next + 1) % faces.Count;
            if (f.body == null) continue;
            float d = (f.body.position - cam.position).sqrMagnitude, far = f.on ? near + margin : near;
            float reach = f.shadow ? shadowNear + margin : shadowNear; bool cast = day && d < reach * reach;
            if (cast != f.shadow) { f.shadow = cast; foreach (Renderer r in f.casters) if (r != null) r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            bool want = d < far * far;
            if (want == f.on) continue;
            f.on = want;
            foreach (Renderer r in f.parts) if (r != null) r.enabled = want;
        }
    }
}
