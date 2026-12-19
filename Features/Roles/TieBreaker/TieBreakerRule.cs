using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.TieBreaker;

/// <summary>Ce que le Départage change au résultat d'un vote.</summary>
public enum TieBreakDecision
{
    /// <summary>Pas d'égalité en tête : le résultat du vote reste tel quel.</summary>
    NoTie,

    /// <summary>Égalité, mais le Départage n'a pas voté pour l'un des ex æquo : personne n'est éliminé, comme d'habitude.</summary>
    NotAmongTied,

    /// <summary>Égalité entre un joueur et le vote blanc, et le Départage a voté blanc : personne n'est éliminé.</summary>
    SkipWins,

    /// <summary>Égalité tranchée : le joueur pour qui le Départage a voté est éliminé.</summary>
    PlayerExiled,
}

/// <summary>
/// Règle du Départage, d'après Better Other Roles (voir docs/regles-roles-bor.md) : quand le
/// vote finit sur une égalité en tête, le vote du joueur qui porte ce modificateur l'emporte,
/// s'il a voté pour l'un des ex æquo.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class TieBreakerRule
{
    /// <param name="votes">Tous les votes comptés (votant, cible), doubles du Maire compris.</param>
    /// <param name="tieBreaker">Joueur qui porte le Départage, ou nul.</param>
    /// <param name="skipVote">Valeur de cible qui veut dire « vote blanc ».</param>
    /// <param name="ignored">Valeurs de cible à ne pas compter (pas de vote, vote manqué, mort).</param>
    /// <returns>La décision, et le joueur à éliminer quand elle vaut <see cref="TieBreakDecision.PlayerExiled"/>.</returns>
    public static (TieBreakDecision Decision, byte Exiled) Resolve(
        IReadOnlyList<(byte Voter, byte Suspect)> votes,
        byte? tieBreaker,
        byte skipVote,
        ICollection<byte> ignored)
    {
        var tally = new Dictionary<byte, int>();
        byte? choice = null;
        foreach (var (voter, suspect) in votes)
        {
            if (ignored.Contains(suspect)) continue;

            tally[suspect] = tally.TryGetValue(suspect, out var count) ? count + 1 : 1;
            if (tieBreaker.HasValue && voter == tieBreaker.Value) choice = suspect;
        }

        var best = 0;
        foreach (var count in tally.Values)
        {
            if (count > best) best = count;
        }

        var tied = new List<byte>();
        foreach (var pair in tally)
        {
            if (pair.Value == best) tied.Add(pair.Key);
        }

        if (tied.Count < 2) return (TieBreakDecision.NoTie, 0);
        if (!choice.HasValue || !tied.Contains(choice.Value)) return (TieBreakDecision.NotAmongTied, 0);
        if (choice.Value == skipVote) return (TieBreakDecision.SkipWins, 0);
        return (TieBreakDecision.PlayerExiled, choice.Value);
    }

    /// <summary>
    /// Vrai si le résultat annoncé à tous est encore « égalité » : plus quand le Départage a
    /// désigné l'éliminé.
    /// </summary>
    public static bool AnnouncesTie(bool voteWasTied, bool brokenByTieBreaker) => voteWasTied && !brokenByTieBreaker;

    /// <summary>
    /// Texte de l'éjection suivi de la mention du Départage, une seule fois même si on repasse.
    /// Elle se met au bout de la première ligne : une ligne ajoutée dessous (adieu des Amoureux
    /// sur The Airship) reste à sa place.
    /// </summary>
    public static string WithMention(string? text, string mention)
    {
        if (string.IsNullOrEmpty(text)) return mention;
        if (text.Contains(mention, System.StringComparison.Ordinal)) return text;

        var lineEnd = text.IndexOf('\n');
        return lineEnd < 0 ? text + " " + mention : text.Substring(0, lineEnd) + " " + mention + text.Substring(lineEnd);
    }

    public static string Explain(TieBreakDecision decision) => decision switch
    {
        TieBreakDecision.NoTie => "pas d'égalité en tête, le vote reste tel quel",
        TieBreakDecision.NotAmongTied => "égalité en tête, mais le Départage n'a pas voté pour l'un des ex æquo : personne n'est éliminé",
        TieBreakDecision.SkipWins => "égalité en tête et le Départage a voté blanc : personne n'est éliminé",
        _ => "égalité en tête, tranchée par le vote du Départage",
    };
}
