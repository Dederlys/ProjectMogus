using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using MiraAPI.LocalSettings;
using MiraAPI.LocalSettings.Attributes;
using ProjetMogus.Features.MeetingInfo;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.PlayerSettings;

/// <summary>
/// Réglages du joueur, et non de la partie : un onglet « Projet Mogus » dans l'écran d'options
/// du jeu (la roue dentée), à côté des onglets Général, Graphismes, etc. Chaque joueur règle
/// les siens ; ils sont gardés dans le fichier de config du mod et valent pour toutes les
/// parties, hôte ou non.
/// </summary>
/// <remarks>
/// MiraAPI découvre seul cette classe, la construit avec le fichier de config du mod et
/// traduit le nom de l'onglet, le nom de la section et le nom de chaque réglage à partir de
/// leur clé de texte. Le nom de la section de config sert de titre dans l'onglet.
/// L'explication affichée au survol d'un bouton, elle, n'est pas traduite par MiraAPI : on lui
/// donne une clé de texte, que <see cref="TranslateDescriptions"/> remplace par le texte dans
/// la langue du jeu à chaque construction et à chaque ouverture de l'onglet.
/// </remarks>
public class PlayerSettingsTab : LocalSettingsTab
{
    // Clé de texte de l'explication de chaque réglage, relevée avant de la remplacer par son texte.
    private readonly Dictionary<ILocalSetting, string> _descriptionKeys = new();
    private bool _descriptionsFailed;

    public PlayerSettingsTab(ConfigFile config) : base(config)
    {
        // Ces descriptions vont dans le fichier de config ; l'explication affichée en jeu vient
        // des fichiers de langue (clés « ….Help »).
        MeetingRolesWhenDead = config.Bind(
            TextKeys.MeetingInfo, "RolesWhenDead", true,
            "En réunion, quand on est mort : le rôle de chaque joueur sous son pseudo.");
        MeetingTasksWhenDead = config.Bind(
            TextKeys.MeetingInfo, "TasksWhenDead", true,
            "En réunion, quand on est mort : pour les équipiers, les tâches faites sur le total.");
        MeetingOwnRoleWhenAlive = config.Bind(
            TextKeys.MeetingInfo, "OwnRoleWhenAlive", true,
            "En réunion, quand on est vivant : un rappel de son propre rôle sous son pseudo.");
        MeetingOwnTasksWhenAlive = config.Bind(
            TextKeys.MeetingInfo, "OwnTasksWhenAlive", true,
            "En réunion, quand on est vivant : ses propres tâches faites sur le total, sous son pseudo.");
        MeetingColorTone = config.Bind(
            TextKeys.MeetingInfo, "ColorTone", true,
            "En réunion : une lettre sous chaque pseudo dit si sa couleur compte comme claire ou sombre (indices du Médium, du Détective, journal des portails).");
    }

    public override string TabName => "Projet Mogus";

    [LocalToggleSetting(TextKeys.MeetingInfoRolesWhenDead, TextKeys.MeetingInfoRolesWhenDeadHelp)]
    public ConfigEntry<bool> MeetingRolesWhenDead { get; }

    [LocalToggleSetting(TextKeys.MeetingInfoTasksWhenDead, TextKeys.MeetingInfoTasksWhenDeadHelp)]
    public ConfigEntry<bool> MeetingTasksWhenDead { get; }

    [LocalToggleSetting(TextKeys.MeetingInfoOwnRole, TextKeys.MeetingInfoOwnRoleHelp)]
    public ConfigEntry<bool> MeetingOwnRoleWhenAlive { get; }

    [LocalToggleSetting(TextKeys.MeetingInfoOwnTasks, TextKeys.MeetingInfoOwnTasksHelp)]
    public ConfigEntry<bool> MeetingOwnTasksWhenAlive { get; }

    [LocalToggleSetting(TextKeys.MeetingInfoColorTone, TextKeys.MeetingInfoColorToneHelp)]
    public ConfigEntry<bool> MeetingColorTone { get; }

    /// <summary>Vrai si le joueur veut la lettre clair/sombre sous chaque pseudo en réunion.</summary>
    public static bool ColorTone => LocalSettingsTabSingleton<PlayerSettingsTab>.Instance.MeetingColorTone.Value;

    /// <summary>Réglages de la ligne ajoutée sous les pseudos en réunion.</summary>
    public static MeetingInfoSettings Meeting
    {
        get
        {
            var tab = LocalSettingsTabSingleton<PlayerSettingsTab>.Instance;
            return new MeetingInfoSettings(
                tab.MeetingRolesWhenDead.Value,
                tab.MeetingTasksWhenDead.Value,
                tab.MeetingOwnRoleWhenAlive.Value,
                tab.MeetingOwnTasksWhenAlive.Value);
        }
    }

    public override GameObject CreateTab(OptionsMenuBehaviour instance)
    {
        TranslateDescriptions();
        return base.CreateTab(instance);
    }

    public override void Open()
    {
        TranslateDescriptions();
        base.Open();
    }

    public override void OnOptionChanged(ConfigEntryBase configEntry)
    {
        base.OnOptionChanged(configEntry);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Réglage du joueur « {configEntry.Definition.Key} » : {configEntry.BoxedValue} (changé depuis l'écran d'options du jeu).");
    }

    /// <summary>
    /// Met l'explication de chaque réglage dans la langue réglée dans le jeu. MiraAPI l'affiche
    /// telle quelle au survol du bouton et ne permet pas de la changer : on écrit donc dans le
    /// champ qui la porte.
    /// </summary>
    private void TranslateDescriptions()
    {
        if (_descriptionsFailed) return;

        try
        {
            foreach (var setting in Settings)
            {
                if (!_descriptionKeys.TryGetValue(setting, out var key))
                {
                    key = setting.Description;
                    _descriptionKeys[setting] = key;
                }

                var field = DescriptionField(setting.GetType());
                if (field == null) throw new MissingFieldException(setting.GetType().Name, "Description");

                field.SetValue(setting, Texts.Get(key));
            }
        }
        catch (Exception exception)
        {
            // Sans traduction, le survol affiche la clé de texte : gênant, mais rien ne casse.
            _descriptionsFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Réglages du joueur : explications au survol non traduites : {exception}");
        }
    }

    // Appui sur l'intérieur de MiraAPI (champ privé), noté dans docs/dependances-miraapi.md (n° 3).
    private static FieldInfo? DescriptionField(Type? type)
    {
        for (; type != null; type = type.BaseType)
        {
            var field = type.GetField(
                "<Description>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field != null) return field;
        }

        return null;
    }
}
