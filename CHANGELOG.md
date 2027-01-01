# Changelog

**English** | [Français](CHANGELOG.fr.md)

What changed for players in each version of Projet Mogus. These are test versions: every player in a game needs the same one.

## [0.1.23] - 2027-01-01

### Added
- **Bomber: the Bomb button shows the time left before the explosion.** While the bomb is in place, the button shows in red the seconds left, instead of its cooldown. The Bomber knows when it will go off, even far away from it. Once the bomb is gone (explosion, defusal or meeting), the button shows its cooldown again, which kept running since the bomb was planted: the rules do not change. Suggested by Agent N. To be confirmed in game.

## [0.1.22] - 2026-12-27

### Added
- **Game journal, on the host.** For each game, the host's game writes a file into `BepInEx\config\ProjetMogus-games`: settings, roles, deaths, meetings and votes, sabotages, vents, tasks, role actions, and everyone's position twice a second. It is meant for statistics and for replaying a game afterwards. It changes nothing in the game and stays on the host's device. Chat messages are not in it: only who wrote, and when.
- **"Game journal: player facts" setting** ("Miscellaneous" group, on by default). Each player's game tells the host, and only the host, what only that player knows: a task or console opened, doors closed, what their role learns. Each message is a few bytes and the other players receive nothing. When the host turns it off, nothing is sent any more.

### Changed
- **Bait: if the Vulture eats the body before the report, the killer no longer reports anything.** Before, the meeting started anyway, on a body that was gone, and the killer was exposed although nobody had found anything. This is a deliberate difference from Better Other Roles.

## [0.1.21] - 2026-12-27

### Fixed
- **Lovers, couple with an Impostor: the crew can win by tasks again.** While the Impostor Lover and their partner are both alive, the Crewmate Lover's tasks no longer count, neither in the task bar nor towards the task win, as in Better Other Roles. Before, they always counted: the Crewmate Lover wins with their partner and has no reason to finish them, so the bar never filled up. If either Lover dies or leaves the game, those tasks count again and the bar goes back down. Nothing changes for a couple of two Crewmates. To be confirmed in game.
- **Mod log**: the error line "Profils : bouton « SaveButton » … introuvable" no longer shows at every launch; the "Save into the active profile" button already worked.

## [0.1.20] - 2026-12-26

### Fixed
- **Outline left on the target after death**: the coloured outline a role button draws on its target (Shoot, Track, Handcuff, Steal, Douse, Shield, Sample, Mark) stayed on that player until the end of the game when you died or changed role. Most visible case: the Sheriff dying from their own shot. The outline is now removed. To be confirmed in game.
- **Aftermath of an internal error**, for rare cases not reproduced in game: the start-of-game shield and the Morphling's borrowed look end on time even after a display error; the Arsonist bar, the Undertaker's dragging, the scan queue and the Bounty Hunter's penalty stop cleanly instead of filling the log.

### Changed
- **Lighter mod on every frame**, mostly useful on phones. Nothing should change on screen; to be confirmed in game.
  - Role panel (below the tasks): its text is no longer rebuilt on every frame.
  - Chameleon: only players with the modifier are tracked, and nothing is done in a game without a Chameleon.
  - Arsonist: the button counts the players left to douse once per frame; it still switches to "Ignite" on the last douse, or as soon as the last undoused player dies or leaves.
  - Engineer, target outlines, The Fungle binoculars (nothing on other maps any more), MIRA HQ admin table, Ninja arrow, position of the "Shoot" and "Steal" buttons.

## [0.1.19] - 2026-12-26

### Fixed
- **Robbed impostor could still sabotage**: an impostor whose role was taken by the Thief can no longer sabotage once dead. The Sabotage button is hidden and the sabotage map is replaced by the ordinary map. To be confirmed in multiplayer.
- **Medic shield outline on the wrong player**: the shield of one game could leave its blue outline on another player for the whole next game, on one player's screen only (seen on the cameras on 26 December). To be confirmed in multiplayer.
- **Leftovers from one game in the next**, to be confirmed in game. Every role was reviewed: what a game leaves behind is now forgotten as soon as players are back in the lobby.
  - Bomber: a bomb still in place when the game ends no longer explodes when the next one starts.
  - Portalmaker: portals can no longer be used in the lobby.
  - Trapper: a trap from the previous game no longer catches anyone at the start.
  - The Fungle binoculars: no more "wait cancelled" message or view left over from the previous game.
  - Start-of-game shield: no more rainbow outline in the lobby.
  - Bloody: no more drops in the lobby.
  - Morphling: everyone gets their own look back when the game ends.
  - Deputy, Trickster, Chameleon, Lovers, Guesser: handcuffs, boxes, fading, the second ejection and the guess window no longer carry over from one game to the next.

