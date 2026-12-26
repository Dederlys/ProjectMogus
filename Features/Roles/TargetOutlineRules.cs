namespace ProjetMogus.Features.Roles;

/// <summary>
/// Contour de la cible d'un bouton de rôle (Tirer, Traquer, Menotter, Voler...) : quand il se
/// dessine et quand le bouton lâche sa cible. Demande de l'utilisateur du 26 décembre 2026 : le
/// contour ne doit pas rester sur la cible quand le joueur meurt.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class TargetOutlineRules
{
    /// <summary>
    /// Vrai si le contour se dessine : le bouton le demande et le joueur local est vivant. Un
    /// mort garde son rôle quelques instants, le temps que le jeu lui donne son rôle de fantôme :
    /// pendant ce temps, MiraAPI demande encore le contour du joueur le plus proche.
    /// </summary>
    public static bool Shows(bool wanted, bool localAlive) => wanted && localAlive;

    /// <summary>
    /// Vrai si le bouton lâche sa cible et efface son contour : il ne sert plus au joueur local
    /// (mort devenu fantôme, rôle volé ou changé) et vise encore quelqu'un. MiraAPI ne met plus
    /// à jour un bouton qui ne sert plus : sans cela, le dernier contour posé resterait.
    /// </summary>
    public static bool ReleasesTarget(bool buttonEnabled, bool hasTarget) => !buttonEnabled && hasTarget;
}
