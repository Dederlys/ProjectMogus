using System;

namespace ProjetMogus.Features.Roles.Bomber;

/// <summary>
/// Règles du Poseur de bombe, d'après Better Other Roles (voir docs/regles-roles-bor.md, lot 5)
/// et la demande de l'utilisateur : il pose une bombe à ses pieds ; elle se voit de tous après un
/// court délai, clignote de plus en plus vite et explose à la fin du temps, tuant tous les
/// joueurs vivants dans le rayon (lui et les autres imposteurs compris), sauf ceux qui sont dans
/// un évent ou sous le bouclier du Médecin. Tout joueur vivant peut la désamorcer en restant
/// près d'elle. Une réunion la retire sans explosion. Pas de son (écart voulu).
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class BomberRules
{
    /// <summary>Distance à laquelle on peut désamorcer une bombe.</summary>
    public const float DefuseReach = 1f;

    /// <summary>Marge au-delà de laquelle un désamorçage commencé est annulé (on s'est éloigné).</summary>
    public const float DefuseCancelReach = 1.3f;

    /// <summary>Durée de l'image de l'explosion.</summary>
    public const float ExplosionSeconds = 0.6f;

    /// <summary>Opacité de la bombe vue par son Poseur avant qu'elle se voie de tous.</summary>
    public const float OwnerEarlyOpacity = 0.5f;

    /// <summary>Opacité de la bombe pendant la phase « éteinte » du clignotement (en part de l'opacité normale).</summary>
    public const float BlinkOffFactor = 0.35f;

    /// <summary>Vrai si le Poseur peut poser une bombe : aucune bombe en place, il peut bouger, hors d'un évent.</summary>
    public static bool CanPlace(bool bombInPlace, bool canMove, bool inVent) => !bombInPlace && canMove && !inVent;

    /// <summary>
    /// Vrai si la bombe annoncée est retenue par chaque joueur : Poseur de bombe vivant, hors
    /// réunion (comptée dès que le jeu l'annonce, voir BomberState).
    /// </summary>
    public static bool AcceptsPlace(bool senderIsBomber, bool senderAlive, bool inMeeting) =>
        senderIsBomber && senderAlive && !inMeeting;

    /// <summary>
    /// Vrai si une bombe encore en place chez ce joueur explose quand une nouvelle bombe est
    /// retenue. Le Poseur ne peut en poser une autre qu'une fois la sienne finie ; un désamorçage
    /// et une réunion arrivent chez tous avant sa nouvelle bombe (même ordre des messages pour
    /// tous). Si l'ancienne est encore là, c'est qu'elle a explosé chez le Poseur et que l'horloge
    /// de ce joueur est un peu en retard : elle explose donc ici aussi, au lieu d'être retirée
    /// sans que ce joueur ait pu se savoir touché.
    /// </summary>
    public static bool ExplodesOnReplace(bool oldBombThere) => oldBombThere;

    /// <summary>
    /// Opacité de la bombe pour ce joueur : pleine pour tous une fois le délai de visibilité
    /// passé ; avant, seul son Poseur la voit, à moitié.
    /// </summary>
    public static float Opacity(bool viewerIsOwner, float secondsSincePlaced, float visibleAfter)
    {
        if (secondsSincePlaced >= visibleAfter) return 1f;
        return viewerIsOwner ? OwnerEarlyOpacity : 0f;
    }

    /// <summary>Vrai si la bombe se voit pour ce joueur (et peut donc être désamorcée par lui).</summary>
    public static bool VisibleFor(bool viewerIsOwner, float secondsSincePlaced, float visibleAfter) =>
        Opacity(viewerIsOwner, secondsSincePlaced, visibleAfter) > 0f;

    /// <summary>Demi-période du clignotement : plus courte à l'approche de l'explosion.</summary>
    public static float BlinkHalfPeriod(float secondsLeft)
    {
        if (secondsLeft > 10f) return 0.5f;
        if (secondsLeft > 5f) return 0.25f;
        if (secondsLeft > 2f) return 0.125f;
        return 0.0625f;
    }

    /// <summary>Vrai si la bombe est « allumée » à cet instant du clignotement.</summary>
    public static bool BlinkOn(float secondsLeft)
    {
        if (secondsLeft <= 0f) return true;

        var half = BlinkHalfPeriod(secondsLeft);
        return (long)Math.Floor(secondsLeft / half) % 2 == 0;
    }

    /// <summary>Multiplicateur d'opacité dû au clignotement.</summary>
    public static float BlinkFactor(float secondsLeft) => BlinkOn(secondsLeft) ? 1f : BlinkOffFactor;

    /// <summary>Vrai si la bombe explose maintenant : le temps réglé est écoulé depuis la pose (comptée à la réception).</summary>
    public static bool ExplodesNow(float secondsSincePlaced, float fuseSeconds) => secondsSincePlaced >= fuseSeconds;

    /// <summary>
    /// Secondes de mèche qui restent, jamais négatives : le temps réglé moins le temps écoulé
    /// depuis la pose. C'est ce que le bouton « Bombe » du Poseur affiche tant que la bombe est
    /// en place (suggestion d'Agent N, 1er janvier 2027) : loin de sa bombe, il ne la voit plus
    /// clignoter.
    /// </summary>
    public static float FuseSecondsLeft(float secondsSincePlaced, float fuseSeconds) =>
        Math.Max(0f, fuseSeconds - secondsSincePlaced);

    /// <summary>
    /// Chiffre de la mèche écrit sur le bouton : les secondes qui restent, arrondies vers le
    /// haut. Le bouton montre donc « 1 » jusqu'à l'explosion, et jamais « 0 » devant une bombe
    /// qui n'a pas encore explosé.
    /// </summary>
    public static int FuseLabel(float secondsLeft) => secondsLeft <= 0f ? 0 : (int)Math.Ceiling(secondsLeft);

    /// <summary>
    /// Vrai si ce joueur est touché par l'explosion : vivant, dans le rayon, pas dans un évent,
    /// pas sous le bouclier du Médecin. Pas de contrôle de mur. Le camp ne compte pas.
    /// </summary>
    public static bool IsHit(bool alive, float distance, float radius, bool inVent, bool shielded) =>
        alive && distance <= radius && !inVent && !shielded;

    /// <summary>Vrai si le bouclier du Médecin sauve ce joueur : il aurait été touché sans lui.</summary>
    public static bool SavedByShield(bool alive, float distance, float radius, bool inVent, bool shielded) =>
        shielded && IsHit(alive, distance, radius, inVent, shielded: false);

    /// <summary>
    /// Suite donnée à « je suis touché », chez chaque joueur. Refusé si la bombe est inconnue,
    /// la victime déjà morte, ou la partie finie. La bombe connue suffit (posée dans cette partie,
    /// même déjà explosée ou désamorcée ici : un désamorçage arrivé avant l'explosion chez un
    /// joueur ne doit pas sauver le touché chez lui seul). Une réunion ne refuse pas : la victime
    /// s'est sue touchée avant la réunion chez elle ; refuser rendrait ce joueur mort chez les uns
    /// et vivant chez les autres. En réunion ou pendant l'éjection, elle meurt sans corps, comme
    /// pour une devinette du Devin ; sinon elle laisse un corps.
    /// </summary>
    public static BombHit HitOutcome(bool bombKnown, bool victimAlive, bool gameOver, bool inMeeting)
    {
        if (!bombKnown || !victimAlive || gameOver) return BombHit.Refused;

        return inMeeting ? BombHit.DiesWithoutBody : BombHit.DiesWithBody;
    }

    /// <summary>
    /// Vrai si le Poseur est le « tueur » du meurtre : il est encore là, et vivant ou tué par
    /// cette même bombe (l'ordre d'arrivée des messages ne change donc rien). Sinon (mort avant,
    /// ou parti), la victime est son propre tueur, comme pour les Amoureux.
    /// </summary>
    public static bool BomberIsKiller(bool bomberPresent, bool bomberDead, bool bomberKilledByThisBomb) =>
        bomberPresent && (!bomberDead || bomberKilledByThisBomb);

    /// <summary>Vrai si on peut commencer à désamorcer : vivant, une bombe visible pour soi assez près, on peut bouger.</summary>
    public static bool CanDefuse(bool alive, bool bombVisible, float distance, bool canMove) =>
        alive && bombVisible && distance <= DefuseReach && canMove;

    /// <summary>Vrai si le bouton Désamorcer s'affiche : on peut viser une bombe, ou un désamorçage est en cours.</summary>
    public static bool ShowsDefuse(bool alive, bool bombVisible, float distance, bool defusing) =>
        alive && (defusing || (bombVisible && distance <= DefuseReach));

    /// <summary>
    /// Vrai s'il faut remontrer le bouton Désamorcer (MiraAPI le cache seul, sans le remontrer) :
    /// il doit s'afficher, il est caché, et l'interface du jeu est elle-même visible (pas de
    /// réunion ni d'éjection, pas de carte ou d'écran qui l'a cachée).
    /// </summary>
    public static bool RevealsDefuseButton(bool shouldShow, bool shown, bool gameHudVisible, bool inMeeting) =>
        shouldShow && !shown && gameHudVisible && !inMeeting;

    /// <summary>
    /// Vrai si le désamorçage continue : la même bombe est toujours là, on est vivant, assez
    /// près (avec une marge) et aucune réunion n'a commencé.
    /// </summary>
    public static bool DefuseContinues(bool sameBombThere, bool alive, float distance, bool inMeeting) =>
        sameBombThere && alive && distance <= DefuseCancelReach && !inMeeting;

    /// <summary>Vrai si le désamorçage annoncé est retenu : c'est la bombe en place, le joueur est vivant, hors réunion.</summary>
    public static bool AcceptsDefuse(bool sameBombThere, bool defuserAlive, bool inMeeting) => sameBombThere && defuserAlive && !inMeeting;

    /// <summary>Vrai si une réunion retire la bombe (sans explosion) : toujours, s'il y en a une ; rien ne passe à la manche suivante.</summary>
    public static bool RemovedAtMeeting(bool bombInPlace) => bombInPlace;

    /// <summary>
    /// Image de l'explosion à cet instant : diamètre (grandit du quart jusqu'au double du rayon)
    /// et opacité (pleine, puis s'efface dans la seconde moitié). Nul une fois finie.
    /// </summary>
    public static (float Diameter, float Alpha)? ExplosionFrame(float elapsed, float radius)
    {
        if (elapsed >= ExplosionSeconds || elapsed < 0f) return null;

        var progress = elapsed / ExplosionSeconds;
        var diameter = 2f * radius * (0.25f + (0.75f * progress));
        var alpha = progress < 0.5f ? 1f : (1f - progress) * 2f;
        return (diameter, alpha);
    }
}

/// <summary>Suite donnée à un « je suis touché » par la bombe.</summary>
public enum BombHit
{
    /// <summary>Ignoré : bombe inconnue, victime déjà morte, ou partie finie.</summary>
    Refused,

    /// <summary>La victime meurt et laisse un corps.</summary>
    DiesWithBody,

    /// <summary>La victime meurt sans corps (réunion ou éjection en cours).</summary>
    DiesWithoutBody,
}
