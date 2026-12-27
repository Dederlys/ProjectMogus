using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameEnd;
using MiraAPI.Hud;
using ProjetMogus.Features.Roles.Jester;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Ce que tous les joueurs savent du Pyromane : la liste des arrosés (transmise par message
/// Reactor à chaque arrosage, pour que l'hôte puisse vérifier l'allumage) et l'allumage
/// lui-même. S'y ajoutent, chez le Pyromane seul : le bandeau des joueurs en bas de l'écran
/// (<see cref="ArsonistBar"/>) ; et ses tâches fausses. Pas de compte des arrosés : un total de
/// vivants qui baisse en pleine manche trahirait l'heure des meurtres.
/// </summary>
[HarmonyPatch]
public static class ArsonistState
{
    private static readonly HashSet<int> DousedIds = new();

    private static bool _failed;
    private static bool _taskLockLogged;

    /// <summary>
    /// Change chaque fois que la liste des arrosés change (arrosage, nouvelle partie) : le bouton
    /// refait alors tout de suite son compte « reste-t-il quelqu'un à arroser ».
    /// </summary>
    public static int DouseVersion { get; private set; }

    /// <summary>Vrai si ce joueur est arrosé.</summary>
    public static bool IsDoused(byte playerId) => DousedIds.Contains(playerId);

    // Demandée à chaque image : toujours la même liste, remplie à nouveau.
    private static readonly List<int> Others = new();

    /// <summary>Joueurs vivants et présents, hors Pyromane ; liste refaite au prochain appel, à ne pas garder.</summary>
    public static List<int> LivingOthers(byte arsonistId)
    {
        Others.Clear();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.PlayerId == arsonistId) continue;

            var data = player.Data;
            if (data != null && !data.IsDead && !data.Disconnected) Others.Add(player.PlayerId);
        }

        return Others;
    }

    /// <summary>Vrai si le Pyromane peut allumer le feu, d'après la liste connue ici.</summary>
    public static bool CanIgnite(byte arsonistId) => ArsonistRules.CanIgnite(LivingOthers(arsonistId), DousedIds);

    /// <summary>Le Pyromane a fini d'arroser ce joueur : retenu chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.ArsonistDouse)]
    public static void RpcArsonistDouse(this PlayerControl arsonist, byte targetId)
    {
        try
        {
            DousedIds.Add(targetId);
            ProjetMogus.Journal.GameJournal.Action("arsonist_douse", arsonist, targetId);
            DouseVersion++;
            var remaining = ArsonistRules.Remaining(LivingOthers(arsonist.PlayerId), DousedIds);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Pyromane : {NameOf(targetId)} est arrosé ; " +
                (remaining > 0 ? $"encore {remaining} joueur(s) vivant(s) à arroser." : "tous les vivants sont arrosés, il peut allumer le feu."));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Pyromane : arrosage non retenu : {exception}");
        }
    }

    /// <summary>Le Pyromane allume le feu : l'hôte vérifie puis annonce sa victoire.</summary>
    [MethodRpc((uint)ModRpc.ArsonistIgnite)]
    public static void RpcArsonistIgnite(this PlayerControl arsonist)
    {
        try
        {
            var host = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
            var allowed = arsonist.Data != null && !arsonist.Data.IsDead && ArsonistRole.Is(arsonist.Data) && CanIgnite(arsonist.PlayerId);
            ProjetMogus.Journal.GameJournal.Action("arsonist_ignite", arsonist, null, ("accepted", allowed));
            ProjetMogusPlugin.Logger.LogInfo(
                $"Pyromane : {NameOf(arsonist.PlayerId)} allume le feu ; " +
                (allowed ? "tous les autres vivants sont arrosés, il gagne seul. " : "refusé ici : il reste des vivants non arrosés, ou il n'est pas le Pyromane vivant. ") +
                (host ? "Hôte : c'est ce jeu qui décide." : "C'est l'hôte qui décide."));

            // L'hôte annonce ; les autres retiennent la victoire, au cas où l'hôte tomberait à cet instant.
            if (allowed)
            {
                var winner = arsonist.Data!;
                PendingWin.Note(
                    $"le Pyromane {NameOf(arsonist.PlayerId)} a allumé le feu, tous les autres vivants arrosés",
                    () => CustomGameOver.Trigger<ArsonistGameOver>(new[] { winner }));
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Pyromane : allumage non traité : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        DousedIds.Clear();
        DouseVersion++;
        ArsonistBar.Reset();
        ArsonistGameOver.WinnerIds.Clear();
        _failed = false;
        _taskLockLogged = false;
    }

    // Chez le Pyromane vivant seul : le bandeau des joueurs, en jeu et en réunion. Les morts
    // connus sont suivis chez tous (le rôle peut changer en cours de partie).
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            if (ShipStatus.Instance == null) return;

            ArsonistBar.Track();
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.IsDead || !ArsonistRole.Is(local.Data))
            {
                ArsonistBar.Hide();
                return;
            }

            ArsonistBar.Show(local.PlayerId);
        }
        catch (Exception exception)
        {
            _failed = true;
            ArsonistBar.Hide();
            ProjetMogusPlugin.Logger.LogError($"Pyromane : bandeau des arrosés abandonné pour cette partie : {exception}");
        }
    }

    // Tâches fausses, comme le Bouffon : il garde seulement les réparations de sabotage.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
    public static void AfterConsoleCanUse(Console __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (!couldUse && !canUse) return;
        if (JesterRules.CanUseConsole(ArsonistRole.Is(pc), __instance.AllowImpostor)) return;

        canUse = false;
        couldUse = false;
        __result = float.MaxValue;

        if (!_taskLockLogged)
        {
            _taskLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                "Pyromane : consoles de tâche inutilisables pour lui (ses tâches sont fausses) ; les réparations de sabotage restent possibles.");
        }
    }

    // En tout dernier, après MiraAPI : la liste des gagnants est celle annoncée par l'hôte.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void AfterGameEnd(EndGameResult endGameResult)
    {
        try
        {
            if (endGameResult == null || endGameResult.GameOverReason != CustomGameOver.GameOverReason<ArsonistGameOver>()) return;

            var winners = EndGameResult.CachedWinners;
            var before = winners.Count;
            winners.Clear();
            var names = new List<string>();
            foreach (var id in ArsonistGameOver.WinnerIds)
            {
                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
                if (info == null) continue;

                winners.Add(new CachedPlayerData(info));
                names.Add(info.PlayerName);
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Pyromane : écran de fin, gagnants ({before} d'après les rôles) fixés à : " +
                (names.Count > 0 ? string.Join(", ", names) : "personne (gagnant introuvable)") + ".");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Pyromane : liste des gagnants non corrigée : {exception}");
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
        // Une réunion annule l'arrosage en cours.
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e) => CustomButtonSingleton<ArsonistButton>.Instance.CancelDouse("une réunion commence");
    }
}
