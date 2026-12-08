using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Undertaker;

/// <summary>
/// Croque-mort : imposteur qui saisit un cadavre proche et le traîne derrière lui, puis le lâche
/// ailleurs. Pendant qu'il traîne, il ne peut pas tuer ; selon le réglage (oui par défaut), il
/// emprunte les évents avec le cadavre. Voir <see cref="UndertakerButton"/>, <see cref="UndertakerState"/> et
/// <see cref="UndertakerRules"/>.
/// </summary>
public class UndertakerRole : ImpostorRole, ICustomRole
{
    // Rouge des imposteurs, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 25, 25, 255);

    public string RoleNameLocale => TextKeys.RoleUndertaker;
    public string RoleDescriptionLocale => TextKeys.RoleUndertakerIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleUndertakerMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleUndertakerTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleUndertakerWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Undertaker,
    };

    /// <summary>Vrai si ce joueur est le Croque-mort (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<UndertakerRole>();
}

/// <summary>
/// Réglages du Croque-mort. Écart voulu avec Better Other Roles : la vitesse en traînant est un
/// pourcentage de la vitesse normale (100 % = inchangée), entre 50 et 150 %.
/// </summary>
public class UndertakerOptions : AbstractOptionGroup<UndertakerRole>
{
    public override string GroupName => TextKeys.RoleUndertaker;

    [ModdedNumberOption(TextKeys.UndertakerDragSpeed, UndertakerRules.MinSpeedPercent, UndertakerRules.MaxSpeedPercent, 5, MiraNumberSuffixes.Percent)]
    public float DragSpeed { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 100;

    // Demande de l'utilisateur (4 décembre 2026) : oui par défaut, l'hôte peut l'interdire.
    [ModdedToggleOption(TextKeys.UndertakerVentWhileDragging)]
    public bool VentWhileDragging { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}

/// <summary>
/// Bouton du Croque-mort, à deux états. « Traîner » vise le cadavre le plus proche, à la
/// distance de signalement et sans mur entre eux, et l'annonce à tous : le cadavre le suit
/// alors chez chacun. Le bouton devient « Lâcher » : un clic, et le cadavre est posé chez tous
/// là où le Croque-mort le voit. Pas de délai, sauf une demi-seconde contre le double clic.
/// Les décisions suivent <see cref="UndertakerRules"/>.
/// </summary>
public sealed class UndertakerButton : CustomActionButton<DeadBody>
{
    private static readonly LoadableAsset<Sprite> DragIcon =
        new LoadableResourceAsset("ProjetMogus.Resources.Trainer.png", typeof(UndertakerButton).Assembly);

    private static readonly LoadableAsset<Sprite> DropIcon =
        new LoadableResourceAsset("ProjetMogus.Resources.Lacher.png", typeof(UndertakerButton).Assembly);

    // État affiché : nul tant qu'on ne l'a pas encore écrit sur le bouton.
    private bool? _shownAsDrop;

    public override string Name => TextKeys.UndertakerDrag;
    public override float Cooldown => UndertakerRules.ClickDelay;
    public override LoadableAsset<Sprite> Sprite => DragIcon;

    // Distance de signalement d'un corps.
    public override float Distance => PlayerControl.LocalPlayer != null ? PlayerControl.LocalPlayer.MaxReportDistance : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is UndertakerRole;

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        _shownAsDrop = null;
    }

    // Avec un cadavre en main, il n'y a plus rien à viser.
    public override DeadBody? GetTarget()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || UndertakerState.IsDragging(local.PlayerId)) return null;

        return UndertakerState.NearestBody(local, Distance);
    }

    public override bool IsTargetValid(DeadBody? target)
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && UndertakerRules.CanGrab(target != null, UndertakerState.IsDragging(local.PlayerId), local.CanMove, local.inVent);
    }

    // Pas de contour sur un corps.
    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return false;
        if (!UndertakerState.IsDragging(local.PlayerId)) return base.CanUse();

        return UndertakerRules.CanDrop(true, local.CanMove, local.inVent);
    }

    public override bool CanClick()
    {
        var local = PlayerControl.LocalPlayer;
        if (local != null && UndertakerState.IsDragging(local.PlayerId)) return Timer <= 0f && !EffectActive && CanUse();

        return base.CanClick();
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);

        var asDrop = UndertakerState.IsDragging(playerControl.PlayerId);
        if (_shownAsDrop == asDrop) return;

        _shownAsDrop = asDrop;
        OverrideName(Texts.Get(asDrop ? TextKeys.UndertakerDrop : TextKeys.UndertakerDrag));
        OverrideSprite((asDrop ? DropIcon : DragIcon).LoadAsset());
    }

    protected override void OnClick()
    {
        var undertaker = PlayerControl.LocalPlayer;
        if (undertaker == null) return;

        if (UndertakerState.IsDragging(undertaker.PlayerId))
        {
            var spot = UndertakerState.DraggedBodyPosition();
            if (!spot.HasValue)
            {
                ProjetMogusPlugin.Logger.LogWarning("Croque-mort : lâcher demandé, mais le cadavre traîné est introuvable ici ; rien n'est envoyé.");
                return;
            }

            undertaker.RpcUndertakerDrop(spot.Value);
            return;
        }

        var body = Target;
        if (body == null) return;

        // La cible est oubliée : avec un cadavre en main, le bouton ne vise plus rien.
        Target = null;
        undertaker.RpcUndertakerDrag(body.ParentId);
    }
}
