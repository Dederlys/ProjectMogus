using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.BountyHunter;

/// <summary>
/// Tout ce que fait le Chasseur de primes, chez lui seulement : choix de la prime et de son
/// renouvellement, texte à l'écran (nom et décompte), flèche rouge, et délai de meurtre après
/// chacun de ses meurtres. Les décisions suivent <see cref="BountyRules"/>.
/// </summary>
[RegisterEventContainer]
[HarmonyPatch]
public static class BountyTracker
{
    private static readonly System.Random Dice = new();
    private static readonly GuideArrow Arrow = new("ProjetMogusBountyArrow", Color.red);
    private static readonly HudLine Line = new("ProjetMogusBountyText", Color.red);

    private static byte? _target;
    private static float _timeLeft;
    private static float _arrowTimer;
    private static Vector3 _arrowPoint;
    private static bool _failed;
    private static bool _nobody;

    private static BountyHunterOptions Options => OptionGroupSingleton<BountyHunterOptions>.Instance;

    /// <summary>Prime en cours chez le Chasseur local, ou nul.</summary>
    public static byte? Target => _target;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _target = null;
        _timeLeft = 0f;
        _failed = false;
        _nobody = false;
    }

    /// <summary>
    /// Le jeu plafonne le délai de meurtre à celui du lobby, à chaque image : la pénalité du
    /// Chasseur serait effacée aussitôt. Pour lui seul, le plafond est relevé de la pénalité.
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetKillTimer))]
    public static bool BeforeSetKillTimer(PlayerControl __instance, float time)
    {
        try
        {
            if (!__instance.AmOwner || !BountyHunterRole.Is(__instance.Data)) return true;

            var lobby = LobbyKillCooldown();
            if (lobby <= 0f) return true;

            var ceiling = BountyRules.KillTimerCeiling(lobby, Options.Punishment, __instance.killTimer);
            __instance.killTimer = Mathf.Clamp(time, 0f, ceiling);
            HudManager.Instance.KillButton.SetCoolDown(__instance.killTimer, ceiling);
            return false;
        }
        catch (Exception exception)
        {
            if (!_failed) ProjetMogusPlugin.Logger.LogError($"Chasseur de primes : plafond du délai de meurtre laissé au jeu : {exception}");
            _failed = true;
            return true;
        }
    }

    private static float LobbyKillCooldown() =>
        GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.KillCooldown);

    // Une nouvelle prime est tirée après chaque réunion.
    [RegisterEvent]
    public static void OnEndMeeting(EndMeetingEvent e) => _timeLeft = 0f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate(HudManager __instance)
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var show = local != null && local.Data != null && ShipStatus.Instance != null
                && BountyRules.ShowsBounty(BountyHunterRole.Is(local.Data), !local.Data.IsDead, MeetingHud.Instance != null);
            if (!show)
            {
                Arrow.Hide();
                Line.Hide();
                return;
            }

            _timeLeft -= Time.deltaTime;
            var target = _target.HasValue ? PlayerById(_target.Value) : null;
            // Sans personne à désigner, on ne retente qu'une fois par seconde.
            var redraw = _nobody
                ? _timeLeft <= 0f
                : BountyRules.NeedsNewTarget(target != null, target != null && IsEligible(target), _timeLeft);
            if (redraw) target = PickNewTarget();

            UpdateText(target);
            UpdateArrow(target);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Chasseur de primes : suivi de la prime abandonné pour cette partie : {exception}");
        }
    }

    [RegisterEvent]
    public static void OnAfterMurder(AfterMurderEvent e)
    {
        try
        {
            var killer = e.Source;
            var victim = e.Target;
            if (killer == null || victim == null || !killer.AmOwner || !BountyHunterRole.Is(killer.Data)) return;

            var killedBounty = _target.HasValue && victim.PlayerId == _target.Value;
            var lobby = LobbyKillCooldown();
            var cooldown = BountyRules.KillCooldown(killedBounty, lobby, Options.BountyKillCooldown, Options.Punishment);

            // Écrit d'abord en direct : le plafond ne s'abaisse jamais sous le délai en cours,
            // et le délai laissé par le meurtre (celui du lobby) gênerait un délai plus court.
            killer.killTimer = cooldown;
            killer.SetKillTimer(cooldown);
            ProjetMogusPlugin.Logger.LogInfo(killedBounty
                ? $"Chasseur de primes : la prime {NameOf(victim)} est tuée, délai de meurtre ramené à {cooldown:0.#} s ; nouvelle prime tirée."
                : $"Chasseur de primes : {NameOf(victim)} n'était pas la prime, délai de meurtre porté à {cooldown:0.#} s ({lobby:0.#} s du lobby + {Options.Punishment:0.#} s de pénalité).");

            if (killedBounty) _timeLeft = 0f;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Chasseur de primes : délai de meurtre non ajusté : {exception}");
        }
    }

    private static PlayerControl? PickNewTarget()
    {
        var eligible = new List<int>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && IsEligible(player)) eligible.Add(player.PlayerId);
        }

        var picked = BountyRules.PickTarget(eligible, _target, count => Dice.Next(count));
        _target = picked.HasValue ? (byte)picked.Value : null;
        // La flèche se met à jour tout de suite sur la nouvelle prime.
        _arrowTimer = 0f;

        var target = _target.HasValue ? PlayerById(_target.Value) : null;
        if (target == null)
        {
            if (!_nobody) ProjetMogusPlugin.Logger.LogInfo("Chasseur de primes : aucune prime possible (plus de joueur vivant hors imposteurs) ; nouvel essai chaque seconde.");
            _nobody = true;
            _target = null;
            _timeLeft = 1f;
            return null;
        }

        _nobody = false;
        _timeLeft = Options.BountyDuration;
        ProjetMogusPlugin.Logger.LogInfo($"Chasseur de primes : nouvelle prime, {NameOf(target)}, pour {_timeLeft:0} s ({eligible.Count} joueur(s) possible(s)).");
        return target;
    }

    // Vivant, présent, pas imposteur, pas sous le bouclier du Médecin.
    private static bool IsEligible(PlayerControl player)
    {
        var data = player.Data;
        if (data == null || data.IsDead || data.Disconnected) return false;
        if (Medic.MedicShield.Protected == player.PlayerId) return false;

        // Ni le partenaire amoureux du Chasseur.
        var local = PlayerControl.LocalPlayer;
        if (local != null && Lovers.LoversState.PartnerOf(local.PlayerId) == player.PlayerId) return false;

        var role = data.Role;
        return role == null || !role.IsImpostor;
    }

    private static void UpdateText(PlayerControl? target)
    {
        if (target == null)
        {
            Line.Show(Texts.Get(TextKeys.BountyHudNone));
            return;
        }

        Line.Show(TextKeys.BountyHud, (Name: NameOf(target), Seconds: Mathf.CeilToInt(Mathf.Max(0f, _timeLeft))),
            static (text, values) => text.Replace("%name%", values.Name).Replace("%seconds%", values.Seconds.ToString()));
    }

    private static void UpdateArrow(PlayerControl? target)
    {
        if (!Options.ShowArrow || target == null)
        {
            Arrow.Hide();
            return;
        }

        // La flèche montre où était la prime à la dernière mise à jour, pas où elle est.
        _arrowTimer -= Time.deltaTime;
        if (_arrowTimer <= 0f || !Arrow.Shown)
        {
            _arrowTimer = Options.ArrowInterval;
            _arrowPoint = target.transform.position;
        }

        Arrow.PointAt(_arrowPoint);
    }

    private static PlayerControl? PlayerById(byte id)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return info != null ? info.Object : null;
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";
}
