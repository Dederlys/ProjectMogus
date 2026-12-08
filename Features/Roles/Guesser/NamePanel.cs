using System;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>
/// Une case de la fenêtre du Métamorphe du jeu, avec un nom au lieu d'un joueur : fenêtre de choix
/// du Devin et outil « Rôle ». Fond blanc pour tous (demande de l'utilisateur, 7 décembre 2026) :
/// le jeu y mettait la plaque choisie par le joueur pour lui-même, et les noms se lisaient mal.
/// </summary>
public static class NamePanel
{
    private static bool _warned;

    public static void Setup(ShapeshifterPanel panel, int index, string name, Color color, Action onClick)
    {
        // La case est préparée par le jeu comme pour un joueur (clic, place dans la grille),
        // puis son contenu est remplacé par le nom.
        Action click = () => { if (ScrollList.AcceptsClick(index)) onClick(); };
        panel.SetPlayer(index, PlayerControl.LocalPlayer.Data, (Il2CppSystem.Action)click);

        var white = SetWhitePlate(panel);
        if (panel.PlayerIcon != null) panel.PlayerIcon.gameObject.SetActive(false);
        if (panel.ColorBlindName != null) panel.ColorBlindName.text = string.Empty;
        if (panel.LevelNumberText != null)
        {
            panel.LevelNumberText.text = string.Empty;
            // La pastille ronde « Nv » autour du niveau.
            var badge = panel.LevelNumberText.transform.parent;
            if (badge != null && badge != panel.transform) badge.gameObject.SetActive(false);
        }

        if (panel.NameText == null) return;

        panel.NameText.text = name;
        if (white)
        {
            var (r, g, b) = NamePanelRules.ReadableOnWhite(color.r, color.g, color.b);
            color = new Color(r, g, b, color.a);
        }

        panel.NameText.color = color;
    }

    // La plaque neutre du jeu, toujours chargée en partie : c'est son repli quand une plaque manque.
    private static bool SetWhitePlate(ShapeshifterPanel panel)
    {
        try
        {
            var ship = ShipStatus.Instance;
            var plate = ship != null && ship.CosmeticsCache != null ? ship.CosmeticsCache.GetNameplate(NamePlateData.EmptyId) : null;
            if (panel.Background != null && plate != null && plate.Image != null)
            {
                panel.Background.sprite = plate.Image;
                return true;
            }

            Warn("plaque neutre du jeu introuvable");
        }
        catch (Exception exception)
        {
            Warn(exception.Message);
        }

        return false;
    }

    private static void Warn(string reason)
    {
        if (_warned) return;

        _warned = true;
        ProjetMogusPlugin.Logger.LogWarning($"Fenêtre de choix : fond blanc non posé, la plaque du joueur reste : {reason}");
    }
}
