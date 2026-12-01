# Monkobra DEVLOG

## 02026-11-30 (Week 15): Release `1.0.0`

The week closed with `1.0.0` on 02026-11-29, after `1.0.0-beta.5` on 02026-11-24. Two sources drove it: many live falling cobras slowed the game, & the team notes logged in the changelog after `1.0.0-beta.5`. Reading the code found 7 causes of the slowdown, CPU-bound; a benchmark built this week then measured each fix against the old commit.

Findings, falling cobra performance:

- CPU Tube Rebuild: 1,632 body vertices rebuilt in C# every frame a cobra moved, w/ about 3,300 native `Slerp` calls (about 94% no-ops), 20 full-array neck copies & a legacy mesh upload
- Head Scan: `FitHeadToBark` re-scanned all 41,046 head vertices on almost every call
- Trail Spiral: `AdvanceSwimTrail` took `ceil(frameTime × 120)` samples a frame (up to 64) × 4 clearance passes, so each snake cost more as the frame rate fell
- Fixed Smoothing: `FairSpineCorners` always ran 64 passes, never stopping early
- Physics Spiral: Maximum Allowed Timestep 0.333 s allowed up to 16 FixedUpdates in a slow frame
- Dormant Gate: `Renderer.isVisible` counts shadow maps & the Scene view, so off screen sleeping snakes kept rebuilding
- Trigger Tests: the monkey & the cobra were both on `Default`, so a cobra's trigger tested the trunk, branches & fruit

Our fixes, falling cobra performance:

- CPU Tube Rebuild → Skinned Body: the tube is baked in the Editor (`Monkobra > Build Falling Cobra Body`) into a `SkinnedMeshRenderer` w/ 1 bone per ring (96). The spine only sets bone poses & the engine skins it; the shader takes the belly paint from the trunk axis, `uv.y` & per-renderer branch values, since the per-vertex belly direction is gone. Initially 2-bone weights; changed to 1 bone per vertex at full weight, because the old tube was rigid per ring, so it matches exactly. The blend weight stays a constant at 0
- Dormant Gate → Culling Group: 1 shared `CullingGroup` (gameplay camera, the monkey as distance reference, 1 band at the old gate) replaces `isVisible`. Shadows stay on
- Head Scan → Support Points: the head template keeps the extreme vertex of 512 directions, 188 unique points, worst depth error 0.004 u
- Trail Spiral → Capped Work: 4 samples a frame & 2 clearance passes, both in `FallingCobraConfig`
- Fixed Smoothing → Early Stop: smoothing stops once no ring moves farther than `spineFairToleranceU`. Initially 0.0005 u, which cut `FairSpineCorners` only 9%; changed to 0.002 u (under 1% of the body radius), which cut it 45%
- Physics Spiral → Timestep 0.1 s
- Trigger Tests → Layers: `Player` & `FallingCobra`; the collision matrix lets the cobra meet `Player` only, & the head sweep follows the matrix

How we measured:

- Harness: a dev-build-only `FallingCobraBenchmark` (`-fallingCobraBenchmark <folder>`) loads the gameplay scene, holds the monkey beside the cobras, times the `FallingCobra.*` profiler markers & physics with `ProfilerRecorder` (no Profiler window), then writes JSON & screenshots. Frames that spawned a cobra are left out
- Protocol: 3 s warm-up, 12 s recorded, fixed seed, 3 runs per side. Initially 300 frames; changed to game time, since at 4 ms a frame 420 frames end before a snake's 2.5 s warning, so no snake ever struck (0 hits)
- Baseline: the old commit `85f33f7` built in a temporary worktree w/ the same harness copied in, so both sides ran the same protocol & scene
- GPU: Unity picked the integrated GPU by default; `-force-device-index 1` put it on the RX 7900 XTX, checked in the player log & Windows GPU counters (431 MB on the dGPU, 2 MB on the iGPU)
- Check: a hit must land from the same monkey part as before; 6 hits per run, all from `Entities/_Monkey`, on both sides
- Limits: the placement rules (4 u separation, real branches) keep only about 3 cobras live near the monkey, not the 12 the harness asks for (about 1.5 perched, 1.3 warning & 0.25 falling). GPU skinning cost is not measured, & the trail spiral never shows at about 240 fps
- Raw JSON, logs & screenshots of every run stay outside the repository, in `benchmark/` next to it

