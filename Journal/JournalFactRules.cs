using System;
using System.Collections.Generic;
using System.Text;

namespace ProjetMogus.Journal;

/// <summary>Où part un fait que seul un joueur connaît.</summary>
public enum FactRoute
{
    /// <summary>Nulle part : réglage décoché, ou pas de partie en cours.</summary>
    None,

    /// <summary>Ce joueur est l'hôte : écrit tout de suite dans son journal, sans rien envoyer.</summary>
    Direct,

    /// <summary>Envoyé à l'hôte seul.</summary>
    ToHost,
}

/// <summary>
/// Sorte d'un fait, sur un octet. Un numéro ne change jamais et n'est jamais réutilisé : il est
/// lu par l'hôte, qui écrit le nom en clair dans son journal.
/// </summary>
public enum FactKind : byte
{
    /// <summary>Message illisible ou sorte inconnue : rien n'est écrit.</summary>
    Invalid = 0,

    /// <summary>Ce jeu rapporte ses faits (envoyé une fois, à la fin de l'introduction).</summary>
    Reporting = 1,

    /// <summary>Ce joueur ferme les portes d'une salle. Code : la salle.</summary>
    DoorsClosed = 2,

    /// <summary>Il ouvre la fenêtre d'une tâche. Code : le type de tâche ; nombre : son numéro.</summary>
    TaskOpened = 3,

    /// <summary>Il referme la fenêtre d'une tâche, finie ou non. Mêmes champs.</summary>
    TaskClosed = 4,

    /// <summary>Il ouvre une autre fenêtre du jeu. Code : <see cref="WindowKind"/> ; texte : sa classe si elle est inconnue.</summary>
    WindowOpened = 5,

    /// <summary>Il la referme. Code : <see cref="WindowKind"/>.</summary>
    WindowClosed = 6,

    /// <summary>Son meurtre est arrêté. Cible : la victime épargnée ; code : par quoi.</summary>
    KillBlocked = 7,

    /// <summary>Médium : il commence à interroger une âme. Cible : le mort.</summary>
    MediumAsk = 8,

    /// <summary>Médium : l'âme répond. Cible : le mort ; code : l'indice et l'information en plus ; nombre : le rôle ou la couleur révélés.</summary>
    MediumAnswer = 9,

    /// <summary>Chasseur de primes : nouvelle prime. Cible : la prime.</summary>
    BountyNew = 10,

    /// <summary>Chasseur de primes : il frappe. Cible : la victime ; code : 1 si c'est sa prime.</summary>
    BountyKill = 11,

    /// <summary>Détective : rapport d'un corps. Cible : le mort ; code : ce qu'il apprend.</summary>
    DetectiveReport = 12,

    /// <summary>Médecin : rapport d'un corps. Cible : le mort.</summary>
    MedicReport = 13,

    /// <summary>Trappeur : il lit le rapport d'un piège. Code : le numéro du piège.</summary>
    TrapperList = 14,

    /// <summary>Faiseur de portails : il lit le journal des passages. Code : leur nombre.</summary>
    PortalLog = 15,

    /// <summary>Ingénieur : réparation à distance. Code : les sabotages réparés, un bit chacun.</summary>
    EngineerRepair = 16,

    /// <summary>Ninja : il marque un joueur. Cible : ce joueur.</summary>
    NinjaMark = 17,

    /// <summary>Ninja : il tente l'assassinat. Cible : le joueur marqué ; code : l'issue.</summary>
    NinjaStrike = 18,

    /// <summary>Devin : il annonce un rôle. Cible : le joueur visé ; code : l'issue ; nombre : le rôle annoncé.</summary>
    GuesserGuess = 19,

    /// <summary>Morphling : il prend un échantillon. Cible : ce joueur.</summary>
    MorphlingSample = 20,

    /// <summary>Traqueur : il suit un joueur. Cible : ce joueur.</summary>
    TrackerTrack = 21,

