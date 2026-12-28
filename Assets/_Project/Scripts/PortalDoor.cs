using UnityEngine;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 68: una puerta que da a otro lugar.
///
/// Con E cerca, la hoja se abre hacia el jugador y en el hueco aparece el lugar de destino: una
/// segunda camara mira desde la puerta de destino, con la misma posicion relativa que tu camara
/// respecto de esta puerta, y su imagen se dibuja en el hueco (shader Callejones/Portal). Cuando tu
/// camara llega al hueco, PortalDoor te mueve al otro lado sin corte: quedas parado frente a la puerta
/// de destino, que esta cerrada detras tuyo. El destino lo elige PortalNetwork al abrir.
///
/// Marcos:
/// - 'frame': en el centro del hueco, a la altura del piso. Su +Z apunta HACIA ADENTRO de la puerta
///   (la direccion en que el jugador la cruza).
/// - 'arrival': 0.8 m delante de la puerta, del lado de su lugar. Su +Z apunta HACIA AFUERA (la
///   direccion en que sale el que llega por esta puerta).
///
/// Es el portal clasico de Portal (Valve): camara relativa, plano de corte oblicuo y un salto
/// cuando la camara cruza el plano. Lo arma AtmosphereBuilder.BuildingPortals.cs.
/// </summary>
public class PortalDoor : MonoBehaviour
{
    [SerializeField] private Transform hinge;            // la hoja gira sobre esto
    [SerializeField] private float openAngle = -100f;    // hacia el jugador
    [SerializeField] private Transform frame;
    [SerializeField] private Transform arrival;
    [SerializeField] private Renderer view;              // el plano del hueco
    [SerializeField] private Material viewMaterial;      // con Callejones/Portal
    [SerializeField] private string place = "";          // "Callejones", "Feria"...
    [SerializeField] private float reach = 1.7f;
    [SerializeField] private AudioSource creak;

    public string Place => place;
    public Transform Arrival => arrival;
    public bool IsOpen { get; private set; }

    /// <summary>Paso 74: con llave (la 4B del final, cuando ya llegaste). E solo dice algo.</summary>
    public bool Locked { get; set; }
    [SerializeField] private string lockedLine = "No. Ya llegué.";

    /// <summary>Paso 78: cerrar o abrir con llave desde otro script, con lo que dice al probarla.</summary>
    public void SetLocked(bool locked, string line)
    {
        Locked = locked;
        if (!string.IsNullOrEmpty(line)) lockedLine = line;
    }

    /// <summary>Paso 80: si tiene, la puerta da siempre a esta (la escalera de la azotea que vuelve
    /// a la azotea). null = la elige PortalNetwork, como siempre.</summary>
    public void SetFixedTarget(PortalDoor door) => fixedTarget = door;
    private PortalDoor fixedTarget;

    /// <summary>Paso 78: a donde da ahora (null si esta cerrada). PoolZone lo usa para el clima.</summary>
    public PortalDoor Target => IsOpen ? target : null;

