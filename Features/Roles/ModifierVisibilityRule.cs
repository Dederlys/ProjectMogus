namespace ProjetMogus.Features.Roles;

/// <summary>
/// Un joueur ne voit pas son modificateur dans le bouton « Modificateurs », sauf en partie de test
/// (demande de l'utilisateur, 8 décembre 2026). Les Amoureux ne passent pas par ce bouton.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class ModifierVisibilityRule
{
    /// <summary>Vrai en partie de test : hôte d'une partie locale, avec des joueurs de test présents.</summary>
    public static bool ShowsOwnModifier(bool localHost, bool hasTestPlayers) => localHost && hasTestPlayers;

    /// <summary>La raison en clair, pour le journal.</summary>
    public static string Explain(bool localHost, bool hasTestPlayers)
    {
        if (!localHost) return "caché : pas l'hôte d'une partie locale";
        return hasTestPlayers ? "montré : partie de test" : "caché : aucun joueur de test";
    }
}
