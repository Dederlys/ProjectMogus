using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Trickster;

/// <summary>
/// Farceur : imposteur qui pose trois boîtes à surprise. Après la réunion suivante, elles
/// deviennent un réseau d'évents que lui seul emprunte, et il gagne le bouton « Lumières », qui
/// plonge les autres dans le noir. Voir <see cref="TricksterBoxButton"/>,
/// <see cref="TricksterLightsButton"/>, <see cref="TricksterState"/> et <see cref="TricksterRules"/>.
/// </summary>
public class TricksterRole : ImpostorRole, ICustomRole
{
    // Rouge des imposteurs, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 25, 25, 255);

    public string RoleNameLocale => TextKeys.RoleTrickster;
    public string RoleDescriptionLocale => TextKeys.RoleTricksterIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleTricksterMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleTricksterTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleTricksterWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Trickster,
    };

    /// <summary>Vrai si ce joueur est le Farceur (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<TricksterRole>();
}

/// <summary>Réglages du Farceur, avec les bornes et valeurs par défaut de Better Other Roles.</summary>
public class TricksterOptions : AbstractOptionGroup<TricksterRole>
{
    public override string GroupName => TextKeys.RoleTrickster;

    [ModdedNumberOption(TextKeys.TricksterBoxCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float BoxCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.TricksterLightsCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float LightsCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.TricksterLightsDuration, 1, 30, 0.5f, MiraNumberSuffixes.Seconds)]
    public float LightsDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 10;
}

/// <summary>Bouton « Boîte » du Farceur : pose une boîte à surprise là où il se tient, trois fois dans la partie.</summary>
public sealed class TricksterBoxButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Boite.png", typeof(TricksterBoxButton).Assembly);

    public override string Name => TextKeys.TricksterBox;
    public override float Cooldown => OptionGroupSingleton<TricksterOptions>.Instance.BoxCooldown;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => TricksterRules.ShowsBoxButton(role is TricksterRole, TricksterState.Converted);

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return false;

        return base.CanUse() && TricksterRules.CanPlace(TricksterState.Placed, local.CanMove, local.inVent);
    }

    protected override void OnClick()
    {
        var trickster = PlayerControl.LocalPlayer;
        if (trickster != null) trickster.RpcTricksterBox(trickster.GetTruePosition());
    }
}

/// <summary>
/// Bouton « Lumières » du Farceur, à la place de « Boîte » une fois ses boîtes devenues des évents : les
/// joueurs qui ne sont pas imposteurs sont plongés dans le noir pendant la durée réglée. Une
/// seule fois par partie.
/// </summary>
public sealed class TricksterLightsButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Lumieres.png", typeof(TricksterLightsButton).Assembly);

    public override string Name => TextKeys.TricksterLights;
    public override float Cooldown => OptionGroupSingleton<TricksterOptions>.Instance.LightsCooldown;
    public override float EffectDuration => OptionGroupSingleton<TricksterOptions>.Instance.LightsDuration;

    // Un nombre d'usages positif suffit à MiraAPI pour limiter le bouton et afficher le compteur.
    public override int MaxUses => 1;

    public override LoadableAsset<Sprite> Sprite => Icon;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => TricksterRules.ShowsLightsButton(role is TricksterRole, TricksterState.Converted);

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return false;

        return base.CanUse() && TricksterRules.CanCutLights(TricksterState.Converted, TricksterState.LightsUsed, local.CanMove);
    }

    protected override void OnClick()
    {
        var trickster = PlayerControl.LocalPlayer;
        if (trickster != null) trickster.RpcTricksterLights();
    }
}
