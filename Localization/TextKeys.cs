namespace ProjetMogus.Localization;

/// <summary>
/// Clés des textes affichés par le mod. Le texte lui-même est dans Resources/Locale :
/// en_US.xml (anglais, langue par défaut) et fr_FR.xml. MiraAPI choisit le fichier d'après la
/// langue réglée dans le jeu et retombe sur l'anglais pour les autres langues.
/// </summary>
/// <remarks>
/// Une clé donnée comme titre d'option, nom de groupe ou nom de bouton est traduite par
/// MiraAPI lui-même. Pour un texte construit par le mod, passer par <see cref="Texts"/>.
/// Les titres communs aux cinq cartes sont dans Features/Maps/IMapSettings.cs
/// (MapSettingsText). Ajouter une clé : ici, puis dans les deux fichiers de langue ; les
/// tests unitaires signalent une clé oubliée d'un côté ou de l'autre.
/// </remarks>
public static class TextKeys
{
    public const string Rotation = "ProjetMogus.Rotation";
    public const string RotationEnabled = "ProjetMogus.Rotation.Enabled";
    public const string RotationAvoidRepeat = "ProjetMogus.Rotation.AvoidRepeat";
    public const string RotationWeightSkeld = "ProjetMogus.Rotation.Weight.Skeld";
    public const string RotationWeightMira = "ProjetMogus.Rotation.Weight.MiraHQ";
    public const string RotationWeightPolus = "ProjetMogus.Rotation.Weight.Polus";
    public const string RotationWeightAirship = "ProjetMogus.Rotation.Weight.Airship";
    public const string RotationWeightFungle = "ProjetMogus.Rotation.Weight.Fungle";
    public const string RotationTotalWeight = "ProjetMogus.Rotation.TotalWeight";

    public const string Tasks = "ProjetMogus.Tasks";
    public const string TasksEnabled = "ProjetMogus.Tasks.Enabled";
    public const string TasksScanTogether = "ProjetMogus.Tasks.ScanTogether";
    public const string TasksScanRandomSpot = "ProjetMogus.Tasks.ScanRandomSpot";

    public const string Misc = "ProjetMogus.Misc";
    public const string MiscSurprise = "ProjetMogus.Misc.Surprise";
    public const string SurpriseLastSurvivor = "ProjetMogus.Surprise.LastSurvivor";
    public const string SurpriseNobodyLeft = "ProjetMogus.Surprise.NobodyLeft";
    public const string MiscHideDeadPets = "ProjetMogus.Misc.HideDeadPets";
    public const string MiscGhostZoom = "ProjetMogus.Misc.GhostZoom";
    public const string GhostZoomOut = "ProjetMogus.GhostZoom.Out";
    public const string GhostZoomIn = "ProjetMogus.GhostZoom.In";
    public const string MiscJournalFacts = "ProjetMogus.Misc.JournalFacts";
    public const string MiscFirstShield = "ProjetMogus.Misc.FirstShield";
    public const string MiscFirstShieldNobody = "ProjetMogus.Misc.FirstShield.Nobody";
    public const string MiscFirstShieldFirstDead = "ProjetMogus.Misc.FirstShield.FirstDead";
    public const string MiscFirstShieldRandom = "ProjetMogus.Misc.FirstShield.Random";
    public const string MiscFirstShieldDuration = "ProjetMogus.Misc.FirstShield.Duration";

    public const string RoleDistribution = "ProjetMogus.RoleDistribution";
    public const string RoleDistributionCrewmate = "ProjetMogus.RoleDistribution.Crewmate";
    public const string RoleDistributionNeutral = "ProjetMogus.RoleDistribution.Neutral";
    public const string RoleDistributionImpostor = "ProjetMogus.RoleDistribution.Impostor";
    public const string RoleDistributionImpostorReduced = "ProjetMogus.RoleDistribution.Impostor.Reduced";
    public const string RoleDistributionWarningTitle = "ProjetMogus.RoleDistribution.Warning";
    public const string RoleDistributionWarningStart = "ProjetMogus.RoleDistribution.Warning.Start";
    public const string RoleDistributionGapNeutralPlayers = "ProjetMogus.RoleDistribution.Gap.NeutralPlayers";
    public const string RoleDistributionGapNeutralRoles = "ProjetMogus.RoleDistribution.Gap.NeutralRoles";
    public const string RoleDistributionGapCrewmatePlayers = "ProjetMogus.RoleDistribution.Gap.CrewmatePlayers";
    public const string RoleDistributionGapCrewmateRoles = "ProjetMogus.RoleDistribution.Gap.CrewmateRoles";
    public const string RoleDistributionGapImpostorPlayers = "ProjetMogus.RoleDistribution.Gap.ImpostorPlayers";
    public const string RoleDistributionGapImpostorRoles = "ProjetMogus.RoleDistribution.Gap.ImpostorRoles";

    public const string SkeldAdminDisabled = "ProjetMogus.Skeld.AdminDisabled";
    public const string SkeldVitalsInComms = "ProjetMogus.Skeld.VitalsInComms";

    public const string SkeldBetterVents = "ProjetMogus.Skeld.BetterVents";

    public const string MiraAdminByWings = "ProjetMogus.Mira.AdminByWings";

    public const string MapDisplay = "ProjetMogus.MapDisplay";
    public const string MapDisplayVents = "ProjetMogus.MapDisplay.Vents";
    public const string MapDisplayVentsHidden = "ProjetMogus.MapDisplay.Vents.Hidden";
    public const string MapDisplayVentsImpostors = "ProjetMogus.MapDisplay.Vents.Impostors";
    public const string MapDisplayVentsEveryone = "ProjetMogus.MapDisplay.Vents.Everyone";