## [0.1.18] - 2026-12-25

### Fixed
- **Game closing when you are killed**: the game could close at once during the kill animation when the killer had one of the mod's roles (twice in the game of 25 December). In its mild form, the animation simply did not play for the victim. To be confirmed in multiplayer.
- **A player leaving in the middle of a game**, to be confirmed in multiplayer:
  - Swapper: the swap of a Swapper who left during the meeting is cancelled, as it is when they die.
  - Mayor: the vote of a Mayor who left during the meeting no longer counts twice.
  - Lovers: when a player leaving puts the impostors level with the crewmates, the game goes on if an impostor lover is alive with their partner, as it does after a kill or a vote.
  - Arsonist: dousing a target who leaves the game stops at once and the button is given back.
  - Bait: the killer reports the body even if the Bait, already killed, leaves the game during the delay.
  - Vulture, Jester, Arsonist: their win is no longer lost when the host leaves the game at the moment it is announced; the new host announces it instead.

## [0.1.17] - 2026-12-25

### Added
- **Vents on the admin table**: the "Vents on the map" setting now also applies to the admin table, on every map that has one. Same values as before (hidden, impostors only, everyone), same colour per vent network. Vents are drawn behind the counted players.

### Changed
- **Vision in steps of 0.125**: "Crewmate vision" and "Impostor vision" now move in steps of 0.125 instead of 0.25, in each map's settings and in the game's own settings. A value such as 0.375 is shown with three decimals. To be confirmed in game.
- **Cooldowns at the start of a game**: role buttons are ready ten seconds after the intro, like the Kill button, instead of waiting for their full cooldown (often 30 seconds). This is the Better Other Roles rule. The "first cooldown" of the Ninja and the Arsonist now includes the intro. To be confirmed in game.

## [0.1.16] - 2026-12-24

### Added
- **Surprise**: a new "Surprise" setting in the "Miscellaneous" group. Find out in game.

## [0.1.15] - 2026-12-23

### Added
- **MIRA HQ, admin table by wings**: the table shows one group of players per wing instead of one counter per room. The map takes the colours of the door log: north wing in blue, south-west wing in green, south-east wing in orange. The corridors of a wing count as part of the wing. The Y-shaped corridor, between the three sensors, stays grey, and players standing in it are not shown. "Admin table by wings" setting in the MIRA HQ settings, on by default; when off, the game's own table is back.

### Changed
- **Sheriff and Thief**: the "Shoot" and "Steal" buttons sit above the Use button, where an impostor's Kill button is. To be confirmed in game.

## [0.1.14] - 2026-12-23

### Added
- **Two editions of the mod**: "OG", with the original artwork and melody, and "Starlight", with artwork by artists and images from the game, and no AI-made image or sound. Both play together in the same game: same roles, same settings, same rules. On the main menu, the edition name follows the mod name.

### Changed
- **Ninja**: the trace left by an assassination is a heap of leaves, drawn from two layouts. Size, colours and duration are unchanged.
- **Medium**: the soul is the game's animated ghost, pale and the same for every soul, at the size of the former soul.
- **Starlight edition**: the Shoot, Steal and Question buttons and the screen-edge arrows use images from the game. On the roles screen, each line is slightly darker than the role colour and the text is almost white, so the icons stand out.

### Fixed
- **Bloody and Ninja**: on Polus, the blood and the Ninja's trace could not be seen on the Dropship ramp. Fix to be confirmed in game.

## [0.1.13] - 2026-12-20

### Changed
- **Ghost zoom out**: a task opened in the far view now plays as it does in the normal view. It shows at its usual size, the far view stays behind it, and its window no longer shrinks while closing.
- **Start-of-game shield**: it no longer stops a guess. In a meeting, the protected player has a target button like everyone else, and a correct guess kills them. The shield still stops the Kill button, the Sheriff shot, the Thief steal, the Ninja assassination and the bomb.

