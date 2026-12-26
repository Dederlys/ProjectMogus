using System;

namespace ProjetMogus.Features.Roles.Medic;

/// <summary>Qui voit le contour du bouclier autour du joueur protégé.</summary>
public enum ShieldVisibility
{
    Everyone = 0,
    ShieldedAndMedic = 1,
    Medic = 2,
}

/// <summary>Quand le bouclier posé par le Médecin commence à protéger et à se voir.</summary>
public enum ShieldActivation
{
    /// <summary>Protège et se voit dès le clic.</summary>
    Instantly = 0,

    /// <summary>Protège dès le clic, mais ne se voit (hors Médecin et fantômes) qu'après une réunion.</summary>
    InstantlyVisibleAfterMeeting = 1,

    /// <summary>Ne protège et ne se voit qu'après la réunion suivante.</summary>
    AfterMeeting = 2,
}

/// <summary>
/// Règles du Médecin, d'après Better Other Roles (voir docs/regles-roles-bor.md) : un bouclier
/// posé une fois par partie sur un joueur, qui annule les tentatives de meurtre contre lui.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class MedicRules
{
    /// <summary>Vrai si le Médecin peut poser son bouclier sur ce joueur.</summary>
    public static bool CanShield(int usesLeft, bool targetIsAlive, bool targetIsSelf) =>
        usesLeft > 0 && targetIsAlive && !targetIsSelf;

    /// <summary>Vrai si le bouclier protège dès le clic ; sinon il attend la fin de la réunion suivante.</summary>
    public static bool ActiveOnClick(ShieldActivation activation) => activation != ShieldActivation.AfterMeeting;

    /// <summary>
    /// Vrai si le bouclier posé reste en mémoire : seulement tant que la carte de la partie est
    /// là. Au salon il est oublié, parce que les numéros de joueur y sont redistribués : gardé, il
    /// désignerait un autre Médecin et un autre protégé à la partie suivante (vu le 26 décembre 2026).
    /// </summary>
    public static bool KeepsShield(bool gameMapPresent) => gameMapPresent;

    /// <summary>
    /// Vrai si le bouclier arrête un meurtre : la cible est le joueur protégé, le bouclier est
    /// actif, et le Médecin est vivant si le réglage le retire à sa mort.
    /// </summary>
    public static bool BlocksMurder(bool targetIsShielded, bool shieldActive, bool medicIsDead, bool lostWhenMedicDies) =>
        targetIsShielded && shieldActive && !(medicIsDead && lostWhenMedicDies);

    /// <summary>
    /// Vrai si ce meurtre est de ceux que le bouclier peut arrêter : pas une mort que le joueur
    /// s'inflige lui-même (Shérif qui s'est trompé de cible), où tueur et victime sont le même.
    /// </summary>
    public static bool IsAttack(byte killerId, byte targetId) => killerId != targetId;

    /// <summary>
    /// Vrai si ce joueur voit le contour du bouclier. Le Médecin et les fantômes le voient
    /// toujours ; les autres (protégé compris) selon le réglage, une fois le délai d'affichage
    /// passé, et seulement après une réunion sauf si le bouclier est réglé sur « tout de suite ».
    /// </summary>
    public static bool SeesShield(
        ShieldVisibility visibility,
        ShieldActivation activation,
        bool meetingPassed,
        float secondsSincePlaced,
        float displayDelay,
        bool viewerIsMedic,
        bool viewerIsShielded,
        bool viewerIsDead)
    {
        if (viewerIsMedic || viewerIsDead) return true;
        if (activation != ShieldActivation.Instantly && !meetingPassed) return false;
        if (secondsSincePlaced < displayDelay) return false;

        return visibility switch
        {
            ShieldVisibility.Everyone => true,
            ShieldVisibility.ShieldedAndMedic => viewerIsShielded,
            _ => false,
        };
    }

    /// <summary>
    /// Vrai si ce joueur entend le bruitage de refus d'une tentative arrêtée par le bouclier :
    /// le tueur seul, comme le son d'échec de Better Other Roles (décision de l'utilisateur du
    /// 9 décembre 2026). Ni le Médecin, ni le protégé, ni les fantômes, même s'ils voient l'éclair.
    /// </summary>
    public static bool HearsAttempt(bool viewerIsKiller) => viewerIsKiller;

    /// <summary>
    /// Vrai si le bouton de rôle du tueur lui est rendu tout de suite après une tentative arrêtée
    /// par le bouclier : chez le tueur seul, quand il a frappé avec un bouton du mod (« Tirer » du
    /// Shérif, « Voler » du Voleur). Comme dans Better Other Roles : « ni mort ni délai consommé ».
    /// MiraAPI relance le délai d'un bouton à chaque clic ; sans cela, le tueur attendait un délai
    /// entier pour un coup qui n'a rien fait (signalé par l'utilisateur le 13 décembre 2026). Le
    /// bouton Tuer du jeu n'est pas concerné : son délai ne part qu'après un meurtre réussi.
    /// </summary>
    public static bool GivesButtonBack(bool viewerIsKiller, bool struckWithRoleButton) =>
        viewerIsKiller && struckWithRoleButton;

    /// <summary>
    /// Vrai si ce joueur est prévenu (éclair) d'une tentative de meurtre arrêtée par le
    /// bouclier : le tueur toujours (il doit comprendre pourquoi rien ne s'est passé), les
    /// fantômes toujours, le Médecin et le protégé selon leurs réglages.
    /// </summary>
    public static bool SeesAttempt(
        bool viewerIsKiller,
        bool viewerIsMedic,
        bool viewerIsShielded,
        bool viewerIsDead,
        bool medicSees,
        bool shieldedSees)
    {
        if (viewerIsKiller || viewerIsDead) return true;
        if (viewerIsMedic && medicSees) return true;
        return viewerIsShielded && shieldedSees;
    }

    /// <summary>Secondes écoulées depuis le meurtre, pour le rapport du Médecin : arrondi, jamais négatif.</summary>
    public static int SecondsSinceKill(float now, float killTime) =>
        Math.Max(0, (int)Math.Round(now - killTime, MidpointRounding.AwayFromZero));
}
