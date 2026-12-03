# Monkobra Analytics

How the game records playtests: one session file per game launch where a local file is kept, one cloud document per run, and a markdown report rendered from the session files. The cloud side is in [Cloud Upload](#cloud-upload). The wider system map is in the [Technical Design Document](monkobra-tdd.md#analytics), the run states it observes are in the [Gameplay Loop](gameplay-loop-doc.md), and the hazards it counts are in [Mobs](mob-doc.md). Why each metric is recorded, its hypothesis, and the recorded findings are in [Analytics Metrics](analytics-metrics-doc.md).

## Overview

`AnalyticsManager` is a singleton component of the `GameController` prefab, placed in every scene; the first instance is kept across all scene loads, and a later copy is destroyed by its `GameController` before it wakes. It listens to the game, writes a session JSON file through the [playledger package](#playledger-package) wherever a local file is kept (see [Output Files](#output-files)), and uploads each run to Firebase where the [cloud gate](#gate) allows it. The playledger Python tool [renders](#rendering-a-report) the session file into markdown, so a playtest can be read with any viewer that renders Mermaid.

- Session: one game launch, one file; menus, scene loads and runs keep the same session
- Run: one attempt from the start of play to a game over; every run adds one entry to the session file and one cloud document
- Session File: the `.json` holding the data and the report declaration, rewritten whole on every save where it is kept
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
  SF[AnalyticsSessionFile] -->|save, not on WebGL| Pkg
  Pkg --> File[Session JSON file]
  File --> Tool[playledger Python]
  Tool --> MD[Markdown report]
  AM -->|release build, or force box ticked| Up[AnalyticsUploader]
  Up --> Rest[FirebaseRestClient]
  Rest --> DB[(Firestore analyticsRuns)]
  DB --> Pull[pull_firebase_analytics.py]
  Pull --> Json[folder json vX]
  Json --> Md[folder md vX]
```

## Session Lifecycle

A session opens when the manager wakes, and a run follows the game state.

1. `GameState.StartingZone` opens a new run, takes its first sample, and saves; a run that starts straight at `GameState.Playing`, ie a dev scene, opens there instead
2. leaving the starting zone for `GameState.Playing` stamps the zone exit into the same run, it never opens a second one
3. every event of the [event list](#events) is stamped into the open run, each followed by a save
4. a timer samples height and stamina while the run is live, the starting zone included, and autosaves
5. `GameState.Lost` closes the run as `Lost`: the end, the score, and the death cause are filled in, then the file is saved
6. a run cut short, ie Play mode stopped, a scene reload mid run, or an application pause, is closed as `Interrupted`
7. the run is uploaded at its start, its end, an application pause, and every upload interval while it is live, see [Cloud Upload](#cloud-upload)

| Run Status | Meaning | In Session Summary |
| --- | --- | --- |
| `InProgress` | run still being played | ❌ |
| `Lost` | ended by a game over | ✔️ |
| `Interrupted` | cut short without a game over | ❌ |

## Output Files

A local session file is kept where the table says; the cloud copy is the record on every platform.

| Platform | Local `.json` | Cloud Upload |
| --- | --- | --- |
| Editor | yes | only when `Force Cloud Upload` is ticked |
| Windows, development | yes | only when `Force Cloud Upload` is ticked |
| Windows, release | yes | always |
| WebGL, development | **no** | only when `Force Cloud Upload` is ticked |
| WebGL, release | **no** | always |

Local files land in `Application.persistentDataPath/Analytics/`.

- Session File: `u3d-playledger-md-session-<yyyy-MM-dd_HH_mm_ss>.json`, named by the session start time
- Report: the same name as its session file, ending `.md`, rendered by the playledger tool (see [Rendering a Report](#rendering-a-report))

### Rendering a Report

The game writes no markdown. With the tool installed from the root of a clone of [u3d-playledger-md](https://github.com/kami-lel/u3d-playledger-md) (`python -m pip install ./md-report-generator`), render one file or a whole folder:

```bash
playledger <file.json | folder> -o <folder>
```

Without `-o` each report lands beside its session file. Reports saved before this pipeline stay as they are.

### Playledger Package

`com.kami-lel.playledger` is referenced in `Packages/manifest.json` by the local path `file:../../u3d-playledger-md/u3d-recorder`, so the project resolves it only with a clone of `u3d-playledger-md` beside this repository. The session format is defined there, in `schema/session-format.md`.

The report opens with an h1 title and the app version, then a `Session Summary` (only once a run was lost), then one `## Run N` entry per run.

## Cloud Upload

### Gate

Cloud upload and the [online leaderboard](leaderboard-doc.md) share 1 rule: a release build gets both, a development build and the Editor only when forced. A release build is any build that is not the Editor and not a Development Build.

- `Force Cloud Upload` box on `AnalyticsManager`: lets the Editor and a development build upload runs
- `Force Online Leaderboard` box on the same component: lets them use the online board
- both boxes are unticked in the committed prefab; a build with a box ticked warns before it builds

Each run is uploaded as one document of the `analyticsRuns` collection, at path `analyticsRuns/{uid}_{sessionStart}_{run}`, holding the whole playledger JSON of that run. One document per run keeps each well under Firestore's 1 MiB limit.

- Fields: `uid`, `sessionStart`, `run`, `appVersion`, `source` (`editor`, `development`, or `release`), `platform`, `json`, and `updatedAt` (server time); the full list is in [Cloud Setup](analytics-cloud-setup-doc.md#data-written)
- Identity: the anonymous Firebase Auth UID the leaderboard uses, so a run matches that player's leaderboard nickname
- Project key: `FirebaseConfig` holds the project; the committed asset is blank, and the Editor and every build fill it from the local `tools/firebase/firebase-config.local.json`; a build without that file still succeeds, warning that it uploads nothing
- Every build gets the key; a Windows release build also shows the online leaderboard, see [Gate](#gate)
- When: run start, run end, application pause, and every `uploadIntervalS` while a run is live; never on each event, to save quota
- Quota: the free tier allows 20,000 writes a day, shared with the leaderboard
- Failure: the run stays queued in memory, newest copy only, and is retried at the next upload; gameplay never waits
- Oversize: a `json` over 500,000 characters is skipped with a warning
- Limit: closing the tab or game mid run can lose the last 30 s in the cloud; desktop keeps the local file, WebGL does not

### Reading Cloud Runs

Run `python tools/firebase/pull_firebase_analytics.py <folder>` with the reader account, see [Pull Script](analytics-pull-doc.md). The run documents of each session are merged, then each lands as `<folder>/json/v<appVersion>/<stem>.json`, rendered to `<folder>/md/v<appVersion>/<stem>.md`. The console setup and reader account are in [Cloud Setup](analytics-cloud-setup-doc.md).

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
- Upload Interval (`uploadIntervalS`): seconds between timed cloud uploads of a live run, default 30

## Scripts

All under `Assets/_Monkobra/Scripts/Analytics/`.

Collection, data, and report each have one file to open:

- Collection: `AnalyticsManager` observes the game, stamps events, samples, opens and closes runs, and asks for a save
- Data: `SessionData`, `RunData` are the plain data between the two
- Report: `MonkobraReport` declares the headings, facts, charts and tables, and converts the data, composing the texts only the game knows; it reads only the data it is given, so a chart never depends on the live scene

Around them:

- `AnalyticsSessionFile`: session file path and saving through the package, where a local file is kept
- `AnalyticsUploader`: writes each run as one cloud document, queues and retries on failure
- `AnalyticsMetric`, `AnalyticsMetrics`: the event kinds and their report headings
- `DeathCause`, `DeathCauseResolver`: infers and names the death cause
- `AnalyticsConfig`: tuning asset
- `Editor/AnalyticsMenu` (under `Scripts/Analytics/Editor/`): `Monkobra > Analytics > Open Session Folder`, and the `Force Cloud Upload` and `Force Online Leaderboard` boxes sit on `AnalyticsManager`

The Firebase classes live under `Assets/_Monkobra/Scripts/Firebase/`: `FirebaseConfig` holds the project, and `FirebaseRestClient` the sign-in and HTTP that the leaderboard and the uploader share.
