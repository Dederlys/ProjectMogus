using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AmongUs.GameOptions;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using ProjetMogus.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Vulture;

/// <summary>
/// Vautour : rôle neutre qui gagne seul en mangeant un nombre réglé de corps. Un corps mangé
/// disparaît pour tout le monde. Voir <see cref="VultureEatButton"/>, <see cref="VultureState"/>
/// et <see cref="VultureRules"/>. Ses tâches sont fausses ; il emprunte les évents si le
/// réglage le permet.
/// </summary>
/// <remarks>Bâti comme le Bouffon et le Pyromane : place d'équipier au tirage, <see cref="DidWin"/> propre.</remarks>
public class VultureRole : CrewmateRole, ICustomRole
{
    // Brun de Better Other Roles.
    public static readonly Color Color = new Color32(139, 69, 19, 255);

    public string RoleNameLocale => TextKeys.RoleVulture;
    public string RoleDescriptionLocale => TextKeys.RoleVultureIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleVultureMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleVultureTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleVultureWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Vulture,
        CanUseVent = OptionGroupSingleton<VultureOptions>.Instance.CanUseVents,
        TasksCountForProgress = false,
    };

    /// <summary>Le Vautour ne gagne que sa propre fin de partie, jamais avec l'équipage.</summary>
    public override bool DidWin(GameOverReason gameOverReason) =>
        gameOverReason == CustomGameOver.GameOverReason<VultureGameOver>();

    /// <summary>Vrai si ce joueur est le Vautour (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<VultureRole>();
}

/// <summary>
/// Réglages du Vautour, avec les bornes et valeurs par défaut de Better Other Roles : 15 s
/// entre deux corps, évents permis, flèches vers les corps. Seule différence : 3 corps pour
/// gagner au lieu de 4 (demande de l'utilisateur du 7 décembre 2026).
/// </summary>
public class VultureOptions : AbstractOptionGroup<VultureRole>
{
    public override string GroupName => TextKeys.RoleVulture;

    [ModdedNumberOption(TextKeys.VultureCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 15;

    [ModdedNumberOption(TextKeys.VultureNumberToWin, 1, 10, 1)]
    public float NumberToWin { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;

    [ModdedToggleOption(TextKeys.VultureCanUseVents)]
    public bool CanUseVents { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedToggleOption(TextKeys.VultureShowArrows)]
    public bool ShowArrows { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}

/// <summary>
/// Fin de partie « le Vautour gagne ». L'hôte l'annonce quand le Vautour a mangé assez de
/// corps ; MiraAPI transmet l'annonce à tous les joueurs, qui la vérifient ici.
/// </summary>
public sealed class VultureGameOver : CustomGameOver
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    /// <summary>Gagnant annoncé par l'hôte, retenu chez chaque joueur pour l'écran de fin.</summary>
    public static List<byte> WinnerIds { get; } = new();

    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        var winner = winners.Length > 0 ? winners[0] : null;
        var valid = VultureRules.IsValidWin(winners.Length, VultureRole.Is(winner));

        WinnerIds.Clear();
        if (valid) WinnerIds.Add(winner!.PlayerId);

        ProjetMogusPlugin.Logger.LogInfo(valid
            ? $"Vautour : victoire annoncée pour {winner!.PlayerName}, qui a mangé assez de corps ; la partie s'arrête."
            : $"Vautour : annonce de victoire refusée ({winners.Length} gagnants annoncés, le premier {(winner != null ? winner.PlayerName : "absent")} n'est pas le Vautour).");
        return valid;
    }

    /// <summary>Écran de fin : bandeau brun et ligne « Le Vautour gagne ».</summary>
    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        try
        {
            if (endGameManager.BackgroundBar != null) endGameManager.BackgroundBar.material.SetColor(ColorProperty, VultureRole.Color);

            var winText = endGameManager.WinText;
            if (winText == null) return;

            var line = Object.Instantiate(winText.gameObject, winText.transform.parent);
            line.name = "ProjetMogusVultureWins";
            line.transform.position = winText.transform.position + new Vector3(0f, -0.5f, 0f);
            line.transform.localScale = winText.transform.localScale * 0.7f;

            var text = line.GetComponent<TMPro.TMP_Text>();
            text.text = Texts.Get(TextKeys.VultureWins);
            text.color = VultureRole.Color;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Vautour : écran de fin non personnalisé : {exception}");
        }
    }
}
