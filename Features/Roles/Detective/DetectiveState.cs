using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Ninja;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Detective;

/// <summary>
/// Ce que voit et apprend le Détective, chez lui seulement : les empreintes de pas posées sous
/// les joueurs à intervalle réglé, qui s'effacent peu à peu, et le rapport écrit dans sa
/// discussion quand il signale un corps. Chaque joueur retient qui a tué qui, et quand, pour
/// ce rapport. Les décisions suivent <see cref="DetectiveRules"/>.
/// </summary>
[HarmonyPatch]
public static class DetectiveState
{
    // Gris des empreintes anonymes.
    private static readonly Color Anonymous = new Color32(160, 160, 160, 255);

    private static readonly List<(GameObject Object, SpriteRenderer Renderer, float Born, Color Color)> Footprints = new();
    private static readonly Dictionary<byte, (byte Killer, float Time)> Kills = new();
    private static readonly System.Random Dice = new();

    private static float _nextFootprints;
    private static bool _failed;

    private static DetectiveOptions Options => OptionGroupSingleton<DetectiveOptions>.Instance;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Clear();
        Kills.Clear();
        _failed = false;
        _nextFootprints = 0f;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var active = local != null && local.Data != null && ShipStatus.Instance != null
                && !local.Data.IsDead && ModDetectiveRole.Is(local.Data) && MeetingHud.Instance == null;
            if (!active)
            {
                if (Footprints.Count > 0) Clear();
                return;
            }

            Fade();
            if (Time.time < _nextFootprints) return;

            _nextFootprints = Time.time + Options.FootprintInterval;
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == null || player.Data == null) continue;
                if (!DetectiveRules.LeavesFootprint(!player.Data.IsDead, player.PlayerId == local!.PlayerId, player.inVent)) continue;

                Add(player);
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Détective : empreintes abandonnées pour cette partie : {exception}");
        }
    }

    // Une empreinte sous le joueur, à sa couleur (ou grise), tournée au hasard, juste derrière lui.
    private static void Add(PlayerControl player)
    {
        var footprint = new GameObject("ProjetMogusFootprint");
        Vector3 position = player.transform.position;
        footprint.transform.position = new Vector3(position.x, position.y - 0.25f, (position.y / 1000f) + 0.001f);
        footprint.transform.Rotate(0f, 0f, Dice.Next(0, 360));

        var color = Anonymous;
        // Couleur affichée : celle de l'apparence empruntée pendant un morph ou un changement de forme.
        var colorId = player.CurrentOutfit != null ? player.CurrentOutfit.ColorId : player.Data.DefaultOutfit.ColorId;
        if (!Options.AnonymousFootprints && colorId >= 0 && colorId < Palette.PlayerColors.Length) color = Palette.PlayerColors[colorId];

        var renderer = footprint.AddComponent<SpriteRenderer>();
        renderer.sprite = Visuals.Footprint.LoadAsset();
        renderer.color = color;
        Footprints.Add((footprint, renderer, Time.time, color));
    }

    private static void Fade()
    {
        var duration = Options.FootprintDuration;
        for (var index = Footprints.Count - 1; index >= 0; index--)
        {
            var (footprint, renderer, born, color) = Footprints[index];
            var alpha = DetectiveRules.FootprintAlpha(Time.time - born, duration);
            if (alpha <= 0f || footprint == null)
            {
                if (footprint != null) Object.Destroy(footprint);
                Footprints.RemoveAt(index);
                continue;
            }

            renderer.color = new Color(color.r, color.g, color.b, alpha);
        }
    }

    private static void Clear()
    {
        foreach (var (footprint, _, _, _) in Footprints)
        {
            if (footprint != null) Object.Destroy(footprint);
        }

        Footprints.Clear();
    }

    /// <summary>Le Détective signale un corps : selon l'ancienneté du meurtre, il apprend le nom du tueur, son type de couleur, ou rien.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdReportDeadBody))]
    public static void BeforeReport(PlayerControl __instance, NetworkedPlayerInfo? target)
    {
        try
        {
            if (target == null || !__instance.AmOwner || !ModDetectiveRole.Is(__instance.Data)) return;
            if (!Kills.TryGetValue(target.PlayerId, out var kill))
            {
                ProjetMogusPlugin.Logger.LogInfo($"Détective : corps de {target.PlayerName} signalé, tueur inconnu du mod ; pas de rapport.");
                return;
            }

            var seconds = Time.time - kill.Time;
            var report = DetectiveRules.ReportOf(seconds, Options.ReportNameTime, Options.ReportColorTime);
            var killer = GameData.Instance != null ? GameData.Instance.GetPlayerById(kill.Killer) : null;
            string text;
            // Pour le journal de partie : ce que le rapport apprend, sans la phrase traduite.
            byte learned;
            if (report == DetectiveReport.KillerName && killer != null)
            {
                text = Texts.Format(TextKeys.DetectiveReportName, ("%name%", killer.PlayerName));
                learned = ProjetMogus.Journal.JournalFactRules.LearnedKiller;
            }
            else if (report != DetectiveReport.TooOld && killer != null)
            {
                var colorId = killer.DefaultOutfit.ColorId;
                Color32 color = colorId >= 0 && colorId < Palette.PlayerColors.Length ? Palette.PlayerColors[colorId] : new Color32(0, 0, 0, 255);
                var light = NinjaRules.IsLightColor(color.r, color.g, color.b);
                text = Texts.Get(light ? TextKeys.DetectiveReportLight : TextKeys.DetectiveReportDark);
                learned = light ? ProjetMogus.Journal.JournalFactRules.LearnedLightColor : ProjetMogus.Journal.JournalFactRules.LearnedDarkColor;
            }
            else
            {
                text = Texts.Get(TextKeys.DetectiveReportOld);
                learned = ProjetMogus.Journal.JournalFactRules.LearnedNothing;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Détective : corps de {target.PlayerName} signalé {seconds:0} s après le meurtre (nom sous {Options.ReportNameTime:0.#} s, couleur sous {Options.ReportColorTime:0.#} s) : rapport « {report} » écrit dans sa discussion.");
            ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.DetectiveReport, target.PlayerId, learned);
            Coroutines.Start(CoReport(text));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Détective : rapport du corps non écrit : {exception}");
        }
    }

    // Le message est écrit une fois la réunion ouverte, chez le Détective seulement.
    private static IEnumerator CoReport(string text)
    {
        for (var waited = 0f; waited < 10f && MeetingHud.Instance == null; waited += Time.deltaTime) yield return null;

        var hud = HudManager.Instance;
        var local = PlayerControl.LocalPlayer;
        if (MeetingHud.Instance == null || hud == null || hud.Chat == null || local == null) yield break;

        hud.Chat.AddChat(local, text, false);
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Qui a tué qui, et quand : pour le rapport du Détective.
        [RegisterEvent]
        public static void OnAfterMurder(AfterMurderEvent e)
        {
            // Une mort sans tueur (Shérif qui se trompe, amoureux qui suit son partenaire) arrive
            // avec tueur et victime identiques : rien à en dire au Détective.
            if (e.Source == null || e.Target == null || e.Source.PlayerId == e.Target.PlayerId) return;

            Kills[e.Target.PlayerId] = (e.Source.PlayerId, Time.time);
        }
    }
}
