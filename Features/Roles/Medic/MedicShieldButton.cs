using MiraAPI.Hud;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Medic;

/// <summary>
/// Bouton « Bouclier » du Médecin : sans délai, un seul usage par partie, sur le joueur le
/// plus proche. L'usage est consommé dès le clic, même si le bouclier n'agit qu'après la
/// réunion suivante. Le bouclier lui-même est dans <see cref="MedicShield"/>.
/// </summary>
public sealed class MedicShieldButton : CustomActionButton<PlayerControl>
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Bouclier.png", typeof(MedicShieldButton).Assembly);

    public override string Name => TextKeys.MedicShieldButton;
    public override float Cooldown => 0f;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // Un nombre d'usages positif suffit à MiraAPI pour limiter le bouton et afficher le compteur.
    public override int MaxUses => 1;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is MedicRole;

    // Premier paramètre : imposteurs compris (sinon le bouton trahirait qui est imposteur).
    public override PlayerControl? GetTarget() =>
        PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, false, false, player => !player.inVent);

    public override bool IsTargetValid(PlayerControl? target)
    {
        if (target == null || target.Data == null) return false;

        return MedicRules.CanShield(UsesLeft, !target.Data.IsDead, target.PlayerId == PlayerControl.LocalPlayer.PlayerId);
    }

    public override void SetOutline(bool active)
    {
        if (Target != null) Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(MedicRole.ShieldColor));
    }

    protected override void OnClick()
    {
        var medic = PlayerControl.LocalPlayer;
        var target = Target;
        if (medic == null || target == null || target.Data == null) return;

        medic.RpcMedicShield(target.PlayerId);
    }
}
