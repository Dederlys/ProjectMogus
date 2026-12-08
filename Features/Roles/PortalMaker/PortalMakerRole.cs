using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.PortalMaker;

/// <summary>
/// Faiseur de portails : équipier qui pose deux portails. Après la réunion suivante, tous les
/// joueurs peuvent passer de l'un à l'autre, et il reçoit en réunion la liste des passages.
/// Voir <see cref="PortalPlaceButton"/>, <see cref="PortalUsePatches"/>,
/// <see cref="PortalFirstButton"/>, <see cref="PortalState"/> et <see cref="PortalRules"/>.
/// </summary>
public class PortalMakerRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(145, 90, 230, 255);

    public string RoleNameLocale => TextKeys.RolePortalMaker;
    public string RoleDescriptionLocale => TextKeys.RolePortalMakerIntro;
    public string RoleMedDescriptionLocale => TextKeys.RolePortalMakerMed;
    public string RoleLongDescriptionLocale => TextKeys.RolePortalMakerTab;
    public string RoleWikiDescriptionLocale => TextKeys.RolePortalMakerWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.PortalMaker,
    };

    /// <summary>Vrai si ce joueur est le Faiseur de portails (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<PortalMakerRole>();
}

/// <summary>Réglages du Faiseur de portails, avec les bornes et valeurs par défaut de Better Other Roles.</summary>
public class PortalMakerOptions : AbstractOptionGroup<PortalMakerRole>
{
    public override string GroupName => TextKeys.RolePortalMaker;

    [ModdedNumberOption(TextKeys.PortalPlaceCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float PlaceCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.PortalUseCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float UseCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    // Attente avant que le passage se fasse, sans bouger et toujours exposé (demande de
    // l'utilisateur, 4 décembre 2026 : 2 s, d'après son souvenir de Better Other Roles).
    [ModdedNumberOption(TextKeys.PortalTravelDelay, 0, 5, 0.5f, MiraNumberSuffixes.Seconds)]
    public float TravelDelay { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;

    [ModdedToggleOption(TextKeys.PortalLogOnlyColor)]
    public bool LogOnlyColor { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedToggleOption(TextKeys.PortalLogTime)]
    public bool LogTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedToggleOption(TextKeys.PortalFromAnywhere)]
    public bool FromAnywhere { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}

/// <summary>Bouton « Portail » du Faiseur : pose un portail là où il se tient, deux fois dans la partie.</summary>
public sealed class PortalPlaceButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Portail.png", typeof(PortalPlaceButton).Assembly);

    public override string Name => TextKeys.PortalPlace;
    public override float Cooldown => OptionGroupSingleton<PortalMakerOptions>.Instance.PlaceCooldown;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Les deux portails posés, il n'a plus rien à poser : le bouton disparaît (demande de l'utilisateur,
    // 7 décembre 2026).
    public override bool Enabled(RoleBehaviour? role) => role is PortalMakerRole && PortalRules.CanStillPlace(PortalState.Placed);

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return false;

        return base.CanUse() && PortalRules.CanPlace(PortalState.Placed, local.CanMove, local.inVent);
    }

    protected override void OnClick()
    {
        var maker = PlayerControl.LocalPlayer;
        if (maker != null) maker.RpcPortalPlace(maker.GetTruePosition());
    }
}

/// <summary>
/// Premier des deux boutons du Faiseur une fois les portails actifs : il rejoint le premier
/// portail, et porte le nom de la salle où ce portail se trouve (demande de l'utilisateur,
/// 7 décembre 2026). Les deux boutons partagent le même délai.
/// </summary>
/// <remarks>
/// Le second bouton en hérite directement : MiraAPI crée lui-même chaque classe de bouton qu'il
/// trouve, une classe de base abstraite risquerait de l'arrêter.
/// </remarks>
public class PortalFirstButton : CustomActionButton
{
    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.PortailEntrer.png", typeof(PortalFirstButton).Assembly);

    private ActionButton? _prepared;
    private string? _label;

    /// <summary>Portail rejoint (0 ou 1).</summary>
    protected virtual int Target => 0;

    /// <summary>L'autre bouton du Faiseur.</summary>
    protected virtual CustomActionButton Other => CustomButtonSingleton<PortalSecondButton>.Instance;

    // Texte de départ ; le nom de la salle le remplace dès que les portails sont posés.
    public override string Name => TextKeys.PortalUse;
    public override float Cooldown => OptionGroupSingleton<PortalMakerOptions>.Instance.UseCooldown;
    public override float EffectDuration => OptionGroupSingleton<PortalMakerOptions>.Instance.TravelDelay;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is PortalMakerRole && PortalState.Active;

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && base.CanUse() && PortalState.MakerCanReach(local, Target);
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        if (local != null) PortalState.Travel(local, Target);
        // Sans attente avant le passage, il n'y a pas de fin d'effet : le délai commun part ici.
        if (!HasEffect) Other.SetTimer(Cooldown);
    }

    // Fin de l'attente : MiraAPI relance le délai de ce bouton, l'autre suit.
    public override void OnEffectEnd() => Other.SetTimer(Cooldown);

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        if (Button == null || !PortalState.Active) return;

        var text = Button.buttonLabelText;
        if (_prepared != Button)
        {
            // Bouton neuf (nouvelle partie) : un nom de salle long rétrécit au lieu de déborder.
            _prepared = Button;
            _label = null;
            if (text != null && !text.enableAutoSizing)
            {
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = text.fontSize * 0.5f;
                text.enableAutoSizing = true;
            }
        }

        var label = PortalState.LabelOf(Target);
        if (label == _label) return;

        _label = label;
        OverrideName(label);
    }
}

/// <summary>Second bouton du Faiseur : le même, vers le second portail.</summary>
public sealed class PortalSecondButton : PortalFirstButton
{
    protected override int Target => 1;
    protected override CustomActionButton Other => CustomButtonSingleton<PortalFirstButton>.Instance;
}
