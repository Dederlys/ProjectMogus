using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ProjetMogus.Journal;

/// <summary>
/// Mise en forme du journal d'évènements d'une partie (demande de l'utilisateur, 27 décembre
/// 2026 : de quoi rejouer une partie et en tirer des statistiques). Un fichier par partie, une
/// ligne JSON par évènement : <c>{"t":12.3,"e":"death","victim":4,…}</c>, où <c>t</c> compte les
/// secondes depuis le début de la partie et <c>e</c> nomme l'évènement.
/// </summary>
/// <remarks>
/// Le fichier est une donnée, pas un affichage (demande de l'utilisateur, 27 décembre 2026) :
/// noms d'évènements, de champs et valeurs en anglais, sous une forme qui ne dépend ni de la
/// langue du jeu ni de l'affichage (numéro de joueur, nom de classe du rôle, nom d'énumération).
/// Aucun texte traduit n'y entre ; les seuls textes libres sont les pseudos.
/// </remarks>
public static class GameJournalRules
{
    /// <summary>Version du format ; à monter dès qu'un évènement change de forme.</summary>
    public const int Schema = 1;

    /// <summary>Dossier des journaux, à côté du fichier de config du mod.</summary>
    public const string Folder = "ProjetMogus-games";

    /// <summary>Joueur mort, dans le dernier nombre d'une position.</summary>
    public const int FlagDead = 1;

    /// <summary>Joueur dans un évent, dans le dernier nombre d'une position.</summary>
    public const int FlagInVent = 2;

    /// <summary>Joueur hors de toute salle : celle qui est notée est seulement la plus proche.</summary>
    public const int FlagNearRoom = 4;

    /// <summary>Nom du fichier d'une partie : date, heure et carte, sans caractère interdit.</summary>
    public static string FileName(DateTime start, string map)
    {
        var safe = new StringBuilder();
        foreach (var letter in map ?? string.Empty)
        {
            if (char.IsLetterOrDigit(letter) || letter == '-') safe.Append(letter);
        }

        if (safe.Length == 0) safe.Append("map");
        return $"{start.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)}_{safe}.jsonl";
    }

    /// <summary>Une ligne du journal : l'heure dans la partie, le nom de l'évènement, puis ses champs.</summary>
    public static string Line(double seconds, string kind, IEnumerable<(string Key, object? Value)> fields)
    {
        var text = new StringBuilder(160);
        text.Append("{\"t\":");
        AppendNumber(text, seconds);
        text.Append(",\"e\":");
        AppendString(text, kind);
        foreach (var (key, value) in fields)
        {
            text.Append(',');
            AppendString(text, key);
            text.Append(':');
            AppendValue(text, value);
        }

        text.Append('}');
        return text.ToString();
    }

    /// <summary>
    /// Position d'un joueur : numéro, x, y, ses états additionnés (<see cref="FlagDead"/>,
    /// <see cref="FlagInVent"/>, <see cref="FlagNearRoom"/>), puis la salle (nom du jeu, ou rien
    /// sur une carte sans salle connue). Une liste plutôt qu'un objet : une position par joueur à
    /// chaque meurtre et à chaque signalement, puis deux fois par seconde.
    /// </summary>
    public static object?[] Position(byte playerId, float x, float y, bool dead, bool inVent, string? room, bool nearRoom) =>
        new object?[] { playerId, x, y, Flags(dead, inVent) + (room != null && nearRoom ? FlagNearRoom : 0), room };

    /// <summary>
    /// Boutons d'urgence qui restent à un joueur après son appel. Le jeu ne dit ce compte qu'au
    /// joueur lui-même : l'hôte le retrouve en comptant les appels au bouton qu'il a vus.
    /// </summary>
    public static int ButtonsLeft(int allowed, int used) => Math.Max(0, allowed - used);

    /// <summary>
    /// Vrai si ce début de manche en ouvre une nouvelle. MiraAPI en annonce un à la fin de chaque
    /// éjection, donc deux pour une réunion qui emporte aussi l'amoureux de l'éliminé.
    /// </summary>
    public static bool OpensRound(bool byIntro, bool meetingOpen, int roundsSoFar) =>
        byIntro ? roundsSoFar == 0 : meetingOpen;

