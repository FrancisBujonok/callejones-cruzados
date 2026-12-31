using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paso 54: la conversación con mamá en el celular. Acá están los mensajes, las respuestas que se
/// pueden elegir y lo que hace llegar mensajes nuevos. Lo dibuja PhoneView.
///
/// Es "static", como FairPocket: sobrevive al cambio de escena. Se vacía al cargar la feria (FairUnease).
///
/// Cómo funciona la señal: casi siempre dice "Sin señal". Cuando llega un mensaje de mamá la señal
/// vuelve un rato (signalSeconds); lo que el jugador manda en ese rato sale ("Entregado"), y lo que
/// manda sin señal queda "Enviando…" hasta la próxima vez que vuelva. Por eso los mensajes de mamá
/// muestran dos horas: cuándo los mandó ella y cuándo llegaron.
///
/// Cuando lo raro de la feria pasa de 0.6 (Broken), lo que estaba "Enviando…" pasa a "No enviado",
/// ya no sale nada más, y vuelve a llegar "¿Llegaste bien?" con la misma hora del primero.
///
/// Mensajes por eventos (Trigger): "comer" (HeldItems), "show", "noche" y "raro" (PhoneView los mira).
/// Capitulo 2 (los callejones): "c2_tarde", "c2_cambio", "c2_miedo" y "c2_salida". Son de ejemplo:
/// los dialogos de verdad se escriben despues.
/// Capitulo 3 (el edificio, prototipo): "c3_porfin", "c3_piso", "c3_mira" y "c3_dormi", mas
/// Chapter3Signal (vuelve la señal para siempre) y AddMine (un mensaje tuyo que no escribiste).
/// Los dispara BuildingDirector. Paso 89: "c3_remera" y "c3_muchacho" los dispara YellowShirt.
/// Cada uno llega una sola vez, unos segundos después de lo que pasó, como en Fears to Fathom.
/// </summary>
public static class MamaChat
{
    public enum Kind { Day, Hers, Mine }
    public enum Status { None, Sending, Delivered, Read, NotSent }

    public class Message
    {
        public Kind kind;
        public string text;
        public string sent;     // la hora en que se mandó
        public string arrived;  // la hora en que llegó (vacío si llegó enseguida)
        public Status status;
    }

    private class Pending { public string id; public float at; public bool typingShown; }

    /// <summary>Un mensaje de mamá que llega por un evento: lo que dice, cuándo lo mandó y qué se le puede contestar.</summary>
    private struct Script { public string text, sent, choices; }

    private static readonly Dictionary<string, Script> Events = new Dictionary<string, Script>
    {
        { "comer", new Script { text = "Comé algo, no te quedes con lo del colectivo.", sent = "14:10", choices = "comer" } },
        { "show",  new Script { text = "¿Viste si hay fiesta? Tu abuela decía que en esos barrios siempre hay una.", sent = "16:40", choices = "show" } },
        { "noche", new Script { text = "Avisame cuando estés en el departamento. Aunque sea un punto.", sent = "", choices = "noche" } },
        { "raro",  new Script { text = "¿Llegaste bien?", sent = "14:02", choices = "raro" } },
        // Capitulo 2 (ejemplos). sent = "" quiere decir "lo mando recien".
        { "c2_tarde",  new Script { text = "Ya es de noche. ¿Encontraste el departamento?", sent = "", choices = "c2_tarde" } },
        { "c2_cambio", new Script { text = "Si te perdés, preguntale a alguien. No andes solo de noche.", sent = "", choices = "c2_cambio" } },
        { "c2_miedo",  new Script { text = "Te mando de nuevo la dirección. Fijate en el mapa.", sent = "19:58", choices = "c2_miedo" } },
        { "c2_salida", new Script { text = "Bueno. Dormí, mañana me contás.", sent = "", choices = "c2_salida" } },
        // Capitulo 3 (prototipo).
        { "c3_porfin", new Script { text = "¡Por fin! Ya me estaba preocupando.", sent = "", choices = "c3_porfin" } },
        { "c3_piso",   new Script { text = "Qué bueno. ¿En qué piso era?", sent = "", choices = "c3_piso" } },
        { "c3_mira",   new Script { text = "Mirá bien los números.", sent = "", choices = "c3_mira" } },
        { "c3_dormi",  new Script { text = "Ahora sí. Dormí.", sent = "", choices = "" } },
        // Paso 89: la remera amarilla. Dejan pensar quien es el de las pisadas; sin "c3_muchacho" queda abierto del todo.
        { "c3_remera",   new Script { text = "Ordenando encontré tu remera amarilla, la de cuando te perdiste en la feria. ¿Te acordás?", sent = "", choices = "c3_remera" } },
        { "c3_muchacho", new Script { text = "Te trajo un muchacho de la mano, los dos empapados. Nunca supimos quién era.", sent = "", choices = "" } },
    };

