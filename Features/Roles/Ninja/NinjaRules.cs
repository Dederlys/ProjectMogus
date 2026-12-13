using System;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>Ce que donne une tentative d'assassinat du Ninja.</summary>
public enum NinjaStrike
{
    /// <summary>Le Ninja se téléporte sur sa cible et la tue.</summary>
    Kill,

    /// <summary>La cible est déjà morte ou partie : rien ne se passe, la marque est perdue.</summary>
    TargetGone,

    /// <summary>
    /// La cible porte le bouclier du Médecin : le coup part et le bouclier l'arrête (éclair, son
    /// de refus chez le Ninja), mais le Ninja ne bouge pas, ne devient pas invisible et ne laisse
    /// aucune trace ; la marque est perdue.
    /// </summary>
    Shielded,
}

/// <summary>
/// Règles du Ninja, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il marque un
/// joueur proche puis, 5 secondes plus tard au plus tôt, l'assassine où qu'il soit. Il laisse
/// une trace à son point de départ et une à l'arrivée, et reste invisible quelques secondes.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class NinjaRules
{
    /// <summary>Attente fixe entre le marquage et l'assassinat, en secondes.</summary>
    public const float StrikeDelay = 5f;

    /// <summary>Opacité du Ninja invisible pour ceux qui le voient encore (imposteurs, fantômes).</summary>
    public const float SeenAlpha = 0.1f;

    /// <summary>
    /// Délai du bouton après un clic : 5 s fixes après un marquage (la marque vient d'être
    /// posée), le délai de marquage réglé après un assassinat ou une tentative.
    /// </summary>
    public static float ButtonCooldown(bool hasMark, float markCooldown) => hasMark ? StrikeDelay : markCooldown;

    /// <summary>Vrai si ce joueur peut être marqué : vivant, pas imposteur, hors d'un évent.</summary>
    public static bool CanMark(bool targetIsAlive, bool targetIsImpostor, bool targetInVent) =>
        targetIsAlive && !targetIsImpostor && !targetInVent;

    /// <summary>
    /// Vrai si la flèche vers le joueur marqué s'affiche : chez le Ninja seul, vivant, hors
    /// réunion, et si le réglage l'autorise.
    /// </summary>
    public static bool ShowsArrow(bool optionOn, bool localIsNinja, bool localIsAlive, bool inMeeting) =>
        optionOn && localIsNinja && localIsAlive && !inMeeting;

    /// <summary>
    /// Résultat d'une tentative d'assassinat. Dans tous les cas la marque est perdue. Une cible
    /// sous bouclier n'est pas tuée, et l'assassinat ne laisse rien voir : avant, le Ninja
    /// devenait invisible et posait ses deux traces, dont une sous la cible, qui apprenait ainsi
    /// qu'un Ninja l'avait visée (signalé par l'utilisateur le 13 décembre 2026 : « Pas bon du
    /// tout »). Better Other Roles : « cible morte ou protégée : rien ne se passe ».
    /// </summary>
    public static NinjaStrike Strike(bool targetIsAlive, bool targetIsShielded) =>
        !targetIsAlive ? NinjaStrike.TargetGone : targetIsShielded ? NinjaStrike.Shielded : NinjaStrike.Kill;

    /// <summary>Vrai si l'assassinat montre quelque chose : traces, invisibilité, téléportation. Seulement s'il tue.</summary>
    public static bool LeavesTraces(NinjaStrike strike) => strike == NinjaStrike.Kill;

    /// <summary>Le résultat en clair, pour le journal.</summary>
    public static string Explain(NinjaStrike strike) => strike switch
    {
        NinjaStrike.Kill => "la cible est vivante : trace au départ, invisibilité, téléportation et meurtre, trace à l'arrivée",
        NinjaStrike.Shielded => "la cible porte le bouclier du Médecin : le coup part et le bouclier l'arrête ; ni trace, ni invisibilité, ni téléportation ; la marque est perdue",
        _ => "la cible est déjà morte ou partie : rien ne se passe, la marque est perdue",
    };

    /// <summary>
    /// Opacité du Ninja invisible vu par un joueur : les imposteurs et les fantômes le devinent
    /// (10 %), les autres ne le voient pas du tout.
    /// </summary>
    public static float InvisibleAlpha(bool viewerIsImpostor, bool viewerIsDead) =>
        viewerIsImpostor || viewerIsDead ? SeenAlpha : 0f;

    /// <summary>
    /// Vrai si une couleur de joueur est « claire » : la trace du Ninja part alors du blanc,
    /// sinon du noir. Elle ne montre jamais la vraie couleur du Ninja.
    /// </summary>
    public static bool IsLightColor(byte red, byte green, byte blue) =>
        ((0.2126 * red) + (0.7152 * green) + (0.0722 * blue)) / 255.0 >= 0.45;

    /// <summary>
    /// Couleur de la trace à un instant donné : blanche ou noire au départ, elle vire au vert
    /// pendant le temps réglé, puis s'efface pendant sa dernière seconde.
    /// </summary>
    /// <param name="elapsed">Secondes écoulées depuis la pose de la trace.</param>
    /// <param name="duration">Durée de vie de la trace.</param>
    /// <param name="colorFade">Temps mis à virer au vert ; 0 = verte tout de suite.</param>
    public static (float Red, float Green, float Blue, float Alpha) TraceColor(bool light, float elapsed, float duration, float colorFade)
    {
        var start = light ? 1f : 0f;
        var toGreen = colorFade <= 0f ? 1f : Math.Clamp(elapsed / colorFade, 0f, 1f);
        var red = start + ((0f - start) * toGreen);
        var green = start + ((1f - start) * toGreen);
        var blue = start + ((0f - start) * toGreen);
        var alpha = Math.Clamp(duration - elapsed, 0f, 1f);
        return (red, green, blue, alpha);
    }
}
