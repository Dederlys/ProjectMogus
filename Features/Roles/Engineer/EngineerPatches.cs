using System;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Engineer;

/// <summary>
/// Autour de l'Ingénieur : son nombre de réparations est remis au réglage à chaque nouvelle
/// partie (il ne se recharge pas en réunion) ; quand il est dans un évent, les imposteurs
/// voient tous les évents entourés de sa couleur, si le réglage l'autorise.
/// </summary>
[HarmonyPatch]
public static class EngineerPatches
{
    private static readonly int Outline = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColor = Shader.PropertyToID("_OutlineColor");
    private static readonly int AddColor = Shader.PropertyToID("_AddColor");

    private static bool _highlighted;
    private static bool _failed;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _highlighted = false;
        _failed = false;
        try
        {
            var fixes = (int)OptionGroupSingleton<EngineerOptions>.Instance.Fixes;
            CustomButtonSingleton<EngineerRepairButton>.Instance.SetUses(fixes);
            ProjetMogusPlugin.Logger.LogInfo($"Ingénieur : {fixes} réparation(s) à distance pour cette partie (réglage).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Ingénieur : nombre de réparations non remis au réglage : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var ship = ShipStatus.Instance;
            if (local == null || local.Data == null || ship == null || ship.AllVents == null) return;

            var role = local.Data.Role;
            // Les évents ne sont regardés que si ce joueur peut voir le surlignage.
            var show = EngineerRules.SeesVentHighlight(
                OptionGroupSingleton<EngineerOptions>.Instance.VentsHighlighted,
                role != null && role.IsImpostor,
                !local.Data.IsDead,
                engineerInVent: true) && EngineerInVent();

            if (show)
            {
                foreach (var vent in ship.AllVents)
                {
                    if (vent == null || vent.myRend == null) continue;

                    vent.myRend.material.SetFloat(Outline, 1f);
                    vent.myRend.material.SetColor(OutlineColor, ModEngineerRole.Color);
                }
            }
            else if (_highlighted)
            {
                // À la sortie de l'évent : contour retiré, sauf sur l'évent que le jeu surligne
                // lui-même en rouge parce que l'imposteur peut l'emprunter.
                foreach (var vent in ship.AllVents)
                {
                    if (vent == null || vent.myRend == null) continue;
                    if (vent.myRend.material.GetColor(AddColor) != Color.red) vent.myRend.material.SetFloat(Outline, 0f);
                }
            }

            if (show == _highlighted) return;

            _highlighted = show;
            ProjetMogusPlugin.Logger.LogInfo(show
                ? "Ingénieur : il est dans un évent, les évents sont surlignés pour l'imposteur local (réglage actif)."
                : "Ingénieur : surlignage des évents retiré (il n'est plus dans un évent, ou le joueur local ne doit plus le voir).");
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Ingénieur : surlignage des évents abandonné pour cette partie : {exception}");
        }
    }

    private static bool EngineerInVent()
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.inVent && player.Data != null && !player.Data.IsDead && ModEngineerRole.Is(player.Data)) return true;
        }

        return false;
    }
}
