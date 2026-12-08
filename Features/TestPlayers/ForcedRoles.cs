using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>Ce qu'on veut pour un joueur : un camp, et au besoin un rôle précis de ce camp.</summary>
/// <param name="PlayerId">Joueur visé.</param>
/// <param name="WantImpostor">Vrai pour le camp des imposteurs, faux pour celui des équipiers.</param>
/// <param name="ExactRole">Rôle précis voulu (par exemple le Maire), ou nul pour le camp seul.</param>
/// <param name="Label">Nom du joueur dans le journal (« l'hôte », « Test 1 »).</param>
public readonly record struct ForcedRoleRequest(int PlayerId, bool WantImpostor, int? ExactRole, string Label);

/// <summary>Ce que l'outil fait du réglage « rôle forcé d'un joueur de test ».</summary>
public enum TestPlayerForcing
{
    /// <summary>Le joueur de test reçoit le camp ou le rôle réglé.</summary>
    Forced,

    /// <summary>La case est décochée : aucun joueur de test n'est forcé.</summary>
    Disabled,

    /// <summary>Case cochée, mais le rôle réglé est « Aléatoire ».</summary>
    RandomRole,

    /// <summary>Case cochée, mais aucun joueur de test ne porte ce numéro.</summary>
    NoSuchPlayer,
}

/// <summary>
/// Outil de test : donne à des joueurs visés (l'hôte, un joueur de test) le camp ou le rôle
/// voulu en touchant le moins possible au tirage du jeu. On part du tirage complet et on
/// <b>échange</b> les rôles entre joueurs : le joueur visé prend le rôle voulu à celui qui l'a
/// tiré, qui reçoit le sien en retour. Les rôles distribués restent donc ceux que le jeu a
/// tirés. Un rôle n'est remplacé que si personne n'a tiré le rôle précis demandé (réglé à 0
/// dans l'onglet Rôles) : on sacrifie alors de préférence un rôle de base du même camp.
/// </summary>
/// <remarks>
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests. Les rôles sont
/// des nombres (valeur de RoleTypes côté jeu). Les demandes sont servies dans l'ordre ; un
/// joueur déjà servi ne se fait plus reprendre son rôle.
/// </remarks>
public static class ForcedRoles
{
    /// <summary>Faut-il forcer le rôle d'un joueur de test, d'après les réglages de l'hôte ?</summary>
    /// <param name="enabled">Case « Forcer le rôle d'un joueur de test ».</param>
    /// <param name="roleIsRandom">Le rôle réglé est « Aléatoire ».</param>
    /// <param name="playerExists">Le joueur de test du numéro réglé est dans la partie.</param>
    public static TestPlayerForcing DecideTestPlayer(bool enabled, bool roleIsRandom, bool playerExists)
    {
        if (!enabled) return TestPlayerForcing.Disabled;
        if (roleIsRandom) return TestPlayerForcing.RandomRole;
        return playerExists ? TestPlayerForcing.Forced : TestPlayerForcing.NoSuchPlayer;
    }

    /// <summary>La décision en clair, pour le journal.</summary>
    public static string Explain(TestPlayerForcing decision) => decision switch
    {
        TestPlayerForcing.Forced => "rôle forcé",
        TestPlayerForcing.Disabled => "rien de forcé, la case « Forcer le rôle d'un joueur de test » est décochée",
        TestPlayerForcing.RandomRole => "rien de forcé, le rôle réglé est « Aléatoire »",
        _ => "rien de forcé, il n'y a pas de joueur de test de ce numéro",
    };

