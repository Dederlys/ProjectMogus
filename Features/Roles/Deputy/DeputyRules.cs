using System;

namespace ProjetMogus.Features.Roles.Deputy;

/// <summary>Quand l'Adjoint devient Shérif, une fois le dernier Shérif disparu.</summary>
public enum DeputyPromotion
{
    /// <summary>Jamais.</summary>
    Never,

    /// <summary>Tout de suite, à la mort (ou la déconnexion) du dernier Shérif.</summary>
    Immediately,

    /// <summary>À la fin de la réunion suivante.</summary>
    AfterMeeting,
}

/// <summary>Ce que devient un clic sur un bouton d'action du joueur menotté.</summary>
public enum CuffClick
{
    /// <summary>Le clic passe : aucune menotte active ni en attente, ou le clic n'est pas contrôlé.</summary>
    Passes,

    /// <summary>Le clic est annulé et une menotte en attente se déclenche.</summary>
    Triggers,

    /// <summary>Le clic est annulé : des menottes sont déjà actives.</summary>
    Blocked,
}

/// <summary>Pourquoi un message de pose de menottes est refusé (ou <see cref="None"/> s'il est accepté).</summary>
public enum CuffRefusal
{
    /// <summary>Accepté.</summary>
    None,

    /// <summary>L'expéditeur n'a pas (ou plus) le bouton Menotter.</summary>
    NoCuffButton,

    /// <summary>L'expéditeur est mort ou parti.</summary>
    SenderDead,

    /// <summary>La cible est morte, partie ou inconnue.</summary>
    TargetGone,

    /// <summary>Une réunion est en cours.</summary>
    Meeting,

    /// <summary>L'expéditeur n'a plus de menottes.</summary>
    NoCuffsLeft,
}

/// <summary>Ce qui remet à zéro les menottes d'un joueur.</summary>
public enum CuffReset
{
    /// <summary>Début de réunion : les menottes actives s'arrêtent, celles en attente restent.</summary>
    MeetingStart,

    /// <summary>Mort ou départ de la cible : tout est oublié.</summary>
    Death,
}

/// <summary>Ce que déclenche la disparition d'un Shérif, selon le réglage et le moment.</summary>
public enum PromotionCheck
{
    /// <summary>Rien pour l'instant (réglage « jamais », ou on attend la fin de la réunion).</summary>
    None,

    /// <summary>Vérifier tout de suite (réglage « tout de suite »).</summary>
    Now,

    /// <summary>Vérifier comme en fin de réunion : le Shérif meurt pendant l'éjection, qui suit la réunion.</summary>
    AsMeetingEnd,
}