Results, ms per frame, mean of 3 runs:

| Metric | Before | After | Change |
| --- | --- | --- | --- |
| Whole frame, main thread | 8.44 | 4.22 | -50% |
| Cobra `LateUpdate` | 5.26 | 1.16 | -78% |
| Tube mesh build → bone pose | 2.72 | 0.11 | -96% |
| `PlaceNeckSpine` | 1.15 | 0.68 | -41% |
| `FairSpineCorners` | 1.05 | 0.58 | -45% |
| `RoundNeckSurface` | 0.94 | 0.00 | -100% |
| `AdvanceSwimTrail` | 0.27 | 0.00 | -98% |
| `Physics.Simulate` | 0.08 | 0.04 | -47% |

```mermaid
xychart-beta
    title "Before: ms per frame"
    x-axis ["Frame", "LateUpdate", "Tube", "PlaceNeck", "Fair", "RoundNeck", "Trail"]
    y-axis "ms" 0 --> 9
    bar [8.44, 5.26, 2.72, 1.15, 1.05, 0.94, 0.27]
```

```mermaid
xychart-beta
    title "After: ms per frame"
    x-axis ["Frame", "LateUpdate", "Pose", "PlaceNeck", "Fair", "RoundNeck", "Trail"]
    y-axis "ms" 0 --> 9
    bar [4.22, 1.16, 0.11, 0.68, 0.58, 0.00, 0.00]
```

The team notes logged in the changelog after `1.0.0-beta.5` (02026-11-24 to 02026-11-28) held:

- Falling Monkey Animation (Bug): a knocked-down monkey needed its own animation
- Cobra Camera (Bug): the cobra alert camera should slow down & show more of the snake
- Outline Uniformity (Bug): outlines differed across the monkey & the food
- Tutorial Zone Bananas (Fixme): the banana amount in the starting zone
- Spider Encounter (Bug): the Spider King web encounter should be forced
- Boss Points (Todo): boss fights gave no points
- Boss Polish (Fixme): the first watermelon lesson should be popup like; the Cobra King win should be a popup, not a screen; the intro comic should skip by a long press w/ a symbol; hack keys needed regrouping, w/ 1 key to unlock Hardcore; the Golden Crown indicator should be a crown symbol after the stamina bar

Our fixes:

- Falling Monkey Animation → Sliding Limbs: a knocked-down monkey no longer cycles its limbs while sliding
- Cobra Camera → Slower Cobra Start: a scripted camera journey to the cobra, which is held still while shown, then boosts into the climb; cut aways return the UI the moment they end
- Outline Uniformity → 1 Outline Asset: 3 tiers for fruit & monkey in `FruitOutlineStyle`, w/ a see-through halo for fruit hidden behind the trunk
- Tutorial Zone Bananas → Fewer Starting Bananas: the starting zone grows fewer, & no fruit hangs below the start
- Spider Encounter → Spider King Web Intro: once per Normal Play run, the king drops in & traps the monkey in a web, w/ a camera shot & tutorial popups for parry, melon throw, dash & web escape
- Boss Points → Boss Points: 1000 for the Cobra King & 2000 for the Spider King, & points for crown hits, spider hits & tail parries
- Boss Polish → Win Popup: a held popup over the live scene replaces the reward panel; hold confirm 1 s to skip the intro comic; F4 locks or unlocks Hardcore; the gold crown mark follows the stamina bar; hack keys regrouped. Initially the first fight began w/ free armor; changed so the golden watermelon is the only source & the armor is a golden crown

Also this week:

