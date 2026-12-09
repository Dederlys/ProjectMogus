using System;
using System.Reflection;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Patches.Options;
using UnityEngine;

namespace ProjetMogus.Features.ModifierMenu;

/// <summary>
/// Colonne de gauche du menu des réglages : met « Rôles » et « Modificateurs » côte à côte quand
/// la quatrième rangée de grands boutons déborderait du cadre (signalé par l'utilisateur le
/// 9 décembre 2026, qui proposait deux boutons par rangée). La décision suit
/// <see cref="ModifierTabRules.SharesRow"/>.
/// </summary>
/// <remarks>
/// MiraAPI fabrique déjà ces deux petits boutons, avec leur clic et leur surbrillance, mais ne les
/// montre que pour un mod qui a une catégorie personnalisée. On les montre à sa place, juste après
/// sa mise en place (MenuState.UpdateUi : ouverture du menu et changement de mod, jamais à chaque
/// image). UpdateUi est privée et les petits boutons ne sont connus que par leur nom : si l'un
/// manque dans une autre version de MiraAPI, une ligne au journal et la colonne reste comme
/// MiraAPI l'a faite.
/// Appui sur l'intérieur de MiraAPI, permis par l'utilisateur le 9 décembre 2026 à condition
/// d'être noté : docs/dependances-miraapi.md (n° 2).
/// </remarks>
[HarmonyPatch]
public static class TabButtonsRow
{
    private const string TargetName = "UpdateUi";
    private const string LargeModifiersName = "ModifiersButton";
    private const string SmallRolesName = "SmallRolesButton";
    private const string SmallModifiersName = "SmallModifiersButton";

    // Places que MiraAPI donne à ses deux petits boutons sur une rangée.
    private const float SmallLeftX = -3.65f;
    private const float SmallRightX = -2.27f;

    private static bool _failed;

    public static bool Prepare(MethodBase? original)
    {
        if (original != null || FindTarget() != null) return true;

        ProjetMogusPlugin.Logger.LogError($"Menu des réglages : {nameof(MenuState)}.{TargetName} introuvable, les boutons de gauche restent ceux de MiraAPI.");
        return false;
    }

    public static MethodBase TargetMethod() => FindTarget()!;

    [HarmonyPostfix]
    public static void AfterUpdateUi(MenuState __instance)
    {
        if (_failed) return;

        try
        {
            var menu = GameSettingMenu.Instance;
            if (menu == null || menu.RoleSettingsButton == null || menu.GameSettingsButton == null) return;

            var largeRoles = menu.RoleSettingsButton;
            var column = largeRoles.transform.parent;
            var largeModifiers = column.Find(LargeModifiersName);
            var smallRoles = column.Find(SmallRolesName);
            var smallModifiers = column.Find(SmallModifiersName);
            if (largeModifiers == null || smallRoles == null || smallModifiers == null)
            {
                _failed = true;
                ProjetMogusPlugin.Logger.LogError(
                    "Menu des réglages : boutons de MiraAPI introuvables par leur nom " +
                    $"({LargeModifiersName} : {largeModifiers != null}, {SmallRolesName} : {smallRoles != null}, {SmallModifiersName} : {smallModifiers != null}) ; " +
                    "la colonne de gauche reste celle de MiraAPI.");
                return;
            }

            var alreadySmall = smallRoles.gameObject.activeSelf || smallModifiers.gameObject.activeSelf;
            if (!ModifierTabRules.SharesRow(menu.GameSettingsButton.gameObject.activeSelf, largeRoles.gameObject.activeSelf,
                    largeModifiers.gameObject.activeSelf, alreadySmall))
            {
                return;
            }

            // La rangée partagée est celle du grand bouton « Rôles ».
            var row = largeRoles.transform.localPosition;
            largeRoles.gameObject.SetActive(false);
            largeModifiers.gameObject.SetActive(false);
            Show(smallRoles, SmallLeftX, row, __instance.CurrentMenu == MenuCategory.Roles);
            Show(smallModifiers, SmallRightX, row, __instance.CurrentMenu == MenuCategory.Modifiers);

            ProjetMogusPlugin.Logger.LogInfo(
                "Menu des réglages : « Rôles » et « Modificateurs » mis côte à côte (petits boutons de MiraAPI) : " +
                $"quatre rangées de grands boutons débordent du cadre ; rangée à la hauteur {row.y:0.00}.");
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Menu des réglages : boutons de gauche laissés comme MiraAPI les a mis : {exception}");
        }
    }

    private static void Show(Transform button, float x, Vector3 row, bool selected)
    {
        button.localPosition = new Vector3(x, row.y, row.z);
        button.gameObject.SetActive(true);

        // MiraAPI règle la surbrillance au changement d'onglet ; ici, pour l'onglet déjà ouvert.
        var passive = button.GetComponent<PassiveButton>();
        if (passive != null) passive.SelectButton(selected);
    }

    private static MethodInfo? FindTarget() =>
        typeof(MenuState).GetMethod(TargetName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
}