/// <summary>
/// Règles de l'Adjoint, d'après Better Other Roles (voir docs/regles-roles-bor.md, avec les
/// écarts voulus : rôle à part entière, menottes en attente gardées d'une manche à l'autre, mort
/// de la cible oubliée). L'Adjoint menotte un joueur sans que celui-ci le sache ; au prochain
/// clic de la cible sur un bouton d'action, les menottes se déclenchent et bloquent ses boutons
/// pendant la durée réglée. Si le Shérif disparaît, l'Adjoint peut le remplacer.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class DeputyRules
{
    /// <summary>Menottes qu'il reste à ce joueur : réglage moins celles déjà posées, jamais négatif.</summary>
    public static int CuffsLeft(int max, int used) => Math.Max(0, max - used);

    /// <summary>
    /// Vrai si le joueur a le bouton « Menotter » : il est Adjoint, ou Shérif ancien Adjoint
    /// quand le réglage lui laisse ses menottes.
    /// </summary>
    public static bool HasCuffs(bool isDeputy, bool isPromotedSheriff, bool keepsCuffs) =>
        isDeputy || (isPromotedSheriff && keepsCuffs);

    /// <summary>Rôle écrit dans le résumé de fin : « Adjoint → Shérif » pour un Adjoint promu, son rôle seul sinon.</summary>
    public static string RoleHistory(string role, string deputy, bool isPromotedSheriff) =>
        isPromotedSheriff ? $"{deputy} → {role}" : role;

    /// <summary>Vrai si l'Adjoint peut poser des menottes : il lui en reste, une cible vivante est à portée, il peut bouger.</summary>
    public static bool CanCuff(int cuffsLeft, bool targetAlive, bool canMove) =>
        cuffsLeft > 0 && targetAlive && canMove;

    /// <summary>
    /// Raison du refus d'un message de pose, dans l'ordre où on la vérifie, ou
    /// <see cref="CuffRefusal.None"/> si l'expéditeur a le bouton et est vivant, la cible est
    /// vivante, aucune réunion n'est en cours et il lui restait une menotte.
    /// </summary>
    public static CuffRefusal RefusalOf(bool senderHasCuffs, bool senderAlive, bool targetAlive, bool inMeeting, int cuffsLeft)
    {
        if (!senderHasCuffs) return CuffRefusal.NoCuffButton;
        if (!senderAlive) return CuffRefusal.SenderDead;
        if (!targetAlive) return CuffRefusal.TargetGone;
        if (inMeeting) return CuffRefusal.Meeting;
        return cuffsLeft > 0 ? CuffRefusal.None : CuffRefusal.NoCuffsLeft;
    }

    /// <summary>Vrai si le message de pose est accepté (voir <see cref="RefusalOf"/>).</summary>
    public static bool AcceptsCuff(bool senderHasCuffs, bool senderAlive, bool targetAlive, bool inMeeting, int cuffsLeft) =>
        RefusalOf(senderHasCuffs, senderAlive, targetAlive, inMeeting, cuffsLeft) == CuffRefusal.None;

    /// <summary>
    /// Ce que devient un clic du joueur local sur un bouton d'action. Le clic passe sans rien
    /// consommer si le bouton n'est pas utilisable (un bouton grisé ne fait rien), si le joueur
    /// est mort, si une réunion ou une éjection est en cours, ou s'il sort d'un évent (sortir
    /// reste toujours possible). Sinon : bloqué si des menottes sont actives, déclenche une
    /// menotte en attente s'il y en a, passe sinon. Un clic bloqué ne consomme pas la suivante.
    /// </summary>
    public static CuffClick Resolve(bool buttonUsable, bool alive, bool inMeetingOrExile, bool leavesVent, int pending, float activeSecondsLeft)
    {
        if (!buttonUsable || !alive || inMeetingOrExile || leavesVent) return CuffClick.Passes;
        if (activeSecondsLeft > 0f) return CuffClick.Blocked;
        return pending > 0 ? CuffClick.Triggers : CuffClick.Passes;
    }

    /// <summary>Menottes en attente après un déclenchement : une de moins.</summary>
    public static int PendingAfterTrigger(int pending) => Math.Max(0, pending - 1);

    /// <summary>Secondes restantes après cette image, jamais négatives.</summary>
    public static float SecondsAfterTick(float secondsLeft, float deltaTime) => Math.Max(0f, secondsLeft - deltaTime);

    /// <summary>Secondes affichées sur la ligne « Menotté » : arrondi au-dessus, au moins 1 tant qu'il reste du temps.</summary>
    public static int SecondsShown(float secondsLeft) => secondsLeft <= 0f ? 0 : Math.Max(1, (int)Math.Ceiling(secondsLeft));

    /// <summary>
    /// Menottes d'un joueur après une remise à zéro : les actives s'arrêtent toujours ; celles
    /// en attente restent au début d'une réunion et sont oubliées à sa mort.
    /// </summary>
    public static (int Pending, float ActiveSeconds) AfterReset(CuffReset reason, int pending) =>
        reason == CuffReset.MeetingStart ? (Math.Max(0, pending), 0f) : (0, 0f);

    /// <summary>
    /// Ce que déclenche la disparition d'un Shérif : vérification immédiate avec le réglage
    /// « tout de suite » ; avec « après la réunion », une mort pendant l'éjection (qui suit la
    /// réunion) compte comme une fin de réunion ; sinon on attend la fin de la réunion suivante.
    /// </summary>
    public static PromotionCheck WhenSheriffLost(DeputyPromotion mode, bool duringExile) => mode switch
    {
        DeputyPromotion.Immediately => PromotionCheck.Now,
        DeputyPromotion.AfterMeeting when duringExile => PromotionCheck.AsMeetingEnd,
        _ => PromotionCheck.None,
    };

    /// <summary>
    /// Vrai si l'Adjoint compte comme vivant pour la promotion : ni mort, ni parti, ni en train
    /// d'être éjecté (en fin de réunion il est encore vivant, mais va mourir à l'éjection).
    /// </summary>
    public static bool CountsAsAlive(bool isDead, bool disconnected, bool beingExiled) =>
        !isDead && !disconnected && !beingExiled;

    /// <summary>
    /// Vrai si l'Adjoint est promu tout de suite : réglage « tout de suite », Adjoint vivant pas
    /// encore promu, et plus aucun Shérif vivant.
    /// </summary>
    public static bool PromotesNow(DeputyPromotion mode, bool deputyAlive, bool alreadyPromoted, bool anySheriffAlive) =>
        mode == DeputyPromotion.Immediately && deputyAlive && !alreadyPromoted && !anySheriffAlive;

    /// <summary>
    /// Vrai si l'Adjoint est promu à la fin de cette réunion : réglage « après la réunion
    /// suivante », un Shérif a disparu depuis le début de la partie, Adjoint vivant pas encore
    /// promu, et plus aucun Shérif vivant.
    /// </summary>
    public static bool PromotesAfterMeeting(DeputyPromotion mode, bool sheriffWasLost, bool deputyAlive, bool alreadyPromoted, bool anySheriffAlive) =>
        mode == DeputyPromotion.AfterMeeting && sheriffWasLost && deputyAlive && !alreadyPromoted && !anySheriffAlive;

    /// <summary>
    /// Vrai si les boutons du nouveau Shérif peuvent être affichés tout de suite : hors réunion
    /// et hors éjection. Sinon on attend la reprise de la manche, où le jeu réaffiche l'interface.
    /// </summary>
    public static bool ShowsHudNow(bool inMeeting, bool inExile) => !inMeeting && !inExile;

    /// <summary>
    /// Vrai si, à la reprise de la manche, il faut afficher les boutons d'une promotion faite
    /// pendant une réunion ou une éjection : promotion en attente d'affichage, plus de réunion ni
    /// d'éjection, et l'interface du jeu est revenue (le jeu a réactivé ses propres boutons).
    /// </summary>
    public static bool ShowsDeferredHud(bool deferred, bool inMeeting, bool inExile, bool gameHudActive) =>
        deferred && !inMeeting && !inExile && gameHudActive;
}
