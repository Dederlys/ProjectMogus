using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Roles;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Lignes des rôles du mod sur l'écran des rôles (réglages de la partie) et dans le résumé des
/// réglages du salon : fond et texte aux couleurs que donne <see cref="Visuals.RoleLineColors"/>.
/// Dans la version IA, rien n'est touché ; dans la version artistes, la ligne est assombrie et
/// le nom du rôle passe presque au blanc (demande de l'utilisateur, 22 décembre 2026 : les icônes
/// d'artistes à la couleur du rôle ne se voyaient plus sur leur ligne).
/// </summary>
/// <remarks>
/// MiraAPI colore le fond de la ligne avec <c>OptionsMenuColor</c> (publique), mais il calcule
/// lui-même la couleur du nom et de la roue dentée, en gris sur fond sombre, sans réglage pour
/// cela. Et <c>OptionsMenuColor</c> colore aussi le nom du rôle dans l'annonce d'un réglage
/// changé, qui deviendrait sombre. Les couleurs sont donc posées ici, après lui, sur les objets
/// du jeu seulement (ligne, nom, bouton) : rien de l'intérieur de MiraAPI n'est patché ni lu.
/// Les patchs sont les mêmes dans les deux versions du mod ; seul ce que répond Visuals diffère.
/// </remarks>
[HarmonyPatch]
public static class RoleLinePatches
{
    // Écart de couleur en dessous duquel une ligne est déjà à la bonne couleur.
    private const float SameColor = 0.004f;
    private const int MaxKnownLines = 256;

    // Couleurs de chaque ligne déjà vue, par numéro d'objet : nul pour une ligne qui n'est pas à nous.
    private static readonly Dictionary<int, (Color Line, Color Text)?> KnownLines = new();
    private static readonly HashSet<string> LoggedRoles = new();

    private static bool _menuFailed;
    private static bool _paneFailed;
    private static bool _gearMissingLogged;
    private static int _paneCount = -1;
    private static int _paneFirst;