    /// <summary>Les menottes posées en secret sur ce joueur se déclenchent.</summary>
    CuffsTriggered = 22,
}

/// <summary>Fenêtre du jeu ouverte par un joueur, hors tâches, sur un octet.</summary>
public enum WindowKind : byte
{
    /// <summary>Fenêtre que le mod ne connaît pas : sa classe est envoyée en texte.</summary>
    Other = 0,
    Admin = 1,
    Vitals = 2,
    Cameras = 3,
    DoorLog = 4,
    Door = 5,
    EmergencyButton = 6,
    Binoculars = 7,
    SpawnChoice = 8,
}

/// <summary>Champs qu'un fait transporte après sa sorte ; ceux qu'il n'a pas ne sont pas envoyés.</summary>
[Flags]
public enum FactFields : byte
{
    None = 0,
    Target = 1,
    Code = 2,
    Number = 4,
    Text = 8,
}

/// <summary>Un fait tel qu'il voyage : sa sorte, un joueur visé, un code, un nombre, un texte.</summary>
public readonly record struct Fact(FactKind Kind, byte? Target = null, byte Code = 0, uint Number = 0, string Text = "");

/// <summary>
/// Faits connus d'un seul joueur (lot 5 du journal de partie) : console ou tâche ouverte, portes
/// fermées, ce qu'un rôle fait ou apprend sans que les autres le sachent. Le jeu de ce joueur le
/// rapporte à l'hôte seul, qui l'écrit dans son journal ; les autres joueurs ne reçoivent rien.
/// </summary>
/// <remarks>
/// Le message est fait pour être compris de l'hôte, pas lu par un humain (demande de
/// l'utilisateur, 27 décembre 2026) : un octet pour la sorte, puis seulement les champs que cette
/// sorte porte, soit un à quatre octets pour presque tous les faits. Rien de ce que l'hôte sait
/// déjà ne voyage : ni durée (il date lui-même ce qu'il reçoit), ni pseudo, ni phrase traduite.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </remarks>
public static class JournalFactRules
{
    /// <summary>Octet envoyé quand le fait ne vise personne.</summary>
    public const byte NoTarget = byte.MaxValue;

    /// <summary>Caractères au plus du seul texte envoyé (la classe d'une fenêtre inconnue).</summary>
    public const int MaxText = 60;

    /// <summary>Faits au plus par fenêtre de temps, par joueur : au-delà, ils ne partent pas.</summary>
    public const int MaxFacts = 40;

    /// <summary>Durée de cette fenêtre, en secondes.</summary>
    public const double WindowSeconds = 10;

    /// <summary>Secondes entre deux regards sur ce que le joueur local a d'ouvert.</summary>
    public const float PollSeconds = 0.25f;

    /// <summary>Code de <see cref="FactKind.KillBlocked"/> : le bouclier de début de partie.</summary>
    public const byte ByFirstShield = 1;

    /// <summary>Codes de <see cref="FactKind.DetectiveReport"/> : ce que le rapport apprend.</summary>
    public const byte LearnedNothing = 0;

    /// <summary>Le nom du tueur.</summary>
    public const byte LearnedKiller = 1;

    /// <summary>Que le tueur porte une couleur claire.</summary>
    public const byte LearnedLightColor = 2;

    /// <summary>Que le tueur porte une couleur sombre.</summary>
    public const byte LearnedDarkColor = 3;

    private const byte ExtraBit = 0x80;

    /// <summary>
    /// Où part un fait. Le réglage est celui de l'hôte, transmis à tous : décoché, plus aucun
    /// joueur n'envoie rien, sans relancer la partie.
    /// </summary>
    public static FactRoute RouteOf(bool enabled, bool inGame, bool isHost) =>
        !enabled || !inGame ? FactRoute.None : isHost ? FactRoute.Direct : FactRoute.ToHost;

