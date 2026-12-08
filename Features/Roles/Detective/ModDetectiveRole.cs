using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Detective;

/// <summary>
/// Détective : équipier sans bouton. Il voit des empreintes de pas sous les joueurs, à la
/// couleur de chacun, et apprend quelque chose du tueur quand il signale un corps assez tôt.
/// Voir <see cref="DetectiveState"/> et <see cref="DetectiveRules"/>.
/// </summary>
/// <remarks>
/// Nommé « Mod » parce que le jeu a déjà une classe <c>DetectiveRole</c>, son propre
/// Détective ; les deux peuvent coexister dans l'onglet Rôles.
/// </remarks>
public class ModDetectiveRole : CrewmateRole, ICustomRole
{
    // Bleu de Better Other Roles.
    public static readonly Color Color = new Color32(45, 106, 165, 255);

    public string RoleNameLocale => TextKeys.RoleDetective;
    public string RoleDescriptionLocale => TextKeys.RoleDetectiveIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleDetectiveMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleDetectiveTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleDetectiveWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Detective,
    };

    /// <summary>Vrai si ce joueur est le Détective (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<ModDetectiveRole>();
}

/// <summary>
/// Réglages du Détective, avec les bornes et valeurs par défaut de Better Other Roles :
/// empreintes colorées, une toutes les 0,5 s, visibles 5 s ; nom du tueur jamais donné
/// (délai à 0), type de couleur donné jusqu'à 20 s après le meurtre.
/// </summary>
public class DetectiveOptions : AbstractOptionGroup<ModDetectiveRole>
{
    public override string GroupName => TextKeys.RoleDetective;

    [ModdedToggleOption(TextKeys.DetectiveAnonymous)]
    public bool AnonymousFootprints { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedNumberOption(TextKeys.DetectiveInterval, 0.25f, 10, 0.25f, MiraNumberSuffixes.Seconds)]
    public float FootprintInterval { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0.5f;

    [ModdedNumberOption(TextKeys.DetectiveDuration, 0.25f, 10, 0.25f, MiraNumberSuffixes.Seconds)]
    public float FootprintDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;

    [ModdedNumberOption(TextKeys.DetectiveNameTime, 0, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float ReportNameTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedNumberOption(TextKeys.DetectiveColorTime, 0, 120, 2.5f, MiraNumberSuffixes.Seconds)]
    public float ReportColorTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20;
}
