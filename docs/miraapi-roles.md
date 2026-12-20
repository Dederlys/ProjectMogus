# MiraAPI 0.6.1 : aide-mémoire pour écrire des rôles

Relevé le 3 décembre 2026 dans le code de MiraAPI (étiquette `0.6.1`, identique à `master` ce jour-là) et recoupé avec la DLL installée. Rien de ceci n'a été vérifié en jeu au moment de la rédaction : corriger ce fichier quand un point se révèle faux.

## Rôle

- Classe qui dérive de `CrewmateRole` ou `ImpostorRole` et implémente `ICustomRole`. Obligatoires : `RoleColor`, `Team` (`ModdedRoleTeams.Crewmate | Impostor | Custom`), `Configuration` (`new CustomRoleConfiguration(this) { ... }`, le constructeur sans paramètre plante).
- Champs utiles de la configuration : `MaxRoleCount` (15), `DefaultRoleCount` (0), `DefaultChance` (0), `CanGetKilled`, `UseVanillaKillButton`, `CanUseVent`, `CanUseSabotage`, `TasksCountForProgress`, `RoleHintType`, `Icon`, `IntroSound`.
- Enregistrement automatique (parcours de l'assembly, pas d'attribut). Le plugin doit porter `[ReactorModFlags(ModFlags.RequireOnAllClients)]`.
- Nombre et chance du rôle : onglet Rôles de MiraAPI, enregistrés dans la config sous `[Roles]`. Avec les valeurs par défaut 0/0, le rôle n'apparaît jamais.
- Textes : `RoleNameLocale`, `RoleDescriptionLocale` (intro), `RoleMedDescriptionLocale`, `RoleLongDescriptionLocale` (onglet du rôle), `RoleWikiDescriptionLocale` sont des clés de traduction. Par défaut elles sont construites à partir de `IdPrefix` et `IdPart` (suffixes `IntroBlurb`, `MedDescription`, `TabDescription`, `WikiDescription`). **Chez nous on redéfinit ces propriétés avec des constantes de `TextKeys`**, pour que les tests de traduction voient chaque clé.
- `CustomRoleSingleton<T>` et `RoleId.Get<T>()` ne marchent qu'après le chargement du menu principal.
- Membres de type géré sur un rôle : les marquer `[HideFromIl2Cpp]`.

## Rôle neutre et fin de partie

