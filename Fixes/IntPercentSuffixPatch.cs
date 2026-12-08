using System.Globalization;
using HarmonyLib;
using MiraAPI.Utilities;

namespace ProjetMogus.Fixes;

/// <summary>
/// MiraAPI 0.6.1 n'affiche le suffixe « % » que pour les options à virgule. Une option
/// entière (0 à 100 par pas de 5) passe par le code du jeu, qui ne connaît pas ce suffixe
/// et affiche « s ». On rend ici le pourcentage pour les options entières.
/// </summary>
[HarmonyPatch(typeof(IntGameSetting), nameof(IntGameSetting.GetValueString))]
public static class IntPercentSuffixPatch
{
    public static bool Prefix(IntGameSetting __instance, [HarmonyArgument(0)] float value, ref string __result)
    {
        if ((MiraNumberSuffixes)(int)__instance.SuffixType != MiraNumberSuffixes.Percent) return true;

        __result = value.ToString(__instance.FormatString, NumberFormatInfo.InvariantInfo) + "%";
        return false;
    }
}
