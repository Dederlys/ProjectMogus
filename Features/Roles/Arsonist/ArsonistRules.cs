using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>État d'un joueur dans le bandeau du Pyromane.</summary>
public enum DouseIconState
{
    /// <summary>Arrosé : luminosité normale.</summary>
    Doused,

    /// <summary>Pas encore arrosé : luminosité atténuée.</summary>
    NotDoused,

    /// <summary>Mort ou parti, tel que le Pyromane le sait : tout noir.</summary>
    Dead,
}

/// <summary>
/// Règles du Pyromane, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il arrose
/// les joueurs un par un en restant près d'eux, et gagne seul en allumant le feu une fois tous
/// les autres vivants arrosés.
/// L'allumage se décide sur l'état réel des joueurs : un joueur mort en pleine manche ne
/// bloque plus, même si le Pyromane ne sait pas encore qu'il est mort. Le bandeau, lui, ne
/// montre les morts qu'à partir de la réunion.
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
    public static int Remaining(IReadOnlyList<int> livingOthers, ICollection<int> doused)
    {
        // Par rang et non par « foreach » : demandé à chaque image, sans objet créé pour le parcours.
        var remaining = 0;
        for (var index = 0; index < livingOthers.Count; index++)
        {
            if (!doused.Contains(livingOthers[index])) remaining++;
        }

        return remaining;
    }

    /// <summary>
    /// Vrai si le Pyromane peut allumer le feu : tous les autres joueurs vivants sont arrosés.
    /// Les morts et les joueurs partis ne comptent pas (comme s'ils étaient arrosés).
    /// </summary>
    public static bool CanIgnite(IReadOnlyList<int> livingOthers, ICollection<int> doused) =>
        Remaining(livingOthers, doused) == 0;

    /// <summary>
    /// Vrai si le bandeau du Pyromane reprend la liste des morts à cette image : pendant une
    /// réunion ou l'écran d'élimination, et à la première image qui suit (le joueur éliminé
    /// n'est marqué mort qu'à la fin de l'écran d'élimination). En pleine manche, la liste reste
    /// figée : un meurtre ne se voit qu'à la réunion suivante, comme pour les autres joueurs.
    /// </summary>
    public static bool RefreshesKnownDead(bool inMeetingOrExile, bool wasInMeetingOrExile) =>
        inMeetingOrExile || wasInMeetingOrExile;

    /// <summary>
    /// État d'un joueur dans le bandeau du Pyromane. Le mort passe avant l'arrosé : un mort connu
    /// est noir même s'il était arrosé. Un joueur parti compte comme mort tout de suite : son départ est annoncé à tous.
    /// </summary>
    public static DouseIconState IconState(bool knownDead, bool disconnected, bool doused) =>
        knownDead || disconnected ? DouseIconState.Dead : doused ? DouseIconState.Doused : DouseIconState.NotDoused;

    /// <summary>
    /// Luminosité d'un personnage du bandeau (1 : normale). Un mort est tout noir : à 0,15, il se
    /// confondait avec un non-arrosé (demande de l'utilisateur le 12 décembre 2026 ; sa couleur
    /// ne se lit plus, ce qui est accepté).
    /// </summary>
    public static float Brightness(DouseIconState state) => state switch
    {
        DouseIconState.Doused => 1f,
        DouseIconState.NotDoused => 0.5f,
        _ => 0f,
    };

    /// <summary>Délai du bouton après un arrosage réussi : aucun si tout le monde est arrosé, pour allumer aussitôt.</summary>
    public static float CooldownAfterDouse(bool everyoneDoused, float cooldown) => everyoneDoused ? 0f : cooldown;

    /// <summary>
    /// Vrai si l'annonce de victoire reçue de l'hôte est valable : un seul gagnant, et c'est
    /// le Pyromane.
    /// </summary>
    public static bool IsValidWin(int winnerCount, bool winnerIsArsonist) => winnerCount == 1 && winnerIsArsonist;
}