    private static readonly Dictionary<string, string[]> ChoiceSets = new Dictionary<string, string[]>
    {
        { "llegada", new[] { "Sí, llegué. Todo bien.", "Llegué. Todavía no encuentro el barrio.", NotNow } },
        { "comer",   new[] { "Sí, me compré unas brochetas.", "Ya comí, ma." } },
        { "show",    new[] { "Hay. Una feria enorme.", "No sé si es este barrio." } },
        { "noche",   new[] { ".", "Te aviso." } },
        { "raro",    new[] { "Ya te contesté, ma.", "Sí." } },
        { "c2_tarde",  new[] { "Todavía no. Estoy cerca.", "Sí, ya estoy.", NotNow } },
        { "c2_cambio", new[] { "No hay nadie a quien preguntar.", "Ok." } },
        { "c2_miedo",  new[] { "Ya la tengo. No figura.", "Gracias, ma." } },
        { "c2_salida", new[] { "Mañana te cuento.", "." } },
        { "c3_porfin", new[] { "Ya estoy en el hospedaje.", "Perdón, no tenía señal." } },
        { "c3_piso",   new[] { "En el cuarto.", "No me acuerdo." } },
        { "c3_mira",   new[] { "¿Qué números?", "Ok." } },
        { "c3_remera", new[] { "¿Me perdí?", "Un poco. Llovía." } },
    };

    /// <summary>La respuesta que no manda nada: guarda el celular.</summary>
    public const string NotNow = "(No contestar todavía)";

    public static readonly List<Message> Messages = new List<Message>();
    public static readonly List<string> Choices = new List<string>();

    /// <summary>Mensajes de mamá que llegaron con el celular guardado.</summary>
    public static int Unread { get; private set; }
    /// <summary>Lo raro pasó de 0.6: ya no sale nada.</summary>
    public static bool Broken { get; private set; }
    /// <summary>Mamá "está escribiendo…" (solo se ve con el celular en la mano).</summary>
    public static bool Typing { get; private set; }
    /// <summary>Hay señal (una o dos rayitas) hasta este momento (Time.time).</summary>
    public static float SignalUntil { get; private set; } = -1f;
    public static bool HasSignal => Time.time < SignalUntil;

    /// <summary>Avisa cuando cambia algo (PhoneView redibuja).</summary>
    public static event System.Action Changed;
    /// <summary>Avisa cuando llega un mensaje de mamá (PhoneView: sonido y aviso).</summary>
    public static event System.Action<Message> Arrived;
    /// <summary>Avisa cuando el jugador manda algo (true = salió o va a salir; false = no enviado).</summary>
    public static event System.Action<bool> SentSomething;

    private static readonly List<Pending> pending = new List<Pending>();
    private static readonly HashSet<string> fired = new HashSet<string>();
    private static float lastArrival = -999f;
    private static float deliverAt = -1f;

    private const float SignalSeconds = 25f;
    private const float MinGap = 14f;      // segundos mínimos entre dos mensajes de mamá
    private const float TypingSeconds = 1.4f;

    static MamaChat() { Reset(); }

    /// <summary>Todo como al bajar del colectivo: el historial de ayer y el "¿Llegaste bien?" sin contestar.</summary>
    public static void Reset()
    {
        Messages.Clear();
        Messages.Add(new Message { kind = Kind.Day, text = "AYER" });
        Messages.Add(new Message { kind = Kind.Hers, text = "¿Ya tenés el pasaje?", sent = "21:12" });
        Messages.Add(new Message { kind = Kind.Mine, text = "Sí. Salgo a las 6.", sent = "21:30", status = Status.Read });
        Messages.Add(new Message { kind = Kind.Hers, text = "Abrigate. Allá dicen que refresca a la noche.", sent = "21:31" });
        Messages.Add(new Message { kind = Kind.Day, text = "HOY" });
        Messages.Add(new Message { kind = Kind.Hers, text = "¿Llegaste bien?", sent = "14:02" });
        SetChoices("llegada");
        Unread = 1;
        Broken = false;
        Typing = false;
        SignalUntil = -1f;
        pending.Clear();
        fired.Clear();
        lastArrival = -999f;
        deliverAt = -1f;
        Changed?.Invoke();
    }