    /// <summary>
    /// Écran des rôles, à chaque image tant qu'il est ouvert : MiraAPI crée les lignes en
    /// plusieurs images et les recrée à chaque ouverture ; chacune est remise à ses couleurs dès
    /// qu'elle ne les a pas. Une ligne déjà bonne ne coûte qu'une lecture de couleur.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(RolesSettingsMenu), nameof(RolesSettingsMenu.Update))]
    public static void AfterRolesMenuUpdate(RolesSettingsMenu __instance)
    {
        if (!Visuals.RestylesRoleLines || _menuFailed) return;

        try
        {
            var lines = __instance.roleChances;
            if (lines == null) return;

            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (line != null) Restyle(line);
            }
        }
        catch (Exception exception)
        {
            _menuFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Écran des rôles : lignes laissées aux couleurs de MiraAPI jusqu'au prochain lancement : {exception}");
        }
    }

    /// <summary>
    /// Résumé des réglages du salon, onglet des rôles : même correction. Les lignes y sont refaites
    /// d'un bloc à chaque affichage ; elles ne sont reprises que lorsque la liste a changé.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(LobbyViewSettingsPane), nameof(LobbyViewSettingsPane.Update))]
    public static void AfterViewPaneUpdate(LobbyViewSettingsPane __instance)
    {
        if (!Visuals.RestylesRoleLines || _paneFailed) return;

        try
        {
            var panels = __instance.settingsInfo;
            if (panels == null) return;

            var count = panels.Count;
            var first = count > 0 && panels[0] != null ? panels[0].GetInstanceID() : 0;
            if (count == _paneCount && first == _paneFirst) return;

            _paneCount = count;
            _paneFirst = first;
            RestylePane(panels);
        }
        catch (Exception exception)
        {
            _paneFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Résumé des réglages : lignes des rôles laissées aux couleurs de MiraAPI jusqu'au prochain lancement : {exception}");
        }
    }

    private static void Restyle(RoleOptionSetting line)
    {
        var id = line.GetInstanceID();
        if (!KnownLines.TryGetValue(id, out var colors))
        {
            // Les lignes sont recréées à chaque ouverture : la mémoire des anciennes est rendue.
            if (KnownLines.Count >= MaxKnownLines) KnownLines.Clear();
            colors = ColorsOf(line.role);
            KnownLines[id] = colors;
        }

        if (colors == null) return;

        var (lineColor, textColor) = colors.Value;
        var background = line.labelSprite;
        var title = line.titleText;
        var backgroundDone = background == null || Same(background.color, lineColor);
        var titleDone = title == null || Same(title.color, textColor);
        if (backgroundDone && titleDone) return;

        if (background != null) background.color = lineColor;
        if (title != null) title.color = textColor;
        RestyleGear(line, textColor);
    }

    // La roue dentée est le seul bouton de la ligne qui n'est pas l'un des quatre « plus » et « moins » du jeu.
    private static void RestyleGear(RoleOptionSetting line, Color textColor)
    {
        var found = false;
        foreach (var button in line.GetComponentsInChildren<GameOptionButton>(true))
        {
            if (button == null || IsSame(button, line.CountPlusBtn) || IsSame(button, line.CountMinusBtn)
                || IsSame(button, line.ChancePlusBtn) || IsSame(button, line.ChanceMinusBtn))
            {
                continue;
            }

            found = true;
            button.interactableColor = textColor;
            var image = button.buttonSprite != null ? button.buttonSprite : button.GetComponentInChildren<SpriteRenderer>(true);
            if (image != null) image.color = textColor;
        }

        if (found || _gearMissingLogged) return;

        // Un rôle sans réglages n'a pas de roue : ce n'est pas un défaut, mais c'est dit une fois.
        _gearMissingLogged = true;
        ProjetMogusPlugin.Logger.LogInfo("Écran des rôles : une ligne sans roue dentée (rôle sans réglages, ou bouton introuvable) ; seuls son fond et son nom sont recolorés.");
    }

    private static void RestylePane(Il2CppSystem.Collections.Generic.List<GameObject> panels)
    {
        var roles = 0;
        var done = 0;
        for (var i = 0; i < panels.Count; i++)
        {
            var item = panels[i];
            var panel = item != null ? item.GetComponent<ViewSettingsInfoPanelRoleVariant>() : null;
            if (panel == null) continue;

            roles++;
            var title = panel.titleText;
            var background = panel.labelBackground;
            if (title == null || background == null) continue;

            // Le résumé ne dit pas de quel rôle est la ligne : il est reconnu à son nom et à sa couleur.
            var role = OurRoleNamed(title.text, background.color);
            if (role == null || !Visuals.RoleLineColors(role.RoleColor, out var lineColor, out var textColor)) continue;

            background.color = lineColor;
            title.color = textColor;
            done++;
        }

        if (roles > 0)
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Résumé des réglages : {done} ligne(s) de rôle du mod sur {roles} assombrie(s), nom presque blanc" +
                (done == 0 ? " ; aucune reconnue à son nom et à sa couleur (rôles du jeu ou d'un autre mod, ou affichage changé)." : "."));
        }
    }

    // Couleurs de la ligne de ce rôle, ou nul s'il n'est pas du mod ou si la version ne change rien.
    private static (Color Line, Color Text)? ColorsOf(RoleBehaviour? role)
    {
        if (role == null || !CustomRoleManager.GetCustomRoleBehaviour(role.Role, out var custom) || custom == null || !IsOurs(custom)) return null;
        if (!Visuals.RoleLineColors(custom.RoleColor, out var line, out var text)) return null;

        if (LoggedRoles.Add(custom.RoleName))
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Écran des rôles : ligne de {custom.RoleName} en #{ColorUtility.ToHtmlStringRGB(line)} " +
                $"(couleur du rôle #{ColorUtility.ToHtmlStringRGB(custom.RoleColor)}), nom et roue dentée en #{ColorUtility.ToHtmlStringRGB(text)}.");
        }

        return (line, text);
    }

    private static ICustomRole? OurRoleNamed(string name, Color labelColor)
    {
        var manager = RoleManager.Instance;
        if (manager == null) return null;

        foreach (var role in manager.AllRoles)
        {
            if (role == null || !CustomRoleManager.GetCustomRoleBehaviour(role.Role, out var custom) || custom == null || !IsOurs(custom)) continue;
            if (custom.RoleName == name && Same(custom.RoleColor, labelColor)) return custom;
        }

        return null;
    }

    private static bool IsOurs(ICustomRole role) => role.GetType().Assembly == typeof(RoleLinePatches).Assembly;

    private static bool IsSame(GameOptionButton button, GameOptionButton? other) =>
        other != null && button.GetInstanceID() == other.GetInstanceID();

    private static bool Same(Color first, Color second) =>
        Mathf.Abs(first.r - second.r) < SameColor && Mathf.Abs(first.g - second.g) < SameColor && Mathf.Abs(first.b - second.b) < SameColor;
}
