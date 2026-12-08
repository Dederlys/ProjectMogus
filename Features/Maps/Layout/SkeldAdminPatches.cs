using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps.Settings;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Option « Table d'administration désactivée » de The Skeld : la console n'est plus ciblée
/// (pas de surbrillance, bouton Utiliser éteint) et ne s'ouvre plus. Le réglage est lu à chaque
/// fois : rien à remettre en place en fin de partie. S'applique chez chaque joueur.
/// </summary>
[HarmonyPatch(typeof(MapConsole))]
public static class SkeldAdminPatches
{
    /// <summary>Vrai sur The Skeld (et ses variantes) quand l'option est activée.</summary>
    public static bool IsBlocked =>
        MapKind.IsSkeld(ShipStatus.Instance)
        && OptionGroupSingleton<SkeldSettings>.Instance.AdminDisabled;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(MapConsole.CanUse))]
    public static bool BeforeCanUse(ref float __result, out bool canUse, out bool couldUse)
    {
        // Valeurs par défaut exigées par « out » ; le jeu les recalcule si la table reste utilisable.
        canUse = false;
        couldUse = false;
        if (!IsBlocked) return true;

        __result = float.MaxValue;
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(MapConsole.Use))]
    public static bool BeforeUse() => !IsBlocked;
}

/// <summary>
/// À la mise en place de la carte, écrit dans le journal l'état de la table d'administration et
/// le vérifie en interrogeant la console comme le fait le jeu.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Begin))]
public static class SkeldAdminReport
{
    public static void Postfix(ShipStatus __instance)
    {
        if (!MapKind.IsSkeld(__instance)) return;

        var disabled = OptionGroupSingleton<SkeldSettings>.Instance.AdminDisabled;
        var console = Object.FindObjectOfType<MapConsole>();
        var player = PlayerControl.LocalPlayer;
        if (console == null || player == null || player.Data == null)
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Table d'administration de The Skeld : {(disabled ? "désactivée" : "active")} (contrôle impossible : console ou joueur introuvable).");
            return;
        }

        console.CanUse(player.Data, out _, out var couldUse);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Table d'administration de The Skeld : {(disabled ? "désactivée" : "active")} d'après le réglage ; " +
            $"contrôle auprès de la console : {(couldUse ? "utilisable" : "inutilisable")}.");
    }
}
