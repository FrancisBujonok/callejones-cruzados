using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Parte de AtmosphereBuilder: los menus del Paso 17, armados a partir de los mockups elegidos.
///   - Inicio C, "tapa de libro": columna oscura con 迷津, el titulo y el menu; a la derecha una
///     ventana enmarcada donde se ve el laberinto de verdad (MenuCamera + TitleWalker).
///   - Pausa A, "afiche de desaparecido" (失蹤): la foto es lo que se estaba viendo al pausar.
///   - Final B, "boleto de vuelta" (歸途): pasos, cambios descubiertos y tiempo.
///   - Opciones: volumen, brillo (con un cartel para calibrar) y sensibilidad del mouse.
///   - Paso 32: CAPITULOS en el inicio (debajo de ENTRAR), la hoja con la lista de capitulos y la
///     tarjeta que anuncia el capitulo sobre el negro.
///
/// Todo se mide en "pixeles de la interfaz": el Canvas usa una resolucion de referencia de
/// 640 x 360 (CanvasScaler), asi que (0, 0) es la esquina de arriba a la izquierda y (640, 360)
/// la de abajo a la derecha, en cualquier pantalla. Los mockups median 960 x 540: aca todo
/// esta multiplicado por 2/3, con algunas letras un poco mas grandes para que se lean a 240 lineas.
///
/// Letras: DotGothic16 (Google Fonts, licencia OFL), una fuente japonesa pixelada que tambien
/// tiene acentos, la eñe y flechas. Las palabras en chino son imagenes chicas (UI_*.png) que
/// genera Herramientas/generar_ui.py: asi no hace falta una fuente con miles de caracteres.
/// </summary>
public static partial class AtmosphereBuilder
{
    private const string UiDir = Root + "/Textures/UI";
    private const string FontsDir = Root + "/Fonts";
    private const string UiFontFile = FontsDir + "/DotGothic16-Regular.ttf";
    private const string UiFontAssetPath = FontsDir + "/DotGothic16 SDF.asset";
    // Paso 39: la fuente de la opcion "Texto: Legible".
    private const string LegibleFontFile = FontsDir + "/AtkinsonHyperlegible-Regular.ttf";
    private const string LegibleFontAssetPath = FontsDir + "/AtkinsonHyperlegible SDF.asset";
    private const string CalibrationSign = Root + "/Textures/Carteles/V5_tw_06_papel.png";

    // Los caracteres que usan los menus (la fuente agrega solos los que falten, pero asi ya estan).
    private const string UiChars =
        "ABCDEFGHIJKLMNÑOPQRSTUVWXYZÁÉÍÓÚÜabcdefghijklmnñopqrstuvwxyzáéíóúü0123456789" +
        " .,:;¡!¿?()[]-–—·…«»\"'/%+º°↑↓←→";

    private const int UiLayer = 5; // capa "UI" de Unity

    private static readonly Color UiInk = Hex("#1D0C07");
    private static readonly Color UiInkSoft = Hex("#3A1A0E");
    private static readonly Color UiBrown = Hex("#5A2A12");
    private static readonly Color UiRed = Hex("#B3261E");
    private static readonly Color UiNight = Hex("#0E0604");

    private static TMP_FontAsset uiFont;

    private class UiSprites
    {
        public Sprite farol, mijin, shizong, guitu, guituV, sheding;
        public Sprite segFull, segEmpty, dot, dashH, dashV, circle, vignette, barcode;
    }

    // ================================================================== armado

