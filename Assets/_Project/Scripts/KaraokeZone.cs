using System.Collections;
using UnityEngine;

/// <summary>
/// Paso 79: el noraebang (karaoke coreano de subsuelo). Lo que pasa adentro:
///
/// 1. La sala 5, al fondo, tiene la puerta entreabierta y una cancion sonando. Desde el pasillo se
///    escucha ahogada (un filtro de graves); adentro, clara. En la pantalla corre la letra, linea por
///    linea, y a la mitad la cancion deja de ser cancion: las lineas son los mensajes de mama.
/// 2. Cuando entras a la sala 5, la musica se corta, la pantalla muestra el puntaje (100) y suena la
///    fanfarria. No hay nadie. Unos segundos despues empieza la misma cancion en la sala 2, atras tuyo,
///    con la puerta cerrada, y su pantalla arranca directo en las lineas de mama.
/// 3. La sala 4 esta sellada con cinta roja. Detras del vidrio esmerilado se mueve una sombra, lento
///    y a los tirones. Si te acercas a la puerta, golpea dos veces el vidrio y se queda quieta del
///    otro lado, mirando. Despues vuelve a caminar. Nunca sale.
/// 4. Al pasar frente a la sala 6, adentro suena una pandereta, una vez.
///
/// Inspiracion: Kairo (Kiyoshi Kurosawa, 2001): las habitaciones selladas con cinta roja y los
/// fantasmas que caminan como si se olvidaran de como se camina. Lo arma
/// AtmosphereBuilder.BuildingKaraoke.cs.
/// </summary>
public class KaraokeZone : MonoBehaviour
{
    [Header("Zona")]
    [SerializeField] private Vector3 zoneSize = new Vector3(10f, 4f, 25f);   // centrada en este objeto
    [SerializeField] private AudioSource ambience;

    [Header("La sala 5 (la cancion)")]
    [SerializeField] private Bounds songRoom;                 // en el mundo
    [SerializeField] private AudioSource song;
    [SerializeField] private AudioLowPassFilter songFilter;
    [SerializeField] private Renderer songScreen;
    [SerializeField] private Material[] lyrics;               // linea * 3 + etapa (8 lineas, 3 etapas)
    [SerializeField] private Material scoreMat;
    [SerializeField] private AudioSource fanfare;
    [SerializeField] private float stageSeconds = 0.8f;       // 3 etapas = 2.4 s = un compas

    [Header("La sala 2 (la que sigue)")]
    [SerializeField] private AudioSource secondSong;
    [SerializeField] private Renderer secondScreen;

    [Header("La sala 4 (sellada)")]
    [SerializeField] private Transform shape;
    [SerializeField] private float shapeX;                    // por donde camina (x fija)...
    [SerializeField] private Vector2 shapeZ;                  // ...entre estas dos z
    [SerializeField] private Vector3 sealedDoor;              // el centro de la puerta (del lado del pasillo)
    [SerializeField] private AudioSource knock;

    [Header("La sala 6")]
    [SerializeField] private Vector3 tambourineDoor;
    [SerializeField] private AudioSource tambourine;

    private Transform player;
    private bool inside, songStarted, scored, secondStarted, knocked, tambourinePlayed;
    private float songStart, secondStart;
    private float shapeDir = 1f, shapePause, shapeFrozenUntil;
    private Vector3 frozenPos;
    private Quaternion frozenRot;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(Vector3 size, AudioSource amb, Bounds room5, AudioSource songSource, Renderer screen5, Material[] lines,
                      Material score, AudioSource fanfareSource, AudioSource song2, Renderer screen2)
    {
        zoneSize = size; ambience = amb; songRoom = room5; song = songSource;
        songFilter = song != null ? song.GetComponent<AudioLowPassFilter>() : null;
        songScreen = screen5; lyrics = lines; scoreMat = score; fanfare = fanfareSource;
        secondSong = song2; secondScreen = screen2;
    }

    /// <summary>Lo usa la herramienta de editor: la sala sellada y la pandereta.</summary>
    public void SetupRooms(Transform figure, float x, Vector2 zRange, Vector3 door4, AudioSource knockSound, Vector3 door6, AudioSource tambourineSound)
    {
        shape = figure; shapeX = x; shapeZ = zRange; sealedDoor = door4; knock = knockSound;
        tambourineDoor = door6; tambourine = tambourineSound;
    }

    private void Start()
    {
        var fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;
    }

    private void Update()
    {
        if (player == null) return;
        bool nowInside = new Bounds(transform.position, zoneSize).Contains(player.position);
        if (nowInside && !inside) Enter();
        if (!nowInside && inside) Leave();
        inside = nowInside;
        if (!inside) return;

        SongRoom();
        Shape();
        if (!tambourinePlayed && Vector3.Distance(Flat(player.position), Flat(tambourineDoor)) < 1.6f)
        {
            tambourinePlayed = true;
            if (tambourine != null) tambourine.Play();
        }
    }

