using System;
using HarmonyLib;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Délai de l'éjecté affiché sur le bouton « Utiliser » quand il vise les jumelles (icône de la
/// sécurité), comme le délai d'un bouton de rôle : demande de l'utilisateur le 10 décembre 2026,
/// à la place des secondes écrites dans le message d'éjection.
/// </summary>
/// <remarks>
/// Le jeu redonne l'objet visé à <c>UseButton.SetTarget</c> à chaque pas (voir
/// <c>PortalUsePatches</c>) : le décompte est reposé à chaque appel. Le délai lui-même est tenu
/// par l'hôte ; le joueur local garde seulement la fin annoncée (éjection, ou refus pour délai).
/// </remarks>
public static partial class FungleBinoculars
{
    private static float _cooldownEnd;
    private static float _cooldownTotal;
    private static bool _cooldownShown;

    /// <summary>Retient le délai annoncé par l'hôte au joueur local.</summary>
    private static void SetLocalCooldown(float secondsLeft)
    {
        if (secondsLeft <= 0f) return;

        _cooldownEnd = Time.time + secondsLeft;
        _cooldownTotal = FungleBinocularRules.ButtonCooldownTotal(secondsLeft, Settings.BinocularsEjectCooldown);
        ProjetMogusPlugin.Logger.LogInfo($"Jumelles : délai de {secondsLeft:0.0} s affiché sur le bouton des jumelles.");
    }

    private static void ResetButtonCooldown()
    {
        _cooldownEnd = 0f;
        _cooldownTotal = 0f;
        _cooldownShown = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(UseButton), nameof(UseButton.SetTarget))]
    public static void AfterSetTarget(UseButton __instance, IUsable target)
    {
        if (_failed) return;

        try
        {
            var left = _cooldownEnd - Time.time;
            var console = target != null ? target.TryCast<SystemConsole>() : null;
            var show = left > 0f && _cooldownTotal > 0f && console != null && IsBinocularConsole(console);

            if (show)
            {
                __instance.SetCoolDown(left, _cooldownTotal);
                _cooldownShown = true;
            }
            else if (_cooldownShown)
            {
                // Comme pour le portail : ResetCoolDown cache le décompte, SetCooldownFill retire le voile gris.
                __instance.ResetCoolDown();
                __instance.SetCooldownFill(0f);
                _cooldownShown = false;
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Jumelles : délai sur le bouton mal affiché, arrêté pour la partie : {exception}");
        }
    }
}