    public const string PolusVitalsInLab = "ProjetMogus.Polus.VitalsInLab";
    public const string PolusSwapWifiAndNav = "ProjetMogus.Polus.SwapWifiAndNav";
    public const string PolusColdTempOutside = "ProjetMogus.Polus.ColdTempOutside";
    public const string PolusBetterVents = "ProjetMogus.Polus.BetterVents";
    public const string PolusSeismicCountdown = "ProjetMogus.Polus.SeismicCountdown";

    // Jumelles de The Fungle : réglages de carte, messages à l'écran.
    public const string FungleBinocularsOneAtATime = "ProjetMogus.Fungle.Binoculars.OneAtATime";
    public const string FungleBinocularsEjectDelay = "ProjetMogus.Fungle.Binoculars.EjectDelay";
    public const string FungleBinocularsEjectCooldown = "ProjetMogus.Fungle.Binoculars.EjectCooldown";
    public const string FungleBinocularsSharedView = "ProjetMogus.Fungle.Binoculars.SharedView";
    public const string FungleBinocularsGlint = "ProjetMogus.Fungle.Binoculars.Glint";
    public const string FungleBinocularsGlintNobody = "ProjetMogus.Fungle.Binoculars.Glint.Nobody";
    public const string FungleBinocularsGlintImpostors = "ProjetMogus.Fungle.Binoculars.Glint.Impostors";
    public const string FungleBinocularsGlintImpostorsAndNeutrals = "ProjetMogus.Fungle.Binoculars.Glint.ImpostorsAndNeutrals";
    public const string FungleBinocularsGlintEveryone = "ProjetMogus.Fungle.Binoculars.Glint.Everyone";
    public const string FungleBinocularsGlintDelay = "ProjetMogus.Fungle.Binoculars.GlintDelay";
    public const string FungleBinocularsGlintLabel = "ProjetMogus.Fungle.Binoculars.GlintLabel";
    public const string FungleBinocularsSomeoneWaiting = "ProjetMogus.Fungle.Binoculars.SomeoneWaiting";
    public const string FungleBinocularsWaiting = "ProjetMogus.Fungle.Binoculars.Waiting";
    public const string FungleBinocularsBusy = "ProjetMogus.Fungle.Binoculars.Busy";
    public const string FungleBinocularsSomeoneAlreadyWaiting = "ProjetMogus.Fungle.Binoculars.SomeoneAlreadyWaiting";
    public const string FungleBinocularsCooldown = "ProjetMogus.Fungle.Binoculars.Cooldown";
    public const string FungleBinocularsEjectedNoCooldown = "ProjetMogus.Fungle.Binoculars.EjectedNoCooldown";
    public const string FungleBinocularsCancelled = "ProjetMogus.Fungle.Binoculars.Cancelled";

    // Rôles. Les cinq textes d'un rôle : nom, phrase d'introduction, résumé, description de
    // l'onglet du rôle, description de l'encyclopédie (voir docs/miraapi-roles.md).
    public const string RoleTabTitle = "ProjetMogus.RoleTab.Title";
    public const string RoleSheriff = "ProjetMogus.Role.Sheriff";
    public const string RoleSheriffIntro = "ProjetMogus.Role.Sheriff.Intro";
    public const string RoleSheriffMed = "ProjetMogus.Role.Sheriff.Med";
    public const string RoleSheriffTab = "ProjetMogus.Role.Sheriff.Tab";
    public const string RoleSheriffWiki = "ProjetMogus.Role.Sheriff.Wiki";
    public const string SheriffShoot = "ProjetMogus.Role.Sheriff.Shoot";
    public const string SheriffCooldown = "ProjetMogus.Role.Sheriff.Cooldown";
    public const string SheriffCanKillNeutrals = "ProjetMogus.Role.Sheriff.CanKillNeutrals";

    public const string RoleJester = "ProjetMogus.Role.Jester";
    public const string RoleJesterIntro = "ProjetMogus.Role.Jester.Intro";
    public const string RoleJesterMed = "ProjetMogus.Role.Jester.Med";
    public const string RoleJesterTab = "ProjetMogus.Role.Jester.Tab";
    public const string RoleJesterWiki = "ProjetMogus.Role.Jester.Wiki";
    public const string JesterCanCallMeeting = "ProjetMogus.Role.Jester.CanCallMeeting";
    public const string JesterImpostorVision = "ProjetMogus.Role.Jester.ImpostorVision";
    public const string JesterNoMeeting = "ProjetMogus.Role.Jester.NoMeeting";
    public const string JesterWins = "ProjetMogus.Role.Jester.Wins";

    public const string RoleMayor = "ProjetMogus.Role.Mayor";
    public const string RoleMayorIntro = "ProjetMogus.Role.Mayor.Intro";
    public const string RoleMayorMed = "ProjetMogus.Role.Mayor.Med";
    public const string RoleMayorTab = "ProjetMogus.Role.Mayor.Tab";
    public const string RoleMayorWiki = "ProjetMogus.Role.Mayor.Wiki";

    public const string RoleNinja = "ProjetMogus.Role.Ninja";
    public const string RoleNinjaIntro = "ProjetMogus.Role.Ninja.Intro";
    public const string RoleNinjaMed = "ProjetMogus.Role.Ninja.Med";
    public const string RoleNinjaTab = "ProjetMogus.Role.Ninja.Tab";
    public const string RoleNinjaWiki = "ProjetMogus.Role.Ninja.Wiki";
    public const string NinjaMark = "ProjetMogus.Role.Ninja.Mark";
    public const string NinjaStrike = "ProjetMogus.Role.Ninja.Strike";
    public const string NinjaMarkCooldown = "ProjetMogus.Role.Ninja.MarkCooldown";
    public const string NinjaFirstMarkCooldown = "ProjetMogus.Role.Ninja.FirstMarkCooldown";
    public const string NinjaArrowToMarked = "ProjetMogus.Role.Ninja.ArrowToMarked";
    public const string NinjaTraceDuration ="ProjetMogus.Role.Ninja.TraceDuration";
    public const string NinjaTraceColorFade = "ProjetMogus.Role.Ninja.TraceColorFade";
    public const string NinjaInvisibleTime = "ProjetMogus.Role.Ninja.InvisibleTime";

