using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>Qui voit le reflet des jumelles de The Fungle (réglage de carte).</summary>
public enum GlintAudience
{
    Nobody = 0,
    Impostors = 1,
    ImpostorsAndNeutrals = 2,
    Everyone = 3,
}

/// <summary>Camp du joueur, pour le reflet des jumelles.</summary>
public enum BinocularCamp
{
    Crewmate,
    Neutral,
    Impostor,
}

/// <summary>État d'un joueur vu par l'arbitre des jumelles.</summary>
public enum BinocularPlayerStatus
{
    /// <summary>Présent et vivant.</summary>
    Alive,

    /// <summary>Mort.</summary>
    Dead,

    /// <summary>Parti (déconnecté) ou introuvable.</summary>
    Gone,
}

/// <summary>Réponse de l'arbitre à un joueur qui veut prendre les jumelles.</summary>
public enum BinocularRequestOutcome
{
    /// <summary>Jumelles libres : elles sont à lui.</summary>
    Granted,

    /// <summary>Il les a déjà (demande répétée) : elles restent à lui.</summary>
    AlreadyOccupant,

    /// <summary>Occupées : le décompte d'éjection démarre.</summary>
    CountdownStarted,

    /// <summary>Il attend déjà la fin de son propre décompte.</summary>
    AlreadyWaiting,

    /// <summary>Il a été éjecté il y a peu : délai pas encore écoulé.</summary>
    DeniedCooldown,

    /// <summary>Occupées et éjection impossible (réglage à 0 s).</summary>
    DeniedBusy,

    /// <summary>Occupées et quelqu'un d'autre attend déjà son tour.</summary>
    DeniedSomeoneWaiting,
}

/// <summary>Pourquoi un décompte d'éjection ou une occupation prend fin sans éjection (numéros envoyés par le réseau).</summary>
public enum BinocularEndReason : byte
{
    None = 0,
    RequesterDead = 1,
    RequesterGone = 2,
    RequesterFar = 3,
    OccupantDead = 4,
    OccupantGone = 5,
    Meeting = 6,
    OccupantLeft = 7,
}

/// <summary>Réponse détaillée à une demande.</summary>
public sealed class BinocularRequestResult
{
    public BinocularRequestOutcome Outcome { get; init; }

    /// <summary>Secondes : durée du décompte, ou délai restant pour un refus après éjection.</summary>
    public float Seconds { get; init; }

    /// <summary>Occupant au moment de la demande (255 = personne).</summary>
    public byte Occupant { get; init; } = BinocularArbiter.Nobody;

    /// <summary>Explication pour le journal.</summary>
    public string Why { get; init; } = string.Empty;
}

/// <summary>Ce qui arrive à chaque passage de l'arbitre (chez l'hôte, plusieurs fois par seconde).</summary>
public enum BinocularStepOutcome
{
    /// <summary>Rien à faire.</summary>
    Nothing,

    /// <summary>L'occupant est éjecté, le demandeur prend sa place.</summary>
    Ejected,

    /// <summary>Le décompte est annulé ; l'occupant garde les jumelles.</summary>
    Cancelled,

    /// <summary>L'occupant est mort ou parti : jumelles libres, décompte éventuel annulé.</summary>
    OccupantFreed,
}

/// <summary>Résultat d'un passage de l'arbitre ou d'un départ.</summary>
public sealed class BinocularStep
{
    public BinocularStepOutcome Outcome { get; init; }

    /// <summary>Occupant concerné (l'éjecté, ou celui qui est libéré).</summary>
    public byte Occupant { get; init; } = BinocularArbiter.Nobody;

    /// <summary>Demandeur concerné (le nouvel occupant, ou celui dont l'attente est annulée).</summary>
    public byte Requester { get; init; } = BinocularArbiter.Nobody;

    /// <summary>Délai donné à l'éjecté avant de pouvoir reprendre les jumelles.</summary>
    public float Cooldown { get; init; }

    public BinocularEndReason Reason { get; init; }

    public string Why { get; init; } = string.Empty;

    public static readonly BinocularStep None = new() { Outcome = BinocularStepOutcome.Nothing };
}

