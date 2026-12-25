namespace ProjetMogus.Features.Roles;

/// <summary>
/// Délai des boutons du mod au début d'une partie, aligné sur Better Other Roles (demande de
/// l'utilisateur du 25 décembre 2026, après relevé du dépôt EnoPM/BetterOtherRoles).
/// </summary>
/// <remarks>
/// Là-bas, chaque bouton est créé avec 16,2 s au compteur (`Objects/CustomButton.cs`), qui
/// décomptent dès que le rôle est donné, intro comprise : le bouton se libère une dizaine de
/// secondes après l'intro, comme le bouton Tuer du jeu (10 s). Le Ninja et le Pyromane ont un
/// réglage « premier délai », posé au lancement de la partie (`HudManager.OnGameStart`), donc
/// lui aussi entamé par l'intro. Le bouton « Désamorcer » part à zéro.
/// Jusqu'à la 0.1.16, nos boutons partaient sur leur délai entier après l'intro (30 s pour la
/// plupart) : le relevé d'alors était faux.
/// MiraAPI ne donne son premier délai à un bouton qu'à la création de l'interface (l'arrivée
/// dans le salon), puis remet les délais à chaque réunion : sans ce code, un bouton garde au
/// début d'une partie ce qui restait de la partie d'avant (vu le 13 décembre 2026).
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </remarks>
public static class ButtonStartRules
{
    /// <summary>Délai d'un bouton après l'intro : celui du bouton Tuer du jeu au début d'une partie.</summary>
    public const float AfterIntroSeconds = 10f;

    /// <summary>Compteur d'un bouton à sa création dans Better Other Roles.</summary>
    public const float OriginalStartSeconds = 16.2f;

    /// <summary>
    /// Part de l'intro dans ce compteur : ce qu'elle retire aussi à un « premier délai ».
    /// Déduit des deux nombres ci-dessus, pas mesuré en jeu.
    /// </summary>
    public const float IntroSeconds = OriginalStartSeconds - AfterIntroSeconds;

    /// <summary>
    /// Vrai si cette reprise de manche est un début de partie : les boutons partent alors sur
    /// leur premier délai. Après une réunion, MiraAPI remet lui-même les délais.
    /// </summary>
    public static bool SetsFirstCooldowns(bool roundStartedByIntro) => roundStartedByIntro;

    /// <summary>
    /// Délai de départ d'un bouton, posé à la fin de l'intro. Un bouton ordinaire : dix secondes,
    /// quel que soit son délai réglé (même nul, comme le bouclier du Médecin). Un bouton qui a
    /// son propre premier délai (<see cref="IOwnFirstCooldown"/>) : ce délai, moins la part de
    /// l'intro, jamais négatif ; zéro reste zéro (outils, « Désamorcer »).
    /// </summary>
    public static float FirstTimer(bool hasOwnFirstCooldown, float ownFirstCooldown)
    {
        if (!hasOwnFirstCooldown) return AfterIntroSeconds;

        var left = ownFirstCooldown - IntroSeconds;
        return left > 0f ? left : 0f;
    }
}

/// <summary>
/// Marque un bouton qui a son propre premier délai (son <c>InitialCooldown</c>), au lieu des dix
/// secondes communes : « premier délai » réglable du Ninja et du Pyromane, ou zéro pour un
/// outil et pour « Désamorcer ».
/// </summary>
public interface IOwnFirstCooldown
{
}
