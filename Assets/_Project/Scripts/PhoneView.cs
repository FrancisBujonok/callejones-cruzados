using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Paso 54: el celular en la mano (Q), con el chat de mamá (MamaChat). Idea de Fears to Fathom: el
/// celular se saca y se guarda en primera persona, y los mensajes llegan después de que pasan cosas.
///
/// - Q lo saca y lo guarda (Esc también lo guarda, sin pausar). Mientras está en la mano el jugador no
///   camina, pero puede mirar.
/// - W/S (o las flechas) eligen la respuesta; clic o Espacio la manda. La rueda del mouse sube y baja
///   por la conversación.
/// - Con el celular guardado, un mensaje nuevo suena (vibra) y aparece un aviso abajo a la izquierda.
///
/// Se dibuja en su propio Canvas en "Screen Space - Overlay", a la resolución de la pantalla: las
/// letras quedan nítidas aunque el juego se vea a 240 líneas (y aunque el texto esté en Retro).
/// El Canvas mide 1280 x 720 de referencia, como el prototipo del canvas de diseño.
///
/// Toda la parte visual se arma acá al empezar (Build). Va en el objeto "Celular".
/// Lo arma Callejones > Feria de dia (capitulo 1) (AtmosphereBuilder.Phone.cs), y en los callejones
/// Callejones > Ecos de la feria (capitulo 2). Se da cuenta solo de en que capitulo esta: si en la
/// escena hay un reloj de la feria (FairClock) es el 1; si no, el 2.
/// </summary>
public class PhoneView : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    /// <summary>Paso 57: los mensajes los maneja otro script (BuildingDirector, capitulo 3).</summary>
    public static bool ExternalEvents;
    /// <summary>Paso 57: otra hora para el celular (capitulo 3).</summary>
    public static System.Func<string> ClockOverride;
    /// <summary>El cuadro en que se guardó: ese Esc no tiene que pausar (lo mira GameFlow).</summary>
    public static int ClosedFrame { get; private set; } = -1;

    [Header("Letras")]
    [SerializeField] private TMP_FontAsset sans;
    [SerializeField] private TMP_FontAsset sansBold;
    [SerializeField] private TMP_FontAsset mono;

    [Header("Imágenes (Textures/UI/UI_Cel_*)")]
    [SerializeField] private Sprite body;        // la carcasa renderizada en Blender
    [SerializeField] private Sprite screenShape; // pantalla redondeada (9-slice)
    [SerializeField] private Sprite bubbleHers, bubbleMine, rounded, circle, glare, shadow;

    [Header("Sonidos")]
    [SerializeField] private AudioClip messageClip;
    [SerializeField] private AudioClip sendClip;
    [SerializeField] private AudioClip notSentClip;
    [SerializeField] private AudioClip takeOutClip;
    [SerializeField] private AudioClip putAwayClip;

    [Header("Juego")]
    [SerializeField] private FirstPersonController controller;
    [Tooltip("Segundos que tarda en llegar el mensaje despues de cada evento.")]
    [SerializeField] private float showDelay = 10f, nightDelay = 6f, oddDelay = 4f;
    [Tooltip("FairClock.Dusk a partir del cual mamá manda el mensaje de la noche.")]
    [SerializeField] private float nightAt = 0.6f;
    [Tooltip("Lo raro de la feria (FairUnease) a partir del cual ya no sale nada.")]
    [SerializeField] private float oddAt = 0.6f;
    [Header("Capitulo 2 (los callejones)")]
    [Tooltip("Segundos en los callejones antes de que mamá pregunte por el departamento.")]
    [SerializeField] private float lateAfter = 25f;
    [Tooltip("Cambios del laberinto descubiertos para el mensaje de 'si te perdés'.")]
    [SerializeField] private int changesForMessage = 1;
    [Tooltip("Miedo (0 a 1) para el mensaje de la dirección.")]
    [SerializeField] private float fearForMessage = 0.55f;
    [Tooltip("Segundos que tarda en llegar cada mensaje despues del evento.")]
    [SerializeField] private float chapter2Delay = 6f;

    [Tooltip("Segundos de partida antes de mostrar el recordatorio '[Q] Celular · 1 sin leer'.")]
    [SerializeField] private float idleAfter = 16f;

    // ---------------------------------------------------------------- colores del prototipo
    private static readonly Color Ink = Hex("#ECE6DA"), InkBright = Hex("#F2EDE4"), Dim = Hex("#8F897E"),
        Meta = Hex("#7E786E"), Bad = Hex("#D9826B"), Amber = Hex("#E0B062"), ScreenBg = Hex("#0E1014"),
        HersBg = Hex("#23272E"), MineBg = Hex("#34483C"), Line = Hex("#22252B"),
        ChoiceBg = Hex("#171A1F"), ChoiceLine = Hex("#2A2E35"), ChoiceOnBg = Hex("#2C3A31"), ChoiceOnLine = Hex("#6F9A7C");

    private const float PhoneW = 340f, PhoneH = 680f, Bezel = 12f;
    private const float ScreenW = PhoneW - 2f * Bezel, ScreenH = PhoneH - 2f * Bezel;

    private CanvasGroup group, toastGroup, hintGroup, idleGroup;
    private Image dim;
    private RectTransform phone, screen, chat, content, choicesBox;
    private TMP_Text clockText, signalText, lastSeen, toastHead, toastBody, idleText;
    private Image[] bars;
    private Image sepLine;
    private readonly List<GameObject> rows = new List<GameObject>();
    private readonly List<(Image outer, Image fill, TMP_Text text)> choiceViews = new List<(Image, Image, TMP_Text)>();
    private AudioSource audioSource;

    private float openAmount, scroll, maxScroll, toastUntil = -1f;
    // Capitulo 2: lo que se mira para mandar mensajes (se busca una vez al empezar).
    private static bool inFair = true;
    private static float chapter2Played; // segundos jugando en los callejones (sin contar el titulo ni la pausa)
    private ExitCondition exitCondition;
    private FearMeter fearMeter;
    private CorridorTreadmill treadmill;
    private int selected;
    private bool lockedByUs, dirty = true;

    /// <summary>Lo usa la herramienta de editor.</summary>
    public void Setup(TMP_FontAsset s, TMP_FontAsset sb, TMP_FontAsset m, Sprite[] sprites, AudioClip[] clips, FirstPersonController c)
    {
        sans = s; sansBold = sb; mono = m;
        body = sprites[0]; screenShape = sprites[1]; bubbleHers = sprites[2]; bubbleMine = sprites[3];
        rounded = sprites[4]; circle = sprites[5]; glare = sprites[6]; shadow = sprites[7];
        messageClip = clips[0]; sendClip = clips[1]; notSentClip = clips[2]; takeOutClip = clips[3]; putAwayClip = clips[4];
        controller = c;
    }

    // ================================================================ ciclo

    private void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.priority = 40;
        Build();
        IsOpen = false;
        inFair = FindFirstObjectByType<FairClock>() != null;
        chapter2Played = 0f;
        if (!inFair)
        {
            exitCondition = FindFirstObjectByType<ExitCondition>();
            fearMeter = FindFirstObjectByType<FearMeter>();
            treadmill = FindFirstObjectByType<CorridorTreadmill>();
        }
    }

    private void OnEnable()
    {
        MamaChat.Changed += MarkDirty;
        MamaChat.Arrived += OnArrived;
        MamaChat.SentSomething += OnSent;
    }

    private void OnDisable()
    {
        MamaChat.Changed -= MarkDirty;
        MamaChat.Arrived -= OnArrived;
        MamaChat.SentSomething -= OnSent;
        IsOpen = false;
    }

    private void MarkDirty() => dirty = true;

    private void Update()
    {
        bool playing = GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing;
        CheckEvents();
        MamaChat.Tick(IsOpen, Clock());

        if (playing)
        {
            if (IsOpen && (QPressed() || EscPressed())) Close();
            else if (!IsOpen && QPressed() && CanOpen()) Open();
        }
        else if (IsOpen) Close(silent: true);

        if (IsOpen) HandleChatInput();

        // Animacion: sube desde abajo, enderezandose un poco.
        openAmount = Mathf.MoveTowards(openAmount, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / 0.22f);
        float e = openAmount * openAmount * (3f - 2f * openAmount);
        phone.anchoredPosition = new Vector2(-320f, Mathf.Lerp(-PhoneH - 60f, 28f, e));
        phone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-11f, -3f, e));
        dim.color = new Color(0f, 0f, 0f, 0.45f * e);
        group.alpha = playing ? 1f : 0f;
        hintGroup.alpha = e;

        // El aviso de mensaje nuevo (con el celular guardado) y el recordatorio de lo que no leyó.
        bool toast = !IsOpen && Time.unscaledTime < toastUntil;
        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toast ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        // (no durante la tarjeta del capitulo: recien despues de que piensa en mamá, ArrivalThoughts)
        bool idle = !IsOpen && !toast && MamaChat.Unread > 0 && Time.timeSinceLevelLoad > idleAfter;
        idleGroup.alpha = Mathf.MoveTowards(idleGroup.alpha, idle ? 1f : 0f, Time.unscaledDeltaTime * 3f);

        if (dirty) Rebuild();
        RefreshStatus();
    }

    // ================================================================ abrir y cerrar

    private bool CanOpen()
    {
        // No en medio de un juego de puesto (ellos tambien frenan al jugador).
        return controller == null || !controller.MovementLocked;
    }

    private void Open()
    {
        IsOpen = true;
        selected = 0;
        scroll = 0f;
        toastUntil = -1f;
        MamaChat.MarkRead();
        if (controller != null) { controller.MovementLocked = true; lockedByUs = true; }
        Play(takeOutClip, 0.8f);
        dirty = true;
    }

    private void Close(bool silent = false)
    {
        IsOpen = false;
        ClosedFrame = Time.frameCount;
        if (lockedByUs && controller != null) controller.MovementLocked = false;
        lockedByUs = false;
        if (!silent) Play(putAwayClip, 0.7f);
    }

    private void HandleChatInput()
    {
        int count = MamaChat.Choices.Count;
        if (count > 0)
        {
            int before = selected;
            if (UpPressed()) selected = (selected + count - 1) % count;
            if (DownPressed()) selected = (selected + 1) % count;
            selected = Mathf.Clamp(selected, 0, count - 1);
            if (before != selected) PaintChoices();
            if (SendPressed())
            {
                string choice = MamaChat.Choices[selected];
                if (!MamaChat.Send(selected, Clock()))
                {
                    Close();
                    ThoughtText.Show("Después le contesto.", 3.2f);
                }
                else
                {
                    scroll = 0f;
                    if (choice == ".") ThoughtText.Show("Un punto. Para que sepa que estoy.", 3.5f);
                }
            }
        }
        float wheel = WheelDelta();
        if (Mathf.Abs(wheel) > 0.01f)
        {
            scroll = Mathf.Clamp(scroll + wheel * 40f, 0f, maxScroll);
            content.anchoredPosition = new Vector2(0f, -scroll);
        }
    }

    // ================================================================ eventos de la feria

    private void CheckEvents()
    {
        if (ExternalEvents) return;
        if (!inFair) { CheckChapter2(); return; }
        if (FairShow.Active) MamaChat.Trigger("show", showDelay);
        if (FairClock.Dusk >= nightAt) MamaChat.Trigger("noche", nightDelay);
        if (FairUnease.CurrentLevel >= oddAt) MamaChat.Trigger("raro", oddDelay);
    }

    /// <summary>Capitulo 2: mensajes de ejemplo por tiempo, cambios descubiertos, miedo y la salida.</summary>
    private void CheckChapter2()
    {
        if (GameFlow.Instance != null && GameFlow.Instance.Current != GameFlow.State.Playing) return;
        chapter2Played += Time.deltaTime;
        if (chapter2Played >= lateAfter) MamaChat.Trigger("c2_tarde", 0f);
        if (exitCondition != null && exitCondition.CountedDiscoveries >= changesForMessage) MamaChat.Trigger("c2_cambio", chapter2Delay);
        if (fearMeter != null && fearMeter.Normalized >= fearForMessage) MamaChat.Trigger("c2_miedo", chapter2Delay);
        if ((treadmill != null && treadmill.ExitPlaced) || (exitCondition != null && exitCondition.Done)) MamaChat.Trigger("c2_salida", 2f);
    }

    private void OnArrived(MamaChat.Message m)
    {
        Play(messageClip, 0.9f);
        if (!IsOpen)
        {
            toastHead.text = "MAMÁ · " + (string.IsNullOrEmpty(m.arrived) ? m.sent : m.arrived);
            toastBody.text = m.text;
            toastUntil = Time.unscaledTime + 7f;
        }
        else
        {
            MamaChat.MarkRead();
            selected = 0;
            scroll = 0f;
        }
    }

    private void OnSent(bool ok) => Play(ok ? sendClip : notSentClip, 0.7f);

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, volume);
    }

    /// <summary>
    /// La hora del celular. En la feria: 17:30 al llegar, 20:00 de noche (sigue a FairClock.Dusk).
    /// En los callejones: desde las 20:10, un minuto cada 20 segundos.
    /// </summary>
    public static string Clock()
    {
        if (ClockOverride != null) return ClockOverride();
        int minutes = inFair
            ? 17 * 60 + 30 + Mathf.RoundToInt(Mathf.Clamp01(FairClock.Dusk) * 150f)
            : 20 * 60 + 10 + Mathf.FloorToInt(chapter2Played / 20f);
        minutes %= 24 * 60;
        return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
    }

    // ================================================================ dibujar la conversacion

    private void RefreshStatus()
    {
        clockText.text = Clock();
        int level = MamaChat.FullSignal ? 4 : MamaChat.HasSignal ? (MamaChat.SignalUntil - Time.time > 12f ? 2 : 1) : 0;
        for (int i = 0; i < bars.Length; i++) bars[i].color = i < level ? Hex("#E8E2D6") : Hex("#3B3F46");
        signalText.text = level > 0 ? "" : "Sin señal";
    }

    private void Rebuild()
    {
        dirty = false;
        foreach (GameObject r in rows) Destroy(r);
        rows.Clear();
        lastSeen.text = "últ. vez hoy a las " + MamaChat.LastSeen();

        // 1) Las respuestas, abajo: su alto decide cuanto lugar queda para los mensajes.
        int count = MamaChat.Choices.Count;
        for (int i = 0; i < choiceViews.Count; i++) choiceViews[i].outer.gameObject.SetActive(false);
        float boxH;
        if (count > 0)
        {
            float y = 28f;
            for (int i = 0; i < count; i++)
            {
                var v = ChoiceView(i);
                v.outer.gameObject.SetActive(true);
                v.text.text = MamaChat.Choices[i];
                float h = Mathf.Max(44f, v.text.GetPreferredValues(MamaChat.Choices[i], ScreenW - 24f - 24f, 0f).y + 20f);
                Place((RectTransform)v.outer.transform, 12f, y, ScreenW - 24f, h);
                Place(v.text.rectTransform, 12f, 0f, ScreenW - 48f, h);
                y += h + 6f;
            }
            boxH = y + 10f;
            choicesTitle.gameObject.SetActive(true);
            nothing.gameObject.SetActive(false);
        }
        else
        {
            boxH = 52f;
            choicesTitle.gameObject.SetActive(false);
            nothing.gameObject.SetActive(true);
        }
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, count - 1));
        PaintChoices();
        Place(choicesBox, 0f, ScreenH - boxH, ScreenW, boxH);
        Place((RectTransform)sepLine.transform, 0f, ScreenH - boxH, ScreenW, 1f);

        float chatTop = 92f, chatH = ScreenH - boxH - chatTop;
        Place(chat, 0f, chatTop, ScreenW, chatH);

        // 2) Los mensajes, de abajo hacia arriba.
        float bottom = 12f; // distancia al borde de abajo del chat
        if (MamaChat.Typing)
        {
            TMP_Text t = Text(content, "Escribiendo", "Mamá está escribiendo…", 0, 0, 200, 18, 13f, Dim, sans, TextAlignmentOptions.Left);
            t.fontStyle = FontStyles.Italic;
            PlaceFromBottom(t.rectTransform, 16f, bottom, 200f, 18f);
            rows.Add(t.gameObject);
            bottom += 18f + 8f;
        }
        var list = MamaChat.Messages;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            bottom += AddRow(list[i], bottom) + 8f;
        }
        float contentH = bottom + 4f;
        maxScroll = Mathf.Max(0f, contentH - chatH);
        scroll = Mathf.Clamp(scroll, 0f, maxScroll);
        content.anchoredPosition = new Vector2(0f, -scroll);
    }

    /// <summary>Agrega un mensaje con su abajo a 'bottom' del chat. Devuelve el alto que ocupa.</summary>
    private float AddRow(MamaChat.Message m, float bottom)
    {
        if (m.kind == MamaChat.Kind.Day)
        {
            TMP_Text d = Text(content, "Dia", m.text, 0, 0, ScreenW, 22, 12f, Dim, sans, TextAlignmentOptions.Center);
            d.characterSpacing = 6f;
            PlaceFromBottom(d.rectTransform, 0f, bottom, ScreenW, 22f);
            rows.Add(d.gameObject);
            return 22f;
        }

        bool mine = m.kind == MamaChat.Kind.Mine;
        float maxText = (ScreenW - 24f) * 0.78f - 24f;
        var row = new GameObject(mine ? "Yo" : "Mama", typeof(RectTransform));
        row.transform.SetParent(content, false);
        rows.Add(row);

        // la hora (y el estado) abajo
        string meta;
        Color metaColor = Meta;
        if (!mine) meta = string.IsNullOrEmpty(m.arrived) ? m.sent : m.sent + " · llegó " + m.arrived;
        else
        {
            meta = m.sent + " · " + StatusText(m.status);
            if (m.status == MamaChat.Status.NotSent) metaColor = Bad;
        }
        TMP_Text metaText = Text(row.transform, "Hora", meta, 0, 0, ScreenW - 32f, 14, 11f, metaColor, mono,
            mine ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);

        TMP_Text body = Text(row.transform, "Texto", m.text, 0, 0, maxText, 20, 15.5f,
            mine ? Hex("#EEF0E6") : Hex("#EEE8DC"), sans, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.lineSpacing = 4f;
        // Se mide como queda de verdad: con el ancho maximo, cuanto ocupa la linea mas larga.
        body.rectTransform.sizeDelta = new Vector2(maxText, 400f);
        body.ForceMeshUpdate();
        float textW = Mathf.Min(maxText, Mathf.Ceil(body.textBounds.size.x) + 1f);
        float textH = Mathf.Ceil(body.preferredHeight);
        float bw = textW + 24f, bh = textH + 18f;

        float rowH = bh + 3f + 14f;
        var rt = (RectTransform)row.transform;
        PlaceFromBottom(rt, 0f, bottom, ScreenW, rowH);

        float x = mine ? ScreenW - 12f - bw : 12f;
        Image bubble = Img(row.transform, "Burbuja", mine ? bubbleMine : bubbleHers, mine ? MineBg : HersBg, x, 0f, bw, bh);
        bubble.transform.SetAsFirstSibling();
        if (mine && (m.status == MamaChat.Status.Sending || m.status == MamaChat.Status.NotSent))
        {
            bubble.color = new Color(MineBg.r, MineBg.g, MineBg.b, 0.62f);
            body.alpha = 0.7f;
        }
        Place(body.rectTransform, x + 12f, 9f, textW + 1f, bh - 18f);
        Place(metaText.rectTransform, 16f, bh + 3f, ScreenW - 32f, 14f);
        return rowH;
    }

    private static string StatusText(MamaChat.Status s)
    {
        switch (s)
        {
            case MamaChat.Status.Sending: return "Enviando…";
            case MamaChat.Status.Delivered: return "Entregado";
            case MamaChat.Status.Read: return "Leído";
            case MamaChat.Status.NotSent: return "No enviado";
            default: return "";
        }
    }

    private void PaintChoices()
    {
        for (int i = 0; i < choiceViews.Count; i++)
        {
            bool on = i == selected;
            choiceViews[i].fill.color = on ? ChoiceOnBg : ChoiceBg;
            choiceViews[i].outer.color = on ? ChoiceOnLine : ChoiceLine;
            choiceViews[i].text.color = on ? Hex("#F2F5EC") : Hex("#CFC8BB");
        }
    }

    private TMP_Text choicesTitle, nothing;

    /// <summary>Un boton de respuesta: el contorno (outer), el fondo de adentro (fill) y el texto.</summary>
    private (Image outer, Image fill, TMP_Text text) ChoiceView(int i)
    {
        while (choiceViews.Count <= i)
        {
            Image outer = Img(choicesBox, "Respuesta" + choiceViews.Count, rounded, ChoiceLine, 0, 0, 10, 10);
            Image fill = Img(outer.transform, "Fondo", rounded, ChoiceBg, 1, 1, 8, 8);
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(1f, 1f); frt.offsetMax = new Vector2(-1f, -1f);
            TMP_Text t = Text(outer.transform, "Texto", "", 12, 0, 200, 44, 15f, Ink, sans, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            choiceViews.Add((outer, fill, t));
        }
        return choiceViews[i];
    }

    // ================================================================ armado (una vez)

    private void Build()
    {
        var canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        group = gameObject.GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // el oscurecido de atras
        dim = Img(transform, "Oscuro", null, new Color(0, 0, 0, 0), 0, 0, 10, 10);
        Stretch((RectTransform)dim.transform);

        // ---- el celular, anclado abajo a la derecha
        phone = Rect(transform, "Celular", 0, 0, PhoneW, PhoneH);
        phone.anchorMin = phone.anchorMax = new Vector2(1f, 0f);
        phone.pivot = new Vector2(0.5f, 0f);
        phone.anchoredPosition = new Vector2(-320f, -PhoneH - 60f);

        Img(phone, "Sombra", shadow, new Color(0, 0, 0, 0.75f), -60f, -20f, PhoneW + 120f, PhoneH + 120f);
        // la carcasa tiene 30 de margen alrededor (botones de los costados)
        Img(phone, "Carcasa", body, Color.white, -30f, -30f, PhoneW + 60f, PhoneH + 60f);

        Image scr = Img(phone, "Pantalla", screenShape, ScreenBg, Bezel, Bezel, ScreenW, ScreenH);
        scr.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        screen = (RectTransform)scr.transform;

        // barra de estado
        clockText = Text(screen, "Hora", "17:30", 18, 6, 80, 20, 13f, Hex("#D8D2C6"), mono, TextAlignmentOptions.MidlineLeft);
        bars = new Image[4];
        float[] hs = { 4f, 6f, 8f, 11f };
        for (int i = 0; i < 4; i++) bars[i] = Img(screen, "Raya" + i, null, Hex("#3B3F46"), 176f + i * 5f, 21f - hs[i], 3f, hs[i]);
        signalText = Text(screen, "Senal", "Sin señal", 204, 6, 72, 20, 12f, Dim, mono, TextAlignmentOptions.MidlineLeft);
        Img(screen, "Bateria", null, Hex("#8D877D"), 278, 10, 22, 11);
        Img(screen, "BateriaHueco", null, ScreenBg, 279.5f, 11.5f, 19, 8);
        Img(screen, "BateriaCarga", null, Hex("#C9A24F"), 280.5f, 12.5f, 9, 6);

        // encabezado
        Img(screen, "Avatar", circle, Hex("#3A3128"), 16, 41, 38, 38);
        Text(screen, "Inicial", "M", 16, 41, 38, 38, 16f, Hex("#E9CF9E"), sansBold, TextAlignmentOptions.Center);
        Text(screen, "Nombre", "Mamá", 66, 40, 200, 22, 17f, InkBright, sansBold, TextAlignmentOptions.MidlineLeft);
        lastSeen = Text(screen, "UltimaVez", "", 66, 62, 220, 16, 12f, Dim, sans, TextAlignmentOptions.MidlineLeft);
        Img(screen, "Raya", null, Line, 0, 91, ScreenW, 1);

        // el chat: lo que no entra se corta (RectMask2D) y se sube con la rueda
        chat = Rect(screen, "Chat", 0, 92, ScreenW, 300);
        chat.gameObject.AddComponent<RectMask2D>();
        content = Rect(chat, "Mensajes", 0, 0, ScreenW, 10);
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(1f, 0f);
        content.pivot = new Vector2(0.5f, 0f);
        content.offsetMin = content.offsetMax = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);

        // las respuestas
        sepLine = Img(screen, "RayaRespuestas", null, Line, 0, 400, ScreenW, 1);
        choicesBox = Rect(screen, "Respuestas", 0, 400, ScreenW, 200);
        choicesTitle = Text(choicesBox, "Titulo", "RESPONDER", 16, 8, 200, 16, 12f, Dim, sans, TextAlignmentOptions.MidlineLeft);
        choicesTitle.characterSpacing = 4f;
        nothing = Text(choicesBox, "Nada", "No hay nada para contestar.", 16, 0, 280, 52, 13f, Hex("#6F6A61"), sans, TextAlignmentOptions.MidlineLeft);

        // el reflejo del vidrio, arriba de todo
        Image g = Img(phone, "Brillo", glare, new Color(1f, 1f, 1f, 0.05f), Bezel, Bezel, ScreenW, ScreenH);
        g.raycastTarget = false;

        // ---- las teclas, abajo a la izquierda (solo con el celular en la mano)
        RectTransform hints = Rect(transform, "Teclas", 0, 0, 420, 34);
        hints.anchorMin = hints.anchorMax = hints.pivot = new Vector2(0f, 0f);
        hints.anchoredPosition = new Vector2(32f, 64f); // arriba de la barra de aire (stamina)
        hintGroup = hints.gameObject.AddComponent<CanvasGroup>();
        Img(hints, "Fondo", rounded, new Color(0.03f, 0.03f, 0.04f, 0.6f), 0, 0, 420, 34);
        Text(hints, "Texto", "[W/S] Elegir    [Clic] Mandar    [Q] Guardar", 14, 0, 400, 34, 14f, Hex("#CFC8BB"), sans, TextAlignmentOptions.MidlineLeft);

        // ---- el aviso de mensaje nuevo
        RectTransform toast = Rect(transform, "Aviso", 0, 0, 360, 108);
        toast.anchorMin = toast.anchorMax = toast.pivot = new Vector2(0f, 0f);
        toast.anchoredPosition = new Vector2(32f, 144f);
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        Img(toast, "Borde", rounded, new Color(0.93f, 0.9f, 0.85f, 0.14f), 0, 0, 360, 108);
        Img(toast, "Fondo", rounded, new Color(0.055f, 0.06f, 0.07f, 0.9f), 1, 1, 358, 106);
        Img(toast, "Icono", body, Color.white, 16, 16, 15, 28);
        toastHead = Text(toast, "Quien", "MAMÁ", 46, 12, 300, 18, 13f, Amber, sansBold, TextAlignmentOptions.MidlineLeft);
        toastHead.characterSpacing = 3f;
        toastBody = Text(toast, "Mensaje", "", 46, 32, 300, 48, 16f, InkBright, sans, TextAlignmentOptions.TopLeft);
        toastBody.textWrappingMode = TextWrappingModes.Normal;
        toastBody.overflowMode = TextOverflowModes.Ellipsis;
        Text(toast, "Tecla", "[Q] Sacar el celular", 46, 84, 300, 16, 13f, Hex("#A9A397"), sans, TextAlignmentOptions.MidlineLeft);

        // ---- el recordatorio chico de lo que no leyo
        RectTransform idle = Rect(transform, "SinLeer", 0, 0, 240, 34);
        idle.anchorMin = idle.anchorMax = idle.pivot = new Vector2(0f, 0f);
        idle.anchoredPosition = new Vector2(32f, 64f);
        idleGroup = idle.gameObject.AddComponent<CanvasGroup>();
        idleGroup.alpha = 0f;
        Img(idle, "Fondo", rounded, new Color(0.03f, 0.03f, 0.04f, 0.5f), 0, 0, 240, 34);
        idleText = Text(idle, "Texto", "[Q] Celular · 1 sin leer", 14, 0, 220, 34, 14f, Hex("#CFC8BB"), sans, TextAlignmentOptions.MidlineLeft);

        dirty = true;
    }

    private void LateUpdate()
    {
        if (idleText != null) idleText.text = "[Q] Celular · " + MamaChat.Unread + " sin leer";
    }

    // ================================================================ ayudantes
    // Como en AtmosphereBuilder: (x, y) desde la esquina de arriba a la izquierda del padre, y hacia abajo.

    private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        Place(rt, x, y, w, h);
        return rt;
    }

    private static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    /// <summary>Como Place, pero 'bottom' se mide desde el borde de abajo del padre.</summary>
    private static void PlaceFromBottom(RectTransform rt, float x, float bottom, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, bottom);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    private static Image Img(Transform parent, string name, Sprite sprite, Color color, float x, float y, float w, float h)
    {
        RectTransform rt = Rect(parent, name, x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        return img;
    }

    private static TMP_Text Text(Transform parent, string name, string text, float x, float y, float w, float h,
        float size, Color color, TMP_FontAsset font, TextAlignmentOptions align)
    {
        RectTransform rt = Rect(parent, name, x, y, w, h);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) { t.font = font; t.fontSharedMaterial = font.material; }
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

    // ================================================================ teclas

#if ENABLE_INPUT_SYSTEM
    private static bool QPressed() => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
    private static bool EscPressed() => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
    private static bool UpPressed() => Keyboard.current != null && (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame);
    private static bool DownPressed() => Keyboard.current != null && (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame);
    private static bool SendPressed() =>
        (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
        (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
    private static float WheelDelta()
    {
        float y = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y); // un paso por muesca, venga en 1 o en 120
    }
#else
    private static bool QPressed() => Input.GetKeyDown(KeyCode.Q);
    private static bool EscPressed() => Input.GetKeyDown(KeyCode.Escape);
    private static bool UpPressed() => Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
    private static bool DownPressed() => Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
    private static bool SendPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
    private static float WheelDelta() => Mathf.Abs(Input.mouseScrollDelta.y) < 0.01f ? 0f : Mathf.Sign(Input.mouseScrollDelta.y);
#endif
}
