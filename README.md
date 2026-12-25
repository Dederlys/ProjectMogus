# Projet Mogus

**English** | [Français](README.fr.md)

A mod for [Among Us](https://www.innersloth.com/games/among-us/) that adds roles, tweaks the maps and gives the host finer control over the settings. It is designed to stay fun in small groups. In-game text is available in English and French, following the game's language.

> **Test version (0.1.18).** The mod is playable on PC (Steam), but some features have not been checked in multiplayer yet. The Android version, planned through [Starlight](https://allofus.dev/guides/starlight-dev-guide/), compiles but has never been run. iOS is not planned. What changed in each version is in the [changelog](CHANGELOG.md).

## Roles

| Team | Roles |
|---|---|
| Crewmates | Sheriff, Deputy, Mayor, Engineer, Medic, Tracker, Detective, Swapper, Medium, Trapper, Portalmaker, Lighter, Nice Guesser |
| Impostors | Ninja, Bounty Hunter, Evil Guesser, Morphling, Trickster, Undertaker, Bomber |
| Neutrals | Jester, Arsonist, Vulture, Thief |
| Modifiers, on top of a role | Bait, Tie Breaker, Chameleon, Bloody, Lovers |

The host chooses how many special roles each team gets. The lobby shows a warning if the requested distribution is impossible.

## Maps

- **All maps**: random map selection with a chance for each map, separate settings per map (vision, kills, tasks, meetings), and vents that can be shown on the map.
- **The Skeld**: Admin table that can be disabled, Vitals in Communications, extended vent network.
- **Polus**: Vitals in Laboratory, Wi-Fi and Chart Course swapped, cold temperature task outside, improved vent network, adjustable seismic countdown.
- **The Fungle**: binoculars limited to one player at a time, a shared view, and a glint that gives away whoever is watching.

Every map change has its own setting.

## Quality of life

- Settings profiles you can save and reload.
- A reminder of your role and tasks under your name in meetings.
- An end-of-game summary with everyone's role, tasks and cause of death.
- Several players can scan at once, dead players' pets can be hidden, and key labels follow your keyboard layout.

## Playing

There is no download yet: you need to build the mod yourself.

- **Every player** needs the same version of the mod, along with [BepInEx](https://github.com/BepInEx/BepInEx) 6 (IL2CPP), [Reactor](https://github.com/NuclearPowered/Reactor) 2.5.1-ci.435 and [MiraAPI](https://github.com/All-Of-Us-Mods/MiraAPI) 0.6.1.
- **Online**, the official servers kick modded players. The mod adds and selects the "Modded EU (MEU)" region. This choice is shared with the unmodded game, so switch back to your usual region to play without the mod.

## Building

You need Windows and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
# Build, then copy the DLL to BepInEx/plugins
dotnet build ProjetMogus.csproj -c Release -p:AmongUs="<folder containing BepInEx>"

# Check Android compatibility
dotnet build ProjetMogus.csproj -c Release -p:GameLibs=Android

# Build the artists' art version (default: IA, the original AI-made art)
dotnet build ProjetMogus.csproj -c Release -p:Edition=Artistes

# Build both versions, then run the unit tests, without the game
powershell -ExecutionPolicy Bypass -File .\tester.ps1

# Make both versions and check their artwork
powershell -ExecutionPolicy Bypass -File .\outils\fabriquer-versions.ps1
```

The DLL goes to `bin\Release\IA\` or `bin\Release\Artistes\`. Both versions can play together: see [docs/deux-versions.md](docs/deux-versions.md) (in French).

Code comments and the documents in this repository are in French.

## Inspirations and credits

Projet Mogus owes a lot to the Among Us modding community.

**Roles**
- [Better Other Roles](https://github.com/EnoPM/BetterOtherRoles) by EnoPM (GPL-3.0): the main source for the roles, their rules, their default settings and several colors. The code was rewritten for MiraAPI; the rules we noted are in [docs/regles-roles-bor.md](docs/regles-roles-bor.md) (in French).
- [The Other Roles](https://github.com/TheOtherRolesAU/TheOtherRoles) (GPL-3.0): the mod Better Other Roles is based on.

**Maps**
- [Better Polus](https://github.com/Brybry16/BetterPolus) by Brybry16 (MIT, © 2021 Brybry16): the Polus changes and their locations.
- Better Other Roles again, for the ideas behind the changes to The Skeld.

**Sounds**
- The Trapper's trap sound (`Resources/Commun/PiegeLoup.wav`) is the `trapperTrap` file from Better Other Roles, inherited from The Other Roles (GPL-3.0), converted to 16-bit WAV. According to their credits list, it is made of two Freesound clips released under CC0 1.0: [Karabiner_Click_04.wav](https://freesound.org/people/Rudmer_Rotteveel/sounds/457454/) by Rudmer_Rotteveel and [Steel Spring Bear Trap](https://freesound.org/people/fractionalist/sounds/644245/) by fractionalist.
- The Lovers' grief sound of the "AI" build (`Resources/IA/Chagrin.wav`) is home-made: a short music-box melody computed by `docs/propositions/chagrin-son.ps1`, with no recording involved.

**Artwork**
- The mod comes in two builds made from the same code, which can play together: one with its original, AI-made artwork (except the leaves of the Ninja's trace, from OpenMoji, shared by both); the other, for Starlight, with freely licensed artwork by artists ([game-icons.net](https://game-icons.net), [OpenMoji](https://openmoji.org), Twemoji, Material Design Icons) and images read from the game. Authors, licences and changes: [Resources/Artistes/CREDITS.md](Resources/Artistes/CREDITS.md) (in French, with an English summary). How it works: [docs/deux-versions.md](docs/deux-versions.md) (in French).

**Technical references**
- [Town of Us Mira](https://github.com/AU-Avengers/TOU-Mira), [Town of Host](https://github.com/tukasa0001/TownOfHost), [LevelImposter](https://github.com/DigiWorm0/LevelImposter) and [Launchpad Reloaded](https://github.com/All-Of-Us-Mods/LaunchpadReloaded) (GPL-3.0).

**Foundations**
- [MiraAPI](https://github.com/All-Of-Us-Mods/MiraAPI), [Reactor](https://github.com/NuclearPowered/Reactor) and [BepInEx](https://github.com/BepInEx/BepInEx), without which this mod would not exist.

Thanks also to the beta testers for their evenings and their bug reports.

## License

The code is released under the [GNU General Public License, version 3](LICENSE).

Material from Among Us belongs to Innersloth and is not covered by this license. The mod contains no image from the game: those it reuses, such as the Polus scanner for the portals, are read from your own copy of the game.

*This mod is not affiliated with Among Us or Innersloth LLC, and the content contained therein is not endorsed or otherwise sponsored by Innersloth LLC. Portions of the materials contained herein are property of Innersloth LLC. © Innersloth LLC.*
