using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Tracker;

/// <summary>
/// Ce que suit le Traqueur, chez lui seulement : le joueur choisi et sa flèche (mise à jour à
/// l'intervalle réglé, vers le corps si le joueur est mort), et les flèches vers les corps
/// tant que le second bouton fait effet. Les décisions suivent <see cref="TrackerRules"/>.
/// </summary>
[HarmonyPatch]
public static class TrackerState
{
    private static readonly GuideArrow Arrow = new("ProjetMogusTrackerArrow", ModTrackerRole.Color);
    private static readonly List<GuideArrow> CorpseArrows = new();

    private static byte? _tracked;
    private static float _sinceUpdate;
    private static Vector3 _point;
    private static bool _failed;

    private static TrackerOptions Options => OptionGroupSingleton<TrackerOptions>.Instance;

    /// <summary>Joueur suivi par le Traqueur local, ou nul.</summary>
    public static byte? Tracked => _tracked;

    /// <summary>Vrai tant que les flèches vers les corps sont affichées.</summary>
    public static bool CorpsesShown { get; set; }

    /// <summary>Le Traqueur local choisit ce joueur.</summary>
    public static void Track(PlayerControl target)
    {
        _tracked = target.PlayerId;
        ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.TrackerTrack, target.PlayerId);
        _sinceUpdate = float.MaxValue;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Traqueur : {NameOf(target)} est suivi ; flèche mise à jour toutes les {Options.Interval:0} s" +
            (Options.ResetAfterMeeting ? ", oublié à la fin de la prochaine réunion." : ", jusqu'à la fin de la partie."));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _tracked = null;
        _failed = false;
        CorpsesShown = false;
        Corpses.Forget();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var isTracker = local != null && local.Data != null && ShipStatus.Instance != null && ModTrackerRole.Is(local.Data);
            var alive = isTracker && !local!.Data!.IsDead;
            var inMeeting = MeetingHud.Instance != null;

            UpdateArrow(TrackerRules.ShowsArrow(isTracker, alive, inMeeting, _tracked.HasValue));
            UpdateCorpses(CorpsesShown && alive && !inMeeting && TrackerRules.CanTrackCorpses(Options.Corpses, alive));
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Traqueur : flèches abandonnées pour cette partie : {exception}");
        }
    }

    private static void UpdateArrow(bool show)
    {
        if (!show)
        {
            Arrow.Hide();
            return;
        }

        _sinceUpdate += Time.deltaTime;
        if (TrackerRules.NeedsUpdate(Arrow.Shown, _sinceUpdate, Options.Interval))
        {
            var point = PositionOf(_tracked!.Value);
            if (!point.HasValue)
            {
                // Ni joueur ni corps (parti, ou corps disparu) : plus rien à suivre.
                ProjetMogusPlugin.Logger.LogInfo("Traqueur : le joueur suivi n'est plus sur la carte ; la flèche est retirée.");
                _tracked = null;
                Arrow.Hide();
                return;
            }

            _point = point.Value;
            _sinceUpdate = 0f;
        }

        Arrow.PointAt(_point);
    }

    private static void UpdateCorpses(bool show)
    {
        var used = 0;
        if (show)
        {
            foreach (var body in Corpses.Current())
            {
                if (body == null) continue;

                if (used == CorpseArrows.Count) CorpseArrows.Add(new GuideArrow("ProjetMogusTrackerCorpseArrow", Color.white));
                CorpseArrows[used++].PointAt(body.transform.position);
            }
        }

        for (var index = used; index < CorpseArrows.Count; index++) CorpseArrows[index].Hide();
    }

    // Position du joueur suivi, ou de son corps s'il est mort ; nul s'il n'y a ni l'un ni l'autre.
    private static Vector3? PositionOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        if (info == null || info.Disconnected) return null;
        if (!info.IsDead) return info.Object != null ? info.Object.transform.position : null;

        foreach (var body in UnityEngine.Object.FindObjectsOfType<DeadBody>())
        {
            if (body != null && body.ParentId == playerId) return body.transform.position;
        }

        return null;
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e)
        {
            CorpsesShown = false;
            if (!TrackerRules.ForgetsAfterMeeting(Options.ResetAfterMeeting, _tracked.HasValue)) return;

            _tracked = null;
            ProjetMogusPlugin.Logger.LogInfo("Traqueur : réunion finie, le joueur suivi est oublié (réglage) ; le bouton est de nouveau utilisable.");
        }
    }
}
