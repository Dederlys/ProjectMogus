using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Bomber;
using ProjetMogus.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Bloody;

/// <summary>
/// Traînées de sang des Sanglants, calculées chez chaque joueur : chacun reçoit le meurtre
/// (<see cref="AfterMurderEvent"/>, chez tous) et pose lui-même les gouttes là où il voit le
/// tueur. Aucun message réseau. Les décisions suivent <see cref="BloodyRules"/>.
/// </summary>
[HarmonyPatch]
public static class BloodyState
{
    // Une traînée par tueur : une nouvelle remplace l'ancienne.
    private static readonly Dictionary<byte, BloodyTrail> Trails = new();
    private static readonly List<(GameObject Object, SpriteRenderer Renderer, Color Color, float Born)> Drops = new();
    private static readonly List<byte> Finished = new();
    private static readonly System.Random Dice = new();

    private static bool _failed;
    private static bool _meetingHandled;

    private static BloodyOptions Options => OptionGroupSingleton<BloodyOptions>.Instance;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        ClearDrops();
        Trails.Clear();
        _failed = false;
        _meetingHandled = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (Trails.Count == 0 && Drops.Count == 0) return;

        // Hors partie (salon, écran de fin) : traînées et gouttes oubliées tout de suite. Une
        // traînée encore en cours à la fin de la partie continuait au salon, derrière le joueur
        // qui avait reçu le numéro du tueur (revue du 26 décembre 2026).
        if (ShipStatus.Instance == null)
        {
            var trails = Trails.Count;
            ClearDrops();
            Trails.Clear();
            if (trails > 0) ProjetMogusPlugin.Logger.LogInfo($"Sanglant : {trails} traînée(s) encore en cours à la fin de la partie oubliée(s).");
            return;
        }

        if (_failed) return;

        try
        {
            var inMeeting = MeetingHud.Instance != null;
            if (!inMeeting) _meetingHandled = false;

            var now = Time.time;
            Finished.Clear();
            foreach (var pair in Trails)
            {
                var killer = PlayerById(pair.Key);
                var alive = killer != null && killer.Data != null && !killer.Data.IsDead && !killer.Data.Disconnected;
                var position = killer != null ? killer.GetTruePosition() : Vector2.zero;
                var inVent = killer != null && killer.inVent;

                var step = pair.Value.Step(Time.deltaTime, position.x, position.y, alive, inMeeting, inVent);
                if (step == BloodyStep.Drop)
                {
                    Drop(position, pair.Value.ColorId, now);
                }
                else if (step != BloodyStep.Nothing)
                {
                    Finished.Add(pair.Key);
                    if (step != BloodyStep.EndedMeeting)
                    {
                        ProjetMogusPlugin.Logger.LogInfo($"Sanglant : traînée de {NameOfId(pair.Key)} terminée, {BloodyRules.Explain(step)} ; ses gouttes s'effacent seules.");
                    }
                }
            }

            foreach (var id in Finished) Trails.Remove(id);

            if (inMeeting)
            {
                if (!_meetingHandled)
                {
                    _meetingHandled = true;
                    ProjetMogusPlugin.Logger.LogInfo($"Sanglant : une réunion commence ; traînées en cours arrêtées, {Drops.Count} goutte(s) retirée(s).");
                }

                ClearDrops();
                return;
            }

            FadeDrops(now);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Sanglant : affichage des gouttes abandonné pour cette partie : {exception}");
        }
    }

    // Une goutte au sol, juste derrière les joueurs (GroundMarkRules : assez près d'eux pour ne
    // pas passer derrière un décor posé sous leurs pieds, comme la rampe de la Navette de Polus).
    private static void Drop(Vector2 position, int colorId, float now)
    {
        var drop = new GameObject("ProjetMogusBloodDrop");
        drop.transform.position = new Vector3(position.x, position.y, GroundMarkRules.Depth(position.y));
        drop.transform.rotation = Quaternion.Euler(0f, 0f, (float)(Dice.NextDouble() * 360.0));

        var renderer = drop.AddComponent<SpriteRenderer>();
        renderer.sprite = Visuals.BloodDrop.LoadAsset();

        var colors = Palette.PlayerColors;
        Color color = colors != null && colorId >= 0 && colorId < colors.Length ? colors[colorId] : Color.white;
        renderer.color = color;
        Drops.Add((drop, renderer, color, now));
    }

    private static void FadeDrops(float now)
    {
        for (var index = Drops.Count - 1; index >= 0; index--)
        {
            var (drop, renderer, color, born) = Drops[index];
            var age = now - born;
            if (drop == null)
            {
                Drops.RemoveAt(index);
            }
            else if (BloodyRules.DropIsGone(age))
            {
                Object.Destroy(drop);
                Drops.RemoveAt(index);
            }
            else if (renderer != null)
            {
                renderer.color = new Color(color.r, color.g, color.b, BloodyRules.DropOpacity(age));
            }
        }
    }

    private static void ClearDrops()
    {
        foreach (var drop in Drops)
        {
            if (drop.Object != null) Object.Destroy(drop.Object);
        }

        Drops.Clear();
    }

    private static PlayerControl? PlayerById(byte id)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return info != null ? info.Object : null;
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";

    private static string NameOfId(byte id)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return info != null ? info.PlayerName : $"joueur {id}";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Chez tous les joueurs : un Sanglant vient d'être tué, son tueur laisse une traînée.
        [RegisterEvent]
        public static void OnAfterMurder(AfterMurderEvent e)
        {
            try
            {
                var killer = e.Source;
                var victim = e.Target;
                if (killer == null || victim == null || victim.Data == null) return;

                var bloody = victim.HasModifier<BloodyModifier>();
                var dead = victim.Data.IsDead;
                var killerIsVictim = killer.PlayerId == victim.PlayerId;
                var inMeeting = MeetingHud.Instance != null;
                var byBomb = BomberState.KilledByBomb(victim.PlayerId);
                if (!BloodyRules.Triggers(bloody, dead, killerIsVictim, inMeeting, byBomb))
                {
                    if (bloody)
                    {
                        ProjetMogusPlugin.Logger.LogInfo(
                            $"Sanglant : {NameOf(victim)} (Sanglant) n'a pas de traînée à laisser : " +
                            (!dead ? "la cible a survécu (bouclier ?)." : killerIsVictim ? "il s'est tué lui-même."
                                : inMeeting ? "meurtre pendant une réunion." : "tué par la bombe, pas de tueur qui s'éloigne."));
                    }

                    return;
                }

                var duration = Options.TrailDuration;
                var colorId = victim.Data.DefaultOutfit != null ? victim.Data.DefaultOutfit.ColorId : 0;
                var replaced = Trails.ContainsKey(killer.PlayerId);
                Trails[killer.PlayerId] = new BloodyTrail(colorId, duration);

                ProjetMogusPlugin.Logger.LogInfo(
                    $"Sanglant : {NameOf(victim)} (Sanglant) est tué par {NameOf(killer)} ; {NameOf(killer)} laisse des gouttes de sang " +
                    $"de la couleur {colorId} de la victime pendant {duration:0.#} s" +
                    (replaced ? " (elles remplacent la traînée précédente du même tueur)." : "."));
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Sanglant : meurtre non traité : {exception}");
            }
        }
    }
}