- Hardcore Mode: Endless Mode renamed; each repeat of a king is a Loop & 1 Loop number drives boss difficulty; Loop 1 plays as that king's first Normal Play fight; 3 hearts per boss fight, armor first; no revive; score x1.5; each boss win offers a choice of 2 boons; reaching the Spider King's fight in Normal Play unlocks it, w/ a one-time "NEW MODE!" guide; 22 achievements
- Boss Presentation: intro cut scenes, 1 attack sign per boss attack shown 3 times a session, see-through textured danger indicators, boss name & loss numbers on the HUD
- Tutorials & Cut Scenes: `TutorialSkipManager` shows each once a session; a dev checkbox skips all in the Editor & development builds; 2 boss dev scenes replace hack keys 1 & 2
- Trunk Scatter: branches, webs, rough bark & falling cobras placed evenly from a run seed, different every run
- Structure: `u3d` refactor (11 scripts renamed to role suffixes), cobras, bosses & boss HUDs read Config assets, 1 `GameController` prefab per scene w/ `RunController` split off
- Tooling: 3 Editor menus, each also callable in batch mode: `Set Up Falling Cobra Layers`, `Build Falling Cobra Body` & `Run Falling Cobra Benchmark`; `Set Up Falling Cobra Layers` is gone once its settings were saved
- Docs: the Mobs doc gained a Performance section; the TDD, CONTEXT & AGENTS follow, w/ the rule that the layers & the body are set only through their menus
- Credits: Wenhai Dong's fewer bananas, boons, Hardcore guide & achievements; Yuqing Lu's boss points; Houdong Pan's Spider King sound cues, cobra alert cut away & fixes; per person per week in `weekly-progress-by-person.md`

Not addressed yet:

- `Spine` still costs 1.14 ms a frame (`PlaceNeckSpine` 0.68, `FairSpineCorners` 0.58), & some frames still run 4 to 5 snakes through it at once
- Hack key 5's cobra never attaches to a branch, so by the code it stays hidden & never wakes; the benchmark perches cobras through the spawner instead
- For review: the neck outline is a touch less smooth now that the per-vertex neck rounding is gone, & the belly may sink up to 0.024 u into the bark. The `RoundedNeck*` config values are unused
- The 12 live cobras the plan aimed for: the placement rules would have to loosen
- Still open at `1.0.0`: the leaderboard bug (quiet tier in the changelog notes), the web build hiss clip (length read before load, WebGL halts), the F3 hack key label (says speed x3, the buff is x5), tutorials for both bosses, & the ramping during normal play

![Warning snake before, head & neck close up](./devlog-assets/wk15-cobra-warning-close-before.png)
*Before: CPU tube; hooded head, collar, belly paint & coil*

![Warning snake after, head & neck close up](./devlog-assets/wk15-cobra-warning-close-after.png)
*After: skinned body; same head, collar & paint, the neck outline a touch less smooth on its left edge*

![Select Mode menu with Hardcore Mode](./devlog-assets/wk15-hardcore-mode-menu.png)
*Select Mode: the Hardcore Mode button wears a NEW! tag, & the Achievements button, top right, carries a red dot*

![Boss intro cut scene, start](./devlog-assets/wk15-boss-intro-start.png)
*Boss intro, start: cinema bars top & bottom, the HUD hidden, the boss coiled on the trunk above the monkey*

![Boss intro cut scene, end](./devlog-assets/wk15-boss-intro-end.png)
*Boss intro, end: the boss name over the scene, the health bar & hearts back, a tutorial popup on how to throw a melon*

![Falling snake before](./devlog-assets/wk15-cobra-falling-before.png)
*Before: a cobra 0.5 s into its fall, uncoiling off its branch, w/ the monkey below*

![Falling snake after](./devlog-assets/wk15-cobra-falling-after.png)
*After: the same moment of the fall, shape & paint matching; the heads turn a little differently since each run shoots another instant of the head turn*

## 02026-11-23 (Week 14): Beta Release `1.0.0-beta.4`