    private void Enter()
    {
        if (ambience != null) ambience.Play();
        if (!songStarted && song != null)
        {
            songStarted = true;
            songStart = Time.time;
            song.Play();
        }
        else if (!scored && song != null) song.UnPause();
        if (secondStarted && secondSong != null) secondSong.UnPause();
    }

    private void Leave()
    {
        if (ambience != null) ambience.Stop();
        if (song != null) song.Pause();
        if (secondSong != null) secondSong.Pause();
    }

    // ------------------------------------------------------------------ las dos canciones

    private void SongRoom()
    {
        bool inRoom = songRoom.Contains(player.position);
        if (!scored)
        {
            ShowLyrics(songScreen, Time.time - songStart, 0);
            if (songFilter != null)                                  // ahogada desde el pasillo
                songFilter.cutoffFrequency = Mathf.Lerp(songFilter.cutoffFrequency, inRoom ? 22000f : 900f, Time.deltaTime * 4f);
            if (inRoom) StartCoroutine(Score());
        }
        if (secondStarted) ShowLyrics(secondScreen, Time.time - secondStart, 4);   // arranca en las de mama
    }

    private void ShowLyrics(Renderer screen, float t, int firstLine)
    {
        if (screen == null || lyrics == null || lyrics.Length == 0) return;
        int step = Mathf.FloorToInt(t / stageSeconds);
        int lines = lyrics.Length / 3;
        int line = (firstLine + step / 3) % lines;
        if (firstLine > 0 && line < firstLine) line = firstLine + (line % (lines - firstLine));
        Material m = lyrics[line * 3 + step % 3];
        if (screen.sharedMaterial != m) screen.sharedMaterial = m;
    }

    private IEnumerator Score()
    {
        scored = true;
        if (song != null) song.Stop();
        if (songScreen != null && scoreMat != null) songScreen.sharedMaterial = scoreMat;
        if (fanfare != null) fanfare.Play();
        yield return new WaitForSeconds(3.8f);
        ThoughtText.Show("No había nadie cantando.", 3f);
        yield return new WaitForSeconds(3f);
        if (secondSong != null && inside)
        {
            secondStarted = true;
            secondStart = Time.time;
            secondSong.Play();
        }
    }

    // ------------------------------------------------------------------ la sombra de la sala 4

    private void Shape()
    {
        if (shape == null) return;
        // si te acercas a la puerta sellada: dos golpes y se queda del otro lado del vidrio
        if (!knocked && Vector3.Distance(Flat(player.position), Flat(sealedDoor)) < 2.2f)
        {
            knocked = true;
            if (knock != null) knock.Play();
            shapeFrozenUntil = Time.time + 9f;
            float inward = Mathf.Sign(shapeX - sealedDoor.x);              // de la puerta hacia adentro de la sala
            Vector3 atDoor = new Vector3(sealedDoor.x + inward * 0.55f, shape.position.y, sealedDoor.z);
            frozenPos = atDoor;
            frozenRot = Quaternion.LookRotation(Vector3.Cross(Vector3.up, (Flat(sealedDoor) - Flat(atDoor)).normalized));
        }
        if (Time.time < shapeFrozenUntil)
        {
            // quieta del otro lado del vidrio, apenas balanceandose (se vuelve a poner cada frame:
            // en Unity 6 un objeto que se mueve una sola vez por codigo a veces no se redibuja)
            shape.SetPositionAndRotation(frozenPos, frozenRot * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.8f) * 2.5f));
            return;
        }

        // camina lento entre las dos paredes, con tirones: se para, da un paso de golpe, sigue
        if (shapePause > 0f) { shapePause -= Time.deltaTime; return; }
        float speed = 0.35f * (0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 0.7f, 0f));
        Vector3 p = shape.position;
        p.x = shapeX + Mathf.Sin(Time.time * 0.9f) * 0.08f;
        p.z += shapeDir * speed * Time.deltaTime;
        if (Random.value < 0.004f) { shapePause = Random.Range(0.6f, 2.2f); p.z += shapeDir * 0.22f; }   // el tiron
        if (p.z > shapeZ.y) { p.z = shapeZ.y; shapeDir = -1f; shapePause = 1.5f; }
        if (p.z < shapeZ.x) { p.z = shapeZ.x; shapeDir = 1f; shapePause = 1.5f; }
        // el modelo mira a -X con yaw 0: para mirar hacia donde camina, +90 o -90
        shape.SetPositionAndRotation(p, Quaternion.Euler(0f, shapeDir > 0f ? 90f : -90f, Mathf.Sin(Time.time * 1.3f) * 4f));
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.9f, 0.4f, 0.9f, 0.4f);
        Gizmos.DrawWireCube(transform.position, zoneSize);
        Gizmos.DrawWireCube(songRoom.center, songRoom.size);
    }
}
