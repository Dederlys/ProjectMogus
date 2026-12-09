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
    /// Une chance ou le total vient de changer de valeur, d'où que vienne le changement (boutons,
    /// curseur, profil chargé, réglage reçu de l'hôte) : chaque poignée se replace sur la valeur
    /// de son option, puis le total est recalculé. Appelée par MiraAPI, par sa voie publique
    /// (<see cref="MapRotationOptions.ChancesChanged"/>) : le mod ne patche plus l'option.
    /// </summary>
    public static void ChancesChanged()
    {
        try
        {
            var children = OptionGroupSingleton<MapRotationOptions>.Instance?.Children;
            if (children == null) return;

            foreach (var child in children)
            {
                if (child is not ModdedNumberOption option || !MapRotationOptions.IsWeight(option)) continue;

                // Pas de ligne tant que l'onglet n'a pas été ouvert : rien à replacer.
                var row = option.OptionBehaviour;
                if (row != null) WeightSlider.Sync(option, row);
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