No playtest or survey notes reached the record after the Week 13 beta, so this entry follows the changelogs of `1.0.0-beta.2` to `1.0.0-beta.5`, 02026-11-10 to 02026-11-23. `1.0.0-beta.5` shipped on 02026-11-24, so its items are marked.

Features:

- Touch Screen Play (`beta.3`): the first touch switches to touch mode & a real key press switches back; a joystick bottom left moves the monkey & the rest of the screen is the Space key; phones & tablets start in touch mode, so the first tap counts; a pause button, top right
- Hints by Control Style (`beta.3`): animated icons replace key names, 1 per control style; hints teach the Preferred input only; E & Enter join Space on every confirm
- Cobra Chase Feel (`beta.2`): a green vignette grows as the Great Cobra closes in, & its speed scales w/ the gap, so a far behind cobra runs faster & a close one slower
- Spider King (`beta.4`): the second boss at 1000 u, killed by thrown melons in 3 stages, every attack telegraphed; a double tap parry turns a gold attack into slow motion; armor that a pair of golden melons restores; Silk Gloves on a win; its marker shows a spider on a red beating plate
- 3 Stage Ramp (`beta.4`): 1 stage per boss; Endless opens at the final stage; hazard & cobra curves re-keyed to 0~3
- Boss Rush Endless (`beta.5`): the Cobra King & the Spider King take turns every 300 u, each fight harder than the last of its king; the Spider King gets 15 health, a slower crawl & longer rests
- UI Style (`beta.4`): Baloo 2, a palette, `MenuButton` & `IconButton` prefabs & keycap key icons from the team logo, applied to the title, level selection, HUD, pause & lose screens & the boss panels; accent fonts stay on scores & a few labels
- Loading Page (`beta.4`): a cobra eats a row of dots on real download progress, then the title picture; a team logo screen opens the page
- Look & Sound: the skinned Mr. Mo monkey w/ a procedural climb & arm IK, a ukulele & djembe loop (`beta.4`); cartoon snakes w/ a proximity hiss (`beta.4`); a cartoon tree, a jungle backdrop that changes w/ height & synthesized sound effects (`beta.5`)
- Intro Comic (`beta.5`): 5 captioned motion panels between the title & level selection, shown once per launch & skippable
- Leaderboard (`beta.5`): an optional Firebase top ten w/ per-mode personal bests, anonymous players & editable nicknames
- Project Structure: 1 gameplay scene w/ the run mode passed on load, 1 prefab per entity, god classes split by role & scripts renamed to the `u3d` role suffixes (`beta.5`), so parallel work lands in different files
- Analytics: the Spider King fight is recorded, & the mock session plays one

Fixes:

- Far Side Fruit: the guaranteed first coconut & pineapple grew on the far side of the trunk → they grow on the monkey's side
- Tail & Hand Webs: a web caught the monkey's tail & hands → it catches only the root capsule, inside a round zone fitted to the web
- Branchless Cobras: a falling cobra hung w/o a branch after the Cobra King fight → it switches off once its branch is gone

Not addressed yet: the team notes logged after `1.0.0-beta.5`, taken up in Week 15

![Spider King fight](./devlog-assets/wk14-spider-king-fight.png)
*Spider King: a web bullet flies at the monkey along its red path, melons hang on the branches to grab & throw, the king crawls at the right edge, & the boss health & the monkey's hearts replace the stamina bar*

![Touch controls](./devlog-assets/wk14-touch-controls.png)
*Touch mode: the joystick bottom left moves the monkey, the pause button sits top right, & the rest of the screen is the Space key*

![Redrawn title screen](./devlog-assets/wk14-ui-style-title.png)
*Title: the team logo style w/ the monkey & the cobra in the name, & the cobra chasing the monkey along a branch*

## Week 13: Beta `1.0.0-beta`

This week closes out the findings still open from the 2026-11-03 in-class pod playtest & the Alpha survey:

- Stages Blur Together: found the levels or stages hard to tell apart, & fruit placement looked random
- No Reason to Choose: asked for strategic reasons to pick when to collect a banana, pineapple, or coconut
- Unclear Goal: survey respondents & playtesters took the goal to be reaching the top, or simply climbing
- Mouse Reflex: playtesters kept reaching for the mouse, even clicking bananas

Our fixes:

- Unclear Goal → Levels & a Goal: the game opens on a Title screen, then a Level Select (Normal Play, Endless Mode, Back). Endless Mode stays locked until the Cobra King is beaten, so beating the boss is the goal of a Normal run, & winning opens a new mode. Initially a single gameplay scene; changed to 4 scenes
- Unclear Goal → Endless Mode: the endless climb is now its own mode, starting at the tree base in the post-boss state, gold armor worn & difficulty already high, then ramping on
- Random Fruit → Fruit by Design: empty, banana, coconut & pineapple branches are separate prefabs, each w/ its own chance curve, & the first pineapple & first coconut always grow at a fixed height, so every player meets them. Initially 1 branch rolled, then a fruit picked, which read as random; changed so each fruit has its own place in the climb
- Stages Blur Together → Boss Zone: a bare stretch of trunk below the Cobra King marks the final stage. Initially the fight cleared hazards around itself; changed to a zone the generators skip
- Mouse Reflex → Pause & Lose Menus: Resume, Restart & Exit to Title, picked by W S, mouse hover, Space or click. Initially single-key prompts (R to restart); changed to menus that also take the mouse
- No Reason to Choose → Falling Cobra & Branches: a falling cobra now lands on & stops against branches, so staying under a branch is a choice that shields the monkey

Also this week:

- Analytics Per Launch: 1 session file per launch across scene loads, every run tagged Full or Endless, ready for the next pod playtest

![Title screen](devlog-assets/wk13-title-screen.png)
*Title screen: any key or click opens Level Select*

![Level Select screen](devlog-assets/wk13-level-select.png)
*Level Select: Normal Play, Endless Mode (greyed out until the Cobra King is beaten), Back*

![Pause menu](devlog-assets/wk13-pause-menu.png)
*Pause menu: Resume, Restart & Exit to Title*

![Endless Mode start](devlog-assets/wk13-endless-mode.png)
*Endless Mode: the run starts in gold armor w/ post-boss difficulty*














## Week 12

The 2026-11-03 in-class pod playtest of the class playtest build turned up:

- Grab Timing: players could not tell how long to hold Space, held too long so the hand moved past the banana, & found the arm's maximum reach only late; the Alpha survey flagged the grab as its top issue too
- Misread Hazards: the falling snake read as a 2nd chasing enemy, not an obstacle, & the blue patches were not recognized at all
- Unknown Fruit: players did not know what each fruit does, eg whether the pineapple gives a special ability
- Unseen Safe Start: a player did not realize the starting area was safe & that the cobra would not chase them there
- Misread Stamina: a player took the game for a Temple Run, w/ bananas as collectibles & stamina simply draining over time
- make stages recognizable, since fruit placement looks random, & give players strategic reasons to choose a fruit

Still open from the Alpha survey: dizziness & nausea from the camera, & an unclear goal.

Our fixes:

- Grab Timing → Grab Popups: the first banana, pineapple & coconut each raise a held popup naming the fruit, "Hold SPACE BAR, then release to grab", w/ a line pointing at it. Initially a small keycap on the fruit; changed to a popup players cannot miss
- Grab Timing → Larger Grab Zone: the fruit branch grab zone is bigger, so reach is easier to judge & overshooting less costly
- Unknown Fruit & Unseen Safe Start → PopUp System: every center message (coconut, cobra warnings, low stamina, web, first fruit grabs) shares 1 look & 1 manager w/ priority & queue, so no hint is drawn over or lost. Initially each widget drew its own text
- Misread Hazards → Rough Bark: broad, raised patches that slow the monkey in every direction, always leaving a way round. Initially blue slippery bark that slid the monkey down, which players did not recognize; changed to rough terrain w/ painted bark textures that reads as part of the tree
- Misread Hazards → 1 Chaser Only: the cobra alert shot fires only when the Great Cobra starts chasing, & no longer on falling snake hits, so the falling snake reads as an obstacle
- Stages by Height: difficulty runs 0 at the starting zone exit to 1 at the boss fight & keeps rising after it; each hazard & fruit first appears at its own height: rough bark, pineapple, falling cobra, coconut, web, so the climb has recognizable stages
- Trunk Height Markers: the climbed height in m beside the trunk every 50 u, on both sides; a marker pulses the first time the monkey passes it, so progress is seen on the tree itself. Initially a HUD Height label; changed to markers, so the label was removed
- Unclear Goal → Cobra King Boss Fight: a goal at the top of the climb. The king coils round the tree top & alternates rests w/ bite, tail sweep, minion waves & head butt attacks; bananas grabbed there are also thrown at its crown. A win shatters the king & leaves a Golden Armor that absorbs 1 cobra catch; a loss offers a revive after a mock ad
- Survey Dizziness → Camera Redesign: every camera follows a yaw-only anchor, so strafing no longer spins the world. The climb view looks up, a grab shifts the aim instead of cutting, & a shot director runs coconut, cobra alert & pineapple leap shots without rapid cuts. Initially side cameras that cut on every grab & a view that spun & juddered
- Misread Stamina → Progress Bar Redraw: monkey & cobra faces & a distance readout w/ a bracket between them, the cobra gap in m like the markers, so the chase, not a timer, reads as the threat

Also this week:

- Behind the Scenes: 1 balance asset split into player, world & cobra configs; real banana model & tree bark texture; analytics now tracks leaps, rough bark, freezes, pauses & boss events, w/ a dev-only download button on the lose screen

Not addressed yet: more stamina for climbing & a 1 s delay before the cobra starts, both suggested by a player

![Cobra King boss fight](devlog-assets/wk12-boss-fight1.png)

![Cobra King boss fight](devlog-assets/wk12-boss-fight2.png)
*Cobra King: danger zones warn of the next attack while the monkey throws bananas at the crown*

![Rough bark patch](devlog-assets/wk12-rough-bark.png)
*Rough bark: a raised patch slows the monkey; the dry bark round it stays open*

![Height markers and progress bar](devlog-assets/wk12-height-markers.png)
*Height markers on both trunk edges, & the redrawn progress bar w/ the cobra gap in m*

![Coconut track shot](devlog-assets/wk12-camera-shot.png)
*Camera shot: the view follows a thrown coconut down to the cobra*














## Week 11

The 2026-10-27 in-class pod playtest of `1.0.0-alpha.2` turned up:

- Skipped Tutorial: a player kept climbing w/o any reason to collect bananas in the tutorial area, & left it before learning to grab
- Misread Stamina: a player assumed an empty stamina bar meant death
- Repeat Hit Bug: staying near a banana after a falling snake hit caused repeated hits & continuous falling
- Hazard Pile-Up: a player died when falling snakes & webs came together
- No Goal, Bored Middle: players took the goal to be simply climbing, & seemed bored in the middle & later stages
- Suggestion: a flyover introduction

It confirmed last week's Alpha survey, which asked for clearer grabbing, more power-ups & more benefit from collecting fruit.

Our fixes:

- Skipped Tutorial → Starting Zone Rework: the level opens at 30% stamina, so bananas matter from the first second, w/ softer exhaustion & a higher exit, so there is room to learn the grab. When the monkey leaves, the Great Cobra bursts out w/ "Run! The Great Cobra is chasing you!". Initially the cobra crept up quietly; changed so the start of the chase is felt
- Misread Stamina → Fruit Fly: a grabbed banana flies to the stamina bar & refills it on landing, showing what bananas are for
- Repeat Hit Bug → Falling Cobra Hits Once: after dropping the monkey, the snake switches itself off, so it never strikes twice
- Bored Middle & Survey Power-Ups → Pineapple: grabbing one raises both hands & pulls the monkey up a set height, hazards off during the leap, a new beat for the middle of the climb
- Bored Middle & Survey Power-Ups → Coconut: a rare fruit kept, not eaten; a double-tap throws it down to freeze the Great Cobra for a while, w/ a count, freeze timer & light blue cobra. Initially an instant freeze on the tap; changed to a thrown coconut that freezes on impact
- No Goal → Leaderboard: the lose screen ranks the run against 9 simulated rivals, fixed for the whole playtest, giving a score to beat
- Survey Grab Issues → Closest Fruit: the arm reaches for the fruit closest to the monkey, not the newest in range, so a grab goes where the player expects
- Bored Middle → Slippery Bark: wet patches that made the monkey slide down & lose grip, a new hazard for the middle of the climb