    /// <summary>Champs que porte cette sorte de fait ; les autres ne sont ni envoyés ni lus.</summary>
    public static FactFields FieldsOf(FactKind kind) => kind switch
    {
        FactKind.DoorsClosed or FactKind.WindowClosed or FactKind.TrapperList or FactKind.PortalLog or FactKind.EngineerRepair => FactFields.Code,
        FactKind.TaskOpened or FactKind.TaskClosed => FactFields.Code | FactFields.Number,
        FactKind.WindowOpened => FactFields.Code | FactFields.Text,
        FactKind.KillBlocked or FactKind.BountyKill or FactKind.DetectiveReport or FactKind.NinjaStrike => FactFields.Target | FactFields.Code,
        FactKind.MediumAnswer or FactKind.GuesserGuess => FactFields.Target | FactFields.Code | FactFields.Number,
        FactKind.MediumAsk or FactKind.BountyNew or FactKind.MedicReport or FactKind.NinjaMark or FactKind.MorphlingSample
            or FactKind.TrackerTrack => FactFields.Target,
        _ => FactFields.None,
    };

    /// <summary>
    /// Octets d'un fait : sa sorte, puis ses champs dans l'ordre joueur visé, code, nombre, texte.
    /// Le nombre prend un octet tant qu'il est sous 128 ; le texte, toujours en dernier, n'a pas
    /// de longueur à lui : il va jusqu'au bout du message, et ne coûte rien quand il est vide.
    /// </summary>
    public static byte[] Pack(Fact fact)
    {
        var fields = FieldsOf(fact.Kind);
        var bytes = new List<byte>(8) { (byte)fact.Kind };
        if (fields.HasFlag(FactFields.Target)) bytes.Add(fact.Target ?? NoTarget);
        if (fields.HasFlag(FactFields.Code)) bytes.Add(fact.Code);
        if (fields.HasFlag(FactFields.Number))
        {
            var left = fact.Number;
            do
            {
                var part = (byte)(left & 0x7F);
                left >>= 7;
                bytes.Add(left > 0 ? (byte)(part | 0x80) : part);
            }
            while (left > 0);
        }

        if (fields.HasFlag(FactFields.Text) && !string.IsNullOrEmpty(fact.Text))
        {
            var text = fact.Text.Length <= MaxText ? fact.Text : fact.Text[..MaxText];
            bytes.AddRange(Encoding.UTF8.GetBytes(text));
        }

        return bytes.ToArray();
    }

    /// <summary>Le fait relu de ses octets ; de sorte <see cref="FactKind.Invalid"/> s'ils sont illisibles.</summary>
    public static Fact Unpack(IReadOnlyList<byte> bytes)
    {
        var invalid = new Fact(FactKind.Invalid);
        if (bytes.Count == 0) return invalid;

        var kind = (FactKind)bytes[0];
        if (kind == FactKind.Invalid || !Enum.IsDefined(typeof(FactKind), kind)) return invalid;

        var fields = FieldsOf(kind);
        var at = 1;
        byte? target = null;
        byte code = 0;
        uint number = 0;
        var text = string.Empty;
        if (fields.HasFlag(FactFields.Target))
        {
            if (at >= bytes.Count) return invalid;
            target = bytes[at] == NoTarget ? null : bytes[at];
            at++;
        }

        if (fields.HasFlag(FactFields.Code))
        {
            if (at >= bytes.Count) return invalid;
            code = bytes[at++];
        }

        if (fields.HasFlag(FactFields.Number))
        {
            var shift = 0;
            while (true)
            {
                if (at >= bytes.Count || shift > 28) return invalid;
                var part = bytes[at++];
                number |= (uint)(part & 0x7F) << shift;
                if ((part & 0x80) == 0) break;
                shift += 7;
            }
        }

        if (fields.HasFlag(FactFields.Text) && at < bytes.Count)
        {
            var rest = new byte[bytes.Count - at];
            for (var index = 0; index < rest.Length; index++) rest[index] = bytes[at + index];
            text = Encoding.UTF8.GetString(rest);
            at = bytes.Count;
        }

        // Des octets en trop : le message n'est pas celui qu'on croit.
        return at == bytes.Count ? new Fact(kind, target, code, number, text) : invalid;
    }

