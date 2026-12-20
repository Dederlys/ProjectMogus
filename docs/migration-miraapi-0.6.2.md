# Migration vers MiraAPI 0.6.2 — plan

Rédigé le 20 décembre 2026. Le mod est en 0.1.12, compilé contre MiraAPI 0.6.1. MiraAPI 0.6.2 est sortie le 19 décembre 2026.

**État au 20 décembre 2026 : l'étape 1 est faite** (évènements sortis des classes à patchs, partie 1.1), compilée et testée, **pas encore vue en jeu**. Le mod reste compilé contre la 0.6.1 ; les étapes 2 à 6 ne sont pas commencées. Ce document dit quoi changer, où, dans quel ordre, et comment le valider. Il complète `docs/dependances-miraapi.md` (à relire avant toute mise à jour de MiraAPI).

## En bref

- **Pas d'urgence.** Le livrable PC embarque la `MiraAPI.dll` du profil, et Starlight laisse choisir la version de MiraAPI : on peut rester en 0.6.1 sur les deux plateformes.
- **La migration deviendra obligatoire** : la 0.6.2 passe le code déprécié en erreur de compilation et annonce sa suppression à la prochaine version majeure.
- **Ne jamais poser la `MiraAPI.dll` 0.6.2 à côté de la 0.1.12 ou d'une version plus ancienne** : 43 évènements du mod ne seraient plus appelés, sans aucun message. Les versions suivantes n'ont plus ce défaut (étape 1), mais restent compilées pour la 0.6.1.
- **Travail obligatoire** : 21 classes à réorganiser (fait), 21 attributs à corriger, 92 options à passer en entier. Le reste est du nettoyage.
- **Coût réel : les essais en jeu.** Presque tous les rôles sont à revalider. D'où une version dédiée, sans autre changement.

### Ce qui a été vérifié, et comment

| Vérification | Résultat |
|---|---|
| Lecture des notes de version et du code modifié entre 0.6.1 et 0.6.2 (148 fichiers) | Fait |
| Compilation d'une **copie** du mod contre la 0.6.2, sans rien corriger | 21 erreurs `CS0619`, toutes sur les options à choix |
| Même copie, attributs corrigés | Compile, 0 avertissement : aucun autre code déprécié n'est utilisé |
| Même copie, 92 options passées en `int` | Compile après 9 retouches (partie 1.3) |
| Comportement en jeu | **Rien n'a été lancé.** Tout ce qui touche à l'affichage et aux évènements reste à voir en jeu |
| Compilation Android de la copie | Non concluante (compilation trop rapide pour être sûre) : à refaire sur le vrai projet |

Dépendances de MiraAPI 0.6.2 : inchangées (Reactor 2.5.0-ci.371 au minimum, bibliothèques du jeu 2026.9.29).

## Ordre des travaux

Une étape par commit, compilation PC et Android et tests unitaires après chacune. Les étapes 1 à 4 vont ensemble dans la même version ; les étapes 5 et 6 peuvent attendre.

| N° | Étape | Obligatoire | Partie |
|---|---|---|---|
| 1 | Séparer les évènements des patchs — **fait le 20 décembre 2026**, reste à voir en jeu | Oui | 1.1 |
| 2 | Passer à la 0.6.2 et corriger les options à choix | Oui | 1.2 |
| 3 | Passer les options entières en `int`, retirer `IntPercentSuffixPatch` | Oui | 1.3 |
| 4 | Revérifier les appuis sur MiraAPI, mettre les documents et le profil à jour | Oui | 1.4, 1.5 |
| 5 | Simplifications permises par la 0.6.2 | Non | 3 |
| 6 | Textes du jeu repris par `@vanilla:` | Non, à décider | 3.4 |

L'étape 1 ne dépend pas de la 0.6.2 : elle marche à l'identique en 0.6.1. La faire en premier, dans une version ordinaire, retire le seul risque silencieux et permet de la valider au fil des séances d'essais habituelles.

---

## 1. Ce qui casse

### 1.1 Évènements qui ne seraient plus appelés (21 classes, 43 évènements)

**Cause.** En 0.6.2, MiraAPI saute toute classe qui porte un attribut Harmony quand elle enregistre les évènements, les rôles, les boutons et les options (`MiraPluginManager.ProcessAssemblyTypes`). Nos 21 classes ci-dessous portent `[RegisterEventContainer]` **et** `[HarmonyPatch]`. Aucune erreur à la compilation ni au journal.

**Correction.** Dans chaque fichier, déplacer les méthodes `[RegisterEvent]` dans une classe imbriquée, et retirer `[RegisterEventContainer]` de la classe d'origine :

```csharp
[HarmonyPatch]
public static class DeputyState
{
    // … état et patchs Harmony, inchangés …

    [RegisterEventContainer]
    public static class Events
    {
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e) { … }
    }
}
```

