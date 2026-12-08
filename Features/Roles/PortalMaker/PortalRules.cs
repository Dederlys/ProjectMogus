using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.PortalMaker;

/// <summary>Une salle de la carte, vue d'un portail.</summary>
/// <param name="Room">Numéro de la salle (valeur de SystemTypes côté jeu).</param>
/// <param name="Contains">Vrai si le portail est dans la salle.</param>
/// <param name="Distance">Distance du portail au bord de la salle.</param>
/// <param name="Area">Surface de la salle : dans deux salles à la fois, la plus petite est la plus précise.</param>
/// <param name="Vague">Vrai pour « Extérieur » et « Couloir », qui ne disent pas où l'on est.</param>
public readonly record struct RoomSpot(int Room, bool Contains, float Distance, float Area, bool Vague);

/// <summary>
/// Règles du Faiseur de portails, d'après Better Other Roles (voir docs/regles-roles-bor.md) :
/// il pose deux portails, qui s'activent après la réunion suivante ; tous les joueurs peuvent
/// alors passer de l'un à l'autre, et il reçoit en réunion la liste des passages.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class PortalRules
{
    /// <summary>Nombre de portails : toujours une paire.</summary>
    public const int PortalCount = 2;

    /// <summary>Distance à laquelle un portail se laisse emprunter.</summary>
    public const float Reach = 1f;

    /// <summary>Vrai s'il reste un portail à poser ; sinon le bouton « Portail » n'est plus affiché.</summary>
    public static bool CanStillPlace(int placed) => placed < PortalCount;

    /// <summary>Vrai si le Faiseur peut poser un portail : il en reste un à poser, il peut bouger et n'est pas dans un évent.</summary>
    public static bool CanPlace(int placed, bool canMove, bool inVent) => CanStillPlace(placed) && canMove && !inVent;

    /// <summary>Vrai si la pose annoncée est retenue par chaque joueur : Faiseur vivant, hors réunion, paire incomplète.</summary>
    public static bool AcceptsPlace(bool senderIsMaker, bool senderAlive, int placed, bool inMeeting) =>
        senderIsMaker && senderAlive && CanStillPlace(placed) && !inMeeting;

    /// <summary>Vrai si les portails s'activent à cette fin de réunion : la paire est posée.</summary>
    public static bool ActivatesAtMeetingEnd(int placed) => placed >= PortalCount;

    /// <summary>
    /// Portail d'arrivée (0 ou 1) d'un joueur quelconque, ou nul s'il ne peut pas passer : il
    /// faut être près d'un portail, et on va à l'autre.
    /// </summary>
    /// <param name="nearPortal">Portail à portée (0 ou 1), ou nul.</param>
    public static int? Destination(bool active, bool canMove, int? nearPortal)
    {
        if (!active || !canMove || !nearPortal.HasValue) return null;
        return nearPortal.Value == 0 ? 1 : 0;
    }

    /// <summary>
    /// Vrai si le bouton « Utiliser » montre le portail, quand le jeu ne vise rien d'autre : près
    /// d'un portail ou pendant l'attente avant le passage ; jamais chez le Faiseur vivant.
    /// </summary>
    public static bool ShowsOnUse(bool isLivingMaker, bool waiting, int? destination) =>
        !isLivingMaker && (waiting || destination.HasValue);

    /// <summary>Délai restant après ce temps écoulé ; arrêté pendant une réunion et une éjection.</summary>
    public static float CooldownAfter(float left, float elapsed, bool paused) =>
        paused ? left : System.Math.Max(0f, left - elapsed);

    /// <summary>
    /// Vrai si le Faiseur peut rejoindre ce portail, qu'il choisit lui-même (demande de
    /// l'utilisateur, 7 décembre 2026) : depuis l'autre portail, ou de n'importe où si le réglage
    /// le permet ; jamais celui où il se tient déjà.
    /// </summary>
    public static bool MakerCanReach(int target, bool active, bool canMove, int? nearPortal, bool fromAnywhere) =>
        active && canMove && nearPortal != target && (nearPortal.HasValue || fromAnywhere);

    /// <summary>
    /// Salle qui désigne un portail : celle où il est, sinon (extérieur, couloir) la plus proche.
    /// « Extérieur » seul ne dirait pas où l'on va, et les deux portails pourraient s'y trouver.
    /// </summary>
    /// <returns>La salle, et vrai si le portail est seulement à côté ; nul si la carte n'en a aucune.</returns>
    public static (int Room, bool Nearby)? RoomOf(IEnumerable<RoomSpot> rooms)
    {
        RoomSpot? inside = null;
        RoomSpot? nearest = null;
        foreach (var room in rooms)
        {
            if (room.Vague) continue;
            if (room.Contains && (inside == null || room.Area < inside.Value.Area)) inside = room;
            if (nearest == null || room.Distance < nearest.Value.Distance) nearest = room;
        }

        if (inside != null) return (inside.Value.Room, false);
        return nearest != null ? (nearest.Value.Room, true) : null;
    }

    /// <summary>Texte d'un bouton, numéroté si les deux portails portent le même nom.</summary>
    public static string Label(string own, string other, int index) => own == other ? $"{own} {index + 1}" : own;

    /// <summary>
    /// Vrai tant que le passage commencé va à son terme. Pendant l'attente le joueur ne bouge
    /// pas et reste exposé : une réunion annule le passage, et un vivant tué en chemin ne
    /// passe pas (un fantôme, lui, passe toujours).
    /// </summary>
    public static bool TravelContinues(bool aliveAtStart, bool aliveNow, bool inMeeting) =>
        !inMeeting && (aliveNow || !aliveAtStart);

    /// <summary>Vrai si le passage se fait au clic, sans attente (réglage à 0).</summary>
    public static bool TravelsAtOnce(float delaySeconds) => delaySeconds <= 0f;

    /// <summary>Vitesse de l'animation du scanner pendant l'attente : la même, en accéléré.</summary>
    public const float ScanSpeed = 3f;

    /// <summary>Teinte du violet des portails, en degrés (le vert du scanner est vers 120).</summary>
    public const float VioletHue = 275f;

    /// <summary>Dernière teinte prise pour du vert, en degrés : jusqu'au vert d'eau.</summary>
    public const float LastGreenHue = 185f;

    /// <summary>
    /// La même limite pour le socle du scanner de Polus : son métal bleu-vert (170 à 185) garde sa
    /// couleur, sinon il se couvre de points roses. Mesuré sur l'image relevée le 7 décembre 2026.
    /// </summary>
    public const float PadLastGreenHue = 168f;

    /// <summary>
    /// Couleur d'un point du scanner de l'infirmerie une fois passé au violet (demande de
    /// l'utilisateur, 4 décembre 2026 : le portail reprend le scanner, « la partie verte en
    /// violet »). Seuls les verts changent de teinte, en gardant leur éclat et leur
    /// saturation ; les gris, les blancs et les autres couleurs ne bougent pas.
    /// </summary>
    /// <param name="lastGreenHue">Dernière teinte changée : <see cref="LastGreenHue"/> ou <see cref="PadLastGreenHue"/>.</param>
    public static (byte R, byte G, byte B) ToViolet(byte r, byte g, byte b, float lastGreenHue = LastGreenHue)
    {
        var max = System.Math.Max(r, System.Math.Max(g, b));
        var min = System.Math.Min(r, System.Math.Min(g, b));
        var chroma = max - min;
        // Gris ou presque : pas de teinte à changer.
        if (chroma < 8) return (r, g, b);

        float hue;
        if (max == r) hue = 60f * (((g - b) / (float)chroma) % 6f);
        else if (max == g) hue = 60f * (((b - r) / (float)chroma) + 2f);
        else hue = 60f * (((r - g) / (float)chroma) + 4f);
        if (hue < 0f) hue += 360f;

        // Du jaune-vert au vert d'eau : c'est le vert du scanner.
        if (hue < 65f || hue > lastGreenHue) return (r, g, b);

        // Même éclat, même saturation, teinte ramenée autour du violet (un peu de variation gardée).
        var newHue = VioletHue + ((hue - 120f) * 0.25f);
        var x = chroma * (1f - System.Math.Abs(((newHue / 60f) % 2f) - 1f));
        float nr, ng, nb;
        if (newHue < 300f) { nr = x; ng = 0f; nb = chroma; }
        else { nr = chroma; ng = 0f; nb = x; }

        return ((byte)System.Math.Round(nr + min), (byte)System.Math.Round(ng + min), (byte)System.Math.Round(nb + min));
    }

    /// <summary>
    /// Vrai tant que l'animation du passage se joue sur ce joueur chez ceux qui le regardent :
    /// le temps n'est pas écoulé, pas de réunion, et il n'a pas été tué en chemin.
    /// </summary>
    public static bool ScanContinues(float secondsLeft, bool aliveAtStart, bool aliveNow, bool inMeeting) =>
        secondsLeft > 0f && TravelContinues(aliveAtStart, aliveNow, inMeeting);

    /// <summary>
    /// Opacité des portails pour ce spectateur : entière pour tous une fois actifs ; avant, seuls
    /// le Faiseur et les fantômes les voient, à moitié (demande de l'utilisateur, 7 décembre 2026 :
    /// les voir dès la pose trahissait le Faiseur).
    /// </summary>
    public static float Opacity(bool viewerIsMaker, bool viewerIsDead, bool active)
    {
        if (active) return 1f;
        return viewerIsMaker || viewerIsDead ? 0.5f : 0f;
    }
}
