using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Règles du Pyromane, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il arrose
/// les joueurs un par un en restant près d'eux, et gagne seul en allumant le feu une fois tous
/// les autres vivants arrosés.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class ArsonistRules
{
    /// <summary>Vrai si ce joueur peut être visé pour un arrosage : un autre joueur, vivant, pas déjà arrosé.</summary>
    public static bool CanDouse(bool targetIsAlive, bool alreadyDoused, bool targetIsSelf) =>
        targetIsAlive && !alreadyDoused && !targetIsSelf;

    /// <summary>
    /// Vrai si l'arrosage en cours continue : la cible est toujours à portée et vivante, et
    /// aucune réunion n'a commencé. Sinon il est annulé et le bouton redevient utilisable.
    /// </summary>
    public static bool DouseContinues(bool targetInRange, bool targetIsAlive, bool inMeeting) =>
        targetInRange && targetIsAlive && !inMeeting;

    /// <summary>Joueurs vivants (hors Pyromane) qui restent à arroser.</summary>
    public static int Remaining(IEnumerable<int> livingOthers, ICollection<int> doused)
    {
        var remaining = 0;
        foreach (var player in livingOthers)
        {
            if (!doused.Contains(player)) remaining++;
        }

        return remaining;
    }

    /// <summary>
    /// Vrai si le Pyromane peut allumer le feu : tous les autres joueurs vivants sont arrosés.
    /// Les morts et les joueurs partis ne comptent pas (comme s'ils étaient arrosés).
    /// </summary>
    public static bool CanIgnite(IEnumerable<int> livingOthers, ICollection<int> doused) =>
        Remaining(livingOthers, doused) == 0;

    /// <summary>Délai du bouton après un arrosage réussi : aucun si tout le monde est arrosé, pour allumer aussitôt.</summary>
    public static float CooldownAfterDouse(bool everyoneDoused, float cooldown) => everyoneDoused ? 0f : cooldown;

    /// <summary>
    /// Vrai si l'annonce de victoire reçue de l'hôte est valable : un seul gagnant, et c'est
    /// le Pyromane.
    /// </summary>
    public static bool IsValidWin(int winnerCount, bool winnerIsArsonist) => winnerCount == 1 && winnerIsArsonist;
}