    public const string RoleEngineer = "ProjetMogus.Role.Engineer";
    public const string RoleEngineerIntro = "ProjetMogus.Role.Engineer.Intro";
    public const string RoleEngineerMed = "ProjetMogus.Role.Engineer.Med";
    public const string RoleEngineerTab = "ProjetMogus.Role.Engineer.Tab";
    public const string RoleEngineerWiki = "ProjetMogus.Role.Engineer.Wiki";
    public const string EngineerRepair = "ProjetMogus.Role.Engineer.Repair";
    public const string EngineerFixes = "ProjetMogus.Role.Engineer.Fixes";
    public const string EngineerVentsHighlighted = "ProjetMogus.Role.Engineer.VentsHighlighted";

    public const string RoleBountyHunter = "ProjetMogus.Role.BountyHunter";
    public const string RoleBountyHunterIntro = "ProjetMogus.Role.BountyHunter.Intro";
    public const string RoleBountyHunterMed = "ProjetMogus.Role.BountyHunter.Med";
    public const string RoleBountyHunterTab = "ProjetMogus.Role.BountyHunter.Tab";
    public const string RoleBountyHunterWiki = "ProjetMogus.Role.BountyHunter.Wiki";
    public const string BountyDuration = "ProjetMogus.Role.BountyHunter.Duration";
    public const string BountyKillCooldown = "ProjetMogus.Role.BountyHunter.KillCooldown";
    public const string BountyPunishment = "ProjetMogus.Role.BountyHunter.Punishment";
    public const string BountyShowArrow = "ProjetMogus.Role.BountyHunter.ShowArrow";
    public const string BountyArrowInterval = "ProjetMogus.Role.BountyHunter.ArrowInterval";
    public const string BountyHud = "ProjetMogus.Role.BountyHunter.Hud";
    public const string BountyHudNone = "ProjetMogus.Role.BountyHunter.HudNone";

    public const string RoleMedic = "ProjetMogus.Role.Medic";
    public const string RoleMedicIntro = "ProjetMogus.Role.Medic.Intro";
    public const string RoleMedicMed = "ProjetMogus.Role.Medic.Med";
    public const string RoleMedicTab = "ProjetMogus.Role.Medic.Tab";
    public const string RoleMedicWiki = "ProjetMogus.Role.Medic.Wiki";
    public const string MedicShieldButton = "ProjetMogus.Role.Medic.Shield";
    public const string MedicShowShield = "ProjetMogus.Role.Medic.ShowShield";
    public const string MedicShowShieldEveryone = "ProjetMogus.Role.Medic.ShowShield.Everyone";
    public const string MedicShowShieldBoth = "ProjetMogus.Role.Medic.ShowShield.Both";
    public const string MedicShowShieldMedic = "ProjetMogus.Role.Medic.ShowShield.Medic";
    public const string MedicActivation = "ProjetMogus.Role.Medic.Activation";
    public const string MedicActivationInstantly = "ProjetMogus.Role.Medic.Activation.Instantly";
    public const string MedicActivationVisibleLater = "ProjetMogus.Role.Medic.Activation.VisibleLater";
    public const string MedicActivationLater = "ProjetMogus.Role.Medic.Activation.Later";
    public const string MedicSeesAttempt = "ProjetMogus.Role.Medic.SeesAttempt";
    public const string MedicShieldedSeesAttempt = "ProjetMogus.Role.Medic.ShieldedSeesAttempt";
    public const string MedicDisplayDelay = "ProjetMogus.Role.Medic.DisplayDelay";
    public const string MedicShieldLostOnDeath = "ProjetMogus.Role.Medic.ShieldLostOnDeath";
    public const string MedicReport = "ProjetMogus.Role.Medic.Report";

    public const string RoleArsonist = "ProjetMogus.Role.Arsonist";
    public const string RoleArsonistIntro = "ProjetMogus.Role.Arsonist.Intro";
    public const string RoleArsonistMed = "ProjetMogus.Role.Arsonist.Med";
    public const string RoleArsonistTab = "ProjetMogus.Role.Arsonist.Tab";
    public const string RoleArsonistWiki = "ProjetMogus.Role.Arsonist.Wiki";
    public const string ArsonistDouse = "ProjetMogus.Role.Arsonist.Douse";
    public const string ArsonistIgnite = "ProjetMogus.Role.Arsonist.Ignite";
    public const string ArsonistCooldown = "ProjetMogus.Role.Arsonist.Cooldown";
    public const string ArsonistFirstCooldown = "ProjetMogus.Role.Arsonist.FirstCooldown";
    public const string ArsonistDouseDuration = "ProjetMogus.Role.Arsonist.DouseDuration";
    public const string ArsonistWins = "ProjetMogus.Role.Arsonist.Wins";

