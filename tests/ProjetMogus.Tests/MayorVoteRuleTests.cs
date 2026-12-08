using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Features.Roles.Mayor;

namespace ProjetMogus.Tests;

/// <summary>Maire : son vote pèse toujours double ; celui des autres ne change pas.</summary>
public static class MayorVoteRuleTests
{
    private const byte Mayor = 2;
    private const byte Skip = 253;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Maire : son vote pèse 2, celui des autres 1", WeightTable));
        tests.Add(("Maire : son vote est doublé, pas celui des autres", MayorVoteIsDoubled));
        tests.Add(("Maire : son vote blanc compte double aussi", MayorSkipIsDoubled));
        tests.Add(("Maire : sans Maire parmi les votants, rien n'est ajouté", NoExtraVote));
        tests.Add(("Maire : deux Maires, chacun a son vote doublé", TwoMayors));
        tests.Add(("Maire : son vote double fait basculer une égalité", DoubleVoteBreaksATie));
    }

    private static void WeightTable()
    {
        Check.Equal(2, MayorVoteRule.WeightOf(isMayor: true), "Maire");
        Check.Equal(1, MayorVoteRule.WeightOf(isMayor: false), "Autre joueur");
    }

    private static void MayorVoteIsDoubled()
    {
        var votes = new List<(byte Voter, byte Suspect)> { (0, 1), (Mayor, 3), (4, 3) };
        var extra = MayorVoteRule.ExtraVotes(votes, voter => voter == Mayor ? 2 : 1);

        Check.Equal(1, extra.Count, "Nombre de votes ajoutés");
        Check.Equal(Mayor, extra[0].Voter, "Votant du vote ajouté");
        Check.Equal((byte)3, extra[0].Suspect, "Cible du vote ajouté");
    }

    private static void MayorSkipIsDoubled()
    {
        var votes = new List<(byte Voter, byte Suspect)> { (Mayor, Skip), (0, 1) };
        var extra = MayorVoteRule.ExtraVotes(votes, voter => voter == Mayor ? 2 : 1);

        Check.Equal(1, extra.Count, "Nombre de votes ajoutés");
        Check.Equal(Skip, extra[0].Suspect, "Cible du vote ajouté");
    }

    private static void NoExtraVote()
    {
        var votes = new List<(byte Voter, byte Suspect)> { (0, 1), (Mayor, 0), (3, Skip) };
        Check.Equal(0, MayorVoteRule.ExtraVotes(votes, _ => 1).Count, "Tous les votes pèsent 1");
        Check.Equal(0, MayorVoteRule.ExtraVotes(new List<(byte Voter, byte Suspect)>(), _ => 2).Count, "Aucun vote émis");
    }

    private static void TwoMayors()
    {
        // Cas vu en jeu le 3 décembre : deux Maires dans la partie.
        var votes = new List<(byte Voter, byte Suspect)> { (0, 1), (Mayor, 0), (3, 0), (1, 0) };
        var extra = MayorVoteRule.ExtraVotes(votes, voter => voter is 0 or Mayor ? 2 : 1);
        var all = votes.Concat(extra).ToList();

        Check.Equal(2, extra.Count, "Nombre de votes ajoutés");
        Check.Equal(4, all.Count(vote => vote.Suspect == 0), "Voix contre le joueur 0");
        Check.Equal(2, all.Count(vote => vote.Suspect == 1), "Voix contre le joueur 1");
    }

    private static void DoubleVoteBreaksATie()
    {
        // Sans le Maire : 1 voix contre le joueur 1, 1 voix contre le joueur 3. Avec : 2 contre 3.
        var votes = new List<(byte Voter, byte Suspect)> { (0, 1), (Mayor, 3) };
        var all = votes.Concat(MayorVoteRule.ExtraVotes(votes, voter => voter == Mayor ? 2 : 1)).ToList();

        Check.Equal(1, all.Count(vote => vote.Suspect == 1), "Voix contre le joueur 1");
        Check.Equal(2, all.Count(vote => vote.Suspect == 3), "Voix contre le joueur 3");
    }
}