/// <summary>Ce que donne le départ volontaire de l'occupant.</summary>
public sealed class BinocularRelease
{
    /// <summary>Faux si ce joueur n'était pas l'occupant (départ ignoré).</summary>
    public bool WasOccupant { get; init; }

    /// <summary>Demandeur qui reçoit les jumelles tout de suite (255 = personne).</summary>
    public byte HandedTo { get; init; } = BinocularArbiter.Nobody;

    /// <summary>Demandeur dont l'attente est annulée faute de pouvoir les prendre (255 = personne).</summary>
    public byte CancelledRequester { get; init; } = BinocularArbiter.Nobody;

    public BinocularEndReason CancelReason { get; init; }

    public string Why { get; init; } = string.Empty;
}

/// <summary>
/// Arbitre des jumelles de The Fungle quand un seul joueur à la fois peut les utiliser. Tenu
/// par l'hôte seul : toutes les demandes passent par lui, dans l'ordre où il les reçoit, donc
/// deux demandes simultanées donnent le même résultat chez tous (il annonce ses décisions).
/// Le temps est donné de l'extérieur (secondes), pour que la logique soit testable. Logique
/// pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public sealed class BinocularArbiter
{
    /// <summary>« Personne » (aucun joueur n'a ce numéro dans le jeu).</summary>
    public const byte Nobody = 255;

    private readonly Dictionary<byte, float> _cooldownUntil = new();

    /// <summary>Joueur qui a les jumelles, ou <see cref="Nobody"/>.</summary>
    public byte Occupant { get; private set; } = Nobody;

    /// <summary>Joueur qui attend la fin du décompte d'éjection, ou <see cref="Nobody"/>.</summary>
    public byte Requester { get; private set; } = Nobody;

    /// <summary>Moment où le décompte se termine (même horloge que les appels).</summary>
    public float CountdownEnd { get; private set; }

    /// <summary>Nouvelle partie : jumelles libres, aucun délai.</summary>
    public void Reset()
    {
        Occupant = Nobody;
        Requester = Nobody;
        CountdownEnd = 0f;
        _cooldownUntil.Clear();
    }

    /// <summary>Délai restant avant que ce joueur puisse reprendre les jumelles (0 = aucun).</summary>
    public float CooldownLeft(byte player, float now) =>
        _cooldownUntil.TryGetValue(player, out var until) ? Math.Max(0f, until - now) : 0f;

    /// <summary>Un joueur près des jumelles veut les prendre.</summary>
    /// <param name="ejectDelay">Durée du décompte d'éjection ; 0 ou moins = pas d'éjection possible.</param>
    public BinocularRequestResult Request(byte player, float now, float ejectDelay)
    {
        if (player == Occupant)
        {
            return new BinocularRequestResult
            {
                Outcome = BinocularRequestOutcome.AlreadyOccupant,
                Occupant = Occupant,
                Why = "il les a déjà (demande répétée) : elles restent à lui",
            };
        }

        var cooldown = CooldownLeft(player, now);
        if (cooldown > 0f)
        {
            return new BinocularRequestResult
            {
                Outcome = BinocularRequestOutcome.DeniedCooldown,
                Seconds = cooldown,
                Occupant = Occupant,
                Why = $"éjecté il y a peu : encore {cooldown:0.0} s avant de pouvoir les reprendre",
            };
        }

        if (Occupant == Nobody)
        {
            Occupant = player;
            return new BinocularRequestResult
            {
                Outcome = BinocularRequestOutcome.Granted,
                Occupant = Nobody,
                Why = "jumelles libres",
            };
        }

        if (ejectDelay <= 0f)
        {
            return new BinocularRequestResult
            {
                Outcome = BinocularRequestOutcome.DeniedBusy,
                Occupant = Occupant,
                Why = "occupées, et l'éjection est coupée (réglage à 0 s)",
            };
        }

        if (Requester == player)
        {
            return new BinocularRequestResult
            {
                Outcome = BinocularRequestOutcome.AlreadyWaiting,
                Seconds = Math.Max(0f, CountdownEnd - now),
                Occupant = Occupant,
                Why = "il attend déjà la fin de son décompte",
            };
        }

        if (Requester != Nobody)
        {
            return new BinocularRequestResult
            {
                Outcome = BinocularRequestOutcome.DeniedSomeoneWaiting,
                Occupant = Occupant,
                Why = "occupées, et un autre joueur attend déjà son tour (un seul décompte à la fois)",
            };
        }

        Requester = player;
        CountdownEnd = now + ejectDelay;
        return new BinocularRequestResult
        {
            Outcome = BinocularRequestOutcome.CountdownStarted,
            Seconds = ejectDelay,
            Occupant = Occupant,
            Why = $"occupées : décompte d'éjection de {ejectDelay:0.#} s",
        };
    }

    /// <summary>
    /// Passage régulier de l'hôte : vérifie l'occupant et le demandeur, et termine le décompte.
    /// À la fin du décompte, le demandeur doit être vivant, présent et près des jumelles.
    /// </summary>
    public BinocularStep Step(
        float now,
        BinocularPlayerStatus occupant,
        BinocularPlayerStatus requester,
        bool requesterNear,
        float ejectCooldown)
    {
        if (Occupant == Nobody)
        {
            // Pas d'occupant, pas de décompte (cas qui ne devrait pas arriver, rangé par sécurité).
            Requester = Nobody;
            return BinocularStep.None;
        }

        if (occupant != BinocularPlayerStatus.Alive)
        {
            var freed = Occupant;
            var waiting = Requester;
            Occupant = Nobody;
            Requester = Nobody;
            return new BinocularStep
            {
                Outcome = BinocularStepOutcome.OccupantFreed,
                Occupant = freed,
                Requester = waiting,
                Reason = occupant == BinocularPlayerStatus.Dead ? BinocularEndReason.OccupantDead : BinocularEndReason.OccupantGone,
                Why = (occupant == BinocularPlayerStatus.Dead ? "l'occupant est mort" : "l'occupant a quitté la partie") +
                    " : jumelles libres, sans délai" + (waiting != Nobody ? ", décompte en cours annulé" : string.Empty),
            };
        }

        if (Requester == Nobody) return BinocularStep.None;

        if (requester != BinocularPlayerStatus.Alive)
        {
            return Cancel(requester == BinocularPlayerStatus.Dead ? BinocularEndReason.RequesterDead : BinocularEndReason.RequesterGone,
                requester == BinocularPlayerStatus.Dead ? "le demandeur est mort" : "le demandeur a quitté la partie");
        }

        if (now < CountdownEnd) return BinocularStep.None;

        if (!requesterNear)
        {
            return Cancel(BinocularEndReason.RequesterFar, "fin du décompte, mais le demandeur n'est plus près des jumelles");
        }

        var ejected = Occupant;
        var taker = Requester;
        var cooldown = Math.Max(0f, ejectCooldown);
        if (cooldown > 0f) _cooldownUntil[ejected] = now + cooldown;
        Occupant = taker;
        Requester = Nobody;
        return new BinocularStep
        {
            Outcome = BinocularStepOutcome.Ejected,
            Occupant = ejected,
            Requester = taker,
            Cooldown = cooldown,
            Why = $"fin du décompte, demandeur vivant et près des jumelles : l'occupant est éjecté (délai de {cooldown:0.#} s pour lui seul) et le demandeur prend sa place",
        };
    }

    /// <summary>
    /// L'occupant quitte les jumelles de lui-même : aucun délai. Si quelqu'un attendait et peut
    /// les prendre (vivant, près), elles passent à lui tout de suite ; sinon son attente s'arrête.
    /// </summary>
    public BinocularRelease Release(byte player, bool requesterAlive, bool requesterNear)
    {
        if (player != Occupant || Occupant == Nobody)
        {
            return new BinocularRelease
            {
                WasOccupant = false,
                Why = Occupant == Nobody ? "personne n'avait les jumelles" : "ce joueur n'avait plus les jumelles (éjecté ou remplacé entre-temps)",
            };
        }

        Occupant = Nobody;
        var waiting = Requester;
        Requester = Nobody;
        if (waiting == Nobody)
        {
            return new BinocularRelease { WasOccupant = true, Why = "départ volontaire, sans délai ; jumelles libres" };
        }

        if (requesterAlive && requesterNear)
        {
            Occupant = waiting;
            return new BinocularRelease
            {
                WasOccupant = true,
                HandedTo = waiting,
                Why = "départ volontaire, sans délai ; le joueur qui attendait est près des jumelles : elles passent à lui sans attendre la fin du décompte",
            };
        }

        return new BinocularRelease
        {
            WasOccupant = true,
            CancelledRequester = waiting,
            CancelReason = requesterAlive ? BinocularEndReason.RequesterFar : BinocularEndReason.RequesterDead,
            Why = "départ volontaire, sans délai ; le joueur qui attendait " + (requesterAlive ? "n'est plus près" : "est mort") + " : son attente s'arrête, jumelles libres",
        };
    }

    /// <summary>Réunion : jumelles libres et décompte annulé (les délais d'éjection restent).</summary>
    public BinocularStep Meeting()
    {
        var occupant = Occupant;
        var requester = Requester;
        Occupant = Nobody;
        Requester = Nobody;
        if (occupant == Nobody) return BinocularStep.None;

        return new BinocularStep
        {
            Outcome = BinocularStepOutcome.OccupantFreed,
            Occupant = occupant,
            Requester = requester,
            Reason = BinocularEndReason.Meeting,
            Why = "réunion : jumelles libres" + (requester != Nobody ? ", décompte annulé" : string.Empty),
        };
    }

    private BinocularStep Cancel(BinocularEndReason reason, string why)
    {
        var requester = Requester;
        Requester = Nobody;
        return new BinocularStep
        {
            Outcome = BinocularStepOutcome.Cancelled,
            Occupant = Occupant,
            Requester = requester,
            Reason = reason,
            Why = why + " : décompte annulé, l'occupant garde les jumelles",
        };
    }
}

