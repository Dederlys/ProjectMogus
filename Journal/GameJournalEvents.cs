using System;
using System.Collections.Generic;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Map;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Events.Vanilla.Player;

namespace ProjetMogus.Journal;

/// <summary>
/// Évènements de MiraAPI écrits au journal de partie. Dans une classe sans patch : depuis MiraAPI
/// 0.6.2, une classe qui porte un attribut Harmony n'est plus lue pour les évènements.
/// Chaque gestionnaire ne fait que lire : rien n'est annulé ni changé.
/// </summary>
[RegisterEventContainer]
public static class GameJournalEvents
{
    // MiraAPI appelle les gestionnaires par priorité croissante : celui-ci passe après ceux du
    // mod (priorité 0), pour lire les votes une fois le Maire, l'Échangeur et le Départage passés.
    private const int AfterTheMod = 1000;

    [RegisterEvent]
    public static void OnRoundStart(RoundStartEvent e)
    {
        GameJournal.RoundStarted(e.TriggeredByIntro);
        // Chez chaque joueur, à la fin de l'introduction : son jeu dit à l'hôte qu'il rapporte ses faits.
        if (e.TriggeredByIntro) JournalFacts.Start();
    }

    // Chez celui qui ferme des portes, avant l'envoi : l'hôte reçoit la fermeture sans son auteur.
    [RegisterEvent]
    public static void OnCloseDoors(CloseDoorsEvent e) => JournalFacts.Report(FactKind.DoorsClosed, null, (byte)e.Room);

    // Chez tous, quand la tâche d'un joueur est finie (l'hôte le voit pour chacun).
    [RegisterEvent]
    public static void OnTaskComplete(CompleteTaskEvent e) => GameJournal.TaskDone(e.Player, e.Task);

    [RegisterEvent]
    public static void OnMeetingStart(StartMeetingEvent e) => GameJournal.MeetingOpened();

    [RegisterEvent]
    public static void OnMeetingEnd(EndMeetingEvent e) => GameJournal.MeetingClosed();

    [RegisterEvent(AfterTheMod)]
    public static void OnVote(HandleVoteEvent e)
    {
        try
        {
            var voter = e.VoteData != null ? e.VoteData.Owner : null;
            if (voter == null) return;

            GameJournal.Vote(voter.PlayerId, e.TargetId, e.IsCancelled || e.PreventVote);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Journal de partie : vote non lu : {exception}");
        }
    }

    [RegisterEvent(AfterTheMod)]
    public static void OnProcessVotes(ProcessVotesEvent e)
    {
        try
        {
            var votes = new List<(byte Voter, byte Suspect)>();
            foreach (var vote in e.Votes) votes.Add((vote.Voter, vote.Suspect));

            var exiled = e.ExiledPlayer;
            GameJournal.VotesCounted(votes, exiled != null ? exiled.PlayerId : null);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Journal de partie : votes non lus : {exception}");
        }
    }

    [RegisterEvent]
    public static void OnEjection(EjectionEvent e)
    {
        try
        {
            var controller = e.ExileController;
            var data = controller != null ? controller.initData : null;
            var exiled = data != null ? data.networkedPlayer : null;
            GameJournal.Ejection(exiled != null ? exiled.PlayerId : null, data != null && data.voteTie);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Journal de partie : élimination non lue : {exception}");
        }
    }

    [RegisterEvent]
    public static void OnPlayerLeave(PlayerLeaveEvent e)
    {
        try
        {
            var client = e.ClientData;
            var player = client != null ? client.Character : null;
            GameJournal.PlayerLeft(player != null ? player.PlayerId : null, client != null ? client.PlayerName : null, e.Reason.ToString());
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Journal de partie : départ non lu : {exception}");
        }
    }
}
