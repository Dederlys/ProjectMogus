using System;
using MiraAPI.Keybinds;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Place un bouton de rôle à l'endroit du bouton de meurtre du jeu. Les boutons du bas à droite
/// sont rangés par une grille, dans l'ordre où ils sont inscrits et en sautant ceux qui sont
/// cachés : inscrire le bouton juste avant celui de meurtre lui donne donc sa place, tant que
/// le joueur n'a pas lui-même de bouton de meurtre (rôles d'équipier ou neutres sans meurtre).
/// À appeler pendant la création du bouton (CreateButton), avant que MiraAPI range la grille.
/// </summary>
public static class KillButtonSlot
{
    private static bool _keybindFailureLogged;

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

            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouton « {label} » : placé à l'endroit du bouton de meurtre, dans la grille « {grid.name} » " +
                $"(rang {before} -> {button.transform.GetSiblingIndex()}, bouton de meurtre au rang {kill.transform.GetSiblingIndex()}).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouton « {label} » : impossible de le placer à l'endroit du bouton de meurtre : {exception}");
        }
    }
}