/// <summary>Zone vue par les jumelles : rectangle centré sur la position de la caméra.</summary>
public readonly struct BinocularView
{
    public BinocularView(float centerX, float centerY, float halfWidth, float halfHeight)
    {
        CenterX = centerX;
        CenterY = centerY;
        HalfWidth = Math.Abs(halfWidth);
        HalfHeight = Math.Abs(halfHeight);
    }

    public float CenterX { get; }
    public float CenterY { get; }
    public float HalfWidth { get; }
    public float HalfHeight { get; }

    /// <summary>Vrai si ce point est dans la zone, agrandie de la marge de chaque côté.</summary>
    public bool Contains(float x, float y, float margin) =>
        Math.Abs(x - CenterX) <= HalfWidth + margin && Math.Abs(y - CenterY) <= HalfHeight + margin;

    /// <summary>
    /// Vrai si ce point est dans le cadran : les deux cercles laissés visibles par le cache des
    /// jumelles, plus petits que l'image de la caméra.
    /// </summary>
    public bool DialContains(float x, float y)
    {
        var scale = HalfHeight / FungleBinocularRules.ScreenHalfHeight;
        var radius = FungleBinocularRules.DialRadius * scale;

        // Par symétrie, on ne regarde que le cercle du côté du point.
        var dx = Math.Abs(x - CenterX) - FungleBinocularRules.DialCenterOffset * scale;
        var dy = y - CenterY;
        return dx * dx + dy * dy <= radius * radius;
    }

    public override string ToString() =>
        FormattableString.Invariant($"centre ({CenterX:0.00} ; {CenterY:0.00}), {2 * HalfWidth:0.00} x {2 * HalfHeight:0.00}");
}

