# Monkobra

A 3D vertical climbing game: scale a very tall tree while a cobra chases you from below. *Raiden* meets *Gold Miner*, in 3D.

Course project for USC CSCI-526, Fall 2026.

## Overview

You play a monkey racing up an endless tree. The cobra never stops climbing, and stamina drains with every meter. Dodge branches, then hold E or Space to reach for a banana and release to grab it: a clean grab is the only way to refill stamina. Every grab costs focus that would otherwise go to dodging, so each banana is a risk. Higher up, a rare coconut can be kept and spent with a quick double-tap to freeze the cobra for a while.

A king bars the way at 525 u (the Cobra King) and again at 1025 u (the Spider King), each fight harder than the last. Beating a boss scores points and a Golden Watermelon grants a Golden Crown, and beating the Cobra King or reaching the Spider King opens Hardcore Mode: an endless boss rush, a king every 100 u, where a choice of 2 boons follows every win. 22 achievements reward the feats along the way.

The pillars and mechanics are in the [Game Design Document](docs/monkobra-gdd.md), the reference games behind them in [Mechanic Research](docs/mechanic-research-doc.md), how they relate and are challenged in [Design Matrices](docs/design-matrices-doc.md), how each is taught in [Tutorialization](docs/tutorialization-doc.md), the climb section by section in [Level Design](docs/level-design-doc.md), every screen in [Game UI](docs/game-ui-doc.md), the metrics and their hypotheses in [Analytics Metrics](docs/analytics-metrics-doc.md), the playtest and survey notes in [Playtest Review](docs/playtest-review-doc.md), the hazards in [Mobs](docs/mob-doc.md), grabbing in the [Grab System](docs/grab-doc.md), the center messages in [PopUps](docs/pop-up-doc.md), difficulty in [Balance Design](docs/balance-doc.md), a full run in the [Gameplay Loop](docs/gameplay-loop-doc.md), the monkey's look and climb animation in the [Monkey Model](docs/monkey-model-doc.md), the shared look of every screen in [UI Style](docs/ui-style-doc.md), and playtest reports in [Analytics](docs/analytics-doc.md).

## Controls

| Input | Action |
| --- | --- |
| Up, Down or W, S | climb the tree |
| Left, Right or A, D | circle around the tree |
| Space, E or Enter (hold and release) | reach out and grab a banana |
| Space, E or Enter (quick double-tap) | spend a coconut to freeze the cobra |
| Space, E or Enter (press rapidly) | break free of a spider web |
| Esc or P; pause button, top right (click or tap) | pause or resume the run |
| R (while paused) | restart the run |
| R (lose screen) | restart the run |
| Nickname field (lose screen, online board only): type, then Enter or SAVE | save a display nickname without changing player identity |
| W, S or Up, Down; mouse hover (pause and lose screens) | move the highlight over Resume, Restart, Exit (back to the level selection) |
| Space, E, Enter or click (pause and lose screens) | confirm the highlighted option; on the lose screen with nothing highlighted, restart |
| Space, E, Enter, click or tap (title) | open the intro comic the first time, then the level selection |
| Space, E, Enter, click or tap (intro comic) | tap: finish the panel, then turn the page; hold 1 s, also on the Skip button: skip to the level selection |
| Esc or P (intro comic) | skip to the level selection at once |
| W, S or Up, Down; mouse hover (menus) | move the highlight |
| Space, E, Enter or click (menus) | confirm |
| Esc or P (level selection) | back to the title; closes the Achievements page first |
| A, D or Left, Right, then Space, E or Enter (boon choice after a Hardcore win) | pick 1 of 2 boons; a click or tap takes a card |
| Space, E or Enter (Hardcore guide card) | continue to the mode menu |
| Space, E or Enter (boss revive offer, ad, win popup) | watch the ad, skip the ad, continue |
| R (boss revive offer) | give up |

Every confirm key works everywhere a confirm is asked; Space is the one the hints teach. The course page button of the boss ad is clicked or tapped, never keyed. The full scheme is in [Input](docs/input-doc.md).

Gamepad: left stick or D-pad moves, the north button grabs (a double-tap spends a coconut), the south button breaks free of a web.

Touch: the first touch switches the game to touch mode, a key press switches it back, and every on-screen hint follows. A joystick appears bottom left and moves the monkey. The rest of the screen is the Space key: hold anywhere to reach and release to grab, double-tap anywhere to spend a coconut, tap rapidly to break free of a web, tap to start the run from the tutorial. Menus, the pause and lose screens and the boss buttons are tapped like any button.