    public const string RoleEvilGuesser = "ProjetMogus.Role.EvilGuesser";
    public const string RoleEvilGuesserIntro = "ProjetMogus.Role.EvilGuesser.Intro";
    public const string RoleEvilGuesserMed = "ProjetMogus.Role.EvilGuesser.Med";
    public const string RoleEvilGuesserTab = "ProjetMogus.Role.EvilGuesser.Tab";
    public const string RoleEvilGuesserWiki = "ProjetMogus.Role.EvilGuesser.Wiki";
    public const string GuesserShots = "ProjetMogus.Role.EvilGuesser.Shots";
    public const string GuesserMultipleShots = "ProjetMogus.Role.EvilGuesser.MultipleShots";
    public const string GuesserCanGuessImpostors = "ProjetMogus.Role.EvilGuesser.CanGuessImpostors";
    public const string GuesserIgnoreShield = "ProjetMogus.Role.EvilGuesser.IgnoreShield";
    public const string RoleNiceGuesser = "ProjetMogus.Role.NiceGuesser";
    public const string RoleNiceGuesserIntro = "ProjetMogus.Role.NiceGuesser.Intro";
    public const string RoleNiceGuesserMed = "ProjetMogus.Role.NiceGuesser.Med";
    public const string RoleNiceGuesserTab = "ProjetMogus.Role.NiceGuesser.Tab";
    public const string RoleNiceGuesserWiki = "ProjetMogus.Role.NiceGuesser.Wiki";
    public const string NiceGuesserShots = "ProjetMogus.Role.NiceGuesser.Shots";

    // Modificateurs. Trois textes : nom, résumé (affiché au joueur), description de l'encyclopédie.
    public const string ModifierBait = "ProjetMogus.Modifier.Bait";
    public const string ModifierBaitMed = "ProjetMogus.Modifier.Bait.Med";
    public const string ModifierBaitWiki = "ProjetMogus.Modifier.Bait.Wiki";
    public const string BaitAmount = "ProjetMogus.Modifier.Bait.Amount";
    public const string BaitChance = "ProjetMogus.Modifier.Bait.Chance";
    public const string BaitDelayMin = "ProjetMogus.Modifier.Bait.DelayMin";
    public const string BaitDelayMax = "ProjetMogus.Modifier.Bait.DelayMax";
    public const string BaitWarnKiller = "ProjetMogus.Modifier.Bait.WarnKiller";

    public const string RoleTracker = "ProjetMogus.Role.Tracker";
    public const string RoleTrackerIntro = "ProjetMogus.Role.Tracker.Intro";
    public const string RoleTrackerMed = "ProjetMogus.Role.Tracker.Med";
    public const string RoleTrackerTab = "ProjetMogus.Role.Tracker.Tab";
    public const string RoleTrackerWiki = "ProjetMogus.Role.Tracker.Wiki";
    public const string TrackerTrack = "ProjetMogus.Role.Tracker.Track";
    public const string TrackerCorpsesButton = "ProjetMogus.Role.Tracker.CorpsesButton";
    public const string TrackerInterval = "ProjetMogus.Role.Tracker.Interval";
    public const string TrackerResetAfterMeeting = "ProjetMogus.Role.Tracker.ResetAfterMeeting";
    public const string TrackerCorpses = "ProjetMogus.Role.Tracker.Corpses";
    public const string TrackerCorpsesCooldown = "ProjetMogus.Role.Tracker.CorpsesCooldown";
    public const string TrackerCorpsesDuration = "ProjetMogus.Role.Tracker.CorpsesDuration";

    public const string RoleVulture = "ProjetMogus.Role.Vulture";
    public const string RoleVultureIntro = "ProjetMogus.Role.Vulture.Intro";
    public const string RoleVultureMed = "ProjetMogus.Role.Vulture.Med";
    public const string RoleVultureTab = "ProjetMogus.Role.Vulture.Tab";
    public const string RoleVultureWiki = "ProjetMogus.Role.Vulture.Wiki";
    public const string VultureEat = "ProjetMogus.Role.Vulture.Eat";
    public const string VultureCooldown = "ProjetMogus.Role.Vulture.Cooldown";
    public const string VultureNumberToWin = "ProjetMogus.Role.Vulture.NumberToWin";
    public const string VultureCanUseVents = "ProjetMogus.Role.Vulture.CanUseVents";
    public const string VultureShowArrows = "ProjetMogus.Role.Vulture.ShowArrows";
    public const string VultureWins = "ProjetMogus.Role.Vulture.Wins";

    public const string RoleDetective = "ProjetMogus.Role.Detective";
    public const string RoleDetectiveIntro = "ProjetMogus.Role.Detective.Intro";
    public const string RoleDetectiveMed = "ProjetMogus.Role.Detective.Med";
    public const string RoleDetectiveTab = "ProjetMogus.Role.Detective.Tab";
    public const string RoleDetectiveWiki = "ProjetMogus.Role.Detective.Wiki";
    public const string DetectiveAnonymous = "ProjetMogus.Role.Detective.Anonymous";
    public const string DetectiveInterval = "ProjetMogus.Role.Detective.Interval";
    public const string DetectiveDuration = "ProjetMogus.Role.Detective.Duration";
    public const string DetectiveNameTime = "ProjetMogus.Role.Detective.NameTime";
    public const string DetectiveColorTime = "ProjetMogus.Role.Detective.ColorTime";
    public const string DetectiveReportName = "ProjetMogus.Role.Detective.ReportName";
    public const string DetectiveReportLight = "ProjetMogus.Role.Detective.ReportLight";
    public const string DetectiveReportDark = "ProjetMogus.Role.Detective.ReportDark";
    public const string DetectiveReportOld = "ProjetMogus.Role.Detective.ReportOld";

    public const string RoleSwapper = "ProjetMogus.Role.Swapper";
    public const string RoleSwapperIntro = "ProjetMogus.Role.Swapper.Intro";
    public const string RoleSwapperMed = "ProjetMogus.Role.Swapper.Med";
    public const string RoleSwapperTab = "ProjetMogus.Role.Swapper.Tab";
    public const string RoleSwapperWiki = "ProjetMogus.Role.Swapper.Wiki";
    public const string SwapperCanCallMeeting = "ProjetMogus.Role.Swapper.CanCallMeeting";
    public const string SwapperOnlyOthers = "ProjetMogus.Role.Swapper.OnlyOthers";
    public const string SwapperInitialCharges = "ProjetMogus.Role.Swapper.InitialCharges";
    public const string SwapperTasksPerCharge = "ProjetMogus.Role.Swapper.TasksPerCharge";
    public const string SwapperNoMeeting = "ProjetMogus.Role.Swapper.NoMeeting";
    public const string SwapperHud = "ProjetMogus.Role.Swapper.Hud";

