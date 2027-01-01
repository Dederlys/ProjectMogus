using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Bomber;

/// <summary>
/// Poseur de bombe : imposteur qui pose une bombe à ses pieds. Elle se voit de tous après un
/// court délai et explose à la fin du temps réglé, tuant tous les joueurs vivants dans le rayon,
/// lui compris. N'importe quel joueur vivant peut la désamorcer en restant près d'elle. Voir
/// <see cref="BomberBombButton"/>, <see cref="BomberDefuseButton"/>, <see cref="BomberState"/>
/// et <see cref="BomberRules"/>.
/// </summary>
public class BomberRole : ImpostorRole, ICustomRole
{
    // Rouge des imposteurs, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 25, 25, 255);

    public string RoleNameLocale => TextKeys.RoleBomber;
    public string RoleDescriptionLocale => TextKeys.RoleBomberIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleBomberMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleBomberTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleBomberWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Bomber,
    };

    /// <summary>Vrai si ce joueur est le Poseur de bombe (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<BomberRole>();
}

/// <summary>
/// Réglages du Poseur de bombe (valeurs de la demande de l'utilisateur, 4 décembre 2026 ; le
/// rayon est en unités du jeu, pas divisé par 10 comme dans Better Other Roles).
/// </summary>
public class BomberOptions : AbstractOptionGroup<BomberRole>
{
    public override string GroupName => TextKeys.RoleBomber;

    [ModdedNumberOption(TextKeys.BomberCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.BomberFuse, 5, 60, 1, MiraNumberSuffixes.Seconds)]
    public float FuseTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20;

    [ModdedNumberOption(TextKeys.BomberVisibleAfter, 0, 15, 1, MiraNumberSuffixes.Seconds)]
    public float VisibleAfter { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;

    [ModdedNumberOption(TextKeys.BomberRadius, 0.5f, 10, 0.5f, MiraNumberSuffixes.None, "0.0")]
    public float Radius { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;

    [ModdedNumberOption(TextKeys.BomberDefuseTime, 1, 10, 0.5f, MiraNumberSuffixes.Seconds)]
    public float DefuseTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;
}

/// <summary>
/// Bouton « Bombe » du Poseur : pose une bombe à ses pieds, une seule à la fois ; le délai part
/// de la pose. Tant que la bombe est en place, le bouton montre les secondes de mèche qui
/// restent, en rouge, à la place de son délai (suggestion d'Agent N, 1er janvier 2027).
/// </summary>
/// <remarks>
/// Seul l'affichage change : le délai du bouton continue de courir en dessous, depuis la pose,
/// comme avant. MiraAPI écrit le délai à chaque passage, puis appelle <see cref="FixedUpdate"/> :
/// la mèche est écrite par-dessus, avec les mêmes appels que MiraAPI pour un bouton occupé
/// (remplissage du jeu, chiffre, chiffre montré). Dès que la bombe n'est plus là (explosion,
/// désamorçage, réunion), MiraAPI réécrit seul le délai qui reste.
/// </remarks>
public sealed class BomberBombButton : CustomActionButton
{
    // Mèche écrite sur le bouton : dernier chiffre écrit et son texte (pas de texte refait à
    // chaque passage) ; couleur d'origine du chiffre, gardée tant que la mèche est montrée.
    private int _fuseLabel = -1;
    private string _fuseText = string.Empty;
    private Color? _timerColor;
    private bool _fuseFailed;

    public override string Name => TextKeys.BomberBomb;
    public override float Cooldown => OptionGroupSingleton<BomberOptions>.Instance.Cooldown;
    public override LoadableAsset<Sprite> Sprite => Visuals.BombButton;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is BomberRole;

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return false;

        return base.CanUse() && BomberRules.CanPlace(BomberState.HasBomb, local.CanMove, local.inVent);
    }

    protected override void OnClick()
    {
        var bomber = PlayerControl.LocalPlayer;
        if (bomber != null) bomber.RpcBomberPlace(bomber.GetTruePosition(), BomberState.NextBombId);
    }

    // Bouton neuf à chaque partie : son chiffre a sa couleur d'origine.
    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        _fuseLabel = -1;
        _timerColor = null;
        _fuseFailed = false;
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        if (_fuseFailed) return;

        try
        {
            ShowFuse();
        }
        catch (Exception exception)
        {
            _fuseFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : mèche non écrite sur le bouton « Bombe », abandonnée pour cette partie (le bouton garde son délai) : {exception}");
        }
    }

