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

    private static readonly List<(TextMeshPro Text, int ActionId)> VanillaIcons = new();
    private static readonly Dictionary<CustomActionButton, TextMeshPro> CustomIcons = new();
    private static readonly HashSet<string> Logged = new();
    private static HudManager? _hud;

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(HudManager __instance)
    {
        if (!KeyboardLayout.IsSupported) return;
        if (ActiveInputManager.currentControlType != ActiveInputManager.InputType.Keyboard) return;

        if (_hud != __instance || VanillaIcons.Count == 0) FindIcons(__instance);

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
        VanillaIcons.Clear();
        CustomIcons.Clear();

        Add(hud.KillButton, 8);
        Add(hud.UseButton, 6);
        Add(hud.ReportButton, 7);
        Add(hud.ImpostorVentButton, 50);
        Add(hud.SabotageButton, 4);
        Add(hud.AbilityButton, 49);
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

        var name = key.ToString();
        var label = KeyLabels.Resolve((int)key, name, KeyboardLayout.CharForScanCode);
        if (text.text != label) text.text = label;

        // Une ligne de journal par touche réellement renommée, pas une par image.
        if (label != name && Logged.Add($"{name}>{label}"))
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Pastille de touche : le jeu dit « {name} » (position sur un clavier américain), affiché « {label} » d'après la disposition du clavier.");
        }
    }
}
