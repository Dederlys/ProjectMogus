namespace ProjetMogus.Features.Roles;

/// <summary>
/// Un seul modificateur par joueur (demande de l'utilisateur, 7 décembre 2026 ; même règle dans
/// Better Other Roles). Les Amoureux comptent comme un modificateur et sont tirés les premiers.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class OneModifierRule
{
    /// <summary>Vrai si ce joueur peut recevoir un modificateur au tirage : il n'en a aucun et n'est pas amoureux.</summary>
    public static bool CanReceive(bool hasModifier, bool isLover) => !hasModifier && !isLover;
}
