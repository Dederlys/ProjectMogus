# Dépendances à MiraAPI

À relire **avant chaque mise à jour de MiraAPI** : ce que le mod suppose de MiraAPI au-delà de son API publique, et où regarder si quelque chose casse.

Version de référence : **MiraAPI 0.6.1** (tout ce qui suit a été vérifié dans sa DLL le 9 décembre 2026).

Passage à la 0.6.2 : préparé, pas fait. Le plan est dans `docs/migration-miraapi-0.6.2.md` (ce qui casse, où, et les essais). **Ne pas poser la DLL 0.6.2 à côté de la 0.1.12 ou d'une version plus ancienne** : les évènements des classes qui portent aussi des patchs Harmony ne seraient plus appelés, sans message. L'étape 1 du plan (évènements sortis des classes à patchs) est faite depuis le 20 décembre 2026, après la 0.1.12.

Règle du projet, posée par l'utilisateur le 9 décembre 2026 : quand MiraAPI offre une voie publique pour faire la fonctionnalité, on la prend. Quand il n'y en a pas, la dépendance est permise à condition d'être **écrite ici**. Tout nouvel appui sur l'intérieur de MiraAPI s'ajoute à la partie 1.

## 1. Appuis sur l'intérieur de MiraAPI

Rien ne les signale à la compilation : une mise à jour peut les casser sans bruit. Chacun a un repli et écrit une ligne d'erreur dans le journal BepInEx. **À vérifier un par un à chaque mise à jour.**

| N° | Où dans le mod | Ce qui est supposé de MiraAPI | Pourquoi, et pourquoi pas autrement | Si ça casse |
|---|---|---|---|---|
| 1 | `Features/ModifierMenu/ModifierTabPatches.cs` | La classe **non publique** `MiraAPI.Patches.Options.GameOptionsMenuPatch` a une fonction statique `ModifiersUpdate(ref float)`, appelée à chaque image pour placer l'onglet Modificateurs. Cherchée par son nom. | Onglet Modificateurs présenté comme l'onglet Rôles (demande du 8 décembre 2026). MiraAPI n'offre aucun point d'entrée pour remplacer le contenu de cet onglet. | Journal : « Onglet Modificateurs : … introuvable ». L'onglet d'origine de MiraAPI reste en place. |
| 2 | `Features/ModifierMenu/TabButtonsRow.cs` | `MenuState` a une méthode **privée** `UpdateUi`, appelée à l'ouverture du menu et au changement de mod. Les boutons de gauche sont des enfants du parent de `RoleSettingsButton`, nommés `ModifiersButton`, `SmallRolesButton`, `SmallModifiersButton`. Les petits boutons se placent en x −3,65 et −2,27. | « Rôles » et « Modificateurs » côte à côte, sinon le quatrième grand bouton déborde du cadre (9 décembre 2026). MiraAPI ne montre ses petits boutons qu'à un mod qui a une catégorie de réglages personnalisée. | Journal : une ligne d'erreur, une seule fois. La colonne reste comme MiraAPI l'a faite (le bouton déborde de nouveau). |
| 3 | `Features/PlayerSettings/PlayerSettingsTab.cs` (`DescriptionField`) | Les réglages du joueur (`LocalSettingBase<T>`) gardent leur explication dans le champ **privé** `<Description>k__BackingField`. | Traduire l'explication affichée au survol : MiraAPI traduit le nom du réglage, pas son explication, et la propriété n'a pas d'écriture. | Journal : « Réglages du joueur : explications au survol non traduites ». Le survol affiche la clé de texte. |
| 4 | `Features/Profiles/ActiveProfile.cs` (`HasUnsavedChanges`) | Chaque option a une propriété publique nommée `Value` (sur `ModdedOption<T>`), lue par son nom parce que `IModdedOption` ne donne pas la valeur. | Savoir si les réglages du lobby diffèrent du profil chargé. | Journal (depuis le 26 décembre 2026) : « Profils : propriété « Value » introuvable sur … », une fois. Le profil paraît toujours « modifié ». |
| 5 | `Features/Keybinds/KeyLabelPatch.cs` (`Add`) | Sur les boutons du jeu de base (Tuer, Utiliser, Signaler, Évent, Saboter, Capacité), MiraAPI ajoute un enfant nommé `KeybindIcon` (`Helpers.CreateKeybindIcon`) qui porte le texte de la touche, et lui associe les actions n° 8, 6, 7, 50, 4 et 49. Retrouvé par son nom. | Pastilles de touches selon la disposition du clavier. Pour ses propres boutons, MiraAPI donne la pastille (`CustomActionButton.KeybindIcon`) ; pour ceux du jeu de base, rien de public. | Journal : « Pastilles de touches : aucune pastille « KeybindIcon » de MiraAPI trouvée… », une fois ; nouvelle recherche chaque seconde. Les touches du jeu de base restent en disposition américaine. |
| 6 | `Features/Profiles/ProfileTabUi.cs` (`EnsureSaveActiveButton`) | Dans l'onglet des profils (`GamePresetsTab`), MiraAPI crée un bouton nommé `SaveButton`. Retrouvé par son nom et copié. | Bouton « Enregistrer dans le profil actif », du même style que celui de MiraAPI. | Journal : « Profils : bouton « SaveButton » de MiraAPI introuvable… », une fois, et seulement quand l'onglet est ouvert sur la page du mod (à la construction du menu, l'onglet s'allume d'abord sur la page du jeu avant que MiraAPI ait créé son bouton : ce n'est pas un défaut). Pas de bouton d'enregistrement dans le profil actif. |

