using System;
using System.Linq;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// « Rôle de l'hôte » et « Rôle forcé de ce joueur de test » : rôles par ordre alphabétique dans
/// la langue du joueur, « Aléatoire » toujours en premier (<see cref="RoleListRules"/>).
/// </summary>
/// <remarks>
/// La liste est triée à chaque ouverture des réglages, avant que MiraAPI n'en crée les lignes :
/// la langue a pu changer depuis. MiraAPI enregistre et envoie le rôle choisi, pas sa place dans
/// la liste : la configuration, les presets et les joueurs d'une autre langue ne voient rien.
/// </remarks>
[HarmonyPatch]
public static class RoleListPatches
{
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Start))]
    public static void BeforeSettingsOpen()
    {
        try
        {
            foreach (var option in OptionGroupSingleton<TestPlayerOptions>.Instance.Children.OfType<ModdedEnumOption<HostTestRole>>())
            {
                Sort(option);
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Outil de test : listes de rôles non triées : {exception}");
        }
    }

    private static void Sort(ModdedEnumOption<HostTestRole> option)
    {
        var roles = option.UnderlyingValues;
        var keys = option.Values;
        var labels = option.StringNameValues;
        if (keys.Length != roles.Length || labels.Length != roles.Length)
        {
            ProjetMogusPlugin.Logger.LogWarning(
                $"Outil de test : « {Texts.Get(option.Title)} » non triée, {roles.Length} rôle(s) pour {keys.Length} libellé(s).");
            return;
        }

        var names = keys.Select(Texts.Get).ToArray();
        var order = RoleListRules.Order(names, Array.IndexOf(roles, HostTestRole.Random));
        if (order.SequenceEqual(Enumerable.Range(0, order.Length))) return;

        // Les trois tableaux de MiraAPI se répondent place par place : même ordre pour tous.
        order.Select(index => roles[index]).ToArray().CopyTo(roles, 0);
        order.Select(index => keys[index]).ToArray().CopyTo(keys, 0);
        order.Select(index => labels[index]).ToArray().CopyTo(labels, 0);

        // Le jeu garde sa propre copie des libellés, pour l'écran qui résume les réglages du salon.
        var data = option.Data != null ? option.Data.TryCast<StringGameSetting>() : null;
        if (data != null)
        {
            data.Values = labels;
            data.Index = Array.IndexOf(roles, HostTestRole.Random);
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Outil de test : « {Texts.Get(option.Title)} » triée : {string.Join(", ", order.Select(index => names[index]))}.");
    }
}
