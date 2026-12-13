using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Medium;

/// <summary>Ce qu'une âme répond au Médium.</summary>
public enum MediumHint
{
    /// <summary>Le rôle du mort.</summary>
    VictimRole,

    /// <summary>Depuis combien de temps il est mort.</summary>
    TimeSinceDeath,

    /// <summary>Le rôle de son tueur.</summary>
    KillerRole,

    /// <summary>Si son tueur porte une couleur claire ou sombre.</summary>
    KillerColor,

    /// <summary>Une blague : la réponse n'apprend rien.</summary>
    Joke,
}

/// <summary>
/// Règles du Médium, d'après Better Other Roles (voir docs/regles-roles-bor.md) : après chaque
/// réunion, il voit l'âme des joueurs morts pendant la manche précédente, là où ils sont
/// tombés, et peut les interroger en restant près d'elles. La réponse en forme de blague est
/// un ajout demandé par l'utilisateur.
/// Comme dans Better Other Roles, une âme se laisse interroger plusieurs fois, sauf si l'hôte
/// coche « une seule question par âme » (décoché par défaut ; l'utilisateur a choisi de garder
/// ce réglage et sa valeur d'origine le 12 décembre 2026).
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class MediumRules
{
    /// <summary>
    /// Hauteur d'un personnage du jeu sans chapeau, en unités de la carte. Mesurée sur une capture
    /// de l'utilisateur du 12 décembre 2026 : le personnage faisait environ 0,87 fois la hauteur
    /// de l'âme, alors dessinée sur 0,90 unité.
    /// </summary>
    public const float CrewmateHeight = 0.78f;

    /// <summary>
    /// Hauteur du corps de l'âme dans son image, à l'échelle 1 : 167 lignes sur 232, à 100 points
    /// par unité. L'auréole, au-dessus, ne compte pas : c'est le corps qui fait la moitié d'un
    /// personnage. Image faite par docs\propositions\ame-medium.ps1 (dessin « Mogus à auréole »,
    /// choisi par l'utilisateur le 13 décembre 2026 parmi trois croquis, puis repris à sa
    /// demande : du volume, pas de pieds, un drap au bas ondulé, tourné vers la gauche).
    /// </summary>
    public const float SoulDrawnHeight = 1.67f;

    /// <summary>
    /// De combien le milieu du corps est sous le milieu de l'image, à l'échelle 1 : l'auréole
    /// allonge l'image vers le haut (milieu du corps à la ligne 132,5, milieu de l'image à 116 ;
    /// mesuré sur l'image par le script).
    /// </summary>
    public const float SoulBodyBelowCenter = 0.165f;

    /// <summary>Opacité d'une âme au repos.</summary>
    public const float SoulAlpha = 0.8f;

    /// <summary>
    /// Départ d'une âme qui a répondu, avec le réglage « une seule question par âme » : elle
    /// monte en zigzaguant et s'efface (demande de l'utilisateur le 13 décembre 2026 : « s'envolait
    /// en zigzaguant vers le haut et en faisant un fade », 1,5 s). Durée, hauteur, amplitude et
    /// nombre de zigzags réglés par lui sur un aperçu, le même jour.
    /// </summary>
    public const float LeaveSeconds = 1.5f;

    /// <summary>Hauteur gagnée à la fin du départ, en unités de la carte (un personnage : 0,78).</summary>
    public const float LeaveHeight = 1.5f;

    /// <summary>Écart de chaque côté de la verticale pendant le départ.</summary>
    public const float LeaveAmplitude = 0.20f;

    /// <summary>Nombre d'allers-retours pendant le départ.</summary>
    public const float LeaveZigzags = 2f;

    /// <summary>Où en est une âme qui s'en va : décalage depuis sa place, et opacité.</summary>
    public readonly record struct SoulDrift(float X, float Y, float Alpha);

    /// <summary>
    /// Âme qui s'en va, <paramref name="elapsed"/> secondes après sa réponse : la montée
    /// s'accélère un peu (puissance 1,3), le zigzag est une sinusoïde, l'opacité baisse d'un trait
    /// jusqu'à zéro. Avant le début elle est à sa place ; après la fin elle est en haut, effacée.
    /// </summary>
    public static SoulDrift Leave(float elapsed)
    {
        var progress = elapsed <= 0f ? 0f : elapsed >= LeaveSeconds ? 1f : elapsed / LeaveSeconds;
        return new SoulDrift(
            LeaveAmplitude * System.MathF.Sin(2f * System.MathF.PI * LeaveZigzags * progress),
            LeaveHeight * System.MathF.Pow(progress, 1.3f),
            SoulAlpha * (1f - progress));
    }

    /// <summary>Vrai quand le départ est fini : l'âme peut être retirée.</summary>
    public static bool LeaveDone(float elapsed) => elapsed >= LeaveSeconds;

    /// <summary>
    /// Échelle de l'âme : elle fait la moitié de la hauteur d'un personnage (demande de
    /// l'utilisateur le 12 décembre 2026 : « deux fois plus petits que la taille d'un mogus de
    /// base » ; à l'échelle 1, elle était un peu plus grande que lui). Une hauteur d'image nulle
    /// ou négative laisse l'échelle à 1.
    /// </summary>
    public static float SoulScale(float crewmateHeight, float soulDrawnHeight) =>
        soulDrawnHeight > 0f ? crewmateHeight / 2f / soulDrawnHeight : 1f;

    /// <summary>
    /// Hauteur du centre de l'âme au-dessus de l'endroit de la mort : son pied reste à la
    /// hauteur qu'il avait avant la réduction (0,20 sous le point de la mort), pour qu'elle ne
    /// flotte pas plus haut en rapetissant. Quand le corps n'est pas au milieu de l'image (une
    /// auréole au-dessus), le centre de l'image remonte d'autant.
    /// </summary>
    /// <param name="bodyBelowCenter">De combien le milieu du corps est sous le milieu de l'image, à l'échelle 1.</param>
    public static float SoulCenterOffset(float soulDrawnHeight, float scale, float bodyBelowCenter = 0f) =>
        -0.20f + (soulDrawnHeight * scale / 2f) + (bodyBelowCenter * scale);

    /// <summary>Vrai si le Médium peut commencer à interroger : une âme est à portée et il peut bouger.</summary>
    public static bool CanAsk(bool soulInRange, bool canMove) => soulInRange && canMove;

    /// <summary>Vrai si l'interrogation en cours continue : il reste près de l'âme, vivant, et aucune réunion n'a commencé.</summary>
    public static bool AskContinues(bool soulInRange, bool mediumAlive, bool inMeeting) => soulInRange && mediumAlive && !inMeeting;

    /// <summary>
    /// Réponses possibles pour cette âme : son rôle et l'ancienneté de sa mort toujours ; le rôle
    /// du tueur seulement s'il y en a un (pas pour un Shérif qui s'est trompé) ; sa couleur
    /// claire ou sombre seulement s'il y en a un et que le réglage le permet.
    /// </summary>
    public static IReadOnlyList<MediumHint> Candidates(bool hasKiller, bool colorAllowed)
    {
        var hints = new List<MediumHint> { MediumHint.VictimRole, MediumHint.TimeSinceDeath };
        if (hasKiller) hints.Add(MediumHint.KillerRole);
        if (hasKiller && colorAllowed) hints.Add(MediumHint.KillerColor);
        return hints;
    }

    /// <summary>
    /// Réponse tirée : une blague si le tirage sur 100 tombe sous la chance réglée, sinon l'une
    /// des réponses possibles, à chances égales.
    /// </summary>
    /// <param name="jokeRoll">Tirage de 0 à 99.</param>
    /// <param name="hintRoll">Tirage positif quelconque, ramené au nombre de réponses possibles.</param>
    public static MediumHint Pick(int jokeRoll, int jokeChance, bool hasKiller, bool colorAllowed, int hintRoll)
    {
        if (jokeRoll < jokeChance) return MediumHint.Joke;

        var hints = Candidates(hasKiller, colorAllowed);
        return hints[(hintRoll < 0 ? -hintRoll : hintRoll) % hints.Count];
    }

    /// <summary>
    /// Vrai si l'âme ajoute une information à sa réponse (son tueur est-il encore en vie) : il
    /// faut un tueur, une vraie réponse, et que le tirage sur 100 tombe sous la chance réglée.
    /// </summary>
    public static bool GivesExtra(MediumHint hint, bool hasKiller, int roll, int chance) =>
        hint != MediumHint.Joke && hasKiller && roll < chance;

    /// <summary>Vrai si l'âme disparaît après avoir répondu : réglage « une seule question par âme ».</summary>
    public static bool SoulLeaves(bool oneQuestionPerSoul) => oneQuestionPerSoul;

}
