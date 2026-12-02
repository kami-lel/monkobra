# Monkobra Analytics

How the game records playtests: one session file per game launch, with a record of every run, rendered into a markdown report. The wider system map is in the [Technical Design Document](monkobra-tdd.md#analytics), the run states it observes are in the [Gameplay Loop](gameplay-loop-doc.md), and the hazards it counts are in [Mobs](mob-doc.md). Why each metric is recorded, its hypothesis, and the recorded findings are in [Analytics Metrics](analytics-metrics-doc.md).

## Overview

`AnalyticsManager` is a singleton component of the `GameController` prefab, placed in every scene; the first instance is kept across all scene loads, and a later copy is destroyed by its `GameController` before it wakes. It listens to the game and writes a session JSON file through the [playledger package](#playledger-package); the playledger Python tool [renders](#rendering-a-report) that file into markdown, so a playtest can be read with any viewer that renders Mermaid.

- Session: one game launch, one file; menus, scene loads and restarts keep the same session
- Run: one attempt from the start of play to a game over; every run adds one entry to the session file
- Session File: the `.json` holding the data and the report declaration, rewritten whole on every save
- Report: the markdown file rendered from a session file

```mermaid
graph LR
  Game[RunController] -->|StateChanged| AM[AnalyticsManager]
  Score[ScoreManager] -->|BananaCollected| AM
  Coconut[CoconutManager] -->|Collected, Used| AM
  Hit[HitBranchDetection] -->|BranchHit| AM
  Web[SpiderWebTrap] -->|Encountered| AM
  More[Leap, Pause, Cobra Fight, Spider Fight, ~] -->|events| AM
  AM --> Data[SessionData and RunData]
  Data --> Report[MonkobraReport]
  Report --> Pkg[playledger C# package]
  SF[AnalyticsSessionFile] -->|save, download| Pkg
  Pkg --> File[Session JSON file]
  File --> Tool[playledger Python]
  Tool --> MD[Markdown report]
```

## Session Lifecycle

A session opens when the manager wakes, and a run follows the game state.

1. `GameState.StartingZone` opens a new run, takes its first sample, and saves; a run that starts straight at `GameState.Playing`, ie a dev scene, opens there instead
2. leaving the starting zone for `GameState.Playing` stamps the zone exit into the same run, it never opens a second one
3. every event of the [event list](#events) is stamped into the open run, each followed by a save
4. a timer samples height and stamina while the run is live, the starting zone included, and autosaves
5. `GameState.Lost` closes the run as `Lost`: the end, the score, and the death cause are filled in, then the file is saved
6. a run cut short, ie Play mode stopped, a scene reload mid run, an application pause, or the restart key, is closed as `Interrupted`

| Run Status | Meaning | In Session Summary |
| --- | --- | --- |
| `InProgress` | run still being played | ❌ |
| `Lost` | ended by a game over | ✔️ |
| `Interrupted` | cut short without a game over | ❌ |

## Output Files

Files land in `Application.persistentDataPath/Analytics/`.

- Session File: `u3d-playledger-md-session-<yyyy-MM-dd_HH_mm_ss>.json`, named by the session start time
- Mock File: the same name ending `-mock.json`, a fully faked session saved beside the real ones, the live session untouched, see [Mock Session](#mock-session)
- Download: in a WebGL player the session file is handed to the browser as a download instead; elsewhere it is saved
- Report: the same name as its session file, ending `.md`

### Rendering a Report

The game writes no markdown. With the tool installed from the root of a clone of [u3d-playledger-md](https://github.com/kami-lel/u3d-playledger-md) (`python -m pip install ./md-report-generator`), render one file or a whole folder:

```bash
playledger <file.json | folder> -o <folder>
```

Without `-o` each report lands beside its session file. Reports saved before this pipeline stay as they are.

### Playledger Package

`com.kami-lel.playledger` is referenced in `Packages/manifest.json` by the local path `file:../../u3d-playledger-md/u3d-recorder`, so the project resolves it only with a clone of `u3d-playledger-md` beside this repository. The session format is defined there, in `schema/session-format.md`.

The report opens with an h1 title and the app version, then a `Session Summary` (only once a run was lost), then one `## Run N` entry per run.

## Metrics

Every figure the report carries, grouped by where it appears. Heights are in world units above the run start.

### Session Summary

Drawn from the `Lost` runs only; when lost runs of both run modes occur, one block per mode.

- Death Causes: pie of what ended each lost run, see [Death Causes](#death-causes)
- Final Score vs Run: bar chart of the total score of each lost run
- Highest Height vs Run: bar chart of the highest point each lost run reached
- Death Height vs Run: bar chart of the height at which each lost run ended
- Duration vs Run: bar chart of how long each lost run lasted, in seconds

### Run Header

- Mode: `Full` or `Hardcore`, the run mode of the scene that played the run
- Status: shown only when the run is not `Lost`
- Highest Height: highest point reached, which can exceed where the run ended
- Death Height: height at the moment of the loss, shown for a lost run
- Death Cause: what ended the run, shown for a lost run

### Run Timing

- Run Duration: seconds from start to end
- Time Start, Time Stop: wall clock times of the run's start and end
- Starting Zone Exit: time since the run start and height at which the monkey left the starting zone, shown only if it did
- Height vs Time: line of the sampled height over the run

### Score

- Final Score: total score of the run
- Score from Height: points earned by climbing
- Score from Banana, Score from Coconut: points earned by each fruit, kept apart in `RunData.RewardScoreByKind` (one slot per `RewardKind`), shown as `unit * count = total` when every grab paid the same; both lines always show
- Score from Pineapple, Cobra Freeze, Height Marker, Web Escape, Cobra King Defeat, Spider King Defeat: the other good deeds, each line shown only once it scored; the pineapple, marker, escape and Spider King lines carry the count form (the Spider King's from Spider Win), the freeze line the plain total because its metric also counts the boss armor, and the Cobra King line the plain total because no metric counts its wins
- Score Split: pie of height score against the score of every reward kind that scored

### Events

Each event list is a table of its time since the run start; banana, coconut, and branch rows also carry the height `y`.

- Banana Count: bananas collected, with the stamina curve (Stamina vs Time) under it
- Coconut Count: coconuts collected, from `CoconutManager.Collected`
- Coconut Used: coconuts thrown, from `CoconutManager.Used`, stamped at the throw, not at the landing; a double-tap refused while the cobra is already frozen is not counted
- Web Encounter: times the monkey touched a spider web
- Web Escape: times the monkey broke free of a web, stamped when it scores (`ScoreManager.RewardAdded`)
- Branch Hit: times the monkey's branch sensor met a branch; the falling cobra counts here too
- Pineapple Leap: pineapple leaps, stamped at the start of the leap
- Rough Bark Contact: times the monkey met a rough bark patch it was not already touching
- Cobra Freeze: times the great cobra froze, from a coconut or the gold armor
- Height Marker: new height markers the monkey reached, stamped when it scores (`ScoreManager.RewardAdded`); a drop and a second touch of a lower marker is not counted
- Pause: times the run was paused, a resume is not counted
- Cobra Fight Start: times the monkey entered the Cobra King's arena
- Armor Save: times the gold armor took a great cobra catch, in either fight or on the climb after (the Spider King fight spends the same armor)
- Cobra Revive: times a revive restarted the Cobra King fight
- Spider Fight Start: times the monkey entered the Spider King's arena (`SpiderKingFightController.FightStarted`)
- Spider Revive: times a revive restarted the Spider King fight (`SpiderKingFightController.Revived`)
- Spider Win: times the Spider King was beaten, stamped when the reward is taken (`SpiderKingFightController.FightEnded`)

A metric that never happened still shows its heading with a count of 0.

#### Adding a Metric

Every event above is one `AnalyticsMetric`, so a new one never touches the report declaration:

1. add an entry to the `AnalyticsMetric` enum, which fixes its place in the report
2. add its row (heading and whether the table carries height `y`) to the table in `AnalyticsMetrics`
3. subscribe to its source in `AnalyticsManager` (`Observe`) and call `RecordEvent` from the handler; a source with no event gets a small one first

The stamp, the save, the report section, and the run reset follow from that.

### Death Causes

The player always dies to the great cobra, so the cause names what hit the monkey just before. `DeathCauseResolver` picks the latest branch hit or web encounter within `DeathCauseWindowS` before the loss.

| Cause | When |
| --- | --- |
| `Branch` | a branch hit inside the window, and later than any web |
| `Web` | a web encounter inside the window, and later than any branch |
| `GreatCobra` | neither inside the window |

## Tuning

Values are in `Settings/Analytics/AnalyticsConfig.asset`, never hard-coded.

- Sample Interval: seconds between height and stamina samples while a run plays, default 2, minimum 0.1
- Autosave Interval: seconds between timed saves while a run plays, default 10, 0 turns it off
- Death Cause Window: seconds before a loss in which a branch hit or web encounter counts as its cause, default 2

## Dev Keys

The keys work in every build, their hints show only in a development build or the Editor, and they live in `HackShortcutConfig` (see [Hack Shortcuts](monkobra-tdd.md#hack-shortcuts)).

| Action | Default Key | Effect |
| --- | --- | --- |
| `RestartSession` | F7 | closes the session and opens a new file, run numbering restarts |
| `DownloadReport` | F6 | downloads the session file in the browser, saves it elsewhere |
| `MockSession` | F8 | saves a mock session file |

The lose screen also carries a Download Analytics button at the top right (`LoseScreenDownloadWidget`) that does what `DownloadReport` does. It is for development builds and the Editor only: outside one the button turns itself off.

## Mock Session

`MockAnalyticsGenerator` plays a tester through a whole session instead of drawing random numbers, so the charts show the curves a real playtest would.

- Per Run: a small simulation of the real game, ie the monkey climbs on the climb speed curve, stamina drains and refills, hazards and fruit are rolled per trunk segment from the difficulty ramp and each chance curve, and the great cobra chases on its base and distance speed curves with its surge and exit boost
- Ending: a run ends where a real one would, when the cobra catches a monkey that lost too much time to branches, webs, and grabs; a run past the boss zone trigger plays out a timed Cobra King fight, with armor saves, revives, and an occasional win, and a run that won it plays out a timed Spider King fight at its trigger the same way (a little harder, with its own start, revive and win rows)
- Skill: each run has a skill value from 0 to 1 that sets how often the monkey walks into hazards, grabs fruit, and uses coconuts; it climbs over the session along a learning curve, with the odd distracted run
- Modes: Hardcore runs appear only once the tester has beaten the king, in this session or an earlier one
- Metrics: every event metric of the report is generated, and scores follow the real scoring rule
- Mirror: the generator holds a copy of the balance numbers it needs, flagged at the top of its constants, so a retune of `PlayerBalanceConfig`, `WorldBalanceConfig`, `CobraBalanceConfig`, `MonkeyClimbConfig`, or `PineappleLeapConfig` needs the copy updated by hand
- Assumptions: the trunk segment height, the starting zone exit height, and the cobra's opening gap are not in any asset, so the generator guesses them

## Scripts

All under `Assets/_Monkobra/Scripts/Analytics/`.

Collection, data, and report each have one file to open:

- Collection: `AnalyticsManager` observes the game, stamps events, samples, opens and closes runs, and asks for a save
- Data: `SessionData`, `RunData` are the plain data between the two
- Report: `MonkobraReport` declares the headings, facts, charts and tables, and converts the data, composing the texts only the game knows; it reads only the data it is given, so a chart never depends on the live scene

Around them:

- `AnalyticsSessionFile`: session file path, saving and browser download through the package
- `AnalyticsHackKeys`: polls the dev keys
- `AnalyticsMetric`, `AnalyticsMetrics`: the event kinds and their report headings
- `LoseScreenDownloadWidget` (under `Scripts/LoseScreen/`): the dev-only download button
- `DeathCause`, `DeathCauseResolver`: infers and names the death cause
- `AnalyticsConfig`: tuning asset
- `MockAnalyticsGenerator`: builds the mock session
