using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameEnd;
using MiraAPI.Hud;
using ProjetMogus.Features.Roles.Jester;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Ce que tous les joueurs savent du Pyromane : la liste des arrosés (transmise par message
/// Reactor à chaque arrosage, pour que l'hôte puisse vérifier l'allumage) et l'allumage
/// lui-même. S'y ajoutent, chez le Pyromane seul : les pseudos des arrosés en orange et le
/// compte « Arrosés : 3/7 » en bas de l'écran ; et ses tâches fausses.
/// </summary>
[RegisterEventContainer]
[HarmonyPatch]
public static class ArsonistState
{
    private static readonly HashSet<int> DousedIds = new();
    private static readonly HudLine Line = new("ProjetMogusArsonistText", ArsonistRole.Color);

    private static bool _failed;
    private static bool _taskLockLogged;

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
            ProjetMogusPlugin.Logger.LogInfo(
                $"Pyromane : {NameOf(arsonist.PlayerId)} allume le feu ; " +
                (allowed ? "tous les autres vivants sont arrosés, il gagne seul. " : "refusé ici : il reste des vivants non arrosés, ou il n'est pas le Pyromane vivant. ") +
                (host ? "Hôte : c'est ce jeu qui décide." : "C'est l'hôte qui décide."));

            if (host && allowed) CustomGameOver.Trigger<ArsonistGameOver>(new[] { arsonist.Data! });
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
        ArsonistGameOver.WinnerIds.Clear();
        _failed = false;
        _taskLockLogged = false;
    }

    // Une réunion annule l'arrosage en cours.
    [RegisterEvent]
    public static void OnStartMeeting(StartMeetingEvent e) => CustomButtonSingleton<ArsonistButton>.Instance.CancelDouse("une réunion commence");

    // Chez le Pyromane seul : pseudos des arrosés en orange, compte en bas de l'écran.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || ShipStatus.Instance == null || local.Data.IsDead || !ArsonistRole.Is(local.Data))
            {
                Line.Hide();
                return;
            }

            var others = LivingOthers(local.PlayerId);
            var dousedAlive = others.Count - ArsonistRules.Remaining(others, DousedIds);
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == null || player.cosmetics == null || player.cosmetics.nameText == null) continue;
                if (DousedIds.Contains(player.PlayerId)) player.cosmetics.nameText.color = ArsonistRole.Color;
            }

            var meeting = MeetingHud.Instance;
            if (meeting != null)
            {
                Line.Hide();
                foreach (var area in meeting.playerStates)
                {
                    if (area != null && area.NameText != null && DousedIds.Contains(area.PlayerId)) area.NameText.color = ArsonistRole.Color;
                }

                return;
            }

            Line.Show(TextKeys.ArsonistHud, (Doused: dousedAlive, Total: others.Count),
                static (text, values) => text.Replace("%doused%", values.Doused.ToString()).Replace("%total%", values.Total.ToString()));
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Pyromane : affichage des arrosés abandonné pour cette partie : {exception}");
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
}
