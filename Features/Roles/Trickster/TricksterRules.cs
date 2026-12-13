using System;

namespace ProjetMogus.Features.Roles.Trickster;

/// <summary>
/// Règles du Farceur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il pose des
/// boîtes à surprise, qui deviennent après une réunion un réseau d'évents à lui seul ; il peut
/// alors plonger les autres dans le noir. Le nombre de boîtes (3) vient de mémoire du mod
/// d'origine, pas du relevé.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class TricksterRules
{
    /// <summary>Nombre de boîtes à poser avant qu'elles deviennent des évents.</summary>
    public const int BoxCount = 3;

    /// <summary>Vrai si le Farceur peut poser une boîte : il en reste à poser, il peut bouger et n'est pas dans un évent.</summary>
    public static bool CanPlace(int placed, bool canMove, bool inVent) => placed < BoxCount && canMove && !inVent;

    /// <summary>Vrai si la boîte annoncée est retenue par chaque joueur : Farceur vivant, hors réunion, boîtes pas toutes posées.</summary>
    public static bool AcceptsBox(bool senderIsTrickster, bool senderAlive, int placed, bool inMeeting) =>
        senderIsTrickster && senderAlive && placed < BoxCount && !inMeeting;

    /// <summary>Vrai si les boîtes deviennent des évents à cette fin de réunion : toutes posées, pas encore converties.</summary>
    public static bool ConvertsAtMeetingEnd(int placed, bool alreadyConverted) => placed >= BoxCount && !alreadyConverted;

    /// <summary>
    /// Sorties de la boîte de ce rang, pour un réseau en boucle : la suivante et la précédente.
    /// </summary>
    public static (int Left, int Right) Links(int index, int count) => ((index + 1) % count, (index + count - 1) % count);

    /// <summary>
    /// Opacité d'une boîte pour ce spectateur : entière pour tous une fois devenue évent ;
    /// avant, seuls le Farceur et les fantômes la voient, à moitié.
    /// </summary>
    public static float BoxOpacity(bool viewerIsTrickster, bool viewerIsDead, bool converted)
    {
        if (converted) return 1f;
        return viewerIsTrickster || viewerIsDead ? 0.6f : 0f;
    }

    /// <summary>
    /// Vrai si les boîtes sont montrées sur la carte de ce joueur : celle du Farceur seulement,
    /// dès la première boîte posée (demande de l'utilisateur du 9 décembre 2026). Les autres ne
    /// les découvrent qu'en passant devant.
    /// </summary>
    public static bool ShowsBoxesOnMap(bool viewerIsTrickster, int placed) => viewerIsTrickster && placed > 0;

    /// <summary>Vrai si ce joueur peut emprunter un évent né d'une boîte : le Farceur seulement.</summary>
    public static bool CanUseBoxVent(bool isTrickster) => isTrickster;

    /// <summary>
    /// Vrai si le Farceur est à portée d'un évent né d'une boîte : il peut emprunter un évent et
    /// se tient à la distance d'usage. Le jeu exige en plus que rien ne se trouve entre le
    /// joueur et l'évent ; pour une boîte, posée là où le Farceur se tenait, cette exigence est
    /// levée (sur Polus, la boîte posée près du bouton d'urgence était inutilisable, 13 décembre 2026).
    /// </summary>
    public static bool ReachesBoxVent(bool couldUse, float distance, float usableDistance) =>
        couldUse && distance <= usableDistance;

    /// <summary>
    /// Vrai si le mod désigne lui-même l'évent de boîte au bouton « Évent » : le Farceur en a un
    /// à portée et le jeu n'en propose aucun (ni celui-ci, ni un évent de la carte).
    /// </summary>
    public static bool TakesVentTarget(bool boxVentInReach, bool gameHasVentTarget) => boxVentInReach && !gameHasVentTarget;

    /// <summary>
    /// Vrai si le bouton « Boîte » s'affiche : tant qu'il reste une boîte à poser, comme dans
    /// Better Other Roles (« visible tant que la limite n'est pas atteinte »). Jusqu'au
    /// 13 décembre 2026 il restait, grisé, jusqu'à la réunion suivante ; l'utilisateur l'a relevé.
    /// « Lumières » n'apparaît qu'une fois les boîtes devenues des évents, jamais avec « Boîte »
    /// (signalé par La Menace, 6 décembre 2026 : les deux restaient).
    /// </summary>
    public static bool ShowsBoxButton(bool isTrickster, int placed) => isTrickster && placed < BoxCount;

    /// <summary>Vrai si le bouton « Lumières » s'affiche : une fois les boîtes devenues des évents.</summary>
    public static bool ShowsLightsButton(bool isTrickster, bool converted) => isTrickster && converted;

    /// <summary>
    /// Durée du passage au noir, puis du retour de la lumière. Plus courte que celle d'une panne
    /// du jeu (environ 2,5 s), à la demande de l'utilisateur du 7 décembre 2026.
    /// </summary>
    public const float LightsFade = 1f;

    /// <summary>
    /// Vrai si le Farceur peut couper les lumières : ses boîtes sont devenues des évents, il peut
    /// bouger, et elles n'ont pas déjà été coupées (une seule fois par partie, même si le rôle est volé).
    /// </summary>
    public static bool CanCutLights(bool converted, bool alreadyUsed, bool canMove) => converted && !alreadyUsed && canMove;

    /// <summary>Vrai si chaque joueur retient la coupure annoncée : par le Farceur, boîtes converties, jamais utilisée.</summary>
    public static bool AcceptsLights(bool senderIsTrickster, bool converted, bool alreadyUsed) =>
        senderIsTrickster && converted && !alreadyUsed;

    /// <summary>
    /// Noir en cours, de 0 (vue normale) à 1 (vue au minimum) : il monte au début de la durée
    /// réglée, et la lumière revient aussi progressivement une fois cette durée écoulée.
    /// </summary>
    public static float Darkness(float secondsSinceCut, float duration)
    {
        if (secondsSinceCut <= 0f) return 0f;

        var falling = secondsSinceCut / LightsFade;
        var rising = 1f - ((secondsSinceCut - duration) / LightsFade);
        return Math.Clamp(Math.Min(falling, rising), 0f, 1f);
    }

    /// <summary>Rayon de vision pendant la coupure : de la vue du moment à la vue minimale, jamais plus que la vue du moment.</summary>
    public static float DimmedRadius(float radius, float darkRadius, float darkness) =>
        radius + ((Math.Min(radius, darkRadius) - radius) * Math.Clamp(darkness, 0f, 1f));

    /// <summary>
    /// Vrai si ce joueur est touché par la coupure : il fait au moins un peu noir, il est vivant
    /// et il n'est pas imposteur (les imposteurs gardent leur vue).
    /// </summary>
    public static bool InTheDark(float darkness, bool playerIsImpostor, bool playerIsDead) =>
        darkness > 0f && !playerIsImpostor && !playerIsDead;

    /// <summary>
    /// Vrai si la coupure ramène la vision de ce joueur au minimum : il est dans le noir, sauf
    /// l'Éclaireur, qui voit alors avec son réglage « lumières éteintes » (voir LighterRules).
    /// </summary>
    public static bool LowersVisionToMinimum(float darkness, bool playerIsImpostor, bool playerIsDead, bool playerIsLighter) =>
        InTheDark(darkness, playerIsImpostor, playerIsDead) && !playerIsLighter;
}
