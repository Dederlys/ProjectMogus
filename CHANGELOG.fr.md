# Journal des versions

[English](CHANGELOG.md) | **Français**

Ce qui change pour les joueurs à chaque version de Projet Mogus. Ce sont des versions de test : tous les joueurs d'une partie doivent avoir la même.

## [0.1.23] - 1er janvier 2027

### Ajouté
- **Poseur de bombe : le bouton « Bombe » affiche le temps qui reste avant l'explosion.** Tant que la bombe est en place, le bouton montre en rouge les secondes qui restent, à la place de son délai. Le Poseur sait ainsi quand elle explose, même loin d'elle. Une fois la bombe partie (explosion, désamorçage ou réunion), le bouton affiche de nouveau son délai, qui a continué de courir depuis la pose : les règles ne changent pas. Suggestion d'Agent N. À confirmer en jeu.

## [0.1.22] - 27 décembre 2026

### Ajouté
- **Journal de partie, chez l'hôte.** À chaque partie, le jeu de l'hôte écrit un fichier dans `BepInEx\config\ProjetMogus-games` : réglages, rôles, morts, réunions et votes, sabotages, évents, tâches, actions des rôles, et la position de chacun deux fois par seconde. Il sert à faire des statistiques et à rejouer une partie après coup. Il ne change rien au jeu et reste sur l'appareil de l'hôte. Les messages de la discussion n'y sont pas : seulement qui a écrit, et quand.
- **Réglage « Journal de partie : faits des joueurs »** (groupe « Divers », coché par défaut). Le jeu de chaque joueur dit à l'hôte, et à lui seul, ce que lui seul sait : tâche ou console ouverte, portes fermées, ce que son rôle apprend. Chaque message tient en quelques octets et les autres joueurs ne reçoivent rien. Décoché par l'hôte, plus rien n'est envoyé.

### Modifié
- **Appât : si le Vautour mange le corps avant le signalement, le tueur ne signale plus rien.** Avant, la réunion partait quand même, sur un corps disparu, et le tueur était désigné sans que personne ait rien trouvé. C'est un écart voulu avec Better Other Roles.

## [0.1.21] - 27 décembre 2026

### Corrigé
- **Amoureux, couple avec un imposteur : l'équipage peut de nouveau gagner aux tâches.** Tant que l'imposteur amoureux et son partenaire sont vivants, les tâches de l'équipier amoureux ne comptent plus, ni dans la barre de tâches ni pour la victoire aux tâches, comme dans Better Other Roles. Avant, elles comptaient toujours : l'équipier amoureux gagne avec son partenaire et n'a aucune raison de les finir, donc la barre ne se remplissait jamais. Si l'un des deux amoureux meurt ou quitte la partie, ces tâches comptent de nouveau et la barre redescend. Rien ne change pour un couple de deux équipiers. À confirmer en jeu.
- **Journal du mod** : la ligne d'erreur « Profils : bouton « SaveButton » … introuvable » ne sort plus à chaque lancement ; le bouton « Enregistrer dans le profil actif » marchait déjà.

## [0.1.20] - 26 décembre 2026

### Corrigé
- **Contour resté sur la cible après la mort** : le contour de couleur qu'un bouton de rôle pose sur sa cible (Tirer, Traquer, Menotter, Voler, Arroser, Bouclier, Échantillon, Marquer) restait sur ce joueur jusqu'à la fin de la partie quand on mourait ou changeait de rôle. Cas le plus visible : le Shérif qui meurt de son tir. Le contour est maintenant effacé. À confirmer en jeu.
- **Suites d'une erreur interne**, pour des cas rares, non reproduits en jeu : le bouclier de début de partie et l'apparence empruntée du Morphling finissent à l'heure même après une erreur d'affichage ; le bandeau du Pyromane, le transport du Croque-mort, la file d'attente du scan et la pénalité du Chasseur de primes s'arrêtent proprement au lieu de remplir le journal.