    public const string RoleMorphling = "ProjetMogus.Role.Morphling";
    public const string RoleMorphlingIntro = "ProjetMogus.Role.Morphling.Intro";
    public const string RoleMorphlingMed = "ProjetMogus.Role.Morphling.Med";
    public const string RoleMorphlingTab = "ProjetMogus.Role.Morphling.Tab";
    public const string RoleMorphlingWiki = "ProjetMogus.Role.Morphling.Wiki";
    public const string MorphlingCooldown = "ProjetMogus.Role.Morphling.Cooldown";
    public const string MorphlingDuration = "ProjetMogus.Role.Morphling.Duration";
    public const string MorphlingSample = "ProjetMogus.Role.Morphling.Sample";
    public const string MorphlingMorph = "ProjetMogus.Role.Morphling.Morph";
    public const string MorphlingHudSample = "ProjetMogus.Role.Morphling.HudSample";
    public const string MorphlingHudMorph = "ProjetMogus.Role.Morphling.HudMorph";

    public const string RoleMedium = "ProjetMogus.Role.Medium";
    public const string RoleMediumIntro = "ProjetMogus.Role.Medium.Intro";
    public const string RoleMediumMed = "ProjetMogus.Role.Medium.Med";
    public const string RoleMediumTab = "ProjetMogus.Role.Medium.Tab";
    public const string RoleMediumWiki = "ProjetMogus.Role.Medium.Wiki";
    public const string MediumAsk = "ProjetMogus.Role.Medium.Ask";
    public const string MediumCooldown = "ProjetMogus.Role.Medium.Cooldown";
    public const string MediumDuration = "ProjetMogus.Role.Medium.Duration";
    public const string MediumOneQuestion = "ProjetMogus.Role.Medium.OneQuestion";
    public const string MediumColorHint = "ProjetMogus.Role.Medium.ColorHint";
    public const string MediumJokeChance = "ProjetMogus.Role.Medium.JokeChance";
    public const string MediumExtraChance = "ProjetMogus.Role.Medium.ExtraChance";
    public const string MediumSoulLine = "ProjetMogus.Role.Medium.SoulLine";
    public const string MediumAnswered = "ProjetMogus.Role.Medium.Answered";
    public const string MediumAnswerRole = "ProjetMogus.Role.Medium.AnswerRole";
    public const string MediumAnswerKillerRole = "ProjetMogus.Role.Medium.AnswerKillerRole";
    public const string MediumAnswerLight = "ProjetMogus.Role.Medium.AnswerLight";
    public const string MediumAnswerDark = "ProjetMogus.Role.Medium.AnswerDark";
    public const string MediumAnswerTime = "ProjetMogus.Role.Medium.AnswerTime";
    public const string MediumExtraAlive = "ProjetMogus.Role.Medium.ExtraAlive";
    public const string MediumExtraDead = "ProjetMogus.Role.Medium.ExtraDead";
    public const string MediumJoke1 = "ProjetMogus.Role.Medium.Joke1";
    public const string MediumJoke2 = "ProjetMogus.Role.Medium.Joke2";
    public const string MediumJoke3 = "ProjetMogus.Role.Medium.Joke3";
    public const string MediumJoke4 = "ProjetMogus.Role.Medium.Joke4";
    public const string MediumJoke5 = "ProjetMogus.Role.Medium.Joke5";
    public const string MediumJoke6 = "ProjetMogus.Role.Medium.Joke6";

    public const string RoleTrapper = "ProjetMogus.Role.Trapper";
    public const string RoleTrapperIntro = "ProjetMogus.Role.Trapper.Intro";
    public const string RoleTrapperMed = "ProjetMogus.Role.Trapper.Med";
    public const string RoleTrapperTab = "ProjetMogus.Role.Trapper.Tab";
    public const string RoleTrapperWiki = "ProjetMogus.Role.Trapper.Wiki";
    public const string TrapperPlace = "ProjetMogus.Role.Trapper.Place";
    public const string TrapperCooldown = "ProjetMogus.Role.Trapper.Cooldown";
    public const string TrapperMaxCharges = "ProjetMogus.Role.Trapper.MaxCharges";
    public const string TrapperTasksPerCharge = "ProjetMogus.Role.Trapper.TasksPerCharge";
    public const string TrapperTriggersToReveal = "ProjetMogus.Role.Trapper.TriggersToReveal";
    public const string TrapperInfoType = "ProjetMogus.Role.Trapper.InfoType";
    public const string TrapperInfoRole = "ProjetMogus.Role.Trapper.InfoRole";
    public const string TrapperInfoGoodEvil = "ProjetMogus.Role.Trapper.InfoGoodEvil";
    public const string TrapperInfoName = "ProjetMogus.Role.Trapper.InfoName";
    public const string TrapperArmDelay = "ProjetMogus.Role.Trapper.ArmDelay";
    public const string TrapperHoldTime = "ProjetMogus.Role.Trapper.HoldTime";
    public const string TrapperHud = "ProjetMogus.Role.Trapper.Hud";
    public const string TrapperReport = "ProjetMogus.Role.Trapper.Report";
    public const string TrapperGood = "ProjetMogus.Role.Trapper.Good";
    public const string TrapperEvil = "ProjetMogus.Role.Trapper.Evil";