Dev keys (their hints and the dev-only UI show only in development builds and the Editor; a release build keeps the keys live except F12): in a development build or the Editor F12 turns them on or off together with the on-screen list of these keys (off at start); F1 toggles the cobra no-clip cheat (the great cobra no longer kills), F2 toggles max energy (the stamina bar stays at max), F3 toggles a 5x speed buff, F4 on the level selection unlocks or re-locks Hardcore, F9 jumps the monkey to just below the Spider King (the Cobra King counted as beaten), 1 spawns a pineapple branch above the monkey, 2 a coconut branch, 3 a falling cobra, 4 a spider web (the list groups them under the headings Cheats, Progress, Spawn and Switch; F5 and F11 stay unbound, the browser takes them). The list lives in `HackShortcutConfig`, see [Hack Shortcuts](docs/monkobra-tdd.md#hack-shortcuts). The 2 boss fights are tested in the dev scenes `DEVBossCobraKingScene` and `DEVBossSpiderKingScene`, made by the Editor menu `Monkobra > Build Boss Dev Scenes`, see [Boss Dev Scenes](docs/monkobra-tdd.md#boss-dev-scenes). On a Mac laptop hold fn with the F key, since macOS takes F1 to F12 for system functions by default.

## Getting Started

First clone [u3d-playledger-md](https://github.com/kami-lel/u3d-playledger-md) into the same parent folder as this repository: the project reads its analytics package from there and does not compile without it. To turn a saved session file into a markdown report, see [Rendering a Report](docs/analytics-doc.md#rendering-a-report).

Open the repository folder through Unity Hub with Editor `6000.3.22f1` (Unity 6, URP), then open `TitleScene` and press Play (or open `GameplayScene` to start a run directly). Hardcore Mode unlocks after the Cobra King is beaten once, or once the Spider King's fight is reached; to start over use `Monkobra > Reset Progress & Achievements`; for testing press F4 on the level selection (in a development build or the Editor press F12 first). The game also runs in the browser from the WebGL builds for GitHub Pages and itch.io; the builds are described in [Build](docs/build-doc.md).

### Testing the Coconut

Coconuts appear only high on the tree and are rare, so a normal run meets few of them. For a quick check, press 2 during Play to spawn a coconut branch above the monkey, grab it, then double-tap Space to throw it and freeze the cobra.

The real values live in the Coconut group of `Settings/Player/PlayerBalanceConfig.asset`, see the [Grab System](docs/grab-doc.md#coconut).

### Anonymous Play Data

The game uploads anonymous play data: each run's stats (score, height, hazards
hit, and how it ended) go to the developer's Firebase project under the same
anonymous player ID the leaderboard uses. No name, email, or account is sent.
A release build uploads; the Unity Editor and a development build upload only
when `Force Cloud Upload` is ticked on `AnalyticsManager`. Details are in
[Analytics](docs/analytics-doc.md#cloud-upload).

### Optional Online Leaderboard

The lose screen supports Firebase's Spark free plan for persistent top scores.
The config asset and its prefab wiring already exist; follow
[Firebase Leaderboard](docs/leaderboard-doc.md) to enable Anonymous Auth, publish
the rules and enter the public client settings. Until configured it shows
**LEADERBOARD UNAVAILABLE**. A release build goes online; the Unity Editor and a
development build go online only when `Force Online Leaderboard` is ticked on
`AnalyticsManager`. No paid services are required by this integration.

On the online board of the lose screen, click or tap the name field and enter 1–16 English letters,
numbers, spaces, hyphens or underscores (start with a letter or number), then
press SAVE or Enter. The nickname is remembered on this device; changing it keeps
the same player and highest score. Names may repeat without sharing scores.
While typing, run/menu shortcuts and hack keys are suppressed. Different browsers,
devices or cleared site data can create a new anonymous player; account login is
not part of the web playtest yet.

## Reporting Bugs

[GitHub Issues](https://github.com/kami-lel/monkobra/issues) is the central place for tracking bugs, from players and the team alike. Say what happened, what you expected, the steps to reproduce it, the game version, and your device and browser.

## Contributing

Agent rules are in [AGENTS.md](AGENTS.md), the system map in [CONTEXT.md](CONTEXT.md), the control scheme in [Input](docs/input-doc.md), how the game is built in the [Technical Design Document](docs/monkobra-tdd.md), the teammate git flow in [Work with Git](docs/work-with-git.md), and version history in [CHANGELOG.md](CHANGELOG.md).

## Acknowledgments

Team: Yuqing Lu, Yangyi Lu (Erik), Houdong Pan, Wenhai Dong, Belle Dai.