/// <summary>
/// Temps passé sans interruption dans le cadran du même observateur : le reflet ne s'affiche
/// qu'après le délai réglé. Le temps est donné de l'extérieur. Logique pure, testée.
/// </summary>
public sealed class GlintTimer
{
    private float _since;

    /// <summary>Observateur dont le cadran contient le joueur, ou <see cref="BinocularArbiter.Nobody"/>.</summary>
    public byte Viewer { get; private set; } = BinocularArbiter.Nobody;

    /// <summary>Le joueur n'est plus vu : tout repart de zéro.</summary>
    public void Reset() => Viewer = BinocularArbiter.Nobody;

    /// <summary>Secondes passées dans le cadran (0 si personne ne le voit).</summary>
    public float Elapsed(float now) => Viewer == BinocularArbiter.Nobody ? 0f : Math.Max(0f, now - _since);

    /// <summary>Le joueur est dans le cadran de cet observateur ; vrai si le délai est écoulé.</summary>
    public bool Seen(byte viewer, float now, float delay)
    {
        if (viewer == BinocularArbiter.Nobody)
        {
            Reset();
            return false;
        }

        if (viewer != Viewer)
        {
            Viewer = viewer;
            _since = now;
        }

        return Elapsed(now) >= Math.Max(0f, delay);
    }
}

