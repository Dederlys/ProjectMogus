using System;
using MiraAPI.Patches.Options;
using ProjetMogus.Localization;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Profiles;

/// <summary>
/// Complète l'onglet Presets de MiraAPI sur la page du mod : indique le profil actif,
/// le met en évidence dans la liste et ajoute un bouton qui y enregistre les réglages en cours.
/// </summary>
public static class ProfileTabUi
{
    // Bouton « Save » créé par MiraAPI dans l'onglet : on le copie pour garder le même style.
    private const string MiraSaveButtonName = "SaveButton";
    private const string SaveActiveButtonName = "ProjetMogusSaveActive";
    private const string WarningColor = "#FFC400";

    private static readonly Vector3 SaveActiveOffset = new(0f, -1.25f, 0f);

    private static GamePresetsTab? _tab;
    private static PassiveButton? _saveActiveButton;
    private static bool _templateMissingLogged;

    /// <summary>Vrai si le menu d'options affiche la page de notre mod (et non une autre).</summary>
    public static bool IsOurPage()
    {
        var state = MenuState.Instance;
        if (state == null || state.CurrentModIdx == 0) return false;

        var mod = state.CurrentMod;
        return mod != null && mod.PluginId == ProjetMogusPlugin.Id;
    }

    /// <summary>Met l'onglet à jour s'il est affiché (après un chargement ou un enregistrement).</summary>
    public static void RefreshIfOpen()
    {
        if (_tab != null && _tab.gameObject.activeInHierarchy) Refresh(_tab);
    }

    public static void Refresh(GamePresetsTab tab)
    {
        _tab = tab;

        // L'onglet est partagé entre la page du jeu et celles des mods.
        var plugin = ActiveProfile.Plugin;
        var ours = IsOurPage() && plugin != null;
        var button = EnsureSaveActiveButton(tab, ours);
        if (!ours)
        {
            if (button != null) button.gameObject.SetActive(false);
            return;
        }

        var active = ActiveProfile.Find();
        foreach (var preset in plugin!.Presets)
        {
            var presetObject = preset.PresetButton;
            if (presetObject == null) continue;

            var presetButton = presetObject.GetComponent<PassiveButton>();
            if (presetButton != null) presetButton.SelectButton(ReferenceEquals(preset, active));
        }

        var canSave = active != null && !ActiveProfile.IsReadOnly(active);
        tab.PresetDescriptionText.text = Describe(active, canSave);

        if (button == null) return;
        button.gameObject.SetActive(canSave);
        if (canSave) button.buttonText.text = $"{Texts.Get(TextKeys.ProfilesSaveInto)}\n{active!.Name}";
    }

    /// <summary>Texte d'état sous la liste des profils, dans la langue du jeu.</summary>
    private static string Describe(MiraAPI.Presets.OptionPreset? active, bool canSave)
    {
        // Le bouton de MiraAPI est cité sous le libellé qu'il porte à l'écran.
        var save = ("%save%", Texts.Get(TextKeys.MiraSaveButton));

        if (active == null)
        {
            return $"{Texts.Get(TextKeys.ProfilesNone)}\n{Texts.Format(TextKeys.ProfilesNoneHint, save)}";
        }

        var title = Texts.Format(TextKeys.ProfilesActive, ("%name%", active.Name));
        if (!canSave)
        {
            return $"{title}\n{Texts.Format(TextKeys.ProfilesReadOnly, save)}";
        }

        return ActiveProfile.HasUnsavedChanges(active)
            ? $"{title}\n<color={WarningColor}>{Texts.Get(TextKeys.ProfilesUnsaved)}</color>"
            : $"{title}\n{Texts.Get(TextKeys.ProfilesUpToDate)}";
    }

    private static PassiveButton? EnsureSaveActiveButton(GamePresetsTab tab, bool onOurPage)
    {
        // Le menu est détruit à chaque fermeture : la référence gardée devient alors nulle.
        if (_saveActiveButton != null) return _saveActiveButton;

        var template = tab.transform.Find(MiraSaveButtonName);
        if (template == null)
        {
            // Appui sur l'intérieur de MiraAPI (docs/dependances-miraapi.md, n° 6) : dit une fois,
            // et seulement sur la page du mod, là où le bouton doit s'afficher. Quand le menu se
            // construit, l'onglet s'allume une première fois sur la page du jeu avant que MiraAPI
            // y ait créé son bouton (il attend que le menu existe ; cause déduite de ses sources,
            // l'ordre est lu au journal) : ce n'est pas un défaut. Dit
            // à ce moment-là, le message sortait à chaque lancement (soirée du 26 décembre 2026)
            // alors que le bouton était créé à l'ouverture suivante.
            if (onOurPage && !_templateMissingLogged)
            {
                _templateMissingLogged = true;
                ProjetMogusPlugin.Logger.LogError(
                    $"Profils : bouton « {MiraSaveButtonName} » de MiraAPI introuvable dans l'onglet des profils ; pas de bouton « Enregistrer dans le profil actif ».");
            }

            return null;
        }

        var clone = Object.Instantiate(template.gameObject, tab.transform);
        clone.name = SaveActiveButtonName;
        clone.transform.localPosition = template.localPosition + SaveActiveOffset;

        var button = clone.GetComponent<PassiveButton>();
        button.OnClick = new Button.ButtonClickedEvent();
        button.OnClick.AddListener((Action)OnSaveActiveClicked);
        _saveActiveButton = button;
        return button;
    }

    private static void OnSaveActiveClicked()
    {
        try
        {
            var active = ActiveProfile.Find();
            if (active == null || ActiveProfile.IsReadOnly(active)) return;

            ActiveProfile.Save(active);
            RefreshIfOpen();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Impossible d'enregistrer le profil actif : {exception}");
        }
    }
}
