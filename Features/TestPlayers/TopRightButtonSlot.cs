using System;
using MiraAPI.Hud;
using UnityEngine;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Place un bouton de développement en haut à droite, au bout de la rangée des boutons
/// paramètres, carte et guide (demande de l'utilisateur, 7 décembre 2026 : ce sont des réglages
/// de partie, pas des actions de rôle). MiraAPI ne sait créer ses boutons qu'en bas de l'écran et
/// ne construit cette rangée qu'après eux : le bouton y est donc déplacé ensuite.
/// </summary>
/// <remarks>
/// À appeler à chaque FixedUpdate du bouton : MiraAPI redonne sa propre échelle à toute la rangée
/// et y remet son bouton de guide quand ses réglages d'affichage changent. Sans changement, rien
/// n'est refait. En cas d'échec, le bouton reste où MiraAPI l'a créé (en bas à gauche).
/// </remarks>
public sealed class TopRightButtonSlot
{
    /// <summary>MiraAPI passe à la ligne après 6 boutons ; il en faut 7 quand le chat est visible.</summary>
    private const int MinColumns = 8;

    private readonly string _label;
    private float _scale;
    private bool _failed;

    /// <param name="label">Nom du bouton, pour le journal.</param>
    public TopRightButtonSlot(string label) => _label = label;

    public void Keep(ActionButton? button)
    {
        if (_failed || button == null) return;

        try
        {
            var row = MiraHudHelper.UiTopRight;
            var grid = MiraHudHelper.UiGrid;
            if (row == null || grid == null) return;

            var moved = Move(button.transform, row.transform, grid);
            if (!moved && Mathf.Approximately(button.transform.localScale.x, _scale)) return;

            Resize(button, row.transform, grid);
            grid.ArrangeChilds();
        }
        catch (Exception exception)
        {
            // Une seule fois : ce code passe 50 fois par seconde.
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Bouton « {_label} » : impossible de le placer en haut à droite : {exception}");
        }
    }

    private bool Move(Transform button, Transform row, GridArrange grid)
    {
        var guide = MiraHudHelper.VanillaMatchInfoButton;
        var guideIndex = guide != null && guide.transform.parent == row ? guide.transform.GetSiblingIndex() : -1;
        var from = button.parent;
        var inRow = from == row;
        if (!TopRightButtonRules.MustMove(inRow, button.GetSiblingIndex(), guideIndex)) return false;

        if (!inRow)
        {
            button.SetParent(row, false);

            // L'ancienne grille oublie le bouton, sinon elle pourrait encore le déplacer.
            var oldGrid = from != null ? from.GetComponent<GridArrange>() : null;
            if (oldGrid != null && from!.childCount > 0) oldGrid.ArrangeChilds();
        }

        button.SetAsLastSibling();
        if (grid.MaxColumns < MinColumns) grid.MaxColumns = MinColumns;

        ProjetMogusPlugin.Logger.LogInfo(
            $"Bouton « {_label} » : placé en haut à droite, dans la rangée « {row.name} » au rang {button.GetSiblingIndex()} " +
            $"({(inRow ? "remis après le bouton de guide" : $"venait de « {(from != null ? from.name : "aucun parent")} »")}).");
        return true;
    }

    private void Resize(ActionButton button, Transform row, GridArrange grid)
    {
        var transform = button.transform;
        transform.localScale = Vector3.one;

        var mapWidth = MapWidth(row);
        var iconWidth = WidthIn(row, button.graphic);
        var scale = TopRightButtonRules.Scale(mapWidth, iconWidth, grid.CellSize.x);
        if (scale <= 0f) scale = 1f;

        transform.localScale = new Vector3(scale, scale, 1f);
        _scale = transform.localScale.x;

        ProjetMogusPlugin.Logger.LogInfo(
            $"Bouton « {_label} » : échelle {scale:0.00} (bouton de la carte {mapWidth:0.00}, icône {iconWidth:0.00}, case {grid.CellSize.x:0.00}).");
    }

    /// <summary>Largeur du bouton de la carte dans la rangée, ou 0 si son image est introuvable.</summary>
    private static float MapWidth(Transform row)
    {
        var map = HudManager.InstanceExists ? HudManager.Instance.MapButton : null;
        var image = map != null ? map.transform.Find("Inactive") : null;
        return image != null ? WidthIn(row, image.GetComponent<SpriteRenderer>()) : 0f;
    }

    // Taille de l'image et non du rendu (Renderer.bounds), qui n'est pas à jour sur un objet caché.
    private static float WidthIn(Transform row, SpriteRenderer? renderer)
    {
        if (renderer == null || renderer.sprite == null) return 0f;

        var rowScale = row.lossyScale.x;
        return rowScale > 0f ? renderer.sprite.bounds.size.x * renderer.transform.lossyScale.x / rowScale : 0f;
    }
}
