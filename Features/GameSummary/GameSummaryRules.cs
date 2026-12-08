using System.Collections.Generic;
using System.Text;

namespace ProjetMogus.Features.GameSummary;

/// <summary>Comment un joueur est mort, pour le résumé de fin de partie.</summary>
public enum DeathCause
{
    /// <summary>Tué par un autre joueur (bouton Tuer, Shérif, Ninja…).</summary>
    Killed,

    /// <summary>Éliminé par le vote d'une réunion.</summary>
    Voted,

    /// <summary>Shérif qui a tiré sur un innocent : c'est lui qui meurt.</summary>
    WrongShot,

    /// <summary>Voleur qui a visé un joueur qui n'est pas un tueur : c'est lui qui meurt.</summary>
    FailedTheft,

    /// <summary>Tué par le Voleur, qui lui a pris son rôle.</summary>
    Robbed,

    /// <summary>Rôle deviné en réunion par le Devin.</summary>
    Guessed,

    /// <summary>Devin qui s'est trompé de rôle : c'est lui qui meurt.</summary>
    WrongGuess,

    /// <summary>Amoureux qui suit son partenaire dans la mort.</summary>
    Grief,

    /// <summary>Brûlé par le Pyromane quand il allume le feu (fin de partie).</summary>
    Burned,

    /// <summary>Tué par l'explosion de la bombe du Poseur de bombe (lui-même compris).</summary>
    Exploded,

    /// <summary>A quitté la partie.</summary>
    Disconnected,

    /// <summary>Mort sans que le mod sache comment.</summary>
    Unknown,
}

/// <summary>Une ligne du résumé : tout ce qu'on affiche d'un joueur, textes déjà traduits.</summary>
public sealed record SummaryLine(
    string Name,
    bool Alive,
    string Role,
    string RoleHex,
    IReadOnlyList<string> Modifiers,
    (int Done, int Total)? Tasks,
    string? Death);

