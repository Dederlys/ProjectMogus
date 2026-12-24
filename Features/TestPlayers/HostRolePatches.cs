using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Arsonist;
using ProjetMogus.Features.Roles.Bomber;
using ProjetMogus.Features.Roles.BountyHunter;
using ProjetMogus.Features.Roles.Deputy;
using ProjetMogus.Features.Roles.Detective;
using ProjetMogus.Features.Roles.Engineer;
using ProjetMogus.Features.Roles.Guesser;
using ProjetMogus.Features.Roles.Jester;
using ProjetMogus.Features.Roles.Lighter;
using ProjetMogus.Features.Roles.Mayor;
using ProjetMogus.Features.Roles.Medic;
using ProjetMogus.Features.Roles.Medium;
using ProjetMogus.Features.Roles.Morphling;
using ProjetMogus.Features.Roles.Ninja;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Features.Roles.Swapper;
using ProjetMogus.Features.Roles.Tracker;
using ProjetMogus.Features.Roles.PortalMaker;
using ProjetMogus.Features.Roles.Thief;
using ProjetMogus.Features.Roles.Trapper;
using ProjetMogus.Features.Roles.Trickster;
using ProjetMogus.Features.Roles.Undertaker;
using ProjetMogus.Features.Roles.Vulture;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Options « Rôle de l'hôte » et « Rôle forcé d'un joueur de test » : dans une partie locale
/// avec joueurs de test, l'hôte et un joueur de test au choix reçoivent le camp ou le rôle
/// choisi. Le tirage du jeu n'est pas refait : on retient toutes ses attributions le temps
/// qu'il les annonce, <see cref="ForcedRoles"/> échange ce qu'il faut, puis on les applique.
/// Sans joueurs de test ou hors partie locale, rien ne change.
/// </summary>
[HarmonyPatch]
public static class HostRolePatches
{
    // Non nul seulement pendant que le jeu attribue les rôles de début de partie.
    private static List<(ForcedRoleRequest Request, HostTestRole Wanted)>? _requests;
    // Attributions annoncées par le jeu, retenues jusqu'à la fin du tirage.
    private static readonly List<(int PlayerId, int Role)> Draw = new();
    private static bool _canOverrideRole;
    // Vrai pendant nos propres attributions, pour ne pas les intercepter à leur tour.
    private static bool _applying;

