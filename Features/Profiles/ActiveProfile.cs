using System;
using System.Linq;
using BepInEx.Configuration;
using MiraAPI.PluginLoading;
using MiraAPI.Presets;
using MiraAPI.Roles;

namespace ProjetMogus.Features.Profiles;

/// <summary>
/// Profil actif : le dernier profil (« preset » MiraAPI) chargé ou créé depuis l'onglet
/// Presets. MiraAPI ne retient pas lequel est en cours et n'écrit dans un profil qu'à sa
/// création ; on mémorise donc son nom ici pour pouvoir y réenregistrer les réglages.
/// </summary>
public static class ActiveProfile
{
    /// <summary>Profil que MiraAPI recrée à chaque lancement avec les valeurs d'origine.</summary>
    public const string DefaultProfileName = "Default";

    private static ConfigEntry<string>? _entry;
    private static bool _valueMissingLogged;

    private static ConfigEntry<string> Entry => _entry ??= ProjetMogusPlugin.Settings.Bind(
        "Interne",
        "ProfilActif",
        string.Empty,
        "Dernier profil chargé ou créé depuis l'onglet Presets. Géré par le mod.");

    /// <summary>Nom du profil actif, vide s'il n'y en a pas.</summary>
    public static string Name => Entry.Value;

    public static MiraPluginInfo? Plugin => MiraPluginManager.GetPluginByGuid(ProjetMogusPlugin.Id);

    public static void Set(string name)
    {
        if (string.Equals(Entry.Value, name, StringComparison.Ordinal)) return;

        Entry.Value = name;
        ProjetMogusPlugin.Logger.LogInfo($"Profil actif : {(name.Length == 0 ? "aucun" : name)}.");
    }

    /// <summary>Le profil actif parmi ceux du mod, ou null s'il n'existe pas (ou plus).</summary>
    public static OptionPreset? Find()
    {
        var name = Name;
        var plugin = Plugin;
        if (name.Length == 0 || plugin == null) return null;

        // Les noms viennent de noms de fichiers : Windows ne distingue pas la casse.
        return plugin.Presets.FirstOrDefault(
            preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Vrai pour le profil d'origine : l'enregistrer serait perdu au lancement suivant.</summary>
    public static bool IsReadOnly(OptionPreset preset) =>
        string.Equals(preset.Name, DefaultProfileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Vrai si au moins un réglage du lobby diffère de ce que contient le profil.</summary>
    public static bool HasUnsavedChanges(OptionPreset preset)
    {
        foreach (var option in preset.Plugin.Options)
        {
            if (!option.IncludeInPreset || option.ConfigDefinition == null) continue;
            if (!preset.PresetConfig.ContainsKey(option.ConfigDefinition)) return true;

            var saved = preset.PresetConfig[option.ConfigDefinition].BoxedValue;
            // IModdedOption n'expose pas la valeur : elle est sur ModdedOption<T>.Value, lue par
            // son nom (noté dans docs/dependances-miraapi.md, n° 4).
            var property = option.GetType().GetProperty("Value");
            if (property == null && !_valueMissingLogged)
            {
                _valueMissingLogged = true;
                ProjetMogusPlugin.Logger.LogError(
                    $"Profils : propriété « Value » introuvable sur {option.GetType().Name} ; le profil actif paraîtra toujours « modifié ».");
            }

            var current = property?.GetValue(option);
            if (!Equals(saved, current)) return true;
        }

        return false;
    }

    /// <summary>Écrit les réglages en cours dans le profil, comme le fait « Save » de MiraAPI.</summary>
    public static void Save(OptionPreset preset)
    {
        var plugin = preset.Plugin;
        foreach (var option in plugin.Options)
        {
            if (option.IncludeInPreset) option.SaveToPreset(preset.PresetConfig, false);
        }

        foreach (var role in plugin.Roles.Values.OfType<ICustomRole>())
        {
            if (!role.Configuration.HideSettings) role.SaveToPreset(preset.PresetConfig, false);
        }

        preset.PresetConfig.Save();
        ProjetMogusPlugin.Logger.LogInfo($"Réglages enregistrés dans le profil « {preset.Name} ».");
    }
}