Also this week:

- Climb Feel: climb speed builds up the longer a key is held
- Fruit Models: banana, coconut & pineapple from a free fruit pack replace placeholder shapes
- Pause: Esc or P freezes the run, R restarts
- Scene as Prefabs: `Lv1Scene` split into nested prefabs, & every script renamed to house role suffixes, so teammates edit different files

Taken up in Week 12: the hazard pile-up, by spacing each hazard's first appearance by height. Not built yet: the flyover introduction

![Great Cobra frozen by a coconut](devlog-assets/wk11-cobra-frozen.png)
*Coconut: the frozen Great Cobra turns light blue below the monkey, under a "Cobra frozen for 10s!" popup, while the freeze bar counts down*

![Pineapple leap up the trunk](devlog-assets/wk11-pineapple-leap.png)
*Pineapple leap: both arms stretch straight up as the monkey is pulled past the 50 m markers*

![Lose screen leaderboard](devlog-assets/wk11-leaderboard.png)
*Leaderboard: the run's rank among 9 simulated rivals*














## Week 10

The Alpha survey (*Peel Five - Alpha Prototype Feedback*) received 11 responses:

- Mixed Onboarding: 4 rated the game somewhat or very easy to learn, 4 somewhat difficult, & 3 neutral
- Banana Grab: the most recurring issue; respondents were unsure how to extend the arm, struggled to collect bananas, & asked for clearer instructions & feedback
- Motion Sickness: 4 reported dizziness or nausea from camera movement, shaking, or the transitions between climbing & grabbing
- Uneven Difficulty: some found the cobra too fast or hard to escape, while another felt difficulty rose too slowly
- Unclear Goal: some described the objective as reaching the top, so the endless climb was not consistently understood
- Liked: the stretching-arm mechanic, the climbing concept, & the tension of escaping spider webs
- Requested: more power-ups & more benefits from collecting fruit

These findings point to clearer grab tutorialization, better camera comfort, clearer communication of the objective, & further testing of difficulty progression.

![Alpha survey issues by respondent](devlog-assets/wk10-alpha-survey-rainbow-sheet.png)
*Rainbow sheet: each row an issue, each column a respondent (P1 to P11); banana grab interaction & camera motion sickness are the widest rows*

Also this week:

- Analytics Docs: the session report & every recorded metric documented, so teammates can read playtest results without the code
















## Week 9: Alpha `1.0.0-alpha`

A first simple playtest of the web build turned up 2 issues:

- Cropped View: on a high-resolution web canvas, players did not realize they saw only a zoomed part of the game. The 1920x1080 canvas overflowed smaller laptop screens, so the edges, & some UI, were cut off
- Rushed Player: the Great Cobra climbed from the first second & chased the player, who did not realize it & could not learn the banana grab system, despite some tries

Our fixes:

