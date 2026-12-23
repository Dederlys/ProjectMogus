# Projet Mogus

[English](README.md) | **Français**

Un mod pour [Among Us](https://www.innersloth.com/games/among-us/) qui ajoute des rôles, retouche les cartes et donne à l'hôte des réglages plus fins. Il est pensé pour rester amusant en petit groupe. Textes en français et en anglais, selon la langue du jeu.

> **Version de test (0.1.14).** Le mod se joue sur PC (Steam), mais une partie des fonctions n'a pas encore été vérifiée à plusieurs. La version Android, prévue avec [Starlight](https://allofus.dev/guides/starlight-dev-guide/), compile mais n'a jamais été lancée. iOS n'est pas prévu. Ce qui change à chaque version est dans le [journal des versions](CHANGELOG.fr.md).

## Rôles

| Camp | Rôles |
|---|---|
| Équipage | Shérif, Adjoint, Maire, Ingénieur, Médecin, Traqueur, Détective, Échangeur, Médium, Trappeur, Faiseur de portails, Éclaireur, Devin gentil |
| Imposteurs | Ninja, Chasseur de primes, Devin maléfique, Morphling, Farceur, Croque-mort, Poseur de bombe |
| Neutres | Bouffon, Pyromane, Vautour, Voleur |
| Modificateurs, en plus du rôle | Appât, Départage, Caméléon, Sanglant, Amoureux |

L'hôte choisit combien de rôles spéciaux donner à chaque camp. Le salon le prévient si la répartition demandée est impossible.

## Cartes

- **Toutes les cartes** : tirage au sort avec des chances par carte, réglages propres à chacune (vision, meurtre, tâches, réunions), évents affichables sur la carte.
- **The Skeld** : table d'administration désactivable, signes vitaux en Communications, réseau d'évents étendu.
- **Polus** : signes vitaux au Laboratoire, Wi-Fi et navigation échangés, température froide dehors, réseau d'évents amélioré, compte à rebours sismique réglable.
- **The Fungle** : jumelles limitées à un joueur à la fois, vue commune, et un reflet qui trahit celui qui observe.

Chaque changement de carte a son propre réglage.

## Confort

- Profils de réglages à enregistrer et à recharger.
- Rappel du rôle et des tâches sous les pseudos en réunion.
- Résumé de fin de partie : rôle, tâches et cause de la mort de chacun.
- Scan à plusieurs, familiers des morts masqués, touches affichées selon la disposition du clavier.

## Jouer

Il n'y a pas encore de version à télécharger : il faut compiler le mod.

- **Tous les joueurs** doivent avoir la même version du mod, avec [BepInEx](https://github.com/BepInEx/BepInEx) 6 (IL2CPP), [Reactor](https://github.com/NuclearPowered/Reactor) 2.5.1-ci.435 et [MiraAPI](https://github.com/All-Of-Us-Mods/MiraAPI) 0.6.1.
- **En ligne**, les serveurs officiels expulsent les joueurs moddés. Le mod ajoute et sélectionne la région « Modded EU (MEU) ». Ce choix est partagé avec le jeu normal : rechoisissez votre région habituelle pour jouer sans le mod.

## Compiler

Il faut Windows et le [SDK .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
# Compiler, puis copier la DLL dans BepInEx/plugins
dotnet build ProjetMogus.csproj -c Release -p:AmongUs="<dossier contenant BepInEx>"

# Vérifier la compatibilité Android
dotnet build ProjetMogus.csproj -c Release -p:GameLibs=Android

# Compiler la version aux images d'artistes (défaut : IA, les images d'origine)
dotnet build ProjetMogus.csproj -c Release -p:Edition=Artistes

# Compiler les deux versions, puis lancer les tests unitaires, sans le jeu
powershell -ExecutionPolicy Bypass -File .\tester.ps1

# Fabriquer les deux versions et contrôler leurs images
powershell -ExecutionPolicy Bypass -File .\outils\fabriquer-versions.ps1
```

La DLL sort dans `bin\Release\IA\` ou `bin\Release\Artistes\`. Les deux versions jouent ensemble : voir [docs/deux-versions.md](docs/deux-versions.md).

## Inspirations et remerciements

Projet Mogus doit beaucoup à la communauté des mods d'Among Us.

**Rôles**
- [Better Other Roles](https://github.com/EnoPM/BetterOtherRoles) d'EnoPM (GPL-3.0) : la source principale des rôles, de leurs règles, de leurs réglages par défaut et de plusieurs couleurs. Le code a été réécrit pour MiraAPI ; les règles relevées sont dans [docs/regles-roles-bor.md](docs/regles-roles-bor.md).
- [The Other Roles](https://github.com/TheOtherRolesAU/TheOtherRoles) (GPL-3.0) : le mod dont Better Other Roles est issu.

**Cartes**
- [Better Polus](https://github.com/Brybry16/BetterPolus) de Brybry16 (MIT, © 2021 Brybry16) : les changements de Polus, avec leurs emplacements.
- Better Other Roles, encore, pour les idées de changements de The Skeld.

**Sons**
- Le bruit du piège du Trappeur (`Resources/Commun/PiegeLoup.wav`) est le fichier `trapperTrap` de Better Other Roles, hérité de The Other Roles (GPL-3.0), converti en WAV 16 bits. D'après leur liste de crédits, il est fait de deux sons Freesound placés en CC0 1.0 : [Karabiner_Click_04.wav](https://freesound.org/people/Rudmer_Rotteveel/sounds/457454/) de Rudmer_Rotteveel et [Steel Spring Bear Trap](https://freesound.org/people/fractionalist/sounds/644245/) de fractionalist.
- Le son du chagrin des Amoureux de la version « IA » (`Resources/IA/Chagrin.wav`) est fait maison : une petite mélodie de boîte à musique calculée par `docs/propositions/chagrin-son.ps1`, sans aucun enregistrement.

**Images**
- Le mod existe en deux versions faites du même code, qui jouent ensemble : l'une avec ses images d'origine, faites par IA (sauf les feuilles de la trace du Ninja, d'OpenMoji, communes aux deux) ; l'autre, pour Starlight, avec des images d'artistes sous licence libre ([game-icons.net](https://game-icons.net), [OpenMoji](https://openmoji.org), Twemoji, Material Design Icons) et des images lues dans le jeu. Auteurs, licences et changements : [Resources/Artistes/CREDITS.md](Resources/Artistes/CREDITS.md). Fonctionnement : [docs/deux-versions.md](docs/deux-versions.md).

**Références techniques**
- [Town of Us Mira](https://github.com/AU-Avengers/TOU-Mira), [Town of Host](https://github.com/tukasa0001/TownOfHost), [LevelImposter](https://github.com/DigiWorm0/LevelImposter) et [Launchpad Reloaded](https://github.com/All-Of-Us-Mods/LaunchpadReloaded) (GPL-3.0).

**Fondations**
- [MiraAPI](https://github.com/All-Of-Us-Mods/MiraAPI), [Reactor](https://github.com/NuclearPowered/Reactor) et [BepInEx](https://github.com/BepInEx/BepInEx), sans lesquels ce mod n'existerait pas.

Merci aussi aux bêta-testeurs, pour leurs soirées et leurs rapports de bugs.

## Licence

Le code est distribué sous [licence publique générale GNU, version 3](LICENSE).

Les éléments issus d'Among Us appartiennent à Innersloth et ne sont pas couverts par cette licence. Le mod ne contient aucune image du jeu : celles qu'il réutilise, comme le scanner de Polus pour les portails, sont lues dans votre propre copie du jeu.

*This mod is not affiliated with Among Us or Innersloth LLC, and the content contained therein is not endorsed or otherwise sponsored by Innersloth LLC. Portions of the materials contained herein are property of Innersloth LLC. © Innersloth LLC.*