    /// <summary>Secondes entre deux relevés de la position de tous les joueurs.</summary>
    public const float SampleSeconds = 0.5f;

    /// <summary>Relevés de position écrits avant que le fichier soit poussé sur le disque (5 secondes).</summary>
    public const int SamplesPerFlush = 10;

    /// <summary>Octets gardés d'une action sur un système de la carte ; le jeu en envoie un à quatre.</summary>
    public const int MaxSystemBytes = 8;

    /// <summary>Secondes au plus entre la demande de sabotage d'un joueur et le sabotage qu'on lui attribue.</summary>
    public const double SaboteurSeconds = 3;

    /// <summary>États d'un joueur dans un relevé de position.</summary>
    public static int Flags(bool dead, bool inVent) => (dead ? FlagDead : 0) + (inVent ? FlagInVent : 0);

    /// <summary>
    /// Ligne d'un relevé de position : <c>{"t":12.5,"e":"p","p":[[numéro,x,y,états],…]}</c>. Sans
    /// la salle, trop chère à chercher deux fois par seconde : elle se retrouve après coup avec
    /// les contours de salles écrits une fois par partie (évènement « map »). Le texte est
    /// écrit dans un tampon gardé d'un relevé à l'autre.
    /// </summary>
    public static void PositionsLine(StringBuilder text, double seconds, IReadOnlyList<(byte Id, float X, float Y, int Flags)> players)
    {
        text.Clear();
        text.Append("{\"t\":");
        AppendNumber(text, seconds);
        text.Append(",\"e\":\"p\",\"p\":[");
        for (var index = 0; index < players.Count; index++)
        {
            var (id, x, y, flags) = players[index];
            if (index > 0) text.Append(',');
            text.Append('[').Append(id.ToString(CultureInfo.InvariantCulture)).Append(',');
            AppendNumber(text, x);
            text.Append(',');
            AppendNumber(text, y);
            text.Append(',').Append(flags.ToString(CultureInfo.InvariantCulture)).Append(']');
        }

        text.Append("]}");
    }

    /// <summary>Ce qui arrive à un sabotage entre deux relevés.</summary>
    public enum SabotageChange
    {
        /// <summary>Rien ne change.</summary>
        None,

        /// <summary>Il commence.</summary>
        Started,

        /// <summary>Il finit : réparé, expiré, ou effacé par une réunion.</summary>
        Ended,
    }

    /// <summary>Compare l'état d'un système de sabotage à celui du relevé précédent.</summary>
    public static SabotageChange ChangeOf(bool wasActive, bool isActive) =>
        wasActive == isActive ? SabotageChange.None : isActive ? SabotageChange.Started : SabotageChange.Ended;

    /// <summary>
    /// Auteur d'un sabotage qui commence : le dernier joueur à en avoir demandé un à l'hôte, si
    /// sa demande vient d'arriver. Sinon personne : mieux vaut un auteur inconnu qu'un faux.
    /// </summary>
    public static byte? Saboteur(byte? lastCaller, double secondsSinceCall) =>
        lastCaller.HasValue && secondsSinceCall >= 0 && secondsSinceCall <= SaboteurSeconds ? lastCaller : null;

