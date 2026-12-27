# Règles des rôles du premier lot dans Better Other Roles

Relevé le 3 décembre 2026 dans le code de **EnoPM/BetterOtherRoles, branche `main`** (chemins relatifs à `BetterOtherRoles/`). Sert de référence pour réécrire les rôles ; on ne copie pas le code (GPL-3.0).

Réglages types du mod d'origine (`Options/CustomOptionHelpers.cs` 14-28) : chance d'apparition 0 à 100 % par pas de 10, défaut 0 ; délai 10 à 60 s par pas de 2,5, défaut 30 s ; quantité 1 à 15, défaut 1.

## Shérif — équipier

Réglages (`Options/CustomOptionBuilder.cs` 286-299, 370) : chance ; « Sheriff Cooldown » (30 s) ; « Sheriff Can Kill Neutrals » (non par défaut) ; « Sheriff Has A Deputy » et ses sous-réglages ; « Spy Can Die To Sheriff » (non).

Règles (`Buttons.cs` 385-421) :
- Tir valable si la cible est un imposteur, l'Espion (avec l'option), un neutre (avec l'option), ou Chacal/Acolyte (toujours).
- Neutres (`RoleInfo.cs` 34-80) : Bouffon, Chacal, Acolyte, Pyromane, Vautour, Avocat, Procureur, Voleur, Déchu. Le Poursuivant n'est pas neutre.
- **Mauvais tir : seul le Shérif meurt, la cible survit.**
- Portée : la distance de meurtre du lobby, avec ligne de vue ; un joueur dans un évent ne peut pas être visé (`Patches/PlayerControlPatch.cs` 28-56, 161-165).
- Délai : celui du réglage.
- Pièges : cible protégée (bouclier) → rien ne se passe, ni mort ni délai consommé (`Buttons.cs` 389 ; `Helpers.cs` 395-456).

## Bouffon — neutre

Réglages (`CustomOptionBuilder.cs` 217-219) : chance ; « Jester Can Call Emergency Meeting » (oui) ; « Jester Has Impostor Vision » (non).

Règles :
- Gagne **seulement** s'il est éliminé par vote (`Patches/ExileControllerPatch.cs` 159-162) ; la partie s'arrête aussitôt (`Patches/EndGamePatch.cs` 379, 401-408).
- Pas d'évent, aucune option pour cela (`Helpers.cs` 364-387).
- Option de réunion coupée : le bouton d'urgence est verrouillé avec un message (`Patches/UsablesPatch.cs` 206-210).
- Ses tâches sont fausses (`Helpers.cs` 217-218).
- Écran de fin : le Bouffon seul gagnant, texte « Jester Wins » dans sa couleur (236, 98, 165) (`EndGamePatch.cs` 133-139, 295-297).
- Le texte « il reste N imposteurs » est vidé quand il est éliminé (`ExileControllerPatch.cs` 285-287).

## Maire — équipier

Réglages (`CustomOptionBuilder.cs` 269-277 ; `Options/CustomOptionEnums.cs` 7-10) : chance ; « Mayor Can See Vote Colors » (non) ; « Completed Tasks Needed To See Vote Colors » (0 à 20, défaut 5) ; « Mobile Emergency Button » (oui) ; « Number Of Remote Meetings » (1 à 5, défaut 1) ; « Mayor Can Choose Single Vote » (Off / On avant le vote / On jusqu'à la fin de la réunion, défaut Off).

Règles :
- Son vote pèse 2 (`Patches/MeetingPatch.cs` 47-51) ; deux icônes de vote sont dessinées, donc tout le monde voit le double vote, grises si les votes sont anonymes (`MeetingPatch.cs` 222-225).
- Avec l'option « vote simple », un bouton de réunion bascule double/simple et le synchronise (`MeetingPatch.cs` 363-381, 523).
- Bouton à distance : appelle une réunion sans corps ; délai du bouton d'urgence du jeu ; désactivé pendant un sabotage (`Buttons.cs` 150, 1683-1716).
- Couleurs de vote : avec l'option et assez de tâches faites, il les voit même en votes anonymes (`MeetingPatch.cs` 149-151).
- Pièges : la bascule double/simple n'est jamais remise à zéro entre les réunions ; les réunions à distance comptent dans le compteur du vaisseau ; au bouton physique, le Maire ignore la limite du vaisseau (`UsablesPatch.cs` 231).

## Appât — modificateur

Réglages (`CustomOptionBuilder.cs` 419-423) : chance ; quantité ; « Bait Report Delay Min » et « Max » (0 à 10 s, défaut 0) ; « Warn The Killer With A Flash » (oui).

Règles :
- Délai : entier au hasard entre min et max inclus, min ramené à max s'il le dépasse (`PlayerControlPatch.cs` 1357-1361 ; `Modifiers/Bait.cs` 18-26).
- Le tueur voit un éclair orange (204, 102, 0) si l'option est active.
- À la fin du délai, c'est le tueur qui signale le corps (`PlayerControlPatch.cs` 989-1010).
- Pas de surbrillance d'évent trouvée (recherche presque complète).
- Pièges : la liste d'attente est vidée au début de toute réunion ; pas réservé à l'équipage, un imposteur peut l'avoir (`Patches/RoleAssignmentPatch.cs` 559-584) ; tout tueur le déclenche, Shérif compris.
- Corps mangé ou nettoyé pendant le délai (relu le 27 décembre 2026) : le signalement part quand même. `RPCProcedure.cleanBody` (`RPC.cs` 479, repas du Vautour et nettoyage du Nettoyeur) détruit le corps sans toucher à `Bait.active`, et `baitUpdate` (`PlayerControlPatch.cs` 989-1010) envoie le signalement à la fin du délai sans vérifier que le corps existe. **Écart voulu chez nous** (demande de l'utilisateur du 27 décembre) : un corps mangé par le Vautour n'est plus signalé (`BaitRule.Decide`, `VultureState.HasEaten`).

## Ninja — imposteur

Réglages (`CustomOptionBuilder.cs` 165-173) : chance ; « Ninja Mark Cooldown » (30 s) ; « Ninja First Mark Cooldown » (30 s) ; « Ninja Knows Location Of Target » (oui) ; « Trace Duration » (1 à 20 s, défaut 5) ; « Time Till Trace Color Has Faded » (0 à 20 s, défaut 2) ; « Time The Ninja Is Invisible » (0 à 20 s, défaut 3).

Règles :
- Marquer : portée = distance de meurtre ; cible hors évent, pas un imposteur (`PlayerControlPatch.cs` 966-976).
- Après le marquage, 5 s fixes avant de pouvoir assassiner (`Buttons.cs` 1655-1657).
- Assassiner (`Buttons.cs` 1602-1653), dans l'ordre : trace à la position du Ninja, invisibilité, meurtre (la téléportation est simplement le saut du meurtre du jeu), seconde trace à la position de la victime. Ensuite le bouton repart à son délai complet et le délai de meurtre à celui du lobby.
- Une cible dans un évent peut être assassinée. Cible morte ou protégée : rien ne se passe, la marque est perdue.
- Trace : blanche si la couleur du Ninja est « claire », sinon noire, vire au vert pendant le temps réglé ; la dernière seconde s'efface (`Objects/NinjaTrace.cs` 23-58). Elle ne montre jamais la vraie couleur.
- Invisibilité : les imposteurs et les fantômes le voient à 10 % d'opacité ; son nom est caché (`RPC.cs` 793-817 ; `Helpers.cs` 287).
- Flèche : noire, vers le joueur marqué ou son corps, pour le Ninja seul, derrière l'option (`PlayerControlPatch.cs` 480-505).
- La marque s'efface à toute tentative d'assassinat et à la fin d'une réunion (`Buttons.cs` 1673-1676).
- Piège : un meurtre normal du Ninja remet aussi le bouton de marquage à son délai complet mais garde la marque (`PlayerControlPatch.cs` 1352-1354).
- Non confirmé : l'invisibilité est-elle annulée quand une réunion commence ?

# Deuxième lot (relevé le 4 décembre 2026 par un agent, non relu)

Même source (EnoPM/BetterOtherRoles, `main`). Les numéros de ligne de ce lot sont approximatifs (lecture par extraits, sans numérotation exacte) ; à revérifier avant de s'y fier. Le Chasseur de primes et le Médecin ont été relus de façon moins complète que l'Ingénieur.

## Ingénieur — équipier

Réglages (`Options/CustomOptionBuilder.cs` 273-278) : chance (bornes non lues ici, voir les réglages types plus haut) ; « Number Of Sabotage Fixes » (1 à 3, pas 1, défaut 1) ; « Impostors See Vents Highlighted » (oui) ; « Jackal and Sidekick See Vents Highlighted » (oui).

Règles :
- Nombre de réparations : fixé au début de la partie par le réglage (`Roles/Engineer.cs` 12, 23-29) ; il n'y a pas de remise à zéro à la réunion (`RPC.cs` ~431 ne fait que décrémenter ; aucun reset en réunion trouvé).
- Délai du bouton : aucun (`Buttons.cs`, `setCustomButtonCooldowns`, délai 0).
- Bouton visible seulement pour l'Ingénieur lui-même, vivant, avec au moins une réparation restante (`Buttons.cs`, `createButtonsPostfix`).
- Utilisable si au moins un sabotage réparable est actif (lumières, oxygène, réacteur, sismique, communications, StopCharles ; oxygène de Submerged si présent), s'il reste une réparation et si le joueur peut bouger.
- Au clic : le délai est remis, un son « engineerRepair » est joué, l'usage est annoncé aux autres par RPC, puis chaque sabotage réparable en cours est réparé par la mise à jour système correspondante. **Un seul usage répare tous les sabotages actifs en même temps** (d'après la description du clic ; à confirmer à l'écran).
- Lumières : les interrupteurs réels sont alignés sur les interrupteurs attendus (`RPC.cs` ~422). Oxygène Submerged : réparation par la compatibilité Submerged (`RPC.cs` ~427).
- Fantômes : un message « Engineer Fix » apparaît pour ceux qui voient les infos de fantôme (`RPC.cs` ~431).
- Évents : l'Ingénieur peut toujours utiliser les évents, sans réglage pour cela (`Helpers.cs` ~400).
- Surbrillance des évents : quand l'Ingénieur est dans un évent, les évents sont entourés de sa couleur (0, 40, 245) pour les imposteurs (si l'option) et pour Chacal/Acolyte (si l'option) ; sinon le contour est coupé, sauf évent rouge (`Patches/PlayerControlPatch.cs` ~432-455).
- Non confirmé : bornes et défaut de la chance ; comportement exact en réunion ; message à l'écran quand plus de réparation ; effet sur un sabotage de portes.

## Chasseur de primes — imposteur

Réglages (`CustomOptionBuilder.cs` 135-146) : chance (bornes non lues) ; « Duration After Which Bounty Changes » (10 à 180 s, pas 10, défaut 60) ; « Cooldown After Killing Bounty » (0 à 30 s, pas 2,5, défaut 2,5) ; « Additional Cooldown After Killing Others » (0 à 60 s, pas 2,5, défaut 15, affiché « + ») ; « Show Arrow Pointing Towards The Bounty » (oui) ; « Arrow Update Interval » (2,5 à 60 s, pas 2,5, défaut 15, dépend de l'option de flèche).
Les valeurs en dur de `Roles/BountyHunter.cs` 13-17 (30, 0, 15, 10) sont écrasées par ces réglages au chargement (42-46) ; ne pas les prendre pour des défauts.

Règles :
- Pas de bouton : la prime est choisie automatiquement, côté Chasseur seulement (`PlayerControlPatch.cs`, `bountyHunterUpdate` ~801-875).
- Une nouvelle prime est tirée quand : il n'y en a pas, ou le minuteur de prime est écoulé, ou la prime actuelle est le joueur protégé par le bouclier du premier meurtre.
- Exclus du tirage : morts ou déconnectés, imposteurs, Espion, joueur sous bouclier (Médecin), Chacal/Acolyte de l'équipe rouge, le partenaire du Chasseur, un Mini pas encore adulte, la prime en cours, et le joueur tué en premier. Tirage au hasard parmi le reste.
- Tuer la prime : le délai de meurtre passe à « Cooldown After Killing Bounty » et le minuteur de prime est mis à 0 pour tirer aussitôt une nouvelle cible (`PlayerControlPatch.cs` ~1320-1330).
- Tuer quelqu'un d'autre : délai normal plus « Additional Cooldown After Killing Others » (idem). Le réglage de délai de meurtre du jeu ajoute aussi ce supplément à la valeur et à son plafond (`PlayerControlSetCoolDownPatch.Prefix` ~1390-1405).
- Flèche rouge vers la prime, mise à jour selon l'intervalle (~864-872).
- Interface : l'icône de la prime est affichée, les autres cachées ; le texte de décompte montre le temps restant avant changement de prime, caché en réunion (~835-862). La cible est aussi transmise aux fantômes (infos de fantôme, type « BountyTarget », `RPC.cs`).
- Fin de réunion : le minuteur de prime est remis à 0, donc **une nouvelle prime est tirée après chaque réunion** (`Patches/ExileControllerPatch.cs` ~224-226).
- Mort du Chasseur : flèche, texte et icônes supprimés, prime effacée.
- Voleur : s'il vole ce rôle, il devient le Chasseur de primes (`RPC.cs`).
- Pièges : si plus personne n'est éligible, le code d'origine tire dans une liste vide et plante (aucun retour anticipé) ; à gérer dans notre version. La flèche créée dans `clearAndReload` est détruite aussitôt (probable oubli, sans effet visible).
- Non confirmé : bornes de la chance ; texte exact affiché à l'écran ; ce qui se passe si le Chasseur est le seul imposteur et qu'aucune cible n'existe ; effet exact de la remise à 0 du minuteur sur un délai en cours.

## Médecin — équipier

Réglages (`CustomOptionBuilder.cs` 321-330 ; `Options/CustomOptionEnums.cs` ~17-25) : chance (bornes non lues) ; « Show Shielded Player » (Everyone / Shielded + Medic / Medic, défaut Everyone) ; « Medic Sees Murder Attempt On Shielded Player » (non) ; « Shielded Player Sees Murder Attempt » (non) ; « Shield Will Be Activated » (Instantly / Instantly, Visible After Meeting / After Meeting, défaut Instantly).

Règles :
- Bouton de bouclier : aucun délai, **un seul usage par partie**, visible seulement pour le Médecin vivant ; utilisable avec une cible à portée et si le joueur peut bouger (`Buttons.cs`, `createButtonsPostfix`). La cible est entourée de la couleur du bouclier (0, 221, 255) tant que le bouclier n'est pas utilisé (`PlayerControlPatch.cs` ~152-157).
- Au clic : « Instantly » et « Instantly, Visible After Meeting » posent le bouclier tout de suite ; « After Meeting » le met en attente et il s'active au début de la réunion suivante (`ExileControllerPatch.cs` ~22-29 : l'hôte envoie le bouclier et passe `meetingAfterShielding` à vrai). Dans les deux cas l'usage est consommé dès le clic (`RPC.cs`).
- Visibilité du contour (`PlayerControlPatch.cs` ~70-100) : Everyone = tous ; Shielded + Medic = le protégé et le Médecin ; Medic = le Médecin seul. Les fantômes avec infos de fantôme le voient toujours. Caché pendant un Camouflage. Avec « Visible After Meeting », caché sauf Médecin et fantômes jusqu'à la réunion suivante.
- Tentative de meurtre sur le protégé (`Helpers.cs`, `checkMuderAttempt` ~433-489), dans l'ordre : meurtre vide si la partie est finie ou si tueur/cible invalides ; mode cache-cache : le meurtre passe ; bouclier du premier meurtre : meurtre annulé sans signal ; **bouclier d'une Poursuivante (balle à blanc) : le meurtre est consommé ; puis bouclier du Médecin : meurtre annulé**, un signal est envoyé sur le tueur (son « fail ») ; ensuite Mini non adulte, bouclier du Maître du temps, vol raté du Voleur.
- Effet du signal (`RPC.cs` ~496) : un éclair « Failed Murder Attempt on Shielded Player » pour le protégé (si l'option, et seulement si la réunion suivant la pose a eu lieu ou si « After Meeting » n'est pas utilisé... voir Non confirmé), pour le Médecin (si l'option) et pour les fantômes.
- Le bouclier ne se retire pas quand le Médecin meurt dans ce que j'ai lu (non trouvé).
- Rapport de corps par le Médecin : un message indique depuis combien de secondes le meurtre a eu lieu (`PlayerControlPatch.cs` ~1200-1240).
- Non confirmé : exacte condition d'affichage de l'éclair au protégé (formulation de la lecture ambiguë) ; retrait du bouclier à la mort ou à l'exil du Médecin ; durée d'affichage de l'éclair ; effet sur le délai de meurtre du tueur après une tentative bloquée ; bornes de la chance ; correspondance exacte entre les 3 valeurs de « Shield Will Be Activated » et les indices 0/1/2 (la lecture du code indique : 1 = visible après la réunion, 2 = posé après la réunion).

# Troisième lot (relevé le 4 décembre 2026 par un agent, non relu)

Même source (EnoPM/BetterOtherRoles, `main`). Numéros de ligne approximatifs (lecture par extraits). Réglages types : `Options/CustomOptionHelpers.cs` 14-38 — chance 0 à 100 % par pas de 10 (défaut 0) ; « CooldownOption » min 10 (ou min donné), max 60, pas 2,5, défaut 30 (ou défaut donné) ; « ApplyDurationOption » 0 à 10 s, pas 1, défaut 1.

## Pyromane (Arsonist) — neutre

Réglages (`Options/CustomOptionBuilder.cs` 221-224) : chance ; « Arsonist Cooldown » (2,5 à 60 s, pas 2,5, défaut 12,5) ; « Arsonist First Cooldown » (idem, défaut 12,5) ; « Douse Duration » (0 à 10 s, pas 1, défaut 1). Les valeurs en dur de `Roles/Arsonist.cs` 14-15 (30 s, 3 s) sont écrasées au chargement (61-62) ; ne pas les prendre pour des défauts.

Règles :
- Bouton unique, vivant et Pyromane seulement (`Buttons.cs` 1332-1391). Au début de la partie le minuteur prend « First Cooldown » (98).
- Cible : le joueur le plus proche à portée (cible normale du jeu), contour dans la couleur du Pyromane (238, 112, 46) ; les joueurs déjà arrosés ne sont pas ciblables (`Patches/PlayerControlPatch.cs` 697-714). Pendant un arrosage en cours, seule la cible en cours reste ciblable.
- Arrosage = effet à durée : on clique, la durée « Douse Duration » s'écoule ; si le joueur ciblé n'est plus la cible courante pendant ce temps (il s'éloigne ou un autre devient plus proche), l'arrosage est annulé et le minuteur remis à 0 (1352-1356). Utilisable seulement si le Pyromane peut bouger et a une cible (1358).
- À la fin de la durée, la cible rejoint la liste des arrosés ; le minuteur repart au délai normal (« Arsonist Cooldown »), **sauf si tous les vivants sont arrosés**, où il passe à 0 (1371-1375). Une annulation par le jeu (fin d'effet interrompue) remet aussi le délai plein (1360-1364).
- Un arrosage réussi est transmis aux fantômes (infos de fantôme « ArsonistDouse », `RPC.cs` 1123-1124).
- Allumage : quand tous les joueurs vivants et connectés autres que le Pyromane sont arrosés (`Roles/Arsonist.cs` 40-47 : morts et déconnectés comptent comme arrosés), l'icône du bouton devient « Ignite » et le clic déclenche la victoire (`Buttons.cs` 1336-1340, 1349-1350). Il n'y a aucun délai ni durée pour l'allumage.
- Les arrosés ne savent pas qu'ils le sont et rien ne change pour eux ; l'effet n'est visible que du Pyromane : des icônes de joueurs en bas à gauche, grisées (semi-transparentes) tant que non arrosés, pleines une fois arrosés ; elles sont retirées pour les morts après chaque réunion (`Patches/ExileControllerPatch.cs` 202-216 ; `Buttons.cs` 1376-1380).
- Les arrosés restent arrosés pendant toute la partie (la liste n'est remise à zéro qu'au chargement de la partie ou si le rôle est effacé, `RPC.cs` 725).

Victoire :
- Condition : tous les autres vivants arrosés puis allumage. Le contrôle de fin de partie vient juste après celui du Bouffon et avant ceux du Vautour, du sabotage et des tâches (`Patches/EndGamePatch.cs` 378-383, 410-417).
- À l'allumage, tous les joueurs différents du Pyromane sont « exilés » (tués) avec la cause « Arson » attribuée au Pyromane (`RPC.cs` 900-908) ; la partie se termine avec la raison ArsonistWin.
- Écran de fin : le Pyromane seul gagnant, texte « Arsonist Wins » dans sa couleur ; il est retiré de la liste des vainqueurs sauf victoire propre (`EndGamePatch.cs` 94-146, 299-301). Une victoire du Pyromane fait perdre la Poursuivante (122).
- Il ne gagne pas par parité ni par tâches ; si le jeu se termine autrement avant l'allumage, il perd.

Autres :
- Tâches fausses (`Helpers.cs` 218) ; ne peut pas utiliser les évents (il n'est pas dans la liste `roleCanUseVents`, `Helpers.cs` 364-387) ; exclu de la fonction « isKiller » (`Helpers.cs` 496, usage non relu) ; neutre pour le Shérif (voir section Shérif).
- Pièges : un Pyromane seul avec des joueurs déconnectés/morts peut allumer d'un coup ; aucune protection (bouclier du Médecin) n'est consultée à l'allumage, tout le monde meurt.
- Non confirmé : durée exacte du cache de l'icône « Ignite » au bout de l'allumage ; effet d'une réunion qui se déclenche pendant un arrosage en cours ; si le Pyromane peut cibler un joueur dans un évent ou mort-vivant (la sélection de cible générique n'a pas été relue).

## Devin (Guesser) : Devin maléfique (Evil Guesser, imposteur) et Devin gentil (Nice Guesser, équipier)

Réglages (`CustomOptionBuilder.cs` 205-215) : « Guesser » chance ; « Chance That The Guesser Is An Impostor » (0 à 100 %, pas 10, défaut 0) ; « Guesser Number Of Shots » (1 à 15, pas 1, défaut 2) ; « Guesser Can Shoot Multiple Times Per Meeting » (non) ; « Guesses Ignore The Medic Shield » (oui) ; « Evil Guesser Can Guess The Spy » (oui) ; « Both Guesser Spawn Rate » (0 à 100 %, défaut 0) ; « Guesser Can't Guess Snitch When Tasks Completed » (oui). Le « mode Devin » (`Guesser Mode`, onglet à part, 454-472) donne les mêmes réglages en doublon pour un autre mode de jeu : hors sujet ici.

Règles :
- Tirage du camp (`Patches/RoleAssignmentPatch.cs` 178-185) : un tirage 1 à 100 contre « Chance That The Guesser Is An Impostor » décide s'il y a un Devin maléfique (imposteur) ou gentil (équipier). Avec « Both Guesser Spawn Rate » à 0 (ou chance du rôle à 100 % avec « Both » > 0) un seul Devin apparaît, du camp tiré ; avec « Both » à 100 % l'autre Devin est forcé en plus (si des places existent) ; entre les deux, l'autre Devin entre au tirage avec cette chance (316-332). Détails de la loterie interne (254-299) lus en partie seulement.
- Interface en réunion (`Patches/MeetingPatch.cs` 630-651, 386-511) : pour chaque joueur vivant (hors soi-même et, pour l'Effaceur, hors ceux déjà effacés), un petit bouton cible (icône « TargetIcon ») apparaît à côté de son nom, seulement si le Devin est vivant et a au moins un tir. Le clic ouvre une fenêtre qui masque les joueurs et affiche la liste des rôles, 5 colonnes, noms colorés.
- Il faut cliquer deux fois : un premier clic sélectionne un rôle (rouge), un second clic sur le même rôle valide. Ne marche que si le Devin et la cible sont vivants et si la réunion est à l'état « voté ou pas encore voté » (471). Une croix en haut à droite ferme la fenêtre.
- Rôles absents de la liste (425-441) : tous les modificateurs ; son propre rôle (le Devin maléfique ne peut pas se deviner lui-même, mais peut deviner le Devin gentil et inversement) ; l'Espion si « Evil Guesser Can Guess The Spy » est non (Devin maléfique seulement) ; tout rôle dont la chance d'apparition est 0 (équipiers, imposteurs, neutres) ; la Mafia (Parrain, Mafieux, Concierge) si la chance de la Mafia est 0 ; le Sidekick (Acolyte) si le Chacal ne peut pas en créer ; le Shérif adjoint si Shérif ou adjoint à 0 ; la Poursuivante si l'Avocat est à 0 ; l'Espion s'il n'y a qu'un imposteur ou moins ; le Procureur/l'Avocat selon leur proportion ; **le Déchu (Fallen) toujours** ; le Shérif si sa chance est 0 ; l'Indic (Snitch) si l'option « Can't Guess Snitch… » est active et que ses tâches sont finies.
- Résolution : on compare la proposition au rôle principal de la cible (le premier de la liste de rôles du joueur, modificateurs exclus ; 484-487). **Juste : la cible meurt. Faux : c'est le Devin qui meurt.** Le résultat est envoyé à tous par RPC (498-504 ; `RPC.cs` 928-999).
- Effets d'une mort par devinette (`RPC.cs` 928-999) : le joueur est « exilé » en réunion avec la cause « Guess » et le Devin comme tueur ; son. L'icône de mort (superposition) est posée sur sa case. Le joueur qui meurt voit l'animation de mort ; sa fenêtre de devinette est fermée. Les morts voient un message de discussion « X guessed the role R for Y! ». Le vote de l'hôte est revérifié (fin de vote). Si le Maître de l'échange (Swapper) était lié à la victime, l'échange est annulé. Si la cible était la cible de l'Avocat, il est noté (pas d'exil côté client).
- Voleur : s'il a le réglage « Thief Can Guess To Steal A Role (If Guesser) » (non par défaut) et que c'est lui qui devine, il peut voler le rôle (`CustomOptionBuilder.cs` 266 ; `RPC.cs` 936-941).
- Amoureux : si « Both Lovers Die » est actif, le partenaire de la victime meurt aussi (`RPC.cs` 932, 945, 952).
- Nombre de tentatives : « Guesser Number Of Shots » tirs pour la partie entière, compté séparément pour le Devin maléfique et le gentil (`Roles/Guesser.cs` 12-13, 28-42 ; 48-49). Un tir est consommé même s'il est faux (et alors le Devin est mort).
- Plusieurs tirs par réunion : sans l'option, après un tir tous les boutons cibles sont supprimés pour le reste de la réunion (`MeetingPatch.cs` 494-495) : un seul tir par réunion. Avec l'option, s'il reste plus d'un tir et que le tir était juste, seul le bouton de la victime disparaît et les autres restent (492-493) ; un tir faux tue le Devin, donc rien de plus à tirer.
- Bouclier du Médecin (473-482) : si « Guesses Ignore The Medic Shield » est non et que la cible est le joueur protégé, la devinette n'a pas lieu : la fenêtre se ferme, une « tentative de meurtre sur protégé » est signalée à tous les concernés (même effet que pour un meurtre bloqué, son d'échec), et **aucun tir n'est consommé**. Par défaut (oui) le bouclier est ignoré.
- Quand un autre Devin vivant tire sur une cible, les boutons de cette cible sont retirés chez tous les autres Devins, et leur fenêtre ouverte sur cette cible est fermée (`RPC.cs` 977-989).
- Ce que voit la victime : l'animation de mort avec le Devin. Les autres vivants ne voient que la case marquée morte.
- Différences gentil / maléfique : le seul code qui diffère est la liste (l'option sur l'Espion ne vaut que pour le maléfique) et le compteur de tirs séparé ; les règles de tir sont identiques. Le Devin gentil est un équipier (tâches réelles) ; le maléfique est un imposteur normal avec son meurtre.
- Pièges : le test qui redonne leur vote aux joueurs ayant voté pour la victime est mal écrit (`RPC.cs` 958, condition `!= … || != …` presque toujours vraie) : en pratique les votes pour la victime ne sont pas restitués, sauf cas sans partenaire amoureux ; à ne pas reproduire à l'identique. Le tour de 5 colonnes a un nombre de rôles qui varie avec les réglages.
- Non confirmé : ce qui se passe si le Devin gentil devine un coéquipier (aucun test spécial vu) ; effet exact sur les votes déjà posés ; limites de l'interface à plus de 25 rôles ; si un joueur « protégé par bouclier du premier meurtre » est traité à part ; déroulé exact de la loterie de `RoleAssignmentPatch.cs` 254-299 ; le texte affiché au tireur quand la fenêtre se ferme sur bouclier.

## Amoureux (Lovers) — modificateur

Réglages (`CustomOptionBuilder.cs` 425-428) : « Lovers » chance ; « Chance That One Lover Is Impostor » (0 à 100 %, pas 10, défaut 0) ; « Both Lovers Die » (non par défaut dans l'option, bien que la valeur en dur de `Modifiers/Lovers.cs` 13 soit vrai ; l'option l'écrase au chargement, 59) ; « Enable Lover Chat » (oui).

Règles :
- Tirage (`Patches/RoleAssignmentPatch.cs` 441-455) : un seul couple par partie. Un tirage 1 à 100 contre la chance du modificateur décide s'il y a un couple. Un deuxième tirage contre « Chance That One Lover Is Impostor » décide si le premier amoureux est pris parmi les imposteurs ; sinon il est pris parmi les équipiers non imposteurs et ≠ Avocat. Le second amoureux est toujours pris parmi les non-imposteurs et ≠ Avocat (le paramètre « 1 » de l'appel n'est pas lu). Un couple prend une place de modificateur (`modifierCount--`).
- Les listes des non-imposteurs incluent a priori les neutres autres que l'Avocat : un neutre peut donc être amoureux (non vérifié à l'écran).
- Le couple est exclu des cibles de l'Avocat/Procureur (`RoleAssignmentPatch.cs` 389, 394).
- Mort liée (`Patches/PlayerControlPatch.cs` 1277-1283 ; 1452-1457) : seulement si « Both Lovers Die » est actif. Meurtre d'un amoureux : l'autre se suicide aussitôt (cause « LoverSuicide »). Exil d'un amoureux : l'autre est exilé aussi. Deviné par un Devin : le partenaire meurt aussi (`RPC.cs` 932-952). Sans l'option, l'autre survit (et les victoires changent, voir plus bas).
- Statut d'« amoureux existant » (`Modifiers/Lovers.cs` 20-29) : les deux sont définis et connectés ; « vivant » : les deux vivants et pas d'exil non encore acquitté d'un des deux (`Patches/MeetingPatch.cs` 240-244 : la fin de partie arrive avant l'exil, donc on mémorise l'exil).
- « Amoureux avec tueur » (`Lovers.cs` 39-45) : au moins un est Imposteur, Chacal ou Acolyte.
- Discussion privée (`Modules/ChatCommands.cs` 14-39) : avec « Enable Lover Chat », les amoureux voient la fenêtre de discussion en jeu (hors réunion) et reçoivent les messages ; les autres vivants ne reçoivent ni n'affichent les messages en jeu (réunion et salon : tout le monde). Les morts voient tout. Les amoureux voient les noms l'un de l'autre quand les noms sont cachés (`Helpers.cs` 292). Non confirmé : le texte des messages/qui peut écrire (la saisie n'a pas été relue), et comment les amoureux se reconnaissent au début (écran d'intro).
- Les tâches d'un amoureux non-tueur comptent pour la victoire aux tâches ; si le couple est « avec tueur » et vivant (les deux vivants et connectés), les tâches des deux amoureux sont exclues : de la barre (`TasksHandler.cs` 38-39, « Tasks do not count if a Crewmate has an alive killing Lover », par `Modifiers/Lovers.cs` 47-52) et du contrôle de victoire aux tâches (`Patches/EndGamePatch.cs` 454-471, lignes 461-462). Dès que l'un des deux meurt, elles recomptent (`Lovers.cs` 26-29). Pas de victoire aux tâches si le total est nul (`EndGamePatch.cs` 468). Relu dans le dépôt le 26 décembre 2026. **ProjetMogus fait de même depuis le 26 décembre 2026** (`Features/Roles/Lovers/LoversTasks.cs`) ; avant, ces tâches comptaient toujours.

Victoire :
- Victoire seule du couple : les deux sont vivants et il reste au plus 3 joueurs vivants au total (`EndGamePatch.cs` 484-491, `TeamLoversAlive == 2 && TotalAlive <= 3`).
- Aussi : si ni l'un ni l'autre n'est tueur, les deux sont vivants et l'équipage gagne (`EndGamePatch.cs` 117) : alors ils gagnent en équipe avec l'équipage.
- Fin « Lovers And Crewmates Win » (couple sans tueur, `EndGamePatch.cs` 168-179, 311-315) : vainqueurs = les deux amoureux, la Poursuivante vivante, et tous les non-imposteurs, hors Bouffon, Chacal, Acolyte, Pyromane, Vautour, anciens Chacals (d'autres neutres, comme l'Avocat, ne sont pas listés dans l'exclusion).
- Fin « Lovers Win » (couple avec tueur, 181-187, 316-319) : seuls les deux amoureux gagnent, même si l'un d'eux est imposteur.
- **Écart de ProjetMogus (19 décembre 2026, demande de l'utilisateur)** : un couple de deux équipiers n'arrête pas la partie à trois vivants ; il gagne avec l'équipage, par les fins ordinaires du jeu. Voir PLAN.md, « Décisions prises ».
- Parité : les imposteurs ne peuvent gagner par nombre tant qu'un amoureux du camp imposteur est vivant avec son partenaire (`EndGamePatch.cs` 504) ; pareil pour le camp du Chacal (494).
- Piège : la condition « 3 vivants ou moins » signifie qu'un couple de 2 plus 1 autre joueur gagne tout de suite, même si l'autre est un équipier innocent.
- Non confirmé : ordre exact de ce contrôle par rapport aux autres fins (385 : après le Vautour/Mini ? lu seulement partiellement) ; comportement quand un amoureux est effacé (`RPC.cs` 744 : l'effacement d'un amoureux remet à zéro tout le couple, contexte exact non relu) ; effet si le rôle de l'un change (Voleur, Échangeur).

# Lot 3 du mod (relevé le 4 décembre 2026 par un agent, non relu)

Même source (EnoPM/BetterOtherRoles, `main`). Numéros de ligne approximatifs : la lecture s'est faite par extraits résumés, sans numérotation, donc les références sont des noms de fonctions plutôt que des lignes. Réglages types (`Options/CustomOptionHelpers.cs`) : chance 0 à 100 % par pas de 10, défaut 0 ; « CooldownOption » min 10, max 60, pas 2,5, défaut 30 ; « DurationOption » min 1, max 30, pas 0,5, défaut 10. Les valeurs en dur des fichiers `Roles/*.cs` sont écrasées par les réglages au chargement (`clearAndReload`) ; ne pas les prendre pour des défauts.

## Départage (Tie Breaker, `Tiebreaker`) — modificateur

Réglage (`CustomOptionBuilder.cs`, onglet modificateurs) : « Tie Breaker », chance seule (0 à 100 %, pas 10, défaut 0). Aucun autre réglage.

Règles :
- Attribution (`Patches/RoleAssignmentPatch.cs`, `assignModifiers`) : aucune exclusion de rôle ; il peut tomber sur n'importe quel joueur restant dans la réserve, y compris imposteur ou neutre. Les Amoureux sont retirés de la réserve avant lui. Un joueur reçoit au plus un modificateur. À 100 % il est garanti une fois ; sinon il entre au tirage pondéré par son pourcentage. Il consomme une place du total de modificateurs.
- Pas de bouton, rien d'affiché pendant la partie ni en réunion pour le Départage lui-même.
- Départage du vote (`Patches/MeetingPatch.cs`, `CheckForEndVoting` / calcul des votes) : chaque vote compte une fois (le Maire compte double s'il y a lieu) ; **le Départage n'a aucun poids supplémentaire**, son vote ne sert qu'à choisir parmi les ex æquo. Le calcul cherche le meilleur score ; s'il y a égalité en tête :
  - Si le Départage est absent, mort, ou a voté blanc (skip), ou n'a pas voté pour un joueur à égalité : aucun effet, l'égalité demeure et personne n'est exilé.
  - S'il a voté pour l'un des joueurs à égalité : ce joueur est exilé, l'égalité est annulée.
- Blanc (skip) : le vote blanc n'est jamais un candidat. Si le blanc est à égalité avec un ou plusieurs joueurs en tête, la condition de départage est tout de même remplie (un drapeau « blanc à égalité » est noté) : si le Départage a voté pour un des joueurs à égalité, ce joueur est exilé malgré l'égalité avec le blanc. Si le Départage a voté blanc, rien. Si le blanc est seul en tête, personne n'est exilé et le Départage ne change rien. Donc oui, il compte pour trancher une égalité qui implique le blanc, mais seulement en faveur d'un joueur.
- Si l'Échangeur a posé un échange, le vote du Départage est lu après application de l'échange (lecture du code : « swap mapping applied »), c'est-à-dire que l'échange peut changer la cible retenue.
- Qui voit quoi : quand le départage s'applique, un signal réseau « SetTiebreak » est envoyé à tous et appliqué localement ; à l'écran d'exil, tous les clients voient le texte d'exil suivi de « (Tiebreaker) » (`Patches/ExileControllerPatch.cs`, `GetString` en postfixe, ~289-290), puis le drapeau est effacé. Le Départage n'est pas révélé autrement ; son identité n'est pas affichée.
- Pièges : le suffixe est ajouté à n'importe quelle chaîne demandée au jeu pendant l'écran d'exil, pas seulement au texte d'exil ; le paramètre « tie » de l'écran d'exil n'est pas utilisé. Le Voleur ne le prend pas (non géré dans `thiefStealsRole`).
- Non confirmé : texte exact et traduction ; effet si le Départage est lui-même l'exilé ; si l'identité du Départage est visible aux fantômes ; l'ordre exact entre le Départage et l'exil sur la dernière égalité à 3 candidats ou plus (le code suppose qu'il choisit un seul candidat parmi eux).

## Traqueur (Tracker) — équipier

Réglages (`CustomOptionBuilder.cs`) : « Tracker » chance ; « Tracker Update Interval » (1 à 30 s, pas 1, défaut 5) ; « Tracker Reset Target After Meeting » (non) ; « Tracker Can Track Corpses » (oui) ; « Corpses Tracking Cooldown » (min 10, max 60, pas 2,5, défaut 30 ; dépend de l'option des corps) ; « Corpses Tracking Duration » (2,5 à 30 s, pas 2,5, défaut 5 ; dépend de l'option des corps). Les valeurs en dur de `Roles/Tracker.cs` (canTrackCorpses faux, etc.) sont écrasées.

Règles :
- Couleur du rôle : (100, 58, 220), violet. Les flèches (joueur et corps) sont **bleues** (`Color.blue` dans `resetTracked` ; flèches de corps en `Tracker.color`, d'après la lecture de `PlayerControlPatch.cs`, donc les deux couleurs sont à vérifier).
- Bouton « suivre » (`Buttons.cs`, `trackerTrackPlayerButton`) : visible pour le Traqueur vivant ; **aucun délai, un seul usage** (drapeau `usedTracker`). Utilisable si le joueur peut bouger et qu'une cible est à portée (cible normale du jeu, contour dans la couleur du rôle tant que l'usage n'est pas fait). Au clic : signal réseau avec l'identifiant de la cible ; la cible devient « suivie » pour toute la partie. Les autres joueurs ne voient rien.
- Flèche vers le suivi (`PlayerControlPatch.cs`, `trackerUpdate`) : un minuteur décroît à chaque image ; à zéro, la position du suivi est relue (s'il est mort, la position de son cadavre si on le trouve) puis la flèche est placée et le minuteur repris à « Update Interval ». Entre deux mises à jour, seule la direction de la flèche est rafraîchie par rapport au Traqueur qui bouge. La flèche est masquée si on est un autre joueur ; elle n'est pas masquée explicitement à la mort du suivi (elle va vers le cadavre). Le minuteur initial est 0, donc première position immédiate.
- Remise à zéro après réunion (`Buttons.cs`, fin de réunion) : seulement si « Reset Target After Meeting » est oui, `resetTracked` efface la cible, **remet `usedTracker` à faux** (on peut donc choisir une nouvelle cible) et recrée une flèche vide. Sinon la cible et la flèche restent.
- Bouton « corps » (`trackerTrackCorpsesButton`, visible si l'option est oui et le Traqueur vivant) : délai « Corpses Tracking Cooldown », effet de durée « Corpses Tracking Duration », usages illimités, utilisable si le joueur peut bouger. Au clic : pas de signal réseau, un minuteur local est mis à la durée. Pendant l'effet, une flèche part vers chaque corps tué depuis la dernière réunion (positions mémorisées à chaque meurtre) ; les flèches sont recréées si leur nombre ne correspond plus. À la fin de l'effet et à la fin d'une réunion, le délai repart à son maximum. Il n'y a pas de délai de départ particulier (aucun « premier délai »).
- Positions de corps : ajoutées à chaque meurtre pour tout le monde, sans condition de rôle (`PlayerControlPatch.cs`, `MurderPlayerPatch`) ; la liste est vidée à chaque fin de réunion (`ExileControllerPatch.cs`, `WrapUpPostfix` ~199). Les corps déjà là avant la réunion ne sont donc plus suivis ensuite.
- Interaction : le Voleur ne peut pas lui voler le rôle d'après la lecture (non géré dans `thiefStealsRole`). Pas de fantôme infos propre.
- Pièges : le test des flèches de corps vérifie « minuteur >= 0 » ; comme le minuteur démarre à 0 et que rien n'est vu qui le fasse décroître, les flèches de corps risquent de s'afficher dès le départ si la liste n'est pas vide ; à vérifier avant de reproduire. Dans la première partie de `trackerUpdate`, un retour anticipé peut empêcher le nettoyage des flèches de corps pour un non-Traqueur.
- Non confirmé : où et comment `corpsesTrackingTimer` décroît (non trouvé dans `Buttons.cs` 0-100000, la fin du fichier n'a pas été lue en entier) ; couleur réelle de chaque flèche ; comportement si le suivi se déconnecte ; si le bouton « suivre » a un texte ; comportement du bouton de corps pendant une réunion en cours.

## Vautour (Vulture) — neutre

Réglages (`CustomOptionBuilder.cs`, onglet neutres) : « Vulture » chance ; « Vulture Cooldown » (min 10, max 60, pas 2,5, **défaut 15**) ; « Number Of Corpses Needed To Be Eaten » (1 à 10, pas 1, défaut 4) ; « Vulture Can Use Vents » (oui) ; « Show Arrows Pointing Towards The Corpses » (oui). Les valeurs en dur de `Roles/Vulture.cs` (délai 30, 4 corps) sont écrasées.

Règles :
- Couleur du rôle : (139, 69, 19), brun. Couples interdits (`BlockedRolePairings`) : Vautour et Nettoyeur (Cleaner) ne sont jamais tirés ensemble.
- Bouton « manger » (`Buttons.cs`, `vultureEatButton`) : visible pour le Vautour vivant ; délai « Vulture Cooldown » ; aucun délai de départ spécial (le minuteur ne reçoit pas de « premier délai ») ; aucun effet à durée ; **usages illimités**. Utilisable si le joueur peut bouger et si l'icône de rapport est active, c'est-à-dire si un cadavre est à portée de rapport.
- Au clic : cherche un cadavre à portée de rapport, ni déjà signalé, ni derrière un obstacle (`AnythingBetween` avec le masque vaisseau + objets). Premier valide : signal réseau `CleanBody` avec le joueur mort et le Vautour, puis le délai repart. Fin de réunion : délai remis au maximum.
- Effet pour tous (`RPC.cs`, `cleanBody`) : sur chaque client, le cadavre disparaît ; **aucun son ni animation**. Le Médium voit le corps marqué « nettoyé » (`futureDeadBodies`). Le compteur `eatenBodies` augmente ; à `vultureNumberToWin` le drapeau de victoire est levé. Le même signal sert au Nettoyeur (Janitor).
- Flèches (`PlayerControlPatch.cs`, `vultureUpdate`) : si l'option est oui, une flèche **bleue** pointe vers chaque cadavre présent (aucune limite de distance), mise à jour chaque image ; détruites si le Vautour est mort. Le Vautour peut donc suivre les corps sans les trouver.
- Évents : peut en utiliser si « Vulture Can Use Vents » (`Helpers.cs` `roleCanUseVents`).
- Tâches : fausses tâches (`Helpers.cs` ~213-220, `hasFakeTasks`). Neutre mais pas « tueur » (`isKiller` l'exclut).
- Réunion : rien de particulier. Rapports : aucun code spécial vu pour le signalement d'un corps par le Vautour.

Victoire :
- Condition : manger le nombre de corps demandé ; la victoire est effective au prochain contrôle de fin de partie (`Patches/EndGamePatch.cs`, `CheckAndEndGameForVultureWin` ~395-400) qui lit seulement le drapeau, **sans vérifier que le Vautour est vivant**.
- Ordre des contrôles (~355-370) : perte du Mini, victoire du Bouffon, victoire du Pyromane, **Vautour**, sabotage, tâches, Procureur, Amoureux, Chacal, Imposteurs, Équipiers. Première condition remplie : fin.
- Fin : raison personnalisée VultureWin (15), convertie en victoire d'imposteur par kill côté moteur puis rétablie dans la suite ; écran « Vulture Wins » dans la couleur du Vautour ; le Vautour est le seul gagnant (retiré de la liste générale puis rajouté) ; la Poursuivante ne gagne pas dans ce cas.
- Pièges : l'Avocat dont le client est le Vautour pourrait être ajouté comme vainqueur (rien ne l'exclut dans la branche) ; rien ne ferme le drapeau si le Vautour meurt avant le contrôle. Le Voleur ne le prend pas.
- Non confirmé : où exactement le drapeau est levé en cas de plusieurs corps mangés en même temps ; si le Vautour mort peut encore gagner (aucun test vu côté fin de partie, mais il ne peut plus manger) ; durée de la disparition du corps pour les fantômes ; texte et son de bouton.

## Détective (Detective) — équipier

Réglages (`CustomOptionBuilder.cs`) : « Detective » chance ; « Anonymous Footprints » (non) ; « Footprint Interval » (0,25 à 10 s, pas 0,25, défaut 0,5) ; « Footprint Duration » (0,25 à 10 s, pas 0,25, défaut 5) ; « Time Where Detective Reports Will Have Name » (0 à 60 s, pas 2,5, défaut 0) ; « Time Where Detective Reports Will Have Color Type » (0 à 120 s, pas 2,5, défaut 20). Les valeurs en dur de `Roles/Detective.cs` (intervalle 1, durée 1, nom 0, couleur 20, minuteur 6,2) sont écrasées.

Règles :
- Couleur du rôle : (45, 106, 165), bleu. Aucun bouton.
- Empreintes (`PlayerControlPatch.cs`, `detectiveUpdateFootPrints`) : seulement sur le client du Détective. Un minuteur décroît ; à zéro (initial 6,2 s), il est remis à l'intervalle et **une empreinte est posée sous chaque joueur** vivant, hors du Détective lui-même, et qui n'est pas dans un évent. Il n'y a pas de test de mouvement : un joueur immobile en laisse aussi (empilées). Les morts n'en laissent pas.
- Qui les voit : seul le Détective les crée, donc seul lui les voit (la classe d'objet `Objects/Footprint.cs` n'a aucun test de joueur local). Orientation au hasard (0 à 360°), tri en profondeur selon la hauteur. Disparition progressive linéaire sur la durée ; elles ne sont pas retirées par une réunion et expirent normalement.
- Couleur : si « Anonymous Footprints » est oui, ou si un camouflage est actif au moment de la pose, empreinte de la couleur n° 6 de la palette (non identifiée) ; si le propriétaire est un Morphling en cours de morphing, la couleur de sa cible ; sinon sa couleur de tenue d'origine. Le test du camouflage est dans l'objet d'empreinte, pas dans la boucle de pose.
- Signalement d'un corps par le Détective (`PlayerControlPatch.cs`, `BodyReportPatch`) : seulement si le tueur est connu. Le temps écoulé depuis la mort (en millisecondes, heure de mort) est comparé : strictement inférieur à « Report Name » secondes : message « Body Report: The killer appears to be <nom> ! » ; sinon strictement inférieur à « Report Color » secondes : message « Body Report: The killer appears to be a lighter/darker color! » (selon `isLighterColor` de l'identifiant de couleur du tueur) ; sinon « Body Report: The corpse is too old to gain information from! ». Avec « Name » à 0 (défaut), le nom n'est jamais donné. Le message est posé dans le chat comme venant du Détective et envoyé aux fantômes (`ShareGhostInfo`, type DetectiveOrMedicInfo).
- Interaction : empreinte du Morphling reflète sa cible ; camouflage les rend anonymes. Le Voleur ne le prend pas (non géré).
- Non confirmé : liste des couleurs « claires » de `isLighterColor` (fichier non lu) ; couleur n° 6 de la palette ; si l'ordre « nom puis couleur » reste valable quand « Name » > « Color » (le code lit « nom » d'abord) ; effet si le tueur est le Détective lui-même ; durée de l'affichage du message ; si le Détective compte pour une empreinte dans un évent ou fantôme.

## Échangeur (Swapper) — équipier

Réglages (`CustomOptionBuilder.cs`) : « Swapper » chance ; « Swapper Can Call Emergency Meeting » (non) ; « Swapper Can Only Swap Others » (non) ; « Initial Swap Charges » (0 à 5, pas 1, défaut 1) ; « Number Of Tasks Needed For Recharging » (1 à 10, pas 1, défaut 2). Couleur du rôle (134, 55, 86).

Règles :
- Interface en réunion (`Patches/MeetingPatch.cs`, `populateButtonsPostfix`) : seul l'Échangeur vivant la voit. Chaque joueur vivant reçoit une case à cocher (copie du bouton d'annulation), rouge, grise si aucune charge ; l'Échangeur n'a pas de case sur lui-même si « Can Only Swap Others ». Un bouton « Confirm Swap » à gauche, avec « Swaps: N », n'apparaît qu'après environ 7,27 s (pendant la phase de vote).
- Sélection : un clic sélectionne (jaune), un second clic sur un autre joueur le choisit comme deuxième ; un clic sur un joueur choisi le désélectionne. Les cibles mortes et le vote blanc ne sont pas choisissables. Ignoré en phase de résultats ou sans charge. **Il peut s'échanger lui-même** (sauf option), et peut échanger deux autres joueurs.
- Confirmation : il faut exactement 2 sélections, une charge et aucun échange déjà posé. Les cases choisies passent au vert, les autres au gris ; signal réseau `SwapperSwap` avec les deux identifiants ; libellé « Swapping! » ; **une charge est dépensée tout de suite**. Un échange par réunion.
- Moment d'application : au décompte des votes de la réunion (`CheckForEndVoting` / `CalculateVotes`) : les votes sont comptés normalement (Maire compte double), puis les **totaux** des deux joueurs choisis sont échangés. Les bulletins individuels ne changent pas. Le vote blanc ne peut pas être échangé. L'Échangeur doit être vivant (voir « piège »). Les réglages posés sont remis à zéro à la fin du vote.
- Affichage pour les autres : aucun marqueur avant les résultats ; aux résultats, les deux zones de vote glissent l'une vers l'autre en 1,5 s et les votes apparaissent sous l'autre colonne. Aucun changement de nom. Le texte « Swaps: N » est visible du seul Échangeur (aussi dans son info de nom, couleur du rôle).
- Si une des cibles meurt (devinette ou déconnexion) pendant la réunion : les deux identifiants sont effacés, l'Échangeur retrouve ses cases (`swapperCheckAndReturnSwap`).
- Charges (`PlayerControlPatch.cs`, `swapperUpdate`) : si l'Échangeur est vivant et que le nombre de tâches faites égale le seuil, le seuil monte de « Number Of Tasks Needed » et on gagne une charge ; **pas de maximum de charges**.
- Réunion d'urgence : interdite si l'option est non ; l'écran affiche « The Swapper can't start an emergency meeting. », le couvercle est fermé et le bouton désactivé (`Patches/UsablesPatch.cs`, `EmergencyMinigameUpdatePatch`). L'Échangeur peut quand même signaler un corps.
- Pannes : l'Échangeur ne peut pas réparer les lumières ni les communications (consoles et mini-jeux Switch/TuneRadio se ferment aussitôt ; `ConsoleCanUsePatch`, `LightsMinigameBeginPatch`, `CommsMinigameBeginPatch`).
- Interactions : la mort de l'Échangeur après confirmation annule en pratique l'échange (le calcul exige qu'il soit vivant) ; Devin : si le Maître de l'échange est lié à la victime, l'échange est annulé (voir section Devin) ; le Maire double vote suit sa cible ; le Départage lit son vote après échange.
- Pièges : (1) le remboursement de charges dans `swapperCheckAndReturnSwap` ajoute une charge **par joueur vivant éligible** au lieu d'une seule, ce qui sur-rembourse ; (2) si l'Échangeur est mort, les anciennes références d'échange ne sont plus rafraîchies, mais un bloc d'échange ultérieur ne vérifie pas toujours qu'il est vivant, donc un échange périmé pourrait s'appliquer (lecture ambiguë) ; (3) l'exil de l'Échangeur lui-même n'annule pas l'échange sur cette réunion.
- Non confirmé : le gestionnaire distant du signal `SwapperSwap` ; ce que voit un fantôme ; si le seuil de recharge utilise le nombre de tâches totales ou le compte cumulé (la lecture dit « égal à rechargedTasks », qui commence à la valeur de l'option) ; le texte du bouton « Confirm Swap » dans les autres langues ; si le Voleur peut prendre ce rôle (non géré d'après la lecture) ; effet de l'ordre exact des clics à la fin du délai de 7,27 s.

## Morphling (Morphling) — imposteur

Réglages (`CustomOptionBuilder.cs`) : « Morphling » chance ; « Morph Cooldown » (min 10, max 60, pas 2,5, défaut 30) ; « Morph Duration » (1 à 30 s, pas 0,5, défaut 10). Les valeurs en dur de `Roles/Morphling.cs` (30 et 10) sont écrasées.

Règles :
- Bouton unique à deux états (`Buttons.cs`, `morphlingButton`), visible pour le Morphling vivant, utilisable s'il peut bouger et s'il y a une cible à portée **ou** un échantillon déjà pris. La cible à portée a un contour en rouge imposteur, sans condition d'usage.
- Premier clic (échantillon) : le joueur ciblé est mémorisé comme « échantillon » **sans signal réseau** (personne d'autre ne le sait) ; l'icône passe à « morph » ; la durée d'effet du bouton est mise à 1 s ; la tenue de la cible s'affiche sur le bouton.
- Second clic (morph) : signal réseau `MorphlingMorph` avec l'échantillon ; l'échantillon est vidé ; durée d'effet = « Morph Duration ». Le délai ne compte pas pendant l'effet (`Timer` n'est pas fixé pendant le morphing). À la fin de l'effet, le bouton repasse à l'icône d'échantillon et le délai « Morph Cooldown » repart.
- Échantillon perdu : à la fin d'une réunion (`Timer` remis au maximum, `sampledTarget = null`, tenue effacée). Il n'est pas perdu à la mort de la cible dans ce que j'ai lu.
- Effet partagé (`RPC.cs`, `morphlingMorph`) : le minuteur de morphing est mis à la durée et la cible mémorisée. Si aucun camouflage n'est en cours, le Morphling prend le **pseudo, la couleur, le chapeau, la visière, la peau (tenue) et l'animal** de la cible (`Helpers.cs`, `setLook`). **La taille n'est pas copiée dans le code lu**, sauf pour une cible Mini : la taille du Morphling suit alors la croissance du Mini.
- Camouflage : pendant un camouflage, le Morphling n'est pas modifié ; quand le camouflage se termine et qu'un morphing est encore actif, il prend l'aspect de la cible (`PlayerControlPatch.cs`). Inversement, un morphing qui se termine pendant le camouflage ne remet pas l'aspect avant la fin du camouflage (`setDefaultLook` seulement si le minuteur de camouflage est nul).
- Fin du morphing (`PlayerControlPatch.cs`) : le minuteur décroît par image ; à zéro, sans camouflage, `resetMorph` remet la cible et le minuteur à zéro puis `setDefaultLook`. Une réunion remet aussi tout (voir ci-dessus ; la remise de l'aspect en réunion n'a pas été relue).
- Interactions : l'empreinte du Détective prend la couleur de la cible pendant un morphing ; le Voleur peut voler ce rôle (remplace la référence du Morphling) ; fantômes : aucune info dédiée.
- Pièges : l'échantillon n'a pas de limite de durée avant la réunion ; le contour est toujours actif sur la cible la plus proche, même si l'échantillon est déjà pris ; la taille copiée seulement pour un Mini.
- Non confirmé : si `setDefaultLook` rétablit la taille ; durée du morphing à la réunion ; s'il y a un délai de départ (aucun « premier délai » lu) ; si le clic de morph est bloqué si l'échantillon est devenu mort ou déconnecté ; l'interaction avec le Changeur de forme du jeu de base.

# Lot 4 (relevé le 4 décembre 2026 par un agent à partir d'appels dans le code, classes des rôles non lues, non relu)

Les classes des rôles (Thief, Chameleon, Trap, Portal, JackInTheBox, Medium, Trickster) n'étaient pas dans les fichiers lus : seuls leurs appels (`Buttons.cs`, `RPC.cs`, `Helpers.cs`, `Patches/*`, `Options/CustomOptionBuilder.cs`) ont été relevés. Ce qui vient d'une de ces classes est marqué « déduit » ou « Non confirmé ». Réglages génériques : chance 0 à 100 % par pas de 10 (défaut 0) ; délai 10 à 60 s par pas de 2,5 (défaut 30 s) ; quantité 1 à 15 (défaut 1).

## Caméléon (Chameleon) — modificateur

Description : un modificateur ajouté au rôle d'un joueur. Quand le porteur reste immobile, il devient peu à peu transparent, puis redevient visible dès qu'il bouge (déduit des noms d'options). Les contours de ciblage des autres rôles prennent la même transparence que le porteur. Les changements d'apparence (Métamorphe, Camoufleur) rappellent la mise à jour du Caméléon pour ne pas le rendre visible. Le chronomètre d'immobilité est vidé après chaque réunion et après le choix de départ sur Airship.

Boutons : aucun.

Réglages : chance ; quantité (1 à 15, défaut 1) ; « Time Until Fading Starts » (1 à 10 s, pas 0,5, défaut 3) ; « Fade Duration » (0,25 à 10 s, pas 0,25, défaut 1) ; « Minimum Visibility » (0 à 50 %, pas 10, défaut 0).

Camp : aucun (modificateur). Tiré dans la même liste que Mini, Appât, etc. ; peut tomber sur n'importe quel joueur, imposteur et neutre compris. Seuls Lunettes et Changeur sont limités aux équipiers.

Interactions : Métamorphe et Camoufleur (voir plus haut) ; contour de ciblage du Voleur, du Shérif, etc.

Non confirmé : la formule exacte de visibilité ; si le fondu est calculé chez chaque client ou seulement en local ; ce que voit le porteur de lui-même.

Poids de réécriture : faible. Aucun objet sur la carte, aucun signal réseau, aucune interface. Il faut suivre « depuis quand immobile » par joueur et moduler la transparence du sprite à chaque image ; le point délicat est la compatibilité avec les apparences changeantes.

## Voleur (Thief) — neutre

Description : un seul bouton, la copie du bouton de meurtre, sur n'importe quel joueur proche, sauf un Mini encore enfant. S'il tue un joueur dont le rôle est volable, il prend ce rôle et la victime meurt. Sinon le meurtre est annulé et le Voleur se suicide (ses tâches sont vidées) ; la victime survit. Il a de fausses tâches. Les autres le voient comme un neutre jusqu'au vol.

Bouton : meurtre, rangée haute à droite, touche « ActionSecondary ». Délai = réglage, multiplié par 2 s'il est Mini enfant et par 0,66 s'il est adulte. Il faut une cible à portée et pouvoir bouger. Un tir à blanc (Poursuivant) remet seulement le délai à zéro. Pas de compteur d'usages.

Réglages : chance ; « Thief Cooldown » (30 s) ; « Thief Can Kill Sheriff » (oui) ; « Thief Has Impostor Vision » (oui) ; « Thief Can Use Vents » (oui) ; « Thief Can Guess To Steal A Role (If Guesser) » (non) ; « Stolen Player Keeps His Team » (non).

Qui il peut voler : le code transfère les rôles suivants : Shérif, Chacal, Acolyte, Devin maléfique, Parrain, Mafioso, Concierge, Métamorphe, Camoufleur, Vampire, Effaceur, Farceur, Nettoyeur, Sorcier, Chasseur de primes, Croque-mort, Bombe collante, Sorcière, Ninja, Bomber, plus tout imposteur sans rôle spécial. Le test « volable ou non » est dans une méthode non lue. Un commentaire du code dit qu'un équipier touché ne meurt que si le réglage le permet et que le Voleur meurt aussi ; l'option « Peut tuer le Shérif » suggère que le Shérif est le seul équipier volable (déduit).

Échec : meurtre supprimé, aucun mort côté victime ; suicide du Voleur sans animation.

Réussite : le Voleur reçoit le rôle de la victime, avec les valeurs statiques du rôle (par exemple les tirs restants du Shérif). Si la victime était imposteur, il devient imposteur pour le jeu (meurtre, sabotage). Chacal ou Acolyte : la victime rejoint la liste des anciens Chacals, exclus de la victoire. Si la victime était la cible d'un Avocat, la cible devient le Voleur. Ses délais sont remis à zéro et il perd le rôle de Voleur (donc le bouton de vol). La victime est tuée après le transfert, pour ne pas déclencher une victoire d'un autre camp. Avec « garde son camp » désactivé, la victime devient d'abord équipier sans tâche, avec le rôle Déchu, exclu des victoires.

Victoire : aucune condition propre. Il est retiré des gagnants tant qu'il est Voleur, donc il ne peut pas gagner sans avoir volé. Il gagne seulement avec le camp du rôle volé (déduit).

Interactions : bouclier du Médecin, du Maître du temps, du premier meurtre et tir à blanc : le vol échoue (sans suicide). Mini enfant non ciblable. Devin : en réunion il peut voler avec une devinette juste si l'option est active. Avocat (cible), Sorcière (liste des maudits), Chacal et Acolyte (voir plus haut).

Non confirmé : la liste exacte des cibles qui provoquent un échec (neutres comme Bouffon, Pyromane, Vautour) ; la remise à zéro du drapeau de suicide ; le sort des modificateurs de la victime ; le comptage du Voleur pour les victoires par parité.

Poids de réécriture : élevé. Changement de rôle en pleine partie avec transfert d'état pour chaque rôle volable, gestion des camps, victoires indirectes, interactions avec plusieurs rôles ; interface légère.

## Trappeur (Trapper) — équipier

Description : il pose des pièges invisibles à sa position. Un piège devient actif après un délai. Les joueurs qui marchent dessus sont enregistrés. À la réunion suivante, les pièges « révélés » donnent leur liste dans le chat du Trappeur (« Trap Logs »), mélangée pour cacher l'ordre. Selon l'option, il voit le rôle, une étiquette bon/mauvais (les neutres comptent comme mauvais) ou le nom. Les fantômes peuvent lire ces infos selon la règle des infos de fantômes. Les pièges révélés sont supprimés à la réunion.

Bouton : poser un piège, rangée basse à droite, touche « ActionQuaternary ». Délai = réglage ; usages = charges affichées « x / max ». Il faut pouvoir bouger et avoir une charge. Chaque palier de tâches terminées rend une charge, jusqu'au plafond.

Réglages : chance ; « Trapper Cooldown » (30 s) ; « Max Traps Charges » (1 à 15, défaut 5) ; « Number Of Tasks Needed For Recharging » (1 à 15, défaut 2) ; « Trap Needed Trigger To Reveal » (2 à 10, défaut 3) ; « Show Anonymous Map » (non) ; « Trap Information Type » (rôles par défaut, puis bon/mauvais, puis noms) ; « Time before trap is active » (1 à 15 s, défaut 5).

Camp : équipiers.

Interactions : après une réunion, les pièges sont désactivés pendant un temps (délai de meurtre / 2 + 2 s) puis réactivés. Le Voleur peut être piégé comme n'importe qui.

Relu dans le code d'origine le 9 décembre 2026 (`BetterOtherRoles/Objects/Trap.cs`, branche `main`) :
- Qui voit le piège : le Trappeur dès la pose ; un joueur pris, à partir du moment où il est pris (avec un son), et il continue de le voir tant que le piège existe ; les fantômes voient tous les pièges. **Un piège « révélé » ne devient pas visible de tous** : « révélé » veut seulement dire qu'il a pris le nombre de joueurs réglé, qu'il ne prend plus personne, et qu'il sera retiré par `clearRevealedTraps` (appelé ailleurs que dans ce fichier ; à la réunion d'après le relevé ci-dessus).
- Aucun retrait au bout de quelques secondes : rien dans ce fichier ne détruit un piège sur une durée.
- Déclenchement : chez le joueur lui-même, s'il est vivant, hors évent, **peut bouger**, n'est pas le Trappeur et n'a pas déjà été pris par ce piège ; rayon = la moitié de la distance d'usage d'un évent. Le joueur pris est immobilisé pendant `Trapper.trapDuration`.
- Chez le Trappeur : une flèche bleue vers le piège pendant que le joueur y est retenu.
- Armement : 5 s en dur après la pose.

Non confirmé : le nombre de charges au départ ; le sens exact de « carte anonyme » (probablement des points anonymes sur la carte, déduit) ; la valeur de `trapDuration`.

Poids de réécriture : moyen à élevé. Objets posés et synchronisés pour tous, collisions de joueurs, journal d'état, chat en réunion, états par réunion.

## Médium (Medium) — équipier

Description : il voit seul des « âmes » à l'endroit où des joueurs sont morts depuis la dernière réunion. Elles apparaissent à la fin de chaque réunion et remplacent celles du round précédent. Il se place près d'une âme et maintient le bouton ; s'il s'éloigne de la même âme, l'effet s'annule. À la fin, un message d'information arrive dans son chat et est partagé aux fantômes si la règle l'autorise.

Bouton : interroger, rangée basse à droite, touche « ActionQuaternary ». Effet de durée puis délai. Il faut une âme à portée (celle d'un conduit) et pouvoir bouger. Illimité, sauf avec « une seule fois par âme » : l'âme est alors retirée avec un fondu de 5 s.

Réglages : chance ; « Medium Questioning Cooldown » (30 s) ; « Medium Questioning Duration » (0 à 10 s, pas 1, défaut 1) ; « Each Soul Can Only Be Questioned Once » (non) ; « Chance To Have Additional Information » (0 à 100 %, pas 10, défaut 0).

Camp : équipiers.

Interactions : enregistre les morts passées par la routine de mort du jeu (meurtre, devinette, expulsion probable) ; les infos sont envoyées aux fantômes.

Non confirmé : le contenu et le format du message (méthode non lue) ; ce que donne l'information supplémentaire ; le sort des âmes si le Médium meurt ou change de rôle ; l'effet de Nettoyeur ou de morts sans corps.

Poids de réécriture : moyen. Sprites visibles d'un seul joueur, mémoire des morts par round, bouton à effet maintenu, chat en réunion ; peu de réseau (un message fantôme).

## Faiseur de portails (Portalmaker) — équipier

Description : il place deux portails à sa position, puis le bouton de pose disparaît. Ils ne s'activent qu'à la fin de la réunion suivante. Ensuite tout joueur proche d'un portail peut l'utiliser ; l'animation immobilise le joueur et la téléportation a lieu à mi-animation. Le Faiseur de portails peut, avec l'option, aller de n'importe où vers le premier portail, ou au second. À la réunion, son chat reçoit un journal des usages, avec l'heure si l'option est active.

Boutons :
- Poser un portail : rangée basse à droite, touche « ActionQuaternary », délai de pose, deux usages au total.
- Utiliser le portail : visible par tous quand les deux sont actifs, délai d'utilisation, utilisable près d'un portail (ou de partout pour le Faiseur de portails, avec le nom de la salle affiché).
- Aller au second portail : Faiseur de portails seul, avec l'option.

Réglages : chance ; « Portalmaker Cooldown » (30 s) ; « Use Portalmaker Cooldown » (30 s) ; « Portalmaker Log Only Shows Color Type » (oui, déduit : le nom est remplacé par un type de couleur) ; « Log Shows Time » (oui) ; « Can Port To Portal From Everywhere » (oui).

Camp : équipiers.

Interactions : les fantômes peuvent l'utiliser, en local seulement. Les positions de réunion (anti-téléportation) tiennent compte d'une téléportation en cours. Des cartes à étages (Submerged) sont gérées.

Non confirmé : la distance d'utilisation ; la durée de l'animation ; le détail du journal ; la règle d'écart entre les deux portails ; comment la pose du second portail est décidée.

Poids de réécriture : élevé. Deux objets de carte synchronisés, animations bloquantes, téléportation avec cartes à étages, journal et états de réunion.

## Farceur (Trickster) — imposteur

Description : imposteur en deux phases. Il pose des boîtes à surprise (des conduits cachés) jusqu'à une limite dont la valeur n'est pas dans le code lu. Après la réunion qui suit l'atteinte de la limite, elles deviennent de vrais conduits. Il peut alors éteindre les lumières. Pour les autres, une boîte n'est qu'un objet animé quand quelqu'un l'utilise. Le Garde de sécurité ne peut pas sceller ces conduits.

Boutons (rangée haute à gauche) :
- Poser une boîte : délai de pose ; visible tant que la limite n'est pas atteinte.
- Lumières éteintes : visible seulement quand la limite est atteinte et les boîtes converties ; effet de durée puis délai. Un message « Lights are out » s'affiche aux joueurs avec vision d'imposteur.

Réglages : chance ; « Trickster Place Box Cooldown » (30 s) ; « Trickster Lights Out Cooldown » (30 s) ; « Trickster Lights Out Duration » (1 à 30 s, pas 0,5, défaut 10).

Camp : imposteurs.

Interactions : le Voleur peut lui voler ce rôle ; le Garde de sécurité ignore ses conduits.

Non confirmé : la limite de boîtes ; l'effet visuel exact des lumières éteintes (le code qui lit le chronomètre n'était pas dans les fichiers) ; quels joueurs sont affectés.

Poids de réécriture : élevé. Objets de carte synchronisés qui deviennent de vrais conduits après une réunion, animations, plus un effet global de vision pendant un temps.

# Lot 5 du mod : Sanglant, Croque-mort, Éclaireur, Adjoint, Devin gentil, Poseur de bombe

Relevé le 4 décembre 2026 dans **EnoPM/BetterOtherRoles, branche `main`** (chemins relatifs à `BetterOtherRoles/`), par un agent, non relu. Sources : copie locale partielle (options, boutons, patchs du joueur, RPC, attribution des rôles) lue directement ; classes des rôles et objets (`Roles/Deputy.cs`, `Roles/Lighter.cs`, `Roles/Undertaker.cs`, `Roles/Bomber.cs`, `Roles/Sheriff.cs`, `Objects/Bomb.cs`, `Objects/Bloodytrail.cs`, `Modifiers/Bloody.cs`, `Objects/CustomButton.cs`, `Patches/ShipStatusPatch.cs`, `Patches/UpdatePatch.cs`, `Patches/UsablesPatch.cs`, `Patches/KillButtonPatches.cs`, `Options/CustomOptionEnums.cs`) lues sur le web, résumées par un outil de lecture : les numéros de ligne donnés pour ces fichiers sont ceux que l'outil a comptés, à vérifier. Aucun rôle de ce lot n'a été remplacé par The Other Roles : tout vient de Better Other Roles. Réglages types (`Options/CustomOptionHelpers.cs` 14-37) : chance 0 à 100 % par pas de 10, défaut 0 ; quantité 1 à 15 ; délai 10 à 60 s par pas de 2,5, défaut 30 s. Dans les listes ci-dessous : « min à max, pas, défaut ». On ne copie pas le code (GPL-3.0).

## Sanglant (Bloody) — modificateur

Description : quand un joueur Sanglant est **tué** (meurtre, pas exil), son tueur laisse derrière lui une traînée de gouttes de sang pendant un certain temps. Les gouttes ont la couleur du joueur tué et s'effacent lentement.

Réglages (`Options/CustomOptionBuilder.cs` 408-412) : « Bloody » chance (0 à 100 %, pas 10, défaut 0) ; « Bloody Quantity » (1 à 15, pas 1, défaut 1) ; « Trail Duration » (3 à 60 s, pas 1, défaut 10 s). Réglage général « Hide Death Related Modifiers » (oui par défaut, ligne 408), commun aux modificateurs liés à la mort ; son effet exact n'a pas été lu.

Attribution (`Patches/RoleAssignmentPatch.cs` 413-485, 549-585) : le Sanglant est un des modificateurs du tirage commun. Il n'est pas limité aux équipiers : le tirage final (580-584) prend n'importe quel joueur restant de la liste (imposteur, neutre ou équipier). Seuls Lunettes de soleil et Échangeur sont limités aux équipiers non neutres.

Règles :
- Déclenchement (`Patches/PlayerControlPatch.cs` 1364-1371, suite de la routine de meurtre) : si la victime est dans la liste des Sanglants, un message réseau fiable est envoyé à tous avec le tueur et la victime, et exécuté aussi chez l'envoyeur (`RPC.cs` 1008-1012). Le tueur est le joueur « auteur » du meurtre ; tout meurtre passant par cette routine déclenche donc l'effet, y compris la bombe du Poseur de bombe (le tueur est alors le poseur ; déduit).
- Un seul suivi par tueur : si le tueur a déjà une traînée en cours, le nouveau message est ignoré (`RPC.cs` 1009). La durée démarre à « Trail Duration ».
- Pose des gouttes (`PlayerControlPatch.cs` 1012-1025, appelée à la ligne 1160 dans la mise à jour fixe) : à chaque pas de la mise à jour fixe de chaque client, tant que le temps restant est positif et que le tueur est vivant, une goutte est créée à la position du **tueur**. Dès que le temps est écoulé ou que le tueur meurt, la traînée s'arrête. Il n'y a pas d'intervalle réglable : une goutte par pas fixe (le pas d'Unity est habituellement 0,02 s, non vérifié dans le code).
- Aspect d'une goutte (`Objects/Bloodytrail.cs`, constructeur) : une des trois images de sang (Blood1, Blood2, Blood3), tirée au hasard, échelles 700, 500 ou 300 pixels par unité ; rotation aléatoire de 0 à 360 degrés ; couleur = couleur de départ de la **victime** (appliquée par les couleurs de matériau du joueur) ; s'efface de façon linéaire en 10 s (durée fixe, indépendante de « Trail Duration »), puis l'objet est détruit. Pendant que le sort du Camoufleur est actif, la goutte prend la couleur grise de la palette (index 6). Elle suit les ascenseurs de la carte Submerged.
- Qui la voit : tout le monde (l'effet est créé chez tous les clients, aucun filtre de spectateur).
- Mort du tueur : la traînée s'arrête aussitôt. Réunion : aucun nettoyage vu dans le code lu ; les gouttes déjà posées s'effacent avec leur minuteur.

Cas particuliers : la liste des Sanglants et les traînées en cours sont remises à zéro au début de partie (`Modifiers/Bloody.cs`, `clearAndReload`, durée relue depuis l'option, valeur de secours 5 s). Si un joueur perd le modificateur par un changement de rôle, il est retiré de la liste (`RPC.cs` 746).

Pièges relevés dans le code :
- La table qui associe le tueur à la victime n'est jamais vidée pendant la partie, et l'ajout lève une erreur si le tueur y figure déjà (`RPC.cs` 1010-1011). Un tueur qui tue un second Sanglant après la fin de sa première traînée repart avec une traînée neuve, mais la couleur reste celle de la **première** victime (déduit). À ne pas reproduire.
- La condition d'arrêt lit la valeur du temps avant la soustraction (`PlayerControlPatch.cs` 1018-1019) : une goutte de plus que prévu, sans importance.

Non confirmé :
- l'effet exact de « Hide Death Related Modifiers » ;
- si le Sanglant est visible pour son porteur dans le texte de rôle ;
- l'intervalle réel entre deux gouttes (pas fixe d'Unity supposé) ;
- si une mort par devinette, par tir du Shérif contre lui-même ou par une autre cause hors de la routine de meurtre déclenche la traînée (seule la routine de meurtre a été lue) ;
- le comportement de la traînée pendant et après une réunion (gouttes figées ou non) ;
- la valeur exacte de la couleur de repli du camouflage (palette index 6, lue seulement par la description).

Poids de réécriture : faible. Un petit objet visuel sans effet de jeu, un message réseau, un minuteur ; la difficulté est seulement de le synchroniser entre appareils.

## Croque-mort (Undertaker) — imposteur (propre à Better Other Roles)

Description : imposteur qui peut **saisir un cadavre proche et le traîner** derrière lui, puis le lâcher plus loin. Il n'a ni délai ni nombre d'usages limité pour cela.

Réglages (`CustomOptionBuilder.cs` 189-191) : « Undertaker » chance ; « Speed Modifier While Dragging » (-100 à 100 %, pas 5, défaut 0 %) ; « Disable Vent While Dragging » (oui par défaut). Aucun réglage de délai : le bouton a un délai de 0 (`Buttons.cs` 129).

Bouton unique (`Buttons.cs` 1893-1939), rangée haute à gauche, touche « ActionQuaternary », sans effet à durée ni délai. Même bouton pour saisir et lâcher (l'icône change) :
- Visible : seulement pour le Croque-mort vivant.
- Utilisable : soit un cadavre est à portée et il n'en traîne aucun (saisir), soit il traîne un cadavre et peut le lâcher à cet endroit ; et il doit pouvoir bouger.
- Choix du cadavre (`PlayerControlPatch.cs` 308-321 ; `Helpers.cs` 545-586) : le cadavre le plus proche dans un rayon de 2/3 d'unité plus 0,1 autour de sa position, depuis un point légèrement décalé, avec les calques joueurs et fantômes, et seulement si les fantômes font les tâches (condition de l'option du jeu) et que la partie n'est pas finie. Le cadavre visé est entouré de la couleur du rôle (rouge d'imposteur) ; une fois saisi, il est entouré de vert.
- Saisir : message réseau fiable avec l'identifiant du joueur mort ; le premier cadavre trouvé pour cet identifiant devient « traîné » (`Roles/Undertaker.cs`, `RpcDragBody` / `DragBody`).
- Lâcher possible seulement si le cadavre traîné est à moins de la distance de signalement du Croque-mort et sans mur ni objet entre les deux (`PlayerControlPatch.cs` 323-336). Lâcher : message réseau fiable avec la position du cadavre ; il est posé là et plus traîné (`RpcDropBody` / `DropBody`).

Pendant qu'il traîne :
- Position du cadavre (`PlayerControlPatch.cs` 338-390) : à chaque pas, derrière le Croque-mort, à 2/3 d'unité dans la direction opposée à sa vitesse, avec de petits décalages selon les huit directions ; s'il y a un mur entre le Croque-mort et cette position, le cadavre est posé sur le Croque-mort. S'il ne bouge pas, le cadavre reste où il est.
- Vitesse (`PlayerControlPatch.cs` 1506-1510) : la vitesse du Croque-mort est multipliée par 1 + réglage / 100 (0 % = inchangée, -100 % = immobile, +100 % = double).
- Évent : interdit tant qu'il traîne, si « Disable Vent While Dragging » est actif (`Patches/UsablesPatch.cs`, patch sur l'utilisation d'un évent). Sans l'option, il peut entrer dans un évent (ce qui devient du ressort du reste du code, non lu : le cadavre le suit-il ?).
- Meurtre : impossible. Le ciblage du meurtre est annulé (`PlayerControlPatch.cs` 432-436) et le bouton de meurtre est grisé (`Patches/UpdatePatch.cs`, mise à jour du bouton de meurtre de l'imposteur). Cet état grisé passe avant le masquage par les menottes : un Croque-mort menotté qui traîne garde le bouton grisé au lieu de le masquer.
- Signalement : aucun code lu n'empêche de signaler le cadavre traîné. Quand un joueur signale un cadavre (`PlayerControlPatch.cs` 1185-1193 ; `Helpers.cs` 588-595), le Croque-mort lâche le cadavre à l'endroit où il est, avant l'ouverture de la réunion. Même appel quand un cadavre d'Appât est signalé automatiquement par le tueur (`PlayerControlPatch.cs` 999).
- Mort du Croque-mort : le cadavre est lâché automatiquement par la mise à jour (`PlayerControlPatch.cs` 375-381).
- Attribution : tirage normal des imposteurs, un seul (`RoleAssignmentPatch.cs` 121). Le Voleur qui lui vole le rôle le reprend (`RPC.cs` 1049).

Interactions : bouclier du Médecin et autres sans objet (pas de ciblage de joueur). Menottes de l'Adjoint : le Croque-mort menotté perd son bouton de meurtre et son évent comme les autres imposteurs, voir plus bas.

Non confirmé :
- la distance exacte de saisie en jeu (la valeur 2/3 plus 0,1 vient du code, mais l'effet du décalage de position n'a pas été testé) ;
- si le cadavre traîné est lâché en cas d'ouverture de réunion par le bouton d'urgence (seuls les signalements et le signalement automatique d'Appât ont été vus) ;
- si le cadavre suit le Croque-mort dans un évent quand l'option est désactivée ;
- les sons éventuels de saisie et de lâcher ;
- si l'Ingénieur, le Nettoyeur ou le Vautour peuvent encore agir sur un cadavre traîné ;
- si les cadavres traînés sont affichés au même endroit pour tous les clients (la position est recalculée par chacun à partir de la vitesse locale du Croque-mort, la synchronisation exacte n'a pas été lue) ;
- le sort du cadavre quand le joueur qui le traîne change de rôle.

Poids de réécriture : moyen à élevé. Objet existant (le cadavre) déplacé en continu avec règles de collision, deux messages réseau, un bouton à bascule, une règle de vitesse, interactions avec évents, signalements et morts.

## Éclaireur (Lighter) — équipier

Description : équipier **passif**, sans bouton. Il voit plus loin que les autres quand les lumières sont allumées, un peu moins mal quand elles sont éteintes, et il utilise une lampe torche (le faisceau du mode « cache-cache » du jeu).

Réglages (`CustomOptionBuilder.cs` 301-307) : « Lighter » chance ; « Vision On Lights On » (0,25 à 5, pas 0,25, défaut 1,5, affichée en « x ») ; « Vision On Lights Off » (0,25 à 5, pas 0,25, défaut 0,5) ; « Flashlight Width » (0,1 à 1, pas 0,1, défaut 0,3).

Règles :
- Vision (`Patches/ShipStatusPatch.cs`, calcul du rayon de lumière) : le rayon de l'Éclaireur est interpolé entre « maximum du jeu × vision lumières éteintes » et « maximum du jeu × vision lumières allumées » selon l'état de la panne de lumière (interrupteur du système électrique) ; il n'utilise pas le réglage de vision des équipiers (déduit de l'absence du facteur dans cette branche) ; un joueur qui a la vision d'imposteur n'entre pas dans cette branche. Sans panne, il a donc 1,5 fois le rayon maximal par défaut.
- Lampe torche (`PlayerControlPatch.cs` 1531-1556) : seul l'Éclaireur vivant a la lampe (vérification locale) ; la largeur vient de « Flashlight Width ». Hors mode cache-cache, tous les autres joueurs n'ont pas de lampe. Elle suit l'entrée du joueur (souris ou joystick, `SetFlashlightInputMethod`).
- Lunettes de soleil : le rayon est multiplié par 1 moins 0,1 fois la valeur du modificateur, même pour l'Éclaireur (le calcul s'applique après la branche de l'Éclaireur).
- Panne de lumière du Farceur (Trickster) : n'a **pas** d'effet sur l'Éclaireur d'après l'ordre des branches (sa vision ne dépend que de l'interrupteur électrique) ; à confirmer en jeu.
- Mort : plus de lampe ni de vision spéciale (le fantôme voit normalement).
- Attribution : tirage normal des équipiers, un seul (`RoleAssignmentPatch.cs` 138). État remis à zéro à chaque partie (`Roles/Lighter.cs`, `clearAndReload` : les valeurs de secours 2, 0,75 et 0,75 sont remplacées par les options).

Non confirmé :
- si le rayon calculé sert encore avec la lampe, ou si la lampe remplace entièrement le cercle de vision (le code de la lampe est dans le jeu, non lu) ;
- le rendu exact d'une largeur de faisceau de 0,1 à 1 ;
- l'effet de l'Éclaireur sur les caméras, les signes vitaux ou la table d'administration ;
- l'effet sur un Éclaireur devenu fantôme dans les modes particuliers ;
- les valeurs « minimum du jeu » et « maximum du jeu » (constantes du jeu non lues).

Poids de réécriture : moyen. Pas de bouton, pas de réseau, mais le changement du cône de lumière touche le rendu et la vision, difficile à rendre à l'identique sur Android.

## Adjoint (Deputy) — équipier, lié au Shérif

Description : l'Adjoint **menotte** un joueur à proximité. Le joueur menotté ne remarque rien tant qu'il n'essaie pas d'utiliser un bouton ; alors, pendant un certain temps, il ne peut plus utiliser ses boutons d'action, de meurtre, d'évent ni de signalement. Si le Shérif disparaît, l'Adjoint peut devenir Shérif.

Attribution (`Patches/RoleAssignmentPatch.cs` 177-199, 252-311) :
- L'Adjoint n'existe **que s'il y a un Shérif** : il est attribué après le Shérif (« rôle dépendant »). L'option qui le contrôle est rangée sous le Shérif : « Sheriff Has A Deputy » (chance 0 à 100 %, pas 10, défaut 0).
- Chance à 100 % : l'Adjoint est forcé si le Shérif existe et qu'il reste des places équipiers. De 10 à 90 % : il entre dans le tirage des équipiers avec cette chance. Si la chance de l'Adjoint est supérieure à 0 et celle du Shérif inférieure à 100 %, le Shérif lui-même passe par le tirage « dépendant » (lignes 191-194, 256-289).
- Un seul Adjoint. Un joueur ne peut avoir les deux rôles.

Réglages (`CustomOptionBuilder.cs` 289-299) : « Sheriff Has A Deputy » chance ; « Deputy Number Of Handcuffs » (1 à 10, pas 1, défaut 3) ; « Handcuff Cooldown » (10 à 60 s, pas 2,5, défaut 30 s, d'après l'aide à délai) ; « Handcuff Duration » (5 à 60 s, pas 2,5, défaut 15 s) ; « Sheriff And Deputy Know Each Other » (oui) ; « Deputy Gets Promoted To Sheriff » (trois choix, voir plus bas, défaut le premier) ; « Deputy Keeps Handcuffs When Promoted » (oui, n'apparaît que si la promotion n'est pas coupée).

Bouton (`Buttons.cs` 423-454), rangée basse à droite, touche « ActionQuaternary », un compteur « menottes restantes » affiché au-dessus :
- Visible : pour l'Adjoint vivant ; ou pour le Shérif vivant qui est un ancien Adjoint si « Keeps Handcuffs » est actif.
- Utilisable : une cible à portée (le joueur vivant le plus proche dans la distance de meurtre du lobby avec ligne de vue, hors joueurs dans un évent ; `PlayerControlPatch.cs` 28-56, 167-172, couleur de contour = couleur du Shérif), au moins une menotte restante, et pouvoir bouger. Aucune restriction de camp : n'importe quel joueur vivant, y compris imposteur ou autre Adjoint (déduit, pas de liste d'exclus).
- Effet : message réseau fiable avec l'identifiant de la cible (`RPC.cs` 626-630 et 1294-1296) ; le nombre de menottes diminue de 1 chez tous ; la cible est ajoutée à la liste des « menottés en attente ». Le délai repart au maximum et le son « deputyHandcuff » est joué chez l'Adjoint.
- Après une réunion, le délai repart au maximum (`Buttons.cs` 443).

Ce que font les menottes (en deux temps) :
1. **Menottes posées, non remarquées** : la cible est dans la liste d'attente chez tous les clients ; rien ne change à l'écran. La liste n'est pas remise à zéro par une réunion (aucune remise à zéro vue).
2. **Déclenchement** : dès que le menotté clique un bouton de rôle personnalisé (le clic est remplacé, `Objects/CustomButton.cs`), le bouton de meurtre (`Patches/KillButtonPatches.cs`), le bouton d'évent ou le bouton de signalement (`Patches/UsablesPatch.cs`), l'action n'a pas lieu et les menottes « s'activent » (`Roles/Deputy.cs`, `setHandcuffedKnows`) : la cible quitte la liste d'attente et sa durée (« Handcuff Duration ») est enregistrée ; un message « menottes remarquées » est envoyé aux autres (`RPC.cs` 1099-1121, destiné surtout aux fantômes).
3. **Pendant la durée** (`Buttons.cs` 211-259 ; `Patches/UpdatePatch.cs`) : tous les boutons personnalisés du joueur sont masqués et remplacés par un bouton à l'image de menottes avec un compte à rebours en vert (leurs vrais minuteurs continuent de tourner derrière) ; le bouton de meurtre (si le rôle en a un), le bouton d'évent (si le rôle peut aller dans un évent) et le bouton de signalement sont masqués et remplacés de la même façon. Le minuteur est décompté à chaque image (`UpdatePatch.cs`, `timerUpdate`). À zéro (`PlayerControlPatch.cs` 392-409), les boutons reviennent et un message « menottes finies » est envoyé.
- Ce qui n'est **pas** bloqué d'après le code lu : tâches et consoles, bouton d'urgence, sabotage, déplacement, vote. Le bouton « Utiliser » n'est masqué qu'en réunion.
- Qui sait : le joueur menotté voit ses boutons changer ; l'Adjoint n'a pas d'indication visible dans le code lu ; les fantômes reçoivent l'information (règle des informations de fantômes).

Promotion en Shérif (`PlayerControlPatch.cs` 174-185 ; `ExileControllerPatch.cs` 218-222 ; `RPC.cs` 632-638 ; `Roles/Sheriff.cs`, `replaceCurrentSheriff`) :
- Trois choix : « Off » (pas de promotion), « On (Immediately) », « On (After Meeting) » (`Options/CustomOptionEnums.cs`, lu sur le web).
- Condition : l'Adjoint est vivant et le Shérif est absent, mort ou déconnecté. Contrôle fait sur le client de l'Adjoint. En mode immédiat, à chaque pas de la mise à jour ; en mode « après réunion », seulement à la fin d'une réunion.
- Effet : l'Adjoint devient Shérif, avec le délai de meurtre du Shérif rechargé depuis l'option ; il garde son compteur de menottes et les menottes en attente (pas de remise à zéro, `RPC.cs` 638 en commentaire) ; l'ancien Adjoint est mémorisé pour que le bouton de menottes soit conservé selon l'option. Il peut alors utiliser le bouton de meurtre du Shérif et, si « Keeps Handcuffs » est actif, le bouton de menottes (sa cible est celle du Shérif).
- Sans « Keeps Handcuffs », le bouton de menottes disparaît à la promotion.

Autres règles :
- « Sheriff And Deputy Know Each Other » : avec noms masqués, le Shérif et l'Adjoint voient le nom l'un de l'autre (`Helpers.cs` 294).
- Devin : l'Adjoint n'est pas proposé dans la liste de devinette si l'Adjoint ou le Shérif a une chance de 0 (`Patches/MeetingPatch.cs` 435).
- Menottes sur un imposteur : bouton de meurtre et d'évent masqués ; menottes sur le Croque-mort qui traîne : voir le Croque-mort.

Pièges relevés dans le code :
- Si un joueur déjà menotté (durée en cours) est menotté de nouveau, l'ajout dans le tableau des durées lève une erreur (`Roles/Deputy.cs`, `setHandcuffedKnows`) ; la menotte est quand même comptée (une charge perdue). À ne pas reproduire.
- Avec « Deputy Keeps Handcuffs When Promoted », l'ancien Adjoint utilise la cible du Shérif ; le code des deux ciblages est dupliqué.

Non confirmé :
- l'état du délai au début de la partie (aucun délai de départ vu) ;
- ce que voient exactement les fantômes (icône, texte) pour les menottes ;
- ce qui arrive aux menottes en attente quand l'Adjoint meurt ou change de rôle (le tableau des menottes n'est remis à zéro qu'au démarrage de la partie dans le code lu) ;
- si les menottes en cours se décomptent pendant une réunion ;
- le comportement du bouton du Maire, du Détective et d'autres boutons spécialisés (tous sont des boutons personnalisés, donc masqués d'après le principe, mais seuls quelques cas ont été vus) ;
- le texte d'information à l'Adjoint à l'ouverture de partie ;
- l'état d'un joueur menotté qui devient fantôme ;
- les couleurs de l'icône de menottes (images `DeputyHandcuffButton` et `DeputyHandcuffed`).

Poids de réécriture : élevé. Remplacement de tous les boutons d'un joueur par des boutons factices, état de menotte en deux temps synchronisé, lien de dépendance au Shérif dans l'attribution, promotion avec transfert d'état.

## Devin gentil (Nice Guesser) — équipier

Le Devin gentil et le Devin maléfique forment un seul rôle « Devin » dans Better Other Roles ; **toutes les règles de tir sont décrites dans la section « Devin (Guesser) » plus haut**. Seul ce qui concerne le Devin gentil est repris ici.

Particularités du Devin gentil :
- Camp : équipier, avec tâches réelles. Aucun bouton de meurtre : sa seule arme est la devinette en réunion.
- Attribution (`RoleAssignmentPatch.cs` 177-188, 254-301, 316-332) : tirage « est-il imposteur » contre « Chance That The Guesser Is An Impostor » ; s'il perd, le Devin du lot est gentil. Il utilise une place d'équipier et le tirage « dépendant » avec les chances « Both Guesser Spawn Rate ». Le Devin gentil et le Devin maléfique peuvent exister ensemble selon ce réglage.
- Réglages propres : aucun. Il partage tous les réglages du Devin : « Guesser Number Of Shots » (1 à 15, pas 1, défaut 2), « Guesser Can Shoot Multiple Times Per Meeting » (non), « Guesses Ignore The Medic Shield » (oui), « Both Guesser Spawn Rate », « Guesser Can't Guess Snitch When Tasks Completed » (oui) ; **sauf** « Evil Guesser Can Guess The Spy » qui ne vaut que pour le maléfique (`MeetingPatch.cs` 425).
- Qui peut-il viser : tout joueur vivant sauf lui-même, sans distinction de camp, y compris ses coéquipiers et les imposteurs. Dans la liste de rôles, il ne peut pas choisir « Nice Guesser » (son propre rôle) mais peut choisir « Evil Guesser » (`MeetingPatch.cs` 423-426). L'Espion est toujours proposé au Devin gentil (même quand l'option du maléfique est « non »).
- Si la devinette est fausse : le Devin gentil meurt, comme le maléfique ; le tir est consommé (`MeetingPatch.cs` 487 ; `Roles/Guesser.cs` 28-42).
- Nombre de tirs : compteur séparé de celui du maléfique, démarré à « Guesser Number Of Shots » pour chacun (`Roles/Guesser.cs` 12-13, 44-50). Le total de chaque camp est donc indépendant.
- Un tir par réunion par défaut, plusieurs seulement avec l'option et si le tir est juste (`MeetingPatch.cs` 492-495).
- Voleur : le Voleur qui devine juste peut voler le rôle seulement avec l'option « Thief Can Guess To Steal A Role (If Guesser) » (non par défaut) ; ceci concerne le Voleur comme tireur, pas le Devin gentil.

Non confirmé (en plus de la liste de la section Devin) :
- si le Devin gentil qui devine juste un équipier subit une pénalité (aucune pénalité vue dans le code lu) ;
- si le Devin gentil compte comme « équipier » pour les victoires (rien de spécial vu) ;
- si le texte du rôle affiche le nombre de tirs restants.

Poids de réécriture : (déjà estimé avec le Devin maléfique) l'interface de devinette en réunion est la partie lourde ; la version gentille ne rajoute qu'un compteur séparé et un tirage de camp.

## Poseur de bombe (Bomber) — imposteur

Différence avec le Sticky Bomber (Bombe collante, rôle distinct) : le Poseur de bombe pose une bombe **au sol**, à effet de zone, visible de tous après un petit délai et désamorçable par n'importe qui à proximité ; le Sticky Bomber colle une bombe **sur un joueur** (qui peut la passer à un autre) et ne concerne que le porteur. On ne relève ici que le Poseur de bombe.

Description : imposteur qui pose une bombe à sa position. Après un délai d'activation elle devient visible et sonore pour tous ; après un délai de mèche, elle explose et tue tous les joueurs dans le rayon. N'importe quel joueur proche peut la désamorcer en maintenant un bouton.

Réglages (`CustomOptionBuilder.cs` 175-187) : « Bomber » chance ; « Bomb Destruction Time » (2,5 à 120 s, pas 2,5, défaut 20 s) ; « Bomb Destruction Range » (5 à 150, pas 5, défaut 50, affiché en « x ») ; « Bomb Hear Range » (5 à 150, pas 5, défaut 60) ; « Bomb Defuse Duration » (0,5 à 30 s, pas 0,5, défaut 3 s) ; « Bomb Cooldown » (2,5 à 30 s, pas 2,5, défaut 15 s) ; « Bomb Is Active After » (0,5 à 15 s, pas 0,5, défaut 3 s). Les deux rayons sont **divisés par 10** à la lecture (`Roles/Bomber.cs`, `clearAndReload`) : rayon d'explosion par défaut 5 unités, portée d'écoute par défaut 6 unités.

Attribution : un seul, tirage normal des imposteurs (`RoleAssignmentPatch.cs` 120). Aucun couple interdit (`CustomOptionBuilder.cs` 14-22). Le Voleur qui lui vole le rôle la reprend (`RPC.cs` 1060). Il a aussi son bouton de meurtre normal.

Bouton « poser » (`Buttons.cs` 1748-1782), rangée haute à gauche, touche « ActionQuaternary », effet de durée « délai de mèche + délai d'activation » (`Buttons.cs` 173) :
- Visible : seulement pour le Poseur de bombe vivant.
- Utilisable : s'il peut bouger et qu'aucune bombe n'est déjà posée. Une seule bombe à la fois.
- Effet : si le test de blocage est passé (`Helpers.cs` 395-456 avec le poseur pour tueur et pour cible, sans animation de bouclier : bloqué seulement si le Poseur est « aveuglé » par le Poursuivant ; ce test consomme le tir à blanc), un message réseau fiable envoie la position (x, y) ; la bombe est créée chez tous (`RPC.cs` 1157-1163) ; le son « trapperTrap » est joué chez le poseur.
- Après le clic, le délai repart au maximum et l'indicateur « bombe posée » reste vrai jusqu'à la fin de la bombe.

Déroulé de la bombe (`Objects/Bomb.cs`, lu sur le web) :
1. À la pose, l'objet existe mais est inactif chez tous ; seul le client du poseur affiche l'image de la bombe (300 pixels par unité) tout de suite.
2. Après « Bomb Is Active After » : la bombe et son fond deviennent visibles pour tous, la bombe est « active » (désamorçable) et le son de mèche (« bombFuseBurning ») démarre à la position de pose, portée = « Bomb Hear Range », pour la durée de la mèche. Le fond tourne à 50 degrés par seconde et passe de blanc à rouge au fil de la mèche ; sa taille dépend de la portée d'écoute.
3. Après « Bomb Destruction Time » (donc délai d'activation + délai de mèche après la pose) : explosion, si la bombe existe encore.
- Explosion (`explode`) : exécutée **chez chaque client**, qui ne teste que **son propre joueur** : s'il est vivant et à moins de « Bomb Destruction Range » (distance à la position visuelle, pas à la position physique), un meurtre est tenté avec le poseur comme tueur, sans animation de mort, en ignorant le tir à blanc et le fait que le tueur soit mort (`Helpers.cs` 458-472). La cause de mort est « Bomb » avec le poseur comme tueur (message d'information partagé aux fantômes). Le son « bombExplosion » est joué à la position de la bombe (portée = « Bomb Hear Range ») chez tout le monde, qu'il soit dans le rayon ou non. La bombe est ensuite effacée.
- Qui meurt : tout joueur vivant dans le rayon, sans exception visible dans le code lu : **le poseur lui-même et les autres imposteurs meurent aussi s'ils sont dans le rayon** (aucun test d'exclusion). Les protections habituelles du test de meurtre s'appliquent : bouclier du Médecin, bouclier du Maître du temps, bouclier du premier meurtre, enfant Mini non grandi : le joueur protégé survit (avec l'animation de bouclier par défaut). Amoureux : voir le test de mort lié (même routine que les meurtres normaux, non relue en détail). La bombe tue même si le poseur est déjà mort.
- Désamorçage (`Buttons.cs` 1784-1820 ; `Bomb.cs`, mise à jour ; `RPC.cs` 1165-1172) : tant que la bombe est active, tout joueur vivant dont la position physique est à moins de **1 unité** de la bombe voit un bouton « désamorcer » (touche personnalisée « ActionDefuseBomb », au-dessus des autres boutons). Il faut **maintenir** : durée « Bomb Defuse Duration ». S'il s'éloigne ou perd la zone, l'effet est annulé. Aucune restriction de camp (équipier, imposteur ou neutre ; le poseur lui-même aussi). À la fin : message réseau fiable ; chez tous la bombe est effacée, le son « bombDefused » est joué à sa position (portée = portée d'écoute), l'état « bombe posée » est remis à zéro et le délai du bouton du poseur repart au maximum.
- Réunion : si une réunion s'ouvre, la bombe est effacée (`Bomb.cs`, mise à jour ; effacée par `Roles/Bomber.cs`, `clearBomb`), donc aucune explosion pendant ou juste après une réunion.
- Mort du poseur avant l'explosion : la bombe explose quand même (le poseur n'a pas besoin d'être vivant).
- Changement de rôle ou fin de partie : `clearAndReload` efface la bombe sans arrêter le son de mèche si l'appel est fait avec l'indicateur à faux.
- Qui voit / entend : image et fond visibles de tous après le délai d'activation, avant cela uniquement par le poseur ; son de mèche et d'explosion audibles dans la portée d'écoute ; son de désamorçage dans la même portée.

Pièges relevés dans le code :
- Si le test de blocage à la pose renvoie « tir à blanc », la bombe n'est pas créée mais l'indicateur « bombe posée » passe quand même à vrai (`Buttons.cs` 1751-1766) ; il n'est remis à zéro que par la fin d'une bombe (explosion ou désamorçage) ou par `clearAndReload`, et l'effacement de réunion ne se fait que si une bombe existe : le poseur pourrait donc rester sans pouvoir poser (déduit, à vérifier en jeu). À ne pas reproduire.
- Au début de la réunion, la mise à jour de la bombe continue après l'effacement et lit la bombe effacée : erreur possible (lecture sur un objet nul) selon le code (`Bomb.cs`, mise à jour). À corriger dans la réécriture.
- La distance d'explosion utilise la position visuelle, la distance de désamorçage la position physique ; les deux peuvent différer légèrement.

Non confirmé :
- l'interaction exacte entre le délai du bouton (au maximum au clic, 15 s par défaut) et la durée d'effet du bouton (23 s par défaut) : le délai de pose suivant démarre-t-il à la pose ou à la fin de la bombe ? ;
- le délai de départ du bouton au début de la partie (aucun délai de départ spécial vu, contrairement au Vampire ou au Ninja) ;
- si les sons de tic « bombTick » (présent dans les ressources) sont utilisés ;
- si le test de meurtre est appliqué à un joueur dans un évent ou une zone spéciale ;
- comment les morts par la bombe sont affichées dans la liste de fin de partie (cause « Bomb » et tueur : seulement l'envoi vu) ;
- comment la bombe se comporte quand deux Poseurs existent (un seul est possible par partie) ;
- l'effet exact de l'explosion sur les Amoureux (voir la section Amoureux) et sur le Sanglant (une victime Sanglante de la bombe fait laisser une traînée au poseur, déduit) ;
- les images de l'explosion (l'explosion elle-même n'a pas d'animation vue).

Poids de réécriture : élevé. Objet de carte synchronisé, sons positionnels avec portée, explosion calculée par chaque client sur son propre joueur, bouton de désamorçage à maintenir avec zone, effacement à l'ouverture de réunion.

# Lot 6 du mod : Sticky Bomber, Nettoyeur, Camoufleur, Mouchard, Anti-téléportation

Relevé le 4 décembre 2026 dans **EnoPM/BetterOtherRoles, branche `main`**, par un agent, non relu par Claude. **Source : uniquement la copie locale partielle déjà sur le disque** (`Buttons.cs`, `Helpers.cs`, `RPC.cs`, `Options/CustomOptionBuilder.cs`, `Options/CustomOptionHelpers.cs`, `Patches/PlayerControlPatch.cs`, `Patches/MeetingPatch.cs`, `Patches/ExileControllerPatch.cs`, `Patches/RoleAssignmentPatch.cs`, `Patches/EndGamePatch.cs`) ; rien n'a été téléchargé. Les classes des rôles (`Roles/StickyBomber.cs`, `Roles/Cleaner.cs`, `Roles/Camouflager.cs`, `Roles/Snitch.cs`, `Modifiers/AntiTeleport.cs`…), les listes de choix (`Options/CustomOptionEnums.cs`) et les patchs d'interface, de carte et de mise à jour (`Patches/UpdatePatch.cs`, `Patches/MapBehaviourPatch.cs`, `UI/UIManager`) **ne sont pas sur le disque** : ce qui en dépend est marqué « déduit », « de mémoire, non vérifié » ou rangé dans « Non confirmé ». Les numéros de ligne renvoient à la copie locale (fichiers nommés `Patches_PlayerControlPatch.cs` etc.). **Les cinq rôles existent dans les sources** ; le Sticky Bomber s'appelle `StickyBomber` (« Sticky Bomber » dans les options), rôle propre à Better Other Roles. Réglages types (`Options/CustomOptionHelpers.cs` 14-38) : chance 0 à 100 % par pas de 10, défaut 0 ; quantité 1 à 15, défaut 1 ; délai 10 à 60 s par pas de 2,5, défaut 30 s ; durée 1 à 30 s par pas de 0,5, défaut 10 s ; durée d'application 0 à 10 s par pas de 1, défaut 1 s. Dans les listes : « min à max, pas, défaut ». On ne copie pas le code (GPL-3.0).

Rappel commun (`Helpers.cs` 395-472) : la plupart des actions « hostiles » passent par le **test de meurtre** de Better Other Roles. Il échoue si la partie est finie, si le « tueur » est mort ou déconnecté (sauf option contraire), si la cible est morte ou déconnectée, si la cible a le bouclier du premier meurtre, le bouclier du Médecin (avec un éclair « tentative sur un joueur protégé » si l'animation est demandée), le bouclier du Maître du temps, ou si c'est un Mini enfant ; un tir à blanc du Poursuivant est consommé et renvoie « à blanc ». Le ciblage standard (`PlayerControlPatch.cs` 28-56) prend le joueur vivant le plus proche dans la distance de meurtre du lobby, avec ligne de vue, en excluant ou non les joueurs dans un évent.

## Sticky Bomber (StickyBomber) — imposteur (propre à Better Other Roles)

Description : imposteur qui **colle une bombe à retardement sur un joueur**. Après un court délai, le porteur peut la **passer** à un autre joueur proche. Quand le minuteur arrive à zéro, ou dès qu'une réunion est ouverte par un signalement, la bombe explose et **tue le porteur du moment** (un seul mort). Différent du Poseur de bombe (bombe au sol, zone, désamorçable).

Camp et victoire : imposteurs, victoire normale des imposteurs. Un seul par partie, tirage normal des imposteurs (`RoleAssignmentPatch.cs` 122). Aucun couple interdit (`CustomOptionBuilder.cs` 14-22).

Réglages (`CustomOptionBuilder.cs` 193-203) :
- « Sticky Bomber » chance ;
- « Sticky Bomb Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ;
- « Sticky Bomb First Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) : délai au tout début de partie (`Buttons.cs` 93-101) ;
- « Sticky Bomb First Delay » (0 à 20 s, pas 1, défaut 5 s) et « Sticky Bomb Other Delay » (0 à 20 s, pas 1, défaut 5 s) : délai pendant lequel le porteur ne peut pas encore passer la bombe, pour le premier porteur et pour les suivants (déduit des noms ; l'application est dans la classe non lue) ;
- « Sticky Bomb Timer » (5 à 60 s, pas 2,5, défaut 30 s) : temps avant l'explosion ;
- « Display Remaining Time » (oui) : affichage du temps restant au porteur (déduit) ;
- « Sticky Bomber Can Receive His Own Bomb » (non) ;
- « Shielded Players Can Receive Bomb » (non) ;
- « Has Kill Button » (**non par défaut**) : le Sticky Bomber n'a pas de bouton de meurtre normal sauf avec cette option (déduit du nom ; le masquage est dans un fichier non lu) ;
- « Trigger Both Cooldown » (non, visible seulement avec le bouton de meurtre).

Bouton « Stick Bomb » (`Buttons.cs` 1941-1977), rangée haute à gauche, touche « ActionQuaternary », effet de durée = « Sticky Bomb Timer » (le compte à rebours s'affiche sur le bouton) :
- Visible : Sticky Bomber vivant.
- Utilisable : il peut bouger, une cible est à portée, et **aucune bombe n'est déjà posée** (une seule à la fois dans toute la partie).
- Cible (`PlayerControlPatch.cs` 237-253) : ciblage standard, **joueurs dans un évent compris**, contour à la couleur du rôle. Par défaut seulement les non-imposteurs (et ni l'Espion ni un Chacal/Acolyte ancien imposteur) ; tout le monde s'il y a un Espion et l'option « les imposteurs peuvent tuer n'importe qui ».
- Clic : test de meurtre, en ignorant les boucliers si « Shielded Players Can Receive Bomb » est actif (ce qui ignore aussi le bouclier du premier meurtre et celui du Maître du temps). Réussite : message réseau « donner la bombe » à tous, son « trapperTrap », l'effet démarre et une routine de la classe gère la bombe (`CoCreateBomb`, non lue). Échec ou tir à blanc : pas d'effet, le bouton se recharge en 0,5 s.
- Fin de l'effet ou réunion : délai au maximum.
- Joueur Mini : délai multiplié par 2 (enfant) ou 0,66 (adulte) (`PlayerControlPatch.cs` 1040).

Bouton « Give bomb » du porteur (`Buttons.cs` 2003-2043), touche personnalisée « ActionTransferBomb », placé du côté gauche (bouton « miroir »), recharge 1 s, sans délai au départ :
- Visible : seulement pour le porteur vivant, **une fois son délai écoulé** (`RemainingDelay` à zéro).
- Cible (`PlayerControlPatch.cs` 255-262) : le joueur vivant le plus proche, **n'importe qui** (imposteurs et Sticky Bomber compris, joueurs dans un évent compris).
- Clic : test de meurtre avec le **Sticky Bomber comme tueur**, sans animation de bouclier, boucliers ignorés selon la même option. Si la cible est le Sticky Bomber et qu'il ne peut pas recevoir sa bombe, **la bombe explose sur le porteur** (mort sans animation, cause « StickyBomb », tueur le Sticky Bomber, information partagée aux fantômes) puis est retirée. Sinon la bombe passe à la cible (son « trapperTrap » chez le donneur, bouton rechargé en 0,5 s).

Déroulé et affichage :
- Minuteurs (`PlayerControlPatch.cs` 748-770) : le délai et le temps restant sont décomptés **chez chaque client** à chaque pas fixe. Le porteur voit un panneau « bombe collée » avec le temps restant, seulement après son délai (`UIManager.StickyBombPanel`, non lu). Pendant le délai, le porteur n'a ni panneau ni bouton : **il ne sait pas qu'il porte la bombe** (déduit).
- Ce que voient les autres : rien dans le code lu (pas d'icône sur le porteur). Le Sticky Bomber voit le compte à rebours sur son bouton.
- Explosion au minuteur : dans la routine `CoCreateBomb` (non lue). Déduit : exécutée chez le Sticky Bomber, tue le porteur du moment.
- **Explosion à l'ouverture d'une réunion** (`Helpers.cs` 130-143, appelée au signalement d'un corps `PlayerControlPatch.cs` 1185-1193 et au signalement automatique de l'Appât `PlayerControlPatch.cs` 1000) : chez le joueur qui signale, test de meurtre puis meurtre du porteur avec le Sticky Bomber pour tueur, sans animation ; cause « StickyBomb » ; la bombe est retirée dans tous les cas. Cela vaut aussi pendant le délai du porteur. Le bouton d'urgence du jeu passe par la même commande de signalement (fonctionnement du jeu de base, non vérifié ici). Ce test-là **ne tient pas compte** de l'option « boucliers » : un porteur protégé par le Médecin survit à l'explosion de réunion.
- Réunion à distance du Maire (`Buttons.cs` 1683-1694) : seule la morsure du Vampire est traitée, **pas la bombe collante** (ni le lâcher du Croque-mort) ; la bombe survit donc à une réunion du Maire (incohérence du code).
- Mort du Sticky Bomber : le test de meurtre échoue quand le tueur est mort, donc **plus d'explosion de réunion et plus de passage possible** si le Sticky Bomber est mort (déduit de `Helpers.cs` 402) ; le cas de l'explosion au minuteur est inconnu.
- Mort du porteur par une autre cause, déconnexion du porteur : non traité dans le code lu.
- « Trigger Both Cooldown » (`PlayerControlPatch.cs` 1338-1344) : après un meurtre normal du Sticky Bomber, le bouton de bombe repart au maximum. L'inverse (la bombe recharge-t-elle le meurtre ?) est dans la classe non lue.
- Changements de rôle : le Voleur qui le vole devient Sticky Bomber (`RPC.cs` 1050) ; l'Effaceur remet le rôle à zéro (`RPC.cs` 721).

Interactions avec nos rôles :
- Médecin : par défaut le bouclier empêche de coller et de passer la bombe ; l'explosion de réunion reste bloquée par le bouclier même avec l'option.
- Appât : le signalement automatique fait exploser la bombe. Mort par la bombe : passe par la routine de meurtre, donc déclenche Appât, Sanglant, Amoureux, flash du Voyant, âmes du Médium (déduit).
- Détective et Médecin (signalement) : le tueur est le Sticky Bomber.
- Croque-mort, Ninja et autres imposteurs : peuvent recevoir la bombe d'un porteur.
- Mini enfant : ne peut ni recevoir ni se faire coller la bombe.
- Adjoint : un porteur menotté ne peut pas cliquer « Give bomb » (bouton personnalisé remplacé).

Pièges relevés dans le code :
- L'explosion de réunion et l'explosion par « renvoi au Sticky Bomber » enregistrent la cause de mort même si le meurtre a échoué (bouclier).
- Le passage de bombe utilise le test de meurtre du Sticky Bomber : un tir à blanc du Poursuivant posé sur le Sticky Bomber est consommé par le porteur qui passe la bombe.

Non confirmé : tout ce qui est dans la classe (`GiveBomb`, `CoCreateBomb`, délai appliqué au nouveau porteur, explosion au minuteur et son chez qui elle s'exécute, son et image de l'explosion) ; l'effet exact de « Display Remaining Time » ; le masquage du bouton de meurtre ; ce qui se passe si le porteur se déconnecte ou meurt autrement ; si les autres joueurs voient quoi que ce soit.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `Helpers.cs`, `Patches_PlayerControlPatch.cs`, `RPC.cs`, `Patches_RoleAssignmentPatch.cs`.

Poids de réécriture : moyen à élevé. Deux boutons, un état « porteur + minuteur » synchronisé, un panneau d'interface, explosion au minuteur et à la réunion.

### Pour notre mod

À reprendre : `Features/Roles/Bomber` (son et image d'explosion de `BomberState.CoExplosion`, cause de mort `DeathCause.Exploded`, décision déjà prise pour la bombe : pas d'Appât ni de traînée du Sanglant, `BomberState.KilledByBomb`) ; le ciblage et le contour d'un bouton de joueur (Morphling, Ninja) ; la mise en place des boutons en bas à droite (le « Give bomb » d'origine est à gauche : à déplacer).

Questions à poser à l'utilisateur :
- La mort par bombe collante compte-t-elle comme la bombe du Poseur pour l'Appât et le Sanglant (pas de déclenchement) ?
- Le porteur doit-il savoir qu'il a la bombe dès le départ, ou seulement après le délai comme dans l'original ? Les autres voient-ils la bombe sur lui ?
- Explosion à **toute** réunion (urgence et Maire compris) ou seulement au signalement ? Le bouclier du Médecin protège-t-il à l'explosion ?
- Bouton de meurtre normal en plus (défaut d'origine : non) ?
- Images : bouton « coller la bombe », bouton « passer la bombe », icône ou panneau du porteur (on peut reprendre l'image de bombe du Poseur).
- Petit comité : à 4-6 joueurs, chaque réunion par signalement tue le porteur ; la bombe devient un second meurtre par round difficile à éviter. À limiter (délai de départ, une seule bombe par round ?).

## Nettoyeur (Cleaner) — imposteur

Description : imposteur qui peut **faire disparaître un cadavre** proche. Son bouton de nettoyage partage le délai de son bouton de meurtre.

Camp et victoire : imposteurs. Un seul, tirage normal (`RoleAssignmentPatch.cs` 115). **Ne peut pas exister avec le Vautour** (couple interdit, `CustomOptionBuilder.cs` 20-21).

Réglages (`CustomOptionBuilder.cs` 134-135) : « Cleaner » chance ; « Cleaner Cooldown » (10 à 60 s, pas 2,5, défaut 30 s).

Bouton « nettoyer » (`Buttons.cs` 1121-1156), rangée haute à gauche, touche « ActionQuaternary », sans effet de durée, illimité :
- Visible : Nettoyeur vivant.
- Utilisable : le bouton de signalement du jeu est actif (donc un corps signalable est à portée) et il peut bouger.
- Clic : cherche les cadavres dans un cercle de rayon « distance de signalement » autour de lui ; prend le premier corps non signalé, à portée, sans mur entre lui et le corps. Message réseau fiable à tous (`RPC.cs` 479-497) : tous les objets cadavres de ce joueur sont détruits ; le Médium note le mort comme « nettoyé ». Son « cleanerClean ».
- Délai partagé : après un nettoyage, le délai du bouton **et le délai de meurtre** repartent au maximum (« Cleaner Cooldown ») ; après un meurtre, le bouton de nettoyage prend la valeur du délai de meurtre (`PlayerControlPatch.cs` 1330-1332). Mini : multiplicateur 2 ou 0,66 (`PlayerControlPatch.cs` 1036).
- Après une réunion : délai au maximum.

Ce que voient les autres : le corps disparaît chez tous, sans animation dans le code lu. Personne n'est prévenu.

Interactions avec nos rôles :
- Vautour : même message réseau que le repas du Vautour (le compteur ne monte que si c'est le Vautour qui mange) ; les deux rôles ne coexistent pas.
- Médium : le mort reste interrogeable, marqué « nettoyé » (contenu du message non lu).
- Traqueur (flèches vers les corps) et Voyant (âmes) : ils gardent la position de la mort, pas celle du corps ; un corps nettoyé laisse donc encore une flèche ou une âme (déduit de `PlayerControlPatch.cs` 1303-1306).
- Appât : si le Nettoyeur tue un Appât, le signalement automatique part quand même après le délai, sur un corps qui peut avoir disparu (non vérifié en jeu).
- Croque-mort : rien n'empêche de nettoyer un corps traîné s'il est à portée (non vérifié).
- Détective et Médecin : plus de corps, donc plus d'indice de signalement.
- Voleur : le vol transfère le rôle (`RPC.cs` 1046) ; Effaceur : remise à zéro (`RPC.cs` 715).

Non confirmé : image et son exacts ; si le Nettoyeur a un réglage d'évent ; comportement sur un corps traîné par le Croque-mort ou caché par la bombe.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `RPC.cs`, `Patches_PlayerControlPatch.cs`, `Patches_RoleAssignmentPatch.cs`.

Poids de réécriture : faible. Un bouton, un message réseau, un délai partagé.

### Pour notre mod

À reprendre : le repas du Vautour (`VultureState.RpcVultureEat`, `VultureState.NearestBody`, `VultureRules.InReach`), en changeant seulement l'auteur et l'absence de compteur ; le contour de corps du Croque-mort (`UndertakerState.NearestBody`) ; `UndertakerState.IsHidden` et les corps cachés par la bombe à exclure.

Questions à poser à l'utilisateur :
- Garder l'interdiction Nettoyeur + Vautour dans la même partie ?
- Délai partagé avec le meurtre (comme l'original) ou délai séparé ?
- Image du bouton (on peut reprendre un élément du jeu, par exemple le seau ou le balai d'une tâche).
- Petit comité : un imposteur qui efface ses corps rend Détective, Médecin et Vautour presque inutiles à peu de joueurs ; ne pas activer le Nettoyeur en même temps que ces rôles ?

## Camoufleur (Camouflager) — imposteur

Description : imposteur qui, pendant un temps, **rend tous les joueurs identiques** : même couleur, sans chapeau, visière, tenue ni animal, et sans nom.

Camp et victoire : imposteurs. Un seul, tirage normal (`RoleAssignmentPatch.cs` 111). Garde son bouton de meurtre.

Réglages (`CustomOptionBuilder.cs` 115-117) : « Camouflager » chance ; « Camouflager Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ; « Camo Duration » (1 à 30 s, pas 0,5, défaut 10 s).

Bouton (`Buttons.cs` 580-604), rangée haute à gauche, touche « ActionQuaternary », effet de durée = « Camo Duration » :
- Visible : Camoufleur vivant. Utilisable : dès qu'il peut bouger (aucune cible).
- Clic : message réseau fiable à tous ; chez chacun, le minuteur de camouflage démarre et **tous les joueurs** (le Camoufleur et les imposteurs compris) prennent l'apparence « vide » : couleur n° 6 de la palette du jeu (noir/gris foncé), aucun accessoire, nom vide (`RPC.cs` 590-596). Son « morphlingMorph » au début et à la fin.
- Fin (`PlayerControlPatch.cs` 892-911) : le minuteur est décompté chez chaque client ; à zéro, l'apparence normale revient (`resetCamouflage`, non lu) ; si le Morphling est encore transformé, il reprend l'apparence copiée. Le délai repart à la fin de l'effet.

Pendant le camouflage :
- Noms : cachés pour tous, y compris entre imposteurs, Amoureux, Shérif/Adjoint (`Helpers.cs` 284-286).
- Bouclier du Médecin et bouclier du premier meurtre : contour masqué (`PlayerControlPatch.cs` 76, 84).
- Mini : taille normale (`PlayerControlPatch.cs` 571).
- Morphling : sa transformation n'est pas appliquée tant que dure le camouflage (`RPC.cs` 586) puis revient.
- Ninja : en fin d'invisibilité il ne reprend pas son apparence si le camouflage est actif (`RPC.cs` 803).
- Caméléon : la transparence est réappliquée à chaque changement d'apparence (`Helpers.cs` 335).
- Sanglant : les gouttes prennent la couleur grise (voir Sanglant).
- Détective (signalement) : l'indice « couleur claire/foncée » vient de l'apparence d'origine du tueur, pas du camouflage.

Réunion : aucune remise à zéro du minuteur vue dans le code lu ; il continue d'être décompté (déduit). Le bouton est remis au délai maximal après la réunion.

Mort du Camoufleur pendant l'effet : rien ne l'arrête dans le code lu (déduit : l'effet va à son terme).

Non confirmé : `resetCamouflage` ; si la réunion coupe le camouflage ; le rendu des traces du Détective pendant l'effet ; la couleur exacte (index 6).

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `RPC.cs`, `Helpers.cs`, `Patches_PlayerControlPatch.cs`, `Patches_RoleAssignmentPatch.cs`.

Poids de réécriture : moyen. Un seul bouton et un message réseau, mais l'apparence de tous les joueurs doit être changée puis restaurée proprement en tenant compte du Morphling, du Ninja, du Caméléon et du Mini.

### Pour notre mod

À reprendre : l'apparence du Morphling (`MorphlingState.RpcMorphlingMorph`, `MorphlingState.ResetLook`, arrêt à la réunion `OnStartMeeting`) ; la ligne d'information en haut (`HudLine`). Il faudra une règle commune « qui décide de l'apparence » entre Morphling, Ninja, Caméléon et Camoufleur.

Questions à poser à l'utilisateur :
- Le camouflage s'arrête-t-il à l'ouverture d'une réunion (comme notre Morphling) ?
- Couleur du camouflage : gris du jeu ? Les noms cachés pour tous, même entre imposteurs ?
- Image du bouton (reprendre un élément du jeu si possible).
- Petit comité : à 4-5 joueurs, le camouflage rend un meurtre devant témoins impossible à attribuer ; c'est fort mais pas cassé.

## Mouchard (Snitch) — équipier

Description : équipier sans bouton. Quand il lui reste peu de tâches, les « méchants » sont prévenus qu'il existe et voient sa progression. Quand il a **fini toutes ses tâches**, il reçoit à chaque réunion la liste des méchants vivants, avec leur rôle et la salle où ils étaient au début de la réunion.

Camp et victoire : équipiers. Un seul, tirage normal (`RoleAssignmentPatch.cs` 146).

Réglages (`CustomOptionBuilder.cs` 364-367) : « Snitch » chance ; « Task Count Where The Snitch Will Be Revealed » (0 à 25, pas 1, défaut 5) ; « Information Mode » (liste de choix non lue ; le code connaît au moins un mode « Map » ; de mémoire, non vérifié : « Chat », « Map », « Chat & Map », défaut le premier) ; « Targets » (deux valeurs vues dans le code : « méchants » = imposteurs et neutres, « tueurs » = imposteurs et neutres tueurs ; défaut le premier, libellés non lus).

Qui est « méchant » (`Helpers.cs` 485-505) : imposteurs et tous les neutres. « Tueur » : imposteurs et neutres sauf Bouffon, Pyromane, Vautour, Avocat, Poursuivant (le Voleur compte donc comme tueur).

Règles :
- Révélation (`PlayerControlPatch.cs` 716-746) : quand le nombre de tâches restantes du Mouchard est inférieur ou égal au réglage, il est « révélé ». Dès lors, chaque joueur concerné par « Targets » voit un texte au-dessus de ses boutons : « Snitch is alive: faites/total », puis « Snitch is dead! » s'il meurt. Ils ne savent pas qui il est (pas de flèche dans Better Other Roles, contrairement à The Other Roles d'origine ; déduit de l'absence de code).
- Salles : à l'ouverture de toute réunion, chaque client envoie la salle où il se trouvait (`MeetingPatch.cs` 672-685 ; `RPC.cs` 1175-1178) ; « open fields » s'il n'est dans aucune salle.
- Information (mode autre que « Map », `MeetingPatch.cs` 742-773) : si le Mouchard est vivant et a **0 tâche restante**, 0,4 s après l'ouverture de la réunion son chat reçoit « Bad alive roles in game » puis une ligne par méchant vivant (selon « Targets ») : rôle et dernière salle. Les fantômes la voient aussi (règle des informations de fantômes).
- Mode « Map » : le Mouchard voit des points sur la carte (`MapBehaviourPatch.herePoints`, non lu) ; un point est retiré quand le joueur correspondant meurt (`PlayerControlPatch.cs` 1384-1390).
- Devin : avec « Guesser Can't Guess Snitch When Tasks Completed » (oui), le rôle Mouchard n'est plus proposé une fois ses tâches finies (`MeetingPatch.cs` 442-446).
- Mort : plus d'information ; le texte « Snitch is dead! » est retiré à la fin de la réunion suivante (`MeetingPatch.cs` 251-254).
- Effaceur : remise à zéro (`RPC.cs` 699). Le Voleur ne peut pas voler ce rôle (absent de la liste de vol).

Interactions avec nos rôles : Bouffon, Pyromane, Vautour, Voleur sont des « méchants » listés en mode « méchants » ; seul le Voleur l'est en mode « tueurs ». Le Morphling et le Camoufleur ne cachent pas le rôle dans la liste. Un méchant tué ou expulsé disparaît de la liste.

Pièges relevés dans le code : le texte de révélation n'est plus mis à jour quand la variable « à mettre à jour » passe à faux après la mort, sauf pendant une réunion ; un Mouchard sans tâche (total 0) n'est jamais traité.

Non confirmé : les libellés exacts des modes et des cibles ; le fonctionnement du mode carte ; si un fantôme Mouchard garde ses tâches ; la position exacte du texte.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Patches_PlayerControlPatch.cs`, `Patches_MeetingPatch.cs`, `RPC.cs`, `Helpers.cs`, `Patches_RoleAssignmentPatch.cs`.

Poids de réécriture : moyen. Pas de bouton, mais un suivi des tâches, un message de salle par joueur à chaque réunion, un texte pour les méchants, un message de chat ; le mode carte est plus lourd.

### Pour notre mod

À reprendre : la ligne d'information en haut (`HudLine`, utilisée par le Vautour et le Morphling) pour le texte des méchants ; les messages de chat en réunion du Médium (`MediumState.Answer`) ; le comptage des tâches utilisé pour les recharges (Trappeur, Échangeur).

Questions à poser à l'utilisateur :
- Mode chat seul, ou aussi des points sur la carte ?
- Cibles : tous les méchants (neutres compris, donc Bouffon et Vautour dénoncés) ou seulement les tueurs ?
- Les méchants doivent-ils savoir **qui** est le Mouchard (flèche, comme dans The Other Roles) ou seulement sa progression ?
- **Petit comité** : avec 1 imposteur et 4-5 joueurs, la liste « rôle + salle » à la réunion désigne directement l'imposteur ; la partie se termine dès que le Mouchard finit ses tâches s'il est encore vivant. À équilibrer (plus de tâches, seulement la salle sans le rôle ?).
- Pas d'image nécessaire (rôle sans bouton).

## Anti-téléportation (Anti Teleport) — modificateur

Description : le porteur **n'est pas ramené au point de rassemblement après une réunion** ; il réapparaît à l'endroit où il se trouvait quand la réunion a été ouverte.

Réglages (`CustomOptionBuilder.cs` 414-415) : « Anti Teleport » chance ; « Anti Teleport Quantity » (1 à 15, pas 1, défaut 1).

Attribution (`RoleAssignmentPatch.cs` 413-485, 580-584, 604-607) : modificateur du tirage commun, peut tomber sur n'importe quel joueur (imposteur, neutre ou équipier). Non devinable par le Devin (les modificateurs sont exclus, `MeetingPatch.cs` 425).

Règles :
- Mémorisation (`MeetingPatch.cs` 689-694) : à l'ouverture d'une réunion, chaque client enregistre sa propre position **s'il peut bouger**, ou s'il est dans un évent, ou s'il utilise la table d'administration ou les signes vitaux mobiles du Hacker, ou la caméra du Garde de sécurité, ou s'il est en train de passer par un portail du Faiseur de portails (dans ce dernier cas, sa position du moment). Sinon (échelle, tyrolienne, plateforme, animation…), la position précédente est gardée (déduit).
- Retour (`ExileControllerPatch.cs` 150-263, ligne 252 ; Airship : après le choix du point de départ, lignes 266-271 ; Submerged : ligne 145) : à la fin de la réunion, `AntiTeleport.setPosition` replace le joueur (classe non lue ; déduit : seulement s'il est porteur et vivant).
- Effaceur : le modificateur n'est retiré que si l'effacement inclut les modificateurs, ce qui n'est pas le cas de l'Effaceur (`RPC.cs` 747 ; l'appel réseau garde les modificateurs).

Interactions avec nos rôles : Faiseur de portails (position pendant le passage), Ingénieur (dans un évent : il réapparaît à l'évent ; sortie de l'évent non vérifiée), Croque-mort (position du joueur seulement, le cadavre traîné est lâché au signalement), Caméléon (le chronomètre d'immobilité est vidé après chaque réunion).

Non confirmé : le contenu de `setPosition` (condition de vie, sortie d'évent, cartes à étages) ; la position au tout premier round.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Patches_MeetingPatch.cs`, `Patches_ExileControllerPatch.cs`, `Patches_RoleAssignmentPatch.cs`, `RPC.cs`.

Poids de réécriture : faible. Mémoriser une position à l'ouverture de réunion et la réappliquer après l'écran d'expulsion ; difficulté : Airship (choix du point de départ) et joueurs dans un évent ou sur une échelle.

### Pour notre mod

À reprendre : l'attribution des modificateurs existante (Sanglant, Appât, Caméléon dans `Features/Roles/Distribution`) ; les événements de début et fin de réunion déjà utilisés par le Morphling et le Médium.

Questions à poser à l'utilisateur :
- Le porteur sait-il qu'il a ce modificateur (texte de rôle) ?
- Sur Airship : garder le choix du point de départ puis le replacer, ou pas de choix du tout pour lui ?
- Pas d'image nécessaire. Fonctionne à n'importe quel nombre de joueurs.

# Lot 7 du mod : Vampire, Sorcière, Effaceur, Voyant, Hacker, Shifter

Relevé le 4 décembre 2026, mêmes sources et mêmes limites que le lot 6 (copie locale partielle uniquement, rien de téléchargé ; classes `Roles/Vampire.cs`, `Objects/Garlic.cs`, `Roles/Witch.cs`, `Roles/Eraser.cs`, `Roles/Seer.cs`, `Roles/Hacker.cs`, `Modifiers/Shifter.cs` et patchs de carte ou de signes vitaux **non lus**), par un agent, non relu par Claude. **Les six rôles existent dans les sources.**

## Vampire (Vampire) — imposteur

Description : imposteur qui **mord** au lieu de tuer : la victime meurt après un délai, loin du Vampire et sans animation de meurtre. Chaque joueur peut poser **une gousse d'ail** ; près de l'ail, le Vampire ne peut pas mordre.

Camp et victoire : imposteurs. Un seul, tirage normal (`RoleAssignmentPatch.cs` 112). **Ne peut pas exister avec le Sorcier (Warlock)** (`CustomOptionBuilder.cs` 16-17).

Réglages (`CustomOptionBuilder.cs` 119-123) : « Vampire » chance ; « Vampire Kill Delay » (1 à 30 s, pas 0,5, défaut 10 s) ; « Vampire Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ; « Vampire First Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ; « Vampire Can Kill Near Garlics » (oui).

Bouton « morsure » (`Buttons.cs` 782-865), rangée haute à gauche, touche « ActionSecondary » (celle du meurtre) :
- Visible : Vampire vivant. De mémoire, non vérifié : le bouton de meurtre normal est masqué pour lui (fichier `UpdatePatch.cs` non lu).
- Cible (`PlayerControlPatch.cs` 208-235) : comme le meurtre d'imposteur (non-imposteurs, joueurs dans un évent compris, Espion et anciens imposteurs exclus selon les règles de l'Espion). Une cible est « près de l'ail » si elle est à 1,91 unité ou moins d'une gousse.
- Utilisable : cible à portée, il peut bouger, et soit la cible n'est pas près de l'ail, soit « Can Kill Near Garlics » est actif. Dans ce dernier cas le bouton prend l'image du bouton de meurtre normal.
- Clic, test de meurtre (bouclier avec animation) :
  - Cible près de l'ail (option active) : **meurtre immédiat normal** avec animation ; délai au maximum.
  - Sinon **morsure** : la cible est enregistrée comme « mordue » chez tous (`RPC.cs` 598-610), son « vampireBite ». Le bouton passe en effet pendant « Kill Delay » ; le minuteur est envoyé aux fantômes chaque seconde. À la fin du délai, chez le Vampire : nouveau test de meurtre puis meurtre **sans animation** (la victime tombe seule, le Vampire n'est pas déplacé), puis « mordue » est vidé. Le délai repart à la fin de l'effet.
  - Tir à blanc : délai au maximum, pas de morsure. Bouclier : rien.
- Délai de départ : « Vampire First Cooldown » (`Buttons.cs` 95). Mini : multiplicateur (`PlayerControlPatch.cs` 1032).

Ail (`Buttons.cs` 1979-2001 ; `RPC.cs` 612-617) :
- Bouton visible par **tout joueur vivant** qui n'a pas encore posé d'ail, quand l'ail est actif (`Vampire.garlicsActive`, de mémoire non vérifié : actif dès que la chance du Vampire est au-dessus de 0, même si aucun Vampire n'a été tiré, pour ne pas le trahir). Touche personnalisée « ActionPlaceGarlic », position propre (décalage nul ; emplacement exact à l'écran non vérifié).
- Une gousse par joueur et par partie, posée à sa position, synchronisée à tous ; son « garlic ». Les gousses sont effacées en fin de partie (`RPC.cs` 177). Visibilité de l'ail : objet non lu (de mémoire : visible de tous).

Réunion et mort :
- **Ouverture d'une réunion avant la fin du délai** : au signalement d'un corps, au signalement automatique de l'Appât et au bouton du Maire, la victime mordue est tuée juste avant la réunion (test de meurtre sans retour en arrière, sans animation ; `Helpers.cs` 145-153 ; `PlayerControlPatch.cs` 998, 1188 ; `Buttons.cs` 1687). Puis « mordue » est vidé partout au début de la réunion (`MeetingPatch.cs` 701-702).
- **Vampire mort entre-temps** : le test de meurtre échoue si le tueur est mort, donc la victime mordue **survit** (déduit de `Helpers.cs` 402).
- Victime déconnectée, déjà morte, protégée entre-temps : le second test échoue, pas de mort.
- Voleur : vol possible (`RPC.cs` 1043). Effaceur : remise à zéro (`RPC.cs` 712).

Ce que voient les autres : rien au moment de la morsure (pas d'animation, pas d'avertissement à la victime dans le code lu). La victime tombe seule plus tard ; un témoin voit un joueur mourir sans tueur à côté. Les fantômes voient le minuteur.

Interactions avec nos rôles : Médecin (bouclier : la morsure échoue avec éclair, et le second test aussi si le bouclier est posé entre-temps) ; Détective et Médecin au signalement : le tueur est le Vampire, le temps depuis la mort compte à partir de la mort réelle ; Sanglant : la traînée suit le Vampire (tueur) même s'il est loin ; Appât : le signalement automatique est fait par le Vampire ; Amoureux : l'autre meurt aussi selon l'option ; Croque-mort et Nettoyeur : rien de particulier.

Pièges relevés dans le code : la valeur « mordue » est globale (une seule morsure en cours) ; un second Vampire impossible. Une morsure en cours pendant une réunion du Maire est traitée, mais pas la bombe collante (voir Sticky Bomber).

Non confirmé : masquage du bouton de meurtre ; visibilité, image et durée de vie de l'ail ; `garlicsActive` ; si la victime mordue reçoit un signe.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `Helpers.cs`, `RPC.cs`, `Patches_PlayerControlPatch.cs`, `Patches_MeetingPatch.cs`, `Patches_RoleAssignmentPatch.cs`.

Poids de réécriture : moyen à élevé. Bouton de meurtre retardé avec second test, objet d'ail pour tous les joueurs (bouton supplémentaire pour chacun), traitement à l'ouverture de toute réunion.

### Pour notre mod

À reprendre : le meurtre sans animation et la cause de mort personnalisée du Poseur de bombe ; le traitement à l'ouverture de réunion (`BomberState.BeforeStartMeeting`) ; les objets posés et synchronisés (bombe, pièges du Trappeur) pour l'ail.

Questions à poser à l'utilisateur :
- L'ail : garder un bouton pour **tous** les joueurs (un bouton de plus sur l'écran de chacun, même sans Vampire en jeu) ? Placement en bas à droite pour respecter la règle des boutons.
- Tuer le Vampire sauve-t-il la victime mordue (comme l'original) ?
- Meurtre normal près de l'ail autorisé (défaut oui) ?
- Images : bouton « mordre », bouton et objet « ail » (de préférence dessinés à partir d'éléments du jeu).
- Petit comité : la mort à retardement rend l'alibi du Vampire très fort à 4-5 joueurs ; le délai devrait rester court.

## Sorcière (Witch) — imposteur

Description : imposteur qui **ensorcelle** des joueurs pendant le round. À la fin de la réunion suivante, tous les ensorcelés meurent (sans corps), sauf si la Sorcière est expulsée par le vote. En réunion, tout le monde voit qui est ensorcelé.

Camp et victoire : imposteurs. Un seul, tirage normal (`RoleAssignmentPatch.cs` 118). Garde son bouton de meurtre.

Réglages (`CustomOptionBuilder.cs` 155-163) : « Witch » chance ; « Witch Spell Casting Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ; « Witch First Spell Casting Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ; « Witch Additional Cooldown » (0 à 60 s, pas 5, défaut +10 s) ; « Witch Can Spell Anyone » (non) ; « Spell Casting Duration » (0 à 10 s, pas 1, défaut 1 s) ; « Trigger Both Cooldowns » (oui) ; « Voting The Witch Saves All The Targets » (oui).

Bouton « sort » (`Buttons.cs` 1546-1596), rangée haute à gauche, touche « ActionQuaternary », effet de durée = « Spell Casting Duration » :
- Cible (`PlayerControlPatch.cs` 951-964) : ciblage standard, hors évent ; seulement les non-imposteurs, sans l'Espion ni les anciens imposteurs devenus Chacal/Acolyte, sauf avec « Can Spell Anyone ». **Un joueur déjà ensorcelé peut être visé de nouveau** (pour ne pas révéler qu'un sort précédent a raté). Pendant l'incantation, seule la cible en cours est visable.
- Incantation : le clic fixe la cible ; si pendant la durée la cible change (le joueur s'éloigne, un autre est plus proche), l'incantation est **annulée** et le bouton est réutilisable tout de suite.
- Fin de l'incantation : test de meurtre (bouclier avec éclair). Réussite : la cible est ajoutée à la liste des ensorcelés chez tous (`RPC.cs` 775-782). Réussite ou tir à blanc : le délai augmente de « Additional Cooldown » **à chaque sort, de façon cumulée** (30, 40, 50 s…), et avec « Trigger Both Cooldowns » le délai de meurtre repart au maximum. Échec (bouclier, Mini) : bouton réutilisable tout de suite.
- « Trigger Both Cooldowns » marche aussi dans l'autre sens : après un meurtre, le bouton de sort repart au maximum (`PlayerControlPatch.cs` 1334-1336).
- Délai de départ : « First Spell Casting Cooldown ». Mini : multiplicateur sur le délai cumulé.

Réunion :
- Chaque ensorcelé a une **icône sur sa carte de vote**, vue par **tous** les joueurs (`MeetingPatch.cs` 616-628 ; aucune condition sur le spectateur).
- Fin de réunion, chez l'hôte (`ExileControllerPatch.cs` 60-93) : si la Sorcière est expulsée (ou meurt avec son Amoureux expulsé) et que l'option « le vote sauve » est active, la liste est vidée. Sinon, chaque ensorcelé vivant passe un test de meurtre (sans retour en arrière du Maître du temps) ; s'il réussit, il est **expulsé** (mort sans corps, cause « WitchExile », tueur la Sorcière). Exceptions : la cible de l'Avocat fait passer l'Avocat en Poursuivant ; si le Procureur gagne par ce vote, son Amoureux et lui ne sont pas tués. La liste est vidée après chaque réunion.
- Sorcière **tuée pendant le round** : le test de meurtre échoue (tueur mort), donc les sorts **ne tuent pas** (déduit). Sorcière expulsée sans l'option « le vote sauve » : elle n'est pas encore morte à ce moment, les sorts tuent (déduit).
- L'ensorcelé n'est pas prévenu pendant le round (rien dans le code lu).

Interactions avec nos rôles : Médecin (bouclier : le sort échoue à l'incantation et à la réunion) ; Bouffon : un Bouffon ensorcelé meurt par « exil » de la Sorcière, ce qui ne déclenche pas sa victoire (la victoire vient de l'expulsion par vote, `ExileControllerPatch.cs` 159-162) ; Amoureux : l'expulsion d'un ensorcelé fait mourir l'autre selon l'option ; Voleur qui vole la Sorcière (`RPC.cs` 1051-1058, voir piège) ; Échangeur : l'icône d'ensorcelé est décalée sur l'écran de l'Échangeur Devin ; Maire, Départage : votes normaux.

Pièges relevés dans le code :
- `RPC.cs` 1053-1057 : le « sinon » se rattache à la mauvaise condition : quand le Voleur vole la Sorcière **pendant une réunion**, avec l'option « le vote sauve », la liste est vidée ; sans l'option, seul le Voleur en est retiré ; **pendant le round, rien n'est fait** (le commentaire dit l'inverse). À ne pas reproduire.
- Les doublons dans la liste (même joueur ensorcelé deux fois) entraînent deux tentatives d'exil (sans effet la seconde fois).

Non confirmé : l'image de l'icône d'ensorcelé ; si la Sorcière voit qui elle a ensorcelé pendant le round ; le comportement si l'hôte se déconnecte pendant la réunion.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `Patches_PlayerControlPatch.cs`, `Patches_MeetingPatch.cs`, `Patches_ExileControllerPatch.cs`, `RPC.cs`, `Helpers.cs`.

Poids de réécriture : moyen à élevé. Incantation à maintenir sur une cible, liste synchronisée, icônes en réunion, morts multiples gérées par l'hôte à la fin de réunion, interactions avec le vote.

### Pour notre mod

À reprendre : l'effet à maintenir près d'une cible du Médium (`MediumAskButton`) ; les icônes sur les cartes de vote de l'Échangeur ou du Devin (`GuesserMeeting`) ; la fin de réunion gérée par l'hôte (Médecin, Échangeur).

Questions à poser à l'utilisateur :
- Tous voient l'icône en réunion (original) : on garde ?
- Tuer la Sorcière pendant le round sauve-t-il les ensorcelés ?
- Délai cumulé (+10 s par sort) : garder ?
- Images : bouton « sort », icône d'ensorcelé sur la carte de vote.
- **Petit comité** : à 5 joueurs, un sort + un meurtre dans le même round + l'exil des ensorcelés à la réunion peuvent finir la partie d'un coup ; limiter à un sort par round, ou n'autoriser le sort qu'à partir d'un certain nombre de joueurs.

## Effaceur (Eraser) — imposteur

Description : imposteur qui **efface le rôle** d'un joueur : à la fin de la réunion suivante, la cible perd son rôle (elle devient simple équipier, ou simple imposteur) mais garde ses modificateurs.

Camp et victoire : imposteurs. Un seul, tirage normal (`RoleAssignmentPatch.cs` 113). Garde son bouton de meurtre.

Réglages (`CustomOptionBuilder.cs` 125-127) : « Eraser » chance ; « Eraser Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ; « Eraser Can Erase Anyone » (non).

Bouton (`Buttons.cs` 1050-1068), rangée haute à gauche, touche « ActionQuaternary », sans effet de durée, sans limite d'usages :
- Cible (`PlayerControlPatch.cs` 297-306) : ciblage standard, **hors évent** ; seulement les non-imposteurs, sans l'Espion ni les anciens imposteurs devenus Chacal/Acolyte, sauf « Can Erase Anyone » (alors tout le monde, imposteurs compris).
- Clic : **le délai augmente de 10 s pour toujours** puis repart au maximum ; message réseau « effacement à venir » (`RPC.cs` 757-764) ; son « eraserErase ». Plusieurs cibles par round possibles.
- Après une réunion : délai au maximum.

Effacement (`ExileControllerPatch.cs` 40-50 ; `RPC.cs` 681-755, 1306-1310) : au début de l'écran d'expulsion, l'hôte envoie un effacement pour chaque cible ; chez tous, le rôle est remis à zéro (Maire, Ingénieur, Shérif, Adjoint, Éclaireur, Détective, Médecin, Voyant, Hacker, Traqueur, Mouchard, Échangeur, Médium, Trappeur, Faiseur de portails, tous les rôles d'imposteur, Bouffon, Pyromane, Devin, Vautour, Avocat, Poursuivant, Voleur, Chasseur de primes…). **Les modificateurs sont gardés** (l'appel réseau ne les inclut pas). **Le Chacal, l'Acolyte et les anciens Chacals ne peuvent pas être effacés** (`Helpers.cs` 221-223). Le Shifter est rangé dans les rôles et est donc effacé. L'effacement s'applique même si la cible est morte entre-temps. La liste est vidée après chaque réunion. Le Shifter est traité **avant** l'Effaceur dans la même fin de réunion.

Ce que voient les joueurs : la cible voit son texte de rôle disparaître (mise à jour du texte à chaque pas, déduit) ; aucun message dans le code lu. En mode Devin, l'Effaceur ne peut pas viser un joueur qu'il a déjà effacé (`MeetingPatch.cs` 637).

Interactions avec nos rôles : Shérif effacé : plus de bouton de tir ; Médecin effacé : bouclier retiré (déduit de la remise à zéro) ; Maire : plus de double vote ; Bouffon, Vautour, Pyromane, Voleur effacés : plus de condition de victoire propre, tâches non redonnées (non vérifié) ; Amoureux : restent amoureux ; Adjoint : perd ses menottes ; Ninja, Morphling, Croque-mort, Poseur de bombe (si « Can Erase Anyone ») : deviennent imposteurs simples. Voleur : peut voler l'Effaceur (`RPC.cs` 1044).

Non confirmé : si la cible est prévenue ; ce que deviennent les tâches d'un neutre effacé ; l'état des objets posés par un rôle effacé (portails, pièges, bombe).

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `Patches_PlayerControlPatch.cs`, `Patches_ExileControllerPatch.cs`, `Patches_MeetingPatch.cs`, `RPC.cs`, `Helpers.cs`.

Poids de réécriture : élevé pour nous : il faut savoir remettre **chaque** rôle du mod à zéro proprement (boutons, objets, états), ce que le code d'origine fait rôle par rôle.

### Pour notre mod

À reprendre : le changement de rôle du Voleur (`ThiefState.RpcThiefSteal`) et l'outil de développement « changer de rôle » (`Features/TestPlayers/HostRolePatches.cs`), qui passent déjà par un changement de rôle en pleine partie ; la fin de réunion gérée par l'hôte.

Questions à poser à l'utilisateur :
- Effacer aussi les modificateurs (non dans l'original) ?
- Rôles qui ne peuvent pas être effacés (dans l'original, seulement Chacal et Acolyte ; chez nous : Amoureux ? Bouffon ?) ; neutres effacés : deviennent équipiers avec de vraies tâches ?
- La cible est-elle prévenue ?
- Image du bouton.
- **Petit comité** : à peu de joueurs, effacer le Shérif ou le Médecin au premier round est très fort ; le +10 s cumulé limite déjà l'usage.

## Voyant (Seer) — équipier

Description : équipier sans bouton. Il voit un **éclair bleu** à chaque meurtre, et après chaque réunion il voit des **âmes** aux endroits où des joueurs ont été tués pendant le round.

Camp et victoire : équipiers. Un seul, tirage normal (`RoleAssignmentPatch.cs` 143).

Réglages (`CustomOptionBuilder.cs` 344-347) : « Seer » chance ; « Seer Mode » (trois choix ; d'après le code : 0 = éclair et âmes, 1 = éclair seul, 2 = âmes seules ; libellés non lus ; défaut 0) ; « Seer Limit Soul Duration » (non) ; « Soul Duration » (0 à 120 s, pas 5, défaut 15 s, visible seulement si la limite est active).

Règles :
- Éclair (`PlayerControlPatch.cs` 1299-1302) : à chaque **meurtre** (routine de meurtre, pas les expulsions ni les exils de la Sorcière ou du Shifter), si le Voyant est vivant et n'est pas la victime, et en mode 0 ou 1 : éclair plein écran couleur (42, 187, 245) d'environ 1 s avec le texte « Seer Info: Someone Died ». Vu par le Voyant et par les fantômes (règle des informations de fantômes).
- Âmes (`PlayerControlPatch.cs` 1303 ; `ExileControllerPatch.cs` 174-197) : la position de la victime au moment du meurtre est enregistrée (même si le Voyant est mort, qu'importe). À la fin de chaque réunion, chez le Voyant seulement (mode 0 ou 2), une âme apparaît à chaque position, puis la liste est vidée. Avec la limite, l'âme s'efface en fondu sur « Soul Duration » puis disparaît. **Sans la limite, les âmes restent toute la partie et s'accumulent** (aucune suppression vue, contrairement au Médium).
- Les âmes ne sont pas soumises à la condition de vie du Voyant (déduit : un Voyant mort les voit encore).
- Effaceur : remise à zéro (`RPC.cs` 696).

Interactions avec nos rôles : Croque-mort, Nettoyeur, Vautour : l'âme reste à l'endroit de la mort, pas du corps ; Vampire : l'éclair arrive à la mort réelle (fin du délai) ; Poseur de bombe et Sticky Bomber : passent par la routine de meurtre, donc éclair (déduit) ; Shérif qui rate son tir : sa mort passe par la routine de meurtre, éclair (déduit) ; Amoureux mort de chagrin : éclair aussi.

Non confirmé : l'image de l'âme ; les libellés des modes ; le comportement sur Submerged (les âmes suivent les ascenseurs).

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Patches_PlayerControlPatch.cs`, `Patches_ExileControllerPatch.cs`, `RPC.cs`, `Patches_RoleAssignmentPatch.cs`.

Poids de réécriture : faible. Un éclair local, une liste de positions, des images à la fin de réunion.

### Pour notre mod

À reprendre : les âmes du Médium (`MediumState`, classe `Soul`, `OnAfterMurder`, `OnEndMeeting`) presque à l'identique, sans le bouton d'interrogation ; l'éclair de l'Appât (avertissement du tueur) pour le flash.

Questions à poser à l'utilisateur :
- Les âmes restent-elles toute la partie, ou disparaissent-elles comme celles du Médium au round suivant ?
- Le Voyant et le Médium dans la même partie : même image d'âme ou deux images différentes ?
- Image de l'âme (celle du Médium peut servir).
- Petit comité : l'éclair indique l'heure exacte du meurtre ; à 4-5 joueurs, c'est une information forte mais saine.

## Hacker (Hacker) — équipier

Description : équipier qui peut **pirater** pendant un temps : les consoles d'administration, de signes vitaux et de journal des portes donnent alors plus d'informations. Il a aussi une **table d'administration et des signes vitaux mobiles**, avec des charges.

Camp et victoire : équipiers. Un seul, tirage normal (`RoleAssignmentPatch.cs` 144).

Réglages (`CustomOptionBuilder.cs` 349-355) : « Hacker » chance ; « Hacker Cooldown » (10 à 60 s, pas 2,5, défaut 30 s) ; « Hacker Duration » (2,5 à 60 s, pas 2,5, défaut 10 s) ; « Hacker Only Sees Color Type » (non) ; « Max Mobile Gadget Charges » (1 à 30, pas 1, défaut 5) ; « Number Of Tasks Needed For Recharging » (1 à 5, pas 1, défaut 2) ; « Cant Move During Mobile Gadget Duration » (oui).

Boutons (`Buttons.cs` 607-733 ; délais `Buttons.cs` 125-127, 160-162) :
- « Pirater », rangée haute à droite, touche « ActionQuaternary », effet = « Hacker Duration », délai = « Hacker Cooldown », **toujours utilisable** (même sans pouvoir bouger). Il lance le minuteur de piratage ; son « hackerHack ». L'effet du piratage sur les consoles est dans des patchs non lus. De mémoire, non vérifié (The Other Roles) : sur la table d'administration, il voit la **couleur** de chaque joueur dans les salles (ou seulement « clair/foncé » avec « Only Sees Color Type ») ; sur les signes vitaux, le **temps depuis la mort** ; sur le journal des portes de Mira, les couleurs.
- « ADMIN » (table mobile), rangée basse à droite, touche « ActionSecondary », effet = « Hacker Duration », délai = « Hacker Cooldown », compteur « charges / max » au-dessus : ouvre la carte avec le décompte de la table d'administration, **positions des joueurs en direct et cadavres compris**. Utilisable s'il reste une charge ; une charge par usage. Avec « Cant Move », il est immobilisé pendant l'effet. À la fin, la carte se ferme.
- « VITALS » / « DOORLOG », rangée basse au centre, touche « ActionSecondary », même délai, durée et charges séparées : signes vitaux à distance ; **sur Mira HQ, journal des portes** à la place ; **absent sur The Skeld et dlekS, le Skeld inversé** (cartes 0 et 3). La fenêtre est celle de la console de la carte, créée à la demande ; fermée à la fin.
- Recharges (`PlayerControlPatch.cs` 925-933) : tous les « N » tâches faites, +1 charge d'administration et +1 de signes vitaux, sans dépasser le maximum. Charges de départ : dans la classe non lue (de mémoire, non vérifié : la moitié du maximum pour chaque).

Réunion : délais au maximum après la réunion. L'Anti-téléportation tient compte de l'usage d'un gadget mobile au moment de la réunion (`MeetingPatch.cs` 690-691).

Interactions avec nos rôles : Croque-mort (les cadavres traînés apparaissent sur la carte, déduit) ; Camoufleur (effet sur les couleurs de la carte non vérifié) ; Morphling (la carte d'origine montre la couleur réelle ou l'apparence ? non vérifié) ; Adjoint (les boutons sont remplacés par des menottes) ; Effaceur : remise à zéro (`RPC.cs` 697).

Pièges relevés dans le code : le traitement des recharges est appelé deux fois par pas (`PlayerControlPatch.cs` 1149, 1152), sans effet car la condition change à la première fois. Les deux gadgets ont la même touche.

Non confirmé : tout l'effet du piratage sur les consoles ; les charges de départ ; l'image des boutons.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `Patches_PlayerControlPatch.cs`, `Patches_MeetingPatch.cs`, `RPC.cs`, `Patches_RoleAssignmentPatch.cs`.

Poids de réécriture : élevé. Trois boutons, deux jeux de charges, ouverture des fenêtres de consoles hors console, et des modifications des fenêtres d'administration, de signes vitaux et de journal des portes.

### Pour notre mod

À reprendre : nos signes vitaux ajoutés sur The Skeld (`Features/Maps/Layout/SkeldVitals.cs`) pour que le Hacker ait aussi son bouton sur Skeld ; le comptage de tâches pour les recharges (Trappeur, Échangeur) ; le compteur « x / max » des charges.

Questions à poser à l'utilisateur :
- Garder les trois boutons, ou seulement les gadgets mobiles (plus simple, sans modifier les consoles) ?
- Que doit montrer le piratage : couleurs sur l'administration, temps depuis la mort sur les signes vitaux ?
- Sur The Skeld avec nos signes vitaux : bouton de signes vitaux mobile autorisé ?
- Images : trois boutons (on peut reprendre les icônes d'administration et de signes vitaux du jeu).
- Petit comité : la table mobile avec positions en direct et cadavres est très forte à peu de joueurs ; garder peu de charges.

## Shifter (Shifter) — modificateur

Description : modificateur donné à un **équipier**. Pendant un round, le Shifter choisit un joueur ; à la fin de la réunion suivante, ils **échangent leurs rôles**. Si la cible est un imposteur ou un neutre, c'est le Shifter qui meurt.

Réglages (`CustomOptionBuilder.cs` 452) : « Shifter » chance seulement (pas de quantité : un seul).

Attribution (`RoleAssignmentPatch.cs` 559-568) : seulement un joueur ni imposteur ni neutre, et pas l'Espion. Il garde son rôle d'équipier (par exemple Médecin + Shifter). Non devinable par le Devin (modificateur).

Bouton (`Buttons.cs` 511-527), touche « ActionModifier », placé au-dessus des autres (décalage vertical de 1), délai 0 :
- Visible : Shifter vivant qui n'a pas encore choisi ce round.
- Cible (`PlayerControlPatch.cs` 148-152) : ciblage standard, n'importe quel joueur vivant hors évent, contour jaune tant qu'il n'a pas choisi.
- Clic : message réseau « échange à venir » à tous (`RPC.cs` 766-768) ; son « shifterShift » ; le bouton disparaît jusqu'à la fin de la réunion suivante. Pas de retour arrière.

Échange (`ExileControllerPatch.cs` 31-38 ; `RPC.cs` 546-571) : au début de l'écran d'expulsion, l'hôte envoie l'échange ; chez tous :
- Le Shifter perd le modificateur (remise à zéro avant l'échange) : **un seul échange par partie** (déduit).
- Cible imposteur ou neutre : le Shifter est **exilé** (mort sans corps), cause « Shift », la cible désignée comme responsable ; s'il était la cible de l'Avocat, l'Avocat devient Poursuivant.
- Sinon : échange des rôles entre les deux (méthode de la classe non lue ; de mémoire, non vérifié : chaque rôle d'équipier passe de l'un à l'autre, l'ancien rôle du Shifter allant à la cible) ; tous les délais de boutons des deux joueurs repartent au maximum.
- Ordre : l'échange a lieu **avant** l'effacement de l'Effaceur dans la même fin de réunion.
- Non contrôlé dans le code lu : que le Shifter ou la cible soient encore vivants (échange avec un mort possible, déduit).

Interactions avec nos rôles : Shérif, Maire, Ingénieur, Médecin, Traqueur, Détective, Échangeur, Médium, Trappeur, Faiseur de portails, Éclaireur, Adjoint, Devin gentil : échangeables (déduit) ; Bouffon, Pyromane, Vautour, Voleur (neutres) : le Shifter meurt ; imposteurs (Ninja, Morphling, Farceur, Croque-mort, Poseur de bombe, Chasseur de primes, Devin maléfique) : le Shifter meurt ; modificateurs (Amoureux, Appât, Sanglant, Caméléon, Départage) : non échangés (déduit) ; Effaceur : efface le Shifter comme un rôle.

Non confirmé : `Shifter.shiftRole` (ce qui est transféré exactement : charges, bouclier du Médecin déjà posé, tâches) ; ce que voit la cible ; l'image du bouton.

Fichiers consultés : `Options_CustomOptionBuilder.cs`, `Buttons.cs`, `Patches_PlayerControlPatch.cs`, `Patches_ExileControllerPatch.cs`, `Patches_RoleAssignmentPatch.cs`, `RPC.cs`, `Patches_MeetingPatch.cs`.

Poids de réécriture : élevé pour nous (même raison que l'Effaceur) : échanger deux rôles en transférant correctement l'état de chacun.

### Pour notre mod

À reprendre : le changement de rôle du Voleur (`ThiefState.RpcThiefSteal`) et l'outil « changer de rôle » ; l'exil sans corps et la fin de réunion gérée par l'hôte ; l'attribution des modificateurs.

Questions à poser à l'utilisateur :
- Que devient la cible : le rôle du Shifter (échange), ou simple équipier ?
- Un seul échange par partie (original) ou un par round ?
- Sanction contre un imposteur ou un neutre : mort du Shifter (original) ou échec silencieux ?
- Image du bouton.
- **Petit comité** : l'échange « détecteur » (le Shifter meurt sur un méchant) donne une information forte aux autres ; à 4-5 joueurs, sa mort désigne presque l'imposteur.

# Rôles et modificateurs de Better Other Roles hors du mod et hors lots 6 et 7

Relevés dans la liste des rôles (`RPC.cs` 28-85) et les options (`CustomOptionBuilder.cs`). ★ = neutre qui fonctionnerait en petite partie (jugement de l'agent, à confirmer).

- **Parrain (Godfather), Mafioso, Concierge (Janitor)** — imposteurs, trio « Mafia » : le Mafioso ne tue qu'après la mort du Parrain, le Concierge nettoie les corps sans tuer. Dépriorisé.
- **Maître du temps (Time Master)** — équipier : bouclier temporaire qui remonte le temps pour tous si on tente de le tuer.
- **Espion (Spy)** — équipier vu comme imposteur par les imposteurs (seulement s'il y a plus d'un imposteur). Écarté.
- **Sorcier (Warlock)** — imposteur : maudit un joueur puis tue à travers lui. Écarté.
- **Garde de sécurité (Security Guard)** — équipier : scelle des évents et pose des caméras avec des vis. Écarté.
- **Chacal (Jackal) et Acolyte (Sidekick)** — neutres tueurs, gagnent seuls ; peut recruter. Ne marche pas en petite partie (avis de l'utilisateur).
- **Avocat (Lawyer)** — neutre : gagne si son client gagne ; devient Poursuivant si le client meurt. ★ possible à 5-6 joueurs.
- **Procureur (Prosecutor)** — neutre : gagne si sa cible est expulsée par vote. ★ fonctionne en petite partie.
- **Poursuivant (Pursuer)** — neutre issu de l'Avocat : tirs à blanc, gagne s'il survit. ★ (dépend de l'Avocat).
- **Déchu (Fallen)** — état spécial donné à la victime du Voleur, sans tirage propre.
- **Lunettes de soleil (Sunglasses)** — modificateur d'équipier : vision réduite.
- **Mini** — modificateur : enfant intuable qui grandit ; s'il est expulsé enfant, l'équipage perd.
- **VIP** — modificateur : sa mort fait un éclair pour tous (exclu par l'utilisateur).
- **Inversé (Invert)** — modificateur : commandes de déplacement inversées pendant quelques réunions.
- Mode de jeu « chasseurs / chassés » (boutons Hunter/Hunted dans `Buttons.cs`) : mode à part, hors rôles.
