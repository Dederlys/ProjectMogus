using System;

namespace ProjetMogus.Features.Roles.Swapper;

/// <summary>
/// Règles de l'Échangeur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : en
/// réunion, il coche deux joueurs ; les votes reçus par l'un et l'autre sont échangés au
/// décompte. Écart voulu par l'utilisateur (9 décembre 2026) : pas de bouton « confirmer », la
/// seconde case cochée vaut confirmation. « Confirmer » désigne ci-dessous ce moment-là.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class SwapperRules
{
    /// <summary>Numéro qui veut dire « personne » dans un choix.</summary>
    public const byte None = 255;

    /// <summary>
    /// Échanges disponibles : ceux du départ, plus un par tranche de tâches finies, moins ceux
    /// déjà dépensés. Pas de maximum.
    /// </summary>
    public static int Charges(int initial, int tasksDone, int tasksPerCharge, int spent)
    {
        var earned = tasksPerCharge > 0 ? Math.Max(0, tasksDone) / tasksPerCharge : 0;
        return Math.Max(0, initial + earned - spent);
    }

    /// <summary>
    /// Vrai si l'Échangeur peut cocher ou décocher ce joueur : lui vivant, un échange disponible,
    /// vote pas encore dépouillé, cible vivante, pas lui-même si le réglage le lui interdit, et
    /// échange pas encore confirmé (après, le choix ne change plus).
    /// </summary>
    public static bool CanSelect(bool swapperAlive, int charges, bool votingOpen, bool targetAlive, bool targetIsSelf, bool onlyOthers, bool confirmed) =>
        swapperAlive && charges > 0 && votingOpen && targetAlive && !(targetIsSelf && onlyOthers) && !confirmed;

    /// <summary>
    /// Vrai si l'Échangeur peut confirmer son échange : lui vivant, un échange disponible, vote
    /// pas encore dépouillé, pas déjà confirmé, deux joueurs différents cochés et vivants.
    /// </summary>
    public static bool CanConfirm(bool swapperAlive, int charges, bool votingOpen, bool confirmed, byte first, byte second, bool firstAlive, bool secondAlive) =>
        swapperAlive && charges > 0 && votingOpen && !confirmed && IsComplete(first, second) && firstAlive && secondAlive;

    /// <summary>
    /// Vrai si la confirmation reçue est retenue par chaque joueur : elle vient de l'Échangeur
    /// vivant, en réunion, une seule fois par réunion, avec deux joueurs différents.
    /// </summary>
    public static bool AcceptsConfirm(bool isSwapper, bool swapperAlive, bool inMeeting, bool alreadyConfirmed, byte first, byte second) =>
        isSwapper && swapperAlive && inMeeting && !alreadyConfirmed && IsComplete(first, second);

    /// <summary>
    /// Choix après un clic : un joueur déjà coché est décoché, sinon il prend la première place
    /// libre ; avec deux joueurs déjà cochés, le clic sur un troisième ne change rien.
    /// </summary>
    public static (byte First, byte Second) Toggle(byte first, byte second, byte clicked)
    {
        if (clicked == None) return (first, second);
        if (clicked == first) return (second, None);
        if (clicked == second) return (first, None);
        if (first == None) return (clicked, None);
        return second == None ? (first, clicked) : (first, second);
    }

    /// <summary>Vrai si deux joueurs différents sont cochés.</summary>
    public static bool IsComplete(byte first, byte second) => first != None && second != None && first != second;

    /// <summary>
    /// Vrai si l'échange confirmé s'applique au décompte : Échangeur encore vivant, deux joueurs
    /// différents, tous deux encore vivants. L'échange est dépensé à la confirmation, qu'il
    /// s'applique ou non (comme dans le mod d'origine).
    /// </summary>
    public static bool IsValidSwap(bool swapperAlive, byte first, byte second, bool firstAlive, bool secondAlive) =>
        swapperAlive && IsComplete(first, second) && firstAlive && secondAlive;

    /// <summary>Joueur qui reçoit ce vote après l'échange : un vote contre l'un va à l'autre, le reste ne bouge pas (vote blanc compris).</summary>
    public static byte SwapSuspect(byte suspect, byte first, byte second)
    {
        if (suspect == first) return second;
        return suspect == second ? first : suspect;
    }

    /// <summary>Durée du glissement des deux cartes aux résultats, comme dans Better Other Roles.</summary>
    public const float SlideSeconds = 1.5f;

    // Écart de chaque carte par rapport à la ligne droite, au milieu du trajet : elles se croisent sans se cacher.
    private const float SlideBend = 0.35f;

    /// <summary>Part du trajet faite à ce moment, de 0 à 1 : départ et arrivée en douceur.</summary>
    public static float SlideProgress(float elapsed)
    {
        var part = Math.Clamp(elapsed / SlideSeconds, 0f, 1f);
        return part * part * (3f - 2f * part);
    }

    /// <summary>Mise en avant de la carte (taille, écart) : nulle au départ et à l'arrivée, 1 à mi-trajet.</summary>
    public static float SlideLift(float progress) => 4f * progress * (1f - progress);

    /// <summary>
    /// Place d'une carte qui va d'un point à l'autre. Le trajet est courbé vers sa propre gauche :
    /// deux cartes qui échangent leurs places passent donc chacune d'un côté.
    /// </summary>
    public static (float X, float Y) SlidePosition(float fromX, float fromY, float toX, float toY, float progress)
    {
        var (dx, dy) = (toX - fromX, toY - fromY);
        var length = MathF.Sqrt(dx * dx + dy * dy);
        var bend = length > 0f ? SlideBend * SlideLift(progress) / length : 0f;
        return (fromX + dx * progress - dy * bend, fromY + dy * progress + dx * bend);
    }

    /// <summary>Vrai si ce joueur peut appeler une réunion d'urgence : l'Échangeur seulement si le réglage le permet.</summary>
    public static bool CanCallMeeting(bool isSwapper, bool optionAllows) => !isSwapper || optionAllows;

    /// <summary>Vrai si ce joueur peut réparer cette panne : l'Échangeur ne répare ni les lumières ni les communications.</summary>
    public static bool CanRepair(bool isSwapper, bool isLightsOrComms) => !isSwapper || !isLightsOrComms;
}