### Modifié
- **Mod plus léger à chaque image**, surtout utile sur téléphone. Rien ne doit changer à l'écran ; à confirmer en jeu.
  - Panneau du rôle (sous les tâches) : son texte n'est plus refait à chaque image.
  - Caméléon : seuls les porteurs du modificateur sont suivis, et rien n'est fait dans une partie sans Caméléon.
  - Pyromane : le bouton compte les joueurs à arroser une fois par image ; il passe toujours à « Allumer » dès le dernier arrosage, ou dès que le dernier joueur non arrosé meurt ou part.
  - Ingénieur, contours des cibles, jumelles de The Fungle (plus rien sur les autres cartes), table d'administration de MIRA HQ, flèche du Ninja, place des boutons « Tirer » et « Voler ».

## [0.1.19] - 26 décembre 2026

### Corrigé
- **Imposteur volé qui sabotait encore** : un imposteur à qui le Voleur a pris son rôle ne peut plus saboter une fois mort. Le bouton « Saboter » est caché et la carte de sabotage est remplacée par la carte ordinaire. À confirmer à plusieurs.
- **Contour du bouclier du Médecin sur le mauvais joueur** : le bouclier d'une partie pouvait laisser son contour bleu sur un autre joueur pendant toute la partie suivante, chez un seul joueur (vu aux caméras le 26 décembre). À confirmer à plusieurs.
- **Restes d'une partie dans la suivante**, à confirmer en jeu. Tous les rôles ont été relus : ce qu'une partie laisse est maintenant oublié dès le retour au salon.
  - Poseur de bombe : une bombe encore en place à la fin de la partie n'explose plus au lancement de la suivante.
  - Faiseur de portails : les portails ne s'empruntent plus dans le salon.
  - Trappeur : un piège de la partie d'avant ne prend plus personne au lancement.
  - Jumelles de The Fungle : plus de message « attente annulée » ni de vue laissée par la partie d'avant.
  - Bouclier de début de partie : plus de contour arc-en-ciel dans le salon.
  - Sanglant : plus de gouttes dans le salon.
  - Morphling : chacun retrouve sa propre apparence à la fin de la partie.
  - Adjoint, Farceur, Caméléon, Amoureux, Devin : menottes, boîtes, effacement, seconde éjection et fenêtre de choix ne passent plus d'une partie à l'autre.

## [0.1.18] - 25 décembre 2026

### Corrigé
- **Jeu qui se ferme quand on est tué** : le jeu pouvait se fermer d'un coup au moment de l'animation de meurtre, quand le tueur avait un rôle du mod (deux fois dans la partie du 25 décembre). Sous sa forme légère, l'animation ne se jouait simplement pas chez la victime. À confirmer à plusieurs.
- **Joueur qui quitte la partie en cours de route**, à confirmer à plusieurs :
  - Échangeur : l'échange d'un Échangeur parti pendant la réunion est annulé, comme à sa mort.
  - Maire : le vote d'un Maire parti pendant la réunion ne compte plus double.
  - Amoureux : quand un départ met les imposteurs à égalité avec les équipiers, la partie continue si un imposteur amoureux est vivant avec son partenaire, comme après un meurtre ou un vote.
  - Pyromane : l'arrosage d'une cible qui quitte la partie s'arrête tout de suite et le bouton est rendu.
  - Appât : le tueur signale le corps même si l'Appât, déjà tué, quitte la partie pendant le délai.
  - Vautour, Bouffon, Pyromane : leur victoire n'est plus perdue quand l'hôte quitte la partie à l'instant où elle est annoncée ; le nouvel hôte l'annonce à sa place.

## [0.1.17] - 25 décembre 2026

### Ajouté
- **Évents sur la table d'administration** : le réglage « Évents sur la carte » vaut aussi pour la table d'administration, sur toutes les cartes qui en ont une. Mêmes valeurs qu'avant (masqués, imposteurs seulement, tout le monde), mêmes couleurs par réseau. Les évents passent derrière les personnages comptés.

### Modifié
- **Vision par crans de 0,125** : « Vision des équipiers » et « Vision des imposteurs » se règlent par 0,125 au lieu de 0,25, dans les réglages de chaque carte comme dans les réglages du jeu. Une valeur comme 0,375 s'affiche avec trois décimales. À confirmer en jeu.
- **Délais au début de la partie** : les boutons des rôles sont prêts dix secondes après l'introduction, comme le bouton Tuer, au lieu d'attendre leur délai entier (souvent 30 secondes). C'est la règle de Better Other Roles. Le « premier délai » du Ninja et du Pyromane compte désormais l'introduction. À confirmer en jeu.

