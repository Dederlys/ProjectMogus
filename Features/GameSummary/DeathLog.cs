using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Networking;
using MiraAPI.Roles;
using ProjetMogus.Features.Misc;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Guesser;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Features.Roles.Thief;
using ProjetMogus.Journal;

namespace ProjetMogus.Features.GameSummary;

/// <summary>
/// Retient, chez chaque joueur, comment chacun est mort dans la partie en cours, pour le résumé
/// de fin de partie. Les morts propres au mod (devinette, amoureux, rôle volé) sont expliquées
/// d'avance par le code qui les provoque (<see cref="Note"/>) ; les autres sont lues ici sur
/// les meurtres et les éliminations du jeu. La première explication notée est gardée.
/// Les décisions suivent <see cref="GameSummaryRules"/>.
/// </summary>
[HarmonyPatch]
public static class DeathLog
{
    private static readonly Dictionary<byte, (DeathCause Cause, byte? By)> Deaths = new();

    // Tueur du dernier meurtre confirmé contre chaque joueur, lu au moment où il meurt.
    private static readonly Dictionary<byte, byte> Killers = new();

    /// <summary>Cause notée pour ce joueur, et le joueur qui en est l'auteur s'il y en a un.</summary>
    public static bool TryGet(byte playerId, out DeathCause cause, out byte? by)
    {
        var found = Deaths.TryGetValue(playerId, out var death);
        cause = death.Cause;
        by = death.By;
        return found;
    }

    /// <summary>Note comment ce joueur meurt ; sans effet si une cause est déjà notée pour lui.</summary>
    public static void Note(byte playerId, DeathCause cause, byte? by)
    {
        if (Deaths.ContainsKey(playerId)) return;

        // Première mort de la partie : retenue pour le bouclier de début de la partie suivante.
        if (Deaths.Count == 0) FirstShieldState.NoteFirstDeath(playerId);

        Deaths[playerId] = (cause, by);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Résumé : mort de {NameOf(playerId)} notée : {cause}" + (by.HasValue ? $", par {NameOf(by.Value)}." : "."));
        // Journal de partie (hôte seul) : la mort, sa cause et la position de chacun à cet instant.
        GameJournal.Death(playerId, cause, by);
    }

    // Nouvelle partie : on repart de zéro (le résumé de la précédente est déjà affiché).
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Deaths.Clear();
        Killers.Clear();
    }

    // Chez tous : un meurtre confirmé commence. On retient seulement le tueur : la mort suit
    // dans l'animation, et un meurtre arrêté (bouclier, ange gardien) n'y arrive pas.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(CustomMurderRpc), nameof(CustomMurderRpc.CustomMurder), typeof(PlayerControl), typeof(PlayerControl),
        typeof(MurderResultFlags), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool))]
    public static void BeforeModMurder(PlayerControl source, PlayerControl target, MurderResultFlags resultFlags) =>
        RememberKiller(source, target, resultFlags);

    // Le bouton Tuer du jeu.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
    public static void BeforeMurder(PlayerControl __instance, PlayerControl target, MurderResultFlags resultFlags) =>
        RememberKiller(__instance, target, resultFlags);

    private static void RememberKiller(PlayerControl source, PlayerControl target, MurderResultFlags resultFlags)
    {
        if (source == null || target == null || (resultFlags & MurderResultFlags.Succeeded) == 0) return;

        Killers[target.PlayerId] = source.PlayerId;
    }

    // À l'instant de la mort. MiraAPI n'annonce le meurtre (AfterMurderEvent) qu'à la fin de
    // l'animation : trop tard quand cette mort termine la partie, le résumé est déjà dressé et
    // disait « mort » (retour du 7 décembre 2026, dernier imposteur tué par le Shérif).
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Die))]
    public static void BeforeDie(PlayerControl __instance, DeathReason reason)
    {
        try
        {
            if (__instance == null || reason != DeathReason.Kill || !Killers.TryGetValue(__instance.PlayerId, out var killer)) return;

            NoteMurder(__instance.PlayerId, killer);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Résumé : mort non notée sur le moment : {exception}");
        }
    }

    private static void NoteMurder(byte victim, byte killer)
    {
        var self = killer == victim;
        var living = RoleMemory.RoleOf(victim);
        var cause = GameSummaryRules.FromMurder(
            self,
            living == RoleId.GetType<SheriffRole>(),
            living == RoleId.GetType<ThiefRole>());
        Note(victim, cause, self ? null : killer);
    }

    // Chez tous : sortie par la fonction d'élimination du jeu. Un vote, sauf quand le mod s'en
    // sert pour tuer en réunion (il a alors noté la cause juste avant).
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Exiled))]
    public static void AfterExiled(PlayerControl __instance)
    {
        try
        {
            if (__instance == null) return;

            Note(__instance.PlayerId, GameSummaryRules.FromExile(GuesserMeeting.Killing), null);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Résumé : élimination non notée : {exception}");
        }
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Filet de sécurité, en fin d'animation : sans effet si la mort est déjà notée.
        [RegisterEvent]
        public static void OnAfterMurder(AfterMurderEvent e)
        {
            try
            {
                var target = e.Target;
                if (target == null || target.Data == null || !target.Data.IsDead) return;

                NoteMurder(target.PlayerId, e.Source != null ? e.Source.PlayerId : target.PlayerId);
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Résumé : mort non notée : {exception}");
            }
        }
    }
}
