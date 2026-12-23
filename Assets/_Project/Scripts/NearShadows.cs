using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paso 71: las sombras de verdad, solo donde estas.
///
/// Que cada tubo del edificio haga sombra es carisimo: cada luz puntual con sombra dibuja la escena
/// seis veces, y con seis el juego caia a 4 cuadros por segundo (Paso 63). Este script le da sombra
/// solo a los dos tubos mas cercanos a la camara y se la saca a los demas. Como la luz que te toca
/// es siempre la de los tubos cercanos, parece que todos hacen sombra: las barandas, los marcos de
/// las puertas y vos mismo pasando bajo el tubo dibujan sombras en el piso.
///
/// Es el truco de Silent Hill 2 con la linterna (una sola luz con sombra, la que importa), pero con
/// los tubos del techo. Lo arma AtmosphereBuilder.BuildingTubes.cs.
/// </summary>
public class NearShadows : MonoBehaviour
{
    [SerializeField] private Light[] candidates;      // los tubos que pueden tener sombra
    [SerializeField] private int count = 2;           // cuantos a la vez
    [SerializeField] private float maxDistance = 9f;  // mas lejos que esto, ninguno
    [SerializeField] private float every = 0.2f;      // cada cuanto se recalcula (segundos)

    private float timer;
    private readonly List<Light> active = new List<Light>();

    public void Setup(Light[] lights) { candidates = lights; }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f || candidates == null) return;
        timer = every;
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 eye = cam.transform.position;

        // buscar los 'count' mas cercanos (prendidos y a menos de maxDistance)
        active.Clear();
        for (int n = 0; n < count; n++)
        {
            Light best = null; float bestD = maxDistance * maxDistance;
            foreach (Light l in candidates)
            {
                if (l == null || !l.isActiveAndEnabled || l.intensity < 0.05f || active.Contains(l)) continue;
                float d = (l.transform.position - eye).sqrMagnitude;
                if (d < bestD) { bestD = d; best = l; }
            }
            if (best != null) active.Add(best);
        }
        foreach (Light l in candidates)
        {
            if (l == null) continue;
            bool on = active.Contains(l);
            l.shadows = on ? LightShadows.Soft : LightShadows.None;
            if (on) { l.shadowStrength = 0.85f; l.shadowNearPlane = 0.1f; }
        }
    }
}
