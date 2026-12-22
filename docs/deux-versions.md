# Deux versions du mod : images IA, images d'artistes

Décision de l'utilisateur du 22 décembre 2026. Le mod sort en deux DLL faites du même code, choisies **à la compilation** :

| Version | Nom affiché | Contenu | Pour qui |
|---|---|---|---|
| **IA** (défaut) | **OG** | Les images et la mélodie d'origine, faites par IA. Même affichage qu'avant la séparation, sauf la trace du Ninja (tas de feuilles) et l'âme du Médium (fantôme animé du jeu), communes aux deux versions. | PC |
| **Artistes** | **Starlight** | Images d'artistes sous licence libre et images lues dans le jeu. Aucune image ni son fait par IA. | Starlight, qui refuse l'art fait par IA |

Noms choisis par l'utilisateur le 22 décembre 2026 : « OG », comme original, et « Starlight ». Ce sont les noms que voit le joueur ; les dossiers, la propriété de compilation et les scripts gardent `IA` et `Artistes`.

Les deux portent le même nom de fichier (`ProjetMogus.dll`), le même identifiant (`fr.projetmogus.mod`) et le même numéro : **elles jouent ensemble dans la même partie**. Le choix se fait à la compilation, jamais au lancement.

État au 22 décembre 2026 : le code est fait et compile dans les deux versions (PC et Android) ; la version artistes a toutes ses images et son son (57 images, `Chagrin.wav`) et le script la livre ; lignes de l'écran des rôles assombries en version artistes et versions renommées « OG » et « Starlight » (écrits le 22 décembre, pas encore vus en jeu) ; **essais en jeu commencés le 22 décembre** (`docs/essais-en-jeu.md`, V1 à V8) : tas de feuilles, flèches et bouton du Ninja, écran des rôles et âme animée du Médium vus en version artistes ; taille de l'âme corrigée après mesure, à revoir.

## Fabriquer

```powershell
powershell -ExecutionPolicy Bypass -File .\outils\fabriquer-versions.ps1
```

