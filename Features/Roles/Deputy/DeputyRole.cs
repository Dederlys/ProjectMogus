using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Deputy;

/// <summary>
/// Adjoint : équipier qui menotte des joueurs sans qu'ils le sachent. Au prochain clic de la
/// cible sur un bouton d'action, les menottes se déclenchent et bloquent ses boutons un moment.
/// Si le Shérif disparaît, il peut le remplacer. Voir <see cref="DeputyCuffButton"/>,
/// <see cref="DeputyState"/> et <see cref="DeputyRules"/>.
/// </summary>
/// <remarks>
/// Écart voulu avec Better Other Roles : l'Adjoint est un rôle à part entière, avec son propre
/// nombre et sa propre chance ; il peut exister sans Shérif (la promotion ne sert alors à rien).
/// </remarks>
public class DeputyRole : CrewmateRole, ICustomRole
{
    // Un jaune un peu plus pâle que celui du Shérif.
    public static readonly Color Color = new Color32(247, 222, 128, 255);

    public string RoleNameLocale => TextKeys.RoleDeputy;
    public string RoleDescriptionLocale => TextKeys.RoleDeputyIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleDeputyMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleDeputyTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleDeputyWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Deputy,
    };

    /// <summary>Vrai si ce joueur est Adjoint (et ne l'est plus une fois promu Shérif).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<DeputyRole>();
}

/// <summary>
/// Réglages de l'Adjoint, avec les bornes et valeurs par défaut de Better Other Roles, sauf la
/// promotion : « après la réunion suivante » au lieu de « jamais », et l'Adjoint promu perd ses
/// menottes au lieu de les garder (utilisateur, 7 décembre 2026).
/// </summary>
public class DeputyOptions : AbstractOptionGroup<DeputyRole>
{
    public override string GroupName => TextKeys.RoleDeputy;

    [ModdedNumberOption(TextKeys.DeputyCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.DeputyMaxCuffs, 1, 10, 1)]
    public float MaxCuffs { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;

    [ModdedNumberOption(TextKeys.DeputyDuration, 5, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Duration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 15;

    [ModdedEnumOption<DeputyPromotion>(
        TextKeys.DeputyPromotion,
        new[] { TextKeys.DeputyPromotionNever, TextKeys.DeputyPromotionNow, TextKeys.DeputyPromotionAfterMeeting })]
    public DeputyPromotion Promotion { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = DeputyPromotion.AfterMeeting;

    [ModdedToggleOption(TextKeys.DeputyKeepCuffs)]
    public bool KeepCuffs { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;
}

/// <summary>
/// Bouton « Menotter » de l'Adjoint (et du Shérif qu'il est devenu, si le réglage lui laisse ses
/// menottes) : vise le joueur vivant le plus proche, tous camps confondus, à la portée de
/// meurtre. MiraAPI tient le compte des menottes restantes et l'affiche sur le bouton.
/// </summary>
public sealed class DeputyCuffButton : CustomActionButton<PlayerControl>
{
    public override string Name => TextKeys.DeputyCuff;
    public override float Cooldown => OptionGroupSingleton<DeputyOptions>.Instance.Cooldown;
    public override LoadableAsset<Sprite> Sprite => Visuals.Cuffs;

    // Un nombre d'usages positif suffit à MiraAPI pour limiter le bouton et afficher le compteur.
    public override int MaxUses => (int)OptionGroupSingleton<DeputyOptions>.Instance.MaxCuffs;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role)
    {
        var local = PlayerControl.LocalPlayer;
        var promoted = local != null && DeputyState.IsPromoted(local.PlayerId);
        var enabled = DeputyRules.HasCuffs(role is DeputyRole, role is SheriffRole && promoted, OptionGroupSingleton<DeputyOptions>.Instance.KeepCuffs);
        // Le bouton qui ne sert plus (mort, rôle changé) lâche sa cible et efface son contour.
        return TargetOutline.EnabledOrRelease(this, enabled);
    }

    // Premier paramètre : imposteurs compris (sinon le bouton trahirait qui est imposteur).
    public override PlayerControl? GetTarget() =>
        PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, false, false, player => !player.inVent);

    public override bool IsTargetValid(PlayerControl? target)
    {
        var local = PlayerControl.LocalPlayer;
        if (target == null || target.Data == null || local == null) return false;

        return DeputyRules.CanCuff(UsesLeft, !target.Data.IsDead, local.CanMove);
    }

    // Couleur du contour, préparée une fois (voir TargetOutline).
    private Il2CppSystem.Nullable<Color>? _outline;

    public override void SetOutline(bool active) => TargetOutline.Set(Target, active, DeputyRole.Color, ref _outline);

    protected override void OnClick()
    {
        var deputy = PlayerControl.LocalPlayer;
        var target = Target;
        if (deputy == null || target == null || target.Data == null) return;

        // Contour retiré ici : la cible ne doit rien remarquer une fois les menottes posées.
        SetOutline(false);
        deputy.RpcDeputyCuff(target.PlayerId);
    }
}
