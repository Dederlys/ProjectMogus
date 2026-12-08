namespace ProjetMogus.Features.TestPlayers;

/// <summary>Comment votent les joueurs de test en réunion (outil de développement).</summary>
public enum TestVoteMode
{
    /// <summary>Le jeu décide : chaque joueur de test vote au hasard, comme en mode Entraînement.</summary>
    Random = 0,

    /// <summary>Tous votent blanc.</summary>
    Skip = 1,

    /// <summary>Tous votent contre l'hôte.</summary>
    AgainstHost = 2,

    /// <summary>Tous attendent le vote de l'hôte et votent comme lui.</summary>
    LikeHost = 3,
}

/// <summary>Ce qu'on fait du vote qu'un joueur de test s'apprête à émettre.</summary>
public enum TestVoteAction
{
    /// <summary>On laisse le vote choisi par le jeu.</summary>
    Keep,

    /// <summary>On remplace le vote par <see cref="TestVoteDecision.Suspect"/>.</summary>
    Vote,

    /// <summary>On retient le vote jusqu'à celui de l'hôte.</summary>
    Wait,
}

public readonly record struct TestVoteDecision(TestVoteAction Action, byte Suspect, string Reason);

/// <summary>
/// Décide du vote d'un joueur de test selon le réglage. Logique pure, sans dépendance au jeu :
/// testée par tests/ProjetMogus.Tests. Les joueurs sont des numéros ; <c>skipVote</c> est la
/// valeur que le jeu donne au vote blanc.
/// </summary>
public static class TestVoteRule
{
    /// <param name="hostAlive">Faux si l'hôte est mort : il ne peut ni voter ni être éliminé.</param>
    /// <param name="hostVote">Vote déjà émis par l'hôte dans cette réunion, sinon nul.</param>
    public static TestVoteDecision Decide(TestVoteMode mode, byte hostId, bool hostAlive, byte? hostVote, byte skipVote)
    {
        switch (mode)
        {
            case TestVoteMode.Skip:
                return new(TestVoteAction.Vote, skipVote, "réglage « blanc »");

            case TestVoteMode.AgainstHost:
                return hostAlive
                    ? new(TestVoteAction.Vote, hostId, "réglage « contre l'hôte »")
                    : new(TestVoteAction.Vote, skipVote, "réglage « contre l'hôte », mais l'hôte est mort : vote blanc");

            case TestVoteMode.LikeHost:
                if (hostVote.HasValue) return new(TestVoteAction.Vote, hostVote.Value, "réglage « comme l'hôte », qui a déjà voté");
                return hostAlive
                    ? new(TestVoteAction.Wait, skipVote, "réglage « comme l'hôte », qui n'a pas encore voté : vote retenu")
                    : new(TestVoteAction.Vote, skipVote, "réglage « comme l'hôte », mais l'hôte est mort : vote blanc");

            default:
                return new(TestVoteAction.Keep, skipVote, "réglage « aléatoire » : vote du jeu conservé");
        }
    }
}