Les n° 5 et 6 existaient avant la liste ; ils y ont été ajoutés à la revue du 26 décembre 2026, avec leur ligne de journal.

Demandes d'évolution qui supprimeraient ces six cas, à faire à MiraAPI (dépôt All-Of-Us-Mods/MiraAPI) : un point d'entrée pour le contenu de l'onglet Modificateurs ; deux boutons par rangée quand il y en a quatre ; l'explication d'un réglage local traduite comme son nom ; la valeur d'une option lisible depuis `IModdedOption` ; la pastille de touche des boutons du jeu de base ; un point d'entrée pour ajouter un bouton à l'onglet des profils. Rédigées ou non, **aucune n'a été envoyée**.

## 2. API publique liée au fonctionnement de MiraAPI

Classes et membres publics : un changement de nom ou de signature **casse la compilation**, on le voit tout de suite. Un changement de comportement, lui, ne se voit pas : c'est la colonne « Comportement supposé » qu'il faut relire.

| Où dans le mod | Membre public utilisé | Comportement supposé |
|---|---|---|
| `Features/Roles/Distribution/RoleDistributionPatches.cs` | Interrupteur `SelectRolesPatch.ApiHandlesRoleSelect` | Éteint, MiraAPI ne tire pas les rôles. MiraAPI le lit dans son préfixe de `RoleManager.SelectRoles`, de **priorité normale** : le préfixe du mod passe avant (priorité haute) et rallume l'interrupteur quand il laisse le tirage à MiraAPI (cache-cache, autre mode de jeu, échec). |
| `Features/Surprise/SurpriseMode.cs` | `BeforeGameEndEvent` (annulable), `RoundStartEvent`, `CustomGameOver.Trigger` | Réglage « Surprise » : sans équipier, le jeu redemande la fin de partie **à chaque image** chez l'hôte (`GameManager.RpcEndGame`) ; MiraAPI envoie l'évènement à chaque fois et ne fait rien quand il est annulé. Tout est annulé sauf la fin du mode et le bouton « Fin » de test. Si l'évènement n'était plus envoyé ou plus annulable, la partie s'arrêterait dès le départ (victoire des imposteurs). Ligne de journal : « Surprise : fin de partie du jeu retenue ». |
| `Features/Roles/OneModifier.cs` | Interrupteur `ModifierManager.MiraAssignsModifiers` ; `ModifierManager.AssignModifiers` en secours | Éteint, MiraAPI ne tire pas les modificateurs dans son postfix de `RoleManager.SelectRoles`. Le mod tire dans son propre postfix, avant celui de MiraAPI. |
| `Features/Roles/Deputy/DeputyState.cs` (`BeforeKillClick`) | Aucun : patch du jeu (`KillButton.DoClick`) | Le meurtre du bouton est fait par MiraAPI dans son préfixe de `KillButton.DoClick`, de **priorité normale**, sur `currentTarget`. Le mod passe avant et retire la cible pour annuler le clic. |
| `Features/Roles/Undertaker/UndertakerState.cs` | `BeforeMurderEvent` (annulable) | Envoyé **chez tous les joueurs** avant chaque meurtre ; c'est l'annulation chez **l'hôte** qui empêche le meurtre. Une annulation chez le tueur seul ne suffit pas. |
| `Features/Roles/BountyHunter/BountyTracker.cs`, `Features/Roles/Medic/MedicShield.cs` | `BeforeMurderEvent`, `AfterMurderEvent` | `AfterMurderEvent` arrive à la fin de l'animation de meurtre, pas au moment du meurtre. |
| `Features/GameSummary/DeathLog.cs`, `Features/Roles/Morphling/MorphlingState.cs` | Préfixe sur `CustomMurderRpc.CustomMurder`, surcharge à **8 paramètres** (tueur, victime, résultat, cinq booléens) | Le bouton Tuer et les meurtres du mod passent par là chez tous les joueurs, avec leur résultat, et **jamais** par `PlayerControl.MurderPlayer`. Pas d'événement public équivalent : `BeforeMurderEvent` ne dit pas si l'hôte confirme. **Limite** (relevée le 26 décembre 2026 dans la DLL 0.6.1, pas essayée en jeu) : il existe une autre surcharge, à 11 paramètres, que MiraAPI prend pour un meurtre indirect ou qui ignore la défense ; un tel meurtre échapperait aux deux patchs. Aucun meurtre du mod ne le demande aujourd'hui : à patcher aussi si un rôle s'en sert un jour. |
| `Features/Roles/Deputy/DeputyState.cs` (`Events.OnModButtonClick`) | `MiraButtonClickEvent` (annulable) | Envoyé pour le clic comme pour la touche, **avant** que le bouton compte l'utilisation et lance son délai. |
| `Features/Maps/MapRotationOptions.cs` | Attribut `[ModdedOptionChanged]` | La méthode nommée est appelée quand la valeur **change** (boutons, profil, réglage reçu de l'hôte), avant que la ligne affichée soit mise à jour. Si la méthode n'est pas trouvée, MiraAPI écrit « Method … does not exist » au chargement. |
| `Features/Profiles/ProfilePatches.cs`, `Features/Maps/MapPresetPatches.cs` | Patchs sur `OptionPreset.LoadPreset`, `OptionPreset.ResetOption`, `SavePresetPopup.CreatePopup` | Tout chargement de profil passe par `LoadPreset` ; `ResetOption` remet un groupe à zéro. Pas d'événement public de profil. |
| `Features/Profiles/ModSettingsFirst.cs`, `ProfileTabUi.cs`, `Features/ModifierMenu/ModifierTab.cs` | `MenuState` (publique, mais rangée avec les patchs de MiraAPI) : `Instance`, `CurrentMod`, `CurrentModIdx`, `ModCount`, `CurrentMenu`, `CurrentContainer`, `NextMod()` | Le mod n° 0 est le jeu de base ; `NextMod()` met l'affichage à jour. |
| `Features/Maps/WeightSliderPatches.cs` | `MiraNumberOptionComponent` ; patch du jeu (`OptionBehaviour.SetClickMask`) | MiraAPI appelle `SetClickMask` juste après avoir créé chaque ligne d'option. **Ne pas patcher `ModdedNumberOption.CreateOption`** (plantage du 7 décembre 2026). |
| `Ui/Visuals/Visuals.cs` (sons ; avant le 22 décembre 2026 : `Features/Roles/Trapper/TrapperState.cs`) | `LoadableAudioResourceAsset` | Fichiers WAV en PCM entier seulement, en-tête de 44 octets. |
| `Editions/IA/Visuals.IA.cs` | `LoadableResourceAsset(nom, assembly, points par unité)` | Image lue dans les ressources de la DLL du mod, pivot au centre, gardée en mémoire après le premier chargement. |
| `Ui/Visuals/FittedImage.cs`, `Editions/Artistes/GameImages.cs` | Classe de base `LoadableAsset<Sprite>` : `LoadAsset()` à écrire, `LoadedAsset` (protégé) | MiraAPI appelle `LoadAsset()` chaque fois qu'il lui faut l'image (bouton, icône d'un rôle dans les menus) et ne garde rien lui-même : c'est la classe dérivée qui garde l'image. Les images lues dans le jeu sont redemandées à chaque appel, parce que le jeu peut ne pas les avoir encore chargées. |
| `Features/Roles/RoleTab.cs` | `ICustomRole.SetTabText()` (rend un `StringBuilder`) | MiraAPI le demande **à chaque image** (`CustomRoleManager.UpdateRoleTab`) et ne fait que le lire (`ToString()`, puis `TaskPanelBehaviour.SetTaskText`). Depuis le 26 décembre 2026, le mod rend donc **le même objet** d'une image à l'autre tant que le rôle n'a pas changé. Si MiraAPI se mettait à écrire dedans, le texte du panneau grossirait à chaque image : rendre alors une copie. |
| `Features/Roles/Chameleon/ChameleonState.cs` | `PlayerControl.HasModifier<T>()` | Chaque appel crée deux objets (une fermeture et un prédicat) et parcourt la liste des modificateurs du joueur : à ne pas appeler pour chaque joueur à chaque image. Le Caméléon relève ses porteurs quatre fois par seconde. |
| `Features/Roles/TargetOutline.cs` et les boutons de rôle à cible | `CustomActionButton<T>.SetOutline(bool)` à redéfinir | MiraAPI l'appelle à chaque passage (`FixedUpdateHandler`, par `CanUse`) tant qu'une cible est visée : la couleur du contour est préparée une fois par bouton. |
| `Features/Roles/TargetOutline.cs` (`EnabledOrRelease`) et les huit boutons de rôle à cible | `CustomActionButton.Enabled(RoleBehaviour)` à redéfinir, `CustomActionButton<T>.ResetTarget()`, `Target` | MiraAPI demande `Enabled` **à chaque passage, pour tous les boutons, avec le rôle du joueur local** (`PlayerControlFixedUpdatePostfix`), et ne met plus à jour celui qui répond non : il ne retire donc jamais le contour d'un bouton qui s'arrête (mort devenue fantôme, rôle changé). Le mod le retire depuis `Enabled` (`ResetTarget` : contour effacé, cible oubliée). Si MiraAPI cessait de demander `Enabled` aux boutons éteints, le contour resterait de nouveau après la mort ; s'il effaçait lui-même la cible, ce code ne ferait plus rien. |
| `Features/Roles/Ninja/NinjaButton.cs` | `CustomActionButton.OverrideSprite(Sprite)` | Change l'image du bouton déjà créé (Marquer, Assassiner dans la version artistes) ; l'image reste jusqu'au prochain appel. |
| `ProjetMogusPlugin.cs` (`RegisterCredits`), `Localization/Texts.cs` | `MiraLocaleManager.Locale`, `MiraLocaleManager.CurrentLanguage`, `MiraLanguage` | Dictionnaire des textes par langue, rempli au chargement du mod ; sert à écrire sur la page d'accueil la version des images dans la langue du jeu. |
| `Features/Roles/RoleLinePatches.cs` | Aucun membre de MiraAPI hors `CustomRoleManager.GetCustomRoleBehaviour` : patchs du jeu (`RolesSettingsMenu.Update`, `LobbyViewSettingsPane.Update`, en dernier) | MiraAPI colore chaque ligne de l'écran des rôles à sa création (fond `OptionsMenuColor`, nom et roue dentée d'une couleur qu'il calcule), puis n'y revient pas ; son préfixe arrête `RolesSettingsMenu.Update`, mais le postfix du mod passe quand même à chaque image. Dans le résumé des réglages, la ligne d'un rôle porte son nom (`RoleName`) et `RoleColor` sur `labelBackground`. Si l'un de ces points change, les lignes gardent les couleurs de MiraAPI : rien d'autre. `OptionsMenuColor` n'est pas utilisée exprès : elle assombrirait aussi le nom du rôle dans l'annonce d'un réglage changé et l'en-tête de sa page. |

Hors MiraAPI, même genre de pari : **Reactor** envoie les positions des messages réseau (`Vector2` d'un `MethodRpc`) en deux nombres de 16 bits sur l'intervalle −50 à 50, arrondis vers le bas. Le tas de feuilles du Ninja (version artistes) s'en sert pour que tous tirent le même tas de la position reçue (`Features/Roles/Ninja/LeafHeapRules.cs`, `Seed`). Si Reactor change ce codage, deux joueurs peuvent voir deux dispositions différentes du même tas : rien de plus (même endroit, même couleur, même durée).

## 3. Patchs du jeu placés par rapport à ceux de MiraAPI

Le mod et MiraAPI patchent les mêmes méthodes du jeu ; l'ordre compte. Si MiraAPI change la priorité ou le contenu d'un de ses patchs, relire ces endroits.

| Méthode du jeu | Patch du mod | Ordre supposé |
|---|---|---|
| `RoleManager.SelectRoles` | `HostRolePatches` (en premier), `RoleDistributionPatches` (priorité haute), `OneModifier` (postfix, au-dessus de la normale), `RoleJournal` (en dernier) | MiraAPI : préfixe et postfix de priorité normale. |
| `ImpostorRole.IsValidTarget` | `SurpriseMode.AfterIsValidTarget` (postfix) | MiraAPI : préfixe pour ses modes de jeu, qui laisse faire le jeu en partie classique. Le postfix du mod réécrit la réponse quand « Surprise » joue : tout autre joueur vivant est une cible. |
| `PlayerNameColor.Get(RoleBehaviour)` | `SurpriseMode.BeforeNameColor` (préfixe, en premier) | MiraAPI : préfixe de priorité normale (`NameTagPatch`), qui laisse le jeu colorer en rouge un imposteur vu par un imposteur. Quand « Surprise » joue, le préfixe du mod répond avant et renvoie faux : ni celui de MiraAPI ni le jeu ne passent. Si MiraAPI colorait les pseudos ailleurs, les autres imposteurs redeviendraient rouges. |
| `IntroCutscene.BeginImpostor` | `SurpriseMode.BeforeBeginImpostor` (préfixe, priorité haute) | MiraAPI : préfixe et postfix qui ne touchent que les rôles de mod (`SetupIntroTeam`). Le mod remplace la liste de l'équipe par le joueur seul ; suppose que c'est bien cette liste que le jeu affiche. Ligne de journal : « Surprise : introduction ». |
| `KillButton.DoClick` | `DeputyState.BeforeKillClick` (en premier) | MiraAPI : préfixe de priorité normale, qui tue. |
| `AmongUsClient.OnGameEnd` | Incendiaire, Bouffon, Amoureux, Vautour, fantômes neutres, « Surprise » (en dernier) ; résumé de partie (en premier) | MiraAPI dresse la liste des gagnants avant les postfixes « en dernier ». |
| `Vent.CanUse` | Filou, Croque-mort (en dernier) | Le postfix de MiraAPI réécrit `canUse` et `couldUse` en entier. |
| `GamePresetsTab.OnEnable` | `ProfilePatches` (en dernier) | Le patch de MiraAPI crée d'abord les boutons de l'onglet. |
| `HudManager.Start` | `Fixes/ButtonCommsIconPatch` (en dernier) | Le postfix de MiraAPI (priorité normale) crée d'abord tous les boutons (`CustomActionButton.CreateButton`), en copiant le bouton de rôle du jeu. Si l'ordre change : ligne d'erreur « Boutons du mod : … pas encore créé(s) ». |

## Comment refaire l'inventaire

L'inventaire du 9 décembre 2026 a été tiré de la DLL compilée du mod, avec `Mono.Cecil` (fourni par BepInEx, dossier `BepInEx\core` du profil) :

1. patchs Harmony dont la cible est une classe de MiraAPI ;
2. références vers l'espace de noms `MiraAPI.Patches` ;
3. recherches par nom (`GetType`, `GetMethod`, `GetField`, `GetProperty`, `AccessTools`) ;
4. objets retrouvés par leur nom (`transform.Find`).

Résultat attendu aujourd'hui : en 1, seulement `CustomMurderRpc.CustomMurder`, `OptionPreset.LoadPreset`, `OptionPreset.ResetOption` et `SavePresetPopup.CreatePopup` ; en 2, `MenuState` et `SelectRolesPatch.ApiHandlesRoleSelect` ; en 3 et 4, les six cas de la partie 1 (les autres `transform.Find` du mod cherchent des objets du jeu ou du mod lui-même). Tout autre résultat est un appui nouveau, à supprimer ou à écrire ici.

## Retiré le 9 décembre 2026

Remplacés par une voie publique, pour mémoire (ne pas les remettre) :

- patch de `ModdedNumberOption.OnValueChanged` (non publique) → attribut `[ModdedOptionChanged]` ;
- préfixes de `KillButtonPatches.DoClickPrefix` (un patch de MiraAPI), Adjoint et Croque-mort → patch du jeu `KillButton.DoClick` pour l'Adjoint, `BeforeMurderEvent` pour le Croque-mort ;
- préfixe de `CustomActionButton.ClickHandler` → `MiraButtonClickEvent` ;
- préfixe de `SelectRolesPatch.SelectRoles` (un patch de MiraAPI) → interrupteur `ApiHandlesRoleSelect` et patch du jeu ;
- préfixe et postfix de `ModifierManager.AssignModifiers` → interrupteur `MiraAssignsModifiers` et patch du jeu ;
- tri de l'onglet Rôles (abandonné : il aurait fallu réordonner une table interne).