    // La mèche par-dessus le délai tant qu'une bombe est en place ; la couleur du chiffre rendue ensuite.
    private void ShowFuse()
    {
        var button = Button;
        if (button == null || button.cooldownTimerText == null) return;

        var text = button.cooldownTimerText;
        var left = BomberState.FuseSecondsLeft;
        if (!left.HasValue)
        {
            if (!_timerColor.HasValue) return;

            text.color = _timerColor.Value;
            _timerColor = null;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Poseur de bombe : plus de bombe en place, le bouton « Bombe » montre de nouveau son délai (reste {Mathf.Max(0f, Timer):0.#} s).");
            return;
        }

        var fuse = OptionGroupSingleton<BomberOptions>.Instance.FuseTime;
        if (!_timerColor.HasValue)
        {
            _timerColor = text.color;
            text.color = BomberRole.Color;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Poseur de bombe : bombe en place, le bouton « Bombe » montre la mèche en rouge ({left.Value:0.#} s sur {fuse:0.#}) à la place de son délai, qui court toujours ({Mathf.Max(0f, Timer):0.#} s).");
        }

        var label = BomberRules.FuseLabel(left.Value);
        if (label != _fuseLabel)
        {
            _fuseLabel = label;
            _fuseText = label.ToString(CultureInfo.InvariantCulture);
        }

        button.SetFillUp(left.Value, fuse);
        text.text = _fuseText;
        if (!text.gameObject.activeSelf) text.gameObject.SetActive(true);
    }
}

/// <summary>
/// Bouton « Désamorcer », pour tout joueur vivant, tous camps et Poseur compris : il ne
/// s'affiche que près d'une bombe qu'on voit. Il faut rester près d'elle pendant la durée
/// réglée ; s'éloigner, mourir, une réunion ou l'explosion annulent. Au bout, la bombe est
/// retirée chez tous (<see cref="BomberState"/>).
/// </summary>
/// <remarks>
/// La durée est l'« effet » du bouton pour MiraAPI, comme l'interrogation du Médium. MiraAPI
/// cache seul un bouton dont <see cref="Enabled"/> devient faux, mais ne le remontre qu'au
/// rafraîchissement de l'interface : <see cref="BomberState"/> le remontre quand il le faut.
/// </remarks>
public sealed class BomberDefuseButton : CustomActionButton, IOwnFirstCooldown
{
    // Bombe en cours de désamorçage, ou nul.
    private int? _defusing;

    private static BomberOptions Options => OptionGroupSingleton<BomberOptions>.Instance;

    public override string Name => TextKeys.BomberDefuse;

    // Un court délai, contre le double clic.
    public override float Cooldown => 0.5f;

    // Prêt dès le début de la partie, comme dans Better Other Roles : une bombe peut être posée tôt.
    public override float InitialCooldown => 0f;
    public override float EffectDuration => Options.DefuseTime;
    public override LoadableAsset<Sprite> Sprite => Visuals.Defuse;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    /// <summary>Vrai si un désamorçage est en cours chez le joueur local.</summary>
    public bool Defusing => _defusing.HasValue && EffectActive;

    // Pour tous les rôles, mais seulement près d'une bombe visible (ou pendant un désamorçage).
    public override bool Enabled(RoleBehaviour? role) => role != null && BomberState.ShowsDefuse(PlayerControl.LocalPlayer, Defusing);

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        _defusing = null;
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && base.CanUse() && BomberState.CanDefuse(local);
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);

        if (!_defusing.HasValue || !EffectActive) return;

        try
        {
            var alive = playerControl.Data != null && !playerControl.Data.IsDead;
            var there = BomberState.ActiveBombId == _defusing;
            var distance = BomberState.DistanceToBomb(playerControl);
            if (BomberRules.DefuseContinues(there, alive, distance, BomberState.InMeeting)) return;

            ProjetMogusPlugin.Logger.LogInfo(
                $"Poseur de bombe : désamorçage de la bombe n° {_defusing.Value} annulé " +
                (!there ? "(la bombe n'est plus là : explosée, désamorcée ou retirée)" : !alive ? "(le joueur est mort)" : distance > BomberRules.DefuseCancelReach ? $"(il s'est éloigné, {distance:0.0})" : "(réunion)") +
                " ; le bouton est de nouveau utilisable.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : désamorçage non suivi, annulé : {exception}");
        }

        _defusing = null;
        EffectActive = false;
        SetTimer(0f);
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        var bomb = BomberState.ActiveBombId;
        if (local == null || !bomb.HasValue) return;

        _defusing = bomb;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Poseur de bombe : désamorçage de la bombe n° {bomb.Value} commencé ; il faut rester à moins de {BomberRules.DefuseCancelReach:0.0} d'elle pendant {Options.DefuseTime:0.#} s.");
    }

    // Fin de la durée sans annulation : la bombe est désamorcée chez tous.
    public override void OnEffectEnd()
    {
        var bomb = _defusing;
        _defusing = null;
        if (!bomb.HasValue) return;

        var local = PlayerControl.LocalPlayer;
        // MiraAPI termine aussi les effets en cours quand une réunion s'ouvre.
        if (BomberState.InMeeting || local == null || local.Data == null || local.Data.IsDead || BomberState.ActiveBombId != bomb)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Poseur de bombe : désamorçage de la bombe n° {bomb.Value} non abouti (réunion, mort, ou bombe déjà partie).");
            return;
        }

        local.RpcBomberDefuse(bomb.Value);
    }
}
