using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Keybinds;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Place un bouton de rôle à l'endroit du bouton de meurtre du jeu. Les boutons du bas à droite
/// sont rangés par une grille, dans l'ordre où ils sont inscrits et en sautant ceux qui sont
/// cachés : inscrire le bouton juste avant celui de meurtre lui donne son rang, tant que le
/// joueur n'a pas lui-même de bouton de meurtre (rôles d'équipier ou neutres sans meurtre).
/// Le rang ne suffit pas : sans le bouton de sabotage, la rangée du bas a une case de moins et le
/// bouton y glissait. Une case vide est donc gardée avant lui tant qu'il est affiché, pour qu'il
/// reste au-dessus du bouton Utiliser, comme le bouton de meurtre d'un imposteur
/// (voir <see cref="KillButtonSlotRules"/>).
/// À appeler pendant la création du bouton (CreateButton), avant que MiraAPI range la grille.
/// </summary>
public static class KillButtonSlot
{
    private const string EmptyCellName = "ProjetMogusCaseVide";

    private static readonly List<(ActionButton Button, string Label)> Taken = new();
    private static readonly List<GameObject> EmptyCells = new();
    private static IntPtr _grid;
    private static int _kept = -1;
    private static bool _keybindFailureLogged;
    private static bool _keepFailed;

    /// <summary>
    /// Raccourci du bouton de meurtre du jeu, tel que MiraAPI l'expose ; nul s'il n'est pas
    /// disponible (le bouton garde alors le raccourci par défaut de MiraAPI).
    /// </summary>
    public static BaseKeybind? Keybind
    {
        get
        {
            try
            {
                return VanillaKeybinding<KillButton>.Instance;
            }
            catch (Exception exception)
            {
                if (!_keybindFailureLogged)
                {
                    _keybindFailureLogged = true;
                    ProjetMogusPlugin.Logger.LogWarning($"Raccourci du bouton de meurtre introuvable dans MiraAPI, raccourci par défaut conservé : {exception.Message}");
                }

                return null;
            }
        }
    }

