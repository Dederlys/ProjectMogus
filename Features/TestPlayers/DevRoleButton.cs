using System;
using MiraAPI.Hud;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Bouton « Rôle » affiché à l'hôte pendant une partie de test, à côté du bouton « Fin » : ouvre
/// la fenêtre qui change son rôle ou ses modificateurs en pleine partie (voir
/// <see cref="DevRoleChanger"/>). Vivant ou mort, sans délai d'utilisation.
/// </summary>
/// <remarks>MiraAPI enregistre seul les classes qui dérivent de CustomActionButton.</remarks>
public sealed class DevRoleButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.ChangerRole.png", typeof(DevRoleButton).Assembly);

    private readonly TopRightButtonSlot _slot = new("Rôle");

    public override string Name => TextKeys.DevRoleButton;

    // Pas de vrai délai : une demi-seconde après un clic, le temps que la fenêtre s'ouvre (un
    // délai nul ferait calculer 0/0 au jeu pour la jauge, comme pour le bouton « Fin »).
    public override float InitialCooldown => 0f;
    public override float Cooldown => 0.5f;

    public override LoadableAsset<Sprite> Sprite => Icon;

    // Créé en bas à gauche par MiraAPI, puis déplacé en haut à droite (voir TopRightButtonSlot).
    public override ButtonLocation Location => ButtonLocation.BottomLeft;

    /// <summary>Mêmes conditions que le bouton « Fin » ; on regarde les joueurs réellement présents.</summary>
    public override bool Enabled(RoleBehaviour? role) => DevRoleChanger.ButtonShown();

    // Utilisable même mort (pour les modificateurs), dans un conduit ou pendant une tâche.
    public override bool CanUse() => true;

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        _slot.Keep(Button);
    }

    protected override void OnClick()
    {
        try
        {
            DevRoleChanger.OpenFromButton();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Outil « Rôle » : clic non traité : {exception}");
        }
    }
}
