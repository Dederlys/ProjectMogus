using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Trapper;

/// <summary>
/// Trappeur : équipier qui pose des pièges à loup invisibles. Chaque piège note les joueurs qui
/// marchent dessus ; assez déclenché, il est révélé, et le Trappeur reçoit la liste à la
/// réunion suivante. Voir <see cref="TrapperPlaceButton"/>, <see cref="TrapperState"/> et
/// <see cref="TrapperRules"/>.
/// </summary>
public class TrapperRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(110, 153, 67, 255);

    public string RoleNameLocale => TextKeys.RoleTrapper;
    public string RoleDescriptionLocale => TextKeys.RoleTrapperIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleTrapperMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleTrapperTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleTrapperWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Trapper,
    };

    /// <summary>Vrai si ce joueur est le Trappeur (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<TrapperRole>();
}

/// <summary>
/// Réglages du Trappeur, avec les bornes et valeurs par défaut de Better Other Roles. La
/// retenue du joueur pris est un ajout (0 par défaut : le piège ne retient pas).
/// </summary>
public class TrapperOptions : AbstractOptionGroup<TrapperRole>
{
    public override string GroupName => TextKeys.RoleTrapper;

    [ModdedNumberOption(TextKeys.TrapperCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.TrapperMaxCharges, 1, 15, 1)]
    public float MaxCharges { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;

    [ModdedNumberOption(TextKeys.TrapperTasksPerCharge, 1, 15, 1)]
    public float TasksPerCharge { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;

    [ModdedNumberOption(TextKeys.TrapperTriggersToReveal, 2, 10, 1)]
    public float TriggersToReveal { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;

    [ModdedEnumOption<TrapInfo>(
        TextKeys.TrapperInfoType,
        new[] { TextKeys.TrapperInfoRole, TextKeys.TrapperInfoGoodEvil, TextKeys.TrapperInfoName })]
    public TrapInfo InfoType { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = TrapInfo.Role;

    [ModdedNumberOption(TextKeys.TrapperArmDelay, 1, 15, 1, MiraNumberSuffixes.Seconds)]
    public float ArmDelay { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;

    [ModdedNumberOption(TextKeys.TrapperHoldTime, 0, 15, 1, MiraNumberSuffixes.Seconds)]
    // 5 s par défaut, demandé par l'utilisateur (4 décembre 2026) ; 0 = le piège ne retient pas.
    public float HoldTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;
}

/// <summary>
/// Bouton « Piège » du Trappeur : pose un piège là où il se tient, chez tous les joueurs, s'il
/// lui en reste un (<see cref="TrapperState.Charges"/>).
/// </summary>
public sealed class TrapperPlaceButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Piege.png", typeof(TrapperPlaceButton).Assembly);

    public override string Name => TextKeys.TrapperPlace;
    public override float Cooldown => OptionGroupSingleton<TrapperOptions>.Instance.Cooldown;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is TrapperRole;

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return false;

        return base.CanUse() && TrapperRules.CanPlace(TrapperState.Charges, local.CanMove, local.inVent);
    }

    protected override void OnClick()
    {
        var trapper = PlayerControl.LocalPlayer;
        if (trapper == null || !TrapperState.Spend()) return;

        trapper.RpcTrapperPlace(trapper.GetTruePosition());
    }
}