    /// <summary>
    /// Vrai si cette erreur vient du fichier lui-même (disque plein, fichier fermé, accès
    /// refusé) : le journal s'arrête. Toute autre erreur ne coupe que son type d'évènement.
    /// </summary>
    public static bool IsFileError(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or ObjectDisposedException;

    /// <summary>Clé d'un réglage dans son groupe : le titre, numéroté s'il y est déjà.</summary>
    public static string UniqueKey(string title, ICollection<string> taken)
    {
        var key = title;
        for (var number = 2; taken.Contains(key); number++) key = title + "#" + number.ToString(CultureInfo.InvariantCulture);
        taken.Add(key);
        return key;
    }

    /// <summary>
    /// Nom d'une raison de fin de partie : celui du jeu pour ses raisons, celui du mod pour les
    /// siennes, sinon le nombre lui-même, pour qu'une raison inconnue reste visible.
    /// </summary>
    public static string ReasonName(int reason, IReadOnlyDictionary<int, string> gameReasons, IReadOnlyDictionary<int, string> modReasons)
    {
        if (modReasons.TryGetValue(reason, out var mod)) return mod;
        if (gameReasons.TryGetValue(reason, out var game)) return game;
        return "Unknown(" + reason.ToString(CultureInfo.InvariantCulture) + ")";
    }

    /// <summary>
    /// Ce que vise un vote : le numéro du joueur visé, ou un mot pour les valeurs spéciales du jeu
    /// (vote blanc, pas voté, vote manqué, votant mort).
    /// </summary>
    public static object VoteTarget(byte suspect, byte skipped, byte hasNotVoted, byte missed, byte dead)
    {
        if (suspect == skipped) return "skip";
        if (suspect == hasNotVoted) return "not_voted";
        if (suspect == missed) return "missed";
        if (suspect == dead) return "dead";
        return suspect;
    }

    /// <summary>
    /// Nom stable d'un rôle ou d'un modificateur du mod : le nom de sa classe sans sa terminaison
    /// (« VultureRole » donne « Vulture », « BaitModifier » donne « Bait »).
    /// </summary>
    public static string StableName(string typeName)
    {
        foreach (var ending in new[] { "Role", "Modifier" })
        {
            if (typeName.Length > ending.Length && typeName.EndsWith(ending, StringComparison.Ordinal)) return typeName[..^ending.Length];
        }

        return typeName;
    }

    private static void AppendValue(StringBuilder text, object? value)
    {
        switch (value)
        {
            case null:
                text.Append("null");
                break;
            case string words:
                AppendString(text, words);
                break;
            case bool flag:
                text.Append(flag ? "true" : "false");
                break;
            case float or double or decimal:
                AppendNumber(text, Convert.ToDouble(value, CultureInfo.InvariantCulture));
                break;
            case sbyte or byte or short or ushort or int or uint or long or ulong:
                text.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                break;
            case IEnumerable<(string Key, object? Value)> fields:
                text.Append('{');
                var firstField = true;
                foreach (var (key, inner) in fields)
                {
                    if (!firstField) text.Append(',');
                    firstField = false;
                    AppendString(text, key);
                    text.Append(':');
                    AppendValue(text, inner);
                }

                text.Append('}');
                break;
            case IEnumerable items:
                text.Append('[');
                var firstItem = true;
                foreach (var item in items)
                {
                    if (!firstItem) text.Append(',');
                    firstItem = false;
                    AppendValue(text, item);
                }

                text.Append(']');
                break;
            default:
                // Énumération ou autre objet : son nom, jamais sa forme propre à une langue.
                AppendString(text, Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
                break;
        }
    }

    // Deux décimales suffisent (centièmes de seconde, centièmes d'unité de carte) ; la virgule du
    // français casserait le JSON, d'où la culture invariante. Un nombre impossible devient « null ».
    private static void AppendNumber(StringBuilder text, double number)
    {
        if (double.IsNaN(number) || double.IsInfinity(number))
        {
            text.Append("null");
            return;
        }

        var rounded = Math.Round(number, 2);
        // Un petit nombre négatif s'arrondit à « moins zéro », que .NET écrirait « -0 ».
        if (rounded == 0) rounded = 0;
        text.Append(rounded.ToString("0.##", CultureInfo.InvariantCulture));
    }

    private static void AppendString(StringBuilder text, string words)
    {
        text.Append('"');
        foreach (var letter in words)
        {
            switch (letter)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                default:
                    if (letter < ' ') text.Append("\\u").Append(((int)letter).ToString("x4", CultureInfo.InvariantCulture));
                    else text.Append(letter);
                    break;
            }
        }

        text.Append('"');
    }
}