/// <summary>Petites décisions des jumelles de The Fungle. Logique pure, testée.</summary>
public static class FungleBinocularRules
{
    // Fenêtre des jumelles, relevée dans les fichiers du jeu (mini-jeu « FungleSecurity ») : la vue
    // est un carré de 7,5 de côté ; le cache « binoculars » n'en laisse voir que deux cercles.

    /// <summary>Demi-hauteur du carré où la vue est dessinée, dans la fenêtre.</summary>
    public const float ScreenHalfHeight = 3.75f;

    /// <summary>Écart de chaque cercle du cadran au centre de la fenêtre.</summary>
    public const float DialCenterOffset = 1.39f;

    /// <summary>Rayon de chaque cercle du cadran, dans la fenêtre.</summary>
    public const float DialRadius = 1.675f;

    /// <summary>
    /// Où poser la caméra pendant que la fenêtre s'ouvre. La caméra est attachée à la fenêtre, qui
    /// monte de 8 à l'ouverture : on retire d'avance ce qu'il lui reste à parcourir, sinon la vue
    /// finit 8 plus haut à chaque ouverture et sort de la carte (défaut de la 0.1.2).
    /// </summary>
    public static (float X, float Y) CameraDuringOpening(float targetX, float targetY, float remainingX, float remainingY) =>
        (targetX - remainingX, targetY - remainingY);

    /// <summary>
    /// Ce point est-il à l'intérieur de la limite de la vue (contour refermé) ? La limite du jeu est
    /// une simple ligne : une vue placée de l'autre côté n'est jamais ramenée. Contour inconnu : vrai.
    /// </summary>
    public static bool InsideBoundary(IReadOnlyList<(float X, float Y)> contour, float x, float y)
    {
        if (contour.Count < 3) return true;

        var inside = false;
        for (int i = 0, j = contour.Count - 1; i < contour.Count; j = i++)
        {
            var a = contour[i];
            var b = contour[j];
            if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }

        return inside;
    }

    /// <summary>Écart toléré en plus de la distance d'usage de la console (retard réseau).</summary>
    public const float NearTolerance = 0.25f;

    /// <summary>Envoi de la position de la vue : au plus souvent toutes les 0,2 s...</summary>
    public const float MoveInterval = 0.2f;

    /// <summary>... et seulement si elle a bougé d'au moins cette distance.</summary>
    public const float MoveThreshold = 0.05f;

    /// <summary>Taille de la vue d'après la caméra : demi-hauteur = taille orthographique, demi-largeur selon le format.</summary>
    public static (float HalfWidth, float HalfHeight) ViewHalfSize(float orthographicSize, float aspect)
    {
        var halfHeight = Math.Abs(orthographicSize);
        var ratio = aspect > 0.01f ? aspect : 1f;
        return (halfHeight * ratio, halfHeight);
    }

    /// <summary>Le camp de ce joueur est-il concerné par le réglage « Qui voit le reflet » ?</summary>
    public static bool AudienceIncludes(GlintAudience audience, BinocularCamp camp) => audience switch
    {
        GlintAudience.Everyone => true,
        GlintAudience.ImpostorsAndNeutrals => camp is BinocularCamp.Impostor or BinocularCamp.Neutral,
        GlintAudience.Impostors => camp == BinocularCamp.Impostor,
        _ => false,
    };

    /// <summary>
    /// Le joueur local voit-il le reflet ? Il faut qu'il soit vivant, hors réunion, de l'un des
    /// camps choisis, qu'il ne regarde pas lui-même aux jumelles et qu'il soit dans le cadran
    /// d'un autre joueur (le délai est tenu par <see cref="GlintTimer"/>).
    /// </summary>
    public static bool ShowsGlint(GlintAudience audience, BinocularCamp camp, bool alive, bool inMeeting, bool viewingHimself, bool insideOtherView) =>
        AudienceIncludes(audience, camp) && alive && !inMeeting && !viewingHimself && insideOtherView;

