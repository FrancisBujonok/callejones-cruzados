using UnityEngine;

/// <summary>
/// Paso 57 (capitulo 3, prototipo): la escalera que no te deja bajar del 5.
///
/// En el descanso entre el 3F y el 5F, si el jugador viene bajando (pasa de la mitad de la escalera
/// que baja a la que sigue bajando, o sea cruza 'crossX' hacia +X), se lo sube un piso entero
/// (+3 m) sin que se note: el descanso de arriba es identico, asi que sigue bajando... y llega al
/// 5F otra vez. Idea tomada de The Exit 8 y de P.T. (el mismo pasillo que vuelve).
///
/// Pasa 'loops' veces. A la siguiente lo deja bajar, y avisa a BuildingDirector (OnReveal): ahi
/// el 3F pasa a ser el 4F.
///
/// Para que no se note, la caja de la escalera no tiene ventanas ni carteles por dentro, y la luz
/// y el zumbido del tubo son iguales en todos los descansos. Lo arma AtmosphereBuilder.Building.cs.
/// </summary>
public class StairLoop : MonoBehaviour
{
    [Tooltip("La caja del descanso (en el mundo) donde puede pasar el salto.")]
    [SerializeField] private Vector3 areaMin = new Vector3(3f, 8f, 14.4f);
    [SerializeField] private Vector3 areaMax = new Vector3(6f, 9.8f, 16f);
    [Tooltip("Si el jugador cruza este X hacia +X adentro de la caja, viene bajando.")]
    [SerializeField] private float crossX = 4.5f;
    [Tooltip("Cuanto se lo sube (un piso).")]
    [SerializeField] private float shift = 3f;
    [Tooltip("Cuantas veces vuelve al 5F antes de dejarlo bajar.")]
    [SerializeField] private int loops = 2;
    [SerializeField] private BuildingDirector director;

    private Transform player;
    private CharacterController body;
    private float prevX;
    private bool wasInside;
    private int done;
    private bool revealed;

    public int Done => done;

    public void Setup(Vector3 min, Vector3 max, float cross, float up, int count, BuildingDirector d)
    {
        areaMin = min; areaMax = max; crossX = cross; shift = up; loops = count; director = d;
    }

    private void Start()
    {
        var c = FindFirstObjectByType<FirstPersonController>();
        if (c != null) { player = c.transform; body = c.GetComponent<CharacterController>(); }
        if (player != null) prevX = player.position.x;
    }

    private void LateUpdate()
    {
        if (player == null) return;
        Vector3 p = player.position;
        bool inside = p.x >= areaMin.x && p.x <= areaMax.x && p.y >= areaMin.y && p.y <= areaMax.y &&
                      p.z >= areaMin.z && p.z <= areaMax.z;

        if (inside && wasInside && prevX < crossX && p.x >= crossX)
        {
            if (done < loops)
            {
                // El salto: se apaga el CharacterController un instante para poder moverlo.
                if (body != null) body.enabled = false;
                player.position = p + Vector3.up * shift;
                if (body != null) body.enabled = true;
                done++;
                if (director != null) director.OnLooped(done);
                inside = false;
            }
            else if (!revealed)
            {
                revealed = true;
                if (director != null) director.OnReveal();
            }
        }
        prevX = player.position.x;
        wasInside = inside;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.5f);
        Gizmos.DrawWireCube((areaMin + areaMax) * 0.5f, areaMax - areaMin);
    }
}
