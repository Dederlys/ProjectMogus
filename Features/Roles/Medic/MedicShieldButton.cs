using MiraAPI.Hud;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Medic;

/// <summary>
/// Bouton « Bouclier » du Médecin : sans délai, un seul usage par partie, sur le joueur le
/// plus proche. L'usage est consommé dès le clic, même si le bouclier n'agit qu'après la
/// réunion suivante. Le bouclier lui-même est dans <see cref="MedicShield"/>.
/// </summary>
public sealed class MedicShieldButton : CustomActionButton<PlayerControl>
{
    public override string Name => TextKeys.MedicShieldButton;
    public override float Cooldown => 0f;
    public override LoadableAsset<Sprite> Sprite => Visuals.MedicShield;

    // Un nombre d'usages positif suffit à MiraAPI pour limiter le bouton et afficher le compteur.
    public override int MaxUses => 1;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Le bouton qui ne sert plus (mort, rôle changé) lâche sa cible et efface son contour.
    public override bool Enabled(RoleBehaviour? role) => TargetOutline.EnabledOrRelease(this, role is MedicRole);

    // Premier paramètre : imposteurs compris (sinon le bouton trahirait qui est imposteur).
    public override PlayerControl? GetTarget() =>
        PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, false, false, player => !player.inVent);

    public override bool IsTargetValid(PlayerControl? target)
    {
        if (target == null || target.Data == null) return false;

        return MedicRules.CanShield(UsesLeft, !target.Data.IsDead, target.PlayerId == PlayerControl.LocalPlayer.PlayerId);
    }

    // Couleur du contour, préparée une fois (voir TargetOutline).
    private Il2CppSystem.Nullable<Color>? _outline;

    public override void SetOutline(bool active) => TargetOutline.Set(Target, active, MedicRole.ShieldColor, ref _outline);

    protected override void OnClick()
    {
        var medic = PlayerControl.LocalPlayer;
        var target = Target;
        if (medic == null || target == null || target.Data == null) return;

        medic.RpcMedicShield(target.PlayerId);
    }
}
