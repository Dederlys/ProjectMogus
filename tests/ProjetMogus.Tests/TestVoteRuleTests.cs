using System;
using System.Collections.Generic;
using ProjetMogus.Features.TestPlayers;

namespace ProjetMogus.Tests;

/// <summary>Vote des joueurs de test : ce que chaque réglage fait du vote choisi par le jeu.</summary>
public static class TestVoteRuleTests
{
    private const byte Host = 0;
    private const byte Skip = 253;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Vote de test : « aléatoire » laisse le vote du jeu", RandomKeepsTheGameVote));
        tests.Add(("Vote de test : « blanc » fait voter blanc", SkipVotesSkip));
        tests.Add(("Vote de test : « contre l'hôte » vise l'hôte, blanc s'il est mort", AgainstHostTargetsTheHost));
        tests.Add(("Vote de test : « comme l'hôte » attend l'hôte puis le suit", LikeHostWaitsThenFollows));
    }

    private static void RandomKeepsTheGameVote()
    {
        var decision = TestVoteRule.Decide(TestVoteMode.Random, Host, hostAlive: true, hostVote: 3, Skip);
        Check.Equal(TestVoteAction.Keep, decision.Action, "Action");
    }

    private static void SkipVotesSkip()
    {
        var decision = TestVoteRule.Decide(TestVoteMode.Skip, Host, hostAlive: true, hostVote: null, Skip);
        Check.Equal(TestVoteAction.Vote, decision.Action, "Action");
        Check.Equal(Skip, decision.Suspect, "Vote");
    }

    private static void AgainstHostTargetsTheHost()
    {
        var alive = TestVoteRule.Decide(TestVoteMode.AgainstHost, Host, hostAlive: true, hostVote: null, Skip);
        Check.Equal(TestVoteAction.Vote, alive.Action, "Action, hôte vivant");
        Check.Equal(Host, alive.Suspect, "Vote, hôte vivant");

        var dead = TestVoteRule.Decide(TestVoteMode.AgainstHost, Host, hostAlive: false, hostVote: null, Skip);
        Check.Equal(TestVoteAction.Vote, dead.Action, "Action, hôte mort");
        Check.Equal(Skip, dead.Suspect, "Vote, hôte mort");
    }

    private static void LikeHostWaitsThenFollows()
    {
        var before = TestVoteRule.Decide(TestVoteMode.LikeHost, Host, hostAlive: true, hostVote: null, Skip);
        Check.Equal(TestVoteAction.Wait, before.Action, "Action avant le vote de l'hôte");

        var after = TestVoteRule.Decide(TestVoteMode.LikeHost, Host, hostAlive: true, hostVote: 4, Skip);
        Check.Equal(TestVoteAction.Vote, after.Action, "Action après le vote de l'hôte");
        Check.Equal((byte)4, after.Suspect, "Vote après le vote de l'hôte");

        var hostSkipped = TestVoteRule.Decide(TestVoteMode.LikeHost, Host, hostAlive: true, hostVote: Skip, Skip);
        Check.Equal(Skip, hostSkipped.Suspect, "Vote quand l'hôte a voté blanc");

        // Un hôte mort ne votera jamais : on n'attend pas.
        var dead = TestVoteRule.Decide(TestVoteMode.LikeHost, Host, hostAlive: false, hostVote: null, Skip);
        Check.Equal(TestVoteAction.Vote, dead.Action, "Action, hôte mort");
        Check.Equal(Skip, dead.Suspect, "Vote, hôte mort");
    }
}
