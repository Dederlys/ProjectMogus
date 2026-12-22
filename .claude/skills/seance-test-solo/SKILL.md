---
name: seance-test-solo
description: Ouvre une séance d'essais en solo de ProjetMogus sur le PC (l'utilisateur joue seul avec les joueurs de test, Claude lit les journaux et corrige). À utiliser dès que l'utilisateur annonce une séance ou session de test, d'essais, de test et correctifs, ou demande d'ouvrir le jeu et le PDF de test. Contrôle que la dernière version est installée, ouvre le PDF de la procédure et le jeu moddé, propose la série d'essais avec les réglages, puis fixe les règles de la séance.
---

# Séance d'essais en solo

L'utilisateur joue seul, en partie locale, avec les joueurs de test. Il clique, Claude lit les journaux, corrige et tient les documents à jour.
Tout se fait depuis la racine du projet. Les deux scripts de ce dossier sont en lecture seule pour le premier, sans compilation pour le second.

## 1. Se remettre en contexte

- `PLAN.md`, section « Installé mais pas encore vérifié en jeu » : sa première puce dit où la dernière séance s'est arrêtée, ce qui est parti sans avoir été vu en jeu, et les décisions à ne pas rouvrir. Le fichier est trop gros pour une seule lecture : chercher les titres, puis lire par morceaux.
- `outils\livrable\procedure-de-test.html` : source du PDF. Le tableau « Quoi tester en premier » et les lignes **sans** `class="fait"` des parties B et C sont les essais qui restent à faire seul.
- `CHANGELOG.fr.md` : ce que la dernière version a changé.

## 2. Contrôler la version, avant tout essai

```powershell
powershell -ExecutionPolicy Bypass -File .claude\skills\seance-test-solo\controle-version.ps1
```

Le numéro ne suffit pas (le code change sans changer de numéro) : le script lit dans la DLL du profil laquelle des deux versions elle est (images IA ou images d'artistes), compare son empreinte à celle de `bin\Release\<version>`, cherche les sources plus récentes que la compilation, lit la version chargée dans `LogOutput.log` et dit si le jeu tourne.

| Verdict | Quoi faire |
|---|---|
| Dernière version installée, jeu fermé | Passer à l'étape 3. |
| Pas prêt, jeu fermé | `tester.ps1`, puis `lancer.ps1 -SansLancer`, puis relancer le contrôle. |
| Pas prêt, **jeu ouvert** | **Gros avertissement en tête de réponse**, aucun essai proposé dans l'ancienne version. Demander à l'utilisateur de fermer le jeu : ne jamais le fermer soi-même. Puis installer comme ci-dessus. |
| Jeu ouvert avec la dernière version | Ne pas le relancer : passer à l'étape 4 avec `ouvrir-seance.ps1 -SansJeu`. |

L'avertissement de version ne vaut qu'au début de la séance. Si le code change ensuite à cause des retours de l'utilisateur, dire une seule fois que la correction arrivera à la prochaine installation, jeu fermé.

## 3. Ouvrir le PDF et le jeu

```powershell
powershell -ExecutionPolicy Bypass -File .claude\skills\seance-test-solo\ouvrir-seance.ps1
```

Le script :

1. copie l'ancien `LogOutput.log` dans `beta-tests\Dederlys-<date>\` (il est effacé à chaque démarrage du jeu ; `beta-tests` n'est pas versionné) ;
2. ouvre le PDF de la procédure au plus haut numéro (`livrable\ProjetMogus-procedure-de-test-<version>.pdf`) et prévient si la source HTML est plus récente que lui ;
3. lance le jeu moddé par Steam **sans recompiler**. Ne pas passer par `lancer.ps1` quand la version installée est la bonne : il recompile, le numéro du dernier commit est écrit dans la DLL, et l'empreinte ne serait plus celle du livrable publié. Ne jamais lancer `Among Us.exe` directement (erreur d'authentification Steam).

Le premier écran reste noir une à deux minutes. Ensuite :

```powershell
powershell -ExecutionPolicy Bypass -File .claude\skills\seance-test-solo\controle-version.ps1 -ApresLancement
```

Attendu : « le jeu tourne avec la dernière version ». Le journal s'écrit avec jusqu'à une minute de retard : si la version chargée manque, réessayer une fois avant de conclure. Comparer les erreurs du journal à celles de la copie gardée à l'étape 1 : MiraAPI en écrit une vingtaine à chaque démarrage, seules les nouvelles et celles qui nomment ProjetMogus comptent.

## 4. Proposer la série d'essais

Présenter une suite de **parties**, pas une liste de repères : chaque lancement de partie regroupe les repères qui partagent carte et réglages. Pour chaque partie, donner :