- Fixed Resolution: web builds lock to 1280x720 w/ a UI that scales to it. A scaling canvas & a `FitWindow` WebGL template keep 16:9 & fit any browser window, so the whole game shows the same on Mac Retina, 4K & Windows
- Starting Zone: a safe zone at the foot of the tree, so the player is not rushed up. The Great Cobra holds its height & bananas and branches are plentiful, so the player can try, explore & learn to move & grab; once the monkey climbs out, the cobra starts to climb & difficulty ramps from 0
- Start Screen Controls: the start screen shows which key does what, so players need not guess. A drawn keyboard (WASD cluster & wide Space key) is captioned `Move`, `Grab Banana` & `Hold to reach, release to grab`, w/ a bundled font so it renders in WebGL
- Camera Shake & Effects: added so hits & low stamina are felt, not only read off the bar. A Cinemachine impulse shake (light for a branch hit, heavier for a falling cobra), plus a vignette & zoom-out pulse on a move attempt at low stamina, lighter while low & stronger once empty. Tuning lives in one `CameraEfxConfig` asset

![Fixed 16:9 game view inside a taller browser window](devlog-assets/wk9-fixed-resolution.png)
*Fixed resolution: in a tall browser window the web build keeps its 16:9 frame & fills the rest with black bars, so nothing is cropped; a Fullscreen button sits at bottom right*

![Starting zone crowded with bananas and branches](devlog-assets/wk9-starting-zone.png)
*Starting zone: Score & Height read 0 & branches carry bananas all round the monkey, so the player can practice moving & grabbing before the Great Cobra starts to climb. The banana at top left has the white outline of a grabbable fruit*

![Start screen showing the key bindings](devlog-assets/wk9-start-screen.png)
*Start screen: a drawn keyboard shows WASD to move & Space to grab a banana (hold to reach, release to grab), with a "Press Space to Start" prompt over the dimmed scene*

![Camera vignette with a spider web beside the monkey](devlog-assets/wk9-camera-efx.png)
*Camera effect: a heavy vignette closes in at height 198 while the stamina bar is nearly empty, the cool-down pulse from a move attempt at low stamina*













## Week 8: Pre-Alpha `0.9.0`

- Endless Tree & Difficulty: lowest segment recycles over the top, so a run never ends; climb height maps to 0~1 difficulty driving all hazard chances. Initially fixed stack w/ linear branch count; changed to one shared curve in `GameBalanceConfig`
- Spider Web Trap: web holds the monkey, mash Space to break free. Initially placed once at start on fixed heights; changed to per-segment rolls to fit the recycled tree
- Falling Cobra: dormant until the monkey is near, then drops while sliding round the trunk toward it. Initially timer-unlocked & lethal; changed to per-segment rolls & a stun-and-drop hit
- Great Cobra & Stamina: cobra coils round the trunk, any contact kills. Initially empty stamina ended the run; changed to slow upward climb only, w/ progress bar tracking the cobra by height gap
- Fruit Outlines: 2 tiers, reachable & grabbable. Initially one outline, unclear whether a release would grab; changed to 2 materials matching the Grab System release check
- Run Analytics: per-session markdown report w/ death causes, per-run charts, height & stamina curves; F10 generates a mock session. Initially an event log appended at game over; changed to rewrite on every save plus 10 s autosave

![Endless climb with a web high above](devlog-assets/wk8%20Screenshot%202026-10-12%20165020.png)
*HUD: score and height (high point) top left, stamina bar bottom left, progress bar right showing the player's height relative to the great cobra. The run is infinite: the tree recycles its segments, so there is no summit*

![Monkey trapped in a spider web](devlog-assets/wk8%20Screenshot%202026-10-12%20165035.png)
*Spider web trap: the monkey is held on contact, with a prompt and escape bar to mash Space*

![Banana outlined on a branch](devlog-assets/wk8%20Screenshot%202026-10-12%20165048.png)
*Fruit outline: reachable fruit (inside the detection zone) gets a weaker outline; grabbable fruit (under the hand, so a release grabs it) gets a stronger one*

![Falling cobra above the monkey](devlog-assets/wk8%20Screenshot%202026-10-12%20165130.png)
*Falling cobra hanging dormant above the monkey, green while asleep*

![Falling cobra turned red](devlog-assets/wk8%20Screenshot%202026-10-12%20165246.png)
*Falling cobra awake: it turns red as a warning, then drops while sliding round the trunk toward the monkey*
