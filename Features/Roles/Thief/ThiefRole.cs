using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Networking;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Medic;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Thief;

/// <summary>
/// Voleur : neutre sans victoire propre. Son bouton tue un tueur (imposteur, ou Shérif selon le
/// réglage) pour lui prendre son rôle et son camp ; s'il vise quelqu'un d'autre, c'est lui qui
/// meurt. Voir <see cref="ThiefStealButton"/>, <see cref="ThiefState"/> et <see cref="ThiefRules"/>.
/// </summary>
/// <remarks>
/// Bâti comme le Bouffon : place d'équipier au tirage, <see cref="DidWin"/> propre. Mais ses
/// tâches sont vraies et faisables, hors du décompte de l'équipage tant qu'il est Voleur
/// (<see cref="ThiefRules.TasksAt"/>, appliqué par <see cref="ThiefState"/>).
/// </remarks>
public class ThiefRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(71, 99, 45, 255);

    public string RoleNameLocale => TextKeys.RoleThief;
    public string RoleDescriptionLocale => TextKeys.RoleThiefIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleThiefMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleThiefTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleThiefWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Thief,
        CanUseVent = OptionGroupSingleton<ThiefOptions>.Instance.CanUseVents,
        // Tant qu'il est Voleur (ThiefRules.TasksAt) ; un vol du Shérif le remplace par le rôle volé.
        TasksCountForProgress = false,
    };

    /// <summary>Tant qu'il est Voleur, il ne gagne avec personne.</summary>
    public override bool DidWin(GameOverReason gameOverReason) => ThiefRules.WinsAsThief();

    /// <summary>Vrai si ce joueur est le Voleur (vivant, et qui n'a encore rien volé).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<ThiefRole>();
}

/// <summary>Réglages du Voleur, avec les bornes et valeurs par défaut de Better Other Roles.</summary>
public class ThiefOptions : AbstractOptionGroup<ThiefRole>
{
    public override string GroupName => TextKeys.RoleThief;

    [ModdedNumberOption(TextKeys.ThiefCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedToggleOption(TextKeys.ThiefCanStealSheriff)]
    public bool CanStealSheriff { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedToggleOption(TextKeys.ThiefImpostorVision)]
    public bool ImpostorVision { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedToggleOption(TextKeys.ThiefCanUseVents)]
    public bool CanUseVents { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}

/// <summary>
/// Bouton « Voler » du Voleur, à la place du bouton de meurtre : vise le joueur vivant le plus
/// proche, à la distance de meurtre. Le résultat suit <see cref="ThiefRules.Resolve"/>.
/// </summary>
public sealed class ThiefStealButton : CustomActionButton<PlayerControl>
{
    public override string Name => TextKeys.ThiefSteal;
    public override float Cooldown => OptionGroupSingleton<ThiefOptions>.Instance.Cooldown;
    public override LoadableAsset<Sprite> Sprite => Visuals.ThiefSteal;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Même touche que le bouton de meurtre du jeu, que le Voleur n'a pas.
    public override BaseKeybind? Keybind => KillButtonSlot.Keybind ?? base.Keybind;

    // Le bouton qui ne sert plus (mort, rôle changé) lâche sa cible et efface son contour.
    public override bool Enabled(RoleBehaviour? role) => TargetOutline.EnabledOrRelease(this, role is ThiefRole);

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        KillButtonSlot.Take(Button, "Voler");
    }

    // Imposteurs compris : ce sont eux qu'il cherche.
    // Le joueur sous le bouclier de début de partie n'est pas une cible : ni vol, ni délai consommé.
    public override PlayerControl? GetTarget() =>
        PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, false, false,
            player => !player.inVent && !Misc.FirstShieldState.Protects(player.PlayerId));

    public override bool IsTargetValid(PlayerControl? target) =>
        target != null && target.Data != null && !target.Data.IsDead && !target.inVent
        && !Misc.FirstShieldState.Protects(target.PlayerId);

    // Couleur du contour, préparée une fois (voir TargetOutline).
    private Il2CppSystem.Nullable<Color>? _outline;

    public override void SetOutline(bool active) => TargetOutline.Set(Target, active, ThiefRole.Color, ref _outline);

    protected override void OnClick()
    {
        var thief = PlayerControl.LocalPlayer;
        var target = Target;
        if (thief == null || target == null || target.Data == null) return;

        var role = target.Data.Role;
        var isImpostor = role != null && role.IsImpostor;
        var isSheriff = target.Data.RoleType == RoleId.GetType<SheriffRole>();
        var canStealSheriff = OptionGroupSingleton<ThiefOptions>.Instance.CanStealSheriff;
        var shielded = MedicShield.Protected == target.PlayerId;
        var outcome = ThiefRules.Resolve(isImpostor, isSheriff, canStealSheriff, shielded);

        ProjetMogusPlugin.Logger.LogInfo(
            $"Voleur : clic sur {target.Data.PlayerName} (rôle {RoleMemory.RoleNameOf(target.PlayerId)}, imposteur : {isImpostor}, Shérif : {isSheriff}, " +
            $"Shérif volable : {canStealSheriff}, bouclier : {shielded}) : {ThiefRules.Explain(outcome)}.");

        // Contour retiré ici : après un vol, ce bouton ne sert plus et ne l'effacerait pas.
        SetOutline(false);
        switch (outcome)
        {
            case ThiefOutcome.Steals:
                // Le rôle passe d'abord, chez tous ; la cible meurt ensuite.
                thief.RpcThiefSteal(target.PlayerId);
                thief.RpcCustomMurder(target, resetKillTimer: false);
                break;
            case ThiefOutcome.ShieldStops:
                // Le meurtre part quand même : le bouclier l'arrête et montre son éclair.
                thief.RpcCustomMurder(target, resetKillTimer: false);
                break;
            default:
                thief.RpcCustomMurder(thief, resetKillTimer: false, teleportMurderer: false);
                break;
        }
    }
}
