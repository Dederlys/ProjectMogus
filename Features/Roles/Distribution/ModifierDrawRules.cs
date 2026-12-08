using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>Modificateur qui peut sortir au tirage, avec ses réglages de l'onglet Modificateurs.</summary>
/// <param name="Name">Nom lisible, pour le journal.</param>
/// <param name="Amount">Nombre réglé : autant d'exemplaires possibles dans la partie.</param>
/// <param name="Chance">Probabilité réglée de chaque exemplaire, de 0 à 100.</param>
public readonly record struct DrawableModifier(string Name, int Amount, int Chance);

/// <summary>
/// Tirage des modificateurs : un seul par joueur (<see cref="OneModifierRule"/>), et un partage
/// équitable entre eux (<see cref="FairRounds"/>). MiraAPI donnait tous les exemplaires d'un
/// modificateur avant de passer au suivant : réglé sur 15, le premier prenait toute la partie.
/// </summary>
/// <remarks>Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.</remarks>
public static class ModifierDrawRules
{
    /// <summary>Tire qui reçoit quel modificateur.</summary>
    /// <param name="modifiers">Modificateurs du jeu ; un nombre ou une chance nuls ne sortent jamais.</param>
    /// <param name="players">Joueurs de la partie.</param>
    /// <param name="canReceive">Vrai si ce modificateur (rang) peut aller à ce joueur.</param>
    /// <param name="next">Hasard : entier de 0 à n exclu.</param>
    /// <param name="journal">Reçoit ce qui a été décidé, et pourquoi.</param>
    /// <returns>Joueur et rang du modificateur, au plus un par joueur.</returns>
    public static List<(int Player, int Modifier)> Draw(
        IReadOnlyList<DrawableModifier> modifiers,
        IReadOnlyList<int> players,
        Func<int, int, bool> canReceive,
        Func<int, int> next,
        List<string> journal)
    {
        // 1. Chaque exemplaire joue sa chance, comme chez MiraAPI : pas plus d'essais que de joueurs possibles.
        var copies = new int[modifiers.Count];
        for (var index = 0; index < modifiers.Count; index++)
        {
            var modifier = modifiers[index];
            if (modifier.Amount <= 0 || modifier.Chance <= 0)
            {
                journal.Add($"{modifier.Name} : nombre {modifier.Amount}, chance {modifier.Chance} % : jamais tiré");
                continue;
            }

            var tries = Math.Min(modifier.Amount, players.Count(player => canReceive(index, player)));
            for (var i = 0; i < tries; i++)
            {
                if (next(100) < modifier.Chance) copies[index]++;
            }

            journal.Add($"{modifier.Name} : nombre {modifier.Amount}, chance {modifier.Chance} % : {copies[index]} exemplaire(s) sur {tries} essai(s)");
        }

        // 2. Par tours : un de chaque, puis un deuxième de chaque... Dans un tour, ceux à 100 % d'abord.
        var given = new List<(int Player, int Modifier)>();
        var free = players.Distinct().ToList();
        var left = new int[modifiers.Count];
        foreach (var index in FairRounds.Order(copies, option => modifiers[option].Chance >= RoleDistributionRules.GuaranteedChance, next))
        {
            var candidates = free.Where(player => canReceive(index, player)).ToList();
            if (candidates.Count == 0)
            {
                left[index]++;
                continue;
            }

            var chosen = candidates[next(candidates.Count)];
            free.Remove(chosen);
            given.Add((chosen, index));
        }

        var shares = Enumerable.Range(0, modifiers.Count).Where(index => copies[index] > 0)
            .Select(index => $"{modifiers[index].Name} {copies[index] - left[index]}" + (left[index] > 0 ? $" (et {left[index]} sans place)" : ""))
            .ToList();
        journal.Add("Partage par tours, un exemplaire de chaque à la fois : " + (shares.Count > 0 ? string.Join(", ", shares) : "rien à donner"));
        return given;
    }
}
