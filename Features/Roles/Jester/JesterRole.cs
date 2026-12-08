using AmongUs.GameOptions;
using MiraAPI.GameEnd;
using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Jester;

/// <summary>
/// Bouffon : rôle neutre qui gagne seul, et seulement s'il est éliminé par vote. La partie
/// s'arrête alors aussitôt (voir <see cref="JesterPatches"/> et <see cref="JesterGameOver"/>).
/// Pas d'évent ; ses tâches ne comptent pas dans la progression de l'équipage.
/// </summary>
/// <remarks>
/// Il dérive du rôle d'équipier du jeu : pour le tirage il prend une place d'équipier, et le
/// jeu le compte comme tel face aux imposteurs. C'est <see cref="DidWin"/> qui l'empêche de
/// gagner avec l'équipage.
/// </remarks>
public class JesterRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(236, 98, 165, 255);

    public string RoleNameLocale => TextKeys.RoleJester;
    public string RoleDescriptionLocale => TextKeys.RoleJesterIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleJesterMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleJesterTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleJesterWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Jester,
        CanUseVent = false,
        TasksCountForProgress = false,
    };

    /// <summary>Le Bouffon ne gagne que sa propre fin de partie, jamais avec l'équipage.</summary>
    public override bool DidWin(GameOverReason gameOverReason) =>
        gameOverReason == CustomGameOver.GameOverReason<JesterGameOver>();

    /// <summary>Vrai si ce joueur est le Bouffon (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<JesterRole>();

}
