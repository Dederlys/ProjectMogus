using System;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Option « Vote des joueurs de test » : en partie locale, l'hôte choisit comment votent les
/// joueurs de test (au hasard comme dans le jeu, blanc, contre lui, ou comme lui). Sert à
/// essayer seul les rôles liés au vote (Bouffon, Maire). La décision est dans
/// <see cref="TestVoteRule"/> ; ici on ne fait que l'appliquer.
/// </summary>
/// <remarks>
/// MiraAPI fait voter lui-même les mannequins (il remplace le vote du jeu, y compris
/// MeetingHud.CmdCastVote) : après un délai, il annonce <see cref="DummyVoteEvent"/>, puis tire
/// au hasard parmi les joueurs que l'évènement accepte, plus le vote blanc s'il est permis.
/// Annuler l'évènement remet le mannequin en attente : il se représente après un nouveau délai.
/// </remarks>
[RegisterEventContainer]
public static class TestVoteEvents
{
    [RegisterEvent]
    public static void OnDummyVote(DummyVoteEvent e)
    {
        if (!TestPlayerSpawner.IsLocalHost) return;

        try
        {
            var mode = OptionGroupSingleton<TestPlayerOptions>.Instance.Vote;
            if (mode == TestVoteMode.Random) return;

            var host = PlayerControl.LocalPlayer;
            var dummy = e.Dummy != null ? e.Dummy.myPlayer : null;
            if (host == null || host.Data == null || dummy == null || dummy.Data == null) return;

            var decision = TestVoteRule.Decide(mode, host.PlayerId, !host.Data.IsDead, HostVote(host), PlayerVoteArea.SkippedVote);
            switch (decision.Action)
            {
                case TestVoteAction.Wait:
                    e.Cancel();
                    ProjetMogusPlugin.Logger.LogInfo($"Vote de {dummy.Data.PlayerName} : {decision.Reason}, il se représentera.");
                    break;

                case TestVoteAction.Vote:
                    var suspect = decision.Suspect;
                    var skip = suspect == PlayerVoteArea.SkippedVote;
                    // Un seul choix possible : le tirage de MiraAPI tombe forcément dessus.
                    e.CanSkip = skip;
                    e.PlayerIsValid = skip
                        ? new Predicate<PlayerControl>(_ => false)
                        : new Predicate<PlayerControl>(player => player != null && player.PlayerId == suspect);
                    ProjetMogusPlugin.Logger.LogInfo($"Vote de {dummy.Data.PlayerName} : {decision.Reason} -> vote {Describe(suspect)}.");
                    break;
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Vote des joueurs de test : décision impossible, vote au hasard conservé : {exception}");
        }
    }

    /// <summary>Vote déjà émis par l'hôte dans cette réunion, d'après MiraAPI ; nul s'il n'a pas voté.</summary>
    private static byte? HostVote(PlayerControl host)
    {
        var data = host.GetVoteData();
        if (data == null || data.Votes == null || data.Votes.Count == 0) return null;

        return data.Votes[0].Suspect;
    }

    private static string Describe(byte suspect)
    {
        if (suspect == PlayerVoteArea.SkippedVote) return "blanc";

        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(suspect) : null;
        return info != null ? $"contre {info.PlayerName}" : $"contre le joueur {suspect}";
    }
}