## [0.1.16] - 24 décembre 2026

### Ajouté
- **Surprise** : un nouveau réglage « Surprise » dans le groupe « Divers ». À découvrir en jeu.

## [0.1.15] - 23 décembre 2026

### Ajouté
- **MIRA HQ, table d'administration par ailes** : la table montre un groupe de joueurs par aile au lieu d'un compteur par salle. La carte prend les couleurs du journal des portes : aile nord en bleu, aile sud-ouest en vert, aile sud-est en orange. Les couloirs d'une aile comptent dans l'aile. Le couloir en Y, entre les trois capteurs, reste gris, et les joueurs qui s'y trouvent ne sont pas montrés. Réglage « Table d'administration par ailes » dans les réglages de MIRA HQ, coché par défaut ; décoché, la table du jeu revient.

### Modifié
- **Shérif et Voleur** : les boutons « Tirer » et « Voler » sont au-dessus du bouton Utiliser, à la place qu'a le bouton Tuer d'un imposteur. À confirmer en jeu.

## [0.1.14] - 23 décembre 2026

### Ajouté
- **Deux éditions du mod** : « OG », avec les images et la mélodie d'origine, et « Starlight », avec des images d'artistes et des images du jeu, sans image ni son fait par IA. Les deux se jouent ensemble dans la même partie : mêmes rôles, mêmes réglages, mêmes règles. Sur la page d'accueil, le nom de l'édition suit celui du mod.

### Modifié
- **Ninja** : la trace laissée par un assassinat est un tas de feuilles, tiré parmi deux dispositions. Taille, couleurs et durée ne changent pas.
- **Médium** : l'âme est le fantôme animé du jeu, pâle et le même pour toutes les âmes, à la taille de l'ancienne âme.
- **Édition Starlight** : les boutons « Tirer », « Voler » et « Interroger » et les flèches de bord d'écran reprennent des images du jeu. Sur l'écran des rôles, les lignes sont un peu plus sombres que la couleur du rôle et le texte presque blanc, pour que les icônes se détachent.

### Corrigé
- **Sanglant et Ninja** : sur Polus, le sang et la trace du Ninja ne se voyaient pas sur la rampe de la Navette. Correction à confirmer en jeu.

## [0.1.13] - 20 décembre 2026

### Modifié
- **Dézoom des fantômes** : une tâche ouverte en vue éloignée se fait comme dans le jeu. Elle s'affiche à sa taille habituelle, le décor reste éloigné derrière elle, et sa fenêtre ne rétrécit plus en se fermant.
- **Bouclier de début de partie** : il n'arrête plus la devinette. En réunion, le joueur protégé a son bouton cible comme les autres, et une devinette juste le tue. Le bouclier arrête toujours le bouton Tuer, le tir du Shérif, le vol du Voleur, l'assassinat du Ninja et la bombe.

### Corrigé
- **Dézoom des fantômes** : en vue éloignée, beaucoup de tâches étaient faussées : fils trop longs, carte à glisser trop sensible, curseurs et leviers qui ne suivaient pas la souris, objets trop petits. Les clés de Polus étaient infaisables.
- **Dézoom des fantômes** : en vue éloignée, les boutons du haut de l'écran se resserraient jusqu'à se chevaucher, et la liste des tâches sortait de l'écran.
- **Boutons du mod** : pendant un sabotage des communications, chaque bouton du mod portait le symbole des communications coupées par-dessus son image. Les boutons marchaient, mais on ne les lisait plus.

## [0.1.12] - 19 décembre 2026