    private static GameUI BuildMenus(Camera cam)
    {
        uiFont = EnsureUiFont();
        UiSprites s = LoadUiSprites();

        var root = new GameObject("Interfaz", typeof(RectTransform));
        root.layer = UiLayer;
        Undo.RegisterCreatedObjectUndo(root, "Crear Interfaz");

        // Canvas en modo "Screen Space - Camera": se dibuja DENTRO de la camara, asi que la interfaz
        // tambien sale a 240 lineas (pixelada como el juego) y le llegan el grano y la vineta.
        // La dibuja "CamaraInterfaz", una camara Overlay apilada sobre la Main Camera: sale a la
        // misma resolucion baja, pero DESPUES del post-procesado. Si no, el resplandor (bloom) del
        // papel se corre sobre las letras finas y las vuelve grises e ilegibles.
        Camera uiCam = SetupUiCamera(cam);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCam;
        canvas.planeDistance = uiCam.nearClipPlane + 0.02f;

        // "Expand": el area de 640 x 360 siempre entra entera. En una pantalla mas ancha (o mas alta)
        // sobra espacio a los costados (o arriba y abajo), y ahi solo llegan los fondos.
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, 360f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.AddComponent<GraphicRaycaster>();
        // Paso 39: la opcion "Texto" (Retro / Nitido / Legible) cambia el modo del Canvas y la fuente.
        root.AddComponent<UiTextStyle>().Setup(canvas, uiCam, uiFont, EnsureLegibleFont());

        // Orden = orden de dibujo: lo de abajo en la jerarquia tapa a lo de arriba.
        // El fundido negro va arriba del inicio, la pausa y las opciones; el final, arriba del fundido.
        // Paso 37: la mascara puesta (MaskView). Va primero: queda debajo de todos los menus y textos.
        CanvasGroup mask = UiPanel(root.transform, "Mascara");
        mask.blocksRaycasts = false;
        mask.interactable = false;
        var maskImage = new GameObject("Vista", typeof(RectTransform)).AddComponent<RawImage>();
        maskImage.gameObject.layer = UiLayer;
        maskImage.transform.SetParent(mask.transform, false);
        Stretch((RectTransform)maskImage.transform);
        maskImage.texture = GetMaskOverlayTexture();
        maskImage.raycastTarget = false;
        mask.gameObject.AddComponent<MaskView>().Setup(mask, maskImage);
        mask.alpha = 0f;

        CanvasGroup title = UiPanel(root.transform, "Inicio");
        var titleRefs = BuildTitle(title.transform, s);

        CanvasGroup pause = UiPanel(root.transform, "Pausa");
        var pauseRefs = BuildPause(pause.transform, s);

        CanvasGroup options = UiPanel(root.transform, "Opciones");
        var optionRefs = BuildOptionsPanel(options.transform, s);

        CanvasGroup chapters = UiPanel(root.transform, "Capitulos");
        var chapterRefs = BuildChaptersPanel(chapters.transform, s);

        CanvasGroup fade = UiPanel(root.transform, "Fundido");
        fade.blocksRaycasts = false;
        fade.interactable = false;
        UiFill(fade.transform, "Negro", Color.black);

        CanvasGroup ending = UiPanel(root.transform, "Final");
        var endRefs = BuildEnding(ending.transform, s);

        // Paso 35: lo que piensa el personaje (ThoughtText), una linea abajo de la pantalla.
        CanvasGroup thought = UiPanel(root.transform, "Pensamiento");
        thought.blocksRaycasts = false;
        thought.interactable = false;
        TMP_Text thoughtLabel = BuildThought(thought.transform);
        thought.gameObject.AddComponent<ThoughtText>().Setup(thought, thoughtLabel);
        thought.alpha = 0f;

        // Paso 36: el aviso de accion ("E - Jugar a los aros") y la mira de los juegos (InteractPrompt).
        CanvasGroup action = UiPanel(root.transform, "Accion");
        action.blocksRaycasts = false;
        action.interactable = false;
        Transform ac = UiContent(action.transform);
        TMP_Text actionLabel = UiText(ac, "Texto", "", 170f, 276f, 300f, 16f, 11f, UiPaper, TextAlignmentOptions.Top, 2f);
        GameObject aim = UiBox(ac, "Mira", new Color(1f, 1f, 1f, 0.8f), 319f, 179f, 2f, 2f).gameObject;
        // La mira esta dentro del grupo: mientras se juega, el aviso ("Clic o E: tirar") siempre se ve.
        action.gameObject.AddComponent<InteractPrompt>().Setup(action, actionLabel, aim);
        action.alpha = 0f;

        // Paso 37: el bolsillo (Tab): monedas, tarjeta de sellos y lo que se lleva (PocketView).
        CanvasGroup pocket = UiPanel(root.transform, "Bolsillo");
        pocket.blocksRaycasts = false;
        pocket.interactable = false;
        BuildPocket(pocket);
        pocket.alpha = 0f;

        // La tarjeta del capitulo va arriba de todo: se ve sobre el negro del fundido.
        CanvasGroup card = UiPanel(root.transform, "Tarjeta");
        card.blocksRaycasts = false;
        card.interactable = false;
        var cardRefs = BuildChapterCard(card.transform);

        var ui = root.AddComponent<GameUI>();
        SetRefs(ui,
            ("titlePanel", title), ("pausePanel", pause), ("optionsPanel", options),
            ("endingPanel", ending), ("fade", fade),
            ("playButton", titleRefs.play), ("titleOptionsButton", titleRefs.options), ("titleQuitButton", titleRefs.quit),
            ("resumeButton", pauseRefs.resume), ("pauseOptionsButton", pauseRefs.options),
            ("backToTitleButton", pauseRefs.title), ("pauseQuitButton", pauseRefs.quit), ("pauseSeen", pauseRefs.seen),
            ("volumeSlider", optionRefs.volume), ("brightnessSlider", optionRefs.brightness),
            ("sensitivitySlider", optionRefs.sensitivity), ("cameraSlider", optionRefs.camera),
            ("textSlider", optionRefs.text), ("textValue", optionRefs.textValue),
            ("optionsBackButton", optionRefs.back), ("calibrationSign", optionRefs.sign),
            ("ticket", endRefs.ticket), ("stepsValue", endRefs.steps), ("changesValue", endRefs.changes),
            ("timeValue", endRefs.time), ("ticketNumber", endRefs.number), ("endingButtons", endRefs.buttons),
            ("restartButton", endRefs.restart), ("endingTitleButton", endRefs.title),
            ("titleChaptersButton", titleRefs.chapters), ("chaptersPanel", chapters),
            ("chapter1Button", chapterRefs.first), ("chapter2Button", chapterRefs.second),
            ("chaptersBackButton", chapterRefs.back),
            ("chapterCard", card), ("cardNumber", cardRefs.number), ("cardName", cardRefs.name));

        // Fuera de Play solo se ve el inicio; los otros paneles quedan con alpha 0 para no
        // encimarse. Para editar uno, subile el Alpha de su Canvas Group a 1 (y volvelo a 0).
        pause.alpha = 0f;
        options.alpha = 0f;
        fade.alpha = 0f;
        ending.alpha = 0f;
        endRefs.buttons.alpha = 0f;
        chapters.alpha = 0f;
        card.alpha = 0f;
        return ui;
    }

    // ------------------------------------------------------------------ inicio (mockup C)

    private struct TitleRefs { public Button play, chapters, options, quit; }

    private static TitleRefs BuildTitle(Transform panel, UiSprites s)
    {
        UiFill(panel, "Fondo", UiNight);
        Transform c = UiContent(panel); // el contenido va en el area de 640 x 360

        // Columna izquierda: 迷津 en vertical, el nombre y una raya naranja.
        UiImage(c, "MiJin", s.mijin, UiPaper, 35f, 32f, 43f, 88f);
        UiText(c, "Nombre", "CALLEJONES\nCRUZADOS", 92f, 33f, 200f, 70f, 25f, UiPaper, TextAlignmentOptions.TopLeft, 12f);
        UiBox(c, "Raya", UiAccent, 92f, 104f, 32f, 2f);

        // Menu abajo a la izquierda: el farolito marca la opcion elegida.
        // Paso 32: CAPITULOS debajo de ENTRAR (las filas se juntaron un poco para que entren las cuatro).
        var refs = new TitleRefs
        {
            play = UiMenuButton(c, "Entrar", "ENTRAR", 54f, 214f, s.farol, UiPaper, UiAccent),
            chapters = UiMenuButton(c, "Capitulos", "CAPÍTULOS", 54f, 243f, s.farol, UiPaper, UiAccent),
            options = UiMenuButton(c, "Opciones", "OPCIONES", 54f, 272f, s.farol, UiPaper, UiAccent),
            quit = UiMenuButton(c, "Salir", "SALIR", 54f, 301f, s.farol, UiPaper, UiAccent),
        };
        UiChain(refs.play, refs.chapters, refs.options, refs.quit);

        // La ventana: contorno oscuro, un espacio, el borde de papel y adentro el laberinto.
        UiBox(c, "Contorno", UiInkSoft, 266.7f, 21.7f, 350.6f, 317.6f);
        UiBox(c, "Espacio", UiNight, 268f, 23f, 348f, 315f);
        UiBox(c, "Borde", UiPaper, 272f, 27f, 340f, 307f);
        RectTransform window = UiRect(c, "Ventana", 276f, 31f, 332f, 299f);
        var view = window.gameObject.AddComponent<RawImage>();
        view.color = Color.white;
        view.raycastTarget = false;
        Image vignette = UiFill(window, "Vineta", new Color(UiNight.r, UiNight.g, UiNight.b, 0.85f));
        vignette.sprite = s.vignette;
        Image cut = UiFill(window, "Corte", Color.black);
        cut.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        return refs;
    }

    // ------------------------------------------------------------------ pausa (mockup A)

    private struct PauseRefs { public Button resume, options, title, quit; public TMP_Text seen; }

