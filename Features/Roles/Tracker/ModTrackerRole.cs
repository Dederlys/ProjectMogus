using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Tracker;

/// <summary>
/// Traqueur : équipier qui choisit un joueur à suivre ; une flèche lui montre où ce joueur se
/// trouvait à la dernière mise à jour. En option, un second bouton montre un court moment où
/// sont les corps. Voir <see cref="TrackerButtons"/>, <see cref="TrackerState"/> et
/// <see cref="TrackerRules"/>.
/// </summary>
/// <remarks>
/// Nommé « Mod » parce que le jeu a déjà une classe <c>TrackerRole</c>, son propre Traqueur,
/// qui suit un joueur sur la carte ; les deux peuvent coexister dans l'onglet Rôles.
/// </remarks>
public class ModTrackerRole : CrewmateRole, ICustomRole
{
    // Violet de Better Other Roles.
    public static readonly Color Color = new Color32(100, 58, 220, 255);

    public string RoleNameLocale => TextKeys.RoleTracker;
    public string RoleDescriptionLocale => TextKeys.RoleTrackerIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleTrackerMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleTrackerTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleTrackerWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Tracker,
    };

    /// <summary>Vrai si ce joueur est le Traqueur (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<ModTrackerRole>();
}

/// <summary>
/// Réglages du Traqueur, avec les bornes et valeurs par défaut de Better Other Roles : flèche
/// mise à jour toutes les 5 s, joueur suivi gardé toute la partie (pas d'oubli après une
/// réunion), bouton des corps actif (30 s de délai, 5 s d'affichage).
/// </summary>
public class TrackerOptions : AbstractOptionGroup<ModTrackerRole>
{
    public override string GroupName => TextKeys.RoleTracker;

    [ModdedNumberOption(TextKeys.TrackerInterval, 1, 30, 1, MiraNumberSuffixes.Seconds)]
    public float Interval { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;

    [ModdedToggleOption(TextKeys.TrackerResetAfterMeeting)]
    public bool ResetAfterMeeting { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.TrackerCorpses)]
    public bool Corpses { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedNumberOption(TextKeys.TrackerCorpsesCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    [ModdedOptionVisibility(nameof(Corpses))]
    public float CorpsesCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.TrackerCorpsesDuration, 2.5f, 30, 2.5f, MiraNumberSuffixes.Seconds)]
    [ModdedOptionVisibility(nameof(Corpses))]
    public float CorpsesDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;
}
