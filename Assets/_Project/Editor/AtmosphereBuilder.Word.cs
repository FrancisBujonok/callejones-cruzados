using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Paso 46: la palabra de la feria (FairWord, WordTrail).
///
/// - El dibujo (Glyph): una letra inventada, dibujada con # en una grilla de 16 x 16. De ahi salen
///   tres texturas: la palabra escrita con marcador (encima de los afiches del gato), la palabra
///   pintada con pintura roja que chorrea (en las paredes de los callejones) y la de la notita del
///   bolsillo.
/// - La voz: la palabra dicha por seis voces sintetizadas (hombre, mujer, senora, nene y dos
///   susurros), con el mismo sistema que los demas sonidos (AtmosphereBuilder.Audio.cs).
/// - En la feria: la palabra encima de cada afiche del gato (WordMark) y el objeto "LaPalabra"
///   (WordTrail), que la hace decir a la gente.
///
/// Para cambiar el dibujo: Glyph (y despues Callejones > Feria de dia, Callejones > Menus en la
/// escena Prototipo y Callejones > Ecos de la feria). Para cambiar como suena: WordPhones y
/// WordVoices, y la palabra escrita en FairWord.Sound.
/// </summary>
public static partial class AtmosphereBuilder
{
    // ================================================================== el dibujo

    /// <summary>La letra inventada. '#' = tinta. Se puede redibujar (16 columnas x 16 filas).</summary>
    private static readonly string[] Glyph =
    {
        "................",
        "......##........",
        ".....#..#.......",
        ".....#..#.......",
        "......##........",
        ".......#........",
        "..###########...",
        ".......#.....#..",
        "......#......#..",
        ".....#......#...",
        "....#......#....",
        "...#......#.....",
        "..#......#......",
        "........#.......",
        "..##...#...##...",
        "..##.......##...",
    };

    private const string WordDir = Root + "/Textures/Feria";

    /// <summary>
    /// Pinta la letra en una textura de 'size' x 'size' (fondo transparente). 'cell' = pixeles por
    /// casillero. 'rough' = cuanto se desborda el trazo (marcador). 'drips' = chorreados (pintura).
    /// </summary>
    private static Texture2D GlyphTexture(string dir, string name, int size, int cell, Color ink, float rough, bool drips, bool mipmaps, int seed)
    {
        EnsureFolder(dir);
        var px = new Color32[size * size];
        var r = new System.Random(seed);
        int gw = Glyph[0].Length * cell, gh = Glyph.Length * cell;
        int ox = (size - gw) / 2, oy = (size - gh) / 2;
        var filled = new bool[size, size];

        for (int gy = 0; gy < Glyph.Length; gy++)
            for (int gx = 0; gx < Glyph[gy].Length; gx++)
            {
                if (Glyph[gy][gx] != '#') continue;
                for (int a = 0; a < cell; a++)
                    for (int b = 0; b < cell; b++)
                    {
                        int x = ox + gx * cell + a, y = oy + gy * cell + b; // y hacia abajo
                        if (x >= 0 && x < size && y >= 0 && y < size) filled[x, y] = true;
                    }
            }

        // El trazo se desborda un poco (como un marcador que no es perfecto).
        if (rough > 0f)
        {
            var extra = new bool[size, size];
            for (int x = 1; x < size - 1; x++)
                for (int y = 1; y < size - 1; y++)
                    if (!filled[x, y] && (filled[x - 1, y] || filled[x + 1, y] || filled[x, y - 1] || filled[x, y + 1]) && r.NextDouble() < rough)
                        extra[x, y] = true;
            for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) if (extra[x, y]) filled[x, y] = true;
        }

        // Chorreados: algunos trazos chorrean para abajo.
        if (drips)
            for (int x = 0; x < size; x++)
                for (int y = size - 2; y >= 0; y--)
                    if (filled[x, y] && !filled[x, y + 1] && r.NextDouble() < 0.3)
                    {
                        int len = 2 + r.Next(9);
                        for (int k = 1; k <= len && y + k < size; k++) filled[x, y + k] = true;
                    }

        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
            {
                if (!filled[x, y]) { px[(size - 1 - y) * size + x] = new Color32(0, 0, 0, 0); continue; }
                Color c = ink * (0.85f + 0.15f * (float)r.NextDouble());
                c.a = 1f;
                px[(size - 1 - y) * size + x] = c; // las filas del PNG van de abajo para arriba
            }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        string path = dir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Default;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = mipmaps;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.alphaIsTransparency = true;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>La de la notita del bolsillo (blanca: la interfaz la tine con el color de la tinta).</summary>
    private static void EnsureWordUiTexture()
    {
        GlyphTexture(UiDir, "UI_Palabra", 48, 3, Color.white, 0f, false, false, 4601);
    }

