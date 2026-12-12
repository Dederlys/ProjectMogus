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

    /// <summary>Hauteur dessinée de l'image de l'âme à l'échelle 1 : 90 lignes opaques, 100 points par unité.</summary>
    public const float SoulDrawnHeight = 0.90f;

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
    /// flotte pas plus haut en rapetissant.
    /// </summary>
    public static float SoulCenterOffset(float soulDrawnHeight, float scale) =>
        -0.20f + (soulDrawnHeight * scale / 2f);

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
