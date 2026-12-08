using System;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>Pourquoi l'outil « Rôle » refuse un changement demandé par l'hôte.</summary>
public enum DevRoleRefusal
{
    /// <summary>Changement accepté.</summary>
    None,

    /// <summary>Ce n'est pas une partie locale avec joueurs de test, ou le joueur n'en est pas l'hôte.</summary>
    NotTestGame,

    /// <summary>Le rôle choisi est inconnu du jeu.</summary>
    UnknownRole,

    /// <summary>Une réunion ou une éjection est en cours.</summary>
    Meeting,

    /// <summary>L'hôte est mort : son rôle de fantôme ne change pas.</summary>
    HostDead,
}

/// <summary>Ce que fait un choix de modificateur dans la fenêtre de l'outil « Rôle ».</summary>
public enum DevModifierChange
{
    /// <summary>L'hôte ne le porte pas : il le reçoit.</summary>
    Add,

    /// <summary>L'hôte le porte : il le perd.</summary>
    Remove,
}

/// <summary>
/// Outil de développement « Rôle » : dans une partie locale avec joueurs de test, l'hôte change
/// de rôle ou de modificateur en pleine partie, par exemple pour tuer en imposteur puis devenir
/// Médium ou Vautour. Un hôte mort garde son rôle de fantôme : le ressusciter (le jeu a un
/// PlayerControl.Revive, mais local, sans message réseau, et qui laisse le corps et le rôle de
/// fantôme à défaire) serait trop fragile pour un outil de test. Les modificateurs, eux, restent
/// modifiables mort. Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class DevRoleRules
{
    /// <summary>
    /// Vrai si le bouton « Rôle » s'affiche : mêmes conditions que le bouton « Fin » (hôte d'une
    /// partie locale, en partie, avec des joueurs de test présents), vivant ou mort.
    /// </summary>
    public static bool ShowsButton(bool localHost, bool inGame, bool hasTestPlayers) =>
        localHost && inGame && hasTestPlayers;

    /// <summary>Chez l'hôte, au choix d'un rôle : refus éventuel, avant tout envoi.</summary>
    public static DevRoleRefusal CheckRole(bool buttonShown, bool roleKnown, bool inMeeting, bool hostAlive)
    {
        if (!buttonShown) return DevRoleRefusal.NotTestGame;
        if (!roleKnown) return DevRoleRefusal.UnknownRole;
        if (inMeeting) return DevRoleRefusal.Meeting;
        return hostAlive ? DevRoleRefusal.None : DevRoleRefusal.HostDead;
    }

    /// <summary>
    /// Chez chaque joueur, à la réception du changement de rôle : il vient de l'hôte, vivant,
    /// pour un rôle connu, pendant une partie. Pas de contrôle de réunion ici : l'hôte a déjà
    /// refusé en réunion, et un message qui croiserait le début d'une réunion doit donner le même
    /// résultat chez tous.
    /// </summary>
    public static bool AcceptsRole(bool senderIsHost, bool senderAlive, bool roleKnown, bool gameRunning) =>
        senderIsHost && senderAlive && roleKnown && gameRunning;

    /// <summary>Chez l'hôte, au choix d'un modificateur : permis mort, refusé en réunion.</summary>
    public static DevRoleRefusal CheckModifier(bool buttonShown, bool inMeeting)
    {
        if (!buttonShown) return DevRoleRefusal.NotTestGame;
        return inMeeting ? DevRoleRefusal.Meeting : DevRoleRefusal.None;
    }

    /// <summary>Un modificateur porté est retiré, un modificateur absent est ajouté.</summary>
    public static DevModifierChange ModifierChange(bool worn) => worn ? DevModifierChange.Remove : DevModifierChange.Add;

    /// <summary>
    /// Utilisations d'un bouton du nouveau rôle : un bouton à utilisations limitées repart au
    /// réglage (MiraAPI ne le fait qu'à la création du bouton, et le mod au début de la partie) ;
    /// un bouton sans limite garde son compteur.
    /// </summary>
    public static int UsesAfterChange(bool limitedUses, int maxUses, int usesLeft) =>
        limitedUses ? Math.Max(0, maxUses) : usesLeft;

    /// <summary>Le refus en clair, pour le journal.</summary>
    public static string Explain(DevRoleRefusal refusal) => refusal switch
    {
        DevRoleRefusal.None => "accepté",
        DevRoleRefusal.NotTestGame => "refusé : pas l'hôte d'une partie locale avec joueurs de test",
        DevRoleRefusal.UnknownRole => "refusé : rôle inconnu du jeu",
        DevRoleRefusal.Meeting => "refusé : réunion ou éjection en cours",
        _ => "refusé : l'hôte est mort, son rôle de fantôme ne change pas (pas de résurrection)",
    };
}
