using MiraAPI.Hud;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.TestPlayers;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Bouton « − » des fantômes équipiers et neutres : éloigne la vue d'un niveau, jusqu'à la carte
/// entière (voir <see cref="GhostZoomRules"/>). En haut à droite, avec les outils de vue (carte,
/// paramètres), utilisable au tactile sur Android.
/// </summary>
/// <remarks>MiraAPI enregistre seul les classes qui dérivent de CustomActionButton.</remarks>
public sealed class GhostZoomOutButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Dezoom.png", typeof(GhostZoomOutButton).Assembly);

    private readonly TopRightButtonSlot _slot = new("Dézoom");

    public override string Name => TextKeys.GhostZoomOut;

    // Pas de vrai délai (un délai nul ferait calculer 0/0 au jeu pour la jauge).
    public override float InitialCooldown => 0f;
    public override float Cooldown => 0.3f;

    public override LoadableAsset<Sprite> Sprite => Icon;

    // Créé en bas à gauche par MiraAPI, puis déplacé en haut à droite (voir TopRightButtonSlot).
    public override ButtonLocation Location => ButtonLocation.BottomLeft;

    public override bool Enabled(RoleBehaviour? role) => GhostZoomState.ShowsOut();

    public override bool CanUse() => GhostZoomState.ShowsOut();

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        _slot.Keep(Button);
    }

    protected override void OnClick() => GhostZoomState.Step(outward: true);
}

/// <summary>
/// Bouton « + » des fantômes : rapproche la vue d'un niveau, jusqu'à la vue du jeu. Affiché
/// seulement quand la vue est éloignée.
/// </summary>
public sealed class GhostZoomInButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Zoom.png", typeof(GhostZoomInButton).Assembly);

    private readonly TopRightButtonSlot _slot = new("Zoom");

    public override string Name => TextKeys.GhostZoomIn;

    public override float InitialCooldown => 0f;
    public override float Cooldown => 0.3f;

    public override LoadableAsset<Sprite> Sprite => Icon;

    public override ButtonLocation Location => ButtonLocation.BottomLeft;

    public override bool Enabled(RoleBehaviour? role) => GhostZoomState.ShowsIn();

    public override bool CanUse() => GhostZoomState.ShowsIn();

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        _slot.Keep(Button);
    }

    protected override void OnClick() => GhostZoomState.Step(outward: false);
}