### Ajouté
- **Dézoom des fantômes** : un équipier ou un neutre mort a deux boutons en haut à droite, « − » pour voir plus loin et « + » pour revenir. Chaque « − » montre deux fois plus loin, jusqu'à la carte entière. La vue reste centrée sur le fantôme, l'interface garde sa taille et les tâches se font sans quitter la vue éloignée. Les imposteurs morts n'ont pas ces boutons : ils sabotent encore. Réglage « Dézoom des fantômes (équipiers et neutres) » dans « Divers », activé par défaut. Pas encore essayé en jeu.
- **Bouclier de début de partie** : au début de la partie, un joueur peut être protégé quelque temps de tout meurtre : bouton Tuer, tir du Shérif, vol du Voleur, assassinat du Ninja, devinette, bombe. Il porte un contour arc-en-ciel que tous les joueurs voient. Celui qui essaie ne perd ni son délai ni sa marque. Le vote n'est pas arrêté, et le décompte continue pendant les réunions. Réglages dans « Divers » : « Bouclier de début de partie » (« Personne » par défaut, « Premier mort de la partie précédente » ou « Un joueur au hasard ») et sa durée (80 s par défaut, de 10 à 180). Pas encore essayé en jeu.
- **Départage** : quand il tranche une égalité, le texte de l'éjection finit par « (Départage) », chez tous les joueurs.

### Modifié
- **Amoureux** : un couple de deux équipiers n'a plus de victoire à lui. Il gagne avec l'équipage, et la partie ne s'arrête plus à trois vivants. Un couple dont l'un est imposteur garde sa victoire.

### Corrigé
- **Familiers des morts** : avec « Familiers des morts cachés aux vivants », ils n'étaient jamais cachés. Correction à confirmer en jeu.
- **Amoureux** : un joueur pouvait se voir amoureux dans une partie sans couple. Le couple de la partie précédente restait en mémoire.
- **Farceur** : avec « Évents sur la carte », ses boîtes apparaissaient sur la carte de tous les joueurs. Seul le Farceur les y voit.
- **Outils d'essai** : « L'hôte est l'un des Amoureux », resté coché, jouait aussi en ligne. Il ne sert plus qu'en partie locale.
- **Salon** : une erreur à l'ouverture du salon quand le nombre de rôles d'imposteur dépassait le plafond.

## [0.1.11] - 14 décembre 2026

### Ajouté
- **Amoureux** : avec « Les deux amoureux meurent ensemble », quand un amoureux est éjecté par le vote, une seconde éjection montre aussitôt à tous les joueurs la mort de son partenaire : « X n'a pas supporté de perdre Y. » Sur The Airship, la phrase s'ajoute au texte de la première éjection.

### Modifié
- **Amoureux** : le nom du partenaire s'affiche à la révélation du rôle, sous la description (« ♥ Amoureux de X ♥ »), comme dans Better Other Roles. La ligne en bas de l'écran pendant la partie est retirée ; le cœur après les deux pseudos reste.
- **Amoureux** : l'animation de chagrin est refaite à la manière des animations de meurtre du jeu : éclair blanc, bande du jeu, mouvements saccadés, images au trait épais, personnage à la taille des victimes du jeu. Taille à confirmer en jeu.
- **Amoureux** : l'animation de chagrin ne se joue plus que pour une mort en pleine manche. Après un vote, la seconde éjection la remplace ; en réunion, les cases de vote la cachaient en partie.

## [0.1.10] - 13 décembre 2026

### Ajouté
- **Amoureux** : quand son partenaire meurt, l'amoureux qui meurt de chagrin voit une courte animation : son personnage pleure, un cœur se brise dans une bulle, puis il tombe. Une petite mélodie de boîte à musique l'accompagne. Lui seul la voit et l'entend.
- **Devins** : « Nombre de devinettes » et « Tirs du Devin gentil » peuvent se régler sur « ∞ », sous 1 : les devinettes ne sont plus comptées pour la partie. La valeur par défaut reste 2, et la limite d'une devinette par réunion ne change pas.
- **Devin maléfique** : nouveau réglage « Peut viser les imposteurs », coché par défaut.

### Modifié
- **Devin maléfique** : il peut viser ses coéquipiers imposteurs, comme dans Better Other Roles. Décochez « Peut viser les imposteurs » pour qu'il les épargne comme avant.
- **Réunions, couleur claire ou sombre** : la lettre est entre parenthèses, « (C) » ou « (O) ». Une ligne trop large sous un pseudo est réduite pour tenir dans la case.
- **Médium** : l'âme a un nouveau dessin, un petit personnage à auréole qui flotte sous un drap. Avec « Une seule question par âme », l'âme interrogée s'envole en zigzag et s'efface.
- **Farceur** : le bouton « Boîte » disparaît dès la dernière boîte posée. « Lumières » apparaît toujours après la réunion suivante.