    /// <summary>Le demandeur est-il assez près des jumelles ?</summary>
    public static bool IsNear(float distance, float usableDistance) => distance <= usableDistance + NearTolerance;

    /// <summary>Faut-il envoyer la position de la vue aux autres joueurs ?</summary>
    public static bool ShouldSendMove(float movedDistance, float secondsSinceLastSend) =>
        movedDistance >= MoveThreshold && secondsSinceLastSend >= MoveInterval;

    /// <summary>Secondes affichées pour un décompte : arrondi au-dessus, jamais négatif.</summary>
    /// <summary>
    /// Durée complète du délai sur le bouton des jumelles, pour le remplissage : le réglage, ou
    /// le reste annoncé s'il est plus long (réglage changé depuis) ou si le réglage est nul.
    /// </summary>
    public static float ButtonCooldownTotal(float announcedLeft, float setting) => Math.Max(announcedLeft, setting);

    public static int SecondsShown(float remaining) => remaining <= 0f ? 0 : (int)Math.Ceiling(remaining - 0.0001f);
}

/// <summary>Outil de développement « Jumelles de The Fungle (essai seul) ».</summary>
public enum DevBinocularMode
{
    Off = 0,

    /// <summary>Un joueur de test réclame les jumelles pendant que l'hôte les regarde.</summary>
    TestClaims = 1,

    /// <summary>Un joueur de test reprend les jumelles peu après que l'hôte les a quittées, et les garde un moment.</summary>
    TestTakesAfterYou = 2,
}

/// <summary>Ce que fait le joueur de test de l'outil des jumelles.</summary>
public enum DevBinocularAction
{
    None,
    TestRequests,
    TestReleases,
}

/// <summary>Décisions de l'outil de développement des jumelles. Logique pure, testée.</summary>
public static class DevBinocularRules
{
    /// <summary>Attente avant que le joueur de test réclame les jumelles occupées par l'hôte.</summary>
    public const float ClaimAfter = 2f;

    /// <summary>Attente avant que le joueur de test reprenne les jumelles quittées par l'hôte.</summary>
    public const float TakeAfter = 3f;

    /// <summary>Durée pendant laquelle le joueur de test garde les jumelles.</summary>
    public const float HoldFor = 30f;

    /// <param name="hostOccupant">L'hôte a les jumelles.</param>
    /// <param name="testOccupant">Le joueur de test a les jumelles.</param>
    /// <param name="free">Personne n'a les jumelles.</param>
    /// <param name="someoneWaiting">Un décompte d'éjection est en cours.</param>
    /// <param name="lastOccupantWasHost">Le dernier à avoir quitté les jumelles est l'hôte.</param>
    /// <param name="alreadyDoneThisTurn">Le joueur de test a déjà réclamé ou repris pendant ce tour (évite de recommencer en boucle).</param>
    /// <param name="secondsSinceChange">Secondes depuis le dernier changement d'occupant.</param>
    public static DevBinocularAction Decide(
        DevBinocularMode mode,
        bool hostOccupant,
        bool testOccupant,
        bool free,
        bool someoneWaiting,
        bool lastOccupantWasHost,
        bool alreadyDoneThisTurn,
        float secondsSinceChange)
    {
        if (mode == DevBinocularMode.Off) return DevBinocularAction.None;

        if (testOccupant) return secondsSinceChange >= HoldFor ? DevBinocularAction.TestReleases : DevBinocularAction.None;

        if (alreadyDoneThisTurn || someoneWaiting) return DevBinocularAction.None;

        return mode switch
        {
            DevBinocularMode.TestClaims when hostOccupant && secondsSinceChange >= ClaimAfter => DevBinocularAction.TestRequests,
            DevBinocularMode.TestTakesAfterYou when free && lastOccupantWasHost && secondsSinceChange >= TakeAfter => DevBinocularAction.TestRequests,
            _ => DevBinocularAction.None,
        };
    }
}
