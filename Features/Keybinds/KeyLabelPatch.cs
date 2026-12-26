using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using Rewired;
using TMPro;
using UnityEngine;

namespace ProjetMogus.Features.Keybinds;

/// <summary>
/// MiraAPI écrit sur chaque bouton le nom que le jeu donne à la touche (« Q » pour Tuer), qui
/// est une position sur un clavier américain. Après lui, à chaque image, on remplace ce nom par
/// le caractère de la disposition en cours (« A » sur un clavier français).
/// </summary>
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class KeyLabelPatch
{
    /// <summary>Nom de l'objet que MiraAPI ajoute sur un bouton pour la pastille de touche.</summary>
    private const string IconName = "KeybindIcon";

    // Numéros d'action du jeu (Rewired) que MiraAPI 0.6.1 associe aux boutons du jeu de base.
    private const int SabotageAction = 4;
    private const int UseAction = 6;
    private const int ReportAction = 7;
    private const int KillAction = 8;
    private const int AbilityAction = 49;
    private const int VentAction = 50;

    private const float SearchEvery = 1f;
    private static float _nextSearch;
    private static bool _missingLogged;

    private static readonly List<(TextMeshPro Text, int ActionId)> VanillaIcons = new();
    private static readonly Dictionary<CustomActionButton, TextMeshPro> CustomIcons = new();
    private static readonly HashSet<string> Logged = new();
    // Texte de chaque touche dans la disposition en cours ; nul si celui de MiraAPI convient.
    private static readonly Dictionary<KeyboardKeyCode, string?> Labels = new();
    private static int _layoutVersion = -1;
    private static HudManager? _hud;
    private static bool _failed;

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(HudManager __instance)
    {
        if (!KeyboardLayout.IsSupported) return;
        if (ActiveInputManager.currentControlType != ActiveInputManager.InputType.Keyboard) return;

        // Une erreur vaut pour cette interface seulement : le jeu en crée une autre à chaque salon.
        if (_failed && _hud == __instance) return;

        try
        {
            RelabelAll(__instance);
        }
        catch (Exception exception)
        {
            _failed = true;
            _hud = __instance;
            ProjetMogusPlugin.Logger.LogError($"Pastilles de touches : noms du jeu gardés après une erreur : {exception}");
        }
    }

    private static void RelabelAll(HudManager hud)
    {
        // Rien trouvé : nouvelle recherche une fois par seconde, pas à chaque image.
        if (_hud != hud || (VanillaIcons.Count == 0 && Time.unscaledTime >= _nextSearch)) FindIcons(hud);

        var version = KeyboardLayout.Version;
        if (version != _layoutVersion)
        {
            _layoutVersion = version;
            Labels.Clear();
        }

        foreach (var (text, actionId) in VanillaIcons)
        {
            if (text != null) Relabel(text, KeybindUtils.GetKeycodeByActionId(actionId));
        }

        foreach (var button in CustomButtonManager.Buttons)
        {
            var keybind = button.Keybind;
            if (keybind == null) continue;

            if (!CustomIcons.TryGetValue(button, out var text) || text == null)
            {
                var icon = button.KeybindIcon;
                if (icon == null) continue;
                text = icon.GetComponentInChildren<TextMeshPro>(true);
                CustomIcons[button] = text;
            }

            if (text != null) Relabel(text, keybind.CurrentKey);
        }
    }

    /// <summary>Pastilles des boutons du jeu de base, avec l'action que MiraAPI 0.6.1 leur associe.</summary>
    private static void FindIcons(HudManager hud)
    {
        _hud = hud;
        _failed = false;
        VanillaIcons.Clear();
        CustomIcons.Clear();

        Add(hud.KillButton, KillAction);
        Add(hud.UseButton, UseAction);
        Add(hud.ReportButton, ReportAction);
        Add(hud.ImpostorVentButton, VentAction);
        Add(hud.SabotageButton, SabotageAction);
        Add(hud.AbilityButton, AbilityAction);

        _nextSearch = Time.unscaledTime + SearchEvery;
        if (VanillaIcons.Count > 0 || _missingLogged) return;

        // Appui sur l'intérieur de MiraAPI (docs/dependances-miraapi.md, n° 5) : dit une fois.
        _missingLogged = true;
        ProjetMogusPlugin.Logger.LogWarning(
            $"Pastilles de touches : aucune pastille « {IconName} » de MiraAPI trouvée sur les boutons du jeu ; nouvelle recherche chaque seconde. " +
            "Si les touches du jeu de base restent en disposition américaine, MiraAPI a changé ce nom.");
    }

    private static void Add(Component? button, int actionId)
    {
        if (button == null) return;

        var icon = button.transform.Find(IconName);
        if (icon == null) return;

        var text = icon.GetComponentInChildren<TextMeshPro>(true);
        if (text != null) VanillaIcons.Add((text, actionId));
    }

    private static void Relabel(TextMeshPro text, KeyboardKeyCode key)
    {
        if (key == KeyboardKeyCode.None) return;

        if (!Labels.TryGetValue(key, out var label))
        {
            label = Translate(key);
            Labels[key] = label;
        }

        // MiraAPI vient de réécrire le nom du jeu : inutile de relire le texte avant de le remplacer.
        if (label != null) text.text = label;
    }

    /// <summary>Texte à mettre à la place du nom du jeu, ou nul si ce nom convient déjà.</summary>
    private static string? Translate(KeyboardKeyCode key)
    {
        var name = key.ToString();
        var label = KeyLabels.Resolve((int)key, name, KeyboardLayout.CharForScanCode);
        if (label == name) return null;

        // Une ligne de journal par touche réellement renommée, même si la disposition change et revient.
        if (Logged.Add($"{name}>{label}"))
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Pastille de touche : le jeu dit « {name} » (position sur un clavier américain), affiché « {label} » d'après la disposition du clavier.");
        }

        return label;
    }
}
