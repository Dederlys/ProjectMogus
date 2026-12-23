using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>
/// Boutons « Tirer » et « Voler » : au-dessus du bouton Utiliser, comme le bouton de meurtre d'un
/// imposteur (demande de l'utilisateur, 23 décembre 2026).
/// </summary>
public static class KillButtonSlotRulesTests
{
    // Grille du bas à droite : trois cases par rangée (captures du 23 décembre 2026).
    private const int Columns = 3;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Place du bouton de meurtre : chez l'imposteur, la rangée du bas est pleine, aucune case vide", ImpostorNeedsNone));
        tests.Add(("Place du bouton de meurtre : sans sabotage, une case vide met le bouton au-dessus d'Utiliser", CrewmateNeedsOne));
        tests.Add(("Place du bouton de meurtre : le bouton tombe toujours sur la première case de la deuxième rangée", AlwaysFirstOfSecondRow));
        tests.Add(("Place du bouton de meurtre : rien à ajouter quand plus de boutons le précèdent, ni sans largeur de grille", NeverNegative));
        tests.Add(("Place du bouton de meurtre : rang d'une case vide posée juste avant le bouton", RankBeforeButton));
    }

    // Case que prend le bouton : les boutons affichés avant lui, puis les cases vides.
    private static int Cell(int shownBefore) => shownBefore + KillButtonSlotRules.EmptyCells(Columns, shownBefore);

    private static void ImpostorNeedsNone()
    {
        // Utiliser, Signaler, Saboter : le bouton de meurtre est le quatrième.
        Check.Equal(0, KillButtonSlotRules.EmptyCells(Columns, 3), "Cases vides chez un imposteur");
    }

    private static void CrewmateNeedsOne()
    {
        // Utiliser, Signaler : le Shérif n'a pas le bouton de sabotage.
        Check.Equal(1, KillButtonSlotRules.EmptyCells(Columns, 2), "Cases vides chez le Shérif");
        Check.Equal(Cell(3), Cell(2), "Même case que le bouton de meurtre d'un imposteur");
    }

    private static void AlwaysFirstOfSecondRow()
    {
        for (var shownBefore = 0; shownBefore <= Columns; shownBefore++)
        {
            Check.Equal(Columns, Cell(shownBefore), $"Case du bouton avec {shownBefore} bouton(s) avant lui");
        }
    }

    private static void NeverNegative()
    {
        Check.Equal(0, KillButtonSlotRules.EmptyCells(Columns, 4), "Quatre boutons avant lui");
        Check.Equal(0, KillButtonSlotRules.EmptyCells(0, 2), "Grille sans largeur");
        Check.Equal(Columns, KillButtonSlotRules.EmptyCells(Columns, -1), "Nombre négatif lu comme zéro");
    }

    private static void RankBeforeButton()
    {
        // Case créée au bout de la grille (rang 18), bouton au rang 5 : elle prend le rang 5, le bouton passe au 6.
        Check.Equal(5, KillButtonSlotRules.RankJustBefore(18, 5), "Case venue d'après le bouton");
        // Case restée plus haut (rang 2), bouton au rang 5 : son retrait ramène le bouton au rang 4, elle prend ce rang.
        Check.Equal(4, KillButtonSlotRules.RankJustBefore(2, 5), "Case venue d'avant le bouton");
    }
}
