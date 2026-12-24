using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameModes;
using MiraAPI.GameOptions;
using MiraAPI.Patches.Roles;
using MiraAPI.Roles;
using ProjetMogus.Features.TestPlayers;
using ProjetMogus.Journal;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>
/// Remplace, chez l'hôte, le tirage des rôles de MiraAPI par le tirage par camp
/// (<see cref="RoleDistributionRules"/>, réglages <see cref="RoleDistributionOptions"/>).
/// </summary>
/// <remarks>
/// MiraAPI tire les rôles dans son propre préfixe de <c>RoleManager.SelectRoles</c>, sauf si
/// son interrupteur public <c>SelectRolesPatch.ApiHandlesRoleSelect</c> est éteint. Le mod
/// l'éteint (<see cref="TakeOverDraw"/>) et tire dans son propre préfixe de la même méthode du
/// jeu, qui passe avant celui de MiraAPI ; il renvoie faux pour que le jeu ne tire pas à son
/// tour. Aucune méthode de MiraAPI n'est patchée. Quand notre tirage ne s'applique pas, on
/// rallume l'interrupteur le temps de ce tirage : MiraAPI, qui passe juste après, tire comme
/// avant. Tout le reste est inchangé, car tout se passe à la même place que le tirage de MiraAPI :
/// <list type="bullet">
/// <item>le préfixe de l'outil de test (<see cref="HostRolePatches"/>, en premier) a déjà
/// préparé ses demandes : on les place avant de tirer, puis il retient nos attributions et les
/// rend après son échange, qui n'a plus rien à changer ;</item>
/// <item>les postfixes de <c>SelectRoles</c> passent comme avant : modificateurs
/// (Appât, Départage, Caméléon, Sanglant ; tirés par OneModifier), puis le journal <see cref="RoleJournal"/> ;
/// <see cref="RoleMemory"/> suit <c>RoleManager.SetRole</c>, appelé par <c>RpcSetRole</c> ;</item>
/// <item>les Amoureux sont tirés juste avant les modificateurs (OneModifier, LoversState) et
/// annoncés au début de la carte.</item>
/// </list>
/// Hors partie classique (cache-cache, mode de jeu d'un autre mod) ou si notre tirage échoue
/// avant d'avoir donné un rôle, MiraAPI tire comme avant.
/// </remarks>
[HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
public static class RoleDistributionPatches
{
    private static readonly Random Random = new();

    // Vrai pendant un tirage laissé à MiraAPI : son interrupteur est rallumé, à éteindre ensuite.
    private static bool _lentToMira;

    /// <summary>Le mod tire les rôles : MiraAPI ne les tire plus de lui-même.</summary>
    public static void TakeOverDraw()
    {
        SelectRolesPatch.ApiHandlesRoleSelect = false;
        _lentToMira = false;
    }

    // Après l'outil « rôle de l'hôte » (en premier), avant le préfixe de MiraAPI (priorité
    // normale), qui lit l'interrupteur au moment de tirer.
    [HarmonyPrefix]
    [HarmonyPriority(Priority.High)]
    public static bool BeforeSelectRoles()
    {
        if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return true;

        // Remis à chaque partie, au cas où il serait resté allumé ou aurait été rallumé.
        TakeOverDraw();

        DistributionResult plan;
        try
        {
            var why = WhyMiraKeepsTheDraw();
            if (why != null)
            {
                ProjetMogusPlugin.Logger.LogInfo($"Tirage des rôles par camp : pas utilisé ({why}) ; MiraAPI fait le tirage.");
                LendDrawToMira();
                return true;
            }

            // Réglage « Surprise » : pas de tirage, tout le monde est imposteur.
            if (Surprise.SurpriseMode.IsOn())
            {
                Surprise.SurpriseMode.GiveEveryoneImpostor();
                return false;
            }

            plan = Plan();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Tirage des rôles par camp impossible, MiraAPI fait le tirage à la place : {exception}");
            LendDrawToMira();
            return true;
        }

        DecisionJournal.Record("Tirage des rôles par camp :\n  " + string.Join("\n  ", plan.Journal));
        Apply(plan);

        // Faux : le jeu ne fait pas son propre tirage ; MiraAPI, interrupteur éteint, non plus.
        return false;
    }

    // Le tirage laissé à MiraAPI est fini : on reprend la main pour la partie suivante.
    [HarmonyPostfix]
    public static void AfterSelectRoles()
    {
        if (_lentToMira) TakeOverDraw();
    }

    private static void LendDrawToMira()
    {
        SelectRolesPatch.ApiHandlesRoleSelect = true;
        _lentToMira = true;
    }

    /// <summary>Raison de laisser le tirage à MiraAPI, ou nul si le nôtre s'applique.</summary>
    private static string? WhyMiraKeepsTheDraw()
    {
        var mode = CustomGameModeManager.ActiveMode;
        if (mode != null && mode is not ClassicMode) return $"mode de jeu {mode.GetType().Name}";
        var logic = GameManager.Instance != null ? GameManager.Instance.LogicRoleSelection : null;
        if (logic == null || logic.TryCast<LogicRoleSelectionNormal>() == null) return "partie qui n'est pas en mode classique";
        return null;
    }

    private static DistributionResult Plan()
    {
        var options = GameOptionsManager.Instance.CurrentGameOptions;
        var settings = CurrentSettings();

        // Mêmes joueurs que MiraAPI : présents, connectés, vivants (joueurs de test compris).
        var players = new List<int>();
        var names = new Dictionary<int, string>();
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info == null || info.Object == null || info.Disconnected || info.IsDead) continue;
            players.Add(info.PlayerId);
            names[info.PlayerId] = info.PlayerName;
        }

        var campOf = new Dictionary<int, RoleCamp>();
        var roles = CollectRoles(campOf);

        var forced = new List<ForcedPlacement>();
        foreach (var request in HostRolePatches.PendingRequests())
        {
            var camp = request.ExactRole is { } exact && campOf.TryGetValue(exact, out var c)
                ? c
                : request.WantImpostor ? RoleCamp.Impostor : RoleCamp.Crewmate;
            forced.Add(new ForcedPlacement(request.PlayerId, camp, request.ExactRole, request.Label));
        }

        var gameImpostors = options.GetAdjustedNumImpostors(players.Count);
        var impostors = Online.MinPlayersRules.Impostors(gameImpostors, options.GetInt(Int32OptionNames.NumImpostors), players.Count);
        var plan = RoleDistributionRules.Distribute(
            players,
            impostors,
            settings,
            roles,
            forced,
            (int)RoleTypes.Crewmate,
            (int)RoleTypes.Impostor,
            Random.Next,
            id => names.TryGetValue(id, out var name) ? name : $"joueur {id}",
            role => RoleJournal.NameOf((RoleTypes)role));

        plan.Journal.Insert(0, $"Imposteurs du réglage du jeu : {options.GetInt(Int32OptionNames.NumImpostors)}, ajustés par le jeu à {gameImpostors} pour {players.Count} joueur(s)" +
            (impostors != gameImpostors ? $", gardés à {impostors} par le mod (le jeu n'en prévoit aucun sous 4 joueurs)" : string.Empty));

        // Signalement demandé par l'utilisateur : la même vérification que dans le salon, au
        // nombre de joueurs réel du lancement.
        var gaps = RoleDistributionRules.Check(players.Count, impostors, settings, roles);
        if (gaps.Count > 0)
        {
            plan.Journal.Add("Répartition non tenue à ce lancement : " +
                string.Join(" ; ", gaps.ConvertAll(gap => RoleDistributionRules.Describe(gap, players.Count))));
            RoleDistributionWarning.ShowAtStart(gaps, players.Count);
        }

        return plan;
    }

    /// <summary>Réglages « Répartition des rôles » de l'hôte, en nombres entiers.</summary>
    internal static DistributionSettings CurrentSettings()
    {
        var settings = OptionGroupSingleton<RoleDistributionOptions>.Instance;
        return new DistributionSettings(
            (int)MathF.Round(settings.CrewmateRoles),
            (int)MathF.Round(settings.NeutralRoles),
            (int)MathF.Round(settings.ImpostorRoles));
    }

    /// <summary>Vrai en partie classique, la seule où notre tirage s'applique.</summary>
    internal static bool IsClassicMode()
    {
        var mode = CustomGameModeManager.ActiveMode;
        if (mode != null && mode is not ClassicMode) return false;
        var manager = GameOptionsManager.Instance;
        return manager != null && manager.CurrentGameOptions != null && manager.CurrentGameOptions.GameMode is GameModes.Normal or GameModes.NormalFools;
    }

    /// <summary>
    /// Rôles qui peuvent sortir au tirage, avec leur nombre et leur chance de l'onglet Rôles ; si
    /// <paramref name="campOf"/> est donné, y note le camp de chaque rôle (fantômes compris).
    /// </summary>
    internal static List<DrawableRole> CollectRoles(Dictionary<int, RoleCamp>? campOf = null)
    {
        var roles = new List<DrawableRole>();
        var roleOptions = GameOptionsManager.Instance.CurrentGameOptions.RoleOptions;
        foreach (var role in RoleManager.Instance.AllRoles)
        {
            if (role == null) continue;
            var type = role.Role;
            var camp = CampOf(role);
            if (campOf != null) campOf[(int)type] = camp;

            // Hors tirage, comme chez MiraAPI : rôles de base, fantômes, rôles absents de ce mode.
            if (type == RoleTypes.Crewmate || type == RoleTypes.Impostor || RoleManager.IsGhostRole(type)) continue;
            if (!CustomRoleUtils.CanSpawnOnCurrentMode(role)) continue;

            roles.Add(new DrawableRole((int)type, RoleJournal.NameOf(type), camp,
                roleOptions.GetNumPerGame(type), roleOptions.GetChancePerGame(type)));
        }

        return roles;
    }

    private static RoleCamp CampOf(RoleBehaviour role)
    {
        if (CustomRoleManager.GetCustomRoleBehaviour(role.Role, out var custom) && custom != null)
        {
            return custom.Team switch
            {
                ModdedRoleTeams.Impostor => RoleCamp.Impostor,
                ModdedRoleTeams.Custom => RoleCamp.Neutral,
                _ => RoleCamp.Crewmate,
            };
        }

        return role.TeamType == RoleTeamTypes.Impostor ? RoleCamp.Impostor : RoleCamp.Crewmate;
    }

    // Une erreur sur un joueur ne doit pas priver les autres de leur rôle.
    private static void Apply(DistributionResult plan)
    {
        var failures = new StringBuilder();
        foreach (var (playerId, role) in plan.Assignments)
        {
            try
            {
                var info = GameData.Instance.GetPlayerById((byte)playerId);
                var player = info != null ? info.Object : null;
                if (player == null)
                {
                    failures.Append($"\n  joueur {playerId} introuvable, rôle {RoleJournal.NameOf((RoleTypes)role)} non donné");
                    continue;
                }

                player.RpcSetRole((RoleTypes)role, false);
            }
            catch (Exception exception)
            {
                failures.Append($"\n  joueur {playerId} : rôle {(RoleTypes)role} non donné ({exception.Message})");
            }
        }

        if (failures.Length > 0)
        {
            ProjetMogusPlugin.Logger.LogError("Tirage des rôles par camp : attributions en échec :" + failures);
        }
    }
}