/// <summary>
/// Résumé de fin de partie (demande de l'utilisateur, 4 décembre 2026) : en haut à gauche de
/// l'écran de fin, une ligne par joueur avec son pseudo (blanc s'il a fini vivant, gris s'il est
/// mort), son rôle et ses modificateurs, comment il est mort s'il l'est, et ses tâches entre
/// parenthèses, séparés par des tirets (demande du 7 décembre) : « Bleu - Shérif - tué par Rouge - (3/8) ».
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class GameSummaryRules
{
    /// <summary>Couleur du pseudo d'un joueur qui a fini la partie vivant.</summary>
    public const string AliveHex = "FFFFFF";

    /// <summary>Couleur du pseudo d'un joueur mort.</summary>
    public const string DeadHex = "8C8C8C";

    /// <summary>Couleur du compteur de tâches (le même jaune qu'en réunion).</summary>
    public const string TasksHex = "FAD934";

    /// <summary>Couleur des modificateurs et de la cause de la mort.</summary>
    public const string DetailHex = "C8C8C8";

    // Entre deux parties d'une ligne ; une partie absente n'en laisse pas.
    private const string Separator = " - ";

    public static string NameHex(bool alive) => alive ? AliveHex : DeadHex;

    /// <summary>
    /// Cause d'une mort par meurtre que rien n'a expliquée d'avance. Un joueur qui se tue
    /// lui-même est un Shérif qui s'est trompé de cible ou un Voleur qui a visé un innocent ;
    /// sinon c'est un meurtre.
    /// </summary>
    public static DeathCause FromMurder(bool killerIsVictim, bool victimIsSheriff, bool victimIsThief)
    {
        if (!killerIsVictim) return DeathCause.Killed;
        if (victimIsSheriff) return DeathCause.WrongShot;
        return victimIsThief ? DeathCause.FailedTheft : DeathCause.Unknown;
    }

    /// <summary>
    /// Cause d'une sortie par la fonction d'élimination du jeu : un vote, sauf quand le mod s'en
    /// sert pour tuer en réunion (devinette, amoureux), ce qu'il a alors expliqué d'avance.
    /// </summary>
    public static DeathCause FromExile(bool killedByMod) => killedByMod ? DeathCause.Unknown : DeathCause.Voted;

    /// <summary>
    /// Ce qu'on retient d'un joueur à la fin : mort s'il l'est, s'il a quitté la partie, ou si
    /// le Pyromane vient de gagner et qu'il n'est pas le Pyromane (il a brûlé avec les autres).
    /// </summary>
    public static bool EndsAlive(bool isDead, bool disconnected, bool arsonistWon, bool isWinningArsonist) =>
        !isDead && !disconnected && !(arsonistWon && !isWinningArsonist);

    /// <summary>
    /// Cause finale : celle notée pendant la partie, sinon « brûlé » pour les vivants d'une
    /// victoire du Pyromane, « parti » pour un joueur déconnecté, « inconnue » pour un mort
    /// dont on ne sait rien ; nul pour un joueur qui finit vivant.
    /// </summary>
    public static DeathCause? FinalCause(DeathCause? noted, bool isDead, bool disconnected, bool arsonistWon, bool isWinningArsonist)
    {
        if (noted.HasValue) return noted;
        if (isDead) return DeathCause.Unknown;
        if (disconnected) return DeathCause.Disconnected;
        return arsonistWon && !isWinningArsonist ? DeathCause.Burned : null;
    }

    /// <summary>
    /// Vrai si le compteur de tâches s'affiche : tout joueur qui a de vraies tâches (demande de
    /// l'utilisateur, 7 décembre 2026). Les équipiers, même volés par le Voleur, et le Voleur, dont
    /// les tâches sont faisables sans compter pour l'équipage. Pas les imposteurs ni les autres
    /// neutres : leurs tâches sont fausses. Les joueurs de test n'en reçoivent aucune.
    /// </summary>
    public static bool ShowsTasks(bool roleTasksCount, bool isThief, int total) => (roleTasksCount || isThief) && total > 0;

    /// <summary>Ordre d'affichage : les vivants d'abord, puis les morts, chacun dans l'ordre des joueurs.</summary>
    public static List<SummaryLine> Order(IEnumerable<SummaryLine> lines)
    {
        var alive = new List<SummaryLine>();
        var dead = new List<SummaryLine>();
        foreach (var line in lines) (line.Alive ? alive : dead).Add(line);

        alive.AddRange(dead);
        return alive;
    }

    /// <summary>La ligne avec ses couleurs, pour l'écran de fin.</summary>
    public static string Rich(SummaryLine line)
    {
        var text = new StringBuilder();
        text.Append("<color=#").Append(NameHex(line.Alive)).Append('>').Append(line.Name).Append("</color>");
        // La couleur du rôle arrive avec ou sans « # » (MeetingInfoRule.Hex en met un) :
        // un « ## » rendait la balise illisible et elle s'affichait telle quelle (bêta-test B1.10).
        text.Append(Separator).Append("<color=#").Append(line.RoleHex.TrimStart('#')).Append('>').Append(line.Role).Append("</color>");
        if (line.Modifiers.Count > 0)
        {
            text.Append(" <color=#").Append(DetailHex).Append(">(").Append(string.Join(", ", line.Modifiers)).Append(")</color>");
        }

        if (!string.IsNullOrEmpty(line.Death))
        {
            text.Append(Separator).Append("<color=#").Append(DetailHex).Append('>').Append(line.Death).Append("</color>");
        }

        if (line.Tasks.HasValue)
        {
            text.Append(Separator).Append("<color=#").Append(TasksHex).Append(">(").Append(line.Tasks.Value.Done).Append('/').Append(line.Tasks.Value.Total).Append(")</color>");
        }

        return text.ToString();
    }

    /// <summary>La même ligne sans couleurs, pour le journal.</summary>
    public static string Plain(SummaryLine line)
    {
        var text = new StringBuilder();
        text.Append(line.Name).Append(line.Alive ? " (vivant)" : " (mort)").Append(" : ").Append(line.Role);
        if (line.Modifiers.Count > 0) text.Append(" (").Append(string.Join(", ", line.Modifiers)).Append(')');
        if (line.Tasks.HasValue) text.Append(", tâches ").Append(line.Tasks.Value.Done).Append('/').Append(line.Tasks.Value.Total);
        if (!string.IsNullOrEmpty(line.Death)) text.Append(", ").Append(line.Death);
        return text.ToString();
    }
}