### Corrigé
- **Boutons de rôle** : au début d'une partie, un bouton gardait le délai qui restait de la partie précédente. Chaque bouton part maintenant sur son délai entier, ou sur son « premier délai » pour le Pyromane et le Ninja.
- **Médecin** : un tir du Shérif ou un vol du Voleur arrêté par le bouclier ne lance plus le délai du bouton.
- **Médecin et Ninja** : un assassinat arrêté par le bouclier ne laisse plus de trace, ne rend plus le Ninja invisible et ne montre plus rien au protégé. La marque est perdue.
- **Farceur** : sur Polus, une boîte posée contre la table du bouton d'urgence ne pouvait pas être empruntée. Correction à confirmer en jeu.

## [0.1.9] - 12 décembre 2026

### Ajouté
- **Réunions, couleur claire ou sombre** : une lettre sous chaque pseudo dit si la couleur du joueur compte comme claire (C) ou sombre (O) ; en anglais, L et D. Elle sert à lire les indices du Médium, du Détective et du journal des portails. Réglage du joueur « Couleur claire ou sombre », dans l'onglet « Projet Mogus » des options du jeu, actif par défaut.

### Modifié
- **Médium** : la réponse d'une âme n'est plus affichée en bas de l'écran. Elle est écrite dans la discussion du Médium à la réunion suivante, chez lui seul ; en jeu, une ligne dit seulement que l'âme a répondu. « Mort il y a N s » compte jusqu'à la réunion.
- **Médium** : les âmes sont deux fois plus petites qu'un personnage.
- **Éclaireur** : sa vision ne dépend plus que de ses deux réglages, « Vision lumières allumées » et « Vision lumières éteintes », qui se lisent comme la vision des équipiers du jeu. La vision des équipiers n'entre plus dans le calcul : pour qu'il voie plus loin qu'eux, réglez-le plus haut.
- **Pyromane** : dans le bandeau, un joueur mort est tout noir, qu'il ait été arrosé ou non. Il se confondait avec un joueur pas encore arrosé.

## [0.1.8] - 10 décembre 2026

### Modifié
- **Pyromane** : en jeu, le bandeau des joueurs est en bas à gauche de l'écran, un coin laissé libre de boutons. En réunion, il reste centré sous les cases de vote.
- **Jumelles de The Fungle** : le délai avant de pouvoir reprendre les jumelles, après une éjection, se lit sur le bouton « Utiliser » quand on est près d'elles, comme le délai d'un bouton de rôle. Le message d'éjection ne donne plus les secondes.

### Corrigé
- **Parties à 3 joueurs** : le jeu ne prévoit aucun imposteur sous 4 joueurs ; la partie se terminait aussitôt. Un imposteur est maintenant gardé dès 3 joueurs, si le salon en demande au moins un.
- **Réunions, aide aux daltoniens** : le nom de la couleur s'écrivait par-dessus la ligne du rôle sous le pseudo. Il passe au bout de cette ligne (« Imposteur · Rose »).
- **Numéro de version** : la 0.1.7 s'annonçait encore 0.1.6 dans le jeu et le journal (corrigé dès le 10 décembre dans le paquet de la 0.1.7).

## [0.1.7] - 10 décembre 2026

### Ajouté
- **Parties en ligne à 3 joueurs** : l'hôte peut lancer dès 3 joueurs au lieu de 4. Seul l'hôte a besoin de cette version pour lancer, mais tous les joueurs d'une partie doivent toujours avoir la même.
- **Pyromane** : un bandeau en bas de l'écran montre chaque autre joueur dans sa couleur, sans accessoires. Clair : arrosé ; atténué : pas encore arrosé ; sombre : mort. Les morts n'y apparaissent qu'à la réunion. Le bandeau reste visible en réunion.
- **Vautour** : le bouton « Manger » porte un compteur des corps qui restent à manger ; à 0, il a gagné.

### Modifié
- **Éclaireur** : sa vision part de celle des équipiers réglée dans le salon (1,5 fois la leur par défaut). Avant, il pouvait voir moins loin qu'eux quand leur vision était réglée haut.
- **Envoi des journaux** : il emporte aussi les relevés de carte (`ProjetMogus-carte-*.txt`).