### Fixed
- **Ghost zoom out**: in the far view, many tasks were off: wires drawn too long, card swipe far too sensitive, sliders and levers not following the mouse, objects too small. The Polus keys task could not be done.
- **Ghost zoom out**: in the far view, the buttons at the top of the screen squeezed together until they overlapped, and the task list left the screen.
- **Mod buttons**: during a comms sabotage, every mod button showed the comms-down symbol over its image. The buttons worked, but could no longer be read.

## [0.1.12] - 2026-12-19

### Added
- **Ghost zoom out**: a dead Crewmate or neutral gets two buttons at the top right, "−" to see further and "+" to come back. Each "−" shows twice as far, up to the whole map. The view stays centred on the ghost, the interface keeps its size and tasks can be done without leaving the zoomed-out view. Dead Impostors do not get these buttons: they can still sabotage. Setting "Ghost zoom out (crewmates and neutrals)" in "Miscellaneous", on by default. Not tried in game yet.
- **Start-of-game shield**: at the start of the game, one player can be protected for a while from every kind of kill: Kill button, Sheriff shot, Thief steal, Ninja assassination, guess, bomb. They wear a rainbow outline that every player sees. Whoever tries loses neither their cooldown nor their mark. Votes are not stopped, and the countdown keeps running during meetings. Settings in "Miscellaneous": "Start-of-game shield" ("Nobody" by default, "First death of the previous game" or "A random player") and its duration (80 s by default, 10 to 180). Not tried in game yet.
- **Tie Breaker**: when they break a tie, the ejection text ends with "(Tie Breaker)", for every player.

### Changed
- **Lovers**: a couple of two Crewmates no longer has a win of its own. They win with the crew, and the game no longer stops at three players alive. A couple with an Impostor in it keeps its own win.

### Fixed
- **Dead players' pets**: with "Hide dead players' pets from the living", they were never hidden. Fix still to be confirmed in game.
- **Lovers**: a player could see themselves as a Lover in a game with no couple. The couple of the previous game was still remembered.
- **Trickster**: with "Vents on the map", their boxes showed on every player's map. Only the Trickster sees them there.
- **Test tools**: "Host is one of the Lovers", left ticked, also applied online. It now only works in a local game.
- **Lobby**: an error when the lobby opened with more Impostor roles than the cap allows.

## [0.1.11] - 2026-12-14

### Added
- **Lovers**: with "Both Lovers die", when a Lover is voted out, a second ejection right after shows every player the death of their partner: "X couldn't bear to lose Y." On The Airship, the sentence is added to the text of the first ejection instead.

### Changed
- **Lovers**: the partner's name is shown on the role reveal screen, under the role description ("♥ You are in love with X ♥"), as in Better Other Roles. The line at the bottom of the screen during the game is gone; the heart after both names stays.
- **Lovers**: the grief animation is redone in the style of the game's kill animations: white flash, the game's own band, choppy movement, thick-outlined pictures, character at the size of the game's victims. Size still to be confirmed in game.
- **Lovers**: the grief animation now only plays for a death during a round. After a vote, the second ejection replaces it; in a meeting, the vote cards hid part of it.

## [0.1.10] - 2026-12-13

### Added
- **Lovers**: when their partner dies, the Lover who dies of grief sees a short animation: their character cries, a heart breaks in a speech bubble, then they fall over. A short music-box melody plays with it. Only they see and hear it.
- **Guessers**: "Number of guesses" and "Nice Guesser shots" can be set to "∞", below 1: guesses are no longer counted for the game. The default stays 2, and the limit of one guess per meeting does not change.
- **Evil Guesser**: new setting "Can target Impostors", on by default.

### Changed
- **Evil Guesser**: they can target their fellow Impostors, as in Better Other Roles. Turn "Can target Impostors" off to spare them as before.
- **Meetings, light or dark colour**: the letter is in brackets, "(L)" or "(D)". A line too wide under a name is shrunk to fit the box.
- **Medium**: the soul has a new drawing, a small haloed character floating under a sheet. With "Only one question per soul", the questioned soul flies up in a zigzag and fades out.
- **Trickster**: the "Box" button disappears as soon as the last box is placed. "Lights" still appears after the next meeting.

