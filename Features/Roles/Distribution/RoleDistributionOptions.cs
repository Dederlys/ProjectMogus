using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>
/// Réglages de l'hôte pour le tirage des rôles par camp (<see cref="RoleDistributionPatches"/>) :
/// nombre exact de rôles spéciaux de chaque camp. Le nombre d'imposteurs reste celui du jeu ;
/// les rôles de chaque camp sortent d'après leur nombre et leur chance de l'onglet Rôles.
/// </summary>
public class RoleDistributionOptions : AbstractOptionGroup
{
    public override string GroupName => TextKeys.RoleDistribution;
    public override uint GroupPriority => 4;

    /// <summary>Nombre d'équipiers qui reçoivent un rôle spécial ; les autres restent de simples Équipiers.</summary>
    [ModdedNumberOption(TextKeys.RoleDistributionCrewmate, min: 0, max: 15)]
    public float CrewmateRoles { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 4;

    /// <summary>Nombre de joueurs neutres dans la partie.</summary>
    [ModdedNumberOption(TextKeys.RoleDistributionNeutral, min: 0, max: 5)]
    public float NeutralRoles { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    /// <summary>
    /// Nombre d'imposteurs qui reçoivent un rôle spécial ; les autres restent de simples Imposteurs.
    /// Jamais plus que d'imposteurs : voir <see cref="ImpostorRoleCap"/>.
    /// </summary>
    [ModdedNumberOption(TextKeys.RoleDistributionImpostor, min: 0, max: 3)]
    public float ImpostorRoles { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    /// <summary>Vrai pour l'option « Imposteurs avec un rôle spécial ».</summary>
    public static bool IsImpostorRoles(IModdedOption option) =>
        option.ParentGroup is RoleDistributionOptions
        && option.ConfigDefinition != null
        && option.ConfigDefinition.Key == nameof(ImpostorRoles);
}