    /// <summary>Nom écrit dans le journal : « TaskOpened » donne « task_opened ».</summary>
    public static string Snake(string name)
    {
        var text = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            var letter = name[index];
            if (char.IsUpper(letter) && index > 0) text.Append('_');
            text.Append(char.ToLowerInvariant(letter));
        }

        return text.ToString();
    }

    /// <summary>Sorte d'une fenêtre du jeu d'après le nom de sa classe.</summary>
    public static WindowKind WindowKindOf(string? className) => className switch
    {
        "VitalsMinigame" => WindowKind.Vitals,
        "SurveillanceMinigame" or "PlanetSurveillanceMinigame" => WindowKind.Cameras,
        "FungleSurveillanceMinigame" => WindowKind.Binoculars,
        "SecurityLogGame" => WindowKind.DoorLog,
        "DoorBreakerGame" or "DoorCardSwipeGame" or "MushroomDoorSabotageMinigame" => WindowKind.Door,
        "EmergencyMinigame" => WindowKind.EmergencyButton,
        "SpawnInMinigame" => WindowKind.SpawnChoice,
        _ => WindowKind.Other,
    };

    /// <summary>Nom d'une fenêtre écrit dans le journal : sa sorte, ou sa classe si elle est inconnue.</summary>
    public static string WindowName(byte code, string? className) =>
        code == (byte)WindowKind.Other || !Enum.IsDefined(typeof(WindowKind), code)
            ? string.IsNullOrEmpty(className) ? "other" : className
            : Snake(((WindowKind)code).ToString());

    /// <summary>Code de la réponse d'une âme : l'indice tiré, et un bit pour l'information en plus.</summary>
    public static byte MediumCode(int hint, bool extra) => (byte)((hint & 0x7F) | (extra ? ExtraBit : 0));

    /// <summary>Indice tiré, relu du code.</summary>
    public static int MediumHintOf(byte code) => code & 0x7F;

    /// <summary>Vrai si l'âme a donné l'information en plus.</summary>
    public static bool MediumExtraOf(byte code) => (code & ExtraBit) != 0;

    /// <summary>Ce qu'apprend le rapport du Détective, en clair.</summary>
    public static string LearnedName(byte code) => code switch
    {
        LearnedKiller => "killer",
        LearnedLightColor => "color_light",
        LearnedDarkColor => "color_dark",
        _ => "nothing",
    };

    /// <summary>Ajoute un sabotage réparé (son numéro, de 0 à 7) au code de l'Ingénieur.</summary>
    public static byte WithRepair(byte mask, int sabotage) =>
        sabotage is >= 0 and < 8 ? (byte)(mask | (1 << sabotage)) : mask;

    /// <summary>Numéros des sabotages réparés, relus du code.</summary>
    public static List<int> RepairsOf(byte mask)
    {
        var repairs = new List<int>();
        for (var bit = 0; bit < 8; bit++)
        {
            if ((mask & (1 << bit)) != 0) repairs.Add(bit);
        }

        return repairs;
    }

    /// <summary>
    /// Garde-fou contre un envoi en rafale (une erreur qui rapporterait le même fait à chaque
    /// image) : au plus <see cref="MaxFacts"/> faits par fenêtre de <see cref="WindowSeconds"/>.
    /// </summary>
    public sealed class Budget
    {
        private readonly Queue<double> _sent = new();

        /// <summary>Vrai si un fait peut partir à cet instant ; il est alors compté.</summary>
        public bool Allows(double now)
        {
            while (_sent.Count > 0 && now - _sent.Peek() >= WindowSeconds) _sent.Dequeue();
            if (_sent.Count >= MaxFacts) return false;

            _sent.Enqueue(now);
            return true;
        }

        /// <summary>Nouvelle partie : le compte repart de zéro.</summary>
        public void Reset() => _sent.Clear();
    }
}
