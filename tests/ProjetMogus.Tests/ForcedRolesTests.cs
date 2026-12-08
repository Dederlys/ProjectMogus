using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Features.TestPlayers;

namespace ProjetMogus.Tests;

/// <summary>Rôles forcés en partie de test : les joueurs visés sont servis, le tirage du jeu est respecté.</summary>
public static class ForcedRolesTests
{
    private const int Host = 0;
    private const int Test1 = 1;
    private const int Crewmate = 0;
    private const int Impostor = 1;
    private const int Engineer = 3;
    private const int Shapeshifter = 5;
    // Rôles du mod, de numéros quelconques hors de ceux du jeu.
    private const int Sheriff = 100;
    private const int Jester = 101;
    private const int Mayor = 102;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Rôles forcés : camp voulu, tous les ordres, chacun a un rôle et le tirage est conservé", CampEveryOrder));
        tests.Add(("Rôles forcés : personne d'autre dans le camp voulu, le joueur garde son rôle", NoOneToSwapWith));
        tests.Add(("Rôles forcés : le rôle précis déjà tiré est échangé, aucun rôle ne disparaît (cas du 3 décembre)", ExactRoleSwapsWithItsHolder));
        tests.Add(("Rôles forcés : rôle précis que personne n'a tiré, un rôle de base est sacrifié", ExactRoleNotDrawnReplacesABaseRole));
        tests.Add(("Rôles forcés : rôle précis non tiré, joueur tiré imposteur, le nombre d'imposteurs est conservé", ExactRoleNotDrawnKeepsImpostorCount));
        tests.Add(("Rôles forcés : deux joueurs visés, le second ne reprend pas le rôle du premier", TwoRequestsDoNotCollide));
        tests.Add(("Rôles forcés : deux imposteurs voulus, un seul tiré : l'hôte passe d'abord", OnlyOneImpostorToShare));
        tests.Add(("Rôles forcés : joueur de test forcé seulement si la case est cochée, le rôle réglé et le joueur présent", TestPlayerForcingDecision));
    }

    private static void TestPlayerForcingDecision()
    {
        Check.Equal(TestPlayerForcing.Forced, ForcedRoles.DecideTestPlayer(enabled: true, roleIsRandom: false, playerExists: true), "Case cochée, rôle réglé, joueur présent");
        Check.Equal(TestPlayerForcing.Disabled, ForcedRoles.DecideTestPlayer(enabled: false, roleIsRandom: false, playerExists: true), "Case décochée : rien, même avec un rôle et un numéro réglés");
        Check.Equal(TestPlayerForcing.Disabled, ForcedRoles.DecideTestPlayer(enabled: false, roleIsRandom: false, playerExists: false), "Case décochée, numéro sans joueur : rien, sans alerte");
        Check.Equal(TestPlayerForcing.RandomRole, ForcedRoles.DecideTestPlayer(enabled: true, roleIsRandom: true, playerExists: true), "Rôle « Aléatoire »");
        Check.Equal(TestPlayerForcing.NoSuchPlayer, ForcedRoles.DecideTestPlayer(enabled: true, roleIsRandom: false, playerExists: false), "Numéro sans joueur");
    }

    private static void CampEveryOrder()
    {
        var players = new[] { 0, 1, 2, 3 };
        foreach (var wantImpostor in new[] { true, false })
        {
            foreach (var order in Permutations(players))
            {
                var draw = order.Select((player, index) => (player, index == 0 ? Shapeshifter : index == 1 ? Engineer : Crewmate)).ToList();
                var roles = Run(draw, new ForcedRoleRequest(Host, wantImpostor, null, "l'hôte"));

                Check.Equal(4, roles.Count, "Nombre de joueurs avec un rôle");
                Check.Equal(wantImpostor, roles[Host] == Shapeshifter, "Camp de l'hôte");
                Check.True(SameRoles(draw, roles), "Les rôles distribués sont ceux du tirage.");
            }
        }
    }

    private static void NoOneToSwapWith()
    {
        var roles = Run(new List<(int, int)> { (Host, Crewmate), (1, Crewmate) }, new ForcedRoleRequest(Host, true, null, "l'hôte"));
        Check.Equal(Crewmate, roles[Host], "Rôle de l'hôte");
        Check.Equal(Crewmate, roles[1], "Rôle du joueur 1");
    }

    private static void ExactRoleSwapsWithItsHolder()
    {
        // Réglé : un Bouffon, un Shérif, un Maire, un imposteur ; l'hôte veut le Maire.
        foreach (var order in Permutations(new[] { 0, 1, 2, 3 }))
        {
            var kinds = new[] { Impostor, Sheriff, Mayor, Jester };
            var draw = order.Select((player, index) => (player, kinds[index])).ToList();
            var roles = Run(draw, new ForcedRoleRequest(Host, false, Mayor, "l'hôte"));

            Check.Equal(Mayor, roles[Host], "Rôle de l'hôte");
            Check.True(SameRoles(draw, roles), "Un Bouffon, un Shérif, un Maire et un imposteur, comme tirés.");
        }
    }

    private static void ExactRoleNotDrawnReplacesABaseRole()
    {
        // L'hôte tire Ingénieur, personne n'est Shérif : l'Ingénieur va à un équipier de base.
        var draw = new List<(int, int)> { (1, Impostor), (Host, Engineer), (2, Crewmate), (3, Crewmate) };
        var roles = Run(draw, new ForcedRoleRequest(Host, false, Sheriff, "l'hôte"));

        Check.Equal(Sheriff, roles[Host], "Rôle de l'hôte");
        Check.Equal(1, roles.Values.Count(role => role == Engineer), "L'Ingénieur tiré est conservé");
        Check.Equal(1, roles.Values.Count(role => role == Crewmate), "Un seul équipier de base sacrifié");
        Check.Equal(1, roles.Values.Count(role => role == Impostor), "Nombre d'imposteurs");
    }

    private static void ExactRoleNotDrawnKeepsImpostorCount()
    {
        foreach (var order in Permutations(new[] { 0, 1, 2, 3 }))
        {
            var draw = order.Select((player, index) => (player, index == 0 ? Impostor : Crewmate)).ToList();
            var roles = Run(draw, new ForcedRoleRequest(Host, false, Sheriff, "l'hôte"));

            Check.Equal(Sheriff, roles[Host], "Rôle de l'hôte");
            Check.Equal(1, roles.Values.Count(role => role == Impostor), "Nombre d'imposteurs");
            Check.Equal(1, roles.Values.Count(role => role == Sheriff), "Nombre de Shérifs");
        }
    }

    private static void TwoRequestsDoNotCollide()
    {
        foreach (var order in Permutations(new[] { 0, 1, 2, 3 }))
        {
            var kinds = new[] { Impostor, Sheriff, Mayor, Jester };
            var draw = order.Select((player, index) => (player, kinds[index])).ToList();
            var roles = Run(
                draw,
                new ForcedRoleRequest(Host, false, Sheriff, "l'hôte"),
                new ForcedRoleRequest(Test1, false, Jester, "Test 1"));

            Check.Equal(Sheriff, roles[Host], "Rôle de l'hôte");
            Check.Equal(Jester, roles[Test1], "Rôle de Test 1");
            Check.True(SameRoles(draw, roles), "Les rôles distribués sont ceux du tirage.");
        }
    }

    private static void OnlyOneImpostorToShare()
    {
        foreach (var order in Permutations(new[] { 0, 1, 2, 3 }))
        {
            var draw = order.Select((player, index) => (player, index == 0 ? Impostor : Crewmate)).ToList();
            var roles = Run(
                draw,
                new ForcedRoleRequest(Host, true, null, "l'hôte"),
                new ForcedRoleRequest(Test1, true, null, "Test 1"));

            Check.Equal(Impostor, roles[Host], "Rôle de l'hôte");
            Check.Equal(Crewmate, roles[Test1], "Rôle de Test 1, faute d'un second imposteur");
        }
    }

    private static Dictionary<int, int> Run(List<(int Player, int Role)> draw, params ForcedRoleRequest[] requests)
    {
        var final = ForcedRoles.Resolve(
            draw, requests, role => role is Impostor or Shapeshifter, Crewmate, Impostor, new List<string>());

        var roles = new Dictionary<int, int>();
        foreach (var (player, role) in final)
        {
            Check.True(!roles.ContainsKey(player), $"Le joueur {player} reçoit deux rôles.");
            roles[player] = role;
        }

        Check.Equal(draw.Count, roles.Count, "Nombre de joueurs avec un rôle");
        return roles;
    }

    private static bool SameRoles(List<(int Player, int Role)> draw, Dictionary<int, int> roles) =>
        draw.Select(entry => entry.Role).OrderBy(role => role).SequenceEqual(roles.Values.OrderBy(role => role));

    private static IEnumerable<int[]> Permutations(int[] items)
    {
        if (items.Length <= 1)
        {
            yield return items;
            yield break;
        }

        for (var i = 0; i < items.Length; i++)
        {
            var rest = items.Where((_, index) => index != i).ToArray();
            foreach (var tail in Permutations(rest))
            {
                yield return new[] { items[i] }.Concat(tail).ToArray();
            }
        }
    }
}
