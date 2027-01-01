# Essais en jeu à faire — ProjetMogus

État au 20 décembre 2026, version 0.1.13 (figée le 20 décembre, après la séance de Dederlys du même jour : dézoom des fantômes et bouclier de début de partie vus en jeu ; restent C12.7, C6.11 et C1.10 seul, C18.4 à plusieurs). Cette liste dit, pour chaque essai, quoi régler, quoi faire et quoi regarder. Elle suit la procédure de test (`outils/livrable/procedure-de-test.html`), qui fait foi : une case cochée cite le repère validé (B1.3, C9.4, D12…) et sa date ; une ligne sans repère n'a pas d'essai dans la procédure. Un repère validé dans la procédure se reporte ici le jour même.
Partie 1 : seul, avec les joueurs de test. Partie 2 : avec d'autres vrais joueurs. Cocher au fur et à mesure.

## Avant de commencer

- **Partie seule** : dans le lobby, réglages de partie, groupe « Développement » : « Joueurs de test (partie locale) » au nombre voulu, puis « Rôle de l'hôte (partie de test) » sur le rôle à essayer. Pour opposer un second rôle : cocher « Forcer le rôle d'un joueur de test », choisir « Rôle forcé : joueur de test n° » et « Rôle forcé de ce joueur de test ». « Vote des joueurs de test » règle leurs votes ; « L'hôte est l'un des Amoureux » impose le couple.
- **En partie**, en haut à droite, au bout de la rangée des boutons paramètres et carte : bouton « Fin » (termine la partie) et bouton « Rôle » : l'hôte vivant change de rôle sur-le-champ (Équipier, Imposteur, tout rôle du mod) ; vivant ou mort, il ajoute ou retire un modificateur. Rien en réunion. On s'en sert pour **tuer en Imposteur, puis prendre le rôle à essayer**.
- Avec le bouton « Rôle », garder **2 imposteurs et 9 joueurs de test** : quand l'hôte quitte le camp des imposteurs ou tue beaucoup, la partie ne doit pas s'arrêter.
- Le bouton « Rôle » ne remet pas tout à zéro : en reprenant un rôle déjà tenu dans la partie, certains compteurs restent (tirs du Devin, échanges de l'Échangeur, corps mangés du Vautour, arrosés du Pyromane, pièges du Trappeur, menottes déjà posées, bouclier déjà posé), et les effets en cours de l'ancien rôle ne sont pas annulés. **Ce ne sont pas des défauts des rôles.**
- Les joueurs de test ne bougent pas, ne font pas de tâches et n'appuient sur aucun bouton : seul l'hôte agit.
- **Modificateurs** (Appât, Départage, Caméléon, Sanglant) : chance à 100 % et nombre au maximum, ou bouton « Rôle » pour les porter soi-même.
- **Journaux** : `LogOutput.log` dans le dossier BepInEx du profil (`%APPDATA%\Thunderstore Mod Manager\DataFolder\AmongUs\profiles\Default\BepInEx`), **effacé à chaque démarrage du jeu** ; `ProjetMogus-decisions.log` dans `BepInEx\config`, gardé d'un lancement à l'autre. Les journaux s'écrivent avec jusqu'à une minute de retard.
- **Après chaque séance : prévenir Claude pour qu'il lise le journal AVANT de relancer le jeu.** Noter au passage l'heure et ce qui a semblé faux.

---

## Partie 1 — Seul ou avec les joueurs de test

### À faire en premier

- [ ] **Poseur de bombe : le temps avant l'explosion sur le bouton (C2.6)** (version 0.1.23, suggestion d'Agent N). « Rôle de l'hôte » sur Poseur de bombe. Poser une bombe et s'éloigner ; en poser une autre et la désamorcer avant la fin ; en poser une troisième et ouvrir une réunion.
  Regarder : tant que la bombe est en place, le bouton « Bombe » affiche en rouge les secondes qui restent (20 à 1), lisibles sur l'image du bouton grisé ; l'explosion arrive quand le compte est au bout ; ensuite le bouton reprend son délai en blanc (10 s après une explosion, le reste des 30 s après un désamorçage, 30 s après une réunion) ; aspect du remplissage du bouton pendant le compte. Journal : « bombe en place, le bouton « Bombe » montre la mèche en rouge », puis « plus de bombe en place, le bouton « Bombe » montre de nouveau son délai » ; aucune ligne « mèche non écrite ».
- [x] **Journal de partie : le fichier d'une partie locale (C29.1, validé le 27 décembre)** (version 0.1.22). Partie locale sur The Skeld, hôte Croque-mort : un meurtre, le corps traîné par les évents, les caméras, puis « Fin ». Fichier `BepInEx\config\ProjetMogus-games\2026-12-27_21-25-37_Skeld.jsonl` : 71 lignes toutes lisibles, `game`, `players`, `start`, `map`, `round`, `death`, `action`, `vent`, `system`, `fact` (`reporting`, `window_opened` et `window_closed` pour les caméras), 50 lignes de positions, `end`, `winners` ; aucune ligne `error`.
- [ ] **Journal de partie : réunion, votes, sabotage, portes, tâches (C29.2)** (version 0.1.22). Partie locale, hôte équipier puis imposteur avec « Rôle » : faire une tâche, ouvrir la table d'administration, saboter et réparer, fermer des portes, signaler un corps, voter, puis « Fin ».
  Regarder dans le fichier : `task`, `sabotage_start` et `sabotage_end` (avec le bon auteur), `doors_closed`, `meeting`, `meeting_open`, `vote`, `votes`, `ejection`, `meeting_end`, une nouvelle ligne `round` ; `fact` de sortes `task_opened`, `task_closed`, `window_opened` (`admin`) ; aucune ligne `error`.
- [ ] **Amoureux : tâches du couple avec un imposteur, au journal (C28.1)** (version 0.1.21 ; rien à voir à l'écran en partie seule : les joueurs de test n'ont pas de tâches). « Rôle de l'hôte » sur Imposteur, « L'hôte est l'un des Amoureux » coché : l'hôte est l'imposteur du couple, son partenaire un joueur de test équipier.
  Journal, à l'annonce du couple : « Amoureux : tâches (annonce du couple) : le couple compte un imposteur et les deux sont vivants ; les tâches de … sortent du décompte de l'équipage ». Puis, avec le bouton « Rôle », passer Équipier : dans la demi-seconde, « Amoureux : tâches (contrôle régulier) : le couple ne compte plus d'imposteur … recomptent ».
- [ ] **Profils : plus de fausse alerte (C28.2)** (version 0.1.21). Ouvrir les réglages de la partie dans le salon. Journal : plus de ligne d'erreur « Profils : bouton « SaveButton » de MiraAPI introuvable » ; sur la page du mod, onglet des profils, le bouton « Enregistrer dans le profil actif » est toujours là.
- [ ] **Contour de cible à la mort (C27.1, C27.2)** (version 0.1.20). « Rôle de l'hôte » sur Shérif, joueur de test n° 1 équipier : s'approcher de lui (contour à la couleur du Shérif), tirer ; l'hôte meurt de son tir.
  Regarder : plus aucun contour sur Test 1, ni tout de suite, ni en se promenant en fantôme près des autres joueurs. Journal : « Contour de cible : celui de SheriffShootButton sur … est effacé, ce bouton ne sert plus au joueur local ».
  C27.2, changement de rôle : hôte Traqueur (ou Adjoint, Médecin, Voleur), s'approcher d'un joueur de test jusqu'au contour, puis changer de rôle avec l'outil « Rôle » sans s'éloigner. Regarder : le contour de l'ancien bouton disparaît ; celui du nouveau rôle, s'il en a un, prend sa place.