    public const string RoleThief = "ProjetMogus.Role.Thief";
    public const string RoleThiefIntro = "ProjetMogus.Role.Thief.Intro";
    public const string RoleThiefMed = "ProjetMogus.Role.Thief.Med";
    public const string RoleThiefTab = "ProjetMogus.Role.Thief.Tab";
    public const string RoleThiefWiki = "ProjetMogus.Role.Thief.Wiki";
    public const string ThiefSteal = "ProjetMogus.Role.Thief.Steal";
    public const string ThiefCooldown = "ProjetMogus.Role.Thief.Cooldown";
    public const string ThiefCanStealSheriff = "ProjetMogus.Role.Thief.CanStealSheriff";
    public const string ThiefImpostorVision = "ProjetMogus.Role.Thief.ImpostorVision";
    public const string ThiefCanUseVents = "ProjetMogus.Role.Thief.CanUseVents";
    public const string ThiefFallen = "ProjetMogus.Role.Thief.Fallen";

    public const string RolePortalMaker = "ProjetMogus.Role.PortalMaker";
    public const string RolePortalMakerIntro = "ProjetMogus.Role.PortalMaker.Intro";
    public const string RolePortalMakerMed = "ProjetMogus.Role.PortalMaker.Med";
    public const string RolePortalMakerTab = "ProjetMogus.Role.PortalMaker.Tab";
    public const string RolePortalMakerWiki = "ProjetMogus.Role.PortalMaker.Wiki";
    public const string PortalPlace = "ProjetMogus.Role.PortalMaker.Place";
    public const string PortalUse = "ProjetMogus.Role.PortalMaker.Use";
    public const string PortalNearRoom = "ProjetMogus.Role.PortalMaker.NearRoom";
    public const string PortalPlaceCooldown = "ProjetMogus.Role.PortalMaker.PlaceCooldown";
    public const string PortalUseCooldown = "ProjetMogus.Role.PortalMaker.UseCooldown";
    public const string PortalTravelDelay = "ProjetMogus.Role.PortalMaker.TravelDelay";
    public const string PortalLogOnlyColor = "ProjetMogus.Role.PortalMaker.LogOnlyColor";
    public const string PortalLogTime = "ProjetMogus.Role.PortalMaker.LogTime";
    public const string PortalFromAnywhere = "ProjetMogus.Role.PortalMaker.FromAnywhere";
    public const string PortalLogLight = "ProjetMogus.Role.PortalMaker.LogLight";
    public const string PortalLogDark = "ProjetMogus.Role.PortalMaker.LogDark";
    public const string PortalLogTimed = "ProjetMogus.Role.PortalMaker.LogTimed";
    public const string PortalLogPlain = "ProjetMogus.Role.PortalMaker.LogPlain";

    public const string RoleTrickster = "ProjetMogus.Role.Trickster";
    public const string RoleTricksterIntro = "ProjetMogus.Role.Trickster.Intro";
    public const string RoleTricksterMed = "ProjetMogus.Role.Trickster.Med";
    public const string RoleTricksterTab = "ProjetMogus.Role.Trickster.Tab";
    public const string RoleTricksterWiki = "ProjetMogus.Role.Trickster.Wiki";
    public const string TricksterBox = "ProjetMogus.Role.Trickster.Box";
    public const string TricksterLights = "ProjetMogus.Role.Trickster.Lights";
    public const string TricksterBoxCooldown = "ProjetMogus.Role.Trickster.BoxCooldown";
    public const string TricksterLightsCooldown = "ProjetMogus.Role.Trickster.LightsCooldown";
    public const string TricksterLightsDuration = "ProjetMogus.Role.Trickster.LightsDuration";

    public const string RoleLighter = "ProjetMogus.Role.Lighter";
    public const string RoleLighterIntro = "ProjetMogus.Role.Lighter.Intro";
    public const string RoleLighterMed = "ProjetMogus.Role.Lighter.Med";
    public const string RoleLighterTab = "ProjetMogus.Role.Lighter.Tab";
    public const string RoleLighterWiki = "ProjetMogus.Role.Lighter.Wiki";
    public const string LighterVisionOn = "ProjetMogus.Role.Lighter.VisionOn";
    public const string LighterVisionOff = "ProjetMogus.Role.Lighter.VisionOff";

    public const string RoleDeputy = "ProjetMogus.Role.Deputy";
    public const string RoleDeputyIntro = "ProjetMogus.Role.Deputy.Intro";
    public const string RoleDeputyMed = "ProjetMogus.Role.Deputy.Med";
    public const string RoleDeputyTab = "ProjetMogus.Role.Deputy.Tab";
    public const string RoleDeputyWiki = "ProjetMogus.Role.Deputy.Wiki";
    public const string DeputyCuff = "ProjetMogus.Role.Deputy.Cuff";
    public const string DeputyCooldown = "ProjetMogus.Role.Deputy.Cooldown";
    public const string DeputyMaxCuffs = "ProjetMogus.Role.Deputy.MaxCuffs";
    public const string DeputyDuration = "ProjetMogus.Role.Deputy.Duration";
    public const string DeputyPromotion = "ProjetMogus.Role.Deputy.Promotion";
    public const string DeputyPromotionNever = "ProjetMogus.Role.Deputy.PromotionNever";
    public const string DeputyPromotionNow = "ProjetMogus.Role.Deputy.PromotionNow";
    public const string DeputyPromotionAfterMeeting = "ProjetMogus.Role.Deputy.PromotionAfterMeeting";
    public const string DeputyKeepCuffs = "ProjetMogus.Role.Deputy.KeepCuffs";
    public const string DeputyCuffed = "ProjetMogus.Role.Deputy.Cuffed";

