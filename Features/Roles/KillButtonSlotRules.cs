using System;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Place d'un bouton de rôle qui tient lieu de bouton de meurtre (« Tirer », « Voler »). La grille
/// du bas à droite se remplit case après case, de droite à gauche puis de bas en haut, en sautant
/// les boutons cachés. Chez un imposteur, trois boutons précèdent celui de meurtre (Utiliser,
/// Signaler, Saboter) : il tombe donc sur la première case de la deuxième rangée, au-dessus
/// d'Utiliser. Un équipier ou un neutre n'a pas le sabotage : sans case vide, son bouton
/// glissait dans la rangée du bas, à gauche de Signaler (captures du 23 décembre 2026).
/// Règles pures, couvertes par les tests.
/// </summary>
public static class KillButtonSlotRules
{
    /// <summary>
    /// Nombre de cases vides à garder juste avant le bouton pour qu'il soit sur la première case
    /// de la deuxième rangée. Aucune si la rangée du bas est déjà pleine avant lui (cas de
    /// l'imposteur), ni si la grille n'annonce pas de largeur.
    /// </summary>
    /// <param name="columns">Nombre de cases par rangée de la grille.</param>
    /// <param name="shownBefore">Boutons affichés inscrits avant lui, cases vides non comptées.</param>
    public static int EmptyCells(int columns, int shownBefore) =>
        columns <= 0 ? 0 : Math.Max(0, columns - Math.Max(0, shownBefore));

    /// <summary>
    /// Rang à donner à un objet pour qu'il se retrouve juste avant un autre de la même grille :
    /// s'il était avant, son retrait fait reculer l'autre d'un rang.
    /// </summary>
    public static int RankJustBefore(int itemRank, int anchorRank) =>
        itemRank < anchorRank ? anchorRank - 1 : anchorRank;
}
