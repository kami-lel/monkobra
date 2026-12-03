# Monkobra Technical Design Document

How Monkobra is built: the engine and packages, the run lifecycle, the systems that do not belong to one subsystem document, the conventions every script follows, and where to find the rest. Design intent is in the [Game Design Document](monkobra-gdd.md), controls and setup in the [README](../README.md), and the agent-facing system map in [CONTEXT.md](../CONTEXT.md).

## Document Map

| Document | Owns |
| --- | --- |
| [Game Design Document](monkobra-gdd.md) | what the player does and why: pillars, loop, mechanics, difficulty; its [Design Documents](monkobra-gdd.md#design-documents) table lists the research, matrices, tutorialization, level design, game UI, analytics metrics and playtest review |
| This document | engine, architecture, run lifecycle, game balance, monkey, tree, stamina, score, UI, input, conventions |
| [Mobs](mob-doc.md) | cobra, falling cobra, branches, spider webs, and what each does when the monkey touches it |
| [Grab System](grab-doc.md) | detection zones, arm reach, release check, camera swap, outline feedback |
| [Build](build-doc.md) | the WebGL export, the three builds (WebGL for GitHub Pages, WebGL for itch.io, Windows) and their settings |
| [UI Style](ui-style-doc.md) | the logo-style look of every screen: palette, Baloo 2 type scale, buttons, key icons, and the menus that apply them |
| [AGENTS.md](../AGENTS.md) | rules for agents |
| [CONTEXT.md](../CONTEXT.md) | descriptive system map and known gaps |
| [PopUps](pop-up-doc.md) | the center messages: one plate-and-text look, priority and queue, gating, how to add one |
| [Balance Design](balance-doc.md) | why difficulty follows height, the per-segment roll model, the single balance asset |
| [CHANGELOG.md](../CHANGELOG.md) | version history |

A system gets its own document when it spans several scripts and carries rules a reader cannot see from one file. Everything else stays here.

## Stack

| Aspect | Value |
| --- | --- |
| Engine | Unity 6 (`6000.3.22f1`) |
| Render Pipeline | URP 17.3.0, with a PC and a Mobile asset under `Settings/_Shared/` |
| Input | Input System 1.20.0 |
| Camera | Cinemachine 3.1.7 (event shots, impulse shake, noise) |
| UI | uGUI 2.0.0 with TextMesh Pro |
| Target | WebGL on GitHub Pages, built from the Editor |
| Tests | Firebase emulator REST/rules test and C# integration check; see [Leaderboard](leaderboard-doc.md#local-testing-without-a-firebase-account); `com.unity.test-framework` is installed |

## Scenes

| Scene | Purpose |
| --- | --- |
| `TitleScene` | the startup scene of every build: Space, a click or a tap opens the intro comic the first time a launch, else the level selection; its picture is the last frame of the WebGL loading page, see [Build](build-doc.md#loading-page) |
| `IntroComicScene` | the story in five motion-comic panels (the drought, the hungry family, the rainforest, the hero setting off, the cobra waiting under the fruit tree); a press lets a panel finish, then turns the page; Esc or Skip leaves at once; built by `Monkobra > Build > Intro Comic` from `tools/comic/panels/` |
| `LevelSelectScene` | Normal Play, Hardcore Mode (locked until the Cobra King has been beaten once or the Spider King's fight reached), Back |
| `GameplayScene` | both run modes (see Run mode below); its root is 8 prefab instances (`Cameras`, `DirectionalLight`, `GlobalVolume`, `EventSystem`, `CobraKingFight`, `SpiderKingFight`, `RunController`, `GameController`) plus 4 plain objects, `UI` (the `Canvas`), `Envs`, `Entities` (parent of `_Monkey` and `GreatCobra`, the monkey's orbit center), and a Cinemachine `Target Group`; `DynamicTreeSegmentPool` also holds the spider web and falling cobra spawners |

```mermaid
graph LR
  Title[TitleScene] -->|Space, click, tap, first time| Comic[IntroComicScene]
  Title -->|Space, click, tap, later| Select[LevelSelectScene]
  Comic -->|last page, Esc, Skip| Select
  Select -->|Normal Play| Play[GameplayScene, Full]
  Select -->|Hardcore Mode, unlocked| Play2[GameplayScene, Hardcore]
  Select -->|Back, Esc| Title
  Play -->|R restarts| Play
  Play2 -->|R restarts| Play2
  Play -->|Exit| Select
  Play2 -->|Exit| Select
```

Every scene change goes through `SceneNames.Load`, which resets the time scale and audio pause and raises `Loading` first, so analytics closes the open run. The menu scenes use their own event system (`EventSystem_Menu`) bound to the UI map of `InputSystem_Actions`, where Space, Enter and a left click confirm, W, S and the arrows move, and `StartPress` (Space, left click, a touch, gamepad start) serves the title; the gameplay `EventSystem` keeps the package default, so Space never presses a focused gameplay button.

Run mode: `GameController.Mode` (`RunMode.Full` or `Hardcore`, set by `SceneNames.Load(SceneNames.GAMEPLAY, mode)` and kept across a restart) tells the gameplay scene how to behave. In `Hardcore` the run is a boss rush (`HardcoreBossRush`, see [Mobs](mob-doc.md#hardcore-boss-rush)): the Cobra King and the Spider King take turns every `hardcoreBossIntervalU` (100 u), each repeat a harder Loop, starting without armor as Normal Play does; the monkey and the great cobra climb at normal speed (`hardcoreSpeedScale`, 1); `RampedDifficultyManager` holds Normal Play's plateau (`PlateauValue`) from the starting zone exit on, w/o the fixed boss zones, each coming arena kept bare by its own extra zone; `HeightMarkerSystem` marks each next boss.

Unlock store: `ProgressStore` keeps `PlayerPrefs` flags: the Hardcore unlock, set once by `CobraKingEnding` on the Cobra King's defeat or by `SpiderKingFightController` when its fight begins in Normal Play, which also marks the main line done; the Hardcore guide seen and Hardcore played; the level selection greys Hardcore out until the unlock is set. The hack key F4 (`HackAction.ToggleHardcoreLock`, read by `LevelSelectScreen`) unlocks it, or locks it again, for testing.

Personal copies of `GameplayScene` are allowed for experiments, see [AGENTS.md](../AGENTS.md#git-workflow).

The folder layout and a script-by-script index are in [CONTEXT.md](../CONTEXT.md#repository-layout).

## Architecture

```mermaid
graph LR
  Input[Input System] --> Monkey[Monkey: movement, arms]
  Monkey --> Grab[Grab System]
  Grab --> Stamina[StaminaBarController]
  Grab --> Score[ScoreManager]
  Score -->|coconut| Coconut[CoconutManager]
  Coconut -->|freeze| Mobs
  Mobs[Mobs] -->|touch| Monkey
  Mobs -->|cobra contact| Game[RunController]
  Stamina -->|empty| Monkey
  Mobs -->|falling cobra, web| Monkey
  Game -->|state| Analytics[AnalyticsManager]
  Game --> Screens[ScreensManager]
  Game -->|EndRun| Score
  Config[ScriptableObject configs] --> Monkey
  Config --> Stamina
  Config --> Score
```

Subsystems talk through scene singletons, C# events, and trigger callbacks, not through direct scene references. Details are in [Conventions](#conventions).

## Run Lifecycle

`RunController` is the scene singleton that owns the `GameState` machine, exposed as `State` with a `StateChanged` event, and only `GameplayScene` has it. A run ends in a loss, or in a win by defeating the Cobra King. What any scene may need, so far the run `Mode`, sits on the across-scene `GameController` instead (prefab `Prefabs/GameController/`, in every scene, kept across scene loads); it also carries the launch managers `AnalyticsManager`, `ControlStyleManager`, `MusicManager` and `TutorialSkipManager` as components, runs first (execution order -1000, the managers' -990), and is the one class that destroys a duplicate or calls `DontDestroyOnLoad`.

```mermaid
stateDiagram-v2
  [*] --> Tutorial: scene load
  Tutorial --> StartingZone: Space or tap
  StartingZone --> Playing: EndStartingZone
  Playing --> Lost: LoseGame
  Lost --> [*]: interact, reload scene
  Playing --> Won: WinGame, Cobra King defeated
  Won --> [*]: interact, reload scene
```

| State | Time Scale | Screen |
| --- | --- | --- |
| Tutorial | 0 | tutorial panel, only Space (a tap anywhere in touch mode) starts the run |
| StartingZone | 1 | none, run is live, `LoseGame` works, until `EndStartingZone()`, called by `StartingZoneExitRelay` when the monkey enters its trigger |
| Playing | 1 | none, never paused |
| Lost | 0 | lose panel with Restart and Exit (`RunScreenMenu`); `RestartAfterLose` (R) reloads the scene after `restartInputDelayS`, and so does a confirm press with nothing highlighted |
| Won | 0 | a won run, time frozen, the same restart key reloads the scene |

`LoseGame()` runs once, from StartingZone or Playing: the cobra touches the monkey ([Mobs](mob-doc.md#contact)). It carries no cause: analytics infers one itself (`DeathCauseResolver`): a branch hit or web encounter w/i `AnalyticsConfig.DeathCauseWindowS` before the loss names the cause, otherwise it is the great cobra. `LoseGame` calls `ScoreManager.EndRun` so the score settles, then enters Lost. `ScreensManager` owns the panels: they start deactivated, and it shows the current state's panel in `Start` and on every `StateChanged`.

`WinGame()` currently has no caller: a Cobra King win now continues the run with an armor reward ([Mobs](mob-doc.md#win-reward)). When called it runs once, from StartingZone or Playing: like `LoseGame` it settles the score, then enters Won, which freezes time, and the lose screen's restart key reloads the scene. The boss fight's own win stops time on a win popup instead, without entering Won. Analytics closes the run as `RunStatus.Won`, left out of the death summaries.

Pause is a flag, not a state: `RunController.SetPaused` (Esc, P or the pause button) works only while the run is live, sets `IsPaused`, freezes time and audio, and raises `PauseChanged`, while `State` keeps its value, so resuming is no state change and analytics never sees a new run. R on the pause screen (`RestartDuringPause`) reloads the scene for a fresh run, like the lose screen's restart (`RestartAfterLose`, R). The pause and lose screens are menus: W, S or the arrows and a mouse hover move the highlight (`MenuSelectionKeeper`, `MenuButtonHover`), Space, Enter or a click confirm, the gameplay `EventSystem` reads the same UI map of `InputSystem_Actions` as the menu scenes, and Exit goes through `SceneNames.Load` to the level selection. Any state change ends a pause; the key that starts the run from the tutorial is ignored for the pause that frame. Gameplay already stops on `Time.timeScale <= 0`, so nothing else checks the flag.

A pineapple leap is a flag too: `RunController.SetLeaping` sets `IsLeaping` and raises `LeapChanged` while `State` keeps its value, for the same reason, and because the checks of `State == Playing` below must keep passing. It starts only in a live run and ends the starting zone. Hazards check the flag themselves ([Mobs](mob-doc.md#during-a-pineapple-leap)); the sequence is in the [Grab System](grab-doc.md#pineapple-leap).

Gameplay that must stop outside a run checks both `Time.timeScale <= 0` and the state. Grab, pickup, and scoring (`ArmController.TryGrabFruit`, `ScorePickup`, `ScoreManager.CanScore`) check `RunController.IsRunLive` (StartingZone or Playing); `SpiderWebStruggle` and the other HUD checkers still require `Playing`, so webs do not catch in the starting zone.

## Analytics

`AnalyticsManager` is a singleton component of the `GameController` prefab, one per scene, and the first one is kept across every scene load: one session per launch, menus included, with a local session file where one is kept. A scene load closes an open run as `Interrupted`, and each run is tagged with the scene's run mode. It observes the run (`RunController.StateChanged`, `ScoreManager.BananaCollected`, `HitBranchSensor.BranchHit`, `SpiderWebTrap.Encountered`, ~), opening a run when the starting zone begins so the zone's fruit, webs, and height count, and fills a `SessionData` of `RunData` entries. Every event is an `AnalyticsMetric` stamped through one `RecordEvent` path, so a new metric is an enum entry, a title row, and one subscription, see [Analytics](analytics-doc.md#adding-a-metric). `MonkobraReport` declares what the report shows, every metric from one loop, and converts the data; the `com.kami-lel.playledger` package saves both as one session JSON per launch under `persistentDataPath/Analytics/`, rewritten on every save, in the Editor and on Windows. The playledger Python tool renders that file into markdown ([Analytics](analytics-doc.md#rendering-a-report)): each run entry carries Mermaid graphs, and the report opens with a summary of lost runs. A run cut short by stopping Play mode or a scene reload is marked `Interrupted` and left out of the summary. Sample and autosave intervals, the death cause window, and the upload interval are in `Settings/Analytics/AnalyticsConfig.asset`.

`AnalyticsUploader` writes each run as one document of the Firestore `analyticsRuns` collection through `FirebaseRestClient`, the sign-in and HTTP the leaderboard shares: on every release build; the Editor and a development build only when `Force Cloud Upload` is ticked on `AnalyticsManager`, see [Gate](analytics-doc.md#gate). The payload, moments, and failure rules are in [Cloud Upload](analytics-doc.md#cloud-upload).

A WebGL player cannot reach `persistentDataPath` (it is a virtual IndexedDB filesystem), so it keeps no session file: its runs go only to the cloud. A run still open is uploaded as it stands and keeps recording.

## Hack Shortcuts

Every dev key lives in one asset, `Settings/HackShortcuts/HackShortcutConfig.asset`, an instance of the `HackShortcutConfig` ScriptableObject: a list of entries, each a `HackAction`, a `HackGroup`, a key, and a one-line description. Consumers look a key up with `GetKey(HackAction)` and skip it unless `HackShortcutConfig.IsActive`, which is true in a release build, so the keys work there as always, and in a development build or the Editor only once the hack layer is on. Hints and dev-only UI follow `HackShortcutConfig.AreHintsShown` instead, ie a development build or the Editor.

| Key | Action | Read by |
| --- | --- | --- |
| F1 | toggle `RunController.CobraNoClip`, the great cobra no longer kills | `RunController` |
| F2 | toggle max energy: the stamina bar stays at max (`StaminaBarController.IsMaxStamina`) | `StaminaBarController` |
| F3 | toggle the speed buff: climb up, climb down and orbit run at 5 times normal speed (`MonkeyController.IsSpeedBuff`) | `MonkeyController` |
| F4 | lock or unlock Hardcore, on the level selection (`ProgressStore`) | `LevelSelectScreen` |
| F9 | jump to the Spider King: the monkey lands 6 u below its trigger height, the Cobra King counted as beaten (its armor worn); normal run only, not mid boss fight | `MonkeyController` |
| 1 | spawn a pineapple branch straight above the monkey | `HackPineappleSpawner` |
| 2 | spawn a coconut branch straight above the monkey | `HackPineappleSpawner` |
| 3 | hang a dormant falling cobra above the monkey, it wakes and drops on it | `HackPineappleSpawner` |
| 4 | stick a spider web on the trunk above the monkey | `HackPineappleSpawner` |
| F12 | turn the hack layer on or off: this list on screen and every key above (dev build only, off when the game starts) | `HackShortcutPanel` |

The keys group by use, one `HackGroup` each, in this order: Cheats (F1~F3 toggles, F9 the Spider King jump), Progress (F4), Spawn (digits 1~4), Switch (F12). The asset lists the entries in that order, which is the help order, and `HackShortcutPanel` writes a heading (`CHEATS`, `PROGRESS`, `SPAWN`, `SWITCH`) whenever the group changes along the entries. The `HackGroup` values are fixed in the asset: Cheats=0, Progress=1, Spawn=3, Switch=4; value 2 stays unused. F5 and F11 are never bound, since F5 reloads and F11 fullscreens a WebGL page (`OnValidate` warns on either); F6~F8 and F10 are free, so the spawns take the digits. The old boss jump key 1 is gone (the [Boss Dev Scenes](#boss-dev-scenes) replace it) & its `HackAction` value 3 stays unused, since the asset stores the numbers, as do the retired values 8~10, which are never reused; the Spider King jump is back on F9 w/ its old value 12.

`HackShortcutPanel` on a TMP text writes these lines from the asset in `Awake`, and hides its object unless `AreHintsShown`, ie outside a development build; inside one the text starts hidden, so it never covers the HUD in a playtest, and `ToggleHints` turns the hack layer on or off: one shared static state (`HackShortcutConfig.TryToggleLayer`, off at every play start) that shows the list and lets every other hack key run, so a tester never triggers one by accident. `ToggleHints` reads only when `AreHintsShown`, so it never works in a release build, where the other keys stay live. The state holds across scenes, and only one script per scene flips it: the gameplay scene's panel, or `LevelSelectScreen`, which has no panel. A new hack key is a new `HackAction` plus an entry in the asset.

### Boss Dev Scenes

`DEVBossCobraKingScene` and `DEVBossSpiderKingScene` (in `Scenes/`) test the 2 boss fights, each playing like the player's **first** meeting with that boss. They are generated, never edited by hand: `Monkobra > Build Boss Dev Scenes` (`BossDevSceneBuilder`) copies `GameplayScene.unity` over them, so run it again after the main scene or the balance changes. It never edits the main scene or the main balance asset, and lists the 2 scenes, disabled, in the Editor Build Settings, so a restart by scene name finds them.

- **The fight opens after a short climb, the monkey never teleports.** The builder copies `WorldBalanceConfig` into one DEV asset per scene (`Settings/DevScenes/DEVBossCobraKingWorldBalanceConfig.asset`, `DEVBossSpiderKingWorldBalanceConfig.asset`; always regenerated from the main asset, never edited by hand) and repoints every reference to the main asset in that scene. In the copy the boss under test sits at the lowest location the asset allows, since a bare zone stays above the climb start (`BossArenaLayout`, `WorldBalanceConfig.OnValidate`): half an arena height. Cobra King scene: the Spider King zone starts `otherKingGapU` (50 u) above the Cobra King zone top. Spider King scene: the Cobra King layout is collapsed to a 1 u zone at the start, since that king is skipped, and the Spider King zone sits on its top. The builder then sets `startOffsetU` of `RampedDifficultyManager` to that location less `approachU` (5 u): the climb baseline moves down by it, so the monkey starts `approachU` below the fight trigger (its climbed height reads that number), climbs a few units into it, and the fight opens with its whole start, the Spider King's waiting preview included; the king's nest is `NestHeightU` above the monkey.
- **No starting zone.** The builder adds a `DEVRampBase` object at the monkey's start and assigns it to the `rampBase` of `RampedDifficultyManager`, so no height counts as the starting zone, and `BossDevStart` ends the starting zone on the first live frame.
- **First-time state, no saved data.** `BossDevStart` (one object per scene) sets the run mode to Full and tells `TutorialSkipManager.MarkSeen` for the items a player would have met on the climb, so every tutorial and cut scene off the boss fight is always off, and leaves the boss's own items unseen: `ArmorWords` and `CobraKingLesson` in the Cobra King scene, `SpiderKingLesson` in the Spider King scene. Those follow the **Is Skipping Tutorials And Cutscenes** box on the scene's `GameController`: ticked skips them, not ticked shows them as on a first meeting (the seen set is empty at every launch, so they show each time Play starts). The builder keeps the box across a rebuild; a first build leaves it not ticked. `SpiderWebIntro` counts as seen, so the Spider King scene has no web intro, and it calls `CobraKingFightController.SkipForTest` so the Cobra King counts as beaten, its armor worn.
- **Loop Override.** The `BossDevStart` component on each scene's `BossDevStart` object has `loopOverride` (default 1): Play opens that king's fight at that Loop (`SetLoopOverride` on its fight controller): its health, speed & rows, the monkey's hearts & the defeat points, no lessons from Loop 2 on; 0 is EASY, 1 is Normal; the revive card keeps Normal Play's rule. `BossDevStart` sets it in `Start`, before the fight can begin, so the fight opens on it. The builder reads the value back before it rebuilds a scene & writes it again, so it survives `Build Boss Dev Scenes`.
- **Numbers in one asset.** `BossDevStartConfig` (`Settings/DevScenes/DEVBossStartConfig.asset`) holds `otherKingGapU`, `approachU` and the 2 pre-seen lists; change it, then rebuild (the scenes keep the `startOffsetU` the last build wrote).
- **Headless build.** `Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod BossDevSceneBuilder.BuildInBatch -logFile <log>` does the menu's build without the Editor window (the project must not be open in the Editor).

### Boss Danger Indicators

Every boss attack warning is a see-through, animated, textured surface in the one shader `Monkobra/DangerIndicator` (`Shaders/BossWarning/`), instead of a solid tinted primitive. The art is the Stencil Painted Decal Pack (see [CREDITS.md](../CREDITS.md)): 2 PNGs in `Textures/BossWarning/`, `StripesLargeRed1` (heavy, wide stripes) and `StripesLargeRed2` (thin bars). Each PNG holds 2 bands, the **top band slanted bars** (a *strip*, for an area) and the **bottom band chevrons `>`** (an *arrow*, for a path). The texture's own dark red grain is shown; the shader multiplies its alpha by the material opacity and a pulse, and the tint only nudges the hue.

| Material (`Materials/BossWarning/`) | Texture and band | Used for |
| --- | --- | --- |
| `DangerStripHeavy` | `StripesLargeRed1`, top | Cobra King ZoneFill (bite mark) and SweepBand |
| `DangerStripThin` | `StripesLargeRed2`, top | Cobra King ZoneRim, Spider King SlashSign |
| `DangerArrowHeavy` | `StripesLargeRed1`, bottom | Cobra King StripFill (minion line), Spider King DashLane |
| `DangerArrowThin` | `StripesLargeRed2`, bottom | Cobra King StripRim, Spider King SlashAim |

The rule: a **fill** takes the heavy texture, a **rim, aim line or sign** takes the thin one. The Spider King dash lane is filled across its whole catch width (2 x `DashHitU`), as a row of `PATH_PARTS` flat pieces that share one continuous pattern (`SetStrip`, `_AlongOffset`), not 2 edge lines. The Cobra minion arrows point and run down the trunk.

- **Config.** `CobraKingConfig` and `SpiderKingConfig` each hold the 4 material slots (`stripHeavyMaterial`, `stripThinMaterial`, `arrowHeavyMaterial`, `arrowThinMaterial`), `indicatorAlpha` (global opacity, times each material's own) and `indicatorTintStrength` (0 is the pure texture, 1 the full tint). A warning is made by `CreateIndicator` in `CobraKingFeedback` / `SpiderKingFeedback`, with its plane and direction.
- **Shared helper.** `DangerIndicator` (`Scripts/BossWarning/`) dresses a renderer through a `MaterialPropertyBlock`: `Dress` (material, plane, direction, tint), `SetColor` (the hue only, alpha fixed to material opacity x `indicatorAlpha`, so a dim or a lerp never changes opacity), `SetUrgency` (the attack's progress: faster pulse, more glow) and `SetAlongOffset`.
- **Planes.** `DangerIndicatorPlane.Disc` (a flat cylinder cap, the trunk zones), `Line` (a cube face or a cylinder side, along its Y: strips, lanes, aim, sign) and `Wall` (a cylinder wall round the trunk, the sweep band). Disc and Line fit the band to the object's width, so the bar count stays as a fill grows; Wall tiles in world units.
- **Tuning.** Opacity: a material's `_BaseColor` alpha, then `indicatorAlpha`. Bar count: `_TileSize` on a material (Disc and Line: a size multiple, bigger shows fewer bars; Wall: world units per band height). Motion: `_Scroll` (tiles per second, the sign is the direction), `_PulseRate`, `_PulseRateMax`, `_PulseDepth`, `_Glow`. Hue pull: `indicatorTintStrength`. Which art a warning takes: swap its material slot in the config asset. Only the look is set here; warning durations, hit distances and `AttackDangerLeftS` are untouched.
- **Cost.** 2 textures at 2048 x 2048, about 5.3 MB each with mipmaps; a per-platform 1024 override on a `.meta` halves it if WebGL memory is tight.

### Tutorial Skip Manager

One manager, `TutorialSkipManager`, answers for every tutorial pop up and cut scene whether it skips. It is a component on the across-scene `GameController` (`Prefabs/GameController/GameController.prefab`), so every scene has it, the title included. Each item has a key in `TutorialItem` and uses only these two calls:

- `ShouldSkip(TutorialItem)`: true if the dev checkbox is on, or the item was already shown this session as often as its entry in `TutorialSkipConfig` (`Settings/TutorialSkip/TutorialSkipConfig.asset`) allows: its `showLimit` when above 0, else once if it skips once seen; a release build never honours the checkbox
- `MarkSeen(TutorialItem)`: the item calls it once per show or completion; each call counts one show

The scope is per session, with nothing saved: an item shows on the first run of a launch and skips on every later run and scene load until the game is closed; an item with a `showLimit` shows that many times first. The 5 boss attack signs (`AttackBite`, `AttackTail`, `AttackWebShot`, `AttackDash`, `AttackSlash`) are the items with limit 3: `BossFightHud.AddAttackWarning` asks the manager, counts the show, and draws the one standard sign with the word from `BossFightHudConfig`. The counts live on the persistent `GameController`, so they survive a restart. To make one item show every run again, untick its entry in `TutorialSkipConfig` and set its `showLimit` to 0; no recompile.

The dev checkbox is `isSkippingTutorialsAndCutscenes` on the manager, off by default and honoured only when `Debug.isDebugBuild` (the Editor or a development build): open `Prefabs/GameController/GameController.prefab` and tick it to skip every item at once. The box lives in a committed prefab, so untick it before a commit, or every teammate's Editor skips.

| `TutorialItem` | Item | Marked seen |
| --- | --- | --- |
| `IntroComic` | intro comic after the title | when the comic opens |
| `RunStartTutorial` | run-start tutorial screen (`RunController.UpdateStartKey`) | when the run leaves it |
| `BananaGrab`, `PineappleGrab`, `CoconutGrab` | fruit grab pop ups (`FruitGrabPrompt`) | when that fruit is grabbed |
| `CoconutDoubleTap` | coconut double-tap pop up and use hint (`CoconutMessageWidget`, `CoconutWidget`) | when a coconut is used |
| `WebEscapeHint` | web escape hint (`SpiderWebWidget`) | when the monkey escapes a web |
| `LowStaminaHint` | low stamina hint (`LowStaminaWidget`) | when it is shown |
| `CobraChaseStart` | great cobra chase-start cut scene (`CameraRigManager.RequestCobraAlert`) | when the shot starts |
| `SpiderWebIntro` | Spider King web intro (`SpiderWebIntroEvent`, Normal Play only) | when the event begins |
| `CobraKingLesson`, `SpiderKingLesson` | each boss's lessons | when that boss is beaten, so a lost fight teaches again |
| `CobraKingIntro`, `SpiderKingIntro` | each boss fight's intro cut scene (`BossIntroCutScene`, the `CameraRigManager.ShotKind.BossIntro` shot; the boss name always plays) | when the shot starts |
| `SpiderTipParry`, `SpiderTipMelon`, `SpiderTipDash`, `SpiderTipWebEscape` | the Spider King fight's tutorial popups w/ key icons (`SpiderKingTips`) | when each is shown |
| `ArmorWords` | the Cobra King's armor words (unused: no armor is handed out at the fight's start) | when they are shown |

Feedback pop ups (coconut frozen, refused & thawed, the cobra speed up, "Run!") and the gameplay shots stay. A new tutorial or cut scene adds a `TutorialItem`, asks the manager before it shows and marks itself seen; it never keeps a flag of its own.

## Game Balance

Game balance numbers live in 3 assets plus the score config, split by what they tune (how height becomes spawn chances is in [Balance Design](balance-doc.md)): `Settings/Player/PlayerBalanceConfig.asset` for the player's run, `Settings/Environment/WorldBalanceConfig.asset` for the generated world, and `Settings/MobGreatCobra/CobraBalanceConfig.asset` for both cobras, instances of the `PlayerBalanceConfig`, `WorldBalanceConfig`, and `CobraBalanceConfig` ScriptableObjects. Every score value lives in `Settings/Scoring/ScoreConfig.asset`, an instance of the `ScoreConfig` ScriptableObject, the one asset outside these 3 that holds balance numbers. To tweak the game's feel, edit these 4 files and nothing else: no balance value is hard-coded in a script.

| Asset | Group | Fields | Read by |
| --- | --- | --- | --- |
| `PlayerBalanceConfig` | Stamina | `maxStamina`, `staminaUpwardDrainPerU`, `staminaSidewayDrainPerU`, `fruitStaminaRestore` | `StaminaBarController` |
| 〃 | Starting Zone | `startingZoneStartStaminaFraction`, `startingZoneExhaustedSpeedMultiplier`, `startingZoneIdleRecoveryMultiplier` | `StaminaBarController`, `MonkeyController` |
| 〃 | Branch Hit | `hitStunDurationS`, `hitDropDistanceU`, `hitDropSpeedU` | `MonkeyController`, `CobraMotor` |
| 〃 | Fruit Popup | `fruitPopUpDetectRadiusU` | `FruitGrabPrompt` |
| 〃 | Coconut | `cobraFreezeDurationS`, `coconutThrowSpeedU`, `coconutThrowDistanceU` | `CoconutManager` |
| `WorldBalanceConfig` | Ramped Difficulty | `preBossRampCurve`, `midBossRampCurve`, `postBossRampCurve` | `RampedDifficultyManager` |
| 〃 | Branch | `startingZoneBranchClearRadiusU`, `startingZoneBananaBranchDensity`, and per kind (empty, banana, coconut, pineapple) `<kind>BranchDensityCurve` (expected branches per 10 u), plus `coconutGuaranteedHeightU`, `pineappleGuaranteedHeightU` & `guaranteedBranchYawSpreadDeg` (how far a guaranteed branch may sit from the monkey's angle) | `TreeSegmentController` |
| 〃 | Rough Bark | `roughBarkSpeedMultiplier`, `roughBarkBlendS`, `roughBarkDensityCurve` | `RoughBarkSpawner`, `MonkeyController` |
| 〃 | Spider Web | `webDensityCurve` | `SpiderWebSpawner` |
| 〃 | Boss Fight | `cobraKingArena`, `bossMaxHealth`, `bossBananaDamage` | `CobraKingFightController`, `RampedDifficultyManager` |
| `CobraBalanceConfig` | Falling Cobra | `fallingCobraDensityCurve`, `fallingCobraFallSpeedU`, `fallingCobraHorizontalSpeedU`, `fallingCobraReachWakeDistanceU`, `fallingCobraBananaAmbushChance`, `fallingCobraRehitGraceS`, `fallingCobraMaxHits` | `FallingCobraSpawner`, `FallingCobraController` |
| 〃 | Great Cobra | `cobraBaseSpeedCurve`, `cobraDistanceSpeedCurve`, `cobraSurgePerMistakeS`, `cobraMaxSurgeS`, `cobraSurgeSpeedPerMistakeU`, `cobraSurgeStackShareCurve`, `cobraMaxSurgeSpeedU`, `cobraExitBoostSpeedU`, `cobraExitBoostDurationS`, `cobraSpeedChangeRateU` | `CobraMotor` |
| `TrunkScatterConfig` | Spacing | `jitterFraction`, `yawJitterDeg`, `maxRetries`, `integrationStepU` (system tuning, not balance) | `TrunkScatter` |
| `ScoreConfig` | Height | `pointsPerMeter`, `unitsPerMeter` | `ScoreManager` |
| 〃 | Rewards | `bananaPoints`, `coconutPoints`, `pineapplePoints`, `cobraFreezePoints`, `heightMarkerPoints`, `webEscapePoints` | `ScoreManager` |
| 〃 | Bosses | `cobraKingDefeatPoints`, `spiderKingDefeatPoints` | `ScoreManager` |

- Wiring: each reader holds an inspector field for every slice it needs, never more: `scoreConfig` on `ScoreManager`, `playerBalanceConfig` on `StaminaBarController`, `MonkeyController`, `CoconutManager`, and `CobraMotor` (hit stun only); `worldBalanceConfig` on `MonkeyController` (rough bark), `TreeSegmentController`, `RampedDifficultyManager`, `SpiderWebSpawner`, `RoughBarkSpawner`, and `CobraKingFightController` (boss fight); `cobraBalanceConfig` on `FallingCobraSpawner` and `CobraMotor`, each pointing at the one asset of its slice
- Not Balance: the arm stroke and reach are in `MonkeyArmConfig`; climb build-up, exhaustion, idle recovery, orbit speed, and deceleration are in `MonkeyClimbConfig`; input actions are in `MonkeyInputConfig`; the leap's distance, speed curve, hand rise, and landing grace are in `PineappleLeapConfig`; branch radius, spacing, and retries stay in `BranchFruitPlacementConfig`; web radius, spacing, clearance, retries, and the test override stay on `SpiderWebSpawner`; cobra spawn radius, spacing, retries, and ambush height stay on `FallingCobraSpawner`, and its trigger and fall distances on the falling cobra prefab; the web escape grace and the throw start offset on `CoconutManager`; the height markers' interval, placement, look, and test override stay on `HeightMarkerSystem`
- Retired: `GameConfig` and `ScoreReward` were folded into the balance configs and removed
- Suffixes: `U` is world units, `S` is seconds, `Deg` is degrees, `PerU` is per world unit travelled

The balance values in each section below are the current ones; change them in the asset, not in the section.

## Monkey Movement

`MonkeyController` drives the body. Its stun numbers come from [Game Balance](#game-balance), its climb build-up, exhaustion, idle recovery, orbit, and deceleration from `MonkeyClimbConfig`, and its input from `MonkeyInputConfig`.

- Body: kinematic, with gravity off. The script writes position and rotation outright through the Rigidbody, so no arm joint or collision can push it off its path
- Orbit: the horizontal input changes one angle, and the body sits exactly on a ring of fixed radius round its parent, the trunk
- Climb: the vertical input ramps a climb speed along world Y with separate acceleration and deceleration, and different maximums up and down
- Held: `IsHeld` freezes the body in place, set by the web trap ([Mobs](mob-doc.md#trap-and-escape)) and by a [pineapple leap](grab-doc.md#pineapple-leap), which pulls it up meanwhile
- Stun: after a branch hit the input is ignored and the body falls a set distance ([Mobs](mob-doc.md#hit-penalty))
- Stamina Cost: each step reports upward and sideways distance to `StaminaBarController.DrainByMovement`. The stun fall and descending cost nothing

Climb speed builds up along `ClimbUpSpeedCurve` and `ClimbDownSpeedCurve` in `Settings/Player/MonkeyClimbConfig.asset` (x: seconds the key has been held without a break, y: speed in u/s, whose end value is the top speed); the count resets on release, a flip of direction, a stun, or a web hold, and the exhausted multiplier scales the up curve. With no vertical key the climb eases to a stop at `DecelerationU`. Orbit speed and deceleration come from the same asset; the arm stroke and reach tuning are in `Settings/Player/MonkeyArmConfig.asset`, covered by the [Grab System](grab-doc.md#tuning).

## Tree

The tree is a stack of static and dynamic trunk segments with no win zone at its top: a run only loses.

- Extent: `TreeManager` (singleton `I`) holds `MinY` and `MaxY`, 0 and 100 by default, from the finite tree; nothing reads them any more; `FallingCobraSpawner` takes each segment's pivot as the trunk axis
- Climb Height: heights that drive difficulty are measured above the monkey's start y by `RampedDifficultyManager.GetClimbedYDistance`: branch density, banana chance, web chance, falling cobra chance, the score, and the trunk height markers. Nothing shifts the world origin; if something ever does, it only has to move `PlayerGameStartYPosition` along
- Segments: each `TreeSegmentController` places the scatter items of its height range as branches in `Start` and in every `Restart` ([Mobs](mob-doc.md#placement)), then raises the static `BranchesGenerated`, which `SpiderWebSpawner` answers with webs ([Mobs](mob-doc.md#placement-1)), `FallingCobraSpawner` with falling cobras ([Mobs](mob-doc.md#spawning)) and `RoughBarkSpawner` with rough bark patches
- Scatter: `TrunkScatter` sits on the pool object beside the spawners and holds the run seed and one `ScatterStream` per `ScatterChannel`; every placer asks it for the items of a channel in a height range ([Balance Design](balance-doc.md#location-scatter)), and its stack bottom comes from `DynamicTreeSegmentPool.StackBottomY`
- Pool: `DynamicTreeSegmentPool` sits on an empty object, finds the `Player`-tagged object once, and instantiates `segmentCount` copies of `segmentPrefab` end to end, the first (lowest) one created at the world height `firstSegmentY`. It keeps them in a FIFO: only when the stack top is less than `lookAheadU` above the player, and the lowest segment lies wholly under the player, that lowest one is moved over the stack top by `TreeSegmentController.Restart`, which clears its branches and webs and places branches again; the webs follow through `BranchesGenerated`, the pool never calls the spawner. Its `mockTree` field names an editor-only stand-in, `Envs/Tree` in `GameplayScene`, that is deactivated at runtime, so nothing that must run may sit under it

## Stamina

`StaminaBarController` is a singleton `Slider` that reads `PlayerBalanceConfig`. `StaminaBarAnimator` on the same GameObject punches the bar on `FruitConsumed` and shakes it on `LowStaminaMoveAttempted`, which `MonkeyController` triggers through `NotifyMoveAttempt` while an input is held and stamina is below the `lowStaminaFraction` field of `StaminaBarController` (10% by default, 20% on the `GameplayScene` instance) of the maximum. That threshold is feedback only and sits outside `PlayerBalanceConfig`; only an empty bar changes movement.

- Movement Drain: `DrainByMovement` per physics step, upward distance costs more than sideways; it is the only drain, nothing lowers the bar on a timer or while the monkey stands still
- Restore: `AddStaminaByFruit` adds the per-banana amount, capped at the maximum, when the grabbed fruit's flight lands, so the bar rises and punches together ([Grab System](grab-doc.md#fruit-fly))
- Idle Recovery: `MonkeyController` adds `MonkeyClimbConfig.IdleStaminaRecoveryPerS` per second while no move key is pressed, scaled by `PlayerBalanceConfig.StartingZoneIdleRecoveryMultiplier` during the starting zone
- Depletion: reaching 0 does not end the run: `MonkeyController` scales upward climb speed only by `MonkeyClimbConfig.ExhaustedSpeedMultiplier` until stamina is above 0 again
- Label: the `StaminaBar` prefab carries a white TMP `Energy` label, `EnergyLabel`, above the left end of the bar; it is a child of the root, so it punches and shakes with the bar
- First Low Hint: `LowStaminaWidget` listens to the same `LowStaminaMoveAttempted`, so its once-per-scene hint opens with the first bar shake and cool-down pulse, at the same threshold ([UI](#ui))

All values live in `Settings/Player/PlayerBalanceConfig.asset`.

## Score

`ScoreManager` (singleton `I`, on the `RunController` object) keeps two scores and notifies the UI when the total changes.

- Distance Score: whole meters of the highest point climbed, read from `RampedDifficultyManager.CurrentPlayerClimbedYDistance`, refreshed every frame (player y minus the y at game start), times points per meter. Only a new high counts, so falling and re-climbing earns nothing
- Reward Score: points from each banana collected through its `ScorePickup`; `ScoreManager.BananaCollectedCount` counts those pickups. A coconut's `ScorePickup` (kind `Coconut`) adds the config's coconut points instead, kept in `ScoreManager.RewardScoreOf(RewardKind.Coconut)`, counted in `CoconutCollectedCount`, and raises `CoconutCollected`
- Other Rewards: `ScoreManager.AddReward(RewardKind)` adds to Reward Score for every good deed that is not a fruit pickup, a pineapple grab, a cobra freeze (`CoconutManager.Frozen`), a new height marker reached (`HeightMarkerSystem.MarkerReached`, once per marker above the highest already reached) a spider web escaped (`SpiderWebStruggle.Escaped`), a king beaten (`CobraKingFightController.FightEnded`, `SpiderKingFightController.FightEnded`, raised only on a win once its reward is taken, so every win of the hardcore rush pays too), and the fights' own deeds: a fruit landing on the Cobra King's crown (`JewelHit`, `CrownHit`), the Spider King hurt (`SpiderHit`), a tail strike parried (`Parried`, `TailParry`) and a dash dodged (`DashDodged`, `DashDodge`). Boss rewards are queued and granted in the next `LateUpdate`, so the score HUD the Cobra King's fight hid is back for its popup and a parry's frozen time never drops one; each grant raises `RewardAdded(RewardKind, points)`, which the score popup reads. The point values are in `ScoreConfig`
- Scales: every grant is multiplied by `ModeScale`, the config's `hardcoreScoreScale` (1.5) in Hardcore Mode and 1 otherwise, and the distance score by it too. A boss reward is also multiplied by that king's `PointsScale`, read when the deed happens: 1 at Loop 0 and 1, from Loop 2 on the `points` curve of the king's Loop Growth in `WorldBalanceConfig`, never below 1
- Gate: `CanScore` is true only after start, before `EndRun`, while unpaused, and while the game is not over
- Display: `ScoreWidget` shows the total on the HUD and on the lose panel
- Units: `unitsPerMeter` only converts climbed world units to the meters the distance score pays for. Every height the player reads is plain world units: the trunk height markers and the progress bar's cobra gap label them `m`, and the lose panel's final height shows the bare number

All values live in `Settings/Scoring/ScoreConfig.asset`; `ScorePickup` carries no reward asset of its own.

The test scenes have no `ScoreManager`.

## Camera

One tuning asset, `Settings/Cameras/CameraConfig.asset`, holds every camera value: the anchor easing, the climb framing, the four shots, the shake, the stamina vignette, and the comfort switch. Cinemachine owns blend curves (`Settings/Cameras/CameraBlends.asset`, per camera pair), the impulse shapes (the two `CinemachineImpulseSource` components) and the noise profile, so those stay in their own assets and the config scales them.

```mermaid
graph LR
  Body[Monkey, interpolated] --> Anchor[CameraAnchor]
  Anchor --> Climb[CameraClimb]
  Anchor --> Leap[CameraLeap]
  Anchor --> Intro[CameraSpiderIntro]
  King[Spider King] --> Intro
  Anchor --> Targets[CameraShotTarget x2]
  Cobra[Cobra head] --> Targets
  Coco[Thrown coconut] --> Targets
  Targets --> Alert[CameraCobraAlert]
  Targets --> Track[CameraCoconutTrack]
  Dir[CameraRigManager] -->|priority| Climb & Alert & Track & Leap & Intro
```

- Anchor: every gameplay camera tracks `CameraAnchor`, never the body. It sits on the interpolated position and turns only about the world up axis, from the monkey's angle round the trunk, eased and behind a dead zone, so strafing swings the view gently and a body spin (the boss finisher) never reaches it. The brain updates in `LateUpdate` and the monkey's rigidbody is interpolated, so the world does not judder at the physics rate
- Climb view: the default. `CameraClimbFraming` looks up by default, leads by the target's real vertical speed (not the raw input, so a blocked monkey never tilts the view), raises the aim along an animation curve of look-up vs time the up input has been held (the longer up is held, the higher the view looks, up to the curve's last key, settling back on release) and moves the field of view from its base to its final view along a second curve of zoom-out vs the same hold time, and shifts the aim toward the fruit side while grab is held, the side picked once per press. The boss fight asks for its framing through `SetBossFraming`
- Shots: `CameraRigManager` is the shot director. Coconut track follows a thrown coconut and ends at the landing or at its duration, whichever comes first, cobra alert shows the whole cobra once, from its head's own side of the trunk so the trunk never hides the head, when it first starts chasing, cut to (a Cinemachine blend swooped down the trunk and made players dizzy) and eased out of over 1 s, the camera script flying its own smooth journey in between, swinging round the trunk, never across it: a slow eased pull away down to the cobra (3 s), a long look (3.5 s) and the same path back (3 s), see [Mobs](mob-doc.md#camera-alert), the great cobra climbing at a boosted speed, reached at once, from the first moment of the pull away until the camera arrives, then back to the chase speed, the monkey's input locked, the UI hidden and black cinema bars growing slowly in at the top & bottom meanwhile, drawing back out over as long as the camera starts back to the monkey, announced by the rig's `CutAwayReturning` event at the end of the look (`CameraCutAway` only listens), the UI returning the moment the shot ends, the "Run!" popup held till the UI is back, moving only up and down, close and looking down by a set angle, and widening its field of view to fit, the leap shot looks up and pulls back during a pineapple leap, and the spider intro shot (`ShotKind.SpiderIntro`, the highest priority) eases (0.8 s) to the Spider King's web intro, see [Mobs](mob-doc.md#spider-king-intro): the camera stands out from the monkey on the anchor's yaw, a bit below it, looking up, its aim set to the middle of the span from the monkey's feet to the king and its field of view widened just enough to fit both (`CameraSpiderIntroFraming`, idle until `SetSubject` names the king), held by the event till it releases the shot (the duration cap is only a safety), with the input locked and the cut away bars as in the cobra alert, except they draw out only when the shot ends (no `CutAwayReturning`). Each shot has a priority, a minimum hold, a duration cap, and a cooldown in the config, so events never chain into rapid cuts: a shot of the same or lower priority than the live one is refused, a higher one preempts it. The coconut and cobra shots frame the monkey and their subject through a `CameraShotTarget`, which keeps the anchor's yaw.
- Hit shake: `CameraHitShakeFeedback` reads `HitBranchSensor.I` and fires one of two `CinemachineImpulseSource` components by hit kind, light for a branch, heavy for a falling cobra, with a force from the config. Every camera carries an impulse listener, so every view shakes
- Rough bark shake: `CameraRoughBarkShake` drives the Perlin noise gains of every camera while the monkey moves on rough bark, easing in and out; standing still on the bark stays calm
- Cool-down: `CameraCoolDownFeedback` listens to `StaminaBarController.LowStaminaMoveAttempted` and pulses a URP Vignette on a global Volume, easing it back to rest, in two steps (below the low fraction, and empty). There is no zoom, since a moving field of view reads as motion. A running pulse ignores repeats and a short cooldown follows
- Cobra proximity: `CobraProximityVignette` (HUD, the first HUD part of `UI`) draws a green UI overlay, since the URP Vignette is black and round only. The height gap to the great cobra's head picks the stage: bottom half, then full ring, each kept a little past its distance so a gap on the edge does not flicker. The overlay beats at a rate per stage, a step and never a ramp. It never shows in the starting zone, nor while the cobra is frozen or guarding, nor during a leap or outside a live run. Distances, rates, color and alpha are in `CameraConfig`
- Vignette slot: `ScreenVignetteManager` holds one slot for both vignettes. A stamina pulse or a cobra beat starts only with the slot and frees it at its end; a refused ask is remembered, and the owner that played last yields to a waiting other, so the two alternate. Without an arbiter in the scene both run unchecked
- Comfort: one switch in the config silences the shake and the noise, and drops the lead and the pull-back; a global shake scale also scales every shake

The grab shift is in the [Grab System](grab-doc.md#camera), the hit trigger in [Mobs](mob-doc.md#hit-penalty).

## Input

One asset, `Inputs/InputSystem_Actions`, holds all bindings, referenced through `InputActionReference` fields. The left mouse button is bound only in the `UI` map, for uGUI buttons; the `Player` map binds none. Pause (Esc or P), `RestartAfterLose` (R), and `RestartDuringPause` (R) are `Player` actions assigned to `RunController`. The scheme, with each action's Preferred and Support keys, is in [Input](input-doc.md); the player key list is under Controls in the [README](../README.md#controls).

- Move: shared by the body and both arms through `MonkeyInputConfig`
- Interact: the grab, read by both arms and polled by the climb camera framing; `UseCoconut` is a separate `Player` action on the same keys with a MultiTap interaction (a double-tap, timing set in the asset), enabled and listened to by `CoconutManager`, found by the `inputActions` asset and `useCoconutActionPath` fields
- Jump: the web escape press, read by `SpiderWebStruggle`, the press that starts the run from the tutorial, read by `RunController`, and the boss panels' confirm press, read by `CobraKingFightController`
- Confirm keys: Space, E and Enter are bound alike on Interact, UseCoconut and Jump, and on `UI/Submit` and `UI/StartPress`; they stay separate actions because the coconut double-tap is a MultiTap interaction that a merged action would also put on the grab
- Collision: Space, E and Enter are bound to both Interact and Jump, so the struggle disables interact while the monkey is trapped, by design
- Boss panels: `CobraKingFightController` polls `confirmAction` (`Player/Jump`) and `giveUpAction` (`Player/RestartAfterLose`), never a raw key; the course page is a button only. A shared action is enabled at the moment of use, since `SpiderWebStruggle` disables `Player/Jump` when it is disabled
- Touch: a virtual gamepad stands in for the keyboard. The `TouchControls` prefab's `OnScreenStick` writes `<Gamepad>/leftStick` (Move binds it) and its full-screen `OnScreenButton` writes `<Gamepad>/buttonSouth`, which Interact, UseCoconut and Jump all bind, so one zone grabs, double-taps a coconut, escapes a web and starts the run exactly like Space. A virtual keyboard is avoided because its writes read as real key presses and would flip the control style back
- Start: `UI/StartPress` serves the title: Space, E, Enter, left mouse, a touch press, gamepad start
- Back: `UI/Cancel` serves level select: Esc, P

### Control Style

`ControlStyleManager` (a component of the `GameController` prefab, in every scene; the first instance is kept across loads, and a later copy is destroyed by its `GameController` before it wakes) holds the style, `Keyboard` or `Touch`: a touch press selects Touch, a real key press selects Keyboard, the mouse never switches, and a device with a touch screen and no keyboard starts as Touch. It raises the static `StyleChanged`, and `Current` and `IsTouch` work without an instance. Hints never poll it; they subscribe:

- `ControlStyleLabel`: one text under a keyboard and a touch wording, blank hides it; `Configure` sets both from code
- `ControlStyleSwitch`: shows a keyboard group or a touch group of objects, eg the tutorial's keyboard icons and its touch guide, or a key icon that only a keyboard needs
- `HintIconWidget`: shows the animated icon of a hint, one Animator controller per style (`Animations/InputIcons/`: `SpacePress`, `TouchTap`, each with a `_Double`, `_Hold`, and `_Rapid` controller, plus the keyboard-only `SpacePress` still `SpaceStill`) on the 2 icon entities of the `HintIconLibrary` (`Prefabs/InputIcons/InputIcon_Key`, `InputIcon_Touch`), scaled to a fit height under a holder, since the icon's Animator owns its root scale. An icon Animator uses Unscaled Time so it plays while a popup or the pause screen freezes time. `HintIconWidget.Create` builds one from code (it takes the library and the 2 controllers); popups, `CoconutHUD` and the boss prompt hold one
- `TutorialTouchCutout`: the touch tutorial's blue action area, 4 strips around a hole over the live `OnScreenStick`, found at runtime and laid out every frame; hides the tutorial's white overlay while shown
- Scripts with their own wording subscribe themselves: `CoconutWidget` (`useHintText`, `useHintTouchText`), `MessagePopUp` (`touchMessage`, re-worded while a held popup shows); `BossFightHud` gives its runtime labels a `ControlStyleLabel`
- `TouchControlsPanel` shows the touch controls only in Touch mode while the run is playable (tutorial, starting zone, playing; not paused, lost or won). `TouchControls` is the first child of the `UI` canvas, so every HUD element, popup and screen draws above it and takes its taps first

## UI

The lose-screen leaderboard uses Firebase Anonymous Auth and Firestore REST.
`LeaderboardWidget.IsOnline` decides whether it is live: a configured project,
and a release build or a ticked `Force Online Leaderboard` box. When it is not,
the screen shows **LEADERBOARD UNAVAILABLE** with no rows and a disabled name
field. `FirebaseConfig` holds the project and enables it without a native SDK.
`FirebaseRestClient` holds the sign-in, token refresh, and requests that
analytics share. `FirebaseLeaderboardClient` persists a pending best before
uploading, uses an atomic maximum to preserve high scores, and loads the top ten
separately for normal and hardcore modes. Setup, failure behaviour, and identity
limits are in [Firebase Leaderboard](leaderboard-doc.md).

`LeaderboardNameEditor` saves a display nickname in project-scoped PlayerPrefs
and requests a resubmission through `LeaderboardWidget`. Identity remains the
anonymous UID, including across name changes. The field/button
live in `Leaderboard.prefab`. `TextInputFocus` guards
`RunController`, `RunScreenMenu` and the centralized hack-key reader during text
entry so a typed shortcut cannot restart a run or trigger a hack.
The nickname editor runs after TMP's LateUpdate to suspend IME composition for
this Latin-only field, restoring the prior mode on deselection/disable;
`MenuButtonHover` leaves text selection alone during entry.

| Element | Script | Shows |
| --- | --- | --- |
| Stamina Bar | `Stamina/StaminaBarController` | current stamina, under an `Energy` label |
| Fruit Fly | `FruitFly/FruitFlyEffect` | a grabbed fruit's sprite flying to the bar, the coconut counter, or the monkey ([Grab System](grab-doc.md#fruit-fly)) |
| Coconut | `ItemCoconut/CoconutWidget`, `ItemCoconut/FreezeTimerWidget`, `ItemCoconut/CoconutMessageWidget` | count and double-tap hint; freeze countdown & bar; coconut messages through `PopUpManager`, all driven by `CoconutManager` ([Grab System](grab-doc.md#coconut)) |
| Climb Progress | `UI/ProgressBarWidget` | a window `windowSizeY` tall below the monkey, with a marker for how near the cobra's head is and the gap in world units labelled `m`; the monkey and cobra wear the loading page's heads, the cobra's neck its green segments, which `cobraBody` stretches down to the bar's bottom end, and `markerFlash` (the head) flashes while it surges; with `isMarkerSideStepped` off the cobra stays in the bar as it nears the monkey |
| Score | `Scoring/ScoreWidget` | total score, on the HUD (on a plate with a "Score" caption, `ScoreHeight` prefab) and the lose panel |
| Height Markers | `Environment/HeightMarkerSystem` | climbed height every `intervalU` beside the trunk, in world space rather than on the HUD canvas, see below |
| Screens | `UI/ScreensManager` | tutorial and lose panels |
| Lose Stats | `LoseScreen/LoseScreen` | final height (highest point climbed), final score, and bananas collected, filled each time the lose panel is enabled |
| Web Prompt | `MobSpiderWeb/SpiderWebWidget` | the escape bar, and the first-trap hint through `PopUpManager` ([Mobs](mob-doc.md#trap-and-escape)) |
| Low Stamina Prompt | `Stamina/LowStaminaWidget` | asks `PopUpManager` for the first-low-stamina hint |
| PopUps | `PopUp/PopUpManager`, `PopUp/MessagePopUp` | every center message on one plate-and-text look, one at a time ([PopUps](pop-up-doc.md)) |
| Pause Button | `PauseScreen/PauseButtonWidget` | square `IconButton` top right of `UI` inside the 24 safe margin (Sprite Swap, `IconButton_*`, the `Icon_Pause` glyph), with its Esc key hint and the coconut counter laid out leftward from it ([UI Style](ui-style-doc.md#hud)), calls `RunController.SetPaused(true)` by click or tap, hidden unless the run is live and unpaused, deselects itself so the next Space is a grab; its children `PauseKeyIcon` (Esc) and `PauseKeyLabel` ("to Pause") show for Keyboard only through a `ControlStyleSwitch` and hide with the button |
| Touch Controls | `UI/TouchControlsPanel` | the joystick and full-screen action zone of the `TouchControls` prefab, shown only in Touch mode ([Input](#input)) |
| Pause Screen | `PauseScreen/PauseScreenWidget` | dark panel with "Paused", the square Resume, Restart and Exit `IconButton`s as 3-column rows (keycap, button, text label; the keycaps show in Keyboard style only, [UI Style](ui-style-doc.md#run-screens)) while `RunController.IsPaused`; on the always-active `PauseScreen` root under `UI`, it toggles its `Panel` child on `PauseChanged` |

The HUD canvas `UI` is a plain `Canvas` whose direct children are one prefab each: `ProgressBar`, `StaminaBar`, `ScoreHeight`, `PauseButton` (with its hint), `CoconutHUD`, `CoconutMessage` (the host of `CoconutMessageWidget`), `FruitFlyLayer` (drawn last of them, above the bars), `FreezeTimerHUD`, the prompts, then the `PopUpManager` root and the `PauseScreen`, `TutorialScreen`, `LoseScreen`, in that order, so screens draw over everything. `CoconutHUD` and `FreezeTimerHUD` start inactive and `CoconutManager` switches them on. `ScoreHeight` holds only the score label: the climbed height moved from the HUD to the trunk height markers.

The height markers replace a HUD height label. `HeightMarkerSystem` sits on `Envs/HeightMarkerSystem`, whose position marks the trunk axis, and works as follows:

- Pool: TextMeshPro labels are built at runtime in right and left pairs, marker k always on pair k mod pair count, so every marker shows on both sides of the trunk, and only markers from `showBelowU` under to `showAboveU` over the monkey show. Markers follow height, not tree segments, so a recycled segment can neither leave one behind nor show one twice
- Text: whole climbed world units (`GetClimbedYDistance`) plus `unitSuffix` (` m`), white bold, so a height tuned in a config, e.g. a boss arena location, reads straight off the trunk
- Plate: each label sits on a `SpriteRenderer` plate sliced from a circle texture generated at runtime, no imported art, colored like the progress bar's distance readout and sized to the glyphs; a sorting order keeps the text above it
- Placement: each frame after the `CinemachineBrain` (execution order 200 against its 100), the labels move beside the trunk silhouette, one on each side as seen from the camera, just far enough out that the trunk never hides them and a little behind the axis so branches and fruit draw over them, and face the screen. The monkey climbs on the camera-facing front, so they never cover it
- Boss Marker: the marker at or just below `CobraKingFightController.TriggerHeightU` (the trigger height rarely lands on a marker, so it snaps down to the interval) gets a bigger, red, beating plate (Boss Marker fields) and a small Cobra King look-alike from `CobraKingFightController.BuildMarkerFigure` holding it, kept on whichever pooled label shows it; once `CobraKingFightController.IsInArena` it is no longer shown. The Spider King's marker (`SpiderKingFightController.TriggerHeightU`, 1,050 m) gets the same plate and a spider look-alike from `SpiderKingFightController.BuildMarkerFigure`, gone once `IsMarkerDone`. A look-alike is a `BossMarkerFigure`, primitives in the label's space that the marker system fits to the plate each frame (`Fit`): the cobra coils round both ends & drapes along the top, the spider perches on the top edge gripping the face & sides; both animate
- Passing: a collision, not a height poll. Each label pair has one pooled `HeightMarkerRelay` (the `HeightMarker` prefab, `markerPrefab` field) standing at the marker's exact height on the trunk axis, a thin trigger slab wider than the monkey's orbit ring; the plates are drawn at the height of its `LabelAnchor` child, a fixed way above, so a marker is drawn above the height at which it counts as passed. Only the monkey's physical parts trigger it (`CobraSensor.IsMonkeyPart`)
- Pulse: the first time the monkey touches a marker's trigger, the label grows to `pulseScale` and its plate brightens for `pulseDurationS`; re-climbing after a drop does not repeat it
- Physics: neither label nor plate has a collider, so no spawner's overlap check or grab sees them
- Testing: Use Test Override swaps `intervalU` for `testIntervalU` (5); tick it in Play mode, so it never gets saved

`LowStaminaWidget` sits on an always-active Canvas child and holds no text. The first `StaminaBarController.LowStaminaMoveAttempted` since the scene loaded, the event behind the bar shake and the camera cool-down, asks `PopUpManager` for `LowStaminaHint`; the script then drops its subscription, and nothing is static, so a reload brings the hint back. The web hint outranks it, so a web trap interrupts a hint on screen and the manager resumes it afterward; a loss drops it. The hint sits below the screen center, clear of the web hint above it and of the vignette's dark edges; the Canvas has no render camera, so it draws as an overlay the vignette never darkens.

Every center message is a `PopUpDefinition` in the `PopUpCatalog`; the rules, the parts, and how to add one are in [PopUps](pop-up-doc.md).

Menu buttons swap sprites by state (Transition: Sprite Swap) over the [UI Style](ui-style-doc.md#buttons) gold sets: Highlighted and Selected show a lighter face in a cream ring, Pressed the face sunk onto its shadow, Disabled the sand Locked face. `MenuButtonHover` makes a hover select, so mouse and keys share the one highlight, and `MenuButtonPop` grows the selected button, sinks the pressed one's label or glyph, and shows a lock while it is not interactable. The level selection uses the wide `MenuButton`; the pause button, the pause screen's Resume, Restart and Exit, and the lose screen's Restart and Exit use the square `IconButton` with a glyph, with the key icons (Esc, R) as keycaps in a `ControlStyleSwitch` for Keyboard only.

The tutorial in `GameplayScene` holds one group per control style under `TutorialScreen`, switched by a `ControlStyleSwitch`: `KeyboardControls` shows the key icons and the animated Space press with their captions, and `TouchControls` shows the touch captions with the `BlueArea` (`TutorialTouchCutout`) over the action zone. The start prompt stays below. A dark Background wash dims the game behind the tutorial to show that the run has not started; its words are Baloo 2 and its keys keycaps, per the [UI Style](ui-style-doc.md#hud), and `ScreensManager` shows and hides the whole panel.


## Achievements

`Achievements` (static) holds every achievement (`AchievementId`, values fixed as save keys, 13 & 15 retired; a name, a line, & if it shows ??? till unlocked), what is unlocked & a few counters in PlayerPrefs (bananas in total, losses in a row per king), & the one way to unlock (`Unlock`): saved at once, the toast pops & the menu turns unread. The game calls its `Note` methods where things happen (a king beaten or lost, a fight begun, a web caught, an attack, a slash parried in a row, the spider stuck, a boss's hit, catch or shot web shrugged off while invincible (never a web already on the trunk), a banana, a falling snake hit, the great cobra frozen, a Cobra King hit even if blocked, a minion wave begun & ended, a Cobra King butt); `HardcoreBuffs` unlocks the Hardcore ones (6 max hearts, 8 different boons, the glass cannon & gamble wins). `AchievementTracker` (one per scene, made at load) watches what no event tells: the stamina hitting 0 on the climb, a loss in the first 10 s, a pineapple leap's hazards passed (branches, webs, falling snakes, rough bark b/t its start & end height) & 60 s of a boss fight w/o an attack.

- Look: every plate is rounded, in the menu buttons' look (`RoundedPlate`: a 9-sliced rounded sprite drawn in code, the warm drop shadow down & right, a brown outline, a rim & a face)
- Toast (`AchievementToast`): on its own overlay canvas kept across scenes, on real time: a rounded dark green plate w/ a gold rim slides down at the top, a gold trophy, "ACHIEVEMENT UNLOCKED" & the name, holds 2.6 s & slides up; more in a row queue
- Menu (`AchievementsMenu`, made by `LevelSelectScreen`): an Achievements button at the top right, a copy of the Normal Play button (same sprites, hover & press), w/ a red dot while one is unread; it opens a page on its own overlay canvas at the menu's reference size (1280x720): a rounded plate w/ the title, the count, & a list that scrolls (mouse wheel, drag, the bar at its right, or up & down / W & S / stick), one full-width row per achievement, the hidden ones last (a gold rim, trophy & UNLOCKED once unlocked; dim, & ??? while a hidden one is locked); opening it reads them all; Esc or its Back (another copy of the menu button) closes it, the keys kept on Back meanwhile
- Icons: the trophy & the dot are drawn in code (`HardcoreBuffIcons.Trophy`, `Dot`)
- Reset: the Editor menu `Monkobra > Reset Progress & Achievements` (`ProgressStore.ResetProgress`: the Hardcore unlock, the main line, the Hardcore guide seen, Hardcore played & the achievements) or `Monkobra > Reset Achievements Only`, in or out of Play mode (`ProgressResetMenu`); F4 on the level selection while Hardcore is unlocked does the same as the first

## Editor Menu

The `Monkobra` menu is the one layout reference; every other doc names an item by its path here. A separator marks a priority gap above 10.

| Menu | Item | Does |
| --- | --- | --- |
| `Build` | `UI Fonts` | Baloo 2 font assets, Title material, TMP default font |
| `Build` | `UI Button Prefabs` | `MenuButton` & `IconButton` |
| `Build` | `Title Screen` | the `TitleScreen` prefab picture |
| `Build` | `Intro Comic` | the intro comic sprites, config, prefab & scene |
| `Build` | `Outline Materials` | outline style asset & base materials |
| `Build` | `Outline Prefab Wiring` | outline style & kind on the fruit & monkey prefabs |
| `Build` | `Falling Cobra Body` | the falling cobra's skinned body mesh & prefab |
| top level | `Report Trunk Scatter` | per-channel trunk scatter report |
| `Firebase` | `Reset Emulator Identity` | forget the demo emulator's refresh token |
| `Analytics` | `Open Session Folder` | open the folder holding the local session files |
| top level | `Reset Progress & Achievements` | forget the saved progress: the Hardcore unlock, the main line, the Hardcore guide seen, Hardcore played & the achievements |
| top level | `Reset Achievements Only` | forget only the achievements & their counters |

`Build` items regenerate an asset from its source, top-down in dependency order (fonts before the title & comic, materials before wiring).

## Falling Cobra Performance

How many live falling cobras stay cheap. What each part does is in [Mobs](mob-doc.md#performance).

- Tuning: `FallingCobraConfig` Work Caps: `maxTrailSamplesPerFrame` 4, `trailClearancePasses` 2, `spineFairMaxPasses` 64, `spineFairToleranceU` 0.002; `bodyPrefab` is set only by the body menu
- Menu: `Monkobra > Build > Falling Cobra Body`, also callable in batch mode (`-executeMethod FallingCobraBodyBuilder.Run`); it also logs the head support points' worst depth error
- Head Template: built once per run by `FallingCobraSpawner.OnEnable` (`FallingCobraController.PrewarmHeadTemplate`), never at the first cobra's spawn; a new place that spawns cobras before the spawner is enabled must call it first
- Layers: `Player` (6) and `FallingCobra` (7); in the collision matrix `FallingCobra` collides with `Player` only; Maximum Allowed Timestep is 0.1 s (was 0.333 s)

## Conventions

- Singletons: scene-scoped and first-wins. `TreeManager`, `UpwardFruitSensor`, `StaminaBarController`, `FruitFlyEffect`, and `ScoreManager` destroy a duplicate component only. `RunController` and `ScreensManager` destroy the duplicate's whole GameObject
- Start Over Awake: a consumer that may start before its singleton reads it in `Start`, so Awake order never matters
- Events Over Calls: detection scripts forward trigger events (`Entered`, `Exited`, `BranchHit`) rather than calling their consumers, and a segment announces its branches with `BranchesGenerated` rather than calling its decorators
- Tags: `Branch`, `FruitCollider`, and `Player` drive trigger matching. Webs match by a Rigidbody component instead
- Layers: the monkey is on `Player` and the falling cobra on `FallingCobra`, the only pair that collides for the cobra; everything else stays on `Default`. Saved in `ProjectSettings` & both prefabs, see [Falling Cobra Performance](#falling-cobra-performance)
- Tuning In Data: values stay in serialized fields, and shared tuning sits in a ScriptableObject: balance numbers in `PlayerBalanceConfig`, `WorldBalanceConfig`, and `CobraBalanceConfig`, score values in `ScoreConfig` ([Game Balance](#game-balance)), climb and orbit in `MonkeyClimbConfig`, the leap in `PineappleLeapConfig`, monkey arm in `MonkeyArmConfig` and input in `MonkeyInputConfig`, branch geometry in `BranchFruitPlacementConfig`, the fruit flight in `FruitFlyConfig`. Gameplay values are never hard-coded
- Field Guards: required inspector fields are checked in `Awake` with a logged message naming the field
- Kinematic Body: nothing about the monkey is mass or gravity driven. Each arm is posed purely by its joint drives
- Style: `Player/`, `RunController/`, `Analytics/`, `MobGreatCobra/`, `MobFallingCobra/`, `Stamina/StaminaBarController`, `UI/ScreensManager`, and most of `Environment/` follow the house Unity style. `Scoring/`, `UI/ProgressBarWidget`, and `MobSpiderWeb/SpiderWebBuilder` are still in the template style, some with Chinese comments

## Build and Deploy

The only build is the WebGL export made from the Editor into `Monkobra/` and committed. Compression is disabled, because GitHub Pages cannot set response headers, and the `FitWindow` template keeps the game 16:9 at any window size and draws the loading page, whose last frame is the `TitleScreen` picture ([Loading Page](build-doc.md#loading-page)). The steps and the required Player Settings are in [Build](build-doc.md).

## Known Gaps

Project-wide gaps are in [CONTEXT.md](../CONTEXT.md#known-gaps--constraints), subsystem ones in [Mobs](mob-doc.md#known-gaps) and the [Grab System](grab-doc.md#known-gaps).