Le script lance les tests, compile chaque version, contrôle les ressources réellement dans chaque DLL et pose le résultat dans `livrable\versions\ProjetMogus-<numéro>-<version>\`, avec un `controle.txt`.

| Option | Effet |
|---|---|
| `-Version IA` ou `-Version Artistes` | Une seule version (défaut : les deux). |
| `-ImagesArtistes <dossier>` | Reprend d'abord, telles quelles, les images de ce dossier dans `Resources\Artistes` (copie octet pour octet). |
| `-Essai` | Pose quand même une version artistes incomplète, dans un dossier marqué `INCOMPLET` : pour les essais en jeu, jamais à donner. Une image absente n'est pas montrée et le journal le dit. |
| `-Android` | Vérifie aussi que chaque version compile contre les bibliothèques Android. |
| `-Quelle <ProjetMogus.dll>` | Dit seulement de quelle version est une DLL. |

Contrôles de chaque DLL : toutes les images et tous les sons que le code de la version demande y sont ; rien d'autre n'y est ; chacun est identique au fichier du projet ; dans la version artistes, aucune ressource n'a l'empreinte d'une image ou d'un son de la version IA. S'il manque quelque chose, le script s'arrête en donnant la liste.

Autres commandes :

- `tester.ps1` compile les deux versions puis lance les tests, dont ceux qui comparent les deux DLL.
- `lancer.ps1 -Version Artistes` installe la version artistes dans le profil du PC (défaut : IA), sans contrôle des images.
- `outils\creer-livrable.ps1 -Version Artistes` fait le paquet testeur avec la version artistes ; son nom finit par `-artistes`.
- À la main : `dotnet build -c Release -p:Edition=Artistes` ; la DLL sort dans `bin\Release\Artistes\` (`bin\Release\IA\` pour l'autre).

## Reconnaître une DLL

- Propriétés du fichier, onglet Détails, « Nom du produit » : `ProjetMogus (IA)` ou `ProjetMogus (Artistes)`.
- Journal BepInEx, au chargement : « Version des images et des sons : IA (« OG »…) » ou « Artistes (« Starlight »…) ».
- Page d'accueil du jeu : « Projet Mogus (OG) » ou « Projet Mogus (Starlight) », suivi du numéro. Le numéro lui-même ne change pas : Reactor le compare d'un joueur à l'autre.

## Comment c'est rangé

```
Resources\Commun\      Locale\*.xml, PiegeLoup.wav, Feuille1.png et Feuille2.png (feuilles du Ninja) : les deux versions
Resources\IA\          58 images et Chagrin.wav d'origine (identiques à ceux de la 0.1.13)
Resources\Artistes\    images d'artistes, Chagrin.wav (trompette), CREDITS.md
Ui\Visuals\            catalogue commun des images et des sons (Visuals.cs), règle de taille (ImageFrame.cs, FittedImage.cs)
Editions\IA\           morceau de Visuals de la version IA, symbole d'évent de secours
Editions\Artistes\     morceau de Visuals de la version artistes, images lues dans le jeu, couleurs des lignes de rôles
docs\anciennes-images-ia\  images faites par IA qui ne servent plus à aucune version, gardées telles quelles (TraceNinja.png)
```

- La propriété MSBuild `Edition` (`IA` ou `Artistes`) choisit le dossier de ressources embarqué et le dossier de code compilé. Le nom d'une ressource dans la DLL ne dit pas son dossier : `ProjetMogus.Resources.<fichier>`, le même dans les deux versions et le même qu'avant.
- **`Visuals` est le seul endroit du code qui connaît un nom de fichier.** Le reste du mod demande « l'image du bouton Réparer » ou « la trace du Ninja » et ne sait pas dans quelle version il est. Un test refuse tout chargement d'image ou de son ailleurs.
- `Visuals` est une classe en deux morceaux : le commun, et celui du dossier `Editions` de la version compilée, qui dit comment une image se charge et fournit ce qui diffère.

### Ajouter une image

1. Le fichier dans `Resources\IA` **et** dans `Resources\Artistes`, sous le même nom (ou dans `Resources\Commun` s'il sert tel quel aux deux).
2. Une ligne dans `Ui\Visuals\Visuals.cs`.
3. Pour une image de la version artistes sans équivalent du même nom : la déclarer dans `Editions\Artistes\Visuals.Artistes.cs` avec l'image d'origine dont elle prend la place (`LoadLike`).
4. Si l'image d'origine est nouvelle, ajouter sa mesure à `Editions\Artistes\OriginalFrames.cs` (le test donne les valeurs attendues).
5. L'auteur et la licence dans `Resources\Artistes\CREDITS.md`.

Les tests signalent un fichier absent de la version IA, un fichier inutilisé, et un fichier de la version artistes identique à un fichier de la version IA.

## Ce qui diffère d'une version à l'autre

| Cas | Version IA (inchangée) | Version artistes |
|---|---|---|
| Boutons « Tirer » (Shérif) et « Voler » (Voleur) | `TirSherif`, `Voler` | image du bouton Tuer du jeu |
| Bouton et icône du Médium | `Interroger` | fantôme du jeu en image fixe : l'image du bouton « Hanter » |
| Image de secours de l'âme (si le fantôme animé manque) | `Ame`, l'image fixe d'origine | fantôme du bouton « Hanter » |
| Flèches (Traqueur, Vautour, Chasseur de primes) | `Fleche` : noire, bord à la couleur du rôle | flèche de tâche du jeu, copiée en gris : corps à la couleur du rôle, bord sombre |
| Flèche du Ninja (sans teinte) | `Fleche` : noire à bord blanc | flèche de tâche du jeu, copiée en gris inversé : noire à bord clair (blanche le 22 décembre, corrigé) |
| Bouton du Ninja | une image pour les deux états | `Ninja` (Marquer) et `NinjaAssassiner` |
| Médecin | `Bouclier` partout | `Bouclier` au bouton, `IconeBouclier` au menu |
| Boîtes du Farceur sur sa carte | image de la boîte posée | image du bouton (`Boite`) |
| Symbole d'évent de secours | dessiné par le code | absent de la DLL : rien n'est montré, nouvel essai deux fois par seconde tant que la carte est ouverte |
| Lignes de l'écran des rôles et du résumé des réglages | fond à la couleur du rôle, texte choisi par MiraAPI (inchangé) | fond assombri, nom du rôle et roue dentée presque blancs |
| Mélodie des Amoureux | `Chagrin.wav` d'origine | trompette, sous le même nom ; sans le fichier, l'animation est muette |

### Lignes de l'écran des rôles

Demande de l'utilisateur du 22 décembre 2026, version artistes seulement : beaucoup d'icônes d'artistes ont la couleur de leur rôle, donc celle de la ligne qui les porte, et on n'en voyait plus que le trait noir. Choix sur aperçu (variante « A2 ») : assombrir très légèrement la ligne, sans case sombre sous l'icône.

- **Fond** : la couleur du rôle multipliée par le plus grand facteur, au centième, qui amène sa luminance (règles d'accessibilité du web) à 0,085 au plus ; inchangée si elle y est déjà. L'Ingénieur a sa limite, 0,045 : son bleu saturé resterait vif.
- **Nom du rôle et roue dentée** : la couleur du rôle mêlée à 88 % de blanc.
- La couleur du rôle elle-même ne change pas (noms, intro, panneau du rôle).
- Règle : `Editions\Artistes\RoleLineColorRules.cs`, testée avec les fonds de l'aperçu, rôle par rôle. Un rôle ajouté ou recoloré fait échouer un test tant qu'il n'y a pas son fond attendu.
- Pose : `Features\Roles\RoleLinePatches.cs`, commun aux deux versions (la version IA répond « rien à changer »). MiraAPI a une propriété publique pour le fond (`OptionsMenuColor`), mais il calcule lui-même, en gris, la couleur du nom et de la roue, et cette propriété assombrirait aussi le nom du rôle dans l'annonce d'un réglage changé. Les couleurs sont donc posées après lui, sur les objets du jeu, sans rien patcher ni lire de l'intérieur de MiraAPI. La ligne peut garder ses anciennes couleurs le temps d'une image à l'ouverture.
- Le résumé des réglages du salon reçoit la même correction ; une ligne y est reconnue au nom et à la couleur du rôle. **Jamais vu en jeu** : le journal dit combien de lignes ont été reprises.

### Tailles

Les fichiers d'artistes n'ont ni la taille ni les marges des images d'origine (256 x 256 au lieu de 112 x 112, de 48 x 36 pour le sang…), et personne ne les retouche. À l'écran, la taille est pourtant la même dans les deux versions :

- le **dessin** (le fichier sans ses marges transparentes) prend la taille du dessin d'origine : même plus grand côté ;
- il est posé, en mémoire, sur une toile vide qui a le **cadre** de l'image d'origine, son centre décalé comme l'était celui du dessin d'origine. Le code qui lit la taille d'une image (`sprite.bounds` : bombe, boîte, repères de carte, boutons du haut, animation des Amoureux) trouve donc la même valeur dans les deux versions.

Les mesures des images d'origine sont dans `Editions\Artistes\OriginalFrames.cs` ; la règle, dans `Ui\Visuals\ImageFrame.cs` (`ImageFitRules`), est testée. Le journal écrit une ligne par image à son premier usage.

### Âme du Médium : commune aux deux versions

Décision de l'utilisateur du 22 décembre 2026, après l'avoir vue en jeu : « une image animée semble beaucoup plus vivante qu'une image fixe », donc le fantôme animé du jeu dans les deux versions, **à la taille qu'avait l'âme de la version IA**.

- Code : `Features\Roles\Medium\GhostSoul.cs`. Le fantôme est une copie, faite pendant la partie, du corps du joueur local, à qui on fait jouer l'animation des fantômes ; pâle et le même pour toutes les âmes (à la couleur de la victime, il dirait qui est mort là).
- Taille : le **corps** du fantôme a la hauteur du corps de l'âme d'origine, soit la moitié d'un personnage (`MediumRules`). L'image du fantôme comprend l'ombre dessinée sous lui : son corps en prend 86 % (mesuré sur une capture du 22 décembre, 62 points sur 72).
- Replis : image fixe du fantôme ; puis l'image de secours de la version (`Ame.png` en version IA, le fantôme du bouton « Hanter » en version artistes) ; le journal dit ce qui manquait.

### Tas de feuilles du Ninja : commun aux deux versions

Décision de l'utilisateur du 22 décembre 2026, après l'avoir vu en jeu : il préfère le tas de feuilles à l'ancienne image, et le veut dans les deux versions (« c'est le même comportement des deux côtés »). Les deux feuilles sont donc dans `Resources\Commun`, le code dans `Features\Roles\Ninja` (`LeafHeap`, `LeafHeapRules`), et l'ancienne image `TraceNinja.png`, qui ne sert plus, est gardée dans `docs\anciennes-images-ia\`.

- Dispositions B (bourrelet) et D (bourrelet soufflé) de `docs/propositions/ninja-feuilles.py`, à parts égales ; règles dans `Editions\Artistes\LeafHeapRules.cs`, testées.
- **Aucun message réseau en plus**, et le même tas chez tous, quelle que soit la version : chaque joueur tire le tas de la position de la trace, qu'il a déjà reçue. Le Ninja garde la position exacte, les autres celle que le réseau a arrondie (Reactor : deux nombres de 16 bits) ; le calcul retombe sur la même case chez tous. Les nombres au hasard viennent d'un générateur écrit dans le mod, identique sur PC et sur téléphone.
- La couleur de la trace reste celle de `NinjaRules.TraceColor` (blanche ou noire, puis verte) ; le tas ne descend pas sous un gris très sombre, pour garder le relief.
- Une centaine d'images par tas, mais une seule couleur à changer à chaque image du jeu (matière propre au tas).

### Netteté

Les fichiers d'artistes font 256 ou 618 points de côté et sont montrés trois à six fois plus petits. Le mod les donne au jeu avec leurs réductions successives, calculées par le moteur du jeu au chargement (comme pour n'importe quelle image d'un jeu) : sans elles, les bords scintilleraient quand la caméra bouge. Les fichiers eux-mêmes ne sont pas modifiés. Les PNG d'OpenMoji sont à palette de couleurs : le journal doit donner pour eux un dessin plus petit que le fichier (par exemple « fichier de 618 x 618, dessin de 396 x 458 » pour la boîte) ; un dessin de 618 x 618 voudrait dire que le jeu n'a pas lu leur transparence.

## Jouer ensemble : ce qui est garanti

Vérifié dans Reactor 2.5.1-ci.435 et MiraAPI 0.6.1 : à la connexion, Reactor compare l'identifiant et le numéro des mods ; MiraAPI numérote les modificateurs dans l'ordre des classes de la DLL. Donc :

- **aucun rôle, modificateur, groupe de réglages, bouton, évènement, patch ni message réseau dans le code propre à une version** ;
- **aucune classe déclarée dans le morceau de `Visuals` propre à une version** (elle s'intercalerait parmi les classes communes) : les classes propres à une version vont dans l'espace de noms `ProjetMogus.Editions`.

Les tests `EditionsDllTests` lisent les deux DLL compilées et comparent : nom, identifiant et numéro ; liste des classes communes, dans l'ordre ; fonctions, champs et attributs de chaque classe commune ; messages réseau avec leurs numéros ; rôles, modificateurs, groupes de réglages et boutons, dans l'ordre ; textes et ressources communes.

**Équité.** Traces, sang et empreintes sont des indices : même information et même visibilité dans les deux versions (même taille, même teinte, même durée, même couche d'affichage). L'âme de la version artistes est pâle et la même pour toutes : à la couleur de la victime, elle en dirait plus que celle de la version IA.

## Points ouverts

- **Empreintes dans le sens de la marche** (note de `docs/remplacement-images.md`) : ce serait un indice de plus. À faire dans les deux versions ou dans aucune ; **à trancher par l'utilisateur**, rien n'est changé (elles restent tournées au hasard).
- **Crédits visibles en jeu** : les crédits sont dans `Resources\Artistes\CREDITS.md` ; la forme en jeu est à choisir par l'utilisateur.
- **Auteurs à relever** dans `CREDITS.md` (collection « badges » de game-icons.net, trois émojis d'OpenMoji, piège de Better Other Roles).
- **Netteté** : à regarder en jeu sur un petit écran (katana, traits fins).

## Pour un outil qui compile le mod lui-même

Un script extérieur qui lance `dotnet build` sur `ProjetMogus.csproj` sans rien préciser obtient la version **IA**. Pour l'autre, lui faire passer `-p:Edition=Artistes` ; ou, mieux, lui faire prendre la DLL déjà contrôlée de `livrable\versions\`. Sans `-o`, la DLL n'est plus dans `bin\Release\net6.0\` mais dans `bin\Release\<version>\`. Le nom du fichier ne change pas.
