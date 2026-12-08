using System;
using HarmonyLib;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Deputy;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.PortalMaker;

/// <summary>
/// Près d'un portail actif, le bouton « Utiliser » du jeu devient « Entrer », pour tous sauf le
/// Faiseur vivant, qui a ses deux boutons (demande de l'utilisateur, 7 décembre 2026 : pas de
/// bouton en plus pour les autres rôles). Le portail passe après tout le reste : dès que le jeu
/// vise une tâche, une console, une échelle…, « Utiliser » garde son rôle normal. Il passe en
/// revanche avant « Caresser » : le familier suit son maître, qui ne pourrait jamais entrer.
/// </summary>
/// <remarks>
/// Lu dans le code du jeu : à chaque pas, PlayerControl.FixedUpdate donne l'objet visé (ou rien)
/// à HudManager.ToggleUseAndPetButton, qui choisit entre « Utiliser » et « Caresser » puis appelle
/// UseButton.SetTarget ; sans objet, celui-ci remet l'image et le texte d'origine. Rien n'est donc
/// à défaire en quittant le portail. Le clic et la touche passent tous deux par UseButton.DoClick.
/// </remarks>
[HarmonyPatch]
public static class PortalUsePatches
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.PortailEntrer.png", typeof(PortalUsePatches).Assembly);

    private static bool _failed;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart() => _failed = false;

    // Vrai si « Utiliser » doit montrer le portail, quand le jeu ne vise rien d'autre.
    private static bool Shows(PlayerControl? local) =>
        !_failed && PortalState.Active && local != null && local.Data != null
        && PortalRules.ShowsOnUse(PortalMakerRole.Is(local.Data), PortalState.Waiting, PortalState.DestinationFor(local));

    [HarmonyPrefix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.ToggleUseAndPetButton))]
    public static void BeforeToggle(IUsable useTarget, ref bool canPet)
    {
        try
        {
            if (canPet && useTarget == null && Shows(PlayerControl.LocalPlayer)) canPet = false;
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(UseButton), nameof(UseButton.SetTarget))]
    public static bool BeforeSetTarget(UseButton __instance, IUsable target)
    {
        try
        {
            if (target != null || __instance.fastUseSettings == null || !Shows(PlayerControl.LocalPlayer)) return true;

            __instance.currentTarget = null;
            var icon = Icon.LoadAsset();
            if (__instance.graphic.sprite != icon)
            {
                // D'abord l'aspect normal d'« Utiliser » : la couleur du texte change selon l'objet visé avant.
                __instance.SetFromSettings(__instance.fastUseSettings[ImageNames.UseButton]);
                __instance.graphic.sprite = icon;
                CooldownHelpers.SetCooldownNormalizedUvs(__instance.graphic);
                __instance.buttonLabelText.text = Texts.Get(TextKeys.PortalUse).ToUpperInvariant();
            }

            __instance.SetEnabled();
            // Décompte de l'attente avant le passage, ou du délai depuis le passage précédent.
            var (left, total) = PortalState.UseTimer;
            if (left > 0f && total > 0f) __instance.SetCoolDown(left, total);
            else
            {
                // ResetCoolDown cache le décompte mais remet le voile gris du délai sur toute l'icône ;
                // le jeu le retire ensuite par SetCooldownFill, comme ici (retour du 8 décembre 2026).
                __instance.ResetCoolDown();
                __instance.SetCooldownFill(0f);
            }

            return false;
        }
        catch (Exception exception)
        {
            Fail(exception);
            return true;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(UseButton), nameof(UseButton.DoClick))]
    public static bool BeforeClick(UseButton __instance)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (!__instance.isActiveAndEnabled || __instance.currentTarget != null || !Shows(local)) return true;

            // En attente ou en délai : le clic ne fait rien.
            if (PortalState.UseTimer.Left > 0f || PortalState.DestinationFor(local) is not { } destination) return false;

            // Menotté par l'Adjoint : le portail est bloqué, comme l'était le bouton « Entrer ».
            if (DeputyState.Intercept("portail", true)) return false;

            PortalState.Travel(local, destination);
            return false;
        }
        catch (Exception exception)
        {
            Fail(exception);
            return true;
        }
    }

    // Une erreur ici reviendrait à chaque pas de jeu : on rend « Utiliser » au jeu et on le dit une fois.
    private static void Fail(Exception exception)
    {
        _failed = true;
        ProjetMogusPlugin.Logger.LogError($"Faiseur de portails : « Entrer » abandonné pour cette partie sur le bouton « Utiliser », qui redevient celui du jeu : {exception}");
    }
}