- la **carte** et le nombre d'imposteurs ;
- les **réglages à appliquer**, dans l'ordre des menus : onglet Presets (`Essais-solo`, à recharger après chaque mise à jour), groupe « Développement » (« Joueurs de test », « Rôle de l'hôte », rôle forcé d'un joueur de test, « Vote des joueurs de test », « L'hôte est l'un des Amoureux »), réglage du rôle ou du modificateur, réglages du joueur (roue dentée, onglet « Projet Mogus ») ;
- les **gestes**, numérotés, avec le nom exact des boutons, et **le repère entre parenthèses au bout de chaque geste qui en valide un** (« … : personne ne meurt, éclair bleu (C9.4) »). Le repère en tête de partie ne suffit pas : l'utilisateur répond geste par geste, et c'est à Claude de reporter ses retours sur les bons repères (remarque du 13 décembre 2026) ;
- **quoi regarder**, repère par repère (C8.1, C13.5…), et ce que Claude cherchera au journal ;
- des réglages **compatibles entre eux** dans une même partie : relire ce que chaque réglage change avant de regrouper deux repères (le 13 décembre, « Le bouclier agit : après une réunion » rendait impossible l'essai de la devinette arrêtée par le bouclier, mis dans la même partie).

À chaque retour, redonner en une ligne par repère ce qui a été noté (validé, corrigé à revoir, reste à faire).

Ordre de priorité :

1. ce qui est étiqueté « Nouveau », « Modifié » ou « Corrigé » dans la dernière version et n'a jamais été vu en jeu ;
2. ce qui est « À retester » ;
3. les repères jamais faits ;
4. laisser de côté ce qui ne se fait qu'à plusieurs, sur Android, ou qui est « Réservé à Dederlys » sans préparation.

Rappels à donner avec la série :

- jeu **en français** (la procédure emploie les libellés français), sauf pour les repères C17 ;
- par défaut : partie locale, 2 imposteurs, 9 joueurs de test, pour que la partie ne s'arrête pas quand l'hôte tue ou change de camp ;
- « Imposteur » et « Équipier » ne forcent que le **camp** ; pour un essai qui dépend du rôle exact, forcer un rôle précis ;
- pour un rôle qui a besoin de cadavres : bouton « Rôle » → Imposteur, tuer, puis « Rôle » → le rôle à essayer. Certains compteurs ne repartent pas de zéro en reprenant un rôle déjà tenu : ce n'est pas un défaut ;
- les joueurs de test ne bougent pas, ne font pas de tâches et n'appuient sur rien.

## 5. Pendant la séance

- **L'utilisateur clique, Claude lit les journaux.** Ne pas piloter le jeu à la souris. Dire précisément quoi cliquer et quoi observer.
- Journaux du profil (`%APPDATA%\Thunderstore Mod Manager\DataFolder\AmongUs\profiles\Default\BepInEx`) : `LogOutput.log` ; `config\ProjetMogus-decisions.log`, gardé d'un lancement à l'autre. Piles d'appels : `%USERPROFILE%\AppData\LocalLow\Innersloth\Among Us\Player.log`. Retard d'écriture : jusqu'à une minute.
- La copie testeur (`%LOCALAPPDATA%\ProjetMogus`) n'est pas le profil de la séance. Vue depuis l'application Claude, elle est périmée : la vraie se lit par `\\localhost\C$\Users\<compte>\AppData\Local\ProjetMogus`.
- **Ne jamais fermer ni relancer le jeu pendant que l'utilisateur joue.** Une installation exige le jeu fermé : le lui demander, puis `tester.ps1`, `lancer.ps1 -SansLancer`, et relancer le contrôle de l'étape 2 pour vérifier l'empreinte. Avant qu'il relance le jeu, lire le journal de la partie précédente : il sera effacé.
- Un retour de l'utilisateur se confirme d'abord au journal (ce qui a été décidé, et pourquoi), puis se corrige. Toute logique de décision corrigée ou ajoutée a son test unitaire et sa ligne de journal.
- Avant de retirer ou de changer une règle reprise de Better Other Roles, relire `docs\regles-roles-bor.md`. Appuis sur MiraAPI : voie publique d'abord, sinon listés dans `docs\dependances-miraapi.md`.
- Toute image ou tout son créé est montré à l'utilisateur et validé par lui.
- Noter au fil de l'eau, pour chaque repère : validé, non validé, ou retour, avec l'heure et l'installation qui a produit le résultat.

## 6. Clore la séance

- `outils\livrable\procedure-de-test.html` : étiquettes des repères vus (`class="fait"`, « Validé j/m »), nouveaux repères pour ce qui a été ajouté.
- `docs\essais-en-jeu.md` : chaque repère validé dans la procédure y est reporté le jour même, case cochée avec le repère et la date (« (C9.4, validé le 14 décembre) ») ; un repère sans ligne en reçoit une. La procédure fait foi : aucun repère validé ne doit manquer dans cette liste (72 cases cochées pour 165 repères validés le 14 décembre 2026, avant rattrapage).
- `PLAN.md` : une puce en tête de « Installé mais pas encore vérifié en jeu » (version, heure de lancement, repères validés, retours et décisions dans les mots de l'utilisateur, ce qui est écrit mais pas installé, ce qui reste à compter au classement).
- Pseudos, jamais de prénoms, dans tout fichier du projet.
- Commit, numéro de version et livrable seulement si l'utilisateur le demande. Une version publiée est aussi installée dans le profil, jeu fermé, et le classement des testeurs est mis à jour avant le livrable.
