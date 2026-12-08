using System;
using HarmonyLib;
using MiraAPI.Presets;

namespace ProjetMogus.Features.Profiles;

[HarmonyPatch]
public static class ProfilePatches
{
    // Après le patch de MiraAPI sur la même méthode, qui crée les boutons de l'onglet.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(GamePresetsTab), nameof(GamePresetsTab.OnEnable))]
    public static void AfterTabEnabled(GamePresetsTab __instance)
    {
        try
        {
            ProfileTabUi.Refresh(__instance);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Impossible de compléter l'onglet Presets : {exception}");
        }
    }

    /// <summary>Un clic sur un profil le charge : il devient le profil actif.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(OptionPreset), nameof(OptionPreset.LoadPreset))]
    public static void AfterPresetLoaded(OptionPreset __instance)
    {
        if (__instance.Plugin.PluginId != ProjetMogusPlugin.Id) return;

        ActiveProfile.Set(__instance.Name);
        ProfileTabUi.RefreshIfOpen();
    }

    /// <summary>« Save » de MiraAPI crée un profil sous le nom saisi : il devient le profil actif.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(SavePresetPopup), nameof(SavePresetPopup.CreatePopup))]
    public static void BeforeSavePopup(ref Action<string> saveAction)
    {
        var original = saveAction;
        saveAction = name =>
        {
            // Avant l'enregistrement : MiraAPI rouvre ensuite l'onglet, qui affiche le profil actif.
            if (!string.IsNullOrEmpty(name) && ProfileTabUi.IsOurPage()) ActiveProfile.Set(name);
            original(name);
        };
    }
}