### Fixed
- **Role buttons**: at the start of a game, a button kept the cooldown left over from the previous game. Each button now starts on its full cooldown, or on its "first cooldown" for the Arsonist and the Ninja.
- **Medic**: a Sheriff shot or a Thief steal stopped by the shield no longer starts the button's cooldown.
- **Medic and Ninja**: an assassination stopped by the shield no longer leaves a trace, no longer makes the Ninja invisible and no longer shows anything to the shielded player. The mark is lost.
- **Trickster**: on Polus, a box placed against the emergency button table could not be used. Fix to be confirmed in game.

## [0.1.9] - 2026-12-12

### Added
- **Meetings, light or dark colour**: a letter under each name tells whether the player's colour counts as light (L) or dark (D); in French, C and O. It helps read the clues from the Medium, the Detective and the portal log. Player setting "Light or dark colour", in the "Projet Mogus" tab of the game options, on by default.

### Changed
- **Medium**: a soul's answer no longer shows at the bottom of the screen. It is written in the Medium's chat at the next meeting, for the Medium only; in game, a line only says the soul has answered. "I died N s ago" counts up to the meeting.
- **Medium**: souls are half the size of a player.
- **Lighter**: their vision now depends only on their two settings, "Vision with lights on" and "Vision with lights off", which read like the game's Crewmate vision. Crewmate vision is no longer part of the calculation: set the Lighter higher for them to see farther than Crewmates.
- **Arsonist**: in the strip, a dead player is fully black, doused or not. They used to look like a player not doused yet.

## [0.1.8] - 2026-12-10

### Changed
- **Arsonist**: in game, the player strip sits at the bottom left of the screen, a corner kept free of buttons. During meetings it stays centred under the vote boxes.
- **The Fungle binoculars**: after an ejection, the delay before you can take the binoculars again shows on the "Use" button when you stand near them, like a role button's cooldown. The ejection message no longer gives the seconds.

### Fixed
- **3-player games**: the game plans no impostor under 4 players, so the game ended at once. One impostor is now kept from 3 players, when the lobby asks for at least one.
- **Meetings, colorblind mode**: the color name was written over the role line under the name. It now goes at the end of that line ("Impostor · Pink").
- **Version number**: 0.1.7 still announced itself as 0.1.6 in game and in the log (fixed on 10 December in the 0.1.7 package).

## [0.1.7] - 2026-12-10

### Added
- **Online games with 3 players**: the host can start with 3 players instead of 4. Only the host needs this version to start, but every player in a game still needs the same one.
- **Arsonist**: a strip at the bottom of the screen shows every other player in their color, without cosmetics. Bright: doused; dimmed: not doused yet; dark: dead. The dead only show up at meetings. The strip stays visible during meetings.
- **Vulture**: the "Eat" button carries a counter of the bodies left to eat; at 0, they win.

### Changed
- **Lighter**: their vision is based on the Crewmate vision set in the lobby (1.5 times theirs by default). Before, they could see less far than the Crewmates when Crewmate vision was set high.
- **Sending logs**: map dumps (`ProjetMogus-carte-*.txt`) are sent too.

### Removed
- **Arsonist**: the "Doused: x/y" count and the orange names. The count's total of living players dropped mid-round and gave away when kills happened.
- **Vulture**: the "Bodies eaten: x/y" line, replaced by the button counter.

## [0.1.6] - 2026-12-09

### Added
- **Medic**: when the shield stops a kill, the killer hears the game's error sound (the one from a badly swiped card). Only the killer hears it.
- **Trapper**: a metallic snap when the trap is placed (heard by the Trapper) and when a player is caught (heard by that player).
- **Trickster**: their boxes are shown on their own map.
- **Game summary**: every role is written in its own color, including the roles a player went through (Deputy → Sheriff, Thief → stolen role).
- **Test tools**: test players are moved back around the meeting spot at every meeting.

### Changed
- **Trapper**: the trap now follows the Better Other Roles rules. Only the Trapper, ghosts and the players it caught can see it; a caught player sees it from the moment they are caught until it is removed.
- **Settings**: the "Roles" and "Modifiers" buttons sit side by side on the mod's settings page, so nothing overflows the frame any more.
- **Under the hood**: role and modifier draws, the Deputy's handcuffs, the Undertaker's kill block and the map chance sliders now go through MiraAPI's public API. What still relies on MiraAPI's internals is listed in [docs/dependances-miraapi.md](docs/dependances-miraapi.md) (in French).

