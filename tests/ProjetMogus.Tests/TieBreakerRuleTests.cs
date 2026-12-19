using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.TieBreaker;

namespace ProjetMogus.Tests;

/// <summary>Départage : quand son vote tranche une égalité, et quand il ne change rien.</summary>
public static class TieBreakerRuleTests
{
    private const byte Skip = 253;
    private static readonly byte[] Ignored = { 255, 254, 252 };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Départage : sans égalité en tête, rien ne change", NoTie));
        tests.Add(("Départage : une égalité tranchée n'est plus annoncée comme égalité", AnnouncesTie));
        tests.Add(("Départage : mention au bout de la première ligne du texte d'éjection, une seule fois", Mention));
        tests.Add(("Départage : égalité tranchée pour le joueur qu'il a choisi", PlayerExiled));
        tests.Add(("Départage : rien ne change s'il n'a pas voté pour un ex æquo, ou s'il n'y a pas de Départage", NotAmongTied));
        tests.Add(("Départage : égalité avec le vote blanc qu'il a choisi, personne n'est éliminé", SkipWins));
        tests.Add(("Départage : le second vote du Maire compte dans l'égalité ; les non-votes sont ignorés", MayorAndIgnored));
    }

    private static void AnnouncesTie()
    {
        Check.True(TieBreakerRule.AnnouncesTie(voteWasTied: true, brokenByTieBreaker: false), "Égalité que personne ne tranche");
        Check.True(!TieBreakerRule.AnnouncesTie(voteWasTied: true, brokenByTieBreaker: true), "Égalité tranchée par le Départage");
        Check.True(!TieBreakerRule.AnnouncesTie(voteWasTied: false, brokenByTieBreaker: false), "Pas d'égalité");
    }

    // Séance du 19 décembre 2026 : l'égalité tranchée n'était dite nulle part.
    private static void Mention()
    {
        Check.Equal("ZStorm was ejected. (Tie Breaker)", TieBreakerRule.WithMention("ZStorm was ejected.", "(Tie Breaker)"), "Mention après le texte du jeu");
        Check.Equal("ZStorm was ejected. (Tie Breaker)", TieBreakerRule.WithMention("ZStorm was ejected. (Tie Breaker)", "(Tie Breaker)"), "Pas deux fois");
        Check.Equal("A a été éjecté. (Départage)\nB n'a pas supporté de perdre A.", TieBreakerRule.WithMention("A a été éjecté.\nB n'a pas supporté de perdre A.", "(Départage)"), "Au bout de la première ligne, avant l'adieu des Amoureux");
        Check.Equal("(Départage)", TieBreakerRule.WithMention(null, "(Départage)"), "Texte du jeu pas encore écrit");
    }

    private static void NoTie()
    {
        var votes = new (byte, byte)[] { (1, 5), (2, 5), (3, 6) };
        Check.Equal(TieBreakDecision.NoTie, TieBreakerRule.Resolve(votes, tieBreaker: 3, Skip, Ignored).Decision, "5 a deux voix, 6 une seule");
        Check.Equal(TieBreakDecision.NoTie, TieBreakerRule.Resolve(Array.Empty<(byte, byte)>(), tieBreaker: 3, Skip, Ignored).Decision, "Aucun vote");
    }

    private static void PlayerExiled()
    {
        var votes = new (byte, byte)[] { (1, 5), (2, 5), (3, 6), (4, 6) };
        var (decision, exiled) = TieBreakerRule.Resolve(votes, tieBreaker: 4, Skip, Ignored);
        Check.Equal(TieBreakDecision.PlayerExiled, decision, "Égalité 2 à 2, le Départage a voté 6");
        Check.Equal<byte>(6, exiled, "C'est 6 qui est éliminé");

        var three = new (byte, byte)[] { (1, 5), (2, 6), (3, 7) };
        Check.Equal<byte>(7, TieBreakerRule.Resolve(three, tieBreaker: 3, Skip, Ignored).Exiled, "Égalité à trois");
    }

    private static void NotAmongTied()
    {
        var votes = new (byte, byte)[] { (1, 5), (2, 5), (3, 6), (4, 6), (7, 8) };
        Check.Equal(TieBreakDecision.NotAmongTied, TieBreakerRule.Resolve(votes, tieBreaker: 7, Skip, Ignored).Decision, "Il a voté pour un troisième");
        Check.Equal(TieBreakDecision.NotAmongTied, TieBreakerRule.Resolve(votes, tieBreaker: 9, Skip, Ignored).Decision, "Il n'a pas voté");
        Check.Equal(TieBreakDecision.NotAmongTied, TieBreakerRule.Resolve(votes, tieBreaker: null, Skip, Ignored).Decision, "Pas de Départage");
    }

    private static void SkipWins()
    {
        var votes = new (byte, byte)[] { (1, 5), (2, 5), (3, Skip), (4, Skip) };
        Check.Equal(TieBreakDecision.SkipWins, TieBreakerRule.Resolve(votes, tieBreaker: 4, Skip, Ignored).Decision, "Il a voté blanc");
        var (decision, exiled) = TieBreakerRule.Resolve(votes, tieBreaker: 1, Skip, Ignored);
        Check.Equal(TieBreakDecision.PlayerExiled, decision, "Il a voté pour le joueur face au vote blanc");
        Check.Equal<byte>(5, exiled, "Le joueur est éliminé");
    }

    private static void MayorAndIgnored()
    {
        // Le Maire (1) vote deux fois contre 5 : 5 a deux voix, 6 deux voix, égalité.
        var votes = new (byte, byte)[] { (1, 5), (1, 5), (2, 6), (3, 6), (4, 255), (7, 254), (8, 252) };
        var (decision, exiled) = TieBreakerRule.Resolve(votes, tieBreaker: 1, Skip, Ignored);
        Check.Equal(TieBreakDecision.PlayerExiled, decision, "Égalité avec le second vote du Maire");
        Check.Equal<byte>(5, exiled, "Le Maire porte le Départage : 5 est éliminé");

        var onlyIgnored = new (byte, byte)[] { (1, 5), (4, 255), (7, 255) };
        Check.Equal(TieBreakDecision.NoTie, TieBreakerRule.Resolve(onlyIgnored, tieBreaker: 1, Skip, Ignored).Decision, "Les non-votes ne font pas une égalité");
    }
}
