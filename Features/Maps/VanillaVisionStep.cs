using System;
using AmongUs.GameOptions;
using HarmonyLib;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Les deux réglages de vision du jeu (« Vision des équipiers », « Vision des imposteurs ») par
/// crans de 0,125 au lieu de 0,25 (<see cref="VisionSteps"/>), chez chaque joueur : l'hôte règle
/// par 0,125, les autres lisent la troisième décimale au lieu d'un arrondi.
/// </summary>
/// <remarks>
/// Le jeu garde le cran et l'affichage de chaque réglage dans une fiche (FloatGameSetting),
/// commune à la fenêtre des réglages et au résumé du salon. La fiche est corrigée juste avant
/// que le jeu s'en serve : quand il fabrique la ligne du réglage, et quand il en écrit la valeur.
/// Les bornes ne sont pas touchées. Les deux fonctions sont virtuelles : le jeu ne les recopie
/// pas chez leurs appelants.
/// </remarks>
[HarmonyPatch]
public static class VanillaVisionStep
{
    private static bool _failed;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NumberOption), nameof(NumberOption.SetUpFromData))]
    public static void BeforeRow(BaseGameSetting data)
    {
        if (_failed || data == null) return;

        try
        {
            Refine(data.TryCast<FloatGameSetting>());
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(FloatGameSetting), nameof(FloatGameSetting.GetValueString))]
    public static void BeforeText(FloatGameSetting __instance)
    {
        if (_failed) return;

        try
        {
            Refine(__instance);
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void Refine(FloatGameSetting? setting)
    {
        if (setting == null) return;

        var name = setting.OptionName;
        if (name != FloatOptionNames.CrewLightMod && name != FloatOptionNames.ImpostorLightMod) return;

        // Déjà fait pour cette fiche : elle sert jusqu'à la fermeture du jeu.
        if (setting.Increment == VisionSteps.Step && setting.FormatString == VisionSteps.Format) return;

        var before = setting.Increment;
        var format = setting.FormatString;
        setting.Increment = VisionSteps.Step;
        setting.FormatString = VisionSteps.Format;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Vision du jeu : réglage {name} par crans de {VisionSteps.Step} au lieu de {before}, affichage « {VisionSteps.Format} » au lieu de « {format} » ; " +
            $"bornes inchangées ({setting.ValidRange.min} à {setting.ValidRange.max}).");
    }

    private static void Fail(Exception exception)
    {
        _failed = true;
        ProjetMogusPlugin.Logger.LogError($"Vision du jeu : crans de {VisionSteps.Step} non posés, le jeu garde ses crans de {VisionSteps.GameStep} : {exception}");
    }
}
