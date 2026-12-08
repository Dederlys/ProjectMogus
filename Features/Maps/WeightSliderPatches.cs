using System;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using ProjetMogus.Features.Roles.Distribution;
using UnityEngine;

namespace ProjetMogus.Features.Maps;

[HarmonyPatch]
public static class WeightSliderPatches
{
    /// <summary>La ligne d'une option chiffrée vient d'être créée : on y ajoute le curseur.</summary>
    private static void SetUpRow(ModdedNumberOption option, NumberOption row)
    {
        var isWeight = MapRotationOptions.IsWeight(option);
        if (!isWeight && !MapRotationOptions.IsTotal(option)) return;

        try
        {
            if (!isWeight) WeightTotal.SetUpRow(row);
            else if (row.transform.Find(WeightSlider.ObjectName) == null) WeightSlider.Attach(option, row);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Impossible d'adapter la ligne « {option.Title} » : {exception}");
        }
    }

    /// <summary>
    /// Toute modification de la valeur passe par ici (boutons, curseur, profil chargé,
    /// réglage reçu de l'hôte) : la poignée suit.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ModdedNumberOption), "OnValueChanged")]
    public static void AfterValueChanged(ModdedNumberOption __instance)
    {
        var isWeight = MapRotationOptions.IsWeight(__instance);
        if (!isWeight && !MapRotationOptions.IsTotal(__instance)) return;

        try
        {
            if (isWeight)
            {
                var row = __instance.OptionBehaviour;
                if (row != null) WeightSlider.Sync(__instance, row);
            }

            WeightTotal.Update();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Impossible de mettre à jour les chances : {exception}");
        }
    }

    /// <summary>
    /// MiraAPI appelle cette fonction juste après avoir créé chaque ligne : c'est là qu'on l'adapte.
    /// Le jeu limite aussi les clics à la zone visible de la liste : le curseur suit la même règle.
    /// </summary>
    /// <remarks>
    /// Ne pas patcher ModdedNumberOption.CreateOption : MiraAPI l'appelle par l'interface
    /// IModdedOption, et .NET 6 a planté le 7 décembre 2026 en cherchant la fonction patchée
    /// (coreclr.dll+0xdf41f, à la première ouverture des réglages du mod).
    /// </remarks>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(OptionBehaviour), nameof(OptionBehaviour.SetClickMask))]
    public static void AfterClickMaskSet(OptionBehaviour __instance, [HarmonyArgument(0)] Collider2D clickMask)
    {
        var component = __instance.GetComponent<MiraNumberOptionComponent>();
        var option = component != null ? component.NumberOption : null;
        var number = option != null ? __instance.TryCast<NumberOption>() : null;
        if (option != null && number != null)
        {
            SetUpRow(option, number);
            ImpostorRoleCap.SetUpRow(option);
        }

        var root = __instance.transform.Find(WeightSlider.ObjectName);
        if (root == null) return;

        var slider = root.GetComponent<SlideBar>();
        if (slider != null) slider.ClickMask = clickMask;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(SlideBar), nameof(SlideBar.ReceiveClickDrag))]
    public static bool BeforeDrag(SlideBar __instance) => !WeightSlider.HandleDrag(__instance);
}