    /// <param name="label">Nom du bouton, pour le journal.</param>
    public static void Take(ActionButton? button, string label)
    {
        try
        {
            var hud = HudManager.InstanceExists ? HudManager.Instance : null;
            var kill = hud != null ? hud.KillButton : null;
            if (button == null || kill == null)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Bouton « {label} » : bouton de meurtre du jeu introuvable, place par défaut conservée.");
                return;
            }

            var grid = kill.transform.parent;
            if (button.transform.parent != grid) button.transform.SetParent(grid);

            var before = button.transform.GetSiblingIndex();
            button.transform.SetSiblingIndex(kill.transform.GetSiblingIndex());

            // Pas de rangement ici : la grille n'est pas encore prête à la création des boutons
            // (GridArrange.ArrangeChilds plante avant son Start), et MiraAPI la range lui-même
            // juste après avoir créé tous les boutons.

            Remember(button, label, grid);

            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouton « {label} » : placé à l'endroit du bouton de meurtre, dans la grille « {grid.name} » " +
                $"(rang {before} -> {button.transform.GetSiblingIndex()}, bouton de meurtre au rang {kill.transform.GetSiblingIndex()}).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouton « {label} » : impossible de le placer à l'endroit du bouton de meurtre : {exception}");
        }
    }

    // Une nouvelle interface (nouvelle partie) a une nouvelle grille : les boutons et les cases
    // vides de l'ancienne ont été détruits avec elle.
    private static void Remember(ActionButton button, string label, Transform grid)
    {
        var arrange = grid.GetComponent<GridArrange>();
        var pointer = arrange != null ? arrange.Pointer : IntPtr.Zero;
        if (pointer != _grid)
        {
            Taken.Clear();
            EmptyCells.Clear();
            _grid = pointer;
            _kept = -1;
            _keepFailed = false;
        }

        Taken.Add((button, label));
    }

    /// <summary>
    /// Garde, juste avant le bouton affiché, les cases vides qui le mettent au-dessus du bouton
    /// Utiliser ; les retire dès qu'il est caché (mort, réunion, changement de rôle), sinon les
    /// boutons du jeu garderaient un trou. Appelé avant que la grille compte ses cases, 50 fois
    /// par seconde : rien n'est refait tant que rien ne change.
    /// </summary>
    private static void KeepAboveUse(GridArrange grid)
    {
        if (_keepFailed || _grid == IntPtr.Zero || grid.Pointer != _grid) return;

        try
        {
            var row = grid.transform;
            var label = string.Empty;
            Transform? shown = null;
            foreach (var (button, name) in Taken)
            {
                if (button == null || button.transform.parent != row || !button.gameObject.activeSelf) continue;

                shown = button.transform;
                label = name;
                break;
            }

            var columns = grid.MaxColumns;
            var shownBefore = shown != null ? ShownBefore(row, shown) : 0;
            var wanted = shown != null ? KillButtonSlotRules.EmptyCells(columns, shownBefore) : 0;

            if (!Arrange(row, shown, wanted)) return;

            grid.ArrangeChilds();
            if (wanted == _kept) return;

            _kept = wanted;
            ProjetMogusPlugin.Logger.LogInfo(shown != null
                ? $"Bouton « {label} » : {wanted} case(s) vide(s) gardée(s) avant lui dans la grille « {row.name} » " +
                  $"({shownBefore} bouton(s) affiché(s) avant lui, rangées de {columns}) : il est sur la première case de la deuxième rangée, " +
                  "au-dessus du bouton Utiliser, comme le bouton de meurtre d'un imposteur."
                : $"Grille « {row.name} » : case(s) vide(s) retirée(s), aucun bouton tenant lieu de bouton de meurtre n'est affiché.");
        }
        catch (Exception exception)
        {
            // Une seule fois : ce code passe 50 fois par seconde. Le bouton garde alors son rang.
            _keepFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Boutons tenant lieu de bouton de meurtre : impossible de garder la case vide qui les met au-dessus du bouton Utiliser : {exception}");
        }
    }

    private static int ShownBefore(Transform row, Transform button)
    {
        var count = 0;
        var rank = button.GetSiblingIndex();
        for (var index = 0; index < rank; index++)
        {
            var child = row.GetChild(index).gameObject;
            if (child.activeSelf && !IsEmptyCell(child)) count++;
        }

        return count;
    }

    // Une case vide se reconnaît à l'objet, pas à son nom : lire le nom d'un objet du jeu crée un
    // texte à chaque fois, et la question est posée pour chaque bouton, 50 fois par seconde.
    private static bool IsEmptyCell(GameObject child)
    {
        var pointer = child.Pointer;
        foreach (var cell in EmptyCells)
        {
            if (cell is not null && cell.Pointer == pointer) return true;
        }

        return false;
    }

    /// <summary>Met les cases vides dans l'état voulu ; vrai si quelque chose a changé.</summary>
    private static bool Arrange(Transform row, Transform? button, int wanted)
    {
        var changed = false;
        EmptyCells.RemoveAll(cell => cell == null);

        while (button != null && EmptyCells.Count < wanted)
        {
            var cell = new GameObject(EmptyCellName) { layer = row.gameObject.layer };
            cell.transform.SetParent(row, false);
            cell.SetActive(false);
            EmptyCells.Add(cell);
        }

        // Les cases vides tiennent les rangs juste avant le bouton, dans l'ordre de la liste.
        var misplaced = false;
        for (var index = 0; index < EmptyCells.Count; index++)
        {
            var cell = EmptyCells[index];
            var active = button != null && index < wanted;
            if (cell.activeSelf != active)
            {
                cell.SetActive(active);
                changed = true;
            }

            if (active && cell.transform.GetSiblingIndex() != button!.GetSiblingIndex() - (wanted - index)) misplaced = true;
        }

        if (!misplaced) return changed;

        // Chacune à son tour juste avant le bouton : la suivante se glisse entre la précédente et lui.
        for (var index = 0; index < wanted && index < EmptyCells.Count; index++)
        {
            var cell = EmptyCells[index].transform;
            cell.SetSiblingIndex(KillButtonSlotRules.RankJustBefore(cell.GetSiblingIndex(), button!.GetSiblingIndex()));
        }

        return true;
    }

    /// <summary>
    /// Avant que la grille du bas à droite compte ses cases : elle se range alors d'elle-même si
    /// leur nombre a changé. Passe avant le dézoom des fantômes, qui regarde ce même nombre.
    /// </summary>
    [HarmonyPatch(typeof(GridArrange), nameof(GridArrange.FixedUpdate))]
    public static class GridPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static void Before(GridArrange __instance) => KeepAboveUse(__instance);
    }
}