    private static PauseRefs BuildPause(Transform panel, UiSprites s)
    {
        // El juego queda congelado detras, oscurecido.
        UiFill(panel, "Velo", new Color(0.04f, 0.02f, 0.015f, 0.86f));
        Transform c = UiContent(panel); // el contenido va en el area de 640 x 360

        // El afiche, apenas torcido, con su sombra y dos cintas.
        RectTransform poster = UiRect(c, "Afiche", 358f, 16f, 240f, 328f);
        poster.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
        UiBox(poster, "Sombra", new Color(0f, 0f, 0f, 0.45f), 6f, 8f, 240f, 328f);
        UiBox(poster, "Contorno", UiDim, -1.3f, -1.3f, 242.6f, 330.6f);
        UiBox(poster, "Papel", UiPaper, 0f, 0f, 240f, 328f);
        var tape = new Color(0.78f, 0.75f, 0.63f, 0.8f);
        UiBox(poster, "CintaIzq", tape, -12f, -8f, 48f, 15f).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 24f);
        UiBox(poster, "CintaDer", tape, 204f, -8f, 48f, 15f).rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);

        // Encabezado: 失蹤 ("desaparecido"), PAUSA y cuanto hace que se te vio.
        UiImage(poster, "ShiZong", s.shizong, UiRed, 16f, 14f, 62f, 30f);
        UiText(poster, "Titulo", "PAUSA", 96f, 12f, 128f, 22f, 20f, UiInk, TextAlignmentOptions.TopRight, 16f);
        TMP_Text seen = UiText(poster, "Visto", "visto por última vez hace 0:00", 16f, 48f, 208f, 14f, 12f, UiBrown, TextAlignmentOptions.TopRight);
        UiBox(poster, "Regla", UiInk, 16f, 64f, 208f, 2f);

        // La foto: la llena MenuCamera al pausar.
        UiBox(poster, "MarcoFoto", UiInk, 16f, 72f, 208f, 74f);
        RectTransform photoRect = UiRect(poster, "Foto", 17.3f, 73.3f, 205.4f, 71.4f);
        var photo = photoRect.gameObject.AddComponent<RawImage>();
        photo.color = Color.white;
        photo.raycastTarget = false;

        // Las opciones, con un cuadradito rojo en la elegida.
        var refs = new PauseRefs
        {
            resume = UiPosterButton(poster, "Seguir", "Seguir", 34f, 156f),
            options = UiPosterButton(poster, "Opciones", "Opciones", 34f, 182f),
            title = UiPosterButton(poster, "VolverAlInicio", "Volver al inicio", 34f, 208f),
            quit = UiPosterButton(poster, "SalirDelJuego", "Salir del juego", 34f, 234f),
            seen = seen,
        };
        UiChain(refs.resume, refs.options, refs.title, refs.quit);

        // Las tiras para arrancar, con 歸途 ("el camino de vuelta"). Faltan dos: alguien ya se las llevo.
        const float cellW = 240f / 7f;
        UiTiled(poster, "Corte", s.dashH, UiDim, 0f, 285f, 240f, 2f);
        for (int i = 0; i < 7; i++)
        {
            float x = i * cellW;
            if (i > 0) UiTiled(poster, "Separador" + i, s.dashV, UiDim, x - 1f, 287f, 2f, 41f);
            if (i == 2 || i == 5) UiBox(poster, "Arrancada" + i, UiNight, x + 1f, 287f, cellW - 2f, 41f);
            else UiImage(poster, "Tira" + i, s.guituV, UiInk, x + (cellW - 12f) * 0.5f, 293f, 12f, 25f);
        }

        UiText(c, "Ayuda", "Esc seguir · ↑↓ elegir · Enter confirmar", 19f, 336f, 330f, 14f, 12f, UiDim, TextAlignmentOptions.TopLeft);
        return refs;
    }

    // ------------------------------------------------------------------ opciones

    private struct OptionRefs { public Slider volume, brightness, sensitivity, camera, text; public TMP_Text textValue; public Button back; public RawImage sign; }

    private static OptionRefs BuildOptionsPanel(Transform panel, UiSprites s)
    {
        // Detras queda el juego (o la caminata del inicio), casi a oscuras.
        UiFill(panel, "Velo", new Color(UiNight.r, UiNight.g, UiNight.b, 0.92f));
        Transform c = UiContent(panel); // el contenido va en el area de 640 x 360

        RectTransform sheet = UiRect(c, "Hoja", 107f, 32f, 427f, 296f);
        UiBox(sheet, "Contorno", UiDim, -4f, -4f, 435f, 304f);
        UiBox(sheet, "Borde", UiInk, -2.7f, -2.7f, 432.4f, 301.4f);
        UiBox(sheet, "Papel", UiPaper, 0f, 0f, 427f, 296f);

        UiText(sheet, "Titulo", "OPCIONES", 19f, 14f, 120f, 24f, 19f, UiInk, TextAlignmentOptions.TopLeft, 20f);
        UiImage(sheet, "SheDing", s.sheding, UiRed, 140f, 16f, 42f, 20f);
        UiBox(sheet, "Regla", UiInk, 19f, 42f, 389f, 2f);

        var refs = new OptionRefs
        {
            volume = UiOptionRow(sheet, "Volumen", "Volumen general", 58f, 0, s),
            brightness = UiOptionRow(sheet, "Brillo", "Brillo", 92f, 0, s),
            sensitivity = UiOptionRow(sheet, "Sensibilidad", "Sensibilidad del mouse", 126f, 1, s),
            // Paso 31: balanceo, vaiven y vista que se cierra con el miedo. 0 = quieta (por si marea).
            camera = UiOptionRow(sheet, "Movimiento", "Movimiento de cámara", 160f, 0, s),
        };

        // Cartel para calibrar el brillo: muy oscuro a proposito. Con el brillo bien puesto,
        // apenas se tiene que leer (請勿回頭, "por favor, no mires atras").
        UiBox(sheet, "Calibracion", UiNight, 316f, 56f, 92f, 132f);
        RectTransform signRect = UiRect(sheet, "Cartel", 350f, 65.5f, 24f, 113f);
        var sign = signRect.gameObject.AddComponent<RawImage>();
        sign.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CalibrationSign);
        sign.color = new Color(0.1f, 0.1f, 0.1f, 1f); // GameUI lo aclara u oscurece con el brillo
        refs.sign = sign;
        sign.raycastTarget = false;
        TMP_Text hint = UiText(sheet, "Explicacion", "Subí el brillo hasta que el cartel apenas se lea.",
            300f, 194f, 124f, 48f, 12f, UiInkSoft, TextAlignmentOptions.Top);
        hint.textWrappingMode = TextWrappingModes.Normal;

        // Pie: linea cortada y el boton Volver.
        UiTiled(sheet, "Corte", s.dashH, UiDim, 19f, 254f, 389f, 2f);
        RectTransform backRect = UiRect(sheet, "Volver", 19f, 263f, 84f, 24f);
        var backBox = backRect.gameObject.AddComponent<Image>();
        backBox.color = Color.white;
        UiText(backRect, "Texto", "VOLVER", 0f, 5f, 84f, 16f, 14f, UiPaper, TextAlignmentOptions.Top, 14f);
        refs.back = backRect.gameObject.AddComponent<Button>();
        refs.back.targetGraphic = backBox;
        refs.back.colors = UiColors(UiInk, UiRed);
        backRect.gameObject.AddComponent<SelectOnHover>();
        UiText(sheet, "Ayuda", "↑↓ elegir · ← → cambiar", 200f, 268f, 208f, 14f, 12f, UiBrown, TextAlignmentOptions.TopRight);

        // Paso 39: Texto (Retro / Nitido / Legible), con flechas como las barras.
        refs.text = UiChoiceRow(sheet, "Texto", "Texto", 194f, GameSettings.TextStyleNames.Length - 1, out refs.textValue);

        UiChain(refs.volume, refs.brightness, refs.sensitivity, refs.camera, refs.text, refs.back);
        return refs;
    }

    /// <summary>Una fila de opciones: raya roja (si esta elegida), nombre y barra de 10 casilleros.</summary>
    private static Slider UiOptionRow(Transform sheet, string name, string label, float y, int min, UiSprites s)
    {
        Image bar = UiBox(sheet, name + "Marca", UiRed, 13f, y, 3f, 26f);
        TMP_Text text = UiText(sheet, name + "Nombre", label, 22f, y + 5f, 170f, 16f, 14f, Color.white, TextAlignmentOptions.TopLeft);

        RectTransform rt = UiRect(sheet, name, 200f, y + 7f, 90f, 12f);
        Image empty = UiFill(rt, "Vacios", UiDim);
        empty.sprite = s.segEmpty;
        empty.type = Image.Type.Tiled;
        empty.raycastTarget = true; // para poder arrastrar la barra con el mouse

        var fillArea = new GameObject("Relleno", typeof(RectTransform));
        fillArea.layer = UiLayer;
        fillArea.transform.SetParent(rt, false);
        Stretch((RectTransform)fillArea.transform);
        Image full = UiFill(fillArea.transform, "Llenos", UiInk);
        full.sprite = s.segFull;
        full.type = Image.Type.Tiled;

        var slider = rt.gameObject.AddComponent<Slider>();
        slider.fillRect = full.rectTransform;
        slider.handleRect = null;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = GameSettings.Max;
        slider.wholeNumbers = true;
        slider.value = 5;
        // El nombre de la fila cambia de color cuando la barra esta elegida.
        slider.targetGraphic = text;
        slider.colors = UiColors(UiInkSoft, UiRed);
        rt.gameObject.AddComponent<SelectOnHover>();
        rt.gameObject.AddComponent<MenuItemMarker>().Setup(bar);
        return slider;
    }

    /// <summary>
    /// Paso 39: una fila de opciones con valores con nombre ("< RETRO >"): un Slider sin barra, que se
    /// cambia con las flechas o con un clic (izquierda, medio o derecha). GameUI pone el nombre.
    /// </summary>
    private static Slider UiChoiceRow(Transform sheet, string name, string label, float y, int max, out TMP_Text value)
    {
        Image bar = UiBox(sheet, name + "Marca", UiRed, 13f, y, 3f, 26f);
        TMP_Text text = UiText(sheet, name + "Nombre", label, 22f, y + 5f, 170f, 16f, 14f, Color.white, TextAlignmentOptions.TopLeft);
        RectTransform rt = UiRect(sheet, name, 190f, y + 3f, 110f, 20f);
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f); // invisible: solo para el clic
        hit.raycastTarget = true;
        value = UiText(rt, "Valor", "< RETRO >", 0f, 2f, 110f, 16f, 13f, UiInk, TextAlignmentOptions.Top, 2f);
        var slider = rt.gameObject.AddComponent<Slider>();
        slider.fillRect = null;
        slider.handleRect = null;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0;
        slider.maxValue = max;
        slider.wholeNumbers = true;
        slider.value = 0;
        slider.targetGraphic = text;
        slider.colors = UiColors(UiInkSoft, UiRed);
        rt.gameObject.AddComponent<SelectOnHover>();
        rt.gameObject.AddComponent<MenuItemMarker>().Setup(bar);
        return slider;
    }

    // ------------------------------------------------------------------ capitulos (Paso 32)

    private struct ChapterRefs { public Button first, second, back; }

    /// <summary>
    /// La hoja de capitulos: como la de opciones (papel sobre el inicio oscurecido), con un renglon
    /// por capitulo: numero, nombre y a que hora pasa. Debajo, VOLVER.
    /// </summary>
    private static ChapterRefs BuildChaptersPanel(Transform panel, UiSprites s)
    {
        UiFill(panel, "Velo", new Color(UiNight.r, UiNight.g, UiNight.b, 0.92f));
        Transform c = UiContent(panel);

        RectTransform sheet = UiRect(c, "Hoja", 157f, 52f, 327f, 256f);
        UiBox(sheet, "Contorno", UiDim, -4f, -4f, 335f, 264f);
        UiBox(sheet, "Borde", UiInk, -2.7f, -2.7f, 332.4f, 261.4f);
        UiBox(sheet, "Papel", UiPaper, 0f, 0f, 327f, 256f);

        UiText(sheet, "Titulo", "CAPÍTULOS", 19f, 14f, 200f, 24f, 19f, UiInk, TextAlignmentOptions.TopLeft, 20f);
        UiBox(sheet, "Regla", UiInk, 19f, 42f, 289f, 2f);

        var refs = new ChapterRefs
        {
            first = UiChapterRow(sheet, "Capitulo1", "1", "Delante de la feria", "atardecer", 62f),
            second = UiChapterRow(sheet, "Capitulo2", "2", "Los callejones", "noche", 116f),
        };

        UiTiled(sheet, "Corte", s.dashH, UiDim, 19f, 214f, 289f, 2f);
        RectTransform backRect = UiRect(sheet, "Volver", 19f, 223f, 84f, 24f);
        var backBox = backRect.gameObject.AddComponent<Image>();
        backBox.color = Color.white;
        UiText(backRect, "Texto", "VOLVER", 0f, 5f, 84f, 16f, 14f, UiPaper, TextAlignmentOptions.Top, 14f);
        refs.back = backRect.gameObject.AddComponent<Button>();
        refs.back.targetGraphic = backBox;
        refs.back.colors = UiColors(UiInk, UiRed);
        backRect.gameObject.AddComponent<SelectOnHover>();
        UiText(sheet, "Ayuda", "↑↓ elegir · Enter entrar", 120f, 228f, 188f, 14f, 12f, UiBrown, TextAlignmentOptions.TopRight);

        UiChain(refs.first, refs.second, refs.back);
        return refs;
    }

    /// <summary>Un renglon de capitulo: el numero grande, el nombre (es el boton) y la hora abajo.</summary>
    private static Button UiChapterRow(Transform sheet, string name, string number, string title, string when, float y)
    {
        Image mark = UiBox(sheet, name + "Marca", UiRed, 13f, y, 3f, 40f);
        UiText(sheet, name + "Numero", number, 26f, y + 2f, 30f, 34f, 30f, UiInk, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI label = UiText(sheet, name, title, 62f, y + 4f, 240f, 20f, 17f, Color.white, TextAlignmentOptions.TopLeft);
        label.raycastTarget = true;
        UiText(sheet, name + "Hora", when, 62f, y + 25f, 240f, 14f, 12f, UiBrown, TextAlignmentOptions.TopLeft);

        var button = label.gameObject.AddComponent<Button>();
        button.targetGraphic = label;
        button.colors = UiColors(UiInkSoft, UiRed);
        label.gameObject.AddComponent<SelectOnHover>();
        label.gameObject.AddComponent<MenuItemMarker>().Setup(mark);
        return button;
    }

    private struct CardRefs { public TMP_Text number, name; }

    /// <summary>La tarjeta del capitulo: "CAPITULO 1", una raya naranja y el nombre, centrados.</summary>
    /// <summary>Paso 35: una franja oscura abajo, con el pensamiento en letras claras.</summary>
    private static TMP_Text BuildThought(Transform panel)
    {
        Transform c = UiContent(panel);
        // Paso 39: mas ancha (las frases largas, como las de la adivina, se pasaban del borde).
        UiBox(c, "Fondo", new Color(0f, 0f, 0f, 0.55f), 70f, 300f, 500f, 26f);
        return UiText(c, "Texto", "", 70f, 304f, 500f, 20f, 13f, UiPaper, TextAlignmentOptions.Top);
    }

    /// <summary>
    /// Paso 37: el bolsillo, un papel al centro: las monedas, la tarjeta de sellos (seis casilleros
    /// y un rincon vacio donde aparece la patita), lo que se lleva y la ayuda de la mascara.
    /// </summary>
    private static void BuildPocket(CanvasGroup panel)
    {
        Transform c = UiContent(panel.transform);
        Color ink = UiInk, soft = UiInkSoft, cell = Hex("#D8C4A0"), cardColor = Hex("#EFE2C6");
        // Medidas grandes: la interfaz sale a 240 lineas, y debajo de 10 puntos no se lee.
        UiBox(c, "Sombra", new Color(0f, 0f, 0f, 0.45f), 153f, 33f, 340f, 262f);
        UiBox(c, "Papel", UiPaper, 150f, 30f, 340f, 262f);
        UiText(c, "Titulo", "BOLSILLO", 150f, 37f, 340f, 14f, 10f, soft, TextAlignmentOptions.Top, 6f);
        TMP_Text coins = UiText(c, "Monedas", "Monedas: 20", 150f, 54f, 340f, 18f, 14f, ink, TextAlignmentOptions.Top);

        GameObject noCard = UiText(c, "SinTarjeta", "Sin tarjeta de sellos.", 150f, 130f, 340f, 16f, 12f, soft, TextAlignmentOptions.Top).gameObject;

        var cardRoot = UiRect(c, "Tarjeta", 162f, 78f, 316f, 134f);
        UiBox(cardRoot, "Fondo", cardColor, 0f, 0f, 316f, 134f);
        UiText(cardRoot, "Titulo", "TARJETA DE SELLOS", 0f, 4f, 316f, 12f, 9f, soft, TextAlignmentOptions.Top, 3f);
        string[] labels = { "AROS", "LATAS", "PECES", "COMIDA", "BEBIDA", "MÁSCARA" };
        var stamps = new GameObject[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            float x = 10f + (i % 3) * 102f, y = 20f + (i / 3) * 56f;
            UiBox(cardRoot, "Casillero" + i, cell, x, y, 92f, 50f);
            UiText(cardRoot, "Nombre" + i, labels[i], x, y + 35f, 92f, 12f, 10f, soft, TextAlignmentOptions.Top, 1f);
            // El sello: un rectangulo rojo inclinado con el nombre, como de goma.
            RectTransform stamp = UiRect(cardRoot, "Sello" + i, x + 12f, y + 5f, 68f, 26f);
            stamp.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 6f : -5f);
            UiBox(stamp, "Tinta", new Color(UiRed.r, UiRed.g, UiRed.b, 0.9f), 0f, 0f, 68f, 26f);
            UiBox(stamp, "Hueco", cell, 2f, 2f, 64f, 22f);
            UiText(stamp, "Texto", labels[i], 0f, 6f, 68f, 14f, 11f, UiRed, TextAlignmentOptions.Top, 1f);
            stamps[i] = stamp.gameObject;
        }
        // El rincon de la patita (arriba a la derecha): vacio hasta que se completa la tarjeta.
        RectTransform paw = UiRect(cardRoot, "Patita", 290f, 1f, 20f, 20f);
        Color pawInk = new Color(UiRed.r, UiRed.g, UiRed.b, 0.9f);
        UiBox(paw, "Almohadilla", pawInk, 5f, 9f, 11f, 9f);
        UiBox(paw, "Dedo0", pawInk, 1f, 4f, 4f, 5f);
        UiBox(paw, "Dedo1", pawInk, 6f, 0f, 4f, 5f);
        UiBox(paw, "Dedo2", pawInk, 12f, 0f, 4f, 5f);
        UiBox(paw, "Dedo3", pawInk, 16f, 4f, 4f, 5f);
        paw.localRotation = Quaternion.Euler(0f, 0f, -12f);

        TMP_Text items = UiText(c, "Lleva", "Nada más.", 164f, 218f, 312f, 52f, 11f, ink, TextAlignmentOptions.Top);
        items.textWrappingMode = TextWrappingModes.Normal;
        TMP_Text hint = UiText(c, "Ayuda", "", 150f, 274f, 340f, 14f, 10f, soft, TextAlignmentOptions.Top);

        PocketView view = panel.gameObject.AddComponent<PocketView>();
        view.Setup(panel, coins, items, hint, cardRoot.gameObject, noCard, stamps, paw.gameObject);

        // Paso 46: la notita de la palabra, a la derecha del bolsillo (aparece cuando la vio o la escucho).
        EnsureWordUiTexture();
        Sprite glyph = UiSprite("UI_Palabra", false);
        RectTransform note = UiRect(c, "Palabra", 498f, 64f, 132f, 196f);
        note.localRotation = Quaternion.Euler(0f, 0f, -2.5f);
        UiBox(note, "Sombra", new Color(0f, 0f, 0f, 0.45f), 3f, 3f, 132f, 196f);
        UiBox(note, "Papel", cardColor, 0f, 0f, 132f, 196f);
        UiText(note, "Titulo", "UNA PALABRA", 0f, 7f, 132f, 12f, 9f, soft, TextAlignmentOptions.Top, 3f);
        if (glyph != null) UiImage(note, "Dibujo", glyph, ink, 42f, 24f, 48f, 48f);
        TMP_Text wordText = UiText(note, "Texto", "", 8f, 80f, 116f, 110f, 10f, ink, TextAlignmentOptions.Top);
        wordText.textWrappingMode = TextWrappingModes.Normal;
        note.gameObject.SetActive(false);
        view.SetupWord(note.gameObject, wordText);

        // Paso 48: el celular, a la izquierda: sin señal, el mensaje de mamá y la respuesta que no sale.
        Color screen = Hex("#1E2830"), light = Hex("#D8E0E4"), dim = Hex("#8A9AA4");
        RectTransform phone = UiRect(c, "Celular", 12f, 70f, 124f, 206f);
        phone.localRotation = Quaternion.Euler(0f, 0f, 3f);
        UiBox(phone, "Sombra", new Color(0f, 0f, 0f, 0.45f), 3f, 3f, 124f, 206f);
        UiBox(phone, "Carcasa", Hex("#141414"), 0f, 0f, 124f, 206f);
        UiBox(phone, "Pantalla", screen, 6f, 14f, 112f, 178f);
        UiText(phone, "Senal", "Sin señal", 6f, 18f, 112f, 12f, 10f, dim, TextAlignmentOptions.Top);
        UiText(phone, "Contacto", "Mamá", 6f, 32f, 112f, 14f, 11f, light, TextAlignmentOptions.Top);
        UiBox(phone, "Raya", dim, 14f, 52f, 96f, 1f);
        UiBox(phone, "Recibido", Hex("#3A4650"), 12f, 58f, 84f, 30f);
        TMP_Text got = UiText(phone, "RecibidoTexto", "¿Llegaste bien?", 16f, 64f, 78f, 22f, 10f, light, TextAlignmentOptions.TopLeft);
        got.textWrappingMode = TextWrappingModes.Normal;
        UiBox(phone, "Enviado", Hex("#2E5A3A"), 28f, 98f, 84f, 44f);
        TMP_Text sent = UiText(phone, "EnviadoTexto", "Llegué. Tiene mucho puerto.", 32f, 104f, 78f, 36f, 10f, light, TextAlignmentOptions.TopLeft);
        sent.textWrappingMode = TextWrappingModes.Normal;
        TMP_Text status = UiText(phone, "Estado", "Enviando...", 12f, 146f, 100f, 14f, 10f, dim, TextAlignmentOptions.TopRight);
        view.SetupPhone(status);
    }

    private static CardRefs BuildChapterCard(Transform panel)
    {
        Transform c = UiContent(panel);
        var refs = new CardRefs
        {
            number = UiText(c, "Numero", "CAPÍTULO 1", 120f, 146f, 400f, 18f, 13f, UiDim, TextAlignmentOptions.Top, 14f),
            name = UiText(c, "Nombre", "Delante de la feria", 70f, 176f, 500f, 34f, 26f, UiPaper, TextAlignmentOptions.Top),
        };
        UiBox(c, "Raya", UiAccent, 304f, 168f, 32f, 2f);
        return refs;
    }

    // ------------------------------------------------------------------ final (mockup B)

    private struct EndRefs
    {
        public RectTransform ticket;
        public TMP_Text steps, changes, time, number;
        public CanvasGroup buttons;
        public Button restart, title;
    }

    private static EndRefs BuildEnding(Transform panel, UiSprites s)
    {
        var refs = new EndRefs();
        Transform c = UiContent(panel); // el contenido va en el area de 640 x 360

        RectTransform ticket = UiRect(c, "Boleto", 186f, 16f, 230f, 328f);
        ticket.localRotation = Quaternion.Euler(0f, 0f, -2f);
        refs.ticket = ticket;
        UiBox(ticket, "Sombra", new Color(0f, 0f, 0f, 0.5f), 7f, 9f, 230f, 328f);
        UiBox(ticket, "Papel", UiPaper, 0f, 0f, 230f, 328f);

        // Banda roja: 歸途 ("el camino de vuelta") y BOLETO DE VUELTA.
        UiBox(ticket, "Banda", UiRed, 0f, 0f, 230f, 44f);
        UiImage(ticket, "GuiTu", s.guitu, UiPaper, 14f, 10f, 50f, 24f);
        TMP_Text kind = UiText(ticket, "Tipo", "BOLETO\nDE VUELTA", 100f, 8f, 116f, 30f, 11f, UiPaper, TextAlignmentOptions.TopRight, 12f);
        kind.lineSpacing = 10f;

        UiText(ticket, "Saliste", "Saliste.", 15f, 56f, 200f, 32f, 27f, UiInk, TextAlignmentOptions.TopLeft);
        refs.steps = UiTicketRow(ticket, "Pasos", "Pasos", 100f, s);
        refs.changes = UiTicketRow(ticket, "Cambios", "Cambios descubiertos", 122f, s);
        refs.time = UiTicketRow(ticket, "Tiempo", "Tiempo", 144f, s);

        // Linea para cortar, con una muesca a cada lado.
        UiTiled(ticket, "Corte", s.dashH, UiDim, 0f, 251f, 230f, 2f);
        var notch = new Color(0.02f, 0.01f, 0.008f, 1f);
        UiImage(ticket, "MuescaIzq", s.circle, notch, -9f, 243f, 18f, 18f);
        UiImage(ticket, "MuescaDer", s.circle, notch, 221f, 243f, 18f, 18f);

        refs.number = UiText(ticket, "Numero", "N.º 000001", 15f, 260f, 110f, 14f, 12f, UiBrown, TextAlignmentOptions.TopLeft);
        UiText(ticket, "Validez", "Un solo viaje", 105f, 260f, 110f, 14f, 12f, UiBrown, TextAlignmentOptions.TopRight);
        UiImage(ticket, "CodigoBarras", s.barcode, UiInk, 16f, 282f, 198f, 34f);

        // Botones a la derecha del boleto: aparecen un rato despues.
        RectTransform group = UiRect(c, "Botones", 442f, 140f, 198f, 60f);
        refs.buttons = group.gameObject.AddComponent<CanvasGroup>();
        refs.restart = UiMenuButton(group, "VolverAEntrar", "VOLVER A ENTRAR", 19f, 0f, s.farol, UiPaper, UiAccent, 15f);
        refs.title = UiMenuButton(group, "VolverAlInicio", "VOLVER AL INICIO", 19f, 30f, s.farol, UiPaper, UiAccent, 15f);
        UiChain(refs.restart, refs.title);
        return refs;
    }

    /// <summary>Un renglon del boleto: dato ..... valor. Los puntitos pasan por detras de los textos.</summary>
    private static TMP_Text UiTicketRow(Transform ticket, string name, string label, float y, UiSprites s)
    {
        UiTiled(ticket, name + "Puntos", s.dot, UiDim, 15f, y + 10f, 200f, 2f);

        TMP_Text text = UiText(ticket, name + "Dato", label, 15f, y, 160f, 16f, 12f, UiInk, TextAlignmentOptions.TopLeft);
        float width = text.GetPreferredValues(label, 300f, 20f).x + 4f;
        Image back = UiBox(ticket, name + "FondoDato", UiPaper, 15f, y - 1f, width, 16f);
        back.transform.SetSiblingIndex(text.transform.GetSiblingIndex()); // detras del texto

        UiBox(ticket, name + "FondoValor", UiPaper, 167f, y - 1f, 48f, 16f); // se crea antes: queda detras del valor
        TMP_Text value = UiText(ticket, name + "Valor", "0", 165f, y, 50f, 16f, 12f, UiInk, TextAlignmentOptions.TopRight);
        return value;
    }

    // ================================================================== camara y caminata

    /// <summary>"CamaraMenus": hija de la Main Camera, apagada, con los mismos ajustes pero sin la interfaz.</summary>
    private static MenuCamera SetupMenuCamera(Camera main, GameUI ui)
    {
        Transform existing = main.transform.Find("CamaraMenus");
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            go = new GameObject("CamaraMenus");
            Undo.RegisterCreatedObjectUndo(go, "Crear CamaraMenus");
            go.transform.SetParent(main.transform, false);
        }

        Camera cam = go.GetComponent<Camera>();
        if (cam == null) cam = go.AddComponent<Camera>();
        cam.CopyFrom(main); // copia tambien la posicion: se vuelve a poner en el centro de la Main Camera
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.layer = main.gameObject.layer;
        cam.cullingMask = main.cullingMask & ~(1 << UiLayer); // sin la interfaz
        cam.targetTexture = null;
        cam.depth = main.depth - 1;
        cam.enabled = false;

        UniversalAdditionalCameraData mainData = main.GetUniversalAdditionalCameraData();
        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = mainData.renderPostProcessing;
        data.antialiasing = AntialiasingMode.None;
        data.renderShadows = mainData.renderShadows;
        data.volumeLayerMask = mainData.volumeLayerMask;

        MenuCamera menu = go.GetComponent<MenuCamera>();
        if (menu == null) menu = go.AddComponent<MenuCamera>();
        Transform window = ui.transform.Find("Inicio/Contenido/Ventana");
        Transform photo = ui.transform.Find("Pausa/Contenido/Afiche/Foto");
        Transform cut = window != null ? window.Find("Corte") : null;
        menu.Setup(
            window != null ? window.GetComponent<RawImage>() : null,
            cut != null ? cut.GetComponent<CanvasGroup>() : null,
            photo != null ? photo.GetComponent<RawImage>() : null);
        EditorUtility.SetDirty(menu);
        return menu;
    }

    /// <summary>
    /// "CamaraInterfaz": camara Overlay hija de la Main Camera que solo ve la capa UI.
    /// Va en la pila (Stack) de la Main Camera, despues de ella, y sin post-procesado.
    /// </summary>
    private static Camera SetupUiCamera(Camera main)
    {
        Transform existing = main.transform.Find("CamaraInterfaz");
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            go = new GameObject("CamaraInterfaz");
            Undo.RegisterCreatedObjectUndo(go, "Crear CamaraInterfaz");
            go.transform.SetParent(main.transform, false);
        }
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;

        Camera cam = go.GetComponent<Camera>();
        if (cam == null) cam = go.AddComponent<Camera>();
        cam.cullingMask = 1 << UiLayer;
        cam.fieldOfView = main.fieldOfView;
        cam.nearClipPlane = main.nearClipPlane;
        cam.farClipPlane = main.nearClipPlane + 1f;

        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderType = CameraRenderType.Overlay;
        data.renderPostProcessing = false;
        data.antialiasing = AntialiasingMode.None;
        data.renderShadows = false;

        UniversalAdditionalCameraData mainData = main.GetUniversalAdditionalCameraData();
        if (!mainData.cameraStack.Contains(cam)) mainData.cameraStack.Add(cam);
        Undo.RecordObject(main, "Main Camera sin interfaz");
        main.cullingMask &= ~(1 << UiLayer); // la interfaz ya la dibuja la otra
        EditorUtility.SetDirty(main);
        EditorUtility.SetDirty(mainData);
        return cam;
    }

    private static TitleWalker SetupTitleWalker(FirstPersonController controller, MenuCamera view)
    {
        if (controller == null)
        {
            Debug.LogWarning("[Callejones] No encuentro el Player (FirstPersonController): el inicio no va a tener caminata.");
            return null;
        }

        // La "cabeza" que mira arriba y abajo es la misma que usa el controlador.
        var head = new SerializedObject(controller).FindProperty("cameraPivot").objectReferenceValue as Transform;

        TitleWalker walker = controller.GetComponent<TitleWalker>();
        if (walker == null) walker = Undo.AddComponent<TitleWalker>(controller.gameObject);
        walker.Setup(head, FindInScene<CorridorTreadmill>(null), view);
        walker.enabled = false; // lo prende GameFlow en el inicio
        EditorUtility.SetDirty(walker);
        return walker;
    }

    // ================================================================== recursos

    /// <summary>Crea (una sola vez) la fuente de TextMeshPro a partir del .ttf de DotGothic16.</summary>
    private static TMP_FontAsset EnsureUiFont()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontAssetPath);
        if (asset != null) return asset;

        var font = AssetDatabase.LoadAssetAtPath<Font>(UiFontFile);
        if (font == null)
        {
            Debug.LogWarning("[Callejones] No encuentro " + UiFontFile + ": uso la fuente por defecto de TextMeshPro.");
            return TMP_Settings.defaultFontAsset;
        }

        // SDF: letras nitidas a cualquier tamano. Dinamica: si aparece una letra nueva, se agrega sola.
        asset = TMP_FontAsset.CreateFontAsset(font, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (asset == null) return TMP_Settings.defaultFontAsset;
        asset.name = "DotGothic16 SDF";
        AssetDatabase.CreateAsset(asset, UiFontAssetPath);

        // La textura y el material tienen que vivir DENTRO del archivo de la fuente:
        // si no, se pierden al cerrar Unity y las letras salen como cuadrados.
        asset.atlasTextures[0].name = "DotGothic16 Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = "DotGothic16 Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);

        asset.TryAddCharacters(UiChars, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Callejones] DotGothic16 no tiene: " + missing);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    /// <summary>Paso 39: la fuente facil de leer (Atkinson Hyperlegible, licencia OFL), como la otra.</summary>
    private static TMP_FontAsset EnsureLegibleFont()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LegibleFontAssetPath);
        if (asset != null) return asset;
        var font = AssetDatabase.LoadAssetAtPath<Font>(LegibleFontFile);
        if (font == null)
        {
            Debug.LogWarning("[Callejones] No encuentro " + LegibleFontFile + ": la opcion Texto Legible usa la fuente de siempre.");
            return null;
        }
        asset = TMP_FontAsset.CreateFontAsset(font, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (asset == null) return null;
        asset.name = "AtkinsonHyperlegible SDF";
        AssetDatabase.CreateAsset(asset, LegibleFontAssetPath);
        asset.atlasTextures[0].name = "AtkinsonHyperlegible Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = "AtkinsonHyperlegible Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        asset.TryAddCharacters(UiChars, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.Log("[Callejones] Atkinson Hyperlegible no tiene: " + missing);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    private static UiSprites LoadUiSprites()
    {
        return new UiSprites
        {
            farol = UiSprite("UI_Farol", false),
            mijin = UiSprite("UI_MiJin_V", false),
            shizong = UiSprite("UI_ShiZong", false),
            guitu = UiSprite("UI_GuiTu", false),
            guituV = UiSprite("UI_GuiTu_V", false),
            sheding = UiSprite("UI_SheDing", false),
            segFull = UiSprite("UI_Segmento_Lleno", true),
            segEmpty = UiSprite("UI_Segmento_Vacio", true),
            dot = UiSprite("UI_Punto", true),
            dashH = UiSprite("UI_Guion_H", true),
            dashV = UiSprite("UI_Guion_V", true),
            circle = UiSprite("UI_Circulo", false),
            vignette = UiSprite("UI_Vineta", false),
            barcode = UiSprite("UI_CodigoBarras", false),
        };
    }

    /// <summary>Importa un PNG de Textures/UI como Sprite con pixeles duros. 'tiled' = se repite.</summary>
    private static Sprite UiSprite(string name, bool tiled)
    {
        string path = UiDir + "/" + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[Callejones] Falta " + path + ". Corre Herramientas/generar_ui.py.");
            return null;
        }

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = 100f;             // 1 pixel del PNG = 1 pixel de interfaz
        settings.spriteMeshType = SpriteMeshType.FullRect; // necesario para repetirlo (Tiled)
        settings.filterMode = FilterMode.Point;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        settings.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        settings.npotScale = TextureImporterNPOTScale.None;
        importer.SetTextureSettings(settings);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ================================================================== ayudantes
    // Todos ubican las cosas desde la esquina de arriba a la izquierda del padre: (x, y) con y hacia abajo.

    private static RectTransform UiRect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    /// <summary>
    /// El area de 640 x 360 centrada en la pantalla donde va el contenido de un panel.
    /// Con el CanvasScaler en "Expand" siempre entra entera; los fondos van afuera de ella.
    /// </summary>
    private static Transform UiContent(Transform panel)
    {
        var go = new GameObject("Contenido", typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(panel, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(640f, 360f);
        return rt;
    }

    private static CanvasGroup UiPanel(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        return go.AddComponent<CanvasGroup>();
    }

    /// <summary>Una imagen que ocupa todo el padre.</summary>
    private static Image UiFill(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image UiBox(Transform parent, string name, Color color, float x, float y, float w, float h)
    {
        var image = UiRect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image UiImage(Transform parent, string name, Sprite sprite, Color color, float x, float y, float w, float h)
    {
        Image image = UiBox(parent, name, color, x, y, w, h);
        image.sprite = sprite;
        return image;
    }

    /// <summary>Un dibujo chico que se repite a lo largo (lineas cortadas, puntitos).</summary>
    private static Image UiTiled(Transform parent, string name, Sprite sprite, Color color, float x, float y, float w, float h)
    {
        Image image = UiImage(parent, name, sprite, color, x, y, w, h);
        image.type = Image.Type.Tiled;
        return image;
    }

    private static TextMeshProUGUI UiText(Transform parent, string name, string text, float x, float y, float w, float h,
        float size, Color color, TextAlignmentOptions align, float spacing = 0f)
    {
        var label = UiRect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = uiFont != null ? uiFont : TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.characterSpacing = spacing;
        label.alignment = align;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    /// <summary>Colores de una opcion: 'normal' en reposo y 'selected' al elegirla (teclado o mouse).</summary>
    private static ColorBlock UiColors(Color normal, Color selected)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = normal;
        colors.highlightedColor = selected;
        colors.selectedColor = selected;
        colors.pressedColor = UiPressed;
        colors.disabledColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        return colors;
    }

    /// <summary>
    /// Boton de solo texto con el farolito a la izquierda cuando esta elegido (inicio y final).
    /// El texto es blanco: el color real lo pone el tinte del boton.
    /// </summary>
    private static Button UiMenuButton(Transform parent, string name, string text, float x, float y,
        Sprite marker, Color normal, Color selected, float size = 17f)
    {
        TextMeshProUGUI label = UiText(parent, name, text, x, y, 200f, 28f, size, Color.white, TextAlignmentOptions.Left, 14f);
        label.raycastTarget = true; // el texto recibe el clic
        Image lantern = UiImage(label.transform, "Farol", marker, Color.white, -19f, 6.5f, 11f, 15f);

        var button = label.gameObject.AddComponent<Button>();
        button.targetGraphic = label;
        button.colors = UiColors(normal, selected);
        label.gameObject.AddComponent<SelectOnHover>();
        label.gameObject.AddComponent<MenuItemMarker>().Setup(lantern);
        return button;
    }

    /// <summary>Opcion del afiche: texto en tinta y un cuadradito rojo cuando esta elegida.</summary>
    private static Button UiPosterButton(Transform poster, string name, string text, float x, float y)
    {
        TextMeshProUGUI label = UiText(poster, name, text, x, y, 180f, 24f, 15f, Color.white, TextAlignmentOptions.Left);
        label.raycastTarget = true;
        Image square = UiBox(label.transform, "Marca", UiRed, -16f, 8f, 8f, 8f);

        var button = label.gameObject.AddComponent<Button>();
        button.targetGraphic = label;
        button.colors = UiColors(UiInkSoft, UiInk);
        label.gameObject.AddComponent<SelectOnHover>();
        label.gameObject.AddComponent<MenuItemMarker>().Setup(square);
        return button;
    }

    /// <summary>
    /// Arriba y abajo con el teclado: cada opcion apunta a la anterior y a la siguiente
    /// (la ultima vuelve a la primera). Explicito para que nunca salte a otro panel.
    /// </summary>
    private static void UiChain(params Selectable[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            Navigation nav = items[i].navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnUp = items[(i - 1 + items.Length) % items.Length];
            nav.selectOnDown = items[(i + 1) % items.Length];
            nav.selectOnLeft = null;
            nav.selectOnRight = null;
            items[i].navigation = nav;
        }
    }
}
