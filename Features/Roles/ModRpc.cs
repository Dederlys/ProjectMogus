namespace ProjetMogus.Features.Roles;

/// <summary>
/// Numéros des messages que le mod envoie entre joueurs (Reactor, attribut MethodRpc). Un
/// numéro ne doit jamais changer ni être réutilisé : tous les joueurs doivent avoir la même
/// version du mod de toute façon, mais un numéro stable évite les surprises.
/// </summary>
public enum ModRpc : uint
{
    /// <summary>Le Ninja laisse une trace à un endroit de la carte.</summary>
    NinjaTrace = 10,

    /// <summary>Le Ninja devient invisible pour la durée réglée.</summary>
    NinjaVanish = 11,

    /// <summary>Le Médecin pose son bouclier sur un joueur.</summary>
    MedicShield = 20,

    /// <summary>Le bouclier du Médecin vient d'arrêter un meurtre.</summary>
    MedicAttempt = 21,

    /// <summary>Le Pyromane a fini d'arroser un joueur.</summary>
    ArsonistDouse = 30,

    /// <summary>Le Pyromane allume le feu.</summary>
    ArsonistIgnite = 31,

    /// <summary>Le Devin a tiré en réunion : un joueur meurt.</summary>
    GuesserShot = 40,

    /// <summary>L'hôte annonce le couple d'Amoureux de la partie.</summary>
    LoversSet = 50,

    /// <summary>Un amoureux écrit à son partenaire pendant une manche.</summary>
    LoversChat = 51,

    /// <summary>Le Vautour mange un corps, qui disparaît.</summary>
    VultureEat = 60,

    /// <summary>L'hôte annonce que le vote a été tranché par le Départage : le texte de l'éjection le dit.</summary>
    TieBreakerBroke = 70,

    /// <summary>L'Échangeur coche deux joueurs pour la réunion en cours (ou retire son choix).</summary>
    SwapperSwap = 80,

    /// <summary>L'hôte a appliqué l'échange au décompte des votes : un échange est dépensé.</summary>
    SwapperApplied = 81,

    /// <summary>Le Morphling prend l'apparence d'un joueur pour la durée réglée.</summary>
    MorphlingMorph = 90,

    /// <summary>Le Trappeur pose un piège à un endroit de la carte.</summary>
    TrapperPlace = 100,

    /// <summary>Un joueur vient de marcher sur un piège du Trappeur.</summary>
    TrapperTrigger = 101,

    /// <summary>Le Voleur prend le rôle d'un joueur, qu'il tue ensuite.</summary>
    ThiefSteal = 110,

    /// <summary>Le Faiseur de portails pose un portail à un endroit de la carte.</summary>
    PortalPlace = 120,

    /// <summary>Un joueur vient d'emprunter les portails.</summary>
    PortalUse = 121,
    PortalEnter = 122,

    /// <summary>Le Farceur pose une boîte à surprise à un endroit de la carte.</summary>
    TricksterBox = 130,

    /// <summary>Le Farceur coupe les lumières pour la durée réglée.</summary>
    TricksterLights = 131,

    /// <summary>L'Adjoint pose des menottes en secret à un joueur.</summary>
    DeputyCuff = 150,

    /// <summary>Le Croque-mort saisit un cadavre, qui le suit.</summary>
    UndertakerDrag = 160,

    /// <summary>Le Croque-mort lâche le cadavre à un endroit de la carte.</summary>
    UndertakerDrop = 161,

    /// <summary>Le Poseur de bombe pose une bombe à un endroit de la carte.</summary>
    BomberPlace = 170,

    /// <summary>Un joueur a désamorcé la bombe.</summary>
    BomberDefuse = 171,

    /// <summary>Un joueur se sait touché par l'explosion de la bombe.</summary>
    BomberHit = 172,

    /// <summary>Outil de développement : l'hôte d'une partie de test prend un autre rôle.</summary>
    DevSetRole = 200,

    // Jumelles de The Fungle (Maps/Layout/FungleBinoculars) : l'hôte arbitre.

    /// <summary>Un joueur près des jumelles demande à les prendre (traité par l'hôte).</summary>
    BinocularRequest = 210,

    /// <summary>L'hôte donne les jumelles à un joueur, avec la position de la vue commune.</summary>
    BinocularGrant = 211,

    /// <summary>Un joueur a ouvert la fenêtre des jumelles : position et taille de la zone vue.</summary>
    BinocularOpened = 212,

    /// <summary>La vue des jumelles d'un joueur a bougé.</summary>
    BinocularMove = 213,

    /// <summary>Un joueur quitte les jumelles et laisse la vue à un endroit.</summary>
    BinocularRelease = 214,

    /// <summary>L'hôte annonce un décompte d'éjection (demandeur, occupant, durée).</summary>
    BinocularWait = 215,

    /// <summary>L'hôte éjecte l'occupant au profit du demandeur, avec le délai de l'éjecté.</summary>
    BinocularEject = 216,

    /// <summary>L'hôte annule un décompte d'éjection.</summary>
    BinocularCancel = 217,

    /// <summary>L'hôte refuse une demande (occupées, quelqu'un attend, délai d'éjection).</summary>
    BinocularDenied = 218,

    /// <summary>L'hôte retire un joueur des jumelles (mort, départ, réunion, joueur de test).</summary>
    BinocularFreed = 219,

    /// <summary>L'hôte annonce le joueur protégé par le bouclier de début de partie, et sa durée.</summary>
    FirstShieldSet = 230,

    /// <summary>
    /// Un joueur rapporte à l'hôte seul un fait que lui seul connaît, pour le journal de partie
    /// (Journal/JournalFactRpc, message écrit en classe : il a un destinataire).
    /// </summary>
    JournalFact = 240,
}
