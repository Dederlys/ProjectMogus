using System;

namespace ProjetMogus.Features.Roles.Undertaker;

/// <summary>
/// Règles du Croque-mort, d'après Better Other Roles (voir docs/regles-roles-bor.md, lot 5) et
/// la demande de l'utilisateur : il saisit un cadavre proche et le traîne derrière lui, puis le
/// lâche ailleurs. Pendant qu'il traîne, il ne tue pas et sa vitesse est multipliée par le
/// réglage. Il peut emprunter les évents avec le cadavre (réglage, oui par défaut, demande de
/// l'utilisateur du 4 décembre 2026) : le cadavre disparaît avec lui dans l'évent, voyage avec
/// lui d'évent en évent et réapparaît à sa sortie. Écarts voulus : la vitesse est un
/// pourcentage de la vitesse normale (100 % par défaut), le cadavre est à 0,4 unité derrière
/// lui, et le cadavre se lâche là où il est, sans contrôle de distance ni de mur.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class UndertakerRules
{
    /// <summary>Délai du bouton entre deux clics, contre le double clic.</summary>
    public const float ClickDelay = 0.5f;

    /// <summary>Distance entre le Croque-mort et le cadavre traîné, derrière lui.</summary>
    public const float BehindDistance = 0.4f;

    /// <summary>Déplacement en dessous duquel une image ne compte pas comme un pas (secousses du réseau).</summary>
    public const float MinStep = 0.002f;

    /// <summary>Bornes du réglage de vitesse, en pourcentage de la vitesse normale.</summary>
    public const float MinSpeedPercent = 50f;
    public const float MaxSpeedPercent = 150f;

    /// <summary>Vrai si un cadavre est à portée : assez près et sans mur entre les deux.</summary>
    public static bool InReach(float distance, float radius, bool wallBetween) => distance <= radius && !wallBetween;

    /// <summary>Vrai si le Croque-mort peut saisir un cadavre : un cadavre à portée, rien en main, il peut bouger, hors d'un évent.</summary>
    public static bool CanGrab(bool bodyInReach, bool dragging, bool canMove, bool inVent) =>
        bodyInReach && !dragging && canMove && !inVent;

    /// <summary>Vrai si le Croque-mort peut lâcher : il traîne un cadavre, peut bouger et n'est pas dans un évent.</summary>
    public static bool CanDrop(bool dragging, bool canMove, bool inVent) => dragging && canMove && !inVent;

    /// <summary>
    /// Vrai si la saisie annoncée est retenue par chaque joueur : Croque-mort vivant, hors
    /// réunion, aucun cadavre déjà traîné, et ce cadavre existe chez ce joueur.
    /// </summary>
    public static bool AcceptsDrag(bool senderIsUndertaker, bool senderAlive, bool inMeeting, bool alreadyDragging, bool bodyFound) =>
        senderIsUndertaker && senderAlive && !inMeeting && !alreadyDragging && bodyFound;

    /// <summary>Vrai si le lâcher annoncé est retenu : il vient de celui qui traîne le cadavre.</summary>
    public static bool AcceptsDrop(bool senderIsDragger) => senderIsDragger;

    /// <summary>
    /// Vrai si le transport continue, chez chaque joueur : celui qui traîne est toujours un
    /// Croque-mort vivant et connecté, le cadavre existe encore, et aucune réunion n'a commencé.
    /// </summary>
    public static bool DragContinues(bool draggerIsUndertaker, bool draggerAlive, bool draggerConnected, bool bodyExists, bool inMeeting) =>
        draggerIsUndertaker && draggerAlive && draggerConnected && bodyExists && !inMeeting;

    /// <summary>Multiplicateur de vitesse pendant le transport, d'après le réglage en pourcentage (borné).</summary>
    public static float SpeedFactor(float percent) => Math.Clamp(percent, MinSpeedPercent, MaxSpeedPercent) / 100f;

    /// <summary>Vrai si le bouton de meurtre est bloqué : le joueur traîne un cadavre.</summary>
    public static bool BlocksKill(bool dragging) => dragging;

    /// <summary>Vrai si les évents sont interdits à ce joueur : il traîne un cadavre et le réglage ne les permet pas.</summary>
    public static bool BlocksVent(bool dragging, bool ventsAllowedWhileDragging) => dragging && !ventsAllowedWhileDragging;

    /// <summary>
    /// Vrai si le cadavre traîné est caché, chez chaque joueur : son Croque-mort est dans un évent
    /// (le jeu le dit à tous, <c>PlayerControl.inVent</c>). Caché, il ne se voit pas, ne se signale
    /// pas, ne se mange pas ; il réapparaît dès que le Croque-mort sort, ou que le transport s'arrête.
    /// </summary>
    public static bool HidesBody(bool dragging, bool draggerInVent) => dragging && draggerInVent;

    /// <summary>
    /// Direction du dernier déplacement (vecteur de longueur 1), mise à jour par le pas de cette
    /// image s'il est assez grand ; sinon la précédente est gardée (nulle tant qu'il n'a pas bougé).
    /// </summary>
    public static (float X, float Y)? NewDirection((float X, float Y)? previous, float dx, float dy)
    {
        var length = (float)Math.Sqrt((dx * dx) + (dy * dy));
        if (length < MinStep) return previous;

        return (dx / length, dy / length);
    }

    /// <summary>
    /// Direction après le pas de cette image. Dans un évent, elle est oubliée : les sauts d'évent
    /// en évent ne sont pas des pas, et à la sortie le cadavre reste sur lui jusqu'à son premier pas.
    /// </summary>
    public static (float X, float Y)? StepDirection((float X, float Y)? previous, float dx, float dy, bool inVent) =>
        inVent ? null : NewDirection(previous, dx, dy);

    /// <summary>
    /// Endroit voulu pour le cadavre : derrière le Croque-mort, à l'opposé de son dernier
    /// déplacement. Dans un évent, sur lui (caché) : il voyage avec lui et réapparaît à l'évent où
    /// il se trouve. Nul (le cadavre ne bouge pas) s'il n'a pas encore bougé.
    /// </summary>
    public static (float X, float Y)? BodySpot(float playerX, float playerY, (float X, float Y)? direction, bool inVent)
    {
        if (inVent) return (playerX, playerY);
        if (!direction.HasValue) return null;

        return (playerX - (direction.Value.X * BehindDistance), playerY - (direction.Value.Y * BehindDistance));
    }

    /// <summary>Endroit final : celui voulu, ou sur le Croque-mort si un mur sépare ce point de lui.</summary>
    public static (float X, float Y) Settle((float X, float Y) spot, float playerX, float playerY, bool wallBetween) =>
        wallBetween ? (playerX, playerY) : spot;
}
