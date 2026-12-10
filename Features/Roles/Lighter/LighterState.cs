using System;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Roles.Trickster;

namespace ProjetMogus.Features.Roles.Lighter;

/// <summary>
/// Vision de l'Éclaireur : après le calcul du rayon par le jeu, celui de l'Éclaireur vivant est
/// remplacé par la vision des équipiers lumières allumées multipliée par un mélange des deux
/// réglages selon le niveau des lumières. Pendant une coupure du Farceur, il voit comme lumières éteintes (le
/// Farceur le laisse passer, voir <see cref="TricksterState.AfterLightRadius"/>).
/// Les décisions suivent <see cref="LighterRules"/>.
/// </summary>
[HarmonyPatch]
public static class LighterState
{
    private static bool _radiusLogged;
    private static bool _blackoutLogged;
    private static bool _failed;

    private static LighterOptions Options => OptionGroupSingleton<LighterOptions>.Instance;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _radiusLogged = false;
        _blackoutLogged = false;
        _failed = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    public static void AfterLightRadius(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (_failed || player == null || !LighterRules.Applies(LighterRole.Is(player), player.IsDead)) return;

        try
        {
            var darkness = TricksterState.Darkness;
            var level = LighterRules.LightsLevel(SwitchLevel(__instance), darkness);
            var before = __result;
            var crewVision = CrewVision();
            __result = LighterRules.Radius(__instance.MaxLightRadius, crewVision, level, Options.VisionLightsOn, Options.VisionLightsOff);

            if (darkness >= 1f && !_blackoutLogged)
            {
                _blackoutLogged = true;
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Éclaireur : coupure des lumières du Farceur prise en compte pour {player.PlayerName} ; il voit comme lumières éteintes (x{Options.VisionLightsOff:0.00}), rayon {__result:0.00}.");
            }

            if (!_radiusLogged)
            {
                _radiusLogged = true;
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Éclaireur : rayon de vision de {player.PlayerName} changé, {before:0.00} -> {__result:0.00} " +
                    $"(maximum de la carte {__instance.MaxLightRadius:0.00}, vision des équipiers x{crewVision:0.00}, lumières à {level * 100f:0} %, x{Options.VisionLightsOn:0.00} allumées, x{Options.VisionLightsOff:0.00} éteintes).");
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Éclaireur : vision abandonnée pour cette partie : {exception}");
        }
    }

    // Réglage « vision des équipiers » du salon (celui de la carte s'il y en a un, déjà appliqué).
    private static float CrewVision()
    {
        var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
        return options != null ? options.GetFloat(AmongUs.GameOptions.FloatOptionNames.CrewLightMod) : 1f;
    }

    // Niveau de l'interrupteur du système électrique (0 = éteint, 1 = allumé) ; 1 sur une carte sans panne de lumière.
    private static float SwitchLevel(ShipStatus ship)
    {
        if (ship.Systems == null || !ship.Systems.ContainsKey(SystemTypes.Electrical)) return 1f;

        var switches = ship.Systems[SystemTypes.Electrical].TryCast<SwitchSystem>();
        return switches != null ? switches.Level : 1f;
    }
}
