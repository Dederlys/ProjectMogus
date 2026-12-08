namespace ProjetMogus.Features.Roles.Thief;

/// <summary>Ce qui arrive quand le Voleur clique sur un joueur.</summary>
public enum ThiefOutcome
{
    /// <summary>La cible est un tueur : le Voleur prend son rôle et son camp, la cible meurt.</summary>
    Steals,

    /// <summary>La cible porte le bouclier du Médecin : rien n'est volé, personne ne meurt.</summary>
    ShieldStops,

    /// <summary>La cible n'est pas un tueur : elle survit, le Voleur meurt.</summary>
    ThiefDies,
}

/// <summary>Étape du Voleur, pour ses tâches.</summary>
public enum ThiefTaskStage
{
    /// <summary>Encore Voleur, vivant.</summary>
    Thief,

    /// <summary>A volé un rôle d'équipier (le Shérif).</summary>
    BecameCrewmate,

    /// <summary>A volé un rôle d'imposteur.</summary>
    BecameImpostor,

    /// <summary>Mort sans avoir volé (cible innocente, ou tué).</summary>
    DiedAsThief,
}

/// <summary>Ce que valent les tâches du Voleur à une étape donnée.</summary>
/// <param name="CountForCrew">Ses tâches entrent dans la barre de l'équipage (total et faites).</param>
/// <param name="OpensTaskConsoles">Il peut ouvrir ses consoles de tâche, qu'il voit alors en surbrillance.</param>
public readonly record struct ThiefTaskAccess(bool CountForCrew, bool OpensTaskConsoles);

/// <summary>
/// Règles du Voleur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : neutre sans
/// victoire propre, il doit tuer un tueur pour prendre son rôle, puis gagner avec son nouveau
/// camp. Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class ThiefRules
{
    /// <summary>
    /// Résultat du clic : le bouclier du Médecin arrête tout ; sinon un imposteur est toujours
    /// volable, le Shérif seulement si le réglage le permet ; toute autre cible coûte la vie au
    /// Voleur.
    /// </summary>
    public static ThiefOutcome Resolve(bool targetIsImpostor, bool targetIsSheriff, bool canStealSheriff, bool targetShielded)
    {
        if (targetShielded) return ThiefOutcome.ShieldStops;
        if (targetIsImpostor || (targetIsSheriff && canStealSheriff)) return ThiefOutcome.Steals;
        return ThiefOutcome.ThiefDies;
    }

    /// <summary>
    /// Vrai si le vol annoncé est retenu par chaque joueur : il vient du Voleur vivant, vise un
    /// joueur vivant connu, hors réunion.
    /// </summary>
    public static bool AcceptsSteal(bool senderIsThief, bool senderAlive, bool targetAlive, bool inMeeting) =>
        senderIsThief && senderAlive && targetAlive && !inMeeting;

    /// <summary>Le Voleur ne gagne jamais tant qu'il est Voleur : il lui faut d'abord un rôle volé.</summary>
    public static bool WinsAsThief() => false;

    /// <summary>
    /// Rôle écrit dans le résumé de fin : « Voleur → Imposteur » pour un ancien Voleur,
    /// « Ninja → Déchu » pour sa victime, qui n'a plus ce rôle (retour du 7 décembre 2026).
    /// </summary>
    public static string RoleHistory(string role, string thief, string fallen, bool wasThief, bool wasRobbed) =>
        (wasThief ? $"{thief} → " : string.Empty) + role + (wasRobbed ? $" → {fallen}" : string.Empty);

    // --- Tâches (demande de l'utilisateur, 4 décembre 2026) ------------------------------------
    // « Le Thief doit avoir des tâches au cas où il vole le rôle du sheriff mais s'il devient
    // imposteur il n'a pas besoin de les finir et ne les voit plus en surbrillance en se
    // déplaçant. Il voit toujours où il en était dans sa progression en ouvrant la carte
    // globale ou le menu des sabotages. »

    /// <summary>
    /// Où en est ce joueur, pour ses tâches : il n'a rien volé (vivant ou mort), ou il a volé un
    /// rôle d'équipier (le Shérif) ou d'imposteur. Un ancien Voleur mort garde l'étape de son
    /// rôle volé : son fantôme suit alors les règles ordinaires de ce camp.
    /// </summary>
    public static ThiefTaskStage StageOf(bool stole, bool stolenRoleIsImpostor, bool isDead)
    {
        if (!stole) return isDead ? ThiefTaskStage.DiedAsThief : ThiefTaskStage.Thief;
        return stolenRoleIsImpostor ? ThiefTaskStage.BecameImpostor : ThiefTaskStage.BecameCrewmate;
    }

    /// <summary>
    /// Ce que valent ses tâches à cette étape. Voleur : de vraies tâches qu'il peut faire et voit
    /// en surbrillance, sans qu'elles comptent pour l'équipage (un neutre ne doit pas pouvoir le
    /// faire gagner). Devenu équipier : elles comptent dès le vol, celles déjà faites comprises.
    /// Devenu imposteur : plus rien à finir, consoles fermées et sans surbrillance (comme un
    /// imposteur), mais la liste garde où il en était (le jeu la montre aussi sur la carte et la
    /// carte des sabotages). Mort sans avoir volé : fantôme neutre, sans tâches à finir.
    /// </summary>
    public static ThiefTaskAccess TasksAt(ThiefTaskStage stage) => stage switch
    {
        ThiefTaskStage.Thief => new ThiefTaskAccess(CountForCrew: false, OpensTaskConsoles: true),
        ThiefTaskStage.BecameCrewmate => new ThiefTaskAccess(CountForCrew: true, OpensTaskConsoles: true),
        _ => new ThiefTaskAccess(CountForCrew: false, OpensTaskConsoles: false),
    };

    /// <summary>
    /// Vrai si ce joueur peut se servir de cette console : les consoles ouvertes aux imposteurs
    /// (réparations de sabotage) le restent toujours ; les autres suivent <see cref="TasksAt"/>.
    /// La surbrillance suit la même réponse (le jeu ne l'allume que pour une console utilisable).
    /// </summary>
    public static bool CanUseConsole(ThiefTaskStage stage, bool consoleAllowsImpostors) =>
        consoleAllowsImpostors || TasksAt(stage).OpensTaskConsoles;

    public static string Explain(ThiefTaskStage stage) => stage switch
    {
        ThiefTaskStage.Thief => "Voleur : vraies tâches, faisables et en surbrillance, mais hors du décompte de l'équipage (il est neutre)",
        ThiefTaskStage.BecameCrewmate => "devenu équipier : ses tâches comptent dès maintenant pour l'équipage, celles déjà faites comprises, et il continue où il en était",
        ThiefTaskStage.BecameImpostor => "devenu imposteur : plus de tâches à finir, hors du décompte, consoles de tâche fermées et sans surbrillance ; sa liste garde où il en était, visible aussi sur la carte et la carte des sabotages",
        _ => "mort sans avoir volé : fantôme neutre, tâches hors du décompte, consoles de tâche fermées",
    };

    public static string Explain(ThiefOutcome outcome) => outcome switch
    {
        ThiefOutcome.Steals => "la cible est un tueur : le Voleur prend son rôle et son camp, la cible meurt",
        ThiefOutcome.ShieldStops => "la cible porte le bouclier du Médecin : rien n'est volé, personne ne meurt",
        _ => "la cible n'est pas un tueur (ou le Shérif n'est pas volable) : elle survit, le Voleur meurt",
    };
}