    /// <summary>Escrita con marcador rojo (feria). Recorte por alfa y las dos caras.</summary>
    private static Material WordMarkerMaterial()
    {
        // Marcador rojo: sobre la fotocopia en blanco y negro se ve de lejos.
        Texture2D tex = GlyphTexture(WordDir, "Palabra_Marcador", 64, 4, Hex("#B3261E"), 0.15f, false, true, 4602);
        Material m = Mat("PalabraMarcador", Color.white, 0.1f, baseMap: tex);
        Cutout(m);
        return m;
    }

    /// <summary>Pintada en las paredes (callejones). Con un poco de brillo propio para que se vea de noche.</summary>
    private static Material WordPaintMaterial()
    {
        Texture2D tex = GlyphTexture(WordDir, "Palabra_Pintura", 64, 3, Hex("#9A2A1C"), 0.25f, true, true, 4603);
        Material m = Mat("PalabraPintura", Color.white, 0.1f, 0f, null, Color.white * 0.3f, tex, tex);
        Cutout(m);
        return m;
    }

    // ================================================================== la voz

    /// <summary>Un sonido de la palabra: a que altura del largo (0 a 1), los formantes y el volumen.</summary>
    private struct WordPhone
    {
        public float t, f1, f2, f3, amp;
        public WordPhone(float t, float f1, float f2, float f3, float amp) { this.t = t; this.f1 = f1; this.f2 = f2; this.f3 = f3; this.amp = amp; }
    }

    /// <summary>
    /// "o-yu-né": cada vocal tiene sus formantes (las resonancias que la hacen sonar a "o" o a "e").
    /// Entre un punto y el siguiente se pasa de a poco, como la boca al hablar.
    /// </summary>
    private static readonly WordPhone[] WordPhones =
    {
        new WordPhone(0.00f, 450f, 850f, 2400f, 0f),
        new WordPhone(0.05f, 500f, 900f, 2450f, 0.9f),   // o
        new WordPhone(0.17f, 500f, 900f, 2450f, 0.9f),
        new WordPhone(0.24f, 280f, 2150f, 2900f, 0.65f), // y
        new WordPhone(0.31f, 320f, 820f, 2300f, 0.85f),  // u
        new WordPhone(0.42f, 320f, 820f, 2300f, 0.8f),
        new WordPhone(0.47f, 260f, 1450f, 2500f, 0.3f),  // n (nasal: baja el volumen)
        new WordPhone(0.53f, 260f, 1450f, 2500f, 0.3f),
        new WordPhone(0.59f, 440f, 1950f, 2650f, 1f),    // e (la que lleva el acento)
        new WordPhone(0.86f, 430f, 1900f, 2600f, 0.8f),
        new WordPhone(1.00f, 420f, 1850f, 2550f, 0f),
    };

    /// <summary>La entonacion: cuanto sube o baja el tono a lo largo de la palabra (sube en "né").</summary>
    private static readonly Vector2[] WordPitch =
    {
        new Vector2(0f, 1.02f), new Vector2(0.3f, 0.97f), new Vector2(0.5f, 0.95f),
        new Vector2(0.6f, 1.15f), new Vector2(0.75f, 1.05f), new Vector2(1f, 0.82f),
    };

    /// <summary>Las seis voces: tono (Hz), formantes (1 = adulto hombre), velocidad, vibrato, susurro.</summary>
    private static readonly (string name, float f0, float formants, float speed, float vibrato, bool whisper)[] WordVoices =
    {
        ("Hombre", 112f, 1.0f, 1.0f, 0f, false),
        ("Mujer", 205f, 1.13f, 1.05f, 0f, false),
        ("Senora", 178f, 1.08f, 0.82f, 0.025f, false),
        ("Nene", 285f, 1.25f, 1.1f, 0f, false),
        ("SusurroHombre", 0f, 1.0f, 0.9f, 0f, true),
        ("SusurroMujer", 0f, 1.13f, 0.95f, 0f, true),
    };

    private static AudioClip[] BuildWordVoices()
    {
        var clips = new AudioClip[WordVoices.Length];
        for (int i = 0; i < WordVoices.Length; i++)
        {
            var v = WordVoices[i];
            clips[i] = GetOrCreateSound("Palabra_" + v.name, 0.8f / v.speed, 4610 + i, false,
                (o, r) => SynthWord(o, r, v.f0, v.formants, v.vibrato, v.whisper));
        }
        return clips;
    }

