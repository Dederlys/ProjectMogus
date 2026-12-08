using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Tracker;

/// <summary>
/// Bouton « Traquer » : choisit le joueur le plus proche comme joueur suivi. Sans délai ;
/// inutilisable tant qu'un joueur est suivi (il le redevient après une réunion, selon le
/// réglage). La flèche est dans <see cref="TrackerState"/>.
/// </summary>
public sealed class TrackerTrackButton : CustomActionButton<PlayerControl>
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Traquer.png", typeof(TrackerTrackButton).Assembly);

    public override string Name => TextKeys.TrackerTrack;
    public override float Cooldown => 0f;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is ModTrackerRole;

    // Premier paramètre : imposteurs compris (sinon le bouton trahirait qui est imposteur).
    public override PlayerControl? GetTarget() =>
        PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, false, false, player => !player.inVent);

    public override bool IsTargetValid(PlayerControl? target)
    {
        if (target == null || target.Data == null) return false;

        return TrackerRules.CanTrack(TrackerState.Tracked.HasValue, !target.Data.IsDead, target.PlayerId == PlayerControl.LocalPlayer.PlayerId);
    }

    public override void SetOutline(bool active)
    {
        if (Target != null) Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(ModTrackerRole.Color));
    }

    protected override void OnClick()
    {
        var target = Target;
        if (target == null || target.Data == null) return;

        TrackerState.Track(target);
    }
}

/// <summary>
/// Bouton « Corps » : pendant quelques secondes, une flèche pointe vers chaque corps de la
/// carte. Présent seulement si le réglage le permet.
/// </summary>
public sealed class TrackerCorpsesButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.TraquerCorps.png", typeof(TrackerCorpsesButton).Assembly);

    private static TrackerOptions Options => OptionGroupSingleton<TrackerOptions>.Instance;

    public override string Name => TextKeys.TrackerCorpsesButton;
    public override float Cooldown => Options.CorpsesCooldown;
    public override float EffectDuration => Options.CorpsesDuration;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is ModTrackerRole && Options.Corpses;

    protected override void OnClick()
    {
        TrackerState.CorpsesShown = true;
        ProjetMogusPlugin.Logger.LogInfo($"Traqueur : flèches vers les corps pendant {Options.CorpsesDuration:0.#} s.");
    }

    public override void OnEffectEnd()
    {
        TrackerState.CorpsesShown = false;
        ProjetMogusPlugin.Logger.LogInfo("Traqueur : flèches vers les corps retirées (durée écoulée).");
    }
}