- [ ] **Revue du code par image (C27.3 à C27.8)** (version 0.1.20 ; rien ne doit avoir changé à l'écran).
  C27.3, Pyromane : arroser tous les joueurs de test ; le bouton passe à « Allumer » dès le dernier arrosage. Refaire en laissant un joueur non arrosé, puis le faire mourir (vote) : le bouton passe à « Allumer » à la reprise, sans autre arrosage.
  C27.4, panneau du rôle (sous les tâches) : bon nom, bonne couleur et bonne description après un changement de rôle par l'outil « Rôle », un vol du Voleur, une promotion de l'Adjoint, et après un changement de langue du jeu.
  C27.5, Caméléon : immobile, il s'efface après le temps réglé et réapparaît en bougeant, comme avant ; modificateur donné puis retiré par l'outil « Rôle » pendant qu'il est effacé : il redevient visible en un quart de seconde au plus.
  C27.6, Ingénieur : « Réparer » grisé hors sabotage, actif pendant un sabotage, grisé de nouveau une fois les réparations épuisées.
  C27.7, contour de couleur sur la cible des huit boutons à cible (Arroser, Menotter, Bouclier, Échantillon du Morphling, Marquer du Ninja, Tirer, Voler, Traquer) : présent quand la cible est à portée, retiré quand elle s'éloigne.
  C27.8, au fil des autres essais : « Tirer » et « Voler » toujours au-dessus du bouton Utiliser, sans trou dans la grille après une mort ou une réunion ; flèche du Ninja vers le corps du joueur marqué ; table d'administration de MIRA HQ par ailes, cadavres comptés ; bouton d'urgence du Bouffon ou de l'Échangeur (réglage coupé) : couvercle fermé et message ; jumelles de The Fungle (un à la fois, décompte, reflet) comme avant, et rien de changé sur les autres cartes.
- [ ] **Délais au début de la partie (C24.1, C24.2)** (version 0.1.17, comme dans Better Other Roles). « Rôle de l'hôte » sur Shérif, puis Vautour, Médecin, Trappeur : à la fin de l'introduction, le bouton part de 10 s, pas de son délai réglé ; après une réunion, il repart sur son délai réglé. Puis Ninja (premier délai 30 s) et Pyromane (12,5 s) : environ 24 s et 6 s à la fin de l'introduction.
  Journal : « Début de partie : les boutons du mod partent comme dans Better Other Roles, 10 s après l'intro… », avec pour chaque bouton du joueur « délai commun » ou « premier délai propre de … s, moins 6,2 s d'intro ».
- [ ] **Vision par crans de 0,125 (C23.1 à C23.3)** (version 0.1.17). Réglages de The Skeld, « Vision et vitesse propres à la carte » coché : « Vision des équipiers » passe par 0,25 ; 0,375 ; 0,50. Même chose dans les réglages du jeu (« Vision des équipiers », « Vision des imposteurs »).
  Regarder : 0,375 s'affiche avec trois décimales, les autres valeurs comme avant ; en partie, la vue à 0,375 est entre celles de 0,25 et de 0,5 ; le résumé du salon montre 0,375 chez un joueur qui n'est pas l'hôte. Journal : « Vision du jeu : réglage CrewLightMod par crans de 0,125 ».

- [x] **« Évents sur la carte » sur la table d'administration (C22.1 à C22.3)** (écrit et installé le 25 décembre, dans la 0.1.17). **Validé le 25 décembre sur The Skeld (« ça fait ce qu'il faut ») et sur MIRA HQ, sans puis avec la table par ailes (« c'est très lisible sur la table, même avec le réglage par aile ») ; Polus et The Airship le même jour (« Polus OK », « Airship OK ») ; « Imposteurs seulement » aussi (« fonctionne aussi »).** Tout est vu. Réglage « Évents sur la carte » sur Tout le monde ; ouvrir la table d'administration sur The Skeld (« Table d'administration désactivée » décoché), MIRA HQ, Polus et The Airship, avec des joueurs de test dans les salles.
  Regarder : les évents sont sur la table, aux mêmes places et aux mêmes couleurs que sur la carte ; **ils ne cachent pas les personnages comptés** ; sur MIRA HQ par ailes, ils se lisent sur les trois couleurs. Puis « Imposteurs seulement » : « Rôle » → Équipier, plus d'évents sur la table ; « Rôle » → Imposteur, ils reviennent. Journal : « Évents sur la carte : … affichés sur la table d'administration », ligne « profondeur ».

- [x] (vu le 20 décembre, à chaque lancement : « Évènements : 25 classe(s), 47 gestionnaire(s) » ; Chasseur de primes, bouclier, bombe et Devin ont répondu en jeu ; dans la 0.1.13) **Évènements déplacés** : les évènements de MiraAPI de 21 classes ont changé de place dans le code (préparation de MiraAPI 0.6.2), rien ne doit changer en jeu. Au lancement, chercher dans le journal BepInEx la ligne « Évènements : ».
  Regarder : « Évènements : 25 classe(s), 47 gestionnaire(s) que MiraAPI peut enregistrer. », et aucune ligne d'erreur qui commence par « Évènements : ».
- [ ] (suite) Une partie par famille d'évènement, avec « Rôle » : un tir du Shérif sur un joueur protégé par le Médecin (bouclier tenu) ; un Sanglant tué (traînée) ; une réunion avec un Morphling transformé et un piège du Trappeur révélé (apparence rendue, liste des pièges dans la discussion, pièges réarmés ensuite) ; un amoureux éliminé au vote (le partenaire meurt ; sur The Airship, la phrase d'adieu s'ajoute à l'éjection) ; un début de partie avec le bouclier de début de partie ; un clic sur un bouton de rôle une fois menotté par l'Adjoint (clic refusé).
  Regarder : chaque rôle réagit comme avant. Si l'un ne réagit plus du tout à une réunion, à une mort ou à une éjection, c'est ce changement.
- [x] (B2.1 et B2.13, validés le 7 décembre) **Image du portail.** N'importe quelle carte, « Rôle de l'hôte » sur Faiseur de portails, poser un portail avec le bouton « Portail ».
  Regarder : le scanner de Polus en violet, à sa taille, à moitié transparent tant que les portails ne sont pas actifs, sous les pieds ; le même sur toutes les cartes.
- [x] (B2.2 à B2.4, validés le 7 décembre) Même partie : poser le second portail. Regarder : le bouton « Portail » disparaît aussitôt. Appeler une réunion, puis cliquer l'un des deux boutons au nom d'une salle.
  Regarder : **anneaux de l'animation violets, pas verts**, rapides, arrêtés à l'arrivée. Si ça rate : « Portails : image … non recolorée, elle reste verte ».
- [x] (A3.6, validé le 9 décembre ; B2.8, le 8 ; la place du bouton une fois mort n'a pas de repère) **Bouton « Rôle »**, même partie, hors réunion : il est en haut à droite à côté de « Fin », dans la rangée des boutons paramètres et carte, à leur taille, sans chevaucher un voisin (regarder aussi une fois mort, quand le bouton de chat apparaît) ; la fenêtre s'ouvre ; la liste défile (rôles, puis modificateurs « Appât : non porté »…).
- [x] (B2.9, validé par Asthmatix le 5 décembre) Choisir Imposteur, puis Shérif. Regarder : « Nouveau rôle : … » ; bouton de meurtre puis « Tirer » à sa place ; les boutons de l'ancien rôle (« Portail ») ont disparu ; délais repartis en entier.
- [x] (B2.10, validé par Asthmatix le 5 décembre) Choisir Appât : « Modificateur ajouté : Appât », la case passe à « porté » ; le rechoisir : « Modificateur retiré : Appât ».
- [x] (B2.11, validé par Asthmatix le 5 décembre) En réunion : le bouton « Rôle » n'est pas affiché ; il revient après.
- [ ] Une fois mort : « Tu es mort : ton rôle de fantôme ne change pas. », mais les modificateurs changent encore.
- [ ] (C15.3, à renvoyer : le 10 décembre le relevé était bien écrit, mais l'envoi des journaux ne le prenait pas ; corrigé depuis) **Relevé de The Fungle** (étape de cette phase d'essais) : cocher « Relevé de la carte dans un fichier », lancer une partie sur **The Fungle**. **Aucun réglage de tâches particulier** : le relevé liste toutes les tâches possibles de la carte (courtes, longues, communes), avec leurs consoles, étapes et positions, pas seulement celles de la partie. Pendant cette partie, **ouvrir une fois les jumelles** du poste de guet (le journal note alors leur position de départ réelle).
  Regarder : un fichier `ProjetMogus-carte-Fungle.txt` dans `BepInEx\config`, avec les parties « 3 bis » (chaque tâche et ses consoles), « 8 » (carte du joueur, compteurs par salle de la table d'administration) et « 9 » (jumelles : console, caméra, limites). Puis prévenir Claude (il prépare le rééquilibrage de la plage et la table d'administration).
- [x] (B1.10, validé le 8 décembre) **Résumé de fin de partie** : finir n'importe quelle partie (bouton « Fin » ou victoire).
  Regarder : bloc « Résumé de la partie » collé en haut à gauche, lignes alignées à gauche, sans mordre sur le titre « Victoire » ni sur les personnages ; taille lisible.
- [x] (B1.10 et B4.8, validés le 8 décembre) Même écran : pseudo blanc pour un vivant, gris pour un mort ; rôle à la couleur du rôle ; modificateurs entre parenthèses ; tâches « faites/total » en jaune (seul, sur la ligne de l'hôte uniquement, Voleur compris : les joueurs de test n'ont pas de tâches) ; vivants d'abord, morts ensuite.
- [x] (sections faites du 5 au 14 décembre ; restent C1.5 et C1.7 pour le Farceur) Puis, dans cet ordre, les sections Devin maléfique, Voleur, Farceur et Poseur de bombe ci-dessous : ce sont les rôles les plus risqués.

### Deux versions du mod (images IA, images d'artistes) — essais commencés le 22 décembre 2026

Installer la version voulue, jeu fermé : `lancer.ps1 -SansLancer` (IA) ou `lancer.ps1 -SansLancer -Version Artistes`. La version artistes est complète depuis le 22 décembre. Détail : `docs/deux-versions.md`. Les essais V2 à V4 sont les plus risqués. À chaque image d'artiste montrée pour la première fois, le journal écrit « Image « … » : fichier de … , dessin de … » : pour les images d'OpenMoji (bombe, boîte, cœur, larme), le dessin doit être plus petit que le fichier.

- [ ] **V1 (C20.12). Version IA : rien n'a changé, sauf la trace du Ninja (tas de feuilles).** Page d'accueil : « Projet Mogus (OG) » suivi du numéro. Une partie avec « Rôle » : deux ou trois boutons de rôle, une âme du Médium, une trace du Ninja, une flèche du Traqueur.
  Regarder : tout comme en 0.1.13, sauf la trace du Ninja, qui est le tas de feuilles de V4, et l'âme du Médium, qui est le fantôme animé de V2 (le bouton « Interroger » garde son image d'origine). Journal : « Version des images et des sons : IA ».
- [x] (revu le 22 décembre à 18 h, après correction : « le fantôme se voit, il est bien animé », « l'animation fonctionne aussi » ; trouvé un sixième trop petit sur la capture, corps de 62 points pour 73 attendus : taille corrigée puis revue le soir même : « je pense que c'est pas mal ») **V2 (C20.2, C20.8). Fantôme du jeu (Médium) ; l'âme animée est maintenant dans les deux versions, à revoir aussi en version IA.** Page d'accueil : « Projet Mogus (Starlight) ». Hôte Médium, un joueur de test tué par un imposteur, puis une réunion.
  Regarder : le bouton « Interroger » et l'icône du Médium dans l'onglet Rôles portent le fantôme du bouton « Hanter », à la taille des autres ; sur la carte, l'âme est un **fantôme animé**, pâle, à moitié transparent, **de la taille de l'ancienne âme**, au même endroit ; interrogée, elle s'envole comme avant. Journal : « Médium : âme montrée par le fantôme animé du jeu » (ou « en image fixe », ce qui serait un repli à signaler), « Images du jeu : bouton et icône du Médium avec le fantôme ».
- [x] (22 décembre : sur Polus, le sang ne se voyait pas sur la rampe de la Navette, caché par elle ; sang et trace du Ninja rapprochés des joueurs dans les deux versions, revus sur la rampe le 23 décembre à 22 h 02, édition Starlight : « Les gouttes de sang et les feuilles du ninja se voient sur la rampe » (C20.9 validé) ; empreintes du Détective pas revues sur la rampe) **V3 (C20.9). Version artistes : sang.** Hôte portant le Sanglant, tué (ou tueur d'un Sanglant).
  Regarder : gouttes **de la même taille qu'en version IA** (le fichier est carré, l'ancien ne l'était pas), même couleur, même durée. Journal : « Image « ProjetMogus.Resources.Sang.png » : fichier de 256 x 256, dessin de 241 x 156 ».
- [x] (vu le 22 décembre en version artistes : dispositions B et D au journal, « ça a l'air de marcher correctement », le sabre est lisible) **V4 (C20.3). Feuilles du Ninja, maintenant dans les deux versions.** Hôte Ninja : marquer, assassiner ; le refaire à plusieurs endroits. **Reste à voir en version IA**, où le tas remplace l'ancienne image.
  Regarder : un tas de feuilles avec son ombre à la place de la trace, **de la taille de l'ancienne trace**, blanc ou gris très sombre selon la lumière, qui verdit et disparaît comme avant ; deux dispositions, à peu près une fois sur deux chacune ; le bouton montre « Marquer » puis « Assassiner » (deux images). Journal : « Ninja : trace en tas de feuilles, disposition … ».
- [x] (flèches vues le 22 décembre vers 18 h 15 : Chasseur de primes, Vautour et Traqueur « OK » ; flèche du Ninja blanche au lieu de noire, corrigée, revue le 23 décembre à 22 h 02, C20.5 validé : « la flèche du ninja est noire avec des contours blancs. Enfin, gris » ; boutons « Tirer », « Voler » et « Interroger » validés le 23 décembre vers 22 h 10, C20.8 : « Les images des boutons pour le shérif, le voleur et le médium sont tous OK » ; place de « Tirer » et « Voler » corrigée le même soir, **à revoir : C20.13**, au-dessus du bouton Utiliser comme le bouton de meurtre d'un imposteur) **V5 (C20.4, C20.5, C20.8, C20.13). Version artistes : images du jeu.** Shérif et Voleur : bouton avec l'image du bouton Tuer. Traqueur, Vautour, Ninja : flèches de bord d'écran avec la flèche des tâches, **à la couleur du rôle**, de la taille de l'ancienne.
  Journal : « Images du jeu : boutons « Tirer » et « Voler » avec l'image », « Images du jeu : flèches du mod avec la flèche de tâche ».
- [ ] **V6 (C20.10). Version artistes : tailles et places.** Passer les rôles en revue avec « Rôle », en comparant à des captures de la version IA : boutons (même taille, traits fins encore nets : katana, clé, urne), boutons « Rôle » et « Fin » en haut à droite, zoom et dézoom des fantômes, empreintes du Détective, bombe et boîte posées au sol, boîtes du Farceur sur sa carte (image du bouton), icônes des onglets Rôles et Modificateurs (le Médecin a deux boucliers différents, le Trappeur la même image au bouton et au menu), animation et son de trompette des Amoureux.
- [ ] **V7 (C20.11). Évents sur la carte** (The Skeld, « Réseau d'évents étendu », carte ouverte dès les premières secondes de la partie).
  Regarder : les évents s'affichent ; s'ils manquent un instant, ils arrivent sans rouvrir la carte. La version artistes n'a pas de symbole de secours.
- [x] (écran des rôles vu le 22 décembre, 17 h 58 : « le rendu pour les lignes de rôle est parfait » ; résumé des réglages du salon, C20.7, validé le 23 décembre vers 22 h : « Assombri mais le texte est blanc et lisible ») **V9 (C20.6, C20.7). Version artistes : lignes de l'écran des rôles.** Dans le salon, réglages de la partie, onglet des rôles du mod.
  Regarder : chaque ligne un peu plus sombre que la couleur du rôle, **icône bien détachée** (Shérif, Adjoint, Médecin, Traqueur, Trappeur, Éclaireur, Faiseur de portails, Bouffon, Pyromane, Ninja, Morphling, Ingénieur) ; nom du rôle et roue dentée presque blancs ; la roue passe au blanc sous la souris et revient ; rien ne clignote en faisant défiler ni en changeant un nombre. Puis le résumé des réglages du salon (bouton de consultation), onglet des rôles : mêmes lignes assombries. En version IA : rien de changé. Journal : « Écran des rôles : ligne de … en #… », « Résumé des réglages : N ligne(s) de rôle du mod sur M assombrie(s) ».
- [x] (C20.4, validé le 22 décembre) Édition Starlight : flèches du Vautour, du Traqueur et du Chasseur de primes à la couleur du rôle.
- [x] (C20.6, validé le 22 décembre) Édition Starlight : lignes de l'écran des rôles assombries, icônes détachées, texte presque blanc.
- [x] (C20.1, validé le 23 décembre : « Je l'avais déjà vu en testant sur mobile ») **V10 (C20.1). Nom des versions.** Page d'accueil : « Projet Mogus (Starlight) » en version artistes, « Projet Mogus (OG) » en version IA.
- [ ] **V11 (C21.1 à C21.7, D57). MIRA HQ : table d'administration par ailes** (version 0.1.15). **C21.2, C21.3 et C21.4 validés le 23 décembre** : couleurs et couloir en Y gris, du bas d'Office et d'Admin au coin d'entrée de chaque jambe (« C'est parfait pour moi ») ; place des groupes ; chacun compté dans la bonne aile, couloirs sans compteur compris. Restent C21.1, C21.5, C21.6, C21.7 seul et D57 à plusieurs (« il faudra tester ça à plusieurs pour vérifier que ça fonctionne exactement pareil »). Réglage « Table d'administration par ailes » coché par défaut ; carte du jeu en trois couleurs (nord bleu, ouest vert, est orange) ; un groupe de personnages par aile, sans chiffre ; couloirs des ailes comptés, couloir en Y pas montré ; sabotage des communications, carte normale, carte de sabotage et autres cartes inchangés. Au journal : « Table d'administration de MIRA HQ par ailes ».
- [ ] **V8 (D56). Partie mêlée, à plusieurs** : un joueur en version IA, un autre en version artistes (PC ou téléphone sous Starlight).
  Regarder : les deux entrent dans le même salon sans refus ; rôles, modificateurs et réglages identiques chez les deux (comparer l'écran de rôle et le résumé de fin) ; une trace du Ninja, du sang, des empreintes, une âme : au même endroit et aussi longtemps chez les deux ; deux joueurs en version artistes voient **le même** tas de feuilles (comparer deux captures).

### Réglage « Surprise » (version 0.1.16 ; départ, meurtres et fin vus en jeu le 24 décembre 2026)

Tout le monde est imposteur, chacun peut tuer n'importe qui, le dernier survivant gagne ; personne ne voit les autres comme imposteurs. **C'est une surprise pour les testeurs : ne pas en parler, ne pas le mettre dans la procédure.**

Réglages : groupe « Divers », « Surprise » coché ; 5 joueurs de test ; laisser exprès des rôles du mod, des modificateurs, les Amoureux, le bouclier de début de partie et un « Rôle de l'hôte » forcé, pour voir qu'ils sont annulés.

- [ ] Salon : le réglage s'appelle « Surprise », sans autre explication, dans l'onglet du mod et dans le résumé des réglages.
- [x] (vu le 24 décembre, 20 h 40, MIRA HQ, 3 joueurs de test ; l'utilisateur : « Ça fonctionne correctement », puis « Ça fonctionne » ; dans la 0.1.16) Départ : l'introduction montre « Imposteur » avec l'hôte **seul** ; la partie ne s'arrête pas tout de suite.
  Regarder au journal : « Surprise : réglage coché, pas de tirage des rôles. 6 joueur(s), tous Imposteurs », « Rôles forcés en partie de test : ignorés », « Tirage des modificateurs : pas fait », « Surprise : introduction, 6 imposteur(s) dans l'équipe du jeu, réduite à ce joueur seul », « Surprise : fin de partie du jeu retenue ».
- [ ] En partie : seul le pseudo de l'hôte est rouge, ceux des joueurs de test sont blancs, en jeu comme en réunion ; aucun modificateur, aucun cœur d'Amoureux, pas de bouclier arc-en-ciel.
- [x] (24 décembre : trois joueurs de test tués par l'hôte, au journal) Bouton Tuer : il s'allume sur un joueur de test (imposteur lui aussi) et le tue ; le délai de meurtre repart.
- [ ] Réunion : signaler un corps, voter contre un joueur de test ; la partie continue après l'élimination tant qu'il reste deux vivants.
- [ ] Sabotage critique (réacteur ou oxygène) laissé aller au bout : la partie ne s'arrête pas.
- [x] (24 décembre, au journal : « il ne reste que Dederlys en vie ; il gagne », « gagnants (0 d'après les rôles) fixés à : Dederlys » ; une erreur du jeu sans effet, « Could not find StatID … GameResult_9_Wins » : il ne tient pas de statistique pour cette fin) Fin : tuer tout le monde ; au dernier mort, écran de fin « Victoire », bandeau rouge, « Dernier survivant », l'hôte seul à l'écran.
  Regarder au journal : « Surprise : hôte, il ne reste que … en vie ; il gagne », « Surprise : fin de partie annoncée », « Surprise : écran de fin, gagnants (…) fixés à : … ».
- [x] (24 décembre, 20 h 39, première partie à 10 : arrêtée par « Fin » avec neuf vivants, au journal Unity « Endgame for ImpostorDisconnect ») Bouton « Fin » de test en pleine partie « Surprise » : la partie s'arrête quand même.
- [ ] Réglage décoché, partie suivante : rôles, modificateurs et fin de partie habituels (rien ne reste du mode).
- [ ] Cartes : avec « Surprise » coché, la rotation des cartes, les aménagements (The Skeld, Polus…) et les réglages par carte s'appliquent toujours.

### Tirage des rôles par camp (il sert à chaque partie)

Le mod tire désormais lui-même les rôles à la place de MiraAPI. Garder « Rôle de l'hôte » sur Aléatoire et la case « Forcer le rôle d'un joueur de test » décochée, sauf au dernier essai ; 9 joueurs de test, 2 imposteurs.

- [x] (B1.1, validé par Asthmatix le 5 décembre ; textes anglais : C17.1, le 7) Réglages de partie, onglet du mod : groupe « Répartition des rôles » avec « Rôles d'équipier » (4), « Rôles neutres » (1) et « Imposteurs avec un rôle spécial » (1) ; textes en français et en anglais.
- [x] (B1.2, validé par Asthmatix le 5 décembre) Régler « Rôles neutres » sur 2, et dans l'onglet Rôles le Bouffon, le Pyromane et le Vautour à nombre 1, chance 50, et le Voleur (quatrième neutre) à nombre 0. Lancer trois ou quatre parties (bouton « Fin » aussitôt). Regarder dans le résumé de fin : **exactement 2 neutres à chaque partie**, jamais plus, jamais moins.
- [x] (B1.3, validé par Asthmatix le 5 décembre, refait par l'utilisateur le 7) « Rôles neutres » toujours sur 2 ; mettre le Pyromane, le Vautour **et le Voleur** à 0 : une seule partie suffit. Regarder : ligne orange dans le salon (normale ici), **un seul neutre**, et dans le journal « Seulement 1 joueur(s) neutre(s) pour 2 demandé(s) ».
- [x] (B1.4, validé par Asthmatix le 5 décembre) Mettre un rôle d'équipier à 100 % (par exemple le Maire, nombre 1) : il est **présent à chaque partie**. Mettre un autre rôle à chance 0 (nombre 1) : il **ne sort jamais**.
- [x] (B1.5, validé par Asthmatix le 5 décembre) « Imposteurs avec un rôle spécial » sur 1 avec le Ninja et le Poseur de bombe à 100 % : un seul des deux par partie, l'autre imposteur est un simple Imposteur.
- [x] (lu au journal par Claude le 14 décembre, sur neuf tirages) Journal (`LogOutput.log` ou `ProjetMogus-decisions.log`) : un bloc « Tirage des rôles par camp » à chaque partie, avec les réglages, le nombre de joueurs, chaque camp et ses rôles (nombre, chance), les étapes (« … garanti à 100 % », « … tiré au poids 50 parmi … ») et « Attribution : » ; puis le bloc « Rôles attribués » habituel qui dit la même chose.
- [x] (B1.12, validé le 8 décembre ; ordre anglais : C17.2, le 8) Groupe Développement : « Rôle de l'hôte » et « Rôle forcé de ce joueur de test » défilent par ordre alphabétique, « Aléatoire » en premier (É rangé avec E) ; le rôle réglé avant la mise à jour est gardé. Passer le jeu en anglais, rouvrir les réglages : ordre alphabétique anglais, même rôle choisi.
- [x] (B1.9, validé par Asthmatix le 5 décembre) Dernier essai : « Rôle de l'hôte » sur Maire avec le Maire réglé à 0. Regarder : l'hôte est Maire, le journal dit « rôle forcé Maire … placé avant le tirage », et le Maire occupe une des places de « Rôles d'équipier ».
- [x] (B1.6, validé par Asthmatix le 5 décembre) **Avertissement dans le salon.** Réglages valables (par exemple 9 joueurs de test, 2 imposteurs, « Rôles neutres » 2 avec trois rôles neutres réglés) : aucune ligne orange en haut de l'écran. Baisser les joueurs de test à 2 : en moins d'une seconde, ligne orange « Répartition des rôles : tout ne pourra pas être donné » avec par exemple « 2 rôle(s) neutre(s) demandé(s), 1 possible(s) à 3 joueurs ». Regarder : place (haut de l'écran, ne cache ni le bouton « Commencer » ni le compte des joueurs), taille, lisibilité.
- [x] (B1.7, validé le 8 décembre) **Pas plus de rôles d'imposteur que d'imposteurs.** « Imposteurs » du jeu sur 1 : « Imposteurs avec un rôle spécial » ne dépasse pas 1 (bouton + sans effet). « Imposteurs » sur 3 : il monte à 3. Remettre « Imposteurs » sur 1 et fermer le menu : réglage revenu à 1, ligne orange « … réduit de 3 à 1 (pas plus que d'imposteurs) » pendant une dizaine de secondes, et dans le journal « rôles d'imposteur ramenés de 3 à 1 ».
- [x] (B1.7, validé le 8 décembre) Même salon : remettre les joueurs de test, « Imposteurs » du jeu sur 3, puis mettre « Imposteurs avec un rôle spécial » à 3 avec un seul rôle d'imposteur réglé : ligne « 3 rôle(s) d'imposteur demandé(s), 1 réglé(s) : simples Imposteurs à la place ». Corriger le réglage : **la ligne disparaît**. Le journal porte une ligne « Répartition des rôles : avertissement dans le salon : … » à chaque changement, puis « plus d'avertissement ».
- [x] (B1.8, validé par Asthmatix le 5 décembre) **Message au lancement** : lancer une partie avec un avertissement affiché. Regarder : après l'introduction, chez l'hôte, la même ligne orange (« Répartition des rôles : tout n'a pas pu être donné ») pendant une dizaine de secondes ; dans le journal, « Répartition non tenue à ce lancement : … » dans le bloc du tirage. Sans avertissement dans le salon, aucun message au lancement.
- [x] (D2, validé en groupe le 7 décembre) Partie 2 (avec un autre joueur, si l'occasion se présente) : l'autre joueur voit aussi la ligne orange dans le salon.

### Résumé de fin de partie : chaque cause de mort

À cocher au fil des parties des autres sections ; regarder la ligne du mort dans le résumé. Forme attendue : « Bleu - Shérif (Appât) - tué par Rouge - (3/8) », sans tiret en trop quand une partie manque.

- [x] (B1.10, validé le 8 décembre ; D22, à trois le 10) « tué par X » (meurtre ordinaire de l'hôte imposteur).
- [x] (sans repère, validé le 17 décembre) « éliminé par vote ».
- [x] (sans repère, validé le 17 décembre) « a tiré sur un innocent » (hôte Shérif qui tire sur un équipier).
- [x] (B4.5 et B4.7, validés par Asthmatix le 5 décembre ; C4.3, le 9) « a voulu voler un innocent » et « rôle volé par X » (section Voleur) ; un ancien Voleur écrit « Voleur → Imposteur ».
- [x] (B3.7, validé le 7 décembre) « deviné par X » et « s'est trompé de devinette » (section Devin maléfique ; validé le 7 décembre).
- [x] (C6.3, validé le 13 décembre) « n'a pas survécu à X » (section Amoureux).
- [x] (C7.2, validé le 10 décembre) « brûlé par X » : tous les vivants, en gris, quand le Pyromane gagne (section Pyromane).
- [x] (C2.5, validé à quatre le 7 décembre) « a explosé avec la bombe de X » (section Poseur de bombe).
- [x] (B1.17, validé le 8 décembre) « ♥ Amoureux » parmi les modificateurs d'un amoureux (section Amoureux).

### Devin maléfique (le plus risqué : toute l'interface est neuve)

Réglages : « Rôle de l'hôte » sur Devin maléfique ; joueur de test n° 1 forcé en Shérif ; « Vote des joueurs de test » sur Blanc.

- [x] (B3.1, validé par Asthmatix le 5 décembre) Appeler une réunion, attendre la phase de vote. Regarder : un bouton cible à gauche du pseudo de chaque joueur vivant non imposteur, bien placé, à la bonne taille ; rien pendant la discussion.
- [x] (fonds et défilement validés le 8 décembre, B3.2) Cliquer un bouton cible. Regarder : la fenêtre s'ouvre ; une case par rôle, **fond blanc quelle que soit la plaque du joueur**, sans pastille de niveau, nom lisible (les couleurs très claires sont assombries) ; ni « Devin maléfique » ni rôle de fantôme ; Shérif présent même réglé à 0.
- [x] (B3.3, validé le 8 décembre) Choisir « Shérif » sur Test 1 : **le tir part au clic, sans confirmation**. Regarder : Test 1 meurt aussitôt, sa case est barrée ; le vote se termine quand tous les vivants restants ont voté.
- [x] (B3.9, validé le 7 décembre) Votes blancs, devinette juste : le vote du joueur deviné ne compte plus (validé le 7 décembre).
- [x] (B3.10, validé le 8 décembre) « Contre l'hôte », attendre tous les votes sans voter, puis devinette **fausse** : les votes contre l'hôte mort sont rendus, personne n'est éliminé. Journal : « N vote(s) contre … rendu(s) à leur auteur ». Les joueurs de test ne revotent pas : le vote va au bout du temps.
- [x] (B3.4, validé le 7 décembre) Après la réunion : la partie continue, pas de corps pour le joueur deviné (validé le 7 décembre).
- [x] (B3.5, validé le 8 décembre ; C11.6, le 14) Partie suivante : une devinette fausse. Regarder : le Devin meurt (animation de mort), case barrée ; « Nombre de devinettes » (2) et une seule par réunion.
- [ ] « Plusieurs devinettes par réunion » coché : plusieurs devinettes dans la même réunion.
- [x] (B3.6, validé le 7 décembre) Profiter de la mort en réunion : la ligne sous les pseudos passe à la vue des morts (rôle de chacun ; pas de compteur de tâches pour les joueurs de test, qui n'en ont pas).
- [x] (B3.8, validé le 7 décembre) Test 1 forcé en Bouffon, le deviner. Regarder : il meurt sans gagner (validé le 7 décembre).
- [x] (B3.2, validé le 8 décembre sur PC ; reste Android, au doigt) Régler plus de 15 rôles au-dessus de zéro dans l'onglet Rôles. Regarder : **liste qui défile** à la molette (une rangée par cran), en la faisant glisser (souris, doigt sur Android) et par la barre à droite ; les rangées s'effacent proprement en haut et en bas ; le dernier rôle est atteignable.
- [x] (B3.3, validé le 8 décembre) **Faire glisser la liste en partant d'une case : aucun tir.** Si ça rate, le dire tout de suite. Journal : « clic ignoré sur la case…, c'était un défilement ».
- [x] (B3.3 et B3.5, validés seul le 8 décembre ; D18, chez tous les joueurs, à trois le 10) Devinette juste puis devinette fausse : **bruit de meurtre** dans les deux cas, chez tous les joueurs.
- [x] (C9.7, validé le 13 décembre) Bouclier : hôte Médecin, « Bouclier » sur Test 1 ; bouton « Rôle » → Devin maléfique ; en réunion, deviner juste sur Test 1. Avec « Les devinettes ignorent le bouclier du Médecin » : il meurt ; décoché : éclair, rien ne se passe, devinette non comptée. (Validé le 13 décembre, version 0.1.9.)
- [x] (C11.6, validé le 14 décembre, 0.1.10) « Nombre de devinettes » et « Tirs du Devin gentil » descendent jusqu'à « ∞ », sous 1 : une devinette à chaque réunion, sans fin ; à 2, plus de bouton à la troisième réunion.
- [x] (C11.7, validé le 14 décembre, 0.1.10) « Peut viser les imposteurs » (coché par défaut), Test 1 forcé en Ninja : coché, bouton cible à côté de lui et la devinette juste le tue ; décoché, aucun bouton à côté des imposteurs.

### Voleur (changement de rôle en pleine partie : une première)

Réglages : « Rôle de l'hôte » sur Voleur ; joueur de test n° 1 forcé en Imposteur (puis en Shérif).

- [x] (B4.1, validé par Asthmatix le 5 décembre) Avant tout vol : les consoles de vos tâches sont en surbrillance et s'ouvrent ; faire une ou deux tâches. Regarder : la barre de tâches de l'équipage ne bouge pas (journal : « Voleur : … reçoit le rôle de Voleur », barre faites/total).
- [x] (B4.2, validé à quatre le 7 décembre, pseudos en rouge compris) Voler Test 1 (bouton « Voler », touche Tuer, à la place du bouton de meurtre). Regarder : Test 1 meurt ; « Voler » disparaît, bouton de meurtre et sabotage apparaissent ; pseudos imposteurs en rouge. *(Pseudos restés blancs en 0.1.1 ; corrigé en 0.1.2.)*
  Si ça rate : noter quels boutons manquent (le rafraîchissement des boutons après un changement de rôle n'a jamais été vu).
- [x] (B4.3, validé par Asthmatix le 5 décembre) Juste après le vol : le bouton de meurtre est en délai entier, comme après une réunion.
- [x] *(B4.4, validé le 7 décembre ; réparation de sabotage validée le 8.)* Devenu imposteur : vos consoles de tâche ne sont plus en surbrillance et ne s'ouvrent plus ; la liste de tâches garde celles déjà faites. Ouvrir la carte, puis la carte des sabotages. Regarder : les repères jaunes des tâches restantes y sont toujours (journal : « vole le rôle … devenu imposteur »).
- [x] (B4.5, validé par Asthmatix le 5 décembre) Tuer ensuite tous les autres. Regarder : victoire des imposteurs avec le Voleur ; la victime (« rôle volé par X ») n'est pas parmi les gagnants.
- [x] (B4.6, validé par Asthmatix le 5 décembre ; tâches dans le résumé : B4.8, le 8) Test 1 forcé en Shérif, le voler. Regarder : bouton « Tirer » en délai, plus de « Voler » ; la barre de tâches perd les tâches de l'ancien Shérif et gagne les vôtres, celles déjà faites comprises (journal : « devenu équipier », barre avant -> après) ; vos consoles restent ouvertes, finir vos tâches fait avancer la barre ; le résumé de fin montre vos tâches faites/total.
- [ ] Barre de tâches réglée « en réunion » (réglage par défaut) : faire une tâche en Voleur, puis voler Test 1 forcé en Shérif. Regarder : la barre affichée ne bouge pas au vol, seulement à l'ouverture de la réunion suivante (journal : « barre affichée : réglage « en réunion » »). En « jamais » : la barre reste cachée.
- [x] (B4.7, validé par Asthmatix le 5 décembre) Viser un équipier ordinaire. Regarder : la cible survit, le Voleur meurt (« a voulu voler un innocent »).
- [ ] « Peut voler le Shérif » décoché : voler le Shérif tue le Voleur. « Voit aussi loin que les imposteurs » et « Peut emprunter les évents » : vision et évent.
- [x] (C9.4, validé le 14 décembre, 0.1.10) Bouclier : hôte Médecin, « Bouclier » sur Test 1 (forcé Imposteur) ; « Rôle » → Voleur ; voler Test 1. Regarder : rien volé, personne ne meurt, éclair du bouclier.
- [ ] (D63, à plusieurs, corrigé en 0.1.19) Imposteur volé par le Voleur, chez la victime une fois morte. Regarder : plus de bouton « Saboter » (aussi après une réunion et après avoir refermé la carte) ; la touche Carte ouvre la carte ordinaire, sans boutons de sabotage ni de portes ; comme tout fantôme, il ne répare pas non plus un sabotage (journal : « Mort sans camp : bouton « Saboter » caché à … »). Un imposteur mort sans avoir été volé garde le sabotage.

### Farceur (évents créés en pleine partie : une première)

Réglages : « Rôle de l'hôte » sur Farceur, The Skeld d'abord.

- [x] (C1.1, validé le 9 décembre) Poser trois boîtes (« Boîte »). Regarder : boîtes visibles chez lui à 60 %, taille et profondeur (sous les joueurs, au-dessus du sol).
- [x] (C1.2, validé par La Menace le 6 décembre) Appeler une réunion. Après : les boîtes sont des évents ; y entrer, suivre les flèches vers les deux autres, en ressortir.
- [x] (C1.3, validé le 9 décembre) Même partie : à la reprise après la réunion, « Lumières » remplace « Boîte » ; délai et décompte des 10 s sur le bouton ; il ne sert qu'une fois par partie. Avec un Voleur qui prend le rôle ensuite : D30, partie 2.
- [ ] « Lumières », puis tout de suite « Rôle » → Équipier : la vue tombe au minimum, revient seule, progressivement dans les deux sens (D29, à revoir en 0.1.3) ; refaire **dans une autre partie** (une seule coupure par partie) avec « Rôle » → Éclaireur : il voit comme lumières éteintes, pas au minimum.
- [x] (C1.4, validé le 9 décembre) « Rôle » → Imposteur : il ne peut pas entrer dans les boîtes-évents (seul le Farceur le peut).
- [ ] Avec « Réseau d'évents étendu » de The Skeld activé : les flèches des évents de la carte ne mènent pas aux boîtes, et inversement. Si ça rate : bloc « Évents sur la carte » du journal.
- [x] (C1.5, validé le 17 décembre : The Fungle et The Airship ; The Skeld et MIRA HQ le 13 décembre ; Polus avec C1.7) Recommencer sur MIRA HQ, Polus, The Airship et The Fungle : l'évent copié a une autre forme sur chaque carte.
- [x] (C1.7, validé le 17 décembre) Polus : une boîte tout contre la table du bouton d'urgence (Bureau), vers (18,7 ; -18,0) : après une réunion, on y entre et on en sort. Le 17 décembre, boîte en (18,9 ; -17,7), collée à la table : elle fonctionne.
- [x] (C1.6, validé le 9 décembre) Carte ouverte en Farceur : une petite boîte à chaque endroit de pose ; plus rien avec un autre rôle.
- [ ] (C1.10, corrigé en 0.1.12, pas encore vu en jeu) « Évents sur la carte » sur Tout le monde : poser les trois boîtes, passer une réunion, puis « Rôle » → Équipier et ouvrir la carte. Regarder : aucun symbole d'évent à l'endroit des boîtes (le 19 décembre, tous les joueurs voyaient un réseau vert de trois évents). Journal : « … boîte(s) du Farceur écartée(s), montrées au Farceur seul ».
- [x] (C1.8, validé le 14 décembre, 0.1.10) À la troisième boîte, le bouton « Boîte » disparaît tout de suite ; aucun bouton du Farceur jusqu'à la réunion, puis « Lumières ».
- [x] (C1.9, validé le 14 décembre, 0.1.10) Premier délai des boutons : au début de chaque partie, « Boîte » part sur son délai entier (30 s), le même sur toutes les cartes. Vaut pour tous les boutons du mod.

### Poseur de bombe

Réglages : « Rôle de l'hôte » sur Poseur de bombe ; 2 imposteurs, 9 joueurs de test.

- [x] (C2.1, validé à quatre le 7 décembre) Poser une bombe (« Bombe ») au milieu de plusieurs joueurs de test, s'éloigner. Regarder : bombe à moitié transparente chez lui, clignotement qui accélère, explosion à 20 s ; « Délai du bouton Bombe » (30 s) part de la pose.
- [x] (C2.1 et C2.5, validés à quatre le 7 décembre) Regarder : tous les joueurs de test dans le rayon (2) meurent dans la même image et laissent un corps, même derrière un mur ; taille de l'explosion. Résumé : « a explosé avec la bombe de X ».
- [x] (C2.2, validé par l'utilisateur le 7 décembre, 0.1.2) Reposer une bombe, rester dedans. Regarder : l'hôte meurt aussi.
- [x] (C2.2, validé le 9 décembre) Reposer une bombe, se cacher dans un évent tout près. Regarder : l'hôte survit.
- [x] (C2.3, validé par l'utilisateur le 7 décembre, 0.1.2) Une réunion d'urgence pendant le compte à rebours. Regarder : la bombe disparaît dès l'annonce de la réunion, sans exploser.
- [ ] Signaler un corps juste au moment de l'explosion. Regarder : les joueurs touchés meurent quand même, sans corps si la réunion était déjà annoncée.
- [x] (C2.4, validé par l'utilisateur le 7 décembre, 0.1.2) S'approcher à moins d'une unité de sa propre bombe. Regarder : « Désamorcer » apparaît ; rester 3 s : la bombe disparaît sans exploser ; s'éloigner avant la fin annule.
- [ ] Commencer à désamorcer 3 s avant l'explosion : une seule issue (désamorcée ou explosion), noter laquelle.
- [ ] Près de la bombe, ouvrir la carte, puis une tâche (si on en a une à portée). Regarder : « Désamorcer » ne se montre pas par-dessus ; il revient une fois la carte ou la tâche fermée.
- [ ] Appât et Sanglant à 100 % : un Appât tué par la bombe n'est signalé par personne ; un Sanglant tué par la bombe ne laisse pas de traînée.
- [x] (C9.6, validé le 13 décembre) Bouclier : hôte Médecin, « Bouclier » sur un joueur de test ; « Rôle » → Poseur de bombe ; bombe sur lui et un voisin. Regarder : le protégé survit, le voisin meurt. (Validé le 13 décembre, version 0.1.9.)
- [ ] « L'hôte est l'un des Amoureux » et « Les deux amoureux meurent ensemble » : bombe sur le partenaire seul. Regarder : l'hôte meurt aussi ; partenaire et hôte dans le rayon : pas de boucle.

### Échangeur

Réglages : « Rôle de l'hôte » sur Échangeur ; « Vote des joueurs de test » sur Contre l'hôte.

- [x] (C3.1, validé le 9 décembre) En réunion : une case à gauche de chaque pseudo vivant, l'hôte compris ; un clic coche (jaune), un second décoche ; deux au plus.
- [x] (C3.1, validé le 9 décembre) Une case cochée se décoche ; la seconde case cochée lance l'échange sans confirmation (bouton « confirmer » retiré le 9 décembre 2026) : les deux cases passent au vert, plus rien ne se décoche, et ce clic ne vote pour personne.
- [x] (C3.2, validé seul le 9 décembre ; chez les autres joueurs : D33, partie 2) Échanger l'hôte et Test 1. Regarder : aux résultats, les votes contre l'hôte passent sous Test 1, qui est éliminé. Les deux cartes glissent l'une à la place de l'autre en 1,5 s, devant les autres, avec leurs icônes de vote ; essayer deux joueurs de la même colonne, puis de la même ligne.
- [ ] Ligne « Échanges : N » ; faire 2 tâches : N augmente de 1.
- [x] (C3.3, validé le 9 décembre) Bouton d'urgence : fermé, message « L'Échangeur ne peut pas appeler de réunion d'urgence. » ; avec « Peut appeler une réunion d'urgence » coché, il marche.
- [ ] « Ne peut échanger que les autres » : pas de case sur l'hôte.
- [ ] « Rôle » → Imposteur, saboter les lumières puis les communications ; « Rôle » → Échangeur : leurs consoles lui sont refusées.

### Faiseur de portails (suite de l'image du portail)

Réglages : « Rôle de l'hôte » sur Faiseur de portails.

- [x] (B2.3, validé le 7 décembre) Après la réunion qui suit la seconde pose : le Faiseur a **deux boutons, au nom de la salle de chaque portail**, lisibles même si le nom est long. « Utiliser » ne change pas pour lui.
- [x] (B2.4, validé le 7 décembre) Un clic : l'hôte ne bouge plus pendant 2 s, le bouton affiche le décompte, puis il arrive au portail choisi ; **les deux boutons** repartent avec le délai.
- [x] (B2.4 et B2.5, validés le 7 décembre) Sur un portail : le bouton de ce portail est grisé, l'autre marche. Loin des deux : les deux marchent.
- [ ] « Le Faiseur rejoint un portail de n'importe où » décoché : aucun des deux boutons ne marche loin des portails.
- [x] (B2.16, validé le 8 décembre sur The Skeld, couloir et même salle) Portail en extérieur ou dans un couloir : « Près : » et la salle la plus proche. Deux portails dans la même salle : noms suivis de 1 et 2.
- [x] (B2.12, validé le 8 décembre en Devin maléfique, puis passage par « Entrer » en Ingénieur) « Rôle » → Équipier : aucun bouton en plus ; près d'un portail, « Utiliser » devient « Entrer » (icône du portail), au clic comme à la touche ; décompte de 2 s puis délai affichés dessus ; en s'éloignant, « Utiliser » redevient normal.
- [x] (B2.14, validé le 8 décembre) Portail posé juste à côté d'une console de tâche, du bouton d'urgence ou d'une échelle : « Utiliser » sert d'abord à la console ; « Entrer » revient quand elle n'est plus à portée.
- [x] (B2.17, validé le 8 décembre en Adjoint) Aspect d'« Entrer » : en couleurs et sans voile gris quand le passage est possible ; voile et décompte pendant le délai, puis icône nette à la fin.
- [x] (B2.15, validé le 8 décembre) Avec un familier équipé : près du portail, « Entrer » remplace « Caresser », qui revient en s'éloignant.
- [x] (B2.12, validé le 8 décembre en Devin maléfique ; fantômes : D4, à quatre le 7) « Rôle » → Imposteur près d'un portail : « Entrer » marche aussi. Fantôme : pareil.
- [ ] Si « Utiliser » se comporte mal : journal « « Entrer » abandonné sur le bouton « Utiliser » ».
- [x] (B2.6, validé par Asthmatix le 5 décembre) Réunion suivante : « Portails : un joueur de couleur claire/sombre est passé il y a N s. » dans sa discussion.
- [ ] Avec les deux réglages du journal des portails décochés : pseudo, sans durée.
- [x] (B2.7, validé par Asthmatix le 5 décembre) Le scanner de l'infirmerie reste vert et marche toujours (faire la tâche Scan si on l'a).
- [x] (B2.13, validé le 7 décembre) The Airship ou The Fungle (pas de scanner) : le même portail violet s'affiche (plus de bol de rubis).
- [ ] « Attente avant le passage » à 0 puis à 5 s : passage immédiat, puis 5 s.

### Adjoint

Réglages : « Rôle de l'hôte » sur Adjoint ; joueur de test n° 1 forcé en Shérif ; « Vote des joueurs de test » sur Comme l'hôte.

- [x] (C4.1, validé le 9 décembre) Bouton « Menotter » en bas à droite : 3 usages, délai 30 s, rien ne se voit sur la cible.
- [ ] « Promotion en Shérif » sur Tout de suite : éliminer Test 1 (Shérif) par vote. Regarder : l'hôte devient Shérif à la sortie de la réunion ; il garde « Menotter » seulement si « Garde ses menottes une fois promu » est coché.
- [x] (C4.2, validé le 9 décembre avec les réglages par défaut) Même chose avec « Après la réunion suivante », puis avec « Garde ses menottes une fois promu » décoché (valeur par défaut en 0.1.3) : plus de bouton « Menotter ».
- [x] (C4.3, validé le 9 décembre) Résumé de fin : « Adjoint → Shérif », chaque rôle à sa couleur, flèche blanche ; pareil pour « Voleur → … » et « … → Déchu ».

### Croque-mort

Réglages : « Rôle de l'hôte » sur Croque-mort ; « Peut emprunter les évents en traînant » coché (valeur par défaut).

- [x] (C5.1, validé à quatre le 7 décembre) Tuer un joueur de test, « Traîner » près du corps. Regarder : le corps suit juste derrière, sur lui contre un mur ; le bouton devient « Lâcher » ; pas de saisie à travers un mur.
- [x] (C5.2, validé à quatre le 7 décembre) En traînant : impossible de tuer.
- [ ] « Vitesse en traînant » à 50 puis 150 % change bien la vitesse.
- [ ] « Lâcher » : le corps reste là ; l'hôte peut signaler le corps traîné.
- [x] (C5.3, validé à quatre le 7 décembre) Entrer dans un évent avec le corps. Regarder : le corps disparaît, aucun bouton Signaler ; « Traîner » et « Lâcher » inutilisables dans l'évent.
- [x] (C5.3, validé à quatre le 7 décembre) Passer d'un évent à l'autre, puis sortir. Regarder : le corps réapparaît avec lui, puis repasse derrière lui dès son premier pas.
- [ ] Réunion pendant qu'il est dans l'évent avec le corps : « Chance d'un Appât » 100 %, délais du signalement à 10 s ; tuer un joueur de test, le traîner aussitôt dans un évent et y attendre le signalement automatique. Regarder : le transport s'arrête, le corps réapparaît à cet évent. Si aucune réunion ne part depuis l'évent, le noter.
- [x] (C5.4, validé le 13 décembre) L'hôte n'est jamais resté bloqué sur « Lâcher » (ni le 7 ni le 13 décembre).
- [ ] « Peut emprunter les évents en traînant » décoché : pas d'évent en traînant.

### Amoureux

Réglages : « L'hôte est l'un des Amoureux » coché, « Rôle de l'hôte » sur Imposteur, 2 imposteurs, 5 joueurs de test.

- [x] (C6.1, validé par l'utilisateur le 7 décembre, 0.1.2) Début de partie : cœur rose après les deux pseudos, en jeu et en réunion (le caractère ♥ doit s'afficher). La ligne « ♥ Amoureux de X » en bas de l'écran est retirée en 0.1.11.
- [x] (C6.6, validé le 14 décembre, 0.1.11) Révélation du rôle : ligne rose « ♥ Amoureux de X ♥ » sous la description du rôle ; plus de ligne en bas de l'écran.
- [ ] Tuer deux joueurs qui ne sont ni le partenaire ni l'autre imposteur (4 vivants, 2 imposteurs). Regarder : pas de victoire des imposteurs tant que le couple vit.
- [x] (C6.2, validé par l'utilisateur le 7 décembre, 0.1.2) Tuer un joueur de plus (3 vivants). Regarder : écran de fin rose, « Les Amoureux gagnent ».
- [x] (C6.3, validé le 13 décembre) « Les deux amoureux meurent ensemble » coché : tuer son partenaire. Regarder : l'hôte meurt aussi, deux corps, pas de boucle ; « n'a pas survécu à X ». (Validé le 13 décembre, version 0.1.9.)
- [x] Même réglage, « Comme l'hôte », voter contre le partenaire. Regarder : l'hôte meurt aussi, sans corps. (Validé le 14 décembre, version 0.1.10.)
- [x] (C6.4, C6.5, validés le 14 décembre, 0.1.10) Animation de chagrin et sa mélodie, première version : en manche, après un vote, après une devinette. En réunion, les cases de vote cachaient une partie du personnage.
- [x] (C6.9, validé le 14 décembre sur Polus, 0.1.11) Après l'éjection du partenaire, seconde éjection à la tenue de l'hôte : « Y n'a pas supporté de perdre X. »
- [x] (C6.7, validé le 17 décembre) Animation de chagrin refaite à la manière du jeu, en pleine manche : taille et place du personnage (trop gros le 14 décembre, ramené à la taille des victimes du jeu).
- [x] (C6.8, validé le 17 décembre) Plus d'animation de chagrin en réunion (devinette) ni après un vote.
- [x] (C6.10, validé le 17 décembre) Seconde éjection sur The Skeld, MIRA HQ et The Fungle ; sur The Airship, phrase ajoutée à la première éjection.
- [x] (sans repère, validé le 17 décembre) La discussion du couple ne s'ouvre pas pendant l'introduction, seulement une fois la manche commencée.
- [ ] (C6.11, modifié en 0.1.12, pas encore vu en jeu) Couple de deux équipiers : « Rôle de l'hôte » sur Équipier, 1 imposteur, « Vote des joueurs de test » sur « Comme l'hôte ». Éliminer au vote jusqu'à 3 vivants, les deux amoureux encore en vie. Regarder : la partie continue, pas d'écran « Les Amoureux gagnent ». Journal : « aucun des deux n'est imposteur : pas de victoire à eux ». Le 19 décembre, à six, la partie s'arrêtait là.

### Pyromane

Réglages : « Rôle de l'hôte » sur Pyromane, 3 joueurs de test.

- [x] (C7.1, validé le 10 décembre en 0.1.6) « Arroser » près d'un joueur de test : décompte de 1 s sur le bouton ; s'éloigner avant la fin annule et rend le bouton.
- [x] (C7.3, validé à trois le 10 décembre ; C7.4 et C7.5, le 12) Bandeau en bas de l'écran : un personnage par autre joueur, dans sa couleur, sans accessoires ; clair = arrosé, atténué = pas arrosé, tout noir = mort, arrosé ou non (C7.5, modifié et validé le 12 décembre : il était sombre et se confondait avec un non-arrosé). Un joueur tué en pleine manche reste atténué jusqu'à la réunion ; le bandeau reste visible en réunion ; un joueur éliminé passe sombre à la fin de l'écran d'élimination. Plus de pseudo orange ni de ligne « Arrosés ». Une réunion pendant un arrosage l'annule. En jeu, le bandeau est dans le coin en bas à gauche ; en réunion, il reste centré sous les cases de vote (C7.4).
- [x] (C7.2, validé le 10 décembre en 0.1.6, y compris avec un joueur mort) Tous arrosés : le bouton devient « Allumer » (libellé, icône, sans délai). Clic : écran de fin orange « Le Pyromane gagne », personne d'autre parmi les gagnants, les autres « brûlé par X ».
- [ ] Les consoles de tâche lui sont fermées, pas d'évent.

### Médium

Réglages : « Rôle de l'hôte » sur Imposteur, 2 imposteurs, 9 joueurs de test.

- [x] (C8.1, validé le 13 décembre) Tuer un joueur de test ; « Rôle » → Médium ; appeler une réunion. Après : l'âme apparaît là où il est tombé, haute comme la moitié d'un personnage (modifié le 12 décembre ; journal : « âme dessinée à l'échelle 0,43… »), derrière les joueurs. (Validé le 13 décembre, version 0.1.9.)
- [x] (C8.1, validé le 13 décembre) « Interroger » à côté de l'âme : rester 1 s ; s'éloigner annule. En bas de l'écran, seulement « L'âme de … a répondu », 5 s, sans la réponse ; la réponse n'est écrite que dans sa discussion, à la réunion suivante, chez lui seul (« mort il y a N s » compté jusqu'à la réunion). Journal : « Réponse gardée pour sa discussion… », puis « réponse écrite dans sa discussion… ». Par défaut, l'âme reste et répond de nouveau, comme dans Better Other Roles ; journal : « l'âme de … reste ».
- [ ] « Chance que l'âme réponde par une blague » à 50 %, « Chance d'une information en plus » à 100 % : plusieurs âmes, plusieurs sortes de réponses ; « Une seule question par âme » : l'âme s'en va après sa réponse.
- [x] (C8.8, validé le 17 décembre) Nouvelle âme : petit personnage pâle à auréole, sans pieds, au bas de drap ondulé, tourné vers la gauche, lisible sur sol clair comme sombre ; avec « Une seule question par âme », l'âme qui a répondu s'envole en zigzag et s'efface en 1,5 s.
- [x] (C13.5, nouveau le 12 décembre) Onglet « Projet Mogus » des options du jeu, « Couleur claire ou sombre » (actif par défaut) : en réunion, sous chaque pseudo, « C » ou « O » (« L » ou « D » en anglais), au bout de la ligne du rôle s'il y en a une ; même classement que l'indice de couleur du Médium. Journal : « Réunion : ligne sous les pseudos (… lettre clair/sombre (C/O) = oui) ». (Validé le 13 décembre, version 0.1.9.)

### Vautour

Réglages : « Rôle de l'hôte » sur Imposteur, 2 imposteurs, 9 joueurs de test, « Corps à manger pour gagner » sur 2.

- [x] (C8.2 et C8.7, validés le 12 décembre) Tuer deux joueurs de test (dont un derrière un mur) ; « Rôle » → Vautour. Regarder : flèches brunes vers les corps ; plus de ligne « Corps mangés », mais un compteur « 2 » sur le bouton « Manger », qui baisse à chaque corps ; à 0, victoire.
- [x] (C8.2, validé le 12 décembre) « Manger » : vise un corps proche, pas à travers un mur ; le corps disparaît et ne peut plus être signalé.
- [x] (C8.7, validé le 12 décembre) Second corps : écran de fin brun « Le Vautour gagne ».
- [x] (C8.5, corrigé en 0.1.4, validé le 8 décembre 2026) « Corps à manger pour gagner » sur 4 : la partie continue à « 3/4 », victoire au quatrième corps. Le 8 décembre, victoire à 3 malgré un réglage à 4.
- [x] (C8.6, validé le 8 décembre) Signes vitaux : l'affichage change quand le corps est mangé.
- [x] (C11.5, corrigé en 0.1.4, validé le 8 décembre 2026) Même défaut ailleurs : « Durée du morph » sur 20 s, l'apparence tient 20 s. Journal : « prend l'apparence de … pour 20 s ».
- [ ] (sans repère, ajouté le 19 décembre) Journal : une ligne « Vautour : N flèche(s) vers les corps affichée(s), contre M avant (…) » à chaque meurtre, corps mangé, réunion. Le 19 décembre, un Vautour a dit ne pas avoir eu de flèche vers un corps : à relire dans son journal si cela se reproduit.
- [x] (C7.6, validé le 20 décembre à 11 h 05 : reproduit par Dederlys le matin, corrigé, revu ; dans la 0.1.13) Sabotage des communications : « Rôle » → Imposteur, saboter les communications, « Rôle » → Vautour puis Pyromane. Le 20 décembre : « Arroser » et « Manger » marchaient, mais chaque bouton du mod (« Rôle » et « Fin » compris) portait le symbole des communications coupées du jeu, ce qui les faisait croire inutilisables. Regarder : plus de symbole sur aucun bouton du mod pendant le sabotage ; les boutons marchent toujours. Journal à l'ouverture de la partie : « Boutons du mod : symbole des communications coupées retiré de N bouton(s) sur N ».
- [ ] Évent permis, puis refusé avec « Peut emprunter les évents » décoché (réglage peut-être lu une seule fois : relancer le jeu si besoin et le noter).

### Traqueur

Réglages : « Rôle de l'hôte » sur Traqueur, 2 imposteurs, 9 joueurs de test.

- [x] (C8.3, validé le 13 décembre) « Traquer » un joueur de test : bouton grisé ensuite ; flèche violette vers lui.
- [ ] « Oublier le joueur suivi après une réunion » coché : bouton rendu après la réunion.
- [x] (C8.3, validé le 13 décembre) « Rôle » → Imposteur, tuer le joueur suivi et un autre ; « Rôle » → Traqueur. Regarder : flèche vers le corps du suivi (si le suivi est oublié au changement de rôle, le noter) ; « Corps » : délai 30 s, une flèche blanche par corps pendant 5 s, décompte sur le bouton. (Validé le 13 décembre, version 0.1.9.)

### Détective

Réglages : « Rôle de l'hôte » sur Détective, 2 imposteurs, 9 joueurs de test.

- [ ] (C8.4 : couleur des empreintes validée le 13 décembre ; un joueur de test immobile cache les siennes, la traînée se regarde à plusieurs, D48) Empreintes sous chaque joueur, même immobile, à sa couleur ; sous les joueurs, au-dessus du sol ; taille ; effacement en 5 s.
- [ ] « Empreintes anonymes » : empreintes grises. Pas d'empreinte en réunion.
- [x] (C8.4, validé le 13 décembre) « Rôle » → Imposteur, tuer ; « Rôle » → Détective ; signaler tout de suite : « Rapport du corps : … couleur claire/sombre. » Avec « Le rapport donne le nom du tueur jusqu'à » au-dessus de 0 : le nom. Un corps de plus de 20 s : « trop ancien ». (Validé le 13 décembre, version 0.1.9.)

### Médecin

Réglages : « Rôle de l'hôte » sur Médecin, 2 imposteurs, 9 joueurs de test.

- [x] (C9.1, validé par l'utilisateur le 7 décembre, 0.1.2) « Bouclier » sur un joueur de test : compteur à 1, puis bouton grisé ; contour bleu clair autour du protégé.
- [x] (C9.2, validé le 9 décembre ; D31, à trois le 10) « Rôle » → Imposteur, tuer le protégé. Regarder : meurtre annulé, éclair bleu, nouvel essai possible aussitôt. Cliquer très vite une trentaine de fois : l'écran redevient normal moins d'une seconde après le dernier clic.
- [ ] Refaire pendant un sabotage du réacteur : le voile rouge du jeu continue, puis s'arrête avec lui.
- [x] (C9.4, C9.5, validés le 14 décembre, 0.1.10) Même chose en Shérif (« Tirer », sur un protégé **imposteur** : sur un innocent, c'est le Shérif qui meurt) et en Ninja (« Assassiner ») : annulé ; le Ninja ne se téléporte pas (regarder ses traces).
- [x] (C9.8, validé le 13 décembre) « Rôle » → Chasseur de primes : le protégé n'est jamais la prime.
- [x] (C9.3, validé le 13 décembre) Tuer un autre joueur (en Imposteur), « Rôle » → Médecin, signaler : « Rapport du Médecin : X a été tué il y a N s. » dans sa discussion. (Validé le 13 décembre, version 0.1.9.)
- [x] (C9.9, validé le 13 décembre) « Le bouclier agit » sur Après une réunion : meurtre possible avant la réunion, plus après ; sur Tout de suite, vu après une réunion : contour seulement après la réunion. (Validé le 13 décembre, version 0.1.9.)
- [x] (C9.10, validé le 13 décembre) Mort du Médecin : en Shérif, tirer sur un équipier non protégé ; l'hôte meurt et le contour du protégé disparaît.
- [x] (C9.11, validé le 9 décembre) « Comme l'hôte », voter contre le protégé : il est éliminé, le bouclier ne protège pas du vote.
- [x] (C9.12, entendu à trois le 10 décembre, validé le 12) Son d'erreur du jeu avec l'éclair bleu, chez le tueur seulement ; en rafale, il se répète sans bégayer ; il s'entend sur toutes les cartes.

### Ingénieur

Réglages : « Rôle de l'hôte » sur Imposteur, 2 imposteurs.

- [x] (C10.1, validé par Asthmatix le 10 décembre) Saboter, puis « Rôle » → Ingénieur. Regarder : bouton d'évent ; « Réparer » avec son compteur, grisé hors sabotage ; un clic répare, le compteur baisse d'un seul.
- [ ] Un sabotage par sorte et par carte : lumières, oxygène, réacteur, communications, sismique (Polus), hélicoptère (The Airship) ; MIRA HQ et The Airship surtout.
- [ ] Le champignon de The Fungle et les portes ne sont pas réparés.

### Éclaireur

- [x] (C10.2, modifié et validé le 12 décembre) « Rôle de l'hôte » sur Éclaireur : sa vision ne suit que ses deux réglages, lus comme la vision des équipiers du jeu ; la vision des équipiers n'y change rien. Exemple : équipiers à x0,50, Éclaireur à x1,00 et x0,75 : il voit deux fois plus loin qu'eux lumières allumées (comparer avec « Rôle » → Équipier). Réglé plus bas que les équipiers, il voit moins loin qu'eux (voulu). Journal : « rayon de vision … changé … réglages du rôle x… ; la vision des équipiers, x…, n'entre pas dans le calcul ».
- [x] (C10.2, partie lumières, validé par Asthmatix le 10 décembre) « Rôle » → Imposteur, saboter les lumières, « Rôle » → Éclaireur : rayon réduit (0,5), pas au minimum.

### Morphling

Réglages : « Rôle de l'hôte » sur Morphling.

- [x] (C11.1, validé à quatre le 7 décembre) « Échantillon » sur un joueur de test : ligne « Échantillon : X » ; le bouton devient « Morph » (libellé et icône).
- [x] (C11.1, validé à quatre le 7 décembre) « Morph » : l'hôte prend pseudo, couleur, chapeau, visière, tenue et animal de X pendant 10 s (« Apparence de X : n s »), puis reprend les siens.
- [ ] Appeler une réunion pendant un morph : vraie apparence dès l'ouverture ; après, échantillon perdu et délai entier.

### Trappeur

Réglages : « Rôle de l'hôte » sur Trappeur ; « Joueurs notés avant que le piège soit révélé » sur 2.

- [ ] (C11.2, commencé) « Rôle » → un autre rôle, marcher sur son piège : retenu, bruit de fer, piège visible du joueur pris (validé le 9 décembre). Reste, à plusieurs : un joueur qui n'est ni le Trappeur, ni pris, ni mort ne voit jamais le piège, même plein.
- [ ] « Piège » : le piège à loup se voit chez lui (taille, profondeur) ; ligne « Pièges : 0/5 ».
- [ ] Poser le piège sur deux joueurs de test serrés (rayon 0,35 depuis la 0.1.3 : il faut être dessus). Regarder : après 5 s, ils sont notés (journal), le piège est révélé.
- [ ] Réunion suivante : « Piège n° 1 : … » dans sa discussion (rôles), puis le piège disparaît. Refaire avec « Bon ou mauvais » et « Les pseudos ».
- [ ] Finir 2 tâches : un piège de plus ; réserve pleine, le piège gagné est perdu.

### Chasseur de primes

Réglages : « Rôle de l'hôte » sur Chasseur de primes.

- [x] (C11.3, validé le 9 décembre) Ligne rouge « Prime : X (60 s) » en bas, lisible, cachée en réunion ; la prime change à la fin du temps et après chaque réunion.
- [x] (C11.3, validé le 9 décembre) Flèche rouge vers la prime, mise à jour toutes les 15 s.
- [x] (C11.3, validé le 9 décembre) Tuer la prime : délai de 2,5 s, nouvelle prime. Tuer quelqu'un d'autre : délai du lobby + 15 s qui tient jusqu'au bout ; cercle partiel du bouton au délai suivant.
- [ ] Avec « L'hôte est l'un des Amoureux » : le partenaire n'est jamais la prime.

### Devin gentil

Réglages : « Rôle de l'hôte » sur Devin gentil ; joueur de test n° 1 forcé en Imposteur ; « Tirs du Devin gentil » à 2.

- [x] (sans repère, validé le 17 décembre ; bouton cible sur un imposteur vu avec C11.4 le 9 décembre) En réunion : bouton cible sur tous les autres vivants, imposteurs compris ; « Devin gentil » absent de la liste.
- [x] (C11.4, validé le 9 décembre) Test 1 forcé sur un rôle d'imposteur précis (« Imposteur » ne force que le camp) : deviner ce rôle le tue aussitôt. Comme le Devin maléfique : liste blanche qui défile, pas de confirmation, bruit de meurtre.
- [x] (sans repère, validé le 17 décembre) Deviner faux : le Devin gentil meurt.

### Caméléon

Réglages : « Chance du Caméléon » 100 %, « Nombre de Caméléons » 15.

- [x] (C12.6, validé le 9 décembre) Tous visibles à la fin de l'introduction et à la sortie d'une réunion ; les 3 s partent de là.
- [x] (C12.1, validé le 9 décembre, aide aux daltoniens activée) Les joueurs de test (immobiles) s'effacent après 3 s, en 1 s, jusqu'à 0 % ; pseudo compris.
- [ ] L'hôte immobile se voit à 50 % au moins ; il redevient opaque dès qu'il bouge ; chronomètre relancé après une réunion et une sortie d'évent.
- [ ] Avec « Rôle » sur Ninja puis sur Morphling : pas de conflit d'opacité visible (l'invisibilité du Ninja passe avant).

### Sanglant

Réglages : « Chance du Sanglant » 100 %, « Nombre de Sanglants » 15 ; « Rôle de l'hôte » sur Imposteur.

- [x] (C12.2, validé à quatre le 7 décembre) Tuer un joueur de test et marcher : gouttes à la couleur de la victime, à ses pieds, pendant 10 s ; chacune s'efface en 10 s ; rien à l'arrêt.
- [ ] Pas de goutte dans un évent ; une réunion efface tout.

### Départage

- [x] (C12.4, validé à quatre le 7 décembre) « Chance du Départage » 100 %, « Vote des joueurs de test » sur Aléatoire, réunions répétées jusqu'à une égalité en tête. Regarder : l'éliminé est celui choisi par le Départage, sans icône de vote en plus, sans mention d'égalité.
- [ ] Bouton « Rôle » → Départage pour le porter soi-même : texte du modificateur.
- [ ] (C12.7 seul, D51 à plusieurs, nouveau en 0.1.12, pas encore vu en jeu) Même essai que C12.4 : quand le Départage tranche, le texte de l'éjection finit par « (Départage) » ; rien de plus quand il n'y a pas d'égalité ou qu'il ne tranche pas. Journal : « l'hôte annonce que le vote a été tranché » puis « mention « (Départage) » ajoutée ». À revoir à plusieurs : la mention s'affiche chez tous.

### Appât

Réglages : « Chance d'un Appât » 100 %, « Nombre d'Appâts » 15 ; « Rôle de l'hôte » sur Imposteur.

- [x] (C12.3, validé le 13 décembre) Délai minimum 2, maximum 8 : plusieurs meurtres, délais différents (journal). Si c'est encore toujours 8 s, le dire.
- [ ] (délai 0 et éclair orange validés le 17 décembre ; reste le réglage décoché) Délai 0 : signalement immédiat ; éclair orange puis écran normal ; « Prévenir le tueur par un éclair » décoché : pas d'éclair.
- [x] (sans repère, validé le 17 décembre) Hôte Shérif, joueur de test n° 1 forcé en Imposteur : tirer sur lui, l'hôte signale aussi.
- [ ] Où est rangé le groupe « Appât » ; texte du modificateur chez l'hôte Appât ; page de l'encyclopédie.
- [ ] (C12.8, modifié en 0.1.22) **Corps mangé par le Vautour pendant le délai : pas de signalement.** Délai minimum et maximum sur 10 s. Tuer un joueur de test, puis aussitôt « Rôle » → Vautour et « Manger » le corps. Regarder : aucune réunion à la fin des 10 s. Journal : « Vautour : le corps mangé est celui d'un Appât… » puis « Appât : fin du délai de 10 s, pas de signalement : le Vautour a mangé le corps pendant le délai ». Contre-essai : même meurtre sans manger, la réunion part à 10 s. À revoir à plusieurs (tueur et Vautour différents).

### Maire

- [x] (cas simple validé début décembre, sans repère : voir « Ce qui est déjà validé » dans la procédure) « Rôle de l'hôte » sur Maire, « Blanc » : deux icônes au nom du Maire ; vote blanc doublé.
- [ ] Maire avec « Votes anonymes » : deux icônes grises.

### Bouffon et neutres morts

- [x] (sans repère, validé le 17 décembre ; hôte Devin gentil, Test 1 tué par une devinette plutôt qu'éliminé) Bouffon à 1 et 100 % dans l'onglet Rôles, joueur de test n° 1 forcé en Imposteur, 1 imposteur, hôte Équipier, « Comme l'hôte » : éliminer Test 1. Regarder : victoire de l'équipage, le Bouffon n'est pas parmi les gagnants.
- [ ] (gagnants et tâches du Bouffon hors du total validés le 17 décembre ; reste : tâches d'un équipier mort gardées, aucun équipier n'étant mort) Hôte Imposteur tue le Bouffon, puis se fait éliminer (« Contre l'hôte »). Regarder : le Bouffon mort n'est pas parmi les gagnants ; journal : ses tâches hors du total, celles d'un équipier mort gardées.

### Ligne sous les pseudos en réunion et réglages du joueur

- [x] (C13.1, validé par Asthmatix le 10 décembre) Roue dentée, onglet « Projet Mogus » : quatre boutons sous « Sous les pseudos en réunion », texte qui tient dans chaque bouton ; bulle au survol dans la langue du jeu (essayer en anglais et en français).
- [x] (C13.2, validé par Asthmatix le 10 décembre ; nom de couleur : C13.4, le 12) En réunion vivant : rappel du rôle à sa couleur, tâches en jaune ; pas de chevauchement avec le pseudo, le nom de couleur du mode daltonien, les icônes de vote.
- [x] (C13.3, validé par Asthmatix le 10 décembre) Changer un réglage en pleine réunion : la ligne suit.
- [x] (B3.6, validé le 7 décembre) Mort (devinette fausse, voir Devin) : rôle de vivant de chacun, pas « fantôme » ; le compteur « (3/8) » se vérifie à plusieurs.
- [x] (C13.6, validé le 14 décembre, 0.1.10) Lettre clair/sombre entre parenthèses : « Shérif (3/8) · (C) », « (O) · Rouge » ; une ligne trop longue pour la case est réduite pour tenir, sans déborder ni passer sur deux lignes.

### Familiers des morts

- [ ] (C14.1) « Familiers des morts cachés aux vivants » coché, hôte Imposteur : tuer un joueur de test qui a un familier. Regarder : le familier reste jusqu'à la réunion suivante, puis disparaît ; tout de suite pour un éliminé. Les joueurs de test n'ont pas de familier (vérifié dans le code le 17 décembre) : à faire en partie 2.
- [ ] (C14.1, D15, corrigé en 0.1.12, pas encore vu en jeu) Le 19 décembre, à six, aucun familier de mort n'a jamais été caché (26 réunions). Le mod relève maintenant les familiers à chaque reprise de manche après une réunion. Journal, chez chaque joueur : « Familiers des morts : reprise de la manche, réglage actif, vous êtes vivant ; N familier(s) caché(s) à ce relevé (« nom » de X (mort) ou sans joueur relié, en (x ; y)) ». Si N reste à 0 alors qu'un familier de mort est à l'écran, envoyer le journal : la ligne dit ce que le jeu garde du familier.

### Dézoom des fantômes (C18, nouveau en 0.1.12, vu en jeu le 20 décembre ; tâches en vue éloignée refaites en 0.1.13)

Réglages : « Divers » → « Dézoom des fantômes (équipiers et neutres) » coché (par défaut), « Rôle de l'hôte » sur Équipier, 2 imposteurs.

- [x] (C18.1, validé le 20 décembre) Vivant : aucun bouton « − » ni « + ». Se faire éliminer au vote (« Comme l'hôte », voter contre soi), puis à la reprise : bouton « − » en haut à droite, au bout de la rangée (carte, paramètres). Journal : « Dézoom des fantômes : bouton « − » affiché ».
- [x] (C18.2, validé le 20 décembre) « − » : vue deux fois plus loin à chaque clic, toujours centrée sur le fantôme ; « + » apparaît dès le premier clic. Au dernier cran (la carte entière se voit d'où que l'on soit), « − » disparaît. « + » jusqu'au bout : retour à la vue du jeu, « + » disparaît. Journal : « N cran(s) de dézoom sur cette carte, demi-hauteurs de vue 3,0 → 6,0 → … ».
- [x] (C18.3, validé le 20 décembre, après la correction des boutons et de la liste des tâches) Vue éloignée : l'interface (boutons, liste des tâches, carte, paramètres) garde sa taille et sa place à l'écran, et tous les boutons répondent là où on les voit. Noter tout élément déplacé, trop petit ou qui ne répond pas. Journal : « interface agrandie X fois pour garder sa taille à l'écran ».
- [x] (C18.3, validé le 20 décembre avec le « mode tâche » de la 0.1.13 ; tâches vues et tâches qui restent : ligne plus bas) Vue éloignée, faire une tâche (bouton Utiliser, ou clic sur la console) : la tâche s'ouvre à sa taille habituelle **et la vue reste éloignée derrière elle** ; la tâche se fait jusqu'au bout. À refaire pour chaque sorte de tâche, à chaque cran : fils, carte à glisser, téléchargement, astéroïdes, tri, etc. ; noter celles qui se comportent mal (glisser trop sensible, objets mal placés). Même chose en ouvrant la carte. Journal : « la tâche s'ouvre hors de l'interface, sa fenêtre est agrandie X fois », ou « s'ouvre dans l'interface, déjà agrandie avec elle ».
- [x] (C18.2, validé le 20 décembre) Vue éloignée, à chaque cran, en descendant puis en remontant : « + », « − », « Fin », « Rôle », paramètres, discussion et carte gardent leur écart ; la liste des tâches reste en haut à gauche. Corrigé le jour même (les boutons se resserraient à chaque rangement, la liste des tâches sortait de l'écran).
- [x] (C18.3, validé le 20 décembre, installation de 12 h 36) Tâches en vue éloignée, « mode tâche » : la tâche s'ouvre à sa taille habituelle et se fait comme dans le jeu, le décor reste éloigné derrière elle, la fenêtre se ferme sans rétrécir. Vu par Dederlys sur téléchargement, clés, carte d'embarquement, wifi, arbre, fils, carte à glisser, ordures, constantes vitales et table d'administration. Reste à voir : astéroïdes, moteur, filtre à oxygène, dériver le courant, labyrinthe, tâches de The Airship et de Mira HQ.
- [ ] (C18.4, à plusieurs : seul, personne n'ouvre de réunion une fois l'hôte mort) Vue éloignée, une réunion commence : la réunion s'affiche normalement, et la vue est celle du jeu à la reprise. Journal : « vue du jeu et taille de l'interface remises (réunion ou éjection à l'écran) ».
- [ ] (C18.1 ; fantôme imposteur sans bouton : vu le 20 décembre ; restent le neutre et le réglage décoché) Mort en imposteur (« Rôle de l'hôte » sur Imposteur) : aucun bouton. Mort en neutre (Bouffon, Pyromane) : boutons présents. Réglage décoché : aucun bouton.
- [ ] (C18.2) Chaque carte : au dernier cran, toute la carte se voit depuis un coin de la carte (The Airship et The Fungle surtout : le plafond peut couper). Journal : « carte de L sur H, d'après les salles du vaisseau ».

### Bouclier de début de partie (C19, nouveau en 0.1.12, vu en jeu le 20 décembre ; n'arrête plus la devinette en 0.1.13)

Réglages : « Divers » → « Bouclier de début de partie » sur « Un joueur au hasard » puis « Premier mort de la partie précédente », durée 80 s ; « Rôle de l'hôte » sur Imposteur, 2 imposteurs, 9 joueurs de test.

- [x] (C19.1, validé le 20 décembre) « Un joueur au hasard » : au début de la première manche, un joueur a un contour arc-en-ciel qui change de teinte. Journal : « X est protégé pendant 80 s (réglage sur « Un joueur au hasard ») ».
- [x] (C19.1, validé le 20 décembre) À côté du protégé : le bouton Tuer reste gris, aucun délai ne part ; un autre joueur à portée peut être tué. Après 80 s : le contour disparaît, le protégé se tue normalement. Journal : « retiré des cibles du bouton de meurtre », puis « est fini (durée écoulée) ».
- [x] (C19.1, validé le 20 décembre) Une réunion pendant le bouclier : le décompte continue (une réunion ouverte à 60 s : le bouclier finit 20 s plus tard, en pleine réunion) ; le protégé peut être éliminé au vote.
- [x] (C19.3, validé le 20 décembre) « Premier mort de la partie précédente » : première partie, personne n'est protégé (journal : « pas de partie précédente dans ce salon »). Tuer un joueur de test en premier, finir (« Fin »), relancer : ce même joueur est protégé. Journal de la première partie : « X est le premier mort de cette partie ».
- [x] (C19.2, validé le 20 décembre : Tuer, Tirer, Voler et Assassiner gris, bombe sans effet) « Rôle » → Shérif, Voleur : « Tirer » et « Voler » gris sur le protégé. « Rôle » → Ninja : le marquer est permis, « Assassiner » reste gris tant que le bouclier dure, sans téléportation ni marque perdue. Poseur de bombe : le protégé dans le rayon survit (journal : « le bouclier de début de partie le protège »). Le 20 décembre (Dederlys, seul) : « Tuer », Shérif, Ninja et bombe validés ; reste le Voleur.
- [x] (C19.4, validé le 20 décembre, installation de 12 h 36 : Test 6, Ingénieur sous bouclier, deviné et tué en réunion ; modifié le jour même à la demande de Dederlys) Le bouclier n'arrête plus la devinette. « Rôle » → Devin maléfique pendant le bouclier, puis réunion. Regarder : le protégé a son bouton cible comme les autres ; une devinette juste le tue, contour arc-en-ciel ou non. Journal : « Devin : … porte le bouclier de début de partie, qui n'arrête pas la devinette ».
- [ ] (D53, à plusieurs) Le contour arc-en-ciel se voit chez tous ; le premier mort est bien retrouvé à la partie suivante alors que les numéros de joueur ont changé.

### Scanner de l'infirmerie

- [x] (C14.2, validé à quatre le 7 décembre) « Scan : position aléatoire sur le scanner » : scanner plusieurs fois ; jamais coincé contre un mur, écart ni trop petit ni hors du scanner ; animation visible avec « Tâches visuelles ».

### Cartes

- [x] (C15.1, validé par Asthmatix le 10 décembre) The Airship avec « Table d'administration désactivée » de The Skeld coché : la table de The Airship marche ; sur The Skeld, elle reste bloquée.
- [x] (C15.2, validé par Asthmatix le 10 décembre) « Évents sur la carte » sur Tout le monde, The Skeld : symbole = image de l'évent fermé du jeu, teintée, couleurs lisibles.
- [x] (validé début décembre, sans repère : voir « Ce qui est déjà validé » dans la procédure) « Signes vitaux en Communications » marche toujours.
- [ ] Si le jeu propose The Skeld inversée : signes vitaux en Communications et table d'administration.

### Jumelles de The Fungle (seul, avec l'outil de développement)

Réglages de carte de The Fungle : les six réglages « Jumelles : … » et « Reflet des jumelles : … » sont actifs par défaut (un à la fois, éjection après 5 s, délai de 20 s pour l'éjecté, vue commune, reflet pour tout le monde après 2 s). Carte The Fungle à 100 %, 3 joueurs de test ou plus. Groupe « Développement » : « Jumelles de The Fungle (essai seul) ».

- [ ] Réglages : le groupe de The Fungle montre les six réglages (les deux réglages d'éjection seulement si « un seul joueur à la fois » est coché) ; textes en français et en anglais.
- [x] (C16.1, validé le 9 décembre) Outil coupé : ouvrir les jumelles, déplacer la vue, fermer, rouvrir. Regarder : **la vue reprend où elle a été laissée** ; journal « Jumelles : première ouverture de la partie… », « … vue reprise en (x ; y), là où le précédent l'a laissée ».
- [x] (C16.1, validé le 9 décembre ; D26, à trois le 10 ; reste Android) Ouvrir et fermer les jumelles dix fois sans déplacer la vue : elle ne bouge pas. Puis pousser la vue contre chaque bord : elle s'arrête à la limite. Journal : « fenêtre ouverte, vue en … comme prévu », jamais « au lieu de », et « limite de la vue lue sur la carte (29 points) » (à regarder aussi sur Android).
- [ ] Partie suivante : la vue repart de la position de départ du jeu (pas de celle de la partie d'avant).
- [x] (C16.2, validé à quatre le 7 décembre ; délai sur le bouton : C16.4, le 12) Outil sur « Un joueur de test les réclame » : ouvrir les jumelles et attendre. Après 2 s, Test 1 est amené au poste de guet ; regarder **sur la fenêtre des jumelles** « Quelqu'un attend les jumelles : 5 s » qui décompte (place et lisibilité du texte : réglées sans voir l'écran), puis la fenêtre se ferme seule et « Éjecté des jumelles » s'affiche ; près des jumelles, **le bouton « Utiliser » (icône de la sécurité) montre le délai de 20 s qui décompte**, comme un bouton de rôle.
- [ ] Tout de suite après : recliquer sur les jumelles → « Jumelles : vous pourrez les reprendre dans N s ». Rester à côté : pendant ce temps, Test 1 les regarde à l'endroit que vous avez laissé ; **si vous êtes dans le cadran depuis 2 s, flèche jaune vers le poste de guet et « Reflet des jumelles »**. Test 1 les rend au bout de 30 s (journal « Outil des jumelles : … il les rend »).
- [x] (C16.3, validé le 9 décembre) Outil sur « Un joueur de test les reprend après vous » : ouvrir les jumelles, placer la vue sur un endroit facile à rejoindre, fermer. 3 s plus tard Test 1 les prend (journal). Marcher jusqu'à l'endroit vu : **flèche et libellé « Reflet des jumelles »** après 2 s dans le cadran, plus rien en sortant (journal « reflet affiché pour … depuis 2,0 s dans le cadran de Test 1 », « reflet retiré … hors du cadran » ; sorti avant 2 s : « pas de reflet »).
- [ ] Même outil, pendant que Test 1 regarde : revenir aux jumelles et cliquer. Regarder : « Jumelles occupées : à vous dans 5 s » qui décompte, puis la fenêtre s'ouvre seule à la fin (Test 1 éjecté, journal « délai de 20 s pour lui seul »). Variante : s'éloigner avant la fin du décompte → « Jumelles : attente annulée », Test 1 les garde.
- [ ] « Reflet des jumelles : qui le voit » sur Imposteurs : hôte équipier dans la zone → rien ; hôte imposteur (bouton « Rôle ») → reflet. Sur « Imposteurs et neutres » : hôte Bouffon ou Vautour → reflet. Sur Personne : jamais.
- [ ] « Jumelles : éjection après » sur 0 : cliquer pendant que Test 1 regarde → « Jumelles occupées », pas de décompte.
- [ ] Appeler une réunion pendant un décompte : décompte et messages disparaissent ; après la réunion, plus personne n'a les jumelles (journal « réunion : jumelles libres »).
- [ ] Le déplacement de la vue n'est ni ralenti ni limité dans le temps (décision de l'utilisateur).

### Outils, profils, tirage des cartes

- [ ] Plusieurs rôles réglés et un rôle forcé : chaque joueur reçoit un rôle, aucun rôle réglé ne disparaît (ligne « Rôles attribués » du journal).
- [x] (B1.11, validé le 8 décembre) « Meurtre propre à la carte » (B1.11) : plus de nombre d'imposteurs dessous ; délai réglé à 60 s sur The Skeld, il repart de 60 s après un meurtre ; le nombre d'imposteurs reste celui du jeu.
- [x] (B1.14, validé le 8 décembre) Cocher une famille d'une carte reprend à chaque fois les réglages de base ; un preset rechargé garde ses propres valeurs.
- [x] (B1.15, validé le 8 décembre sur PC, sans erreur au journal en fermant le menu depuis une page ; reste Android, au doigt) Onglet Modificateurs en lignes, Amoureux compris : alignement, titres des colonnes, − et +, roue et retour, défilement, preset rechargé ; sur Android aussi, au doigt. Journal : « Onglet Modificateurs : liste construite, 5 lignes ». Si l'ancienne liste s'affiche : « affichage en lignes impossible » ou « ModifiersUpdate introuvable ».
- [x] (B1.16, validé le 8 décembre sur PC ; à revoir sur un petit écran et sur Android) Icône à gauche du nom, onglets Rôles et Modificateurs : présente sur les 24 rôles et les 5 modificateurs, même taille, ne touche pas le nom, coupée au bord en faisant défiler. Voir aussi le résumé des réglages du salon et le guide des rôles, où MiraAPI la reprend. Journal, s'il en manque une : « pas d'icône pour ».
- [x] (B1.17, validé le 8 décembre pour les modificateurs ; la partie « Rôles » ne sera pas essayée : l'utilisateur ne mélange pas les rôles du jeu et ceux du mod) Partage des modificateurs : Appât, Sanglant et Caméléon à 15 et 100 %, Départage et Amoureux à 1 et 100 %, 10 joueurs : 1 Départage, 1 couple, et 2 ou 3 de chacun des autres. Journal : « Tirage des modificateurs », « Partage par tours ». Rôles : Ingénieur du jeu à 15 et 100 %, deux rôles d'équipier du mod à 100 %, 3 rôles d'équipier : un de chaque.
- [x] (B1.18, validé le 8 décembre sur PC, jeu en anglais ; reste Android) Panneau du rôle, sous les tâches : description sur plusieurs lignes, dans les deux langues, onglet accessible pour refermer. Textes les plus longs : Ninja, Poseur de bombe, Médecin. À voir aussi sur Android.
- [x] (B1.19, validé le 8 décembre 2026) Tâches en double (The Skeld, 3 communes) : carte ouverte et fermée plusieurs fois, les deux exemplaires faits, le repère jaune disparaît. Journal : « Carte : N repère(s) de tâches en double enlevé(s) ».
- [x] (C12.5, validé le 8 décembre) Partie de test : le bouton « Modificateurs » montre le modificateur porté ; il est aussi dans le résumé de fin.
- [x] (D45, validé à trois le 10 décembre) Partie normale : pas de bouton « Modificateurs », chez l'hôte comme chez les autres ; les Amoureux gardent le cœur après leurs pseudos ; le résumé de fin montre les modificateurs de tous. Journal : « Bouton « Modificateurs » : … caché : … ».
- [x] (validé le 8 décembre) Couleur des pseudos avec le bouton « Rôle » (B4.9) : hôte Équipier, Test 1 forcé en Imposteur ; « Rôle » → Imposteur : pseudo de Test 1 en rouge ; → Équipier : de nouveau blanc.
- [x] (B1.13, validé le 8 décembre) Réglages du mod ouverts et groupes dépliés sans plantage ; les chances de carte ont leur curseur et la ligne « Total des chances ».
- [x] (B1.20, validé le 9 décembre) Page du mod des réglages : « Rôles » et « Modificateurs » côte à côte, rien ne dépasse du cadre ; de retour à la page du jeu, les trois grands boutons reviennent.
- [x] (C17.1, validé à quatre le 7 décembre) Jeu en anglais : tous les textes du mod passent en anglais.
- [ ] Onglet Profils : texte, profil surligné, place du bouton « Enregistrer dans ».
- [ ] « Tirer la carte au sort » avec « Jamais deux fois la même carte de suite » : jouer plusieurs soirées, Claude compte les sorties de Polus dans `ProjetMogus-decisions.log`.

### Parcours conseillé (partie 1)

Réglage commun : 2 imposteurs, 9 joueurs de test, « Familiers des morts cachés aux vivants » coché. Prévenir Claude après chaque séance.

1. The Skeld, hôte Faiseur de portails : image du portail, anneaux, section Faiseur ; bouton « Rôle » ; scanner. Fin : résumé.
2. The Fungle avec « Relevé de la carte dans un fichier » (ouvrir une fois les jumelles) : hôte Farceur (section Farceur sur cette carte), puis « Rôle » → Imposteur, Ingénieur, Éclaireur pour les sabotages de The Fungle. Puis la section « Jumelles de The Fungle » avec l'outil de développement, sur ses deux valeurs.
3. Hôte Devin maléfique, Test 1 Shérif : devinette juste, puis fausse (ligne des morts en réunion, familiers) ; partie suivante Test 1 Bouffon, avec bouclier posé d'abord en Médecin.
4. Hôte Voleur, Test 1 Imposteur, puis Shérif, puis un équipier ; bouclier via « Rôle » → Médecin.
5. Hôte Poseur de bombe, Appât et Sanglant à 100 %, hôte amoureux : toute la section, bouclier via « Rôle ».
6. Hôte Imposteur qui tue cinq joueurs de test, puis « Rôle » tour à tour : Médium, Vautour, Traqueur, Détective, Médecin (rapport), Croque-mort ; sabotages pour l'Ingénieur et l'Échangeur ; une réunion entre deux pour les âmes.
7. Hôte Échangeur (votes), puis Maire, puis Départage par le bouton « Rôle » (votes aléatoires).
8. Hôte Adjoint (Test 1 Shérif, promotion) ; Amoureux (2 imposteurs, 5 joueurs de test) ; Pyromane (3 joueurs de test) ; Bouffon.
9. Hôte Morphling avec Caméléon à 100 %, puis « Rôle » → Trappeur, Chasseur de primes, Devin gentil ; Polus et The Airship pour les cartes restantes.

---

## Partie 2 — Avec d'autres joueurs

Ne restent ici que les essais où il faut l'écran ou les gestes d'un autre joueur.

### À faire en premier

- [ ] (D70, nouveau en 0.1.23) **Poseur de bombe : temps avant l'explosion.** Le Poseur pose une bombe et s'éloigne ; à faire aussi avec un Poseur sur Android.
  Regarder : son bouton « Bombe » affiche en rouge les secondes qui restent, lisibles sur un téléphone ; l'explosion arrive chez tous quand son compte est au bout, à une seconde près ; les autres ne voient aucun chiffre.
- [ ] (D67, nouveau en 0.1.22) **Journal de partie de l'hôte.** Une soirée ordinaire ; l'hôte garde le dossier `BepInEx\config\ProjetMogus-games`.
  Regarder : un fichier par partie, fini par `end` et `winners`, sans ligne `error` ; morts, votes, sabotages (auteur compris) et gagnants conformes à la soirée ; `vent`, `move` et `chat` pour les autres joueurs ; personne ne remarque rien en jeu.
- [ ] (D68, nouveau en 0.1.22) **Faits des joueurs.** Réglage « Journal de partie : faits des joueurs » coché. Chacun ouvre une tâche ou une console, un imposteur ferme des portes.
  Regarder : une ligne `fact` de sorte `reporting` par joueur à chaque partie, Android compris ; `task_opened`, `window_opened`, `doors_closed` avec le bon joueur ; aucune ligne `error` d'évènement `fact_unreadable` ; réglage décoché : plus de `fact` des autres joueurs.
- [ ] (D69, modifié en 0.1.22) **Appât mangé par le Vautour.** Un Appât est tué, le Vautour mange le corps avant la fin du délai : aucune réunion, le tueur n'est pas désigné.
- [ ] (D65, corrigé en 0.1.21) **Amoureux : tâches du couple avec un imposteur.** « Chance d'avoir un couple » et « Chance qu'un amoureux soit imposteur » à 100 %, « Les deux amoureux meurent ensemble » décoché. Les équipiers finissent leurs tâches, sauf l'équipier amoureux, qui n'en fait aucune.
  Regarder : la barre de tâches se remplit sans les siennes, et l'équipage gagne aux tâches dès que les autres ont fini (les morts comptent). Journal de chacun : « Amoureux : tâches (annonce du couple) : … sortent du décompte de l'équipage ». Vu deux fois en défaut le 26 décembre (parties de 22 h 06 et de 23 h 46, 0.1.20).
- [ ] (D66, corrigé en 0.1.21) **Amoureux : les tâches recomptent à la mort de l'un des deux.** Mêmes réglages. L'imposteur amoureux est tué ou éjecté (ou l'un des deux quitte la partie) avant que les autres aient fini.
  Regarder : la barre de tâches redescend aussitôt (le total reprend les tâches de l'équipier amoureux) ; l'équipage ne gagne aux tâches que quand lui aussi a fini. Journal : « Amoureux : tâches (mort de …) : le couple n'est plus vivant au complet … recomptent ».
- [x] (D17, validé à quatre le 7 décembre) **Tâches sous les pseudos en réunion, vues par un mort** : « (3/8) » pour les équipiers seulement, nombres justes.
- [x] (D17, validé par l'utilisateur le 7 décembre, 0.1.2) Les morts voient en réunion la progression des tâches de tous.
- [x] (D17, validé à quatre le 7 décembre) **Tâches de tous les joueurs dans le résumé** : chacun fait quelques tâches, puis fin de partie. Regarder : compteur juste « faites/total » pour chaque équipier, vivant ou mort, et pour le Voleur ; aucun pour les imposteurs et les autres neutres (tâches fausses) ; les mêmes nombres chez l'hôte et chez les autres.
- [x] (D1, validé par l'utilisateur le 7 décembre, 0.1.2 : même résumé chez tous) À chaque partie : **chez un joueur qui n'est pas l'hôte**, le résumé de fin de partie et la ligne sous les pseudos s'affichent comme chez l'hôte.
- [x] (D3, validé par l'utilisateur le 7 décembre, 0.1.2) Voleur non-hôte qui vole un imposteur : chez tous, il devient imposteur ; les imposteurs se voient en rouge des deux côtés ; la fin de partie le compte dans son nouveau camp.
- [x] (D20, validé à trois le 10 décembre) Un seul modificateur par joueur, Amoureux compris. Journal de l'hôte : « Modificateurs tirés (un seul par joueur… ».
- [ ] (D21, à revoir en 0.1.3) Joueur volé : « Déchu » sous son pseudo pour les morts en réunion ; « rôle → Déchu » dans le résumé.
- [ ] (D24, à revoir en 0.1.3) Boîtes du Farceur à 60 % : taille, et bas de la boîte au même endroit qu'avant.
- [x] (D22, validé à trois le 10 décembre) Dernier imposteur tué par le Shérif : « tué par X » dans le résumé, pas « mort ». Essai possible seul : hôte Shérif, un seul imposteur, joueur de test.
- [x] (D19, validé à trois le 10 décembre) Faiseur de portails : avant l'activation, les autres vivants ne voient pas les portails ; le Faiseur et les fantômes les voient à moitié transparents ; tout le monde les voit ensuite.
- [x] (D4, validé à quatre le 7 décembre) Faiseur de portails : après la réunion, **près d'un portail, « Utiliser » devient « Entrer » chez tous**, fantômes compris ; personne d'autre que le Faiseur n'a de bouton en plus.
- [x] Farceur (validé par l'utilisateur le 7 décembre, 0.1.2) : boîtes visibles des autres seulement après une réunion ; passage d'une boîte à l'autre ; « Lumières » coupe la vue des gentils.
- [x] (7 décembre, 0.1.2) Un Voleur ne peut pas entrer dans les boîtes-évents du Farceur.
- [ ] (D5, deux imposteurs nécessaires) Un autre imposteur non plus ; il voit le Farceur en sortir.
- [ ] (D29 et D30, à revoir en 0.1.3) Lumières du Farceur, vues d'un équipier : noir progressif en 1 s, retour progressif en 1 s après les 10 s ; une seule coupure par partie, aussi pour un Voleur qui prend le rôle après.
- [x] (D6, validé par l'utilisateur le 7 décembre, 0.1.2) Poseur de bombe : les autres voient la bombe après 3 s et reçoivent « Désamorcer » à moins d'une unité ; l'explosion tue chez tous les mêmes joueurs.

### Médecin (le protégé ou le Médecin est un autre joueur)

- [x] (D32, validé à trois le 10 décembre) Réglages par défaut : le protégé voit son contour 15 s après la pose, pas avant ; les autres vivants ne le voient jamais ; le Médecin et les fantômes le voient tout de suite.
- [ ] (D40 et D41, commencés le 10 décembre : « Tout le monde » et « Protégé et Médecin » validés, reste « Médecin seul » ; tentatives vues chez les vivants, restent les fantômes) « Bouclier vu par » (trois valeurs) et « Le protégé voit les tentatives de meurtre » : ce que voit le protégé sur son écran.
- [x] (D44, première moitié, validée à trois le 10 décembre) Shérif protégé (un autre joueur) qui tire sur un innocent : il meurt quand même.
- [ ] (D44, seconde moitié) Amoureux protégé dont le partenaire meurt, avec « Les deux amoureux meurent ensemble » : il meurt quand même.
- [ ] (D39) « Bouclier perdu à la mort du Médecin » (activé par défaut en 0.1.3) : Médecin tué, éliminé au vote, puis parti ; le contour disparaît et le protégé peut être tué. Décoché : il reste protégé.
- [x] (D7, validé par l'utilisateur le 7 décembre, 0.1.2 ; l'imposteur était l'hôte) Un imposteur échoue sur le protégé posé par un Médecin non-hôte.
- [ ] (D43) État du bouclier partagé : un imposteur non-hôte échoue sur le protégé posé par un Médecin non-hôte.
- [x] (D42, validé à trois le 10 décembre) « Le bouclier agit » sur Tout de suite, vu après une réunion : le meurtre échoue dès la pose, mais le protégé ne voit son contour qu'après une réunion.
- [ ] (D64, corrigé en 0.1.19) **Contour qui passait à la partie suivante.** Une partie avec un Médecin qui pose son bouclier, puis une autre partie dans le même salon, sans bouclier posé. Regarder : aucun contour bleu clair sur personne dans la seconde partie, ni en direct ni aux caméras, chez aucun joueur. Journal de chacun, au retour au salon : « Médecin : bouclier de la partie finie oublié (retour au salon) ».

### Ingénieur

- [ ] L'Ingénieur dans un évent : l'imposteur (un autre joueur) voit tous les évents entourés de bleu (« Évents surlignés pour les imposteurs »).

### Croque-mort

- [x] (D8, validé par l'utilisateur le 7 décembre, 0.1.2) Le corps suit chez les autres.
- [ ] Un autre joueur signale le corps traîné ; Croque-mort tué (Shérif) : le transport s'arrête, le corps reste là (arrêt à la mort vu au journal le 7 décembre).
- [ ] (B1.21, reste à plusieurs) Le Croque-mort ne peut pas tuer tant qu'il traîne un corps : son bouton de meurtre est grisé.
- [x] (D8, validé par l'utilisateur le 7 décembre, 0.1.2) Croque-mort qui entre dans un évent avec le corps, change d'évent et ressort : chez un autre, le corps disparaît (impossible à signaler), puis réapparaît avec lui à la sortie.
- [ ] Vautour face au Croque-mort : il mange le corps traîné (le transport s'arrête) ; il ne voit ni ne mange le corps tant qu'il est dans l'évent.
- [ ] Voleur qui vole le Croque-mort en train de traîner, et Adjoint qui le menotte : noter ce que devient le corps et le bouton « Lâcher ».

### Poseur de bombe

- [ ] Explosion au moment même où une réunion est annoncée : le joueur touché meurt chez tous, sans corps si la réunion était déjà annoncée ; les deux écrans d'accord.
- [ ] Un autre joueur désamorce en 3 s ; désamorçage qui finit au moment de l'explosion : même issue chez tous.
- [ ] Bombe qui explose alors que le Poseur est déjà mort (tué par un autre).
- [ ] Voleur qui vole le Poseur pendant que la bombe tourne, et Adjoint qui menotte le Poseur : noter le sort de la bombe et des boutons.

### Effets vus par un autre joueur

- [ ] **Shérif** : tir et mort (de la cible ou du Shérif) vus par les autres.
- [x] (D9, validé le 7 décembre par l'utilisateur) **Ninja** : un équipier ne voit rien pendant l'invisibilité ; les deux traces arrivent chez lui.
- [ ] **Appât** : la réunion montre le tueur comme celui qui a signalé.
- [x] (D12, validé à trois le 10 décembre : déroulé vu par les autres joueurs) **Pyromane** non-hôte : la liste des arrosés est juste chez l'hôte (« Allumer » au bon moment, victoire acceptée).
- [x] (D12 et D18, validés à trois le 10 décembre : déroulé vu par les autres joueurs) **Devin maléfique** non-hôte : tout le déroulé vu chez un autre (bouton, mort, case barrée, votes rendus).
- [ ] (D50, nouveau en 0.1.11) **Amoureux** non-hôte : l'annonce du couple arrive, cœurs chez les deux. À la révélation du rôle, il lit « ♥ Amoureux de X ♥ » sous la description ; la discussion du couple ne s'ouvre qu'une fois l'introduction finie.
- [ ] (D25, nouveau en 0.1.3) Amoureux : discussion du couple en manche, dans les deux sens, texte libre et discussion rapide ; rien chez les autres vivants ; lue par les fantômes ; bouton bien placé dans la rangée en haut à droite (Android compris), retiré à la mort d'un des deux, revenu après une réunion et après les caméras de Polus. Seul : « L'hôte est l'un des Amoureux » montre déjà le bouton et son propre message.
- [ ] (D49, nouveau en 0.1.11) Amoureux éjecté par le vote, avec « Les deux amoureux meurent ensemble » : tous les joueurs voient ensuite une seconde éjection à la tenue du partenaire, « Y n'a pas supporté de perdre X. » ; la manche ne reprend qu'une fois, après elle.
- [ ] **Échangeur** non-hôte : votes déplacés, pseudos colorés et cartes qui changent de place (D33, 0.1.3) chez tous. Votes déplacés vus en 0.1.2 le 7 décembre avec l'hôte Échangeur.
- [x] (C12.4, validé par l'utilisateur le 7 décembre, 0.1.2) **Départage** : égalité à plusieurs, le vote du Départage l'emporte ; résultat envoyé sans « égalité » (journal).
- [x] (D10, validé à quatre le 7 décembre) **Morphling** : le morph vu par un autre (pseudo, couleur, tenue) ; Morphling tué pendant un morph : son corps a sa vraie couleur.
- [ ] (D46, corrigé en 0.1.6) Morphling tué pendant un morph : son corps et son nom redeviennent les siens chez tout le monde, tout de suite.
- [x] (D12, vu par le groupe le 7 décembre, 0.1.2) **Caméléon** : un joueur distant immobile s'efface, puis réapparaît dès qu'il bouge.
- [x] (D35, validé à trois le 10 décembre ; trouvé par Z-Storm) **Caméléon et Ninja**, aide aux daltoniens activée dans les réglages du jeu de celui qui regarde : le nom de couleur disparaît avec le joueur et revient avec lui ; Caméléon tué pendant qu'il est invisible : les fantômes voient son nom de couleur.
- [ ] **Caméléon** : avec un Morphling ou un Ninja Caméléon.
- [x] (D12, vu par le groupe le 7 décembre, 0.1.2) **Sanglant** : les gouttes du tueur se voient chez les autres.
- [ ] (D34, à revoir en 0.1.3) **Trappeur** : longer un piège armé sans marcher dessus : rien ; marcher sur le dessin : pris.
- [ ] **Trappeur** : un vrai joueur qui marche sur le piège armé est noté (il s'annonce lui-même) et retenu 5 s ; révélation vue de tous ; un joueur dans un évent n'est pas noté.
- [x] (D4, validé par l'utilisateur le 7 décembre, 0.1.2) **Faiseur de portails** : passage vu d'un autre, anneaux violets chez tous.
- [ ] **Faiseur de portails** : joueur tué pendant l'attente : il ne passe pas ; réunion pendant l'attente : passage annulé.
- [x] (D36, vu par l'utilisateur le 7 décembre, 0.1.2) **Adjoint**, « Promotion en Shérif » sur Après la réunion suivante : Shérif tué, l'Adjoint devient Shérif à la fin de la réunion et garde ses menottes restantes.
- [ ] (D37, à voir en 0.1.3) Résumé de fin, chez tous : « Adjoint → Shérif » pour l'Adjoint promu ; volé ensuite, « Adjoint → Shérif → Déchu ».
- [x] (D36, vu par l'utilisateur le 7 décembre, 0.1.2) « Garde ses menottes une fois promu » décoché : le nouveau Shérif n'a plus « Menotter ».
- [ ] (D36, 0.1.3) Le nouveau Shérif a son bouton de tir et s'en sert ; pas de promotion si un Voleur a pris le rôle de Shérif et vit encore.
- [ ] **Adjoint** (clic sur Tuer annulé et blocage de 15 s vus au journal le 7 décembre ; évent testé aussi ; restent Signaler, D11, et le bouton de rôle, B1.21) : la cible menottée clique Tuer, évent, Signaler, bouton de rôle, corps : clic annulé, « Menotté : n s », boutons bloqués 15 s ; tâches, urgence, sabotage libres ; sortie d'évent possible ; menottes en attente gardées après une réunion.
- [ ] **Médium** : mort sans tueur (Shérif qui se trompe) : seulement rôle et ancienneté.
- [ ] **Traqueur** : flèche qui suit un joueur qui se déplace (toutes les 5 s).
- [ ] (D48) **Détective** : empreintes d'un joueur qui marche ; aucune sous un joueur dans un évent.

### Jumelles de The Fungle (avec un vrai second joueur)

- [x] (D13, validé à trois le 10 décembre) A regarde aux jumelles, B (non-hôte) clique dessus : chez B « Jumelles occupées : à vous dans 5 s », chez A « Quelqu'un attend les jumelles : 5 s » sur la fenêtre ; à la fin, A est éjecté (20 s de délai pour lui seul), la fenêtre de B s'ouvre **à l'endroit où A regardait**.
- [ ] A quitte de lui-même pendant le décompte de B : B les obtient tout de suite, sans délai pour A.
- [ ] A et B cliquent presque en même temps sur des jumelles libres : un seul les obtient, l'autre lance le décompte (même résultat sur les deux écrans).
- [x] (D27, validé à trois le 10 décembre) Pendant que A regarde, B entre dans le **cadran** : flèche et « Reflet des jumelles » chez B après 2 s. A dit à voix haute quand il voit B : pas de reflet tant que B est caché par le cache noir.
- [x] (D26, validé à trois le 10 décembre) Cinq passages de main entre A et B : la vue reste sur la carte, au même endroit chez les deux.
- [ ] (D28, à revoir en 0.1.3) Un mort ouvre les jumelles pendant que A regarde : sa fenêtre s'ouvre tout de suite, A garde les siennes sans message, la vue de A ne bouge pas, aucun reflet causé par le mort.
- [ ] Mort de A pendant qu'il regarde, ou A qui quitte la partie : jumelles libérées, décompte de B annulé (« Jumelles : attente annulée »).
- [ ] Mort de B pendant son décompte : A garde les jumelles, plus de message chez A.

### Divers

- [ ] (D16) Résumé : un joueur qui quitte la partie (« a quitté la partie »).
- [ ] Ligne sous les pseudos : un mort en réunion ordinaire (après un vrai meurtre).
- [ ] (D15) Familiers : un fantôme voit toujours les familiers des morts ; les vivants non. Corrigé le 19 décembre (voir « Familiers des morts », partie 1) : c'est à plusieurs que l'essai se fait, les joueurs de test n'ayant pas de familier.
- [ ] (D52, corrigé en 0.1.12) Amoureux : une partie avec un couple, puis une partie sans couple (chance à 0). Regarder : aucun cœur, chez personne, dans la seconde. Journal de chacun au retour au salon : « le couple de la partie finie est oublié ».
- [ ] (sans repère, corrigé le 19 décembre) « L'hôte est l'un des Amoureux » laissé coché en ligne, chance du couple à 0 : pas de couple. Journal de l'hôte : « coché mais ignoré, la partie n'est pas locale ».
- [ ] (D55, à reproduire, vu chez Kae le 19 décembre) En réunion, ouvrir puis fermer le guide des rôles pendant que d'autres votent. Regarder : les marques « a voté » des autres joueurs sont bien là au retour.
- [ ] (D54, nouveau en 0.1.12) Dézoom des fantômes à plusieurs : un équipier mort dézoome, fait une tâche en vue éloignée (elle compte chez tous), puis une réunion commence et s'affiche normalement chez lui. Un imposteur mort n'a ni « − » ni « + ».
- [x] (D14, validé le 7 décembre par l'utilisateur) Scanner : « Scan : plusieurs joueurs à la fois » : deux joueurs scannent ensemble, pas de file d'attente.
- [ ] (D23, à revoir en 0.1.3) Tâche Scan : Polus, 30 courtes, tâches visuelles désactivées : chaque joueur a au moins un scan. Journal : « Tâche Scan : limite du jeu … levée » et « Scans reçus : … » ; aucun avertissement « n'a pas pu être levée » (à regarder aussi sur Android, autre compilation du jeu).
- [x] (D38, validé à trois le 10 décembre) Connexion : la région « Modded EU (MEU) » est déjà choisie au premier lancement ; les amis entrent avec le code et restent dans le salon.
- [x] (D47, validé à trois le 10 décembre, 0.1.7 ; corrigé depuis : la partie se lançait sans imposteur) Lancer à 3 joueurs avec 1 imposteur : le bouton « Commencer » est actif, la partie se lance chez les trois, avec un imposteur.

### Corrections de la 0.1.18 (après la partie à six du 25 décembre)

- [ ] (D58) Jeu fermé à l'animation de meurtre : plusieurs parties avec des tueurs au rôle du mod. Regarder : le jeu de la victime ne se ferme pas, l'animation se joue. Journal de la victime : « Animation de meurtre : le tueur … a un rôle du mod ; ses animations propres (aucune) sont remises… » ; une fois par séance « Rôles du mod : à chaque rôle donné… » ; plus de « Error with kill animation » de MiraAPI.
- [ ] (D59) L'Échangeur choisit deux joueurs puis quitte avant la fin du vote : échange non appliqué (journal : l'Échangeur n'est plus « vivant et présent »). Le Maire vote puis quitte : son vote ne compte pas double.
- [ ] (D60) Amoureux, couple imposteur et équipier vivants : un équipier quitte et son départ amène l'égalité. Regarder : la partie continue (raison `CrewmateDisconnect` retenue comme `ImpostorsByKill`).
- [ ] (D61) Pyromane : la cible quitte pendant l'arrosage. Journal : « arrosage de … annulé (la cible a quitté la partie) ; le bouton est de nouveau utilisable ».
- [ ] (D62) Appât tué qui quitte pendant le délai : le tueur signale quand même.
- [ ] (C25.1 à C25.3, seul) Victoire ordinaire du Vautour, du Bouffon, du Pyromane : une seule fin de partie, aucune ligne « Victoire en attente ».
- [ ] (sans repère, ne se provoque pas exprès) L'hôte quitte à l'instant d'une victoire du Vautour, du Bouffon ou du Pyromane : le nouvel hôte l'annonce 3 s après. Journal du nouvel hôte : « Victoire en attente : … L'hôte d'alors ne l'a pas annoncée… ».

### Nettoyages de fin de partie (version 0.1.19, repères C26.1 à C26.6)

Rien de ce qui suit n'a été vu en jeu. Chaque point se fait sur deux parties de suite dans le même salon ; la plupart se font aussi seul, avec les joueurs de test et le bouton « Fin ».

- [ ] (C26.1) **Bombe.** Poser une bombe et finir la partie avant qu'elle explose (bouton « Fin », ou vote). Relancer une partie. Regarder : aucune explosion au lancement, personne de mort avant l'introduction. Journal, au retour au salon : « Poseur de bombe : bombe encore en place à la fin de la partie oubliée, sans explosion ».
- [ ] (C26.2) **Portails.** Poser les deux portails, passer une réunion, finir la partie. Dans le salon, marcher partout. Regarder : « Utiliser » ne devient jamais « Entrer », personne n'est déplacé. Journal : « Faiseur de portails : 2 portail(s) de la partie finie oublié(s) ».
- [ ] (C26.3) **Pièges.** Poser un piège, finir la partie, relancer. Regarder : personne n'est retenu ni n'entend le piège au lancement. Journal : « Trappeur : 1 piège(s) de la partie finie oublié(s) ».
- [ ] (sans repère) **Sanglant.** Finir la partie pendant une traînée de sang. Regarder : aucune goutte dans le salon.
- [ ] (C26.4) **Bouclier de début de partie** (réglage sur « Premier mort » ou « Au hasard ») : finir la partie avant la fin de sa durée. Regarder : pas de contour arc-en-ciel dans le salon ni à la partie suivante sur un autre joueur.
- [ ] (C26.5) **Morphling.** Finir la partie pendant un morph. Regarder : sur l'écran de fin et dans le salon, chacun a sa propre apparence.
- [ ] (sans repère) **Adjoint, Farceur, jumelles de The Fungle.** Finir une partie avec des menottes en attente, des boîtes posées, un joueur aux jumelles ; relancer. Regarder : rien de la partie d'avant (ligne « Menotté », boîtes, message « attente annulée »).
- [ ] (C26.6) **Non-régression** : une partie ordinaire avec ces rôles se déroule comme avant (bombe qui explose, portails empruntés, pièges, menottes, boîtes devenues évents).

### Parcours conseillé (partie 2)

1. À deux, The Skeld : A Médecin, B Imposteur puis Shérif ; A Ingénieur dans un évent ; à chaque fin, résumé et ligne chez le non-hôte, puis B quitte la partie.
2. A Voleur non-hôte, B Imposteur ; puis A Faiseur de portails (B passe, se fait tuer pendant l'attente) ; puis A Farceur, B équipier.
3. A Poseur de bombe, B qui désamorce ou appelle une réunion au moment de l'explosion ; puis A Croque-mort, B Vautour, Shérif, Voleur, Adjoint.
4. The Fungle à deux : section « Jumelles de The Fungle » (A et B tour à tour occupant et demandeur).
5. Partie libre à plusieurs avec Caméléon, Sanglant, Appât, Amoureux, Trappeur, Adjoint, Échangeur, Devin, Pyromane, Médium, Traqueur, Détective réglés : cocher ce qui se voit.

### Réglage « Surprise » à plusieurs

- [ ] Chaque joueur se voit seul imposteur à l'introduction, et voit les autres en blanc (demander à chacun après la partie).
- [ ] Un joueur qui n'est pas l'hôte tue un autre joueur ; deux joueurs se tuent presque en même temps (au pire : « Aucun survivant », bandeau gris, tout le monde en « Défaite »).
- [ ] Le dernier survivant voit « Victoire », les autres « Défaite » ; un joueur qui quitte la partie ne compte plus parmi les vivants.
- [ ] Élimination par vote avec « Confirmer les éjections » : le texte du jeu donne le nombre d'imposteurs restants, ce qui évente la surprise ; à décider si on le cache.

---

## Ce que cette liste ne couvre pas

- **Android** : bloqué, Starlight refuse de lancer avec le jeu 2026.12.1 et ne charge que les mods approuvés (voir PLAN.md, point ouvert 2). Tous les essais seront à refaire sur téléphone, plus les essais propres aux cartes (signes vitaux de The Skeld au toucher, Polus).
- L'écran de réglage des touches du jeu de base (non corrigé, rien à essayer).
- Le cas « mort » du résumé (cause inconnue) : ne se provoque pas exprès.
- Les cas rares des Amoureux non listés dans PLAN.md (sabotage gagnant avec un couple mixte).
- L'animation de mort du jeu qui ne se joue pas chez la victime (erreur du jeu, une fois sur sept environ le 19 décembre) et les personnages rouges sans tenue dans la discussion du salon : défauts du jeu, à comparer un jour avec le jeu sans mod.
