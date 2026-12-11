using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paso 37: lo que el jugador lleva encima en la feria: monedas, la tarjeta de sellos y las cosas
/// que compra (la mascara de gato, la bolita de la ramune). Los premios de los juegos siguen en
/// FairPrizes.
///
/// Es "static": sobrevive al cambio de escena, asi el capitulo 2 puede preguntar, por ejemplo,
/// FairPocket.HasItem("Bolita") o FairPocket.PawStamp. Se vacia al cargar la feria (FairUnease).
///
/// Paso 48: al empezar ya lleva la llave del departamento ("Llave") y un mapa ("Mapa"): lo que
/// cuenta quien es el personaje sin decirlo.
///
/// La tarjeta tiene seis sellos (StampIds). Cuando se completa, aparece un septimo que no puso
/// nadie: una patita de gato (PawStamp). Lo muestra PocketView.
/// </summary>
public static class FairPocket
{
    public const int StartCoins = 20;
    public static readonly string[] StampIds = { "Aros", "Latas", "Peces", "Comida", "Bebida", "Mascara" };

    private static readonly HashSet<string> items = new HashSet<string>();
    private static readonly HashSet<string> stamps = new HashSet<string>();
    private static readonly HashSet<string> flags = new HashSet<string>();

    /// <summary>Paso 38: lo que le dijo la adivina (vacio si no fue). El papelito es el item "Papelito".</summary>
    public static string Fortune { get; private set; } = "";

    /// <summary>Paso 38: cosas que pasaron (por ejemplo "PalabraVista": vio la palabra escrita).</summary>
    public static bool HasFlag(string id) => flags.Contains(id);
    public static void SetFlag(string id) { if (!string.IsNullOrEmpty(id) && flags.Add(id)) Changed?.Invoke(); }

    /// <summary>Paso 46: avisa que algo cambio (lo usa FairWord para que el bolsillo se redibuje).</summary>
    public static void Touch() => Changed?.Invoke();

    public static void SetFortune(string text)
    {
        Fortune = text;
        AddItem("Papelito");
        Changed?.Invoke();
    }

    public static int Coins { get; private set; } = StartCoins;
    public static bool HasCard { get; private set; }
    /// <summary>La patita: el sello que aparecio solo al completar la tarjeta.</summary>
    public static bool PawStamp { get; private set; }
    public static bool CardComplete => HasCard && stamps.Count >= StampIds.Length;

    /// <summary>Avisa cada vez que cambia algo (lo usa PocketView para redibujar).</summary>
    public static event System.Action Changed;
    /// <summary>Avisa cuando se pone un sello nuevo (id del sello).</summary>
    public static event System.Action<string> Stamped;

    public static void ResetAll()
    {
        Coins = StartCoins;
        items.Clear();
        stamps.Clear();
        flags.Clear();
        Fortune = "";
        HasCard = false;
        PawStamp = false;
        FairPrizes.Clear();
        FairWord.Reset(); // Paso 46
        Offering = ""; OfferingName = ""; // Paso 47
        // Paso 48: lo que el personaje trae de antes de la feria (no se puede dejar en el altar).
        items.Add("Llave");
        items.Add("Mapa");
        Changed?.Invoke();
    }

    public static bool CanPay(int price) => Coins >= price;

    public static bool Pay(int price)
    {
        if (Coins < price) return false;
        Coins -= price;
        Changed?.Invoke();
        return true;
    }

    public static bool HasItem(string id) => items.Contains(id);
    public static void AddItem(string id) { if (items.Add(id)) Changed?.Invoke(); }

    /// <summary>Paso 47: ya no lo lleva (lo dejo en el altar). Sin el papelito, tampoco la frase.</summary>
    public static void RemoveItem(string id)
    {
        if (!items.Remove(id)) return;
        if (id == "Papelito") Fortune = "";
        Changed?.Invoke();
    }

    /// <summary>Paso 47: lo que dejo en el altar ("" si no dejo nada) y como se dice ("una moneda").</summary>
    public static string Offering { get; private set; } = "";
    public static string OfferingName { get; private set; } = "";

    public static void SetOffering(string id, string name)
    {
        Offering = id;
        OfferingName = name;
        Changed?.Invoke();
    }
    public static IEnumerable<string> Items => items;

    public static void TakeCard()
    {
        if (HasCard) return;
        HasCard = true;
        Changed?.Invoke();
    }

    public static bool HasStamp(string id) => stamps.Contains(id);

    /// <summary>Sella la tarjeta (si la tiene y el sello es nuevo). Devuelve si sello.</summary>
    public static bool Stamp(string id)
    {
        if (!HasCard || string.IsNullOrEmpty(id) || !stamps.Add(id)) return false;
        Changed?.Invoke();
        Stamped?.Invoke(id);
        return true;
    }

    public static void SetPaw()
    {
        if (PawStamp) return;
        PawStamp = true;
        Changed?.Invoke();
    }

    /// <summary>Para el editor: llenar la tarjeta de una (prueba).</summary>
    public static void DebugFillCard()
    {
        HasCard = true;
        foreach (string id in StampIds) Stamp(id);
    }
}