- `Team => ModdedRoleTeams.Custom` ; pour l'attribution, un neutre prend une place d'équipier.
- Fin de partie : classe qui dérive de `CustomGameOver` (enregistrée seule) ; `VerifyCondition(sender, winners)`, `BeforeEndGameSetup` / `AfterEndGameSetup(EndGameManager)` pour l'écran de fin.
- Déclenchement : `CustomGameOver.Trigger<T>(winners)`, à appeler chez l'hôte seulement.
- Gagnants affichés : tout joueur dont `Role.DidWin(reason)` est vrai (`reason == CustomGameOver.GameOverReason<T>()`), ou dont un modificateur `GameModifier.DidWin` répond.
- `BeforeGameEndEvent` (annulable, chez l'hôte) permet de bloquer une fin de partie du jeu.

- **Constaté en jeu** : les gagnants sont calculés par MiraAPI à la fin, d'après `Role.DidWin` du rôle **du moment** ; un joueur mort n'a plus qu'un rôle de fantôme. Pour un rôle qui gagne en mourant, retenir soi-même le gagnant et remplacer `EndGameResult.CachedWinners` après MiraAPI (voir `JesterPatches`).
- **Constaté en jeu** : `NetworkedPlayerInfo.RoleWhenAlive` ne donne pas le rôle de mod d'un fantôme. Suivre soi-même les rôles (`RoleManager.SetRole`).

## Vote

- MiraAPI remplace tout le vote du jeu (`MeetingHud.CmdCastVote` compris) : intercepter les méthodes du jeu ne sert à rien. Les votes sont dans `joueur.GetVoteData().Votes` (vidés au début de chaque réunion).
- Mannequins : MiraAPI les fait voter lui-même et annonce `DummyVoteEvent` (annulable ; `PlayerIsValid`, `CanSkip`) avant de tirer au hasard. Annuler remet le mannequin en attente.
- Les évènements demandent `[RegisterEventContainer]` sur la classe et `[RegisterEvent]` sur la méthode.
- **Jamais d'évènement dans une classe qui porte un attribut Harmony** : MiraAPI 0.6.2 saute ces classes à l'enregistrement, sans erreur. Les évènements vont dans une classe imbriquée `Events` sans patch (20 décembre 2026) ; un test (`EventContainerRulesTests`) et une ligne de journal au chargement (« Évènements : … ») le contrôlent.

## Options d'un rôle

- `class XOptions : AbstractOptionGroup<XRole>` : le groupe apparaît dans les réglages avancés du rôle. Lecture : `OptionGroupSingleton<XOptions>.Instance`.

## Bouton avec cible

- `class XButton : CustomActionButton<PlayerControl>` : `Name` (clé de traduction), `Cooldown`, `Sprite`, `Enabled(role)`, `GetTarget()`, `SetOutline(active)`, `IsTargetValid(target)`, `OnClick()`, `Distance`.
- Cible la plus proche : `PlayerControl.LocalPlayer.GetClosestPlayer(bool includeImpostors, float distance, bool ignoreColliders = false, bool includeGhosts = false, Predicate<PlayerControl>? predicate = null)`.
- Le délai repart seul après `OnClick` ; tous les boutons sont remis à zéro au début d'une réunion et à la reprise du jeu. À la main : `CustomButtonSingleton<XButton>.Instance.ResetCooldownAndOrEffect()`, `SetTimer(x)`.

- Bouton à deux états (exemple : `NinjaButton`, Marquer puis Assassiner) : `Cooldown` peut dépendre de l'état, MiraAPI le relit après chaque clic ; `InitialCooldown` pour le premier délai ; `OverrideName(texte)` change le libellé (lui donner le texte déjà traduit) ; `FixedUpdate(PlayerControl)` se redéfinit pour suivre l'état. Toujours `Location => ButtonLocation.BottomRight` (demande de l'utilisateur).

## Meurtre vu par tous

- `source.RpcCustomMurder(target, didSucceed: true, resetKillTimer: true, createDeadBody: true, teleportMurderer: true, showKillAnim: true, playKillSound: true)`. `resetKillTimer` ne touche que le délai de meurtre du jeu : `false` pour un rôle à bouton.
- Déroulement : `BeforeMurderEvent` (annulable) chez tous, l'hôte décide, puis `AfterMurderEvent` chez tous.
- Mort sans tueur : pas d'aide prévue. Essayé chez nous : `joueur.RpcCustomMurder(joueur, ...)` (à confirmer en jeu).

## Messages entre joueurs (Reactor)

- `[MethodRpc((uint)MonRpc.X)] public static void RpcX(this PlayerControl source, ...)` : méthode statique, premier paramètre un objet réseau ; s'exécute chez tous. Types admis : entiers, `float`, `bool`, `string`, `Vector2`, `Color`, énumérations, `PlayerControl`, `NetworkedPlayerInfo`.

## Réglages du joueur (écran d'options du jeu, pas le lobby)

- Classe qui dérive de `MiraAPI.LocalSettings.LocalSettingsTab`, constructeur `(ConfigFile config) : base(config)` : MiraAPI la découvre seul, la construit avec le fichier de config du mod et ajoute un onglet dans l'écran d'options du jeu. Chez nous : `Features/PlayerSettings/PlayerSettingsTab.cs`.
- `TabName` : nom de l'onglet (traduit s'il est une clé ; le bouton n'affiche que les initiales, le nom entier au survol). `TabAppearance` : couleurs et icône, facultatif.
- Un réglage : propriété `ConfigEntry<bool>` créée par `config.Bind(section, clé, défaut, description)` et marquée `[LocalToggleSetting(nom)]` ; `[LocalSliderSetting]` et `[LocalEnumSetting]` existent aussi. Le nom et la **section** sont traduits s'ils sont des clés de texte ; la section sert de titre dans l'onglet. Le bouton affiche « nom : Activé » : nom court.
- L'explication au survol du bouton est la description (second argument de l'attribut, sinon celle de `config.Bind`), affichée **sans traduction** et sans moyen prévu de la changer. Chez nous : on y met une clé de texte et `PlayerSettingsTab.TranslateDescriptions` écrit le texte traduit dans le champ `<Description>k__BackingField` du réglage (dans `CreateTab` et `Open`).
- Lecture : `LocalSettingsTabSingleton<T>.Instance.MaPropriete.Value`. Changement : `OnOptionChanged(ConfigEntryBase)`.

## Modificateurs

- Classe qui dérive de `GameModifier` (enregistrée seule) : `ModifierName`, `GetDescription()`, `GetAssignmentChance()`, `GetAmountPerGame()`, `IsModifierValidOn(role)`, `DidWin(reason)`. Attribués par l'hôte après les rôles.
- Les réglages de nombre et de chance ne sont **pas** créés automatiquement : écrire un `AbstractOptionGroup<TModifier>` et y lire `GetAssignmentChance()` et `GetAmountPerGame()` (tous deux obligatoires). Exemple chez nous : `Features/Roles/Bait/`.
- Textes : `ModifierNameLocale`, `ModifierMedDescriptionLocale`, `ModifierWikiDescriptionLocale` sont des clés, à redéfinir avec des constantes de `TextKeys` comme pour les rôles. `GetDescription()` doit rendre un texte : s'il est vide, MiraAPI cache le modificateur au joueur (`HideOnUi`).
- **Un seul modificateur par joueur** (règle du mod) : tout modificateur redéfinit `IsModifierValidOn(role) => OneModifier.Allows(role)`. MiraAPI évite seulement de donner deux fois le même. Un modificateur donné n'entre dans `ActiveModifiers` qu'au `FixedUpdate` suivant : pendant le tirage, passer par `HasModifier<T>(true)`, qui regarde aussi ceux en attente.
- `AfterMurderEvent` arrive à la **fin de l'animation** : si la mort termine la partie, il vient après `OnGameEnd`. Pour agir au moment de la mort : `PlayerControl.Die` (voir `DeathLog`).
- Meurtre : `AfterMurderEvent` est annoncé chez tous pour le bouton Tuer du jeu (à la fin de l'animation) comme pour `RpcCustomMurder`.
- `joueur.HasModifier<T>()`, `TryGetModifier<T>(out var m)`, `RpcAddModifier<T>()`, `RpcRemoveModifier<T>()`. Méthodes à redéfinir : `OnActivate`, `OnDeath(reason)`, `OnMeetingStart`, `Update`.

## Événements

- `[RegisterEvent] public static void X(TypeEvenement e)`, dans une classe quelconque (ou `[RegisterEventContainer]`).
- Utiles : `BeforeMurderEvent`, `AfterMurderEvent` (`Source`, `Target`, `DeadBody`), `PlayerDeathEvent`, `StartMeetingEvent`, `HandleVoteEvent`, `ProcessVotesEvent` (chez l'hôte ; `Votes` modifiable, `ExiledPlayer` réglable), `VotingCompleteEvent`, `EjectionEvent`, `RoundStartEvent`, `ReportBodyEvent` (annulable), `BeforeGameEndEvent`, `GameEndEvent`, `SetRoleEvent`.
- Maire (vote double) : dans `ProcessVotesEvent`, ajouter une seconde fois le vote du Maire à `e.Votes`. `CustomVote` = (`Voter`, `Suspect`), 253 = vote blanc.
