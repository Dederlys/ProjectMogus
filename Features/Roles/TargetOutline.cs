using System;
using MiraAPI.Hud;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Contour de la cible d'un bouton de rôle, dans la couleur du rôle. MiraAPI redemande ce contour
/// à chaque passage tant qu'une cible est visée : la couleur, que le jeu veut dans un objet à lui,
/// est préparée une fois par bouton et gardée, au lieu d'un objet créé à chaque passage.
/// Le contour ne survit pas au bouton : il n'est pas dessiné pour un joueur mort, et il est effacé
/// quand le bouton ne sert plus (voir <see cref="TargetOutlineRules"/>).
/// </summary>
public static class TargetOutline
{
    private static bool _releaseFailed;

    /// <summary>
    /// Pose ou retire le contour de cette cible. <paramref name="kept"/> est le champ du bouton
    /// qui garde la couleur préparée ; il est rempli au premier appel.
    /// </summary>
    public static void Set(PlayerControl? target, bool active, Color color, ref Il2CppSystem.Nullable<Color>? kept)
    {
        if (target == null) return;

        // Le joueur local n'est lu que si un contour est demandé.
        var show = active && TargetOutlineRules.Shows(active, LocalAlive());
        target.cosmetics.SetOutline(show, kept ??= new Il2CppSystem.Nullable<Color>(color));
    }

    /// <summary>
    /// À rendre par <c>Enabled</c> de chaque bouton à cible, avec sa propre réponse : la rend telle
    /// quelle. MiraAPI pose cette question à chaque passage, pour tous les boutons, avec le rôle
    /// du joueur local, et ne met plus à jour un bouton qui répond non : c'est donc ici que le
    /// bouton qui ne sert plus (mort devenu fantôme, rôle volé ou changé) lâche sa cible et
    /// efface son contour, qui resterait sinon jusqu'à la fin de la partie.
    /// </summary>
    public static bool EnabledOrRelease(CustomActionButton<PlayerControl> button, bool enabled)
    {
        // « is not null » : une cible partie (nulle pour Unity) est lâchée elle aussi.
        if (!TargetOutlineRules.ReleasesTarget(enabled, button.Target is not null)) return enabled;

        var target = button.Target;
        try
        {
            // Fonction de MiraAPI : efface le contour (SetOutline du bouton), puis oublie la cible.
            button.ResetTarget();
            if (target != null && target.Data != null)
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Contour de cible : celui de {button.GetType().Name} sur {target.Data.PlayerName} est effacé, " +
                    "ce bouton ne sert plus au joueur local (mort ou changement de rôle).");
            }
        }
        catch (Exception exception)
        {
            // La cible est oubliée quoi qu'il arrive : la question revient à chaque passage.
            button.Target = null!;
            if (!_releaseFailed)
            {
                _releaseFailed = true;
                ProjetMogusPlugin.Logger.LogError($"Contour de cible : celui de {button.GetType().Name} n'a pas pu être effacé : {exception}");
            }
        }

        return enabled;
    }

    private static bool LocalAlive()
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && local.Data != null && !local.Data.IsDead;
    }
}