### Retiré
- **Pyromane** : le compte « Arrosés : x/y » et les pseudos en orange. Le total de vivants du compte baissait en pleine manche et trahissait le moment des meurtres.
- **Vautour** : la ligne « Corps mangés : x/y », remplacée par le compteur du bouton.

## [0.1.6] - 9 décembre 2026

### Ajouté
- **Médecin** : quand le bouclier arrête un meurtre, le tueur entend le son d'erreur du jeu (celui de la carte mal passée). Lui seul l'entend.
- **Trappeur** : un claquement de fer à la pose du piège (entendu du Trappeur) et quand un joueur s'y prend (entendu de ce joueur).
- **Farceur** : ses boîtes sont affichées sur sa carte.
- **Résumé de fin** : chaque rôle est écrit à sa couleur, y compris ceux par lesquels un joueur est passé (Adjoint → Shérif, Voleur → rôle volé).
- **Outils d'essai** : les joueurs de test sont replacés autour du point de réunion à chaque réunion.

### Modifié
- **Trappeur** : le piège suit les règles de Better Other Roles. Seuls le Trappeur, les fantômes et les joueurs pris le voient ; un joueur pris le voit dès qu'il s'y prend et jusqu'à son retrait.
- **Réglages** : les boutons « Rôles » et « Modificateurs » sont côte à côte sur la page du mod, plus rien ne déborde du cadre.
- **Sous le capot** : tirages des rôles et des modificateurs, menottes de l'Adjoint, meurtre bloqué du Croque-mort et curseurs des chances des cartes passent par l'API publique de MiraAPI. Ce qui s'appuie encore sur l'intérieur de MiraAPI est listé dans [docs/dependances-miraapi.md](docs/dependances-miraapi.md).

### Corrigé
- **Chasseur de primes** : le délai court après avoir tué sa prime ne s'appliquait jamais ; le meurtre était puni comme une mauvaise cible.
- **Morphling** : tué transformé, il reprend son apparence.
- **Caméléon** : tout le monde était invisible dès l'introduction ; ils sont maintenant visibles au départ.
- **Échangeur** : les pseudos des joueurs échangés ne prennent plus la couleur de l'Échangeur aux résultats du vote.
- L'avertissement de répartition impossible ne s'écoule plus pendant l'introduction.

### Retiré
- **Échangeur** : le bouton de confirmation. La seconde case cochée lance l'échange aussitôt ; une seule case cochée se décoche encore.
- **Trappeur** : un piège plein n'est plus montré à tout le monde.

## [0.1.5] - 8 décembre 2026

Rien de nouveau à l'écran : le mod est allégé et plus solide.

### Modifié
- Moins de calculs à chaque image : lignes de texte des rôles, flèches vers les corps, lettres sur les boutons.
- **Portails** : leur image est lue dans votre copie du jeu au lancement.

### Corrigé
- Une erreur dans la flèche du Ninja, le bouton « Entrer » ou l'avertissement de répartition ne les coupe plus jusqu'à la fermeture du jeu.
- Les erreurs de l'Échangeur sont écrites au journal.

### Retiré
- Le fichier d'image du portail n'est plus livré avec le mod.

## [0.1.4] - 8 décembre 2026

### Ajouté
- Une icône par rôle et par modificateur dans les menus.
- L'onglet Modificateurs est présenté comme celui des rôles, Amoureux compris, et un modificateur peut être mis à 0.
- Projet Mogus et sa version apparaissent dans la liste des mods, à l'accueil.
- **Testeurs** : le script qui rassemble les journaux masque la date de naissance du compte avant l'envoi.

### Modifié
- **Tirage** : quand il n'y a pas assez de places, les modificateurs et les rôles à 100 % sont partagés équitablement.
- **Modificateurs** : en vraie partie, on ne voit plus le sien. Les Amoureux voient toujours leur partenaire, et le résumé de fin montre les modificateurs de tous.
- Cocher les réglages propres à une carte repart des réglages de base.
- La description du rôle, sous les tâches, tient sur plusieurs lignes.