    /// <param name="draw">Tirage du jeu : un rôle par joueur, dans l'ordre d'annonce.</param>
    /// <param name="isImpostorRole">Camp d'un rôle : vrai pour un rôle d'imposteur.</param>
    /// <param name="baseCrewmate">Rôle de base des équipiers.</param>
    /// <param name="baseImpostor">Rôle de base des imposteurs.</param>
    /// <param name="journal">Ce qui a été décidé et pourquoi.</param>
    /// <returns>Les attributions finales, dans l'ordre du tirage.</returns>
    public static List<(int PlayerId, int Role)> Resolve(
        IReadOnlyList<(int PlayerId, int Role)> draw,
        IReadOnlyList<ForcedRoleRequest> requests,
        Func<int, bool> isImpostorRole,
        int baseCrewmate,
        int baseImpostor,
        List<string> journal)
    {
        var order = new List<int>();
        var roles = new Dictionary<int, int>();
        foreach (var (player, role) in draw)
        {
            if (!roles.ContainsKey(player)) order.Add(player);
            roles[player] = role;
        }

        var served = new HashSet<int>();
        foreach (var request in requests)
        {
            var target = request.PlayerId;
            if (!roles.TryGetValue(target, out var current))
            {
                journal.Add($"{request.Label} : le jeu ne lui a attribué aucun rôle, rien à faire");
                continue;
            }

            if (request.ExactRole.HasValue)
            {
                ServeExact(request, request.ExactRole.Value, current);
            }
            else if (isImpostorRole(current) == request.WantImpostor)
            {
                journal.Add($"{request.Label} : le jeu lui a lui-même donné un rôle du camp voulu ({current})");
            }
            else if (Find(other => isImpostorRole(roles[other]) == request.WantImpostor, target) is { } giver)
            {
                journal.Add($"{request.Label} : échange avec le joueur {giver}, il prend son rôle {roles[giver]} et lui laisse le rôle {current}");
                Swap(target, giver);
            }
            else
            {
                journal.Add($"{request.Label} : aucun autre joueur n'a de rôle du camp voulu, il garde le rôle {current}");
            }

            served.Add(target);
        }

        var result = new List<(int PlayerId, int Role)>();
        foreach (var player in order) result.Add((player, roles[player]));
        return result;

        void ServeExact(ForcedRoleRequest request, int exact, int current)
        {
            var target = request.PlayerId;
            if (current == exact)
            {
                journal.Add($"{request.Label} : le jeu lui a lui-même donné le rôle voulu ({exact})");
                return;
            }

            if (Find(other => roles[other] == exact, target) is { } holder)
            {
                journal.Add($"{request.Label} : échange avec le joueur {holder}, qui avait tiré le rôle voulu {exact} et reçoit le rôle {current}");
                Swap(target, holder);
                return;
            }

            // Personne n'a tiré ce rôle : il faut remplacer un rôle du même camp. On sacrifie de
            // préférence un rôle de base, pour ne pas faire disparaître un rôle spécial tiré.
            var baseRole = request.WantImpostor ? baseImpostor : baseCrewmate;
            if (isImpostorRole(current) != request.WantImpostor || current != baseRole)
            {
                var giver = Find(other => roles[other] == baseRole, target)
                    ?? (isImpostorRole(current) == request.WantImpostor
                        ? null
                        : Find(other => isImpostorRole(roles[other]) == request.WantImpostor, target));
                if (giver.HasValue)
                {
                    journal.Add($"{request.Label} : personne n'a tiré le rôle {exact} ; échange avec le joueur {giver.Value} (rôle {roles[giver.Value]}), qui reçoit le rôle {current}");
                    Swap(target, giver.Value);
                }
                else if (isImpostorRole(current) != request.WantImpostor)
                {
                    journal.Add($"{request.Label} : personne n'a tiré le rôle {exact} et aucun autre joueur n'a de rôle du camp voulu, il garde le rôle {current}");
                    return;
                }
            }

            journal.Add($"{request.Label} : personne n'a tiré le rôle {exact} ; il le reçoit à la place du rôle {roles[target]}");
            roles[target] = exact;
        }

        // Premier joueur, dans l'ordre du tirage, qui convient et n'a pas déjà été servi.
        int? Find(Func<int, bool> fits, int except)
        {
            foreach (var player in order)
            {
                if (player != except && !served.Contains(player) && fits(player)) return player;
            }

            return null;
        }

        void Swap(int a, int b) => (roles[a], roles[b]) = (roles[b], roles[a]);
    }
}
