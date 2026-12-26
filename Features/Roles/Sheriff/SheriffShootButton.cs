using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Networking;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Sheriff;

/// <summary>
/// Bouton « Tirer » du Shérif. La cible est le joueur vivant le plus proche, à la distance de
/// meurtre réglée dans le lobby, avec une ligne de vue dégagée et hors d'un évent. Le résultat
/// du tir suit <see cref="SheriffShot"/> ; la mort passe par le meurtre de MiraAPI, vu de tous.
/// </summary>
/// <remarks>MiraAPI enregistre seul les classes qui dérivent de CustomActionButton.</remarks>
public sealed class SheriffShootButton : CustomActionButton<PlayerControl>
{
    public override string Name => TextKeys.SheriffShoot;
    public override float Cooldown => OptionGroupSingleton<SheriffOptions>.Instance.Cooldown;
    public override LoadableAsset<Sprite> Sprite => Visuals.SheriffShoot;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // Dans la grille en bas à droite, celle des boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Même touche que le bouton de meurtre du jeu (réglée dans les touches du jeu), puisque
    // le Shérif n'a pas ce bouton. MiraAPI tient ce raccourci prêt dès le démarrage.
    public override BaseKeybind? Keybind => KillButtonSlot.Keybind ?? base.Keybind;

    // Le bouton qui ne sert plus (mort, rôle changé) lâche sa cible et efface son contour.
    public override bool Enabled(RoleBehaviour? role) => TargetOutline.EnabledOrRelease(this, role is SheriffRole);

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        KillButtonSlot.Take(Button, "Tirer");
    }

    // Le joueur sous le bouclier de début de partie n'est pas une cible : ni tir, ni délai consommé.
    public override PlayerControl? GetTarget() =>
        PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, false, false,
            player => !player.inVent && !Misc.FirstShieldState.Protects(player.PlayerId));

    public override bool IsTargetValid(PlayerControl? target) =>
        target != null && target.Data != null && !target.Data.IsDead && !target.inVent
        && !Misc.FirstShieldState.Protects(target.PlayerId);

    // Couleur du contour, préparée une fois (voir TargetOutline).
    private Il2CppSystem.Nullable<Color>? _outline;

    public override void SetOutline(bool active) => TargetOutline.Set(Target, active, SheriffRole.Color, ref _outline);

    protected override void OnClick()
    {
        var sheriff = PlayerControl.LocalPlayer;
        var target = Target;
        if (sheriff == null || target == null || target.Data == null) return;

        var canKillNeutrals = OptionGroupSingleton<SheriffOptions>.Instance.CanKillNeutrals;
        var team = TeamOf(target);
        var result = SheriffShot.Resolve(team, canKillNeutrals);

        ProjetMogusPlugin.Logger.LogInfo(
            $"Shérif : tir sur {target.Data.PlayerName} (rôle {RoleJournal.NameOf(target.Data.RoleType)}, camp {Describe(team)}) : " +
            $"{SheriffShot.Explain(team, canKillNeutrals)}.");

        // Le délai de meurtre du jeu ne concerne pas le Shérif : c'est le bouton qui porte son délai.
        if (result == SheriffShotResult.TargetDies)
        {
            sheriff.RpcCustomMurder(target, resetKillTimer: false);
        }
        else
        {
            sheriff.RpcCustomMurder(sheriff, resetKillTimer: false, teleportMurderer: false);
        }
    }

    private static ShotTargetTeam TeamOf(PlayerControl target)
    {
        var role = target.Data.Role;
        if (role != null && role.IsImpostor) return ShotTargetTeam.Impostor;

        var neutral = CustomRoleManager.GetCustomRoleBehaviour(target.Data.RoleType, out var custom)
            && custom != null
            && custom.Team == ModdedRoleTeams.Custom;
        return neutral ? ShotTargetTeam.Neutral : ShotTargetTeam.Crewmate;
    }

    private static string Describe(ShotTargetTeam team) => team switch
    {
        ShotTargetTeam.Impostor => "imposteur",
        ShotTargetTeam.Neutral => "neutre",
        _ => "équipier",
    };
}
