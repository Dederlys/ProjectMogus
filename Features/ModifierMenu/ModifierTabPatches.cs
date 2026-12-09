using System.Reflection;
using HarmonyLib;
using MiraAPI.Patches.Options;

namespace ProjetMogus.Features.ModifierMenu;

/// <summary>
/// Branche <see cref="ModifierTab"/> sur la fonction de MiraAPI qui place, à chaque image, le
/// contenu de l'onglet Modificateurs.
/// </summary>
/// <remarks>
/// GameOptionsMenuPatch.ModifiersUpdate est une fonction statique que MiraAPI appelle directement,
/// jamais par une interface (voir la remarque de <see cref="Maps.WeightSliderPatches"/>). Sa classe
/// n'est pas publique : on la cherche par son nom, et si elle manque, l'onglet de MiraAPI reste.
/// Appui sur l'intérieur de MiraAPI, noté dans docs/dependances-miraapi.md (n° 1).
/// </remarks>
[HarmonyPatch]
public static class ModifierTabPatches
{
    private const string TargetType = "MiraAPI.Patches.Options.GameOptionsMenuPatch";
    private const string TargetName = "ModifiersUpdate";

    public static bool Prepare(MethodBase? original)
    {
        if (original != null || FindTarget() != null) return true;

        ProjetMogusPlugin.Logger.LogError($"Onglet Modificateurs : {TargetType}.{TargetName} introuvable, la liste de MiraAPI reste en place.");
        return false;
    }

    public static MethodBase TargetMethod() => FindTarget()!;

    [HarmonyPrefix]
    public static bool BeforePlace([HarmonyArgument(0)] ref float end) => !ModifierTab.Place(ref end);

    private static MethodInfo? FindTarget()
    {
        var method = typeof(MenuState).Assembly.GetType(TargetType)?
            .GetMethod(TargetName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var parameters = method?.GetParameters();
        return parameters is { Length: 1 } && parameters[0].ParameterType == typeof(float).MakeByRefType() ? method : null;
    }
}

/// <summary>Chaque changement d'onglet ou de mod réactive ce menu : l'onglet repart de la liste.</summary>
[HarmonyPatch(typeof(GameOptionsMenu), nameof(GameOptionsMenu.OnEnable))]
public static class ModifierTabOpenedPatch
{
    public static void Postfix() => ModifierTab.BackToList();
}
