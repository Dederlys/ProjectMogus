using AmongUs.GameOptions;
using MiraAPI.GameEnd;
using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Pyromane : rôle neutre qui gagne seul. Il arrose les joueurs un par un, puis allume le feu
/// quand tous les autres vivants sont arrosés : la partie s'arrête sur sa victoire. Voir
/// <see cref="ArsonistButton"/>, <see cref="ArsonistState"/> et <see cref="ArsonistRules"/>.
/// Pas d'évent ; ses tâches sont fausses et ne comptent pas.
/// </summary>
/// <remarks>
/// Comme le Bouffon, il dérive du rôle d'équipier du jeu : pour le tirage il prend une place
/// d'équipier, et le jeu le compte comme tel face aux imposteurs. C'est <see cref="DidWin"/>
/// qui l'empêche de gagner avec l'équipage.
/// </remarks>
public class ArsonistRole : CrewmateRole, ICustomRole
{
    // Orange de Better Other Roles.
    public static readonly Color Color = new Color32(238, 112, 46, 255);

    public string RoleNameLocale => TextKeys.RoleArsonist;
    public string RoleDescriptionLocale => TextKeys.RoleArsonistIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleArsonistMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleArsonistTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleArsonistWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Arsonist,
        CanUseVent = false,
        TasksCountForProgress = false,
    };

    /// <summary>Le Pyromane ne gagne que sa propre fin de partie, jamais avec l'équipage.</summary>
    public override bool DidWin(GameOverReason gameOverReason) =>
        gameOverReason == CustomGameOver.GameOverReason<ArsonistGameOver>();

    /// <summary>Vrai si ce joueur est le Pyromane (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<ArsonistRole>();
}