### Corrigé
- **Réglages ignorés** : certains effets gardaient leur valeur par défaut, quel que soit le réglage (corps à manger du Vautour ; durées du Morphling, du Ninja et du Farceur ; certains réglages du Médecin, de l'Adjoint et du Trappeur).
- Les repères des tâches en double ne restent plus sur la carte.
- Le bouton « Entrer » n'est plus gris quand le portail est utilisable.

## [0.1.3] - 7 décembre 2026

Corrections de la première soirée à quatre.

### Ajouté
- **Parties en ligne** : le mod ajoute et choisit une région de serveurs moddés ; les serveurs officiels expulsaient les joueurs moddés.
- **Amoureux** : une discussion privée pendant la manche.
- **Échangeur** : les deux cartes changent de place sous les yeux de tous.

### Modifié
- **Adjoint** : par défaut, il devient Shérif après la réunion qui suit la mort du Shérif, et rend ses menottes.
- **Trappeur** : piège plus petit. **Faiseur de portails** : portails invisibles avant leur activation.
- **Farceur** : boîtes plus petites, bouton « Lumières », coupure progressive et une seule fois par partie.
- **Médecin** : bouclier plus discret, perdu à la mort du Médecin. Le protégé ne voit son contour qu'après un délai réglable (15 secondes par défaut), les autres vivants jamais.
- **Jumelles de The Fungle** : la vue commune ne sort plus de la carte, le reflet est limité au cadran et apparaît après 2 secondes, les morts ne dérangent plus les vivants.
- Un seul modificateur par joueur.
- Le scan de l'infirmerie n'est plus réservé au même joueur.

### Corrigé
- Un plantage à l'ouverture des réglages du mod.
- L'éclair bleu du Médecin qui restait à l'écran.
- **Caméléon et Ninja** : le nom de couleur de l'aide aux daltoniens disparaît avec eux.
- **Trappeur** : on n'est pris qu'en marchant sur le piège, plus en passant à côté.
- **Résumé de fin** : « tué par X » manquait pour la dernière mort ; la victime du Voleur est notée « Déchu » ; « Adjoint → Shérif ».

## [0.1.2] - 7 décembre 2026

### Ajouté
- **Faiseur de portails** : un bouton par portail, au nom de sa salle, pour choisir où aller ; le bouton « Portail » disparaît une fois les deux posés ; un bouton « Entrer » pour tous près d'un portail.
- **Voleur** : après le vol d'un rôle d'imposteur, les pseudos des autres imposteurs passent en rouge.

### Modifié
- **Devins** : cases sur fond blanc, liste qui défile au lieu des pages ; chaque devinette, juste ou fausse, fait entendre à tous le bruit d'un meurtre.
- **Réglages** : jamais plus de rôles d'imposteur que d'imposteurs ; le Vautour gagne à 3 corps ; listes de rôles par ordre alphabétique.
- **Affichage** : les boutons d'essai « Fin » et « Rôle » passent en haut à droite ; le résumé de fin passe à gauche, avec une nouvelle présentation et les tâches du Voleur.
- Le même portail violet sur toutes les cartes.

### Retiré
- La confirmation des Devins.
- Le réglage du nombre d'imposteurs par carte.

## [0.1.1] - 6 décembre 2026

### Corrigé
- La couleur du rôle dans le résumé de fin.
- La fenêtre du Devin maléfique ne répondait pas aux clics.

## [0.1.0] - 5 décembre 2026

Première version envoyée aux testeurs : 24 rôles, 4 modificateurs et les Amoureux, carte tirée au sort, réglages par carte, outils et presets d'essai.

[0.1.17]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.16...v0.1.17
[0.1.16]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.15...v0.1.16
[0.1.15]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.14...v0.1.15
[0.1.14]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.13...v0.1.14
[0.1.13]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.12...v0.1.13
[0.1.12]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.11...v0.1.12
[0.1.11]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.10...v0.1.11
[0.1.10]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.9...v0.1.10
[0.1.9]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.8...v0.1.9
[0.1.8]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.7...v0.1.8
[0.1.7]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.6...v0.1.7
[0.1.6]: https://github.com/Dederlys/ProjectMogus/compare/v0.1.5...v0.1.6
[0.1.5]: https://github.com/Dederlys/ProjectMogus/tree/v0.1.5