    /// <summary>Hace llegar el mensaje del evento 'id' dentro de 'delay' segundos (una sola vez por partida).</summary>
    public static void Trigger(string id, float delay)
    {
        if (!Events.ContainsKey(id) || !fired.Add(id)) return;
        float at = Time.time + delay;
        foreach (Pending p in pending) at = Mathf.Max(at, p.at + MinGap);
        at = Mathf.Max(at, lastArrival + MinGap);
        pending.Add(new Pending { id = id, at = at });

        if (id == "raro" && !Broken)
        {
            Broken = true;
            foreach (Message m in Messages)
                if (m.status == Status.Sending) m.status = Status.NotSent;
            Changed?.Invoke();
        }
    }

    /// <summary>Lo llama PhoneView cada cuadro. 'open' = el celular está en la mano; 'clock' = la hora.</summary>
    public static void Tick(bool open, string clock)
    {
        if (deliverAt > 0f && Time.time >= deliverAt)
        {
            deliverAt = -1f;
            DeliverWaiting();
        }

        for (int i = 0; i < pending.Count; i++)
        {
            Pending p = pending[i];
            if (Time.time < p.at) continue;
            // Con el celular en la mano primero se ve "escribiendo…".
            if (open && !p.typingShown)
            {
                p.typingShown = true;
                p.at = Time.time + TypingSeconds;
                Typing = true;
                if (!FullSignal) SignalUntil = Time.time + SignalSeconds;
                Changed?.Invoke();
                continue;
            }
            pending.RemoveAt(i);
            Arrive(p.id, open, clock);
            return; // uno por cuadro alcanza
        }
    }

    private static void Arrive(string id, bool open, string clock)
    {
        Script s = Events[id];
        string sent = string.IsNullOrEmpty(s.sent) ? clock : s.sent;
        var m = new Message { kind = Kind.Hers, text = s.text, sent = sent, arrived = sent == clock ? "" : clock };
        Messages.Add(m);
        SetChoices(s.choices);
        Typing = false;
        lastArrival = Time.time;
        if (!FullSignal) SignalUntil = Time.time + SignalSeconds;
        if (!open) Unread++;
        DeliverWaiting(); // con la señal sale lo que estaba esperando
        Arrived?.Invoke(m);
        Changed?.Invoke();
    }

    /// <summary>Capitulo 3: vuelve la señal para siempre y sale todo lo que habia quedado sin salir.</summary>
    public static void Chapter3Signal()
    {
        Broken = false;
        SignalUntil = float.MaxValue;
        foreach (Message m in Messages)
            if (m.status == Status.Sending || m.status == Status.NotSent) m.status = Status.Delivered;
        Changed?.Invoke();
    }

    /// <summary>Un mensaje "tuyo" que aparece solo, ya entregado (capitulo 3: "Llegué.").</summary>
    public static void AddMine(string text, string clock)
    {
        Messages.Add(new Message { kind = Kind.Mine, text = text, sent = clock, status = Status.Delivered });
        Choices.Clear();
        SentSomething?.Invoke(true); // suena el "mandar", aunque el celular este en el bolsillo
        Changed?.Invoke();
    }

    /// <summary>Hay señal fija (capitulo 3): cuatro rayitas.</summary>
    public static bool FullSignal => SignalUntil > 1e30f;

    /// <summary>El jugador eligió la respuesta 'index'. Devuelve false si era "no contestar todavía".</summary>
    public static bool Send(int index, string clock)
    {
        if (index < 0 || index >= Choices.Count) return false;
        string text = Choices[index];
        if (text == NotNow) return false;

        Status st = Broken ? Status.NotSent : Status.Sending;
        Messages.Add(new Message { kind = Kind.Mine, text = text, sent = clock, status = st });
        Choices.Clear();
        if (!Broken && HasSignal) deliverAt = Time.time + 1.5f;
        SentSomething?.Invoke(!Broken);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Lo vio: no quedan mensajes sin leer.</summary>
    public static void MarkRead()
    {
        if (Unread == 0) return;
        Unread = 0;
        Changed?.Invoke();
    }

    /// <summary>La hora del último mensaje de mamá (para "últ. vez hoy a las…").</summary>
    public static string LastSeen()
    {
        for (int i = Messages.Count - 1; i >= 0; i--)
            if (Messages[i].kind == Kind.Hers && !string.IsNullOrEmpty(Messages[i].sent)) return Messages[i].sent;
        return "";
    }

    private static void DeliverWaiting()
    {
        if (Broken) return;
        bool any = false;
        foreach (Message m in Messages)
            if (m.status == Status.Sending) { m.status = Status.Delivered; any = true; }
        if (any) Changed?.Invoke();
    }

    private static void SetChoices(string set)
    {
        Choices.Clear();
        if (ChoiceSets.TryGetValue(set, out string[] list)) Choices.AddRange(list);
    }
}
