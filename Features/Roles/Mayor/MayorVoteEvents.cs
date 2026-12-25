using System;
using System.Collections.Generic;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Modifiers;
using MiraAPI.Voting;
using ProjetMogus.Features.Roles.Swapper;
using ProjetMogus.Features.Roles.TieBreaker;

namespace ProjetMogus.Features.Roles.Mayor;

/// <summary>
/// Applique le vote double du Maire à la fin du vote, chez l'hôte : MiraAPI y annonce la liste
/// des votes (<see cref="ProcessVotesEvent"/>) ; chaque vote ajouté compte dans le résultat,
/// change au besoin le joueur éliminé, et s'affiche chez tous comme une icône de vote de plus.
/// </summary>
[RegisterEventContainer]
public static class MayorVoteEvents
{
    [RegisterEvent]
    public static void OnProcessVotes(ProcessVotesEvent e)
    {
        DropVotesAgainstDead(e);

        try
        {
            var votes = new List<(byte Voter, byte Suspect)>();
            foreach (var vote in e.Votes) votes.Add((vote.Voter, vote.Suspect));

            // Un Maire parti pendant la réunion ne compte plus double, comme s'il était mort.
            var extra = MayorVoteRule.ExtraVotes(votes, voter =>
            {
                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(voter) : null;
                return MayorVoteRule.WeightOf(info != null && !info.Disconnected && MayorRole.Is(info));
            });

            foreach (var (voter, suspect) in extra)
            {
                e.Votes.Add(new CustomVote(voter, suspect));
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Maire : le vote de {NameOf(voter)} ({Describe(suspect)}) compte double : un second vote identique est ajouté.");
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Maire : vote double non appliqué : {exception}");
        }

        // Après le Maire, dont le second vote suit sa cible dans l'échange.
        SwapperState.ApplySwap(e);

        // En dernier : le Départage lit les votes après le Maire et l'Échangeur.
        BreakTie(e);
    }

    // Filet de sécurité : un vote resté contre un joueur mort pendant la réunion (devinette du
    // Devin, amoureux qui suit son partenaire) ne compte pas. Sans cela, MiraAPI trouverait le
    // mort en tête et n'éliminerait personne.
    private static void DropVotesAgainstDead(ProcessVotesEvent e)
    {
        try
        {
            for (var index = e.Votes.Count - 1; index >= 0; index--)
            {
                var suspect = e.Votes[index].Suspect;
                if (suspect == PlayerVoteArea.SkippedVote || suspect == PlayerVoteArea.HasNotVoted
                    || suspect == PlayerVoteArea.MissedVote || suspect == PlayerVoteArea.DeadVote) continue;

                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(suspect) : null;
                if (info != null && !info.IsDead && !info.Disconnected) continue;

                ProjetMogusPlugin.Logger.LogInfo(
                    $"Vote : celui de {NameOf(e.Votes[index].Voter)} vise {NameOf(suspect)}, mort ou parti pendant la réunion ; il ne compte pas.");
                e.Votes.RemoveAt(index);
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Vote : votes contre un mort non retirés : {exception}");
        }
    }

    // Départage : en cas d'égalité en tête, le vote du joueur qui porte ce modificateur l'emporte.
    private static void BreakTie(ProcessVotesEvent e)
    {
        try
        {
            byte? holder = null;
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player != null && player.Data != null && !player.Data.IsDead && player.HasModifier<TieBreakerModifier>()) holder = player.PlayerId;
            }

            if (!holder.HasValue) return;

            var votes = new List<(byte Voter, byte Suspect)>();
            foreach (var vote in e.Votes) votes.Add((vote.Voter, vote.Suspect));

            var ignored = new[] { PlayerVoteArea.HasNotVoted, PlayerVoteArea.MissedVote, PlayerVoteArea.DeadVote };
            var (decision, exiled) = TieBreakerRule.Resolve(votes, holder, PlayerVoteArea.SkippedVote, ignored);
            ProjetMogusPlugin.Logger.LogInfo($"Départage : {NameOf(holder.Value)} le porte ; {TieBreakerRule.Explain(decision)}" +
                (decision == TieBreakDecision.PlayerExiled ? $" : {NameOf(exiled)} est éliminé." : "."));
            if (decision != TieBreakDecision.PlayerExiled) return;

            var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(exiled) : null;
            if (info == null) return;

            e.ExiledPlayer = info;

            // MiraAPI a déjà noté « égalité » : la mention est retirée à l'envoi du résultat.
            TieBreakerPatches.Broken = true;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Départage : égalité non tranchée : {exception}");
        }
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    private static string Describe(byte suspect) =>
        suspect == PlayerVoteArea.SkippedVote ? "blanc" : $"contre {NameOf(suspect)}";
}
