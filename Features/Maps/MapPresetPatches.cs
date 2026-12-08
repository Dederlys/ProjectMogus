using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MiraAPI.Presets;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Signale à <see cref="MapSettingsDefaults"/> qu'un preset est en cours de lecture (chargement
/// complet, ou remise à zéro d'un groupe) : MiraAPI y change les cases comme le ferait un clic.
/// </summary>
[HarmonyPatch]
public static class MapPresetPatches
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(OptionPreset), nameof(OptionPreset.LoadPreset));
        yield return AccessTools.Method(typeof(OptionPreset), nameof(OptionPreset.ResetOption));
    }

    [HarmonyPrefix]
    public static void Before() => MapSettingsDefaults.LoadingPreset = true;

    // Finalizer et non postfix : la marque doit tomber même si la lecture échoue.
    [HarmonyFinalizer]
    public static void After() => MapSettingsDefaults.LoadingPreset = false;
}
