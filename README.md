# Monkobra

**Climb. Grab. Don't look down.**

Monkobra is a 3D vertical climbing game: you are a monkey racing up an endless tree with a cobra close behind. *Raiden* meets *Gold Miner*, in 3D.

▶️ **[Play Monkobra on itch.io](https://kami-lel.itch.io/monkobra)**

![Monkobra title screen](devlog-assets/wk14-ui-style-title.png)

## The Story

The rains never came, the trees went bare, and your family is hungry. Far away stands a giant tree, heavy with fruit. Something in its shadows is watching you.

## Features

**Every banana is a gamble.** The cobra never stops climbing, and your stamina drains as you do. Fruit won't jump into your hands: **hold to reach, release to grab**. A clean grab keeps you going, and a bad one wastes time while the cobra closes in.

| Fruit | What it does |
| --- | --- |
| 🍌 Banana | refills stamina |
| 🍍 Pineapple | refills stamina, launches you up the trunk |
| 🥥 Coconut | saved, then thrown to freeze the cobra |

**The higher you go, the worse it gets.**

- 🕸️ Hazards: branches, rough bark, spider webs, falling cobras
- 👑 Bosses: the **Cobra King** at 525 m, the **Spider King** at 1,025 m
- 🔥 **Hardcore Mode**: endless boss rush, a king every 100 m, pick 1 of 2 boons after each win; unlocks once you beat the Cobra King or reach the Spider King
- 🏆 **22 achievements** and an online leaderboard
- 🎮 Play by keyboard, gamepad, or touch

![Spider King boss fight](devlog-assets/wk14-spider-king-fight.png)

## Controls

| Action | Keyboard | Gamepad | Touch |
| --- | --- | --- | --- |
| Climb and circle the tree | WASD or arrows | left stick, D-pad | joystick, bottom left |
| Grab fruit | hold Space, release | north button | hold elsewhere, release |
| Throw a coconut | double-tap Space | double-tap north button | double-tap |
| Break free of a web | tap Space rapidly | south button | tap rapidly |
| Pause | Esc or P | ➖ | pause button |
| Restart (paused or lost) | R | ➖ | restart button |

E and Enter work wherever Space does. Menu and boss screen controls are listed in [Input](docs/input-doc.md).

## Play From Source

1. Install [Git](https://git-scm.com): Unity fetches the [playledger](https://github.com/kami-lel/u3d-playledger-md) package with it
2. Open this folder through Unity Hub with Editor `6000.3.22f1` (Unity 6, URP)
3. Open `TitleScene` and press Play (or `GameplayScene` to start a run directly)

WebGL (GitHub Pages, itch.io) and Windows builds are described in [Build](docs/build-doc.md). To start over, use `Monkobra > Reset Progress & Achievements`. Developer cheat keys are listed under [Hack Shortcuts](docs/monkobra-tdd.md#hack-shortcuts): press F12 first in the Editor or a development build, and hold fn with F keys on a Mac laptop.

## Play Data and Leaderboard

Release builds upload anonymous run stats (score, height, hazards hit, how the run ended) under an anonymous player ID. No name, email, or account is sent. Leaderboard nicknames are optional.

The Unity Editor and development builds stay offline unless forced. Details are in [Analytics](docs/analytics-doc.md#cloud-upload), and the Firebase setup is in [Leaderboard](docs/leaderboard-doc.md).

## Team

Made by **Peel Five** as a course project for USC CSCI-526, Fall 2026.

- [Yuqing Lu](https://www.linkedin.com/in/yuqing-brittany/)
- [Erik Lu](https://www.linkedin.com/in/erik-lu-37b67227a/)
- [Houdong Pan](https://www.linkedin.com/in/houdong-pan-465b32402/)
- [Wenhai Dong](https://github.com/WenhaiDong6)
- [Belle Dai](https://github.com/beelleed)

## Reporting Bugs

[GitHub Issues](https://github.com/kami-lel/monkobra/issues) tracks all bugs, from players and the team alike. Say what happened, what you expected, the steps to reproduce it, the game version, and your device and browser.

## Contributing

Start with [AGENTS.md](AGENTS.md) for the rules, [CONTEXT.md](CONTEXT.md) for the system map, and [Work with Git](docs/work-with-git.md) for the team git flow. History is in [CHANGELOG.md](CHANGELOG.md) and the weekly [DEVLOG](DEVLOG.md).

| Topic | Documents |
| --- | --- |
| Design | [Game Design Document](docs/monkobra-gdd.md), [Mechanic Research](docs/mechanic-research-doc.md), [Design Matrices](docs/design-matrices-doc.md), [Tutorialization](docs/tutorialization-doc.md), [Level Design](docs/level-design-doc.md), [Gameplay Loop](docs/gameplay-loop-doc.md), [Balance Design](docs/balance-doc.md) |
| Systems | [Technical Design Document](docs/monkobra-tdd.md), [Mobs](docs/mob-doc.md), [Grab System](docs/grab-doc.md), [Monkey Model](docs/monkey-model-doc.md), [Input](docs/input-doc.md) |
| Interface | [Game UI](docs/game-ui-doc.md), [UI Style](docs/ui-style-doc.md), [PopUps](docs/pop-up-doc.md) |
| Analytics | [Analytics](docs/analytics-doc.md), [Metrics](docs/analytics-metrics-doc.md), [Cloud Setup](docs/analytics-cloud-setup-doc.md), [Pull Script](docs/analytics-pull-doc.md), [Playtest Review](docs/playtest-review-doc.md) |
| Release | [Build](docs/build-doc.md), [Leaderboard](docs/leaderboard-doc.md), [itch.io page description](docs/itch-description.html) |

## Credits

Third-party art, models, and fonts, with their licenses, are listed in [CREDITS.md](CREDITS.md).