    public const string RoleUndertaker = "ProjetMogus.Role.Undertaker";
    public const string RoleUndertakerIntro = "ProjetMogus.Role.Undertaker.Intro";
    public const string RoleUndertakerMed = "ProjetMogus.Role.Undertaker.Med";
    public const string RoleUndertakerTab = "ProjetMogus.Role.Undertaker.Tab";
    public const string RoleUndertakerWiki = "ProjetMogus.Role.Undertaker.Wiki";
    public const string UndertakerDrag = "ProjetMogus.Role.Undertaker.Drag";
    public const string UndertakerDrop = "ProjetMogus.Role.Undertaker.Drop";
    public const string UndertakerDragSpeed = "ProjetMogus.Role.Undertaker.DragSpeed";
    public const string UndertakerVentWhileDragging = "ProjetMogus.Role.Undertaker.VentWhileDragging";

    public const string RoleBomber = "ProjetMogus.Role.Bomber";
    public const string RoleBomberIntro = "ProjetMogus.Role.Bomber.Intro";
    public const string RoleBomberMed = "ProjetMogus.Role.Bomber.Med";
    public const string RoleBomberTab = "ProjetMogus.Role.Bomber.Tab";
    public const string RoleBomberWiki = "ProjetMogus.Role.Bomber.Wiki";
    public const string BomberBomb = "ProjetMogus.Role.Bomber.Bomb";
    public const string BomberDefuse = "ProjetMogus.Role.Bomber.Defuse";
    public const string BomberCooldown = "ProjetMogus.Role.Bomber.Cooldown";
    public const string BomberFuse = "ProjetMogus.Role.Bomber.Fuse";
    public const string BomberVisibleAfter = "ProjetMogus.Role.Bomber.VisibleAfter";
    public const string BomberRadius = "ProjetMogus.Role.Bomber.Radius";
    public const string BomberDefuseTime = "ProjetMogus.Role.Bomber.DefuseTime";

    public const string ModifierTieBreaker = "ProjetMogus.Modifier.TieBreaker";
    public const string ModifierTieBreakerMed = "ProjetMogus.Modifier.TieBreaker.Med";
    public const string ModifierTieBreakerWiki = "ProjetMogus.Modifier.TieBreaker.Wiki";
    public const string TieBreakerChance = "ProjetMogus.Modifier.TieBreaker.Chance";
    public const string TieBreakerAmount = "ProjetMogus.Modifier.TieBreaker.Amount";
    public const string TieBreakerEjection = "ProjetMogus.Modifier.TieBreaker.Ejection";

    public const string ModifierChameleon = "ProjetMogus.Modifier.Chameleon";
    public const string ModifierChameleonMed = "ProjetMogus.Modifier.Chameleon.Med";
    public const string ModifierChameleonWiki = "ProjetMogus.Modifier.Chameleon.Wiki";
    public const string ChameleonChance = "ProjetMogus.Modifier.Chameleon.Chance";
    public const string ChameleonAmount = "ProjetMogus.Modifier.Chameleon.Amount";
    public const string ChameleonHoldTime = "ProjetMogus.Modifier.Chameleon.HoldTime";
    public const string ChameleonFadeTime = "ProjetMogus.Modifier.Chameleon.FadeTime";
    public const string ChameleonMinVisibility = "ProjetMogus.Modifier.Chameleon.MinVisibility";

    public const string ModifierBloody = "ProjetMogus.Modifier.Bloody";
    public const string ModifierBloodyMed = "ProjetMogus.Modifier.Bloody.Med";
    public const string ModifierBloodyWiki = "ProjetMogus.Modifier.Bloody.Wiki";
    public const string BloodyChance = "ProjetMogus.Modifier.Bloody.Chance";
    public const string BloodyAmount = "ProjetMogus.Modifier.Bloody.Amount";
    public const string BloodyTrailDuration = "ProjetMogus.Modifier.Bloody.TrailDuration";

    // Amoureux : un couple tiré par l'hôte, pas un modificateur de MiraAPI.
    public const string Lovers = "ProjetMogus.Lovers";
    public const string LoversChance = "ProjetMogus.Lovers.Chance";
    public const string LoversAmount = "ProjetMogus.Lovers.Amount";
    public const string LoversImpostorChance = "ProjetMogus.Lovers.ImpostorChance";
    public const string LoversBothDie = "ProjetMogus.Lovers.BothDie";
    public const string LoversChat = "ProjetMogus.Lovers.Chat";
    public const string LoversFarewell = "ProjetMogus.Lovers.Farewell";
    public const string LoversIntro = "ProjetMogus.Lovers.Intro";
    public const string LoversWin = "ProjetMogus.Lovers.Win";

    // Résumé de fin de partie, en haut à gauche de l'écran de fin.
    public const string SummaryTitle = "ProjetMogus.Summary.Title";
    public const string SummaryKilled = "ProjetMogus.Summary.Killed";
    public const string SummaryVoted = "ProjetMogus.Summary.Voted";
    public const string SummaryWrongShot = "ProjetMogus.Summary.WrongShot";
    public const string SummaryFailedTheft = "ProjetMogus.Summary.FailedTheft";
    public const string SummaryRobbed = "ProjetMogus.Summary.Robbed";
    public const string SummaryGuessed = "ProjetMogus.Summary.Guessed";
    public const string SummaryWrongGuess = "ProjetMogus.Summary.WrongGuess";
    public const string SummaryGrief = "ProjetMogus.Summary.Grief";
    public const string SummaryBurned = "ProjetMogus.Summary.Burned";
    public const string SummaryExploded = "ProjetMogus.Summary.Exploded";
    public const string SummaryDisconnected = "ProjetMogus.Summary.Disconnected";
    public const string SummaryUnknown = "ProjetMogus.Summary.Unknown";