### Fixed
- **Bounty Hunter**: the short kill cooldown after killing the bounty never applied; the kill was punished as a wrong target instead.
- **Morphling**: killed while morphed, they get their own look back.
- **Chameleon**: everyone was invisible from the intro on; they are now visible at the start of the game.
- **Swapper**: the names of swapped players no longer take the Swapper's color in the vote results.
- The warning about an impossible role distribution no longer runs out during the intro.

### Removed
- **Swapper**: the confirm button. Ticking the second box starts the swap at once; a single ticked box can still be unticked.
- **Trapper**: a full trap is no longer revealed to everyone.

## [0.1.5] - 2026-12-08

Nothing new on screen: the mod is lighter and sturdier.

### Changed
- Less work on every frame: role text lines, arrows to bodies, key labels on buttons.
- **Portals**: their image is read from your copy of the game at launch.

### Fixed
- An error in the Ninja's arrow, the "Enter" button or the distribution warning no longer switches it off until the game is closed.
- The Swapper's errors are written to the log.

### Removed
- The portal image file is no longer shipped with the mod.

## [0.1.4] - 2026-12-08

### Added
- An icon for every role and modifier in the menus.
- The Modifiers tab looks like the Roles tab, Lovers included, and a modifier can be set to 0.
- Projet Mogus and its version appear in the mod list on the main screen.
- **Testers**: the script that gathers the logs hides the account's date of birth before they are sent.

### Changed
- **Draw**: when there are not enough slots, modifiers and roles set to 100% are shared fairly.
- **Modifiers**: in a real game, players no longer see their own modifier. Lovers still see their partner, and the game summary shows everyone's modifiers.
- Ticking a map's own settings starts from the base settings.
- The role description under the tasks spans several lines.

### Fixed
- **Ignored settings**: some effects kept their default value whatever the setting said (bodies the Vulture must eat; durations for the Morphling, the Ninja and the Trickster; some Medic, Deputy and Trapper settings).
- Markers of duplicated tasks no longer stay on the map.
- The "Enter" button is no longer greyed out when the portal can be used.

## [0.1.3] - 2026-12-07

Fixes after the first evening with four players.

### Added
- **Online games**: the mod adds and selects a modded server region; the official servers kicked modded players.
- **Lovers**: a private chat during the round.
- **Swapper**: the two cards trade places in front of everyone.

### Changed
- **Deputy**: by default, becomes Sheriff after the meeting that follows the Sheriff's death, and gives up the handcuffs.
- **Trapper**: smaller trap. **Portalmaker**: portals are invisible until they are active.
- **Trickster**: smaller boxes, a "Lights" button, lights that go out gradually and only once per game.
- **Medic**: a more discreet shield, lost when the Medic dies. The protected player sees the outline only after an adjustable delay (15 seconds by default); other living players never do.
- **The Fungle binoculars**: the shared view no longer leaves the map, the glint is limited to the dial and appears after 2 seconds, and dead players no longer disturb the living.
- Only one modifier per player.
- The medbay scan is no longer reserved to the same player.

### Fixed
- A crash when opening the mod's settings.
- The Medic's blue flash staying on screen.
- **Chameleon and Ninja**: the color name shown by the colorblind aid disappears with them.
- **Trapper**: players are caught only by walking on the trap, no longer by passing next to it.
- **Game summary**: "killed by X" was missing for the last death; the Thief's victim is shown as "Fallen"; "Deputy → Sheriff".

## [0.1.2] - 2026-12-07

### Added
- **Portalmaker**: one button per portal, named after its room, to choose where to go; the "Portal" button disappears once both are placed; an "Enter" button for everyone near a portal.
- **Thief**: after stealing an Impostor role, the other Impostors' names turn red.

### Changed
- **Guessers**: boxes on a white background, a scrolling list instead of pages; every guess, right or wrong, plays the kill sound for everyone.
- **Settings**: never more Impostor roles than Impostors; the Vulture wins with 3 bodies; role lists in alphabetical order.
- **Display**: the "End" and "Role" test buttons move to the top right; the game summary moves to the left with a new layout and the Thief's tasks.
- The same purple portal on every map.

### Removed
- The Guessers' confirmation step.
- The per-map setting for the number of Impostors.

## [0.1.1] - 2026-12-06

### Fixed
- The role color in the game summary.
- The Evil Guesser's window did not respond to clicks.

## [0.1.0] - 2026-12-05

First version sent to testers: 24 roles, 4 modifiers and the Lovers, random map selection, per-map settings, test tools and test presets.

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
