namespace ProjetMogus.Features.Roles.Sheriff;

/// <summary>Camp d'un joueur, tel que le Shérif le distingue.</summary>
public enum ShotTargetTeam
{
    Crewmate,
    Impostor,
    Neutral,
}

/// <summary>Ce qui arrive quand le Shérif tire.</summary>
public enum SheriffShotResult
{
    /// <summary>Le tir est juste : la cible meurt.</summary>
    TargetDies,

    /// <summary>Le tir est fautif : le Shérif meurt, la cible survit.</summary>
    SheriffDies,
}

/// <summary>
/// Règle du tir du Shérif, d'après Better Other Roles (voir docs/regles-roles-bor.md) : un
/// imposteur meurt toujours ; un neutre meurt seulement si l'option le permet ; dans tous les
/// autres cas c'est le Shérif qui meurt, et la cible survit. Logique pure, sans dépendance au
/// jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class SheriffShot
{
    public static SheriffShotResult Resolve(ShotTargetTeam target, bool canKillNeutrals) => target switch
    {
        ShotTargetTeam.Impostor => SheriffShotResult.TargetDies,
        ShotTargetTeam.Neutral when canKillNeutrals => SheriffShotResult.TargetDies,
        _ => SheriffShotResult.SheriffDies,
    };

    /// <summary>La raison du résultat, pour le journal.</summary>
    public static string Explain(ShotTargetTeam target, bool canKillNeutrals) => target switch
    {
        ShotTargetTeam.Impostor => "la cible est un imposteur : elle meurt",
        ShotTargetTeam.Neutral when canKillNeutrals => "la cible est neutre et l'option « peut tuer les neutres » est active : elle meurt",
        ShotTargetTeam.Neutral => "la cible est neutre mais l'option « peut tuer les neutres » est coupée : le Shérif meurt, la cible survit",
        _ => "la cible est un équipier : le Shérif meurt, la cible survit",
    };
}