    // En premier : MiraAPI attribue lui-même les rôles dans son propre préfixe de SelectRoles
    // (SelectRolesPatch) ; il faut être prêt à retenir ses attributions avant qu'il commence.
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
    public static void BeforeSelectRoles()
    {
        _requests = null;
        Draw.Clear();
        try
        {
            if (!TestPlayerSpawner.IsLocalHost || !TestPlayerSpawner.HasTestPlayers()) return;

            // Réglage « Surprise » : tout le monde est imposteur, aucun rôle n'est forcé.
            if (Surprise.SurpriseMode.IsOn())
            {
                ProjetMogusPlugin.Logger.LogInfo("Rôles forcés en partie de test : ignorés, le réglage « Surprise » est coché.");
                return;
            }

            var options = OptionGroupSingleton<TestPlayerOptions>.Instance;
            var requests = new List<(ForcedRoleRequest Request, HostTestRole Wanted)>();

            var host = PlayerControl.LocalPlayer;
            if (host != null && options.HostRole != HostTestRole.Random)
            {
                requests.Add((MakeRequest(host.PlayerId, options.HostRole, "l'hôte"), options.HostRole));
            }

            var number = (int)MathF.Round(options.TestRolePlayer);
            var target = TestPlayerSpawner.TestPlayerNumber(number);
            var targetExists = target != null && target.Data != null;
            var decision = ForcedRoles.DecideTestPlayer(
                options.ForceTestRole, options.TestRole == HostTestRole.Random, targetExists);
            if (decision == TestPlayerForcing.Forced)
            {
                requests.Add((MakeRequest(target!.PlayerId, options.TestRole, target.Data!.PlayerName), options.TestRole));
            }
            else
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Rôle forcé d'un joueur de test (n° {number}) : {ForcedRoles.Explain(decision)}.");
            }

            if (requests.Count > 0) _requests = requests;
        }
        catch (Exception exception)
        {
            _requests = null;
            ProjetMogusPlugin.Logger.LogError($"Rôles forcés en partie de test : préparation impossible : {exception}");
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetRole))]
    public static bool BeforeRpcSetRole(PlayerControl __instance, RoleTypes roleType, bool canOverrideRole)
    {
        if (_requests == null || _applying) return true;

        Draw.Add((__instance.PlayerId, (int)roleType));
        _canOverrideRole = canOverrideRole;
        return false;
    }

    // En premier parmi ce qui suit le tirage : MiraAPI attribue ensuite les modificateurs, qui
    // regardent le rôle de chacun, et le journal des rôles (RoleJournal) passe en tout dernier.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
    public static void AfterSelectRoles()
    {
        var requests = _requests;
        _requests = null;
        if (requests == null) return;

        var journal = new List<string>();
        List<(int PlayerId, int Role)> final;
        try
        {
            var list = new List<ForcedRoleRequest>();
            foreach (var (request, _) in requests) list.Add(request);
            final = ForcedRoles.Resolve(
                Draw, list, role => IsImpostor((RoleTypes)role), (int)RoleTypes.Crewmate, (int)RoleTypes.Impostor, journal);
        }
        catch (Exception exception)
        {
            // Quoi qu'il arrive, chacun doit recevoir un rôle : on applique le tirage tel quel.
            ProjetMogusPlugin.Logger.LogError($"Rôles forcés en partie de test : échange impossible, tirage du jeu appliqué tel quel : {exception}");
            final = new List<(int PlayerId, int Role)>(Draw);
        }

        Apply(final, _canOverrideRole);
        Draw.Clear();

        var wanted = new List<string>();
        foreach (var (request, role) in requests)
        {
            var info = GameData.Instance != null ? GameData.Instance.GetPlayerById((byte)request.PlayerId) : null;
            var obtained = info != null ? RoleJournal.NameOf(info.RoleType) : "inconnu";
            var wantedText = request.ExactRole.HasValue
                ? $"rôle voulu {RoleJournal.NameOf((RoleTypes)request.ExactRole.Value)} (n° {request.ExactRole.Value})"
                : $"camp voulu {(role == HostTestRole.Impostor ? "imposteur" : "équipier")}";
            wanted.Add($"{request.Label} : {wantedText}, rôle obtenu {obtained}");
        }

        ProjetMogusPlugin.Logger.LogInfo(
            "Rôles forcés en partie de test :\n  " + string.Join("\n  ", wanted) +
            (final.Count == 0
                ? "\n  le jeu n'a annoncé aucune attribution pendant le tirage : rien n'a pu être échangé"
                : "\n  détail : " + string.Join("\n  détail : ", journal)));
    }

    /// <summary>
    /// Demandes de l'outil de test pour le tirage en cours (vide hors tirage ou sans demande),
    /// dans l'ordre où elles sont servies. Le tirage par camp (RoleDistributionPatches) les
    /// place avant de tirer ; l'échange fait après coup n'a alors plus rien à changer.
    /// </summary>
    public static List<ForcedRoleRequest> PendingRequests()
    {
        var list = new List<ForcedRoleRequest>();
        if (_requests != null)
        {
            foreach (var (request, _) in _requests) list.Add(request);
        }

        return list;
    }

    private static ForcedRoleRequest MakeRequest(int playerId, HostTestRole wanted, string label)
    {
        var exact = ExactRoleOf(wanted);
        var wantImpostor = exact.HasValue ? exact.Value.Impostor : wanted == HostTestRole.Impostor;
        return new ForcedRoleRequest(playerId, wantImpostor, exact?.Role, label);
    }

    private static void Apply(List<(int PlayerId, int Role)> assignments, bool canOverrideRole)
    {
        _applying = true;
        try
        {
            foreach (var (playerId, role) in assignments)
            {
                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById((byte)playerId) : null;
                var player = info != null ? info.Object : null;
                if (player == null)
                {
                    ProjetMogusPlugin.Logger.LogWarning($"Rôles forcés en partie de test : joueur {playerId} introuvable, rôle {(RoleTypes)role} non attribué.");
                    continue;
                }

                player.RpcSetRole((RoleTypes)role, canOverrideRole);
            }
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>
    /// Rôle précis du mod demandé par l'option, avec son camp ; nul pour « aléatoire »,
    /// « imposteur » et « équipier », qui ne fixent qu'un camp.
    /// </summary>
    private static (int Role, bool Impostor)? ExactRoleOf(HostTestRole wanted) => wanted switch
    {
        HostTestRole.Sheriff => (RoleId.Get<SheriffRole>(), false),
        // Le Bouffon est neutre, mais il prend une place d'équipier dans le tirage.
        HostTestRole.Jester => (RoleId.Get<JesterRole>(), false),
        HostTestRole.Mayor => (RoleId.Get<MayorRole>(), false),
        HostTestRole.Ninja => (RoleId.Get<NinjaRole>(), true),
        HostTestRole.Engineer => (RoleId.Get<ModEngineerRole>(), false),
        HostTestRole.BountyHunter => (RoleId.Get<BountyHunterRole>(), true),
        HostTestRole.Medic => (RoleId.Get<MedicRole>(), false),
        // Neutre comme le Bouffon : une place d'équipier dans le tirage.
        HostTestRole.Arsonist => (RoleId.Get<ArsonistRole>(), false),
        HostTestRole.EvilGuesser => (RoleId.Get<EvilGuesserRole>(), true),
        HostTestRole.Tracker => (RoleId.Get<ModTrackerRole>(), false),
        HostTestRole.Detective => (RoleId.Get<ModDetectiveRole>(), false),
        HostTestRole.Swapper => (RoleId.Get<SwapperRole>(), false),
        HostTestRole.Morphling => (RoleId.Get<MorphlingRole>(), true),
        HostTestRole.Medium => (RoleId.Get<MediumRole>(), false),
        HostTestRole.Trapper => (RoleId.Get<TrapperRole>(), false),
        // Neutre comme le Bouffon : une place d'équipier dans le tirage.
        HostTestRole.Thief => (RoleId.Get<ThiefRole>(), false),
        HostTestRole.PortalMaker => (RoleId.Get<PortalMakerRole>(), false),
        HostTestRole.Trickster => (RoleId.Get<TricksterRole>(), true),
        HostTestRole.Lighter => (RoleId.Get<LighterRole>(), false),
        HostTestRole.NiceGuesser => (RoleId.Get<NiceGuesserRole>(), false),
        HostTestRole.Deputy => (RoleId.Get<DeputyRole>(), false),
        HostTestRole.Undertaker => (RoleId.Get<UndertakerRole>(), true),
        HostTestRole.Bomber => (RoleId.Get<BomberRole>(), true),
        // Neutre comme le Bouffon : une place d'équipier dans le tirage.
        HostTestRole.Vulture => (RoleId.Get<VultureRole>(), false),
        _ => null,
    };

    /// <summary>
    /// Rôles précis que l'outil de test donne dans cette partie (hôte, joueur de test forcé),
    /// même réglés à 0 dans l'onglet Rôles. Sert au Devin, pour qu'ils soient devinables.
    /// </summary>
    public static List<int> ForcedExactRoles()
    {
        var roles = new List<int>();
        var options = OptionGroupSingleton<TestPlayerOptions>.Instance;
        var host = ExactRoleOf(options.HostRole);
        if (host.HasValue) roles.Add(host.Value.Role);

        var test = options.ForceTestRole ? ExactRoleOf(options.TestRole) : null;
        if (test.HasValue) roles.Add(test.Value.Role);
        return roles;
    }

    /// <summary>Camp d'un rôle, y compris pour les rôles ajoutés par des mods.</summary>
    private static bool IsImpostor(RoleTypes role)
    {
        try
        {
            var behaviour = RoleManager.Instance != null ? RoleManager.Instance.GetRole(role) : null;
            if (behaviour != null) return behaviour.TeamType == RoleTeamTypes.Impostor;
        }
        catch (Exception)
        {
            // Rôle inconnu du gestionnaire : on retombe sur la règle du jeu de base.
        }

        return RoleManager.IsImpostorRole(role);
    }
}
