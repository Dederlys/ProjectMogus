namespace ProjetMogus.Features.Misc;

/// <summary>
/// Règle de l'option « Familiers des morts cachés aux vivants ». Logique pure, sans
/// dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class DeadPetRule
{
    /// <summary>
    /// Vrai si le familier doit être caché à l'écran de ce joueur : option active, le joueur
    /// qui regarde est vivant, le propriétaire du familier est mort et une réunion a eu lieu
    /// depuis sa mort. Jusqu'à cette réunion le familier reste sur place, comme dans le jeu
    /// d'origine. Un fantôme voit tout.
    /// </summary>
    public static bool IsHidden(bool optionEnabled, bool viewerIsDead, bool ownerIsDead, bool meetingSinceDeath) =>
        optionEnabled && !viewerIsDead && ownerIsDead && meetingSinceDeath;

    /// <summary>
    /// Vrai si ce familier est celui d'un mort : le jeu ne relie plus à son joueur le familier
    /// resté sur place après un meurtre, et celui qui suit un fantôme a un propriétaire mort.
    /// Celui d'un joueur vivant a toujours un propriétaire vivant.
    /// </summary>
    public static bool BelongsToDead(bool hasOwner, bool ownerIsDead) => !hasOwner || ownerIsDead;
}