    // Réglages du joueur (écran d'options du jeu) : ligne sous les pseudos en réunion.
    public const string MeetingInfo = "ProjetMogus.MeetingInfo";
    public const string MeetingInfoRolesWhenDead = "ProjetMogus.MeetingInfo.RolesWhenDead";
    public const string MeetingInfoTasksWhenDead = "ProjetMogus.MeetingInfo.TasksWhenDead";
    public const string MeetingInfoOwnRole = "ProjetMogus.MeetingInfo.OwnRole";
    public const string MeetingInfoOwnTasks = "ProjetMogus.MeetingInfo.OwnTasks";

    // Explication de chacun, affichée au survol du bouton.
    public const string MeetingInfoRolesWhenDeadHelp = "ProjetMogus.MeetingInfo.RolesWhenDead.Help";
    public const string MeetingInfoTasksWhenDeadHelp = "ProjetMogus.MeetingInfo.TasksWhenDead.Help";
    public const string MeetingInfoOwnRoleHelp = "ProjetMogus.MeetingInfo.OwnRole.Help";
    public const string MeetingInfoOwnTasksHelp = "ProjetMogus.MeetingInfo.OwnTasks.Help";
    public const string MeetingInfoColorTone = "ProjetMogus.MeetingInfo.ColorTone";
    public const string MeetingInfoColorToneHelp = "ProjetMogus.MeetingInfo.ColorTone.Help";
    public const string MeetingInfoToneLight = "ProjetMogus.MeetingInfo.ToneLight";
    public const string MeetingInfoToneDark = "ProjetMogus.MeetingInfo.ToneDark";

    public const string Dev = "ProjetMogus.Dev";
    public const string DevTestPlayers = "ProjetMogus.Dev.TestPlayers";
    public const string DevEndButton = "ProjetMogus.Dev.EndButton";
    public const string DevHostRole = "ProjetMogus.Dev.HostRole";
    public const string DevHostRoleRandom = "ProjetMogus.Dev.HostRole.Random";
    public const string DevHostRoleImpostor = "ProjetMogus.Dev.HostRole.Impostor";
    public const string DevHostRoleCrewmate = "ProjetMogus.Dev.HostRole.Crewmate";
    public const string DevTestRoleEnabled = "ProjetMogus.Dev.TestRole.Enabled";
    public const string DevTestRolePlayer = "ProjetMogus.Dev.TestRole.Player";
    public const string DevTestRole = "ProjetMogus.Dev.TestRole";
    public const string DevHostLover = "ProjetMogus.Dev.HostLover";
    public const string DevTestVote = "ProjetMogus.Dev.TestVote";
    public const string DevTestVoteRandom = "ProjetMogus.Dev.TestVote.Random";
    public const string DevTestVoteSkip = "ProjetMogus.Dev.TestVote.Skip";
    public const string DevTestVoteAgainstHost = "ProjetMogus.Dev.TestVote.AgainstHost";
    public const string DevTestVoteLikeHost = "ProjetMogus.Dev.TestVote.LikeHost";

    // Bouton « Rôle » : changer de rôle et de modificateur en pleine partie de test.
    public const string DevRoleButton = "ProjetMogus.Dev.RoleButton";
    public const string DevModifierWorn = "ProjetMogus.Dev.Modifier.Worn";
    public const string DevModifierNotWorn = "ProjetMogus.Dev.Modifier.NotWorn";
    public const string DevModifierAdded = "ProjetMogus.Dev.Modifier.Added";
    public const string DevModifierRemoved = "ProjetMogus.Dev.Modifier.Removed";
    public const string DevRoleChanged = "ProjetMogus.Dev.RoleChanged";
    public const string DevRoleRefusedDead = "ProjetMogus.Dev.Role.RefusedDead";
    public const string DevRoleRefusedMeeting = "ProjetMogus.Dev.Role.RefusedMeeting";

    // Relevé de la carte dans un fichier, à chaque début de partie (voir MapDump).
    public const string DevMapDump = "ProjetMogus.Dev.MapDump";

    // Essayer seul les jumelles de The Fungle (voir DevBinoculars).
    public const string DevBinoculars = "ProjetMogus.Dev.Binoculars";
    public const string DevBinocularsOff = "ProjetMogus.Dev.Binoculars.Off";
    public const string DevBinocularsClaims = "ProjetMogus.Dev.Binoculars.Claims";
    public const string DevBinocularsTakes = "ProjetMogus.Dev.Binoculars.Takes";

    public const string ProfilesSaveInto = "ProjetMogus.Profiles.SaveInto";
    public const string ProfilesNone = "ProjetMogus.Profiles.None";
    public const string ProfilesNoneHint = "ProjetMogus.Profiles.NoneHint";
    public const string ProfilesActive = "ProjetMogus.Profiles.Active";
    public const string ProfilesReadOnly = "ProjetMogus.Profiles.ReadOnly";
    public const string ProfilesUnsaved = "ProjetMogus.Profiles.Unsaved";
    public const string ProfilesUpToDate = "ProjetMogus.Profiles.UpToDate";

    // Nom de la version du mod sur la page d'accueil : une seule des deux est dans chaque DLL.
    public const string EditionAi = "ProjetMogus.Edition.Ai";
    public const string EditionArtists = "ProjetMogus.Edition.Artists";

    /// <summary>Libellé du bouton « Save » de l'onglet Presets, fourni par MiraAPI.</summary>
    public const string MiraSaveButton = "MiraApi.GameSetting.Preset.Save";

    /// <summary>« Modificateurs », nom de l'onglet de réglages, fourni par MiraAPI.</summary>
    public const string MiraModifiers = "Modifiers";

    // Onglet Modificateurs : en-tête cliquable, en haut de la page d'un modificateur.
    public const string ModifierMenuBack = "ProjetMogus.ModifierMenu.Back";
}
