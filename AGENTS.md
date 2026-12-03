# Monkobra AGENTS

Prescriptive rules for agents working in this project.

- Belongs Here: rules an agent must follow, ie commands, conventions, constraints, who decides; only what an agent cannot infer from the code
- Size: stay lean for the context window; when the file grows, move detail to `docs/` or cut it
- Upkeep: update in the same change that moves a command, convention, or constraint
- Structure: follow the existing sections; keep every rule true for every contributor
- Belongs in `CONTEXT.md`: descriptive knowledge of the system, ie architecture, domain model, patterns, known gaps
- Belongs in `docs/`: system documentation for users and agents alike; link it from here, never grow this file to hold it
- Local Layer: put machine-specific or personal rules in `AGENTS.local.md`; create it if missing, never commit it

Unity course project (USC CSCI-526, Fall 2026). Overview in [README.md](README.md), system knowledge in [CONTEXT.md](CONTEXT.md), game design intent in the [Game Design Document](docs/monkobra-gdd.md). Chat instructions override this file.

Read these `docs/` files when their topic arises:

- [Technical Design Document](docs/monkobra-tdd.md): how the game is built, and the script conventions to follow
- Design docs beside the [Game Design Document](docs/monkobra-gdd.md#design-documents): [Mechanic Research](docs/mechanic-research-doc.md), [Design Matrices](docs/design-matrices-doc.md), [Tutorialization](docs/tutorialization-doc.md), [Level Design](docs/level-design-doc.md), [Game UI](docs/game-ui-doc.md), [Analytics Metrics](docs/analytics-metrics-doc.md), [Playtest Review](docs/playtest-review-doc.md); the code stays the source of truth, so a number there that disagrees with a config asset is the doc's bug
- [Mobs](docs/mob-doc.md): the cobra, falling cobra, branches, and spider webs
- [Grab System](docs/grab-doc.md): detection zones, arm reach, and the release check
- [Monkey Model](docs/monkey-model-doc.md): the skinned Mr. Mo model, its procedural climb, arm IK, look back, and outline, all visual only
- [PopUps](docs/pop-up-doc.md): the center messages, their one shared look, priority and queue, and how to add one
- [Balance Design](docs/balance-doc.md): why difficulty follows height, how hazards are scattered along the trunk by height, and why balance lives in one asset
- [Gameplay Loop](docs/gameplay-loop-doc.md): the complete run loop, from climbing and hazards to the grab and the win or lose end
- [Input](docs/input-doc.md): the keyboard and touch control schemes, each action's Preferred and Support inputs
- [Analytics](docs/analytics-doc.md): session reports, cloud upload, every recorded metric, and the tuning asset; [Cloud Setup](docs/analytics-cloud-setup-doc.md) for the console and reader account, [Pull Script](docs/analytics-pull-doc.md) for reading cloud runs back
- [UI Style](docs/ui-style-doc.md): the logo-style palette, the Baloo 2 type scale, buttons, key icons, and the menus that apply them
- [Build](docs/build-doc.md): the WebGL export, the three builds (WebGL for GitHub Pages, WebGL for itch.io, Windows) and their settings
- [Leaderboard](docs/leaderboard-doc.md): the Firebase online leaderboard, its setup, rules, and local testing
- [Work with Git](docs/work-with-git.md): the teammate git flow via GitHub Desktop (Chinese), the human twin of the Git Workflow below

## Layout & Naming

- The repository root is the Unity project root: `Assets/`, `Packages/`, and `ProjectSettings/` sit at the top level
- Authored assets live under `Assets/_Monkobra/`, laid out `<Type>/<Module>/<asset>` per the `u3d` skill (e.g. `Scripts/`, `Prefabs/`, `Scenes/`, `Settings/_Shared/`); a module folder name is reused identically in every type folder that holds its assets (e.g. `ItemPineapple/` in `Scripts/`, `Prefabs/`, `Materials/`, `Sprites/`, `Settings/`); a family word leads (`MobGreatCobra`, `ItemCoconut`), a full-screen interface takes `Screen` (`LoseScreen`), a state or channel is a `_` variant field (`Banana_Grabbable`, `RoughBark_Normal`), and a third-party asset keeps its arrival filename
- Unity drops a new Volume profile into `Scenes/<Scene>/`; move it in the Editor to `Settings/<Module>/` (`Settings/_Shared/` when no one module owns it), since `Scenes/` holds `.unity` files only
- `Settings/` is `_Shared/` plus one folder per module whose scripts read the asset (e.g. `Player/`, `Environment/`, `MobGreatCobra/`, `MobFallingCobra/`, `MobSpiderWeb/`, `BossCobraKing/`, `BossSpiderKing/`, `DevScenes/`, `ItemPineapple/`, `Scoring/`, `Cameras/`, `FruitFly/`, `Analytics/`, `Firebase/`, `HackShortcuts/`, `PopUp/`, `ControlStyle/`) with assets placed directly inside, never a deeper folder; a config asset goes in the module whose scripts read it, name it for what it configures (e.g. `CobraBalanceConfig.asset`), and balance numbers live in the 3 balance configs by concern (player, world, cobra), except every score value, which lives in `ScoreConfig`
- Every scene, a personal dev scene included, holds one `GameController` prefab instance (`Prefabs/GameController/`), the owner of the launch singletons: `AnalyticsManager`, `ControlStyleManager`, `MusicManager` and `TutorialSkipManager` are its components, so a new one is a component there; never `Resources.Load` them, and only `GameController` destroys a duplicate or calls `DontDestroyOnLoad`, so a manager never does
- Unity template leftovers and imports (`Assets/Readme.asset`, `Assets/TextMesh Pro/`) stay outside the game root
- `GameplayScene.unity` is the one gameplay scene, a shell of 8 root prefab instances (`Cameras`, `DirectionalLight`, `GlobalVolume`, `EventSystem`, `CobraKingFight`, `SpiderKingFight`, `RunController`, `GameController`) plus 4 plain objects: `UI` (the `Canvas` holding the widget instances), `Envs` (the environment prefabs), `Entities` (holds `_Monkey` and `GreatCobra`; its position is the monkey's orbit center, so never unparent them), and a Cinemachine `Target Group`, see the Scene Hierarchy in [CONTEXT.md](CONTEXT.md#scene-hierarchy); open the owning prefab and edit it there, never an inline copy in the scene, so parallel work lands in different files; the run mode (Normal Play or Hardcore Mode) is passed on load by `SceneNames.Load(SceneNames.GAMEPLAY, RunMode.X)`, never a second scene; `TitleScene`, `IntroComicScene` and `LevelSelectScene` are shells of `MenuCamera`, `EventSystem_Menu`, their screen prefab and `GameController`; the intro comic's sprites, config, prefab and scene come from `Monkobra > Build > Intro Comic` over `tools/comic/panels/`, never by hand; the 2 boss dev scenes (`DEVBossCobraKingScene`, `DEVBossSpiderKingScene`), their `DEVBoss<King>WorldBalanceConfig` assets and `DEVBossStartConfig` come from `Monkobra > Build Boss Dev Scenes`, never by hand: rebuild after `GameplayScene` or `WorldBalanceConfig` changes, and tune them only in `DEVBossStartConfig`, except the 2 values set on the scene itself, the Loop Override on its `BossDevStart` component and the skip box on its `GameController` (ticked skips the boss fight's own tutorials), which survive a rebuild (see [Boss Dev Scenes](docs/monkobra-tdd.md#boss-dev-scenes))
- A new scene object becomes its own prefab under `Assets/_Monkobra/Prefabs/<Module>/`, 1 prefab per entity; the scene composes them (a root instance, or a child of `UI` or `Envs`), and a prefab never exists only to group other prefabs
- A reference between two prefabs is a property override on the scene instance (Unity drops it inside a prefab asset); keep such links few
- Every asset under `Assets/` is committed with its `.meta` file, and a moved or renamed asset moves its `.meta` with it
- Never commit `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, or `UserSettings/` at the repository root: all are already in `.gitignore`

## Setup Commands

Editor version is Unity `6000.3.22f1` (Unity 6, URP). Open the repository folder through Unity Hub. Builds (WebGL for GitHub Pages, WebGL for itch.io, Windows) are made from the Editor with the Build Profiles in [Build](docs/build-doc.md); scoped leaderboard checks are listed under Testing Instructions.

The project compiles only with a clone of [u3d-playledger-md](https://github.com/kami-lel/u3d-playledger-md) beside this repository: `Packages/manifest.json` reads the `com.kami-lel.playledger` package from `file:../../u3d-playledger-md/u3d-recorder`.

## WebGL Builds

Steps, folder rules, and required Player Settings are in [Build](docs/build-doc.md). Rules that always hold:

- an export goes to `builds/Monkobra v<version>+<Target>`, which is gitignored: never commit a build, and never hand-edit a file inside one; re-export from Unity instead
- Compression Format stays `Disabled`: GitHub Pages cannot set the `Content-Encoding` header a compressed export needs
- Development Build is on for the WebGL profiles (`GithubPages`, `ItchIO`): the hack hints and dev-only UI show only in a development build, while the hack keys run in every release build, and in a development build once F12 turns the hack layer on
- the loading page in `FitWindow/index.html` ends on the `TitleScreen` picture: its `LAYOUT` block and the table in `TitleScreenLayoutBuilder` are one 1280×720 layout over the `Sprites/TitleScreen/` art; change both together, then rebuild the prefab with `Monkobra > Build > Title Screen`, never by hand, see [Build](docs/build-doc.md#loading-page)

## Code Style

- Unity code follows the `u3d` skill conventions
- Keep gameplay tuning values (stamina drain, grab restore, cobra speed) in ScriptableObject Config assets under `Settings/`, never hard-coded and never in a serialized object stored in a prefab
- Line endings: keep a file's existing endings; `PlayerBalanceConfig.cs` is CRLF, so edit it in a way that preserves them
- Falling cobra layers and body: the monkey is on layer `Player`, the falling cobra on `FallingCobra`, and only that pair collides for the cobra; the layers, the collision matrix row, both prefabs' layers and Maximum Allowed Timestep (0.1 s) already live in `ProjectSettings` & the prefabs, so keep them, and the cobra's skinned body mesh and prefab only by `Monkobra > Build > Falling Cobra Body` (run it again after a body or neck value of `FallingCobraConfig` changes), never by hand; a new physics object that must meet the cobra goes on `Player`, anything else stays on `Default`, see [Falling Cobra Performance](docs/monkobra-tdd.md#falling-cobra-performance)
- Gameplay input comes from actions of the Input Actions asset `InputSystem_Actions`, read through `InputAction` events or polling; timing such as a double-tap is an interaction on the action (`UseCoconut` is a MultiTap), never a hand-rolled key tracker in a script; never read `Keyboard.current` for a gameplay or panel key, and bind a confirm press on Space, E, and Enter together, see [Input](docs/input-doc.md)
- Scene loads: always `SceneNames.Load(SceneNames.X)`, never `SceneManager.LoadScene` or a typed scene name; it resets the time scale and audio pause and raises `Loading`, which closes the open analytics run; a menu is a `EventSystem_Menu` scene reading the `InputSystem_Actions` UI map, a gameplay scene's `EventSystem` reads it too
- Dev/hack keys live only in `HackShortcutConfig` (a new `HackAction` plus an asset entry), read with `WasPressedThisFrame` (a hint reads `GetKey`), which gates on `HackShortcutConfig.IsActive` (true in a release build; in a development build or the Editor only once the hack layer is on) and is the only place a hack key touches `Keyboard.current`; never hard-code a dev key; every tutorial pop up & cut scene asks `TutorialSkipManager.I.ShouldSkip(TutorialItem.X)` and calls `MarkSeen` once shown or done, so it skips when the dev checkbox on `Prefabs/GameController/GameController.prefab` is ticked (off by default, honoured only when `Debug.isDebugBuild`, never in a release build) or it was already shown as often as its `TutorialSkipConfig` entry allows this session (once by default, its `showLimit` otherwise; each boss attack sign shows 3 times); a new tutorial or cut scene adds a `TutorialItem` and asks the manager, never keeps its own flag; hints and dev-only UI (e.g. `HackShortcutPanel`) hide themselves unless `HackShortcutConfig.AreHintsShown` (development build or Editor), where `ToggleHints` (F12, dead outside one) turns the hack layer, the key list and every other hack key, on or off, off at start
- Analytics events: a new run event is an `AnalyticsMetric` entry, a row in `AnalyticsMetrics`, and one `RecordEvent` call from a subscription in `AnalyticsManager`; never a new list in `RunData` or a hand-written block in `MonkobraReport`, see [Analytics](docs/analytics-doc.md#adding-a-metric)
- Playledger: what the report shows is declared in `MonkobraReport`; saving, the session format and markdown rendering belong to `u3d-playledger-md`, which holds nothing about this game; a format change updates its `schema/session-format.md`, C# package and Python tool together
- Camera: gameplay cameras track `CameraAnchor`, never the monkey body, so strafing never spins the view; every camera value lives in `CameraConfig` and an event shot (coconut, cobra alert, leap, spider intro) is a `ShotKind` asked of `CameraRigManager`, never a camera enabled by hand; a camera script only polls a shared input action, never enables or disables it, see [Technical Design Document](docs/monkobra-tdd.md#camera)
- UI style: every text uses the Baloo 2 font assets at a size from the type scale, every button the `MenuButton` or `IconButton` look, every key icon a keycap, all per [UI Style](docs/ui-style-doc.md); fonts and button prefabs come from `Monkobra > Build > UI Fonts` & `UI Button Prefabs`, the screens already wear the look and a new element follows [UI Style](docs/ui-style-doc.md) in the Editor, never by hand in prefab YAML, and add no other font than the 5 accents in [UI Style](docs/ui-style-doc.md#type): BadaBoom on score numbers, Chewy on level-select labels, Life Is Goofy on the Hardcore unlock hint, Anton on the boss attack signs & Creepster on the boss name (`Monkobra > Build > Warning Font`)
- Outlines: every fruit and the monkey wear the `OutlineHull` shader at world-unit widths, every number (tier widths, S and V, hue per fruit kind, monkey, ghost) lives in `Settings/FruitOutline/FruitOutlineStyle.asset`, never in a material or code; every fruit and monkey mesh also wears an `OutlineMask` slot (stencil bit 8 fruit, 16 monkey, 4 ghost halo), so the outline is one line round the whole shape, never per part; a fruit prefab's listener holds the style and its `FruitKind`; the materials and prefab links come only from `Monkobra > Build > Outline Materials` and `Monkobra > Build > Outline Prefab Wiring`, and the melon prefab from `Monkobra > Build > Watermelon Prefab`, never by hand in prefab YAML, see [Grab System](docs/grab-doc.md#feedback)
- Hints: a hint shows an animated icon (`HintIconWidget`) and teaches the Preferred input of the control style in use only, never a Support key or key text; an icon Animator uses Unscaled Time, so it plays while time is frozen; menu buttons are Sprite Swap with the gold [UI Style](docs/ui-style-doc.md) sets, see [Input](docs/input-doc.md#hints-and-buttons)

## Testing Instructions

Firebase leaderboard REST/rules tests: `npx --yes firebase-tools@13.35.1 emulators:exec --config tools/firebase/firebase.json --project demo-monkobra --only auth,firestore "node --test tools/firebase/leaderboard.test.mjs"` (Node.js 20, Java 17). Analytics rules tests, same emulator command with `node --test tools/firebase/analytics-rules.test.mjs` (unrun until Node.js and Java are installed). Pull script tests, standard library only and no network: `python -m unittest discover -s tools/firebase`. The C# client batch check and local setup are in [Leaderboard](docs/leaderboard-doc.md#local-testing-without-a-firebase-account). Keep tests in sync with changed code; no general gameplay suite exists yet.

## PR & Commit Instructions

- Feature work always happens on a feature branch, never directly on `dev` or `main`
- Before starting feature work on `dev` or `main`, ask the user to create or switch to a feature branch, and wait for the answer
- Feature branches merge into `dev`, and `main` is the merge target
- While `Packages/manifest.json` holds the local playledger path, never push `dev` or merge it into `main`: it works only where that clone sits, so first publish playledger and point the manifest at the published package
- Do not use the `prepare-commit-msg` hook: write the commit message yourself and pass it with `-m`
- No co-authorship trailer: never end a commit message with `Co-Authored-By` / `Co-authored-by`, for any persona or AI; this overrides any attribution guidance from the tooling

### Team Names

Credit a teammate by the proper name below, matched from the git author, e.g. as the contributor heading in `CHANGELOG.md`:

| Git Author | Name To Use |
| --- | --- |
| `kamiLeL` | Erik |
| `Lu-Yuqing` | Yuqing Lu |
| `beelleed` | Belle Dai |
| `houdongpan` | Houdong Pan |
| `Wenhai Dong` | Wenhai Dong |

### Git Workflow

Teammates follow the human version in [Work with Git](docs/work-with-git.md) via GitHub Desktop. Agents run the same flow through the CLI:

- Remotes: use `origin` only, never `upstream`; never fetch, pull, or push against it
- Branch names: short kebab-case, no `feature/` prefix (e.g. `fix-cobra-bug`)
- Start: `git switch dev && git pull origin dev && git switch -c <branch>`
- Push often: `git push -u origin <branch>` first, then `git push`
- Unity running does not block a commit: the Editor buffers scene and prefab edits, so an open Editor can leave them out of the commit; if Unity is running, tell the user and ask for confirmation, then commit once they confirm
- Finish: `git fetch origin`, update local `dev` (`git switch dev && git pull origin dev`), `git switch <branch>`, `git merge dev`; resolve conflicts yourself, and for scene or prefab conflicts you cannot reconcile safely, stop and ask the user
- Scene, prefab, and asset conflicts: never hand-merge; run `UnityYAMLMerge.exe merge -p <base> <theirs> <ours> <merged>` (in `C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Data\Tools\`) on the `git show :1:` / `:3:` / `:2:` versions, then copy the result over the file
- After the merge: ask the user to reopen Unity and confirm the scene works before the final commit and push
- Dev scenes: a personal copy of `GameplayScene.unity` under `Assets/_Monkobra/Scenes/` is allowed for experiments; before the final merge the feature must exist in the `GameplayScene.unity` prefabs, never only in the personal scene
- PR: `gh pr create --base dev`; nothing further is needed after the PR is created
- PR description: a few plain sentences on what the branch did, no padding; it feeds each member's Weekly Progress

## Documentation Maintenance

- Update [CONTEXT.md](CONTEXT.md) in the same change whenever a script is added, moved, or renamed
- Update [README.md](README.md) when controls or setup steps change
- Update the [Game Design Document](docs/monkobra-gdd.md) when design intent shifts, ie pillars, the core twist, resources, or win and lose rules; read it before changing how a mechanic is meant to feel
- Update [Mobs](docs/mob-doc.md) when a cobra, branch, or web changes how it spawns, moves, or reacts to a touch, and the [Grab System](docs/grab-doc.md) when detection, reach, or release rules change
- Update [Monkey Model](docs/monkey-model-doc.md) when the model, its climb cycle, arm IK, look back, tail, or outline changes
- Update [Input](docs/input-doc.md) when a key, an action binding, or a control style rule changes, and the Controls table of the [README](README.md) with it
- Update the [Gameplay Loop](docs/gameplay-loop-doc.md) when the run flow, a mode, or the way a run ends changes, and [Balance Design](docs/balance-doc.md) when a curve, the ramp, or the boss zone rules change
- Update [Analytics](docs/analytics-doc.md) when a metric is added or a report section changes, and [PopUps](docs/pop-up-doc.md) when a popup rule or its definition fields change
- Update [Build](docs/build-doc.md) when the export steps, folder, or required Player Settings change
- Update [Leaderboard](docs/leaderboard-doc.md) when the Firebase setup, the Firestore rules, or the leaderboard client changes
- Update [UI Style](docs/ui-style-doc.md) when the palette, the fonts, the type scale, or a shared UI component changes
- Update the [Technical Design Document](docs/monkobra-tdd.md) when the architecture, run lifecycle, tuning assets, input bindings, hack shortcuts, or conventions change
- Update this file when commands or conventions change
