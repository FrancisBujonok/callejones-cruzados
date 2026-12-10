/// <summary>
/// Paso 46: la palabra de la feria. Una palabra que el personaje no entiende y que va cambiando de
/// lugar: primero esta escrita en las cosas (los afiches del gato), despues la dice la gente entre
/// ellos y al final se la dicen a el. Cada vez el personaje cree que quiere decir otra cosa
/// (Ideas). Nunca se confirma.
///
/// Es "static", como FairPocket: sobrevive al cambio de escena, asi los callejones (FairEchoes) y
/// el bolsillo (PocketView) saben que vio, que escucho y que cree. Se vacia con FairPocket.ResetAll.
///
/// Para cambiar la palabra: Sound (como suena, en minusculas). Las lineas que la usan dicen
/// {palabra} (o {Palabra}, con mayuscula) y se completan solas con Format. El dibujo esta en
/// AtmosphereBuilder.Word.cs (Glyph) y la voz se arma ahi tambien.
/// </summary>
public static class FairWord
{
    /// <summary>Como suena la palabra (lo que el personaje cree escuchar).</summary>
    public const string Sound = "oyuné";

    /// <summary>Lo que el personaje va creyendo, en orden. Idea es el indice de la ultima.</summary>
    public static readonly string[] Ideas =
    {
        "Debe ser como le dicen al gato acá.",
        "No es como le dicen al gato. La dicen mirando todos para el mismo lado.",
        "Creo que me la están diciendo a mí.",
    };

    /// <summary>La ultima idea (-1: todavia ninguna).</summary>
    public static int Idea { get; private set; } = -1;
    /// <summary>La vio escrita (en un afiche).</summary>
    public static bool Seen { get; private set; }
    /// <summary>La escucho (alguien la dijo).</summary>
    public static bool Heard { get; private set; }
    /// <summary>Cuantos afiches con la palabra vio de cerca.</summary>
    public static int MarksSeen { get; private set; }
    /// <summary>Cuantas veces la escucho.</summary>
    public static int TimesHeard { get; private set; }

    public static bool Known => Seen || Heard;
    public static string CurrentIdea => Idea >= 0 && Idea < Ideas.Length ? Ideas[Idea] : "";

    /// <summary>Completa {palabra} y {Palabra} en una linea.</summary>
    public static string Format(string line)
    {
        if (string.IsNullOrEmpty(line)) return line;
        string upper = Sound.Length > 0 ? char.ToUpper(Sound[0]) + Sound.Substring(1) : Sound;
        return line.Replace("{palabra}", Sound).Replace("{Palabra}", upper);
    }

    public static bool HasWord(string line) =>
        !string.IsNullOrEmpty(line) && (line.Contains("{palabra}") || line.Contains("{Palabra}"));

    public static void MarkSeen()
    {
        MarksSeen++;
        Seen = true;
        FairPocket.SetFlag("PalabraVista");
        FairPocket.Touch();
    }

    public static void MarkHeard()
    {
        TimesHeard++;
        Heard = true;
        FairPocket.Touch();
    }

    /// <summary>Pasa a la idea 'index' (solo hacia adelante). Devuelve si cambio.</summary>
    public static bool SetIdea(int index)
    {
        if (index <= Idea || index >= Ideas.Length) return false;
        Idea = index;
        FairPocket.Touch();
        return true;
    }

    public static void Reset()
    {
        Idea = -1;
        Seen = Heard = false;
        MarksSeen = TimesHeard = 0;
    }
}