    private PortalNetwork network;
    private PortalDoor target;
    private Transform player;
    private CharacterController body;
    private Camera mainCam;
    private Camera portalCam;
    private RenderTexture rt;
    private Material viewInstance;
    private Quaternion closedRot;
    private float lastSide = -1f;
    private bool moving;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Transform leafHinge, float angle, Transform doorFrame, Transform arrivalFrame, Renderer viewPlane, Material mat, string placeName, AudioSource sound)
    {
        hinge = leafHinge; openAngle = angle; frame = doorFrame; arrival = arrivalFrame;
        view = viewPlane; viewMaterial = mat; place = placeName; creak = sound;
    }

    private void Start()
    {
        network = FindAnyObjectByType<PortalNetwork>();
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) { player = fpc.transform; body = fpc.GetComponent<CharacterController>(); }
        mainCam = Camera.main;
        if (hinge != null) closedRot = hinge.localRotation;
        if (view != null) view.enabled = false;
    }

    private void Update()
    {
        if (player == null || moving) return;
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;
        Vector3 local = frame.InverseTransformPoint(player.position);
        bool near = local.z < 0f && local.z > -reach && Mathf.Abs(local.x) < 1.2f;
        if (near && UsePressed())
        {
            if (!IsOpen && Locked) ThoughtText.Show(lockedLine, 2.6f);   // Paso 74
            else if (!IsOpen) Open(); else StartCoroutine(Swing(false));
        }
    }

    private void LateUpdate()
    {
        if (!IsOpen || mainCam == null || target == null) return;
        // 1. la camara del portal, en el mismo lugar relativo, del otro lado
        Transform cam = mainCam.transform;
        portalCam.transform.SetPositionAndRotation(Map(cam.position), MapRotation(cam.rotation));
        portalCam.fieldOfView = mainCam.fieldOfView;
        SetObliqueClip();

        // 2. el salto: cuando tu camara llega al hueco (un poco antes, para que no corte el plano)
        Vector3 local = frame.InverseTransformPoint(cam.position);
        float side = local.z;
        bool inFrame = Mathf.Abs(local.x) < 0.55f && local.y > 0f && local.y < 2.1f;
        if (lastSide <= -0.35f && side > -0.35f && inFrame) Cross();
        lastSide = side;
    }

    /// <summary>Abre: elige el destino, prende la camara del portal y gira la hoja.</summary>
    public void Open()
    {
        if (network == null) return;
        target = fixedTarget != null ? fixedTarget : network.Pick(this);   // Paso 80
        if (target == null) return;
        EnsureCamera();
        IsOpen = true;
        lastSide = -10f;
        portalCam.enabled = true;
        view.enabled = true;
        if (creak != null) creak.Play();
        StartCoroutine(Swing(true));
    }

    private System.Collections.IEnumerator Swing(bool open)
    {
        moving = true;
        Collider col = hinge.GetComponentInChildren<Collider>();
        if (col != null) col.enabled = false;
        Quaternion from = hinge.localRotation, to = open ? closedRot * Quaternion.Euler(0f, openAngle, 0f) : closedRot;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            hinge.localRotation = Quaternion.Slerp(from, to, t * t * (3f - 2f * t));
            yield return null;
        }
        hinge.localRotation = to;
        if (col != null) col.enabled = true;
        if (!open) CloseNow();
        moving = false;
    }

    /// <summary>Cierra de golpe y apaga el portal (cuando el jugador ya cruzo, o al cerrarla).</summary>
    public void CloseNow()
    {
        StopAllCoroutines();
        moving = false;
        IsOpen = false;
        if (hinge != null) hinge.localRotation = closedRot;
        Collider col = hinge != null ? hinge.GetComponentInChildren<Collider>() : null;
        if (col != null) col.enabled = true;
        if (portalCam != null) portalCam.enabled = false;
        if (view != null) view.enabled = false;
    }

    private void Cross()
    {
        PortalDoor to = target;
        Vector3 pos = Map(player.position);
        float yaw = MapRotation(player.rotation).eulerAngles.y;
        if (body != null) body.enabled = false;
        player.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        if (body != null) body.enabled = true;
        Physics.SyncTransforms();
        CloseNow();
        network.Arrived(to);
        TubeReact.Pulse(pos, 9f, TubeReact.Kind.Blink, 0.35f);   // Paso 72: al llegar, los tubos de ahi tiemblan
    }

    private Vector3 Map(Vector3 p) => target.Arrival.TransformPoint(frame.InverseTransformPoint(p));
    private Quaternion MapRotation(Quaternion r) => target.Arrival.rotation * Quaternion.Inverse(frame.rotation) * r;

    /// <summary>Corta todo lo que esta entre la camara del portal y la puerta de destino.</summary>
    private void SetObliqueClip()
    {
        Transform plane = target.Arrival;
        Matrix4x4 w2c = portalCam.worldToCameraMatrix;
        Vector3 camPos = w2c.MultiplyPoint(plane.position);
        Vector3 camNormal = w2c.MultiplyVector(plane.forward); // la camara esta detras del plano: la normal se aleja de ella
        float dist = -Vector3.Dot(camPos, camNormal);
        portalCam.projectionMatrix = mainCam.projectionMatrix;
        if (Mathf.Abs(dist) > 0.2f)
            portalCam.projectionMatrix = mainCam.CalculateObliqueMatrix(new Vector4(camNormal.x, camNormal.y, camNormal.z, dist));
    }

    private void EnsureCamera()
    {
        int w = Mathf.Max(64, Mathf.RoundToInt(Screen.width * RenderScale()));
        int h = Mathf.Max(64, Mathf.RoundToInt(Screen.height * RenderScale()));
        if (rt == null || rt.width != w || rt.height != h)
        {
            if (rt != null) rt.Release();
            rt = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, name = "Portal_" + name };
            if (viewInstance == null) viewInstance = new Material(viewMaterial);
            viewInstance.SetTexture("_MainTex", rt);
            view.sharedMaterial = viewInstance;
        }
        if (portalCam == null)
        {
            var go = new GameObject("CamaraPortal_" + name);
            portalCam = go.AddComponent<Camera>();
            portalCam.CopyFrom(mainCam);
            portalCam.depth = mainCam.depth - 1f;
            var data = portalCam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; // el post lo pone la camara principal, sobre toda la imagen
            data.antialiasing = AntialiasingMode.None;
        }
        portalCam.targetTexture = rt;
    }

    private static float RenderScale()
    {
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        return urp != null ? urp.renderScale : 1f;
    }

    private void OnDestroy()
    {
        if (rt != null) rt.Release();
    }

#if ENABLE_INPUT_SYSTEM
    private static bool UsePressed() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
    private static bool UsePressed() => Input.GetKeyDown(KeyCode.E);
#endif
}
