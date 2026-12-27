using System;
using System.Collections;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using ProjetMogus.Localization;
using Reactor.Networking.Attributes;
using Reactor.Utilities;

namespace ProjetMogus.Features.Roles.TieBreaker;

/// <summary>
/// Annonce du résultat quand le Départage a tranché. MiraAPI calcule « égalité » avant que le
/// Départage désigne l'éliminé, puis envoie ce drapeau tel quel avec le résultat : sans cette
/// correction, le résultat partirait chez tous avec un éliminé et la mention « égalité ».
/// L'hôte prévient aussi tous les joueurs, pour que le texte de l'éjection dise « (Départage) »,
/// comme « (Tiebreaker) » dans Better Other Roles ; le porteur n'est pas nommé.
/// </summary>
[HarmonyPatch]
public static class TieBreakerPatches
{
    /// <summary>Images pendant lesquelles la mention est relue et remise si le jeu a réécrit son texte.</summary>
    private const int MentionPasses = 30;

    /// <summary>Hôte : vrai entre le moment où le Départage désigne l'éliminé et l'envoi du résultat.</summary>
    public static bool Broken { get; set; }

    // Chez tous : vrai entre l'annonce de l'hôte et l'éjection qui suit.
    private static bool _announced;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterMeetingStart()
    {
        Broken = false;
        _announced = false;
    }

    // Hôte, juste avant l'envoi du résultat du vote à tous (et son affichage chez lui).
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.RpcVotingComplete))]
    public static void BeforeVotingComplete(ref bool tie)
    {
        try
        {
            var broken = Broken;
            Broken = false;
            if (!broken) return;

            var before = tie;
            tie = TieBreakerRule.AnnouncesTie(before, true);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Départage : résultat envoyé à tous sans la mention « égalité » (elle valait {before} avant que le Départage tranche).");

            // Envoyé avant le résultat : chaque joueur le sait quand l'éjection commence.
            var host = PlayerControl.LocalPlayer;
            if (host != null) host.RpcTieBroken();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Départage : mention « égalité » non retirée, ou annonce non envoyée : {exception}");
        }
    }

    /// <summary>L'hôte annonce à tous que l'éjection qui vient a été décidée par le Départage.</summary>
    [MethodRpc((uint)ModRpc.TieBreakerBroke)]
    public static void RpcTieBroken(this PlayerControl host)
    {
        _announced = true;
        ProjetMogusPlugin.Logger.LogInfo("Départage : l'hôte annonce que le vote a été tranché par le Départage ; le texte de l'éjection le dira.");
        ProjetMogus.Journal.GameJournal.Action("tie_broken", host);
    }

    // On ne sait pas si l'événement passe avant ou après que le jeu écrive son texte : il est
    // relu pendant une demi-seconde environ, et la mention remise si elle a été effacée.
    private static IEnumerator CoKeepMention(ExileController controller, string mention)
    {
        for (var pass = 0; pass < MentionPasses; pass++)
        {
            yield return null;
            if (!KeepMention(controller, mention, pass)) yield break;
        }
    }

    // Faux si l'éjection n'est plus là ou illisible.
    private static bool KeepMention(ExileController controller, string mention, int pass)
    {
        try
        {
            if (controller == null) return false;

            var text = controller.completeString;
            var withMention = TieBreakerRule.WithMention(text, mention);
            if (string.Equals(withMention, text, StringComparison.Ordinal)) return true;

            controller.completeString = withMention;
            ProjetMogusPlugin.Logger.LogInfo($"Départage : mention effacée par le jeu, remise (image {pass + 1}).");
            return true;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Départage : texte de l'éjection non relu : {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Chez chaque joueur, quand l'éjection commence : la mention suit le texte du jeu.
        [RegisterEvent]
        public static void OnEjection(EjectionEvent e)
        {
            if (!_announced) return;

            try
            {
                // Une éjection sans joueur (seconde éjection des Amoureux) ne porte pas la mention.
                var controller = e.ExileController;
                var exiled = controller != null && controller.initData != null ? controller.initData.networkedPlayer : null;
                if (controller == null || exiled == null) return;

                _announced = false;
                var mention = Texts.Get(TextKeys.TieBreakerEjection);
                controller.completeString = TieBreakerRule.WithMention(controller.completeString, mention);
                ProjetMogusPlugin.Logger.LogInfo($"Départage : mention « {mention} » ajoutée au texte de l'éjection de {exiled.PlayerName}.");
                Coroutines.Start(CoKeepMention(controller, mention));
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Départage : mention non ajoutée au texte de l'éjection : {exception}");
            }
        }
    }
}