    /// <summary>
    /// Sintesis "fuente y filtro": un pulso (las cuerdas vocales; ruido si es un susurro) pasa por
    /// tres filtros de banda puestos en los formantes de cada vocal. Al final, un rebote corto
    /// (como si sonara en la calle y no adentro de la cabeza).
    /// </summary>
    private static void SynthWord(float[] o, System.Random r, float f0, float formantScale, float vibrato, bool whisper)
    {
        int n = o.Length;
        double phase = 0;
        float prev = 0f, jitter = 0f, lp = 0f;
        float aLp = OnePole(whisper ? 5200f : 3800f);
        var b1 = new Svf();
        var b2 = new Svf();
        var b3 = new Svf();
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            WordAt(t, out float f1, out float f2, out float f3, out float amp);

            float src;
            if (whisper) src = Bipolar(r) * 0.5f;
            else
            {
                jitter = jitter * 0.995f + Bipolar(r) * 0.005f; // el tono no es perfecto
                float f = f0 * PitchAt(t) * (1f + jitter) * (1f + vibrato * Mathf.Sin(2f * Mathf.PI * 5.5f * i / SampleRate));
                phase += f / SampleRate;
                if (phase >= 1.0) phase -= 1.0;
                float pulse = phase < 0.6 ? Mathf.Pow(Mathf.Sin(Mathf.PI * (float)phase / 0.6f), 2f) : 0f;
                src = (pulse - prev) * 6f + Bipolar(r) * 0.02f; // la derivada del pulso suena a voz; un poco de aire
                prev = pulse;
            }

            if (i % 32 == 0)
            {
                float s = formantScale;
                b1.Set(f1 * s, f1 * s / 70f);
                b2.Set(f2 * s, f2 * s / 90f);
                b3.Set(f3 * s, f3 * s / 140f);
            }
            float y = b1.BandN(src) + b2.BandN(src) * 0.55f + b3.BandN(src) * 0.3f;
            lp += aLp * (y - lp);
            o[i] = lp * amp;
        }

        // Un rebote corto, a 28 ms.
        int delay = Mathf.RoundToInt(0.028f * SampleRate);
        for (int i = n - 1; i >= delay; i--) o[i] += o[i - delay] * 0.22f;
    }

    private static void WordAt(float t, out float f1, out float f2, out float f3, out float amp)
    {
        for (int k = 1; k < WordPhones.Length; k++)
        {
            if (t > WordPhones[k].t && k < WordPhones.Length - 1) continue;
            WordPhone a = WordPhones[k - 1], b = WordPhones[k];
            float u = Mathf.InverseLerp(a.t, b.t, t);
            u = u * u * (3f - 2f * u); // suave al entrar y al salir
            f1 = Mathf.Lerp(a.f1, b.f1, u); f2 = Mathf.Lerp(a.f2, b.f2, u); f3 = Mathf.Lerp(a.f3, b.f3, u);
            amp = Mathf.Lerp(a.amp, b.amp, u);
            return;
        }
        f1 = 500f; f2 = 1500f; f3 = 2500f; amp = 0f;
    }

    private static float PitchAt(float t)
    {
        for (int k = 1; k < WordPitch.Length; k++)
            if (t <= WordPitch[k].x)
                return Mathf.Lerp(WordPitch[k - 1].y, WordPitch[k].y, Mathf.InverseLerp(WordPitch[k - 1].x, WordPitch[k].x, t));
        return WordPitch[WordPitch.Length - 1].y;
    }

    // ================================================================== en la feria

    /// <summary>
    /// La palabra escrita encima de cada afiche del gato (WordMark) y el objeto "LaPalabra"
    /// (WordTrail) con las voces. Va despues de la gente y del recorrido del gato.
    /// </summary>
    private static void BuildFairWord(Transform world, FairMats f)
    {
        Material marker = WordMarkerMaterial();
        int marks = 0;
        if (f.gatoBuscado != null)
            foreach (MeshRenderer poster in world.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (poster.sharedMaterial != f.gatoBuscado) continue;
                // Encima de la foto del gato, del lado derecho, apenas delante (el Quad se ve desde -Z).
                Vector3 s = poster.transform.lossyScale;
                const float side = 0.2f; // metros
                MeshRenderer mark = SignFace(poster.transform, "Palabra", new Vector3(0.22f, 0.12f, -0.01f), Vector2.one, 0f, marker);
                mark.transform.localScale = new Vector3(side / Mathf.Max(0.01f, Mathf.Abs(s.x)), side / Mathf.Max(0.01f, Mathf.Abs(s.y)), 1f);
                mark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mark.gameObject.AddComponent<WordMark>();
                marks++;
            }
        if (marks == 0) Debug.LogWarning("[Callejones] No encontre afiches del gato para escribirles la palabra.");

        Transform g = Group(world, "LaPalabra");
        AudioClip[] voices = BuildWordVoices();
        var mouths = new AudioSource[2];
        for (int i = 0; i < mouths.Length; i++)
        {
            mouths[i] = NewSource(g, "Boca" + i, null, false, 60);
            Make3D(mouths[i], 1.5f, 14f);
        }
        CatTrail trail = world.GetComponentInChildren<CatTrail>(true);
        if (trail == null) Debug.LogWarning("[Callejones] No encontre el recorrido del gato: la palabra queda en el primer tramo.");
        g.gameObject.AddComponent<WordTrail>().Setup(trail, new Vector3((AlleyX0 + AlleyX1) * 0.5f, 1.5f, FairBackZ), voices, mouths);
    }
}
