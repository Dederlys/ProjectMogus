using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Outil de développement : joueurs factices ajoutés par l'hôte pour atteindre le minimum
/// de joueurs et lancer une partie seul. Voir <see cref="TestPlayerSpawner"/>.
/// </summary>
public class TestPlayerOptions : AbstractOptionGroup
{
    private const float MaxCount = 9;

    // Les titres sont des clés de traduction (voir Localization/TextKeys.cs).
    public override string GroupName => TextKeys.Dev;
    public override uint GroupPriority => 100;

    [ModdedNumberOption(TextKeys.DevTestPlayers, min: 0, max: MaxCount)]
    public float Count { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    /// <summary>
    /// Camp ou rôle précis de l'hôte dans une partie avec joueurs de test (voir HostRolePatches).
    /// Les rôles du mod reprennent leur propre nom comme libellé.
    /// </summary>
    [ModdedEnumOption<HostTestRole>(
        TextKeys.DevHostRole,
        new[] { TextKeys.DevHostRoleRandom, TextKeys.DevHostRoleImpostor, TextKeys.DevHostRoleCrewmate, TextKeys.RoleSheriff, TextKeys.RoleJester, TextKeys.RoleMayor, TextKeys.RoleNinja, TextKeys.RoleEngineer, TextKeys.RoleBountyHunter, TextKeys.RoleMedic, TextKeys.RoleArsonist, TextKeys.RoleEvilGuesser, TextKeys.RoleTracker, TextKeys.RoleVulture, TextKeys.RoleDetective, TextKeys.RoleSwapper, TextKeys.RoleMorphling, TextKeys.RoleMedium, TextKeys.RoleTrapper, TextKeys.RoleThief, TextKeys.RolePortalMaker, TextKeys.RoleTrickster, TextKeys.RoleLighter, TextKeys.RoleNiceGuesser, TextKeys.RoleDeputy, TextKeys.RoleUndertaker, TextKeys.RoleBomber })]
    public HostTestRole HostRole { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = HostTestRole.Random;

    /// <summary>
    /// Un joueur de test au choix reçoit lui aussi un camp ou un rôle précis : son numéro
    /// (1 = « Test 1 ») et le rôle voulu. Sert à opposer deux rôles en jouant seul, par
    /// exemple l'hôte Shérif face à un Bouffon. Coupé par défaut : sans cette case, aucun
    /// joueur de test n'est forcé, quels que soient le numéro et le rôle réglés dessous.
    /// </summary>
    [ModdedToggleOption(TextKeys.DevTestRoleEnabled)]
    public bool ForceTestRole { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    // Le numéro et le rôle ne s'affichent que si la case est cochée, comme les réglages
    // propres à une carte (demande de l'utilisateur, 4 décembre 2026).
    [ModdedNumberOption(TextKeys.DevTestRolePlayer, min: 1, max: MaxCount)]
    [ModdedOptionVisibility(nameof(ForceTestRole))]
    public float TestRolePlayer { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedEnumOption<HostTestRole>(
        TextKeys.DevTestRole,
        new[] { TextKeys.DevHostRoleRandom, TextKeys.DevHostRoleImpostor, TextKeys.DevHostRoleCrewmate, TextKeys.RoleSheriff, TextKeys.RoleJester, TextKeys.RoleMayor, TextKeys.RoleNinja, TextKeys.RoleEngineer, TextKeys.RoleBountyHunter, TextKeys.RoleMedic, TextKeys.RoleArsonist, TextKeys.RoleEvilGuesser, TextKeys.RoleTracker, TextKeys.RoleVulture, TextKeys.RoleDetective, TextKeys.RoleSwapper, TextKeys.RoleMorphling, TextKeys.RoleMedium, TextKeys.RoleTrapper, TextKeys.RoleThief, TextKeys.RolePortalMaker, TextKeys.RoleTrickster, TextKeys.RoleLighter, TextKeys.RoleNiceGuesser, TextKeys.RoleDeputy, TextKeys.RoleUndertaker, TextKeys.RoleBomber })]
    [ModdedOptionVisibility(nameof(ForceTestRole))]
    public HostTestRole TestRole { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = HostTestRole.Random;

    /// <summary>
    /// L'hôte est l'un des deux Amoureux, quelle que soit la chance réglée : pour essayer le
    /// couple en jouant seul (voir LoversState).
    /// </summary>
    [ModdedToggleOption(TextKeys.DevHostLover)]
    public bool HostIsLover { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>Vote des joueurs de test en réunion (voir TestVotePatches).</summary>
    [ModdedEnumOption<TestVoteMode>(
        TextKeys.DevTestVote,
        new[] { TextKeys.DevTestVoteRandom, TextKeys.DevTestVoteSkip, TextKeys.DevTestVoteAgainstHost, TextKeys.DevTestVoteLikeHost })]
    public TestVoteMode Vote { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = TestVoteMode.Random;

    /// <summary>
    /// À chaque début de partie, l'hôte écrit un relevé de la carte (salles, tâches, consoles,
    /// objets utilisables, évents) dans le dossier de configuration de BepInEx (voir MapDump).
    /// Coupé par défaut.
    /// </summary>
    [ModdedToggleOption(TextKeys.DevMapDump)]
    public bool MapDump { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>
    /// Essayer seul les jumelles de The Fungle : un joueur de test les réclame pendant que l'hôte
    /// regarde, ou les reprend peu après lui (voir DevBinoculars). Coupé par défaut.
    /// </summary>
    [ModdedEnumOption<Maps.Layout.DevBinocularMode>(
        TextKeys.DevBinoculars,
        new[] { TextKeys.DevBinocularsOff, TextKeys.DevBinocularsClaims, TextKeys.DevBinocularsTakes })]
    public Maps.Layout.DevBinocularMode Binoculars { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = Maps.Layout.DevBinocularMode.Off;
}

/// <summary>
/// Camp voulu pour l'hôte en partie de test, ou rôle précis du mod. Un rôle précis est donné
/// même si son nombre est réglé à 0 dans l'onglet Rôles. Ajouter un rôle : une valeur ici, son
/// libellé ci-dessus, et sa ligne dans HostRolePatches.ExactRoleOf.
/// </summary>
public enum HostTestRole
{
    Random = 0,
    Impostor = 1,
    Crewmate = 2,
    Sheriff = 3,
    Jester = 4,
    Mayor = 5,
    Ninja = 6,
    Engineer = 7,
    BountyHunter = 8,
    Medic = 9,
    Arsonist = 10,
    EvilGuesser = 11,
    Tracker = 12,
    Vulture = 13,
    Detective = 14,
    Swapper = 15,
    Morphling = 16,
    Medium = 17,
    Trapper = 18,
    Thief = 19,
    PortalMaker = 20,
    Trickster = 21,
    Lighter = 22,
    NiceGuesser = 23,
    Deputy = 24,
    Undertaker = 25,
    Bomber = 26,
}