- Une classe imbriquée garde l'accès aux membres privés : pas de visibilité à élargir.
- Elle ne porte aucun attribut Harmony : MiraAPI la voit, Harmony l'ignore.
- `NinjaEvents` fait l'inverse des autres : c'est son unique patch (`AfterShipStart`) qui part dans une classe imbriquée `Patches`, le nom du fichier reste juste.
- Les quatre classes déjà saines servent de modèle et ne changent pas : `BaitEvents`, `ButtonStart`, `MayorVoteEvents`, `TestVoteEvents`.

**Fait le 20 décembre 2026** (demande de l'utilisateur), encore en 0.6.1 :

- 20 classes ont maintenant une classe imbriquée `Events` ; `NinjaEvents` a une classe imbriquée `Patches`. 43 gestionnaires déplacés, aucun autre changement de code.
- Compilation PC et Android sans erreur ni avertissement ; 346 tests réussis.
- Contrôle sur la DLL compilée : 25 classes d'évènements sans attribut Harmony, 47 gestionnaires, aucune en défaut.
- **Pas encore vu en jeu** : essais ajoutés en tête de `docs/essais-en-jeu.md`.

**Garde-fou en place** (le défaut est silencieux, il devient bruyant) :

- `tests/ProjetMogus.Tests/EventContainerRulesTests.cs` : parcourt les sources du mod et échoue si une classe à patchs Harmony contient un `[RegisterEvent]`, ou si le compte change (25 classes, 47 gestionnaires : à mettre à jour quand on ajoute un évènement) ;
- `Journal/EventContainerCheck.cs`, au chargement du mod : ligne « Évènements : 25 classe(s), 47 gestionnaire(s) que MiraAPI peut enregistrer. », et une ligne d'erreur par classe en défaut (règle dans `Journal/EventContainerRules.cs`).

**Les 21 classes, et l'essai qui valide chacune.** Les sections citées sont celles de `docs/essais-en-jeu.md`.

| Fichier (`Features/…`) | Évènement | Ce qui ne marcherait plus | Section d'essais |
|---|---|---|---|
| `GameSummary/DeathLog.cs` | `AfterMurderEvent` | Filet de sécurité : une mort non notée par ailleurs manque au résumé | Résumé de fin de partie |
| `Misc/DeadPetPatches.cs` | `RoundStartEvent` | Les familiers des morts ne disparaissent plus après une réunion | Familiers des morts |
| | `PlayerDeathEvent` | Le fantôme ne revoit pas les familiers cachés | |
| `Misc/FirstShieldState.cs` | `RoundStartEvent` | L'hôte ne choisit plus de protégé : pas de bouclier | Bouclier de début de partie (C19) |
| | `BeforeMurderEvent` | Un meurtre parti malgré le bouclier n'est plus annulé | |
| `Roles/Arsonist/ArsonistState.cs` | `StartMeetingEvent` | L'arrosage en cours survit à la réunion | Pyromane |
| `Roles/Bloody/BloodyState.cs` | `AfterMurderEvent` | Le tueur d'un Sanglant ne laisse plus de traînée | Sanglant |
| `Roles/Bomber/BomberState.cs` | `StartMeetingEvent` | Filet : bombe encore là à l'ouverture de la réunion | Poseur de bombe |
| | `RoundStartEvent` | Le mod ne sait plus que la réunion est finie | |
| `Roles/BountyHunter/BountyTracker.cs` | `BeforeMurderEvent` | La prime n'est plus reconnue au moment du meurtre | Chasseur de primes |
| | `AfterMurderEvent` | Le délai de meurtre du Chasseur (réduit sur la prime, pénalité sinon) n'est plus appliqué | |
| | `EndMeetingEvent` | Pas de nouvelle prime après une réunion | |
| `Roles/Deputy/DeputyState.cs` | `MiraButtonClickEvent` | Un joueur menotté peut se servir de ses boutons de rôle | Adjoint |
| | `StartMeetingEvent` | La réunion ne libère plus le joueur menotté | |
| | `PlayerDeathEvent` | Les menottes d'un mort ne sont pas oubliées | |
| | `EndMeetingEvent` | Pas de promotion « après la réunion suivante » | |
| `Roles/Detective/DetectiveState.cs` | `AfterMurderEvent` | Le rapport du Détective n'a plus ni tueur ni heure | Détective |
| `Roles/Lovers/LoversFarewell.cs` | `StartMeetingEvent` | La scène d'adieu n'est pas remise à zéro | Amoureux |
| | `BeforeRoundStartEvent` | La suite de l'adieu, à la reprise de la manche après l'éjection, ne se joue plus | |
| | `EjectionEvent` | The Airship : pas de phrase d'adieu | |
| `Roles/Lovers/LoversState.cs` | `RoundStartEvent` | Secours : le couple n'est pas tiré si MiraAPI n'a pas distribué de modificateurs | Amoureux |
| | `IntroRoleRevealEvent` | Pas de ligne « amoureux de X » à la révélation du rôle | |
| | `PlayerDeathEvent` | Le partenaire ne meurt pas de chagrin | |
| | `BeforeGameEndEvent` | Les imposteurs gagnent au nombre alors qu'un couple mixte est vivant | |
| `Roles/Medic/MedicShield.cs` | `EndMeetingEvent` | Un bouclier en attente ne s'active pas, ou ne devient pas visible | Médecin (parties 1 et 2) |
| | `BeforeMurderEvent` | **Le bouclier ne protège plus** | |
| | `AfterMurderEvent` | Le rapport du Médecin n'a plus d'heure | |
| `Roles/Medium/MediumState.cs` | `AfterMurderEvent` | Les morts ne sont plus notées : pas d'âmes | Médium |
| | `EndMeetingEvent` | Les morts de la manche ne deviennent pas des âmes | |
| | `StartMeetingEvent` | Les réponses ne s'écrivent pas dans la discussion | |
| `Roles/Morphling/MorphlingState.cs` | `StartMeetingEvent` | L'apparence volée reste pendant la réunion | Morphling |
| | `EndMeetingEvent` | L'échantillon n'est pas perdu, le délai ne repart pas | |
| `Roles/Ninja/NinjaEvents.cs` | `EndMeetingEvent` | La marque survit à la réunion | Pas de section propre : B1.5, C19.2, D9 (effets vus par un autre joueur) |
| | `AfterMurderEvent` | La suite d'un meurtre du Ninja (assassinat ou meurtre ordinaire) n'est plus traitée | |
| `Roles/PortalMaker/PortalState.cs` | `EndMeetingEvent` | Les portails posés ne deviennent pas utilisables par tous | Faiseur de portails |
| | `StartMeetingEvent` | Le journal des passages n'arrive pas dans la discussion | |
| `Roles/TieBreaker/TieBreakerPatches.cs` | `EjectionEvent` | Pas de mention du Départage à l'éjection | Départage |
| `Roles/Tracker/TrackerState.cs` | `EndMeetingEvent` | La cible suivie n'est pas oubliée après la réunion | Traqueur |
| `Roles/Trapper/TrapperState.cs` | `StartMeetingEvent` | La liste des pièges révélés n'arrive pas, les pièges restent | Trappeur |
| | `EndMeetingEvent` | Les pièges ne se réarment pas | |
| `Roles/Trickster/TricksterState.cs` | `EndMeetingEvent` | Les boîtes ne deviennent pas des évents | Farceur |
| `Roles/Undertaker/UndertakerState.cs` | `StartMeetingEvent` | Le transport du cadavre ne s'arrête pas à la réunion | Croque-mort |
| | `BeforeMurderEvent` | Filet : un meurtre pendant le transport n'est plus refusé | |

**Validation minimale** si l'on ne refait pas tout : le journal de chargement (25 classes, 47 gestionnaires), puis une partie par famille d'évènement — un meurtre sous bouclier du Médecin (`BeforeMurderEvent`), un Sanglant tué (`AfterMurderEvent`), une réunion avec Morphling transformé et pièges posés (`StartMeetingEvent`, `EndMeetingEvent`), une éjection d'amoureux (`EjectionEvent`, `PlayerDeathEvent`), un début de partie avec bouclier (`RoundStartEvent`), un clic menotté (`MiraButtonClickEvent`). Les évènements étant enregistrés tous de la même façon, une famille qui marche dans une classe marche dans les autres ; le journal couvre le reste.

Corrigé aussi dans `docs/dependances-miraapi.md` (partie 2) : `DeputyState.OnModButtonClick` est devenu `DeputyState.Events.OnModButtonClick` ; les autres lignes ne citent que des fichiers.

### 1.2 Options à choix : 21 attributs qui ne compilent plus

**Cause.** Le constructeur `ModdedEnumOptionAttribute<T>(titre, string[] libellés)` est déprécié avec erreur.

**Piège.** Nommer seulement `values:` ne suffit pas : le compilateur choisit encore l'ancien constructeur (essayé). Il faut nommer aussi `allowedValues`.

```csharp
// Avant
[ModdedEnumOption<TaskBarMode>(T.TaskBar, new[] { T.TaskBarAlways, T.TaskBarMeetings, T.TaskBarNever })]
// Après
[ModdedEnumOption<TaskBarMode>(T.TaskBar, allowedValues: null, values: new[] { T.TaskBarAlways, T.TaskBarMeetings, T.TaskBarNever })]
```

**Les 21 endroits** (fichier et ligne de l'attribut) :

| Fichier (`Features/…`) | Lignes | Énumération |
|---|---|---|
| `Maps/MapDisplayOptions.cs` | 18 | `VentMapVisibility` |
| `Maps/Settings/SkeldSettings.cs` | 43, 67 | `KillDistanceChoice`, `TaskBarMode` |
| `Maps/Settings/MiraSettings.cs` | 44, 68 | idem |
| `Maps/Settings/PolusSettings.cs` | 44, 68 | idem |
| `Maps/Settings/AirshipSettings.cs` | 44, 68 | idem |
| `Maps/Settings/FungleSettings.cs` | 44, 68 | idem |
| `Maps/Settings/FungleSettings.Modifications.cs` | 36 | `GlintAudience` |
| `Misc/MiscOptions.cs` | 33 | `FirstShieldMode` |
| `Roles/Deputy/DeputyRole.cs` | 71 | `DeputyPromotion` |
| `Roles/Medic/MedicOptions.cs` | 19, 24 | `ShieldVisibility`, `ShieldActivation` |
| `Roles/Trapper/TrapperRole.cs` | 67 | `TrapInfo` |
| `TestPlayers/TestPlayerOptions.cs` | 27, 47, 61, 78 | `HostTestRole` (deux fois), `TestVoteMode`, `DevBinocularMode` |

**Deux changements de comportement à connaître :**

- La 0.6.2 lève une exception **au chargement** si le nombre de libellés diffère du nombre de valeurs de l'énumération, ou si la valeur par défaut n'est pas permise. Jusqu'ici une liste trop courte passait. À surveiller pour `HostTestRole`, qui grandit à chaque rôle ajouté.
- `Features/TestPlayers/RoleListPatches.cs` trie sur place les trois tableaux de l'option (`UnderlyingValues`, `Values`, `StringNameValues`). Ils existent toujours, mais sont construits autrement.

**Essais :**

- Compilation PC et Android sans erreur ni avertissement.
- Journal BepInEx au chargement : aucune ligne « Failed to register options ».
- En jeu, ouvrir chacune des 21 options : libellés traduits (pas la clé), dans le bon ordre, valeur par défaut correcte.
- « Rôle de l'hôte » et « Rôle forcé de ce joueur de test » : liste triée, « Aléatoire » en premier ; ligne de journal « Outil de test : … triée ».
- Charger les presets `Essais-solo` et `Essais-groupe` : les options à choix reprennent leur valeur.
- À plusieurs : un changement de l'hôte arrive chez les autres joueurs avec le bon libellé.

### 1.3 Options chiffrées entières : 92 propriétés à passer en `int`

**Cause.** En 0.6.1, MiraAPI traitait en entier toute option dont le minimum, le maximum, le pas et la valeur par défaut sont entiers. En 0.6.2, il faut **en plus** que la propriété soit de type `int`. Nos 149 options chiffrées sont toutes en `float`.

**Effet si on ne fait rien.** D'après le code, les 92 options entières deviennent des réglages décimaux au format « 0.0 » : « 80.0s », « 20.0% », « 4.0 » rôles d'équipier. Les 57 options à pas décimal (délais de 2,5 s, multiplicateurs) ne changent pas : elles sont déjà décimales aujourd'hui.

**Correction retenue.** Passer les 92 propriétés en `int` : c'est la voie prévue par MiraAPI et elle garde exactement le réglage entier d'aujourd'hui. L'autre voie (garder `float` et forcer le format « 0 ») transformerait ces réglages en décimaux, avec un comportement que je n'ai pas vérifié.

**Les 92 options** (liste en annexe A) et **les 9 retouches que cela entraîne**, relevées en compilant la copie :

| Fichier | Retouche |
|---|---|
| `Features/Maps/IMapSettings.cs` l. 33-35, 40-43 | 7 membres de l'interface en `int` : `CommonTasks`, `LongTasks`, `ShortTasks`, `EmergencyMeetings`, `EmergencyCooldown`, `DiscussionTime`, `VotingTime` |
| `Features/Maps/Settings/PolusSettings.Modifications.cs` l. 16 | `VanillaSeismicCountdown` devient `const int … = 60` |
| `Features/Maps/MapRotationOptions.cs` l. 84 (`GetWeights`) | écrire `new (int MapId, float Weight)[]` : la logique de rotation et ses tests restent en `float` |

Les valeurs par défaut écrites `1f`, `15f`, `120f` deviennent `1`, `15`, `120`. Aucune division entière n'apparaît : la seule division sur une de ces options (`ChameleonState.cs` l. 57) divise par `100f`.

**Ne pas changer** : `MapRotationOptions.ChancesChanged(float value)`. MiraAPI appelle ce gestionnaire avec le type de l'option (`float` pour toute option chiffrée), pas celui de la propriété.

**À retirer** : `Fixes/IntPercentSuffixPatch.cs`. La 0.6.2 patche elle-même `IntGameSetting.GetValueString` et rend tous les suffixes.

**Essais :**

- Tests unitaires (`tester.ps1`) : rotation des cartes, plafond des rôles d'imposteur, règles des rôles.
- En jeu, menu des réglages : aucune option entière n'affiche de décimale. Contrôler au moins une option par suffixe : secondes (« Durée du bouclier de début de partie »), pourcentage (« Chances : The Skeld »), sans suffixe (« Rôles d'équipier »), infini à zéro (« Temps de vote », tirs du Devin).
- Une option décimale n'a pas bougé : « Délai entre deux meurtres » (30.0s), vision (1.50x).
- Curseurs des chances de carte et ligne « Total des chances » (`WeightSlider`, `WeightTotal`) : le total suit, le curseur se déplace.
- Plafond « Imposteurs avec un rôle spécial » (`ImpostorRoleCap`) : ne dépasse pas le nombre d'imposteurs.
- Réglages par carte : les valeurs entières (tâches, réunions) sont bien appliquées à la partie.
- Résumé des réglages du salon (panneau de droite) et notification de changement : même affichage que dans le menu.
- Presets `Essais-solo`, `Essais-groupe` et un profil enregistré avant la migration : toutes les valeurs reviennent. Les valeurs sont stockées en décimal dans les deux versions, aucune conversion n'est attendue.
- Onglet Modificateurs : chances et nombres des modificateurs (Appât, Sanglant, Caméléon, Amoureux, Départage).

### 1.4 Appuis sur MiraAPI à revérifier

Tous sont encore présents dans le code de la 0.6.2. Le menu des réglages a été en partie réécrit (`MenuState`, `GameOptionsMenuPatch`) : la lecture ne remplace pas l'essai.

| Appui (`docs/dependances-miraapi.md`) | État en 0.6.2 | Essai |
|---|---|---|
| N° 1 : `GameOptionsMenuPatch.ModifiersUpdate(ref float)` | Même nom, même signature, toujours privée | Onglet Modificateurs présenté comme l'onglet Rôles ; pas de ligne « … introuvable » |
| N° 2 : `MenuState.UpdateUi`, boutons `ModifiersButton`, `SmallRolesButton`, `SmallModifiersButton`, positions −3,65 et −2,27 | Inchangés. Nouveau : `RestoreButtonLayout` remet les deux grands boutons à leur place avant chaque mise en page | « Rôles » et « Modificateurs » côte à côte, rien ne déborde, y compris après un changement de mod et un retour |
| N° 3 : champ `<Description>k__BackingField` de `LocalSettingBase<T>` | Inchangé | Réglages du joueur : explication traduite au survol |
| N° 4 : propriété `Value` de `ModdedOption<T>` | Inchangée | Profils : « modifié » n'apparaît qu'après un vrai changement |
| Interrupteurs `ApiHandlesRoleSelect`, `MiraAssignsModifiers` | Inchangés | Tirage des rôles par camp, un seul modificateur par joueur |
| `CustomMurderRpc.CustomMurder` (11 paramètres) | Signature inchangée | Résumé de fin de partie, Morphling |
| `KillButton.DoClick`, `Vent.CanUse`, `OnGameEnd`, `GamePresetsTab.OnEnable` | Patchs de MiraAPI inchangés, même priorité | Adjoint menotté, évents du Farceur, victoire du Bouffon, onglet des profils |
| `OptionBehaviour.SetClickMask` après chaque ligne d'option | Inchangé | Curseurs des chances de carte |
| `OptionPreset.LoadPreset`, `ResetOption`, `SavePresetPopup.CreatePopup` | Inchangés | Chargement et enregistrement d'un profil |

Aucune de nos quatre demandes d'évolution n'est dans la 0.6.2 : les quatre appuis internes restent nécessaires.

### 1.5 Autour du code

| Où | À faire |
|---|---|
| `ProjetMogus.csproj` l. 23 | `AllOfUs.MiraAPI` en `0.6.2` |
| Profil BepInEx du PC | Remplacer `plugins\MiraAPI.dll` par la 0.6.2 : `outils/creer-livrable.ps1` prend la DLL du profil pour le livrable |
| Starlight | Régler le profil Android sur MiraAPI 0.6.2 **en même temps** que l'envoi de la DLL |
| `PLAN.md` l. 6 | Version de MiraAPI |
| `docs/dependances-miraapi.md` | Version de référence, date, noms des gestionnaires déplacés, retrait de la mention de `IntPercentSuffixPatch` s'il y en a une |
| `docs/miraapi-roles.md` | Titre et relevé (0.6.1 → 0.6.2) ; ajouter la règle « jamais d'évènement dans une classe à patchs » |
| `CHANGELOG.md`, `CHANGELOG.fr.md` | Une ligne : MiraAPI 0.6.2 requise |
| Message aux testeurs | **Tous les joueurs passent à la même version de MiraAPI en même temps** que le mod |

---

## 2. Code déprécié

La compilation contre la 0.6.2 est le relevé exhaustif : une fois les 21 attributs de la partie 1.2 corrigés, **0 erreur et 0 avertissement**. Le mod n'utilise aucune autre API dépréciée.

| API dépréciée en 0.6.2 | Utilisée chez nous | Remplacement |
|---|---|---|
| `ModdedEnumOptionAttribute<T>(titre, string[])` | **Oui, 21 fois** | Partie 1.2, puis 3.1 pour la forme propre |
| `MiraLocaleManager.Register(guid)` sans assemblage | Non : `Texts.Register` passe déjà l'assemblage | — |
| `LoadableResourceAsset(chemin)`, `LoadableAudioResourceAsset(chemin)` sans assemblage | Non : les 45 appels passent `typeof(X).Assembly` | — |
| `PreloadedAsset<T>` | Non | `LoadableAssetWrapper<T>` |
| `ModdedEnumOption` non générique, `MiraEventWrapper`, constructeurs de `CustomColor` sans luminosité, `Darken`/`Lighten`, `RegisterExtraValue`, `PropertySetterPatch` | Non | — |

---

## 3. Simplifications permises par la 0.6.2

Aucune n'est obligatoire. Classées par intérêt.

### 3.1 Libellés des options à choix par préfixe (recommandé)

Avec un préfixe, MiraAPI compose la clé de traduction de chaque libellé : préfixe + nom de la valeur. Le tableau de libellés disparaît, et avec lui le risque de liste désaccordée (partie 1.2).

```csharp
[ModdedEnumOption<KillDistanceChoice>(T.KillDistance, idPrefix: "ProjetMogus.Map.KillDistance.")]
```

- **Utilisable tout de suite** : `KillDistanceChoice` (10 attributs), dont les clés suivent déjà la règle (forme essayée dans la copie : elle compile). `FirstShieldMode` paraît conforme, à vérifier valeur par valeur.
- **Demande de renommer des clés** dans `TextKeys.cs`, `fr_FR.xml` et `en_US.xml` : `ShieldVisibility` (`Both` → `ShieldedAndMedic`), `DeputyPromotion` (`PromotionNow` → `Promotion.Immediately`), `TrapInfo` (`InfoGoodEvil` → `InfoType.GoodOrEvil`), et les autres à relever au moment de le faire.
- **Pas pour `TaskBarMode`** : c'est une énumération du jeu (`Normal`, `MeetingOnly`, `Invisible`).
- Essai : les mêmes que 1.2 ; aucun libellé ne doit afficher sa clé.

### 3.2 Retrouver une option par le nom de sa propriété (recommandé)

`ModdedOptionsManager.GetOption<TGroupe, TOption>(nameof(Propriété))` remplace les recherches dans `Children` (essayé dans la copie sur `WeightTotal` : compile).

| Où | Aujourd'hui | Après |
|---|---|---|
| `Features/Maps/WeightTotal.cs` l. 61-64 | `Children.OfType<ModdedNumberOption>().FirstOrDefault(IsTotal)` | `GetOption<MapRotationOptions, ModdedNumberOption>(nameof(MapRotationOptions.TotalWeight))` |
| `Features/Roles/Distribution/ImpostorRoleCap.cs` l. 132-134 | `Children.OfType<…>().FirstOrDefault(IsImpostorRoles)` | `GetOption<RoleDistributionOptions, ModdedNumberOption>(nameof(RoleDistributionOptions.ImpostorRoles))` |
| `Features/TestPlayers/RoleListPatches.cs` l. 29 | parcours de tous les `ModdedEnumOption<HostTestRole>` | deux appels nommés |

`MapRotationOptions.IsTotal` et `RoleDistributionOptions.IsImpostorRoles` deviennent peut-être inutiles (à vérifier : `IsTotal` sert aussi à `IsWeight`). Les parcours qui veulent **toutes** les options (`WeightSliderPatches` l. 40, `ModifierTab`) restent tels quels.

Essai : total des chances, plafond des rôles d'imposteur, tri des listes de rôles. `GetOption` écrit « Could not find an option… » au journal s'il ne trouve rien.

### 3.3 `Mathf` remplacé hors des images (à faire avec prudence)

MiraAPI recommande `Math`, `MathF` ou `MathUtilities` à la place de `Mathf`, plus coûteux à appeler. Le mod a 60 appels dans 25 fichiers. **Trois remplacements ne sont pas équivalents :**

| `Mathf` | Nombre | Remplacement | Piège |
|---|---|---|---|
| `Abs`, `Clamp`, `Max`, `Min`, `Exp` | 35 | `Math` / `MathF` | Aucun |
| `Lerp`, `InverseLerp`, `CeilToInt` | 7 | `MathUtilities` (pas de `Lerp` : l'écrire ou le garder) | Aucun |
| `RoundToInt` | 5 | `MathUtilities.RoundToInt` | Arrondit 2,5 à 3 ; `Mathf` l'arrondit à 2 |
| `Sign` | 3 | `MathF.Sign` | Rend 0 pour 0 ; `Mathf` rend 1 |
| `Approximately` | 10 | **À garder** | `MathUtilities.Approximately` compare presque à l'égalité stricte |

Fichiers les plus concernés : `Ui/ShapeSprites.cs` (7), `Features/Maps/WeightSlider.cs` (7), `Features/Roles/Guesser/ScrollList.cs` (6), `Features/Misc/GhostZoomState.cs` (4). Gain non mesuré : ne le faire que dans le code appelé à chaque image.

### 3.4 Textes du jeu repris par `@vanilla:` (à décider)

Un texte de nos fichiers de langue peut renvoyer à un texte du jeu : `<string name="…">@vanilla:StringNames.GameKillCooldown</string>`. Le libellé vient alors du jeu, **dans toutes ses langues** (le mod n'a que le français et l'anglais).

Candidats : les réglages par carte, qui doublent ceux du jeu.

| Notre clé (`ProjetMogus.Map.…`) | Texte du jeu présumé |
|---|---|
| `KillCooldown`, `KillDistance`, `PlayerSpeed`, `CrewVision`, `ImpostorVision` | `GameKillCooldown`, `GameKillDistance`, `GamePlayerSpeed`, `GameCrewLight`, `GameImpostorLight` |
| `CommonTasks`, `LongTasks`, `ShortTasks`, `VisualTasks`, `TaskBar` | `GameCommonTasks`, `GameLongTasks`, `GameShortTasks`, `GameVisualTasks`, `GameTaskBarMode` |
| `EmergencyMeetings`, `EmergencyCooldown`, `DiscussionTime`, `VotingTime`, `AnonymousVotes`, `ConfirmEjects` | `GameNumMeetings`, `GameEmergencyCooldown`, `GameDiscussTime`, `GameVotingTime`, `GameAnonymousVotes`, `GameConfirmImpostor` |
| `KillDistance.Short` / `Medium` / `Long` | `SettingShort`, `SettingMedium`, `SettingLong` |
| `TaskBar.Always` / `Meetings` / `Never` | `SettingNormalTaskMode`, `SettingMeetingTaskMode`, `SettingInvisibleTaskMode` |

- Ces noms existent dans les bibliothèques du jeu 2026.9.29, mais leur correspondance exacte avec nos libellés est **à contrôler un par un**.
- Un nom faux n'est pas vu à la compilation : MiraAPI écrit « Failed to parse vanilla StringNames enum » au journal.
- Le mot du jeu remplace le nôtre : « Délai entre deux meurtres » deviendrait le libellé officiel. C'est le point à décider.
- Essai : les cinq groupes de réglages par carte, en français puis en anglais, et le journal.

### 3.5 Possibilités notées, non retenues

| Nouveauté | Pourquoi pas maintenant |
|---|---|
| `allowedValues` : n'offrir qu'une partie d'une énumération | Aucun besoin aujourd'hui ; utile si un jour une option ne doit montrer que certains rôles |
| Suffixes `Minutes` et `Degrees` | Toutes nos durées sont en secondes |
| Options statiques (sans instance) | Réécrirait tous les groupes d'options pour un gain de forme |
| `ShowNotif` surchargeable | `WeightTotal` utilise déjà `ShowNotification = false`, qui suffit |
| `GetParsed` avec `string.Format` | `Texts.Format` utilise des repères nommés (« %name% »), plus lisibles |
| Options à cases multiples (`ModdedFlagsOption`) | Présentes dans le code, absentes des notes de version : à ne pas utiliser avant qu'elles soient annoncées |

---

## 4. Essais : récapitulatif

| Niveau | Quoi | Quand |
|---|---|---|
| Compilation | PC et `-p:GameLibs=Android`, 0 erreur, 0 avertissement | Après chaque étape |
| Tests unitaires | `tester.ps1`, plus le nouveau test « pas d'évènement dans une classe à patchs » | Après chaque étape |
| Journal de chargement | « Évènements : 25 classes, 47 gestionnaires » ; aucune ligne « Failed to register », « does not exist », « introuvable », « Could not find an option » | Premier lancement de chaque étape |
| Séance solo | Menu des réglages (1.2, 1.3, 1.4), puis une partie par famille d'évènement (1.1) | Étapes 1 à 4 |
| Séance à plusieurs | Synchronisation des options, bouclier du Médecin chez un autre joueur, Amoureux, effets vus par un autre joueur | Avant de livrer |
| Android | Lancement sous Starlight avec MiraAPI 0.6.2, menu des réglages au doigt | Quand Starlight le permet |

Les essais à ajouter à `docs/essais-en-jeu.md` au moment de la migration : affichage des options chiffrées (1.3) et ouverture des 21 options à choix (1.2). Les autres existent déjà, section par section.

## 5. Décisions à prendre

| N° | Question | Proposition |
|---|---|---|
| 1 | Faire l'étape 1 (évènements) dès la prochaine version, encore en 0.6.1 ? | **Décidé et fait le 20 décembre 2026** |
| 2 | Migration dans une version dédiée ? | Oui, sans autre changement |
| 3 | Libellés par préfixe (3.1), avec renommage de clés ? | Oui pour les deux énumérations déjà conformes ; les autres au fil de l'eau |
| 4 | Reprendre les textes du jeu (3.4) ? | À toi de voir : gain pour les autres langues, perte de nos formulations |
| 5 | Remplacer `Mathf` (3.3) ? | Seulement dans le code appelé à chaque image, et pas `Approximately` |

---

## Annexe A — Les 92 options à passer en `int`

| Fichier | Nombre | Propriétés |
|---|---|---|
| `Features/Maps/MapRotationOptions.cs` | 6 | `SkeldWeight`, `MiraWeight`, `PolusWeight`, `AirshipWeight`, `FungleWeight`, `TotalWeight` |
| `Features/Maps/Settings/SkeldSettings.cs` | 7 | `CommonTasks`, `LongTasks`, `ShortTasks`, `EmergencyMeetings`, `EmergencyCooldown`, `DiscussionTime`, `VotingTime` |
| `Features/Maps/Settings/MiraSettings.cs` | 7 | idem |
| `Features/Maps/Settings/PolusSettings.cs` | 7 | idem |
| `Features/Maps/Settings/AirshipSettings.cs` | 7 | idem |
| `Features/Maps/Settings/FungleSettings.cs` | 7 | idem |
| `Features/Maps/Settings/PolusSettings.Modifications.cs` | 1 | `SeismicCountdown` |
| `Features/Maps/Settings/FungleSettings.Modifications.cs` | 2 | `BinocularsEjectDelay`, `BinocularsEjectCooldown` |
| `Features/Misc/MiscOptions.cs` | 1 | `FirstShieldDuration` |
| `Features/Roles/Arsonist/ArsonistOptions.cs` | 1 | `DouseDuration` |
| `Features/Roles/Bait/BaitOptions.cs` | 4 | `Amount`, `Chance`, `DelayMin`, `DelayMax` |
| `Features/Roles/Bloody/BloodyModifier.cs` | 3 | `Chance`, `Amount`, `TrailDuration` |
| `Features/Roles/Bomber/BomberRole.cs` | 2 | `FuseTime`, `VisibleAfter` |
| `Features/Roles/BountyHunter/BountyHunterOptions.cs` | 1 | `BountyDuration` |
| `Features/Roles/Chameleon/ChameleonModifier.cs` | 3 | `Chance`, `Amount`, `MinVisibility` |
| `Features/Roles/Deputy/DeputyRole.cs` | 1 | `MaxCuffs` |
| `Features/Roles/Distribution/RoleDistributionOptions.cs` | 3 | `CrewmateRoles`, `NeutralRoles`, `ImpostorRoles` |
| `Features/Roles/Engineer/EngineerOptions.cs` | 1 | `Fixes` |
| `Features/Roles/Guesser/GuesserOptions.cs` | 1 | `Shots` |
| `Features/Roles/Guesser/NiceGuesserRole.cs` | 1 | `Shots` |
| `Features/Roles/Lovers/LoversOptions.cs` | 3 | `Chance`, `Amount`, `ImpostorChance` |
| `Features/Roles/Medic/MedicOptions.cs` | 1 | `DisplayDelay` |
| `Features/Roles/Medium/MediumRole.cs` | 2 | `JokeChance`, `ExtraChance` |
| `Features/Roles/Ninja/NinjaOptions.cs` | 3 | `TraceDuration`, `TraceColorFade`, `InvisibleTime` |
| `Features/Roles/Swapper/SwapperRole.cs` | 2 | `InitialCharges`, `TasksPerCharge` |
| `Features/Roles/TieBreaker/TieBreakerModifier.cs` | 2 | `Chance`, `Amount` |
| `Features/Roles/Tracker/ModTrackerRole.cs` | 1 | `Interval` |
| `Features/Roles/Trapper/TrapperRole.cs` | 5 | `MaxCharges`, `TasksPerCharge`, `TriggersToReveal`, `ArmDelay`, `HoldTime` |
| `Features/Roles/Undertaker/UndertakerRole.cs` | 1 | `DragSpeed` |
| `Features/Roles/Vulture/VultureRole.cs` | 1 | `NumberToWin` |
| `Features/Tasks/TaskOptions.cs` | 3 | `CommonTasks`, `LongTasks`, `ShortTasks` |
| `Features/TestPlayers/TestPlayerOptions.cs` | 2 | `Count`, `TestRolePlayer` |

Règle pour une option future : minimum, maximum, pas et valeur par défaut entiers → propriété `int` ; sinon `float`.

Les 57 options qui restent en `float` (23 fichiers) ont un pas de 0,25, 0,5 ou 2,5 : délais des boutons, durées fines, vision, vitesse, rayon de la bombe.

## Annexe B — Refaire l'inventaire à la prochaine version de MiraAPI

1. Lire les notes de version et la comparaison de code entre les deux étiquettes (`https://github.com/All-Of-Us-Mods/MiraAPI/compare/<ancienne>...<nouvelle>`).
2. Chercher dans la comparaison : `Obsolete`, `MiraPluginManager` (ce qui est enregistré ou sauté), `ModdedNumberOption` et `ModdedEnumOption` (constructeurs), `MenuState` et `GameOptionsMenuPatch` (appuis n° 1 et 2), `AmongUs.props` (dépendances).
3. Compiler une **copie** du mod contre la nouvelle version : les erreurs et avertissements sont le relevé du code déprécié.
4. Reprendre la partie 1 de `docs/dependances-miraapi.md`, appui par appui.
5. Écrire le plan avant de toucher au projet.
