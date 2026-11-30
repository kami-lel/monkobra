# Monkobra Mobs

Everything in the level that can hurt, hold, or hinder the monkey: the cobra, the falling cobra, tree branches, and spider webs. Design intent is in the [Game Design Document](monkobra-gdd.md), the wider system map in the [Technical Design Document](monkobra-tdd.md), and the banana side of the branch in the [Grab System](grab-doc.md).

## What Happens When the Monkey Touches a Mob

| Mob | Touch | Result for the monkey | Run ends |
| --- | --- | --- | --- |
| Cobra | any solid part of the monkey meets any segment | `RunController.LoseGame()` fires | ✔️ |
| Falling Cobra | any part of the monkey (branch sensor, body, tail, hand) meets its hit capsule | camera shake, stun, drop (same as a branch) | ❌ |
| Branch | the monkey's branch sensor meets a `Branch`-tagged collider | camera shake, stun, drop | ❌ |
| Spider Web | the monkey's root body capsule touches the web's round catch zone | body frozen, grab disabled, until the escape bar fills | ❌ |

Stamina is never charged for a mob hit. The cost of a branch, falling cobra, or web is lost height and lost time, which the cobra turns into lost distance.

### During a Pineapple Leap

While `RunController.IsLeaping` is set, from the grab to the end of the landing grace ([Grab System](grab-doc.md#pineapple-leap)), no mob touches the monkey. Each checks the flag itself, before any of its effects:

- Branch: `HitBranchSensor` reports no hit, so no stun, shake, surge, or analytics stamp
- Falling Cobra: `TryHit` returns without spending the snake's hit, and a dormant snake does not wake
- Spider Web: `SpiderWebTrap` neither catches nor raises `Encountered`
- Cobra: `CobraSensor` ignores contact

Rough bark refuses a slowdown for the same span. The arms have collisions off while the hands are up and the body is pulled, so they catch on nothing.

## How Touches Are Detected

Mobs and the monkey find each other with triggers and tags, never with direct references. Each mob decides for itself which monkey colliders count.

- Branch Sensor: `HitBranchSensor` is a trigger on the monkey prefab, reaching past the body, and reports any collider tagged `Branch`
- Cobra Contact: `CobraSensor` counts the monkey's body and tail (any non-trigger collider under the `Player`-tagged root) and its hands (anything under an `ArmController`), and ignores the monkey's trigger volumes, which reach far past the body
- Web Contact: `SpiderWebTrap` counts only the non-trigger root capsule, the collider on the same object as `SpiderWebStruggle`, so the tail capsules and a hand (anything under an `ArmController`) brushing a web are ignored. The box trigger is only the broad phase: the body's nearest point must also lie within `catchRadiusU` (1.8 u, the drawn web) of the hub in the face plane, so the box corners past the strands never catch
- Tags: `Branch` marks branches and the falling cobra's hit capsule, and `Player` marks the monkey root, see the [conventions](monkobra-tdd.md#conventions)
- Layers: the monkey and the falling cobra have their own physics layers, see [Performance](#performance)

## Branch

A branch is one of 4 kinds, each its own prefab and a variant of `Prefabs/Environment/_BranchBase`: `Branch_Empty`, `Branch_Banana`, `Branch_Coconut` and `Branch_Pineapple`. Each holds a `Branch`-tagged collider and the fruit of its kind, if any (`BranchKind`).

### Hit Penalty

1. `HitBranchSensor` sees the `Branch` collider and raises `BranchHit` and `Hit` with a `HitKind` (`Branch` or `FallingCobraController`); `CameraHitShakeFeedback` on the main camera hears `Hit` and fires a light camera shake for a branch, a heavier one for a falling cobra, scaled by `CameraConfig`
2. `MonkeyController` ignores input for the stun time and drops the monkey a set distance at a set speed, then stops dead on the drop target
3. a second hit during the stun is ignored, so overlapping branches cost one drop, not two
4. the stun fall is involuntary, so it drains no movement stamina

The stun duration and drop distance and speed are in `Settings/Player/PlayerBalanceConfig.asset`.

### Placement

`TreeSegmentController` decorates each dynamic trunk segment with branches in its `Start`, after `TreeManager` exists. Placement tuning sits in `BranchFruitPlacementConfig`.

- Count: each of the 4 kinds is its own `TrunkScatter` stream, spaced by that kind's `<kind>BranchDensityCurve` (`WorldBalanceConfig`, expected branches per 10 u of trunk) read at each height's ramped difficulty (`RampedDifficultyManager`); a segment grows the items whose height falls in it, so counts follow the curve evenly with no seam at a segment joint; kinds are placed rarest first (pineapple, coconut, banana, empty), so where two conflict the later yields; why the curves are shaped by difficulty is in [Balance Design](balance-doc.md#location-scatter)
- Position: the item's own height in the world and an angle that spirals round the trunk by the golden angle, at a fixed radius; a spot keeps the minimum separation from every live branch, those of the segments above and below too, else its yaw is retried in golden angle steps up to `maxRetries` (`TrunkScatterConfig`) and then the branch is skipped
- Starting Zone Density: below the exit trigger only banana branches grow, at the single `startingZoneBananaBranchDensity` (`WorldBalanceConfig`, 2 per 10 u, a little more than the 0.6 the curve gives just past the zone), instead of the curves; the empty, coconut and pineapple kinds do not grow there
- Fruit Above The Start: no fruit hangs below the monkey's start y (`RampedDifficultyManager.PlayerGameStartYPosition`), so none is seen below the player at the start; after `Setup` a branch whose fruit's lowest point (`BranchController.FruitBottomY`) is lower is lifted till it is level, or dropped if that leaves its segment, enters the boss zone or crowds the monkey (`TreeSegmentController.KeepFruitAboveStart`); empty branches may still grow below
- Monkey Clearance: before the run is playing (tutorial screen and starting zone) a branch spot within `startingZoneBranchClearRadiusU` (`WorldBalanceConfig`, 0 turns it off) of the monkey is rejected and retried; if no clear spot is found the branch is skipped, so a restart never spawns the monkey into a branch. The monkey is read from `RampedDifficultyManager.PlayerTransform`
- Fruit: the fruit is decided by the prefab, not by a roll on the branch: `BranchController.Setup` shows the fruit its `BranchKind` names (the banana child, or a coconut or pineapple spawned from its `fruitPrefab` on the stem, the banana child then off) or none for an empty branch, and randomizes the stem length and fruit rotation

The branch density curves and the starting zone banana density are in `Settings/Environment/WorldBalanceConfig.asset`; branch radius and separation are in `Settings/Environment/BranchFruitPlacementConfig.asset`, and the spacing jitter, yaw jitter and retries in `Settings/Environment/TrunkScatterConfig.asset`.

## Cobra

The chasing cobra is code-built geometry on one root: `CobraMotor` poses the body, `CobraSensor` handles contact, and a kinematic Rigidbody lets every segment's trigger report to the root.

### Motion

- Path: the head orbits the trunk axis (`pathCenter`) at a fixed radius while climbing, and the body trails it as a corkscrew
- Never Down: the head only climbs, so a monkey that descends runs into the coil instead of pushing it down
- Base Speed: outside a surge the cobra climbs at the monkey's top climb speed (`MonkeyClimbConfig`, wired as `monkeyClimbConfig` on the `CobraMotor`) times `cobraBaseSpeedCurve` (`CobraBalanceConfig`) sampled at the monkey's ramped difficulty, a multiplier from 0 to 2 where 1 is that top speed. It is set against the monkey's real average climb (dodging, grabbing, and resting keep it well under its top speed), so a clean run keeps a lead early and the chase tightens late
- Distance Scale: that multiplier is multiplied again by `cobraDistanceSpeedCurve` (`CobraBalanceConfig`), read at the vertical gap from the coil top up to the monkey (never below 0), so a cobra far behind runs faster and one close behind runs slower, but it never stops. The surge and the exit boost add on top of the final speed
- Zone Exit Boost: when the monkey leaves the starting zone (state becomes Playing) the cobra climbs at its base speed plus `cobraExitBoostSpeedU` for `cobraExitBoostDurationS` (`CobraBalanceConfig`; speed 0 turns it off), eased by `cobraSpeedChangeRateU` like any speed change. A running mistake surge takes precedence over it. `CobraMotor` also raises `ChaseStarted` once, and `ProgressBarWidget` shows `chaseStartText` ("Run! The Great Cobra is chasing you!") with the same center cue as the surge warning
- Mistake Surge: each mistake of the monkey outside the starting zone (a branch or falling cobra hit, counted once per stun, or any web trap; in the zone the cobra holds still, so a mistake there adds nothing and shows no cue) adds `cobraSurgePerMistakeS` of surge time, capped at `cobraMaxSurgeS`, and one stack. While a surge runs the cobra climbs at its base speed plus `cobraSurgeSpeedPerMistakeU` per stack, each stack scaled by its share on `cobraSurgeStackShareCurve` (x: stack number, y: share, so later mistakes can add less), capped at `cobraMaxSurgeSpeedU`, which may pass the monkey's up speed. When the surge time runs out the stacks reset. The speed eases at `cobraSpeedChangeRateU`; all of these live in `CobraBalanceConfig`, wired through `cobraBalanceConfig` on the `GreatCobra` prefab's `CobraMotor`. Each stacked mistake raises `CatchUpStarted`: `ProgressBarWidget` shows "The cobra is speeding up!" (with ×N from the 2nd stack) at the screen center, sized to the screen height, fading out, and flashes the cobra marker red while the surge lasts
- Coil: the body spans at least one full loop, and `Awake` clones the last segment until no gap along the coil exceeds `maxSegmentGapU`, so the monkey cannot slip through by orbiting
- Look: a chain of rounded beads with small gaps, slightly tapered, a flat hooded head with primitive-sphere eyes, a raised neck, and a slow slither wave. As the chase starts and the camera cuts to it for its 2 s look, the head rears up over `alertRearEaseS` (`CobraMotorConfig`), holds, and lowers at the end (`CobraMotor.PlayAlertRear`); the camera stands on the head's own side of the trunk, so the head is always in view. The hit shape stays gapless even where the visual has gaps

In the starting zone game state the cobra stays active and keeps orbiting, but its height is fixed: it does not climb until the state becomes Playing.

The cobra's shape, orbit, coil, and slow-down values are in `Settings/MobGreatCobra/CobraMotorConfig.asset`, the `config` Inspector Field of `CobraMotor` on the `GreatCobra` prefab, while its scene references (path center, body segments, the three balance Configs) stay on `CobraMotor` itself; `CobraMotor` is the Coordinator, and the work is split by role into `CobraMotorChase`, `CobraMotorSurge`, `CobraMotorGuard`, `CobraMotorHiss`, and `CobraMotorCoil`, which share the state in `CobraMotorRig`.

The monkey's top climb speed ([Monkey Movement](monkobra-tdd.md#monkey-movement)) is above the cobra's base speed, so it can outrun the cobra, but only by spending stamina.

### Camera Alert

`CameraRigManager` cuts to the cobra alert shot only once, on the cobra's `ChaseStarted`, the moment it first starts moving after the monkey leaves the starting zone, then hands back. The shot is a slow journey the camera script flies itself, never a Cinemachine blend for the move itself: a hard cut in (`CameraBlends.asset`) to `CameraCobraAlertFraming`'s camera, which starts exactly on the live view, a smooth pull away down to the cobra (`cobraAlertTravelS`, 3 s, speeding up then slowing to a stop), a long look (`cobraAlertSeeS`, 3.5 s), and the same path in reverse back to the saved view, then a 1 s ease out to the climb camera, which only absorbs the small difference left, so the view never jumps. The camera swings round the trunk, never across it, bulging `cobraAlertPullOutU` away from the bark half way through each pull, so it never clips into the tree; the input stays locked for the whole 9.5 s. The cobra rears its head and hisses, and from the first moment the camera pulls away it climbs at a boosted `cobraAlertCreepSpeedU` (7 u/s, reached at once, `CobraMotor.SetStartCreep`), so the climb is plain to see; the exit boost's time is banked meanwhile. The moment the camera arrives it returns to the required chase speed, and the banked exit boost starts as the shot ends. The boosted climb stops `cobraAlertMinGapU` below the locked monkey, so it never reaches it; the faster the boost, the more lead the monkey loses. No other cobra event moves the camera. The shot shows the whole cobra: the framed view stands the camera close, a set horizontal distance out on the head's own side of the trunk, aims at the middle of the cobra's own coil, wherever it lies below the monkey, from a height that looks down by a set angle, lifted by a y offset so the cobra sits lower in the view, and widens the field of view to fit it, up to a limit. It stays quiet while the cobra guards the boss arena. The shot's priority, cap (only a safety, the shot lasts travel + look + travel), and cooldown, the travel, look, hold and creep values, and the fit margin, widest field of view, and smoothing, are in `CameraConfig`.

### Rough Bark Shake

While the monkey moves across rough bark (`MonkeyController.RoughBarkSpeedScale` below 1, input held, not held by a web) `CameraRoughBarkShake` eases the Perlin noise of every camera up, and back down when the movement or the contact stops. Gains and ease times are in `CameraConfig`.

### Coconut Freeze

`CobraMotor.TryFreeze`, called by `CoconutManager` when a thrown coconut lands, on the cobra or after its fixed fall ([Grab System](grab-doc.md#coconut)), holds the whole cobra still for `cobraFreezeDurationS` (`PlayerBalanceConfig`): no climb, no orbit, no slither wave.

- Start: the running mistake surge and the zone exit boost are cleared and the climb speed drops to 0, so after the freeze the cobra eases back up at `cobraSpeedChangeRateU`
- During: mistakes add no surge and raise no `CatchUpStarted`, so no warning shows; the base speed and the slow-down near the monkey resume at the thaw
- Refused: a freeze while one runs is refused and spends nothing, so freezes never stack or reset
- Contact: unchanged, a frozen coil is as fatal as a moving one
- Look: `CobraFreezeTintListener` beside `CobraMotor` tints the body light blue, blinking back in the last seconds, and leaves the eyes black; the coconut counter shows the countdown
- Events: `Frozen` (with the length) and `Thawed`; falling cobras are never frozen

### Contact

`CobraSensor` runs on trigger enter and on trigger stay, so a monkey already inside the coil when an overlap begins is still caught. Any counted part calls `RunController.LoseGame()`, which runs once per run, also while a coconut freezes the cobra.

## Falling Cobra

A hazard from above, spawned in `GameplayScene` as the monkey climbs the hardcore tree.

Code: `FallingCobraController` is the Coordinator (state machine and lifecycle); the work is split by role into `FallingCobraHeadMesh`, `FallingCobraBranchCoil`, `FallingCobraTracking`, `FallingCobraSwimTrail`, `FallingCobraSpine`, and `FallingCobraEyes`, which share the state in `FallingCobraRig` and read every tuned value from `FallingCobraConfig`, the Config asset on the `FallingCobra` prefab.

Cost: the body is a baked skinned mesh (`BodyRings` 96 rings × `BodySides` 16 sides, one bone per ring) that the engine skins from bone poses the spine sets each frame; a dormant cobra holds its last pose & skips that work while the shared culling group says it is out of the gameplay camera's view or beyond its wake & tracking range plus 4 u (`IsDormantAndIdle`); waking never waits on it. See [Performance](#performance).

### Performance

Many live snakes stay cheap because each cost is handed to a Unity system or a config value, set up through menus, never by hand:

- Skinned Body: the body is `Prefabs/MobFallingCobra/FallingCobraBody` (a `SkinnedMeshRenderer` of 96 bone children, mesh `Meshes/MobFallingCobra/FallingCobraBody`, 1634 vertices), held in `FallingCobraConfig.bodyPrefab`; `FallingCobraSpine` computes the ring centers and the parallel-transport frames and only sets each bone's position and rotation, so no vertex is built on the CPU. Topology, UVs, colors, ring radii, the neck rim and the collar loft are baked, so a change to a body or neck value of the config needs `Monkobra > Build > Falling Cobra Body` run again. Quality > Skin Weights must stay at 2 Bones or more
- Belly Paint: with no per-vertex belly direction, `FallingSnakeSurface` takes the belly from the trunk (`_TreeAxis`) and turns it onto the branch along the span `_PaintBranchRange` (body distance behind the head, from `uv.y` × `_BodyLength`), with `_BranchUp`, all set per renderer by `PublishLook` through cached property ids
- Culling: `FallingCobraCulling` keeps one `CullingGroup` for all cobras (created on the first, disposed with the last; target camera `Camera.main`; distance reference the monkey; one band at the wake and tracking gate). A cobra joins when it perches and leaves when it is switched off. Unlike `Renderer.isVisible` it ignores shadow maps and the Scene view
- Work Caps: `FallingCobraConfig` Work Caps: `maxTrailSamplesPerFrame` (4; the trail took up to 64 a frame at a low frame rate), `trailClearancePasses` (2; was 4), `spineFairMaxPasses` (64) and `spineFairToleranceU` (0.002 u: the smoothing stops once no ring moves farther in a pass)
- Head Fit: the head template keeps the extreme point of 512 directions (188 unique points of 41,046 vertices, worst depth error 0.004 u), and `FitHeadToBark` scans those. The error is measured only when `Monkobra > Build > Falling Cobra Body` runs (`FallingCobraHeadMesh.WorstSupportError`), never at runtime
- Head Prewarm: the head template (clipped head mesh and support points, shared by every cobra) costs about 0.6 s to build, so `FallingCobraSpawner` builds it in `OnEnable`, before the first segment rolls, through `FallingCobraController.PrewarmHeadTemplate`; the first cobra's spawn then finds it cached. A development build logs its build time once
- Layers: the monkey is on `Player`, the cobra on `FallingCobra`, and the collision matrix lets `FallingCobra` collide with `Player` only, so a cobra's trigger no longer tests the trunk, branches and fruit; `SweepVisibleHead` queries the layers the matrix allows. The layers, the matrix and both prefabs' layers are saved in `ProjectSettings` & the prefabs, and Maximum Allowed Timestep is 0.1 s so a slow frame runs fewer physics steps
- Result: with about 3 live cobras the frame fell from 8.4 to 4.2 ms and the cobras' `LateUpdate` from 5.3 to 1.2 ms, see the DEVLOG

### Spawning

`FallingCobraSpawner` sits on the active `DynamicTreeSegmentPool` object in `GameplayScene`, never under the pool's mock tree, which the pool deactivates at runtime (it logs a warning if one is left there). Like the web spawner it listens to `TreeSegmentController.BranchesGenerated`, so each placement of a segment's branches gets exactly one placement of falling cobras. Only the first enabled spawner listens.

- Count: the `FallingCobra` stream of `TrunkScatter`, spaced by `fallingCobraDensityCurve` (`CobraBalanceConfig`, expected cobras per 10 u of trunk) read at each height's ramped difficulty (`RampedDifficultyManager`), the same model as branches
- Spot: a spot's height and yaw pick the live branch nearest to it within `searchWindowU` above and below (on the spawner), on any segment; the cobra hangs on a ring of `spawnRadiusU` about the trunk axis at that branch's height. A branch too close to another cobra, or whose snake would reach the boss zone, is retried with the next nearest, up to `maxRetries`, then the cobra is skipped; with no branch near there is no cobra
- Banana Ambush: with `fallingCobraBananaAmbushChance` (`CobraBalanceConfig`), hashed from the spot so it never changes with segment order, a cobra prefers a fruit branch among those near; with none, it takes any branch. A pineapple or a coconut branch can be ambushed too
- Cleanup: a cobra is a child of the segment its branch grows on, so that segment's `Restart` clears it with the branch. Before placing a segment again the spawner drops that segment's previous cobras too
- Concurrency: several can be live at once; frequency follows climb height and the curve, not a clock

Fall and chase speeds, the wake distance, and the ambush chance are in `Settings/MobGreatCobra/CobraBalanceConfig.asset`; spawn radius, separation, search window, and ambush height are on `FallingCobraSpawner` on `DynamicTreeSegmentPool`; trigger and fall distances are on the falling cobra prefab.

### Behavior

- Dormant: it hangs still, in its normal color, until the monkey is within the trigger distance (3D), or within the farther reach wake distance while either arm reaches for a banana, and the cobra is at or above the monkey's height, so a grab is the riskiest moment to stand under a cobra
- Warning: it then pulses red against its green base for a short warning and has no hit shape
- Fall: it clears the warning color, then drops at a constant speed with one capsule trigger tagged `Branch` covering the whole snake, while every segment collider is switched off. Each physics step it re-reads the monkey's angle about the tree and slides round the trunk toward it by the shortest arc at the horizontal speed, never overshooting, so it keeps tracking a monkey that orbits
- Branch Block: the drop and the slide are each swept as the hit capsule (`CapsuleCast`, triggers ignored) and stop a small skin short of any solid collider under a `BranchController`, so a branch holds the snake up and a sideways slide stops against it; it keeps homing, so it may slip off the branch edge and fall on. Only real drop counts toward the max fall distance, a branch already overlapping the snake at the start never blocks it, and other falling cobras, webs and fruit triggers never do
- Hit: any part of the snake touching any part of the monkey applies the heavy shake, stun, and drop. The capsule is tagged `Branch`, so the monkey's branch sensor handles its own contact; a contact on the body, tail, or a hand calls `HitBranchSensor.ReportHit` for the same drop. After a hit the snake stops homing in and its hit capsule rests for the stun plus `fallingCobraRehitGraceS`, so the monkey can dodge sideways; a monkey still inside once it returns is dropped again, up to `fallingCobraMaxHits` drops per snake
- Off: after falling the max fall distance it switches itself off; the segment's restart destroys it later
- Branch Gone: a cobra never outlives its branch. While dormant, one whose support branch is gone or switched off goes off itself, and the Cobra King's nest clear (`CobraKingArena.ClearBranchesNearNest`) removes every falling cobra above the nest along with the branches it switches off, at the fight's start and on each segment recycled during it

## Spider Web

A static trap on the trunk that holds the monkey in place while the cobra keeps climbing.

### Placement

`SpiderWebSpawner` sits on `Envs/DynamicTreeSegmentPool` in `GameplayScene`, and on any object that stays active from scene load, never under the pool's mock tree, which `DynamicTreeSegmentPool` deactivates at runtime (it logs a warning if one is left there). It listens to `TreeSegmentController.BranchesGenerated`, raised each time a segment has placed its branches, on its first `Start` and after every `DynamicTreeSegmentPool` restart, so each placement of branches gets exactly one placement of webs. Only the first enabled spawner listens.

- Count: the `Web` stream of `TrunkScatter`, spaced by `webDensityCurve` (`WorldBalanceConfig`, expected webs per 10 u of trunk) read at each height's ramped difficulty (`RampedDifficultyManager`), the same model as branches
- Spot: a web lies flat on its segment's bark facing outward, at its item's height (pulled in only off the segment ends). A yaw is dropped if it is too close to another live web, or its trigger volume (plus clearance) overlaps a branch or fruit, any segment's; the yaw is then retried in golden angle steps, and after `maxRetries` (`TrunkScatterConfig`) the web is skipped rather than placed overlapping
- Cleanup: webs are children of their segment, so `Restart` clears them with the branches. Before placing a segment again the spawner drops that segment's previous webs too, destroying any still active, so none linger and none double up. A web removed under a held monkey frees it

The web density curve is in `Settings/Environment/WorldBalanceConfig.asset`; the minimum separation is on `SpiderWebSpawner` on `Envs/DynamicTreeSegmentPool`.

The curve is the only gate: webs appear wherever it is above 0, and the curve sits at 0 until the difficulty of the web's first appearance height.

### Trap and Escape

1. Catch: `SpiderWebTrap` hands itself to the monkey's `SpiderWebStruggle` on trigger enter or stay. The struggle refuses if the monkey is already trapped, still protected, the game is halted, or the web is missing
2. Held: `MonkeyController.IsHeld` freezes the body, which ignores input and any branch-hit fall, but is kept awake so the cobra's trigger still registers it. The body is also pulled in 3D to the web's hub (`PullTo`, `pullSpeedU` on `MonkeyController`); on escape it glides back onto its orbit ring at the height it was pulled to The interact action is disabled, which cancels a reach in progress and swings the camera back behind
3. Struggle: each press of the escape action (Jump, Space) adds progress and pulses the web (squash and twist). Progress drains while idle
4. Break Free: a full bar removes the web, unfreezes the body, and grants brief immunity to every web. Interact stays off until that immunity ends, so leftover presses do not fire a grab
5. Prompt: `SpiderWebWidget` asks `PopUpManager` for a hint on the first trap per scene load and shows the escape bar on every trap, and hides both on escape or game over. A low-stamina hint on screen at the time steps aside until the escape ([UI](monkobra-tdd.md#ui))

The escape progress per press, its decay while idle, and the immunity after escaping are fields on `SpiderWebStruggle`.

The struggle suspends interact because of a shared Space binding, see [Input](monkobra-tdd.md#input), and freezes while the game is paused or over.

### Spider King Intro

A player can reach the web zone and never meet a web, so the escape (mash Space) would go untaught. A scripted story event, `SpiderWebIntroEvent` on the `Prefabs/MobSpiderWeb/SpiderWebIntro` prefab (an instance under `Envs`, beside a `SpiderKingBody` as the Spider King's own look), teaches it once. It fires at a fixed climbed height (`triggerClimbedHeightU`, 250 u, below where webs first grow), once per Normal Play run, never in Hardcore mode, only while the run plays on: not leaping, not trapped, not in a boss zone. A scene load makes a fresh event, so every run gets its own.

1. Establish, Enter & Appear: the great cobra is held still (`CobraMotor.SetStoryHold`: its climb stops and mistakes add no surge, while it still orbits and slithers; no freeze HUD or popup, since it is no coconut freeze), the camera cuts to the `SpiderIntro` shot (`CameraRigManager`, input locked, the UI hidden and cinema bars as in the cobra alert, [TDD](monkobra-tdd.md#camera)), the shot eases in over 0.8 s and holds the bare trunk for `establishS`, then the king scuttles in round the trunk, from `enterAngleDeg` behind it, to its spot `kingAboveU` above the monkey over `enterTimeS` (its legs keep walking at the pace of its speed, fastest mid scuttle at `enterWalk`, still only as it settles), and its eyes glow up over `windUpS`
2. Throw: the king spits the real `SpiderWeb` prefab, unarmed (`SpiderWebTrap.IsArmed` false: it neither catches nor raises `Encountered` in flight), which arcs out from the trunk to the monkey's spot on the bark over `throwTimeS`, growing from `startScale` to full size
3. Stick: it lands flat on the bark facing outward, as `SpiderWebSpawner` lays a web, armed, so the trigger traps the monkey; if it has not within 0.3 s the event calls `SpiderWebStruggle.TryTrap` itself. The existing escape bar and first-trap hint then teach the escape
4. Exit: the king climbs off up the trunk over `exitTimeS` and is cleared; the shot lets go `stickHoldS` after the trap, so the cut away ends before the escape is asked for; the cobra's hold ends once the monkey breaks free (`SpiderWebStruggle.Escaped`) and it chases again, easing up from a standstill

A loss, a disable or a scene change ends the event cleanly at any phase: the cobra moves on, the shot lets go at once and the king is cleared. If the shot is refused (no `spiderIntroCamera` on `CameraRigManager`) the event waits and warns once. Every value is in `Settings/MobSpiderWeb/SpiderWebIntroConfig.asset`; the camera's framing values are in `CameraConfig`.

To test without the climb, press Play and run the event's `Play Now` context menu (the cog of `Envs/SpiderWebIntro` > `SpiderWebIntroEvent`), or lower `triggerClimbedHeightU`.

### Testing

Webs are in `GameplayScene` and follow the web density curve. For a quick test select `Envs/DynamicTreeSegmentPool`, tick `SpiderWebSpawner` > Use Test Override before pressing Play, and leave the scene unsaved. Webs then spawn at the Test Density (expected webs per 10 u of trunk) at any height, ignoring the curve, and may land on the monkey's start spot. Ticked during Play, it only reaches segments placed after that, the ones the pool restarts above the first stack. To tune the real spawn rate, edit the Spider Web group of `Settings/Environment/WorldBalanceConfig.asset` instead. Gizmos show each web's trigger as a yellow box.

## Cobra King (Boss)

The `BossCobraKing/CobraKingFight` prefab sits at the root of `GameplayScene`; everything in the arena is built at runtime around the trunk.

Code: `CobraKingFightController` is the Coordinator (the public API, the lifecycle, and the phase dispatch); the work is split by role into `CobraKingArena`, `CobraKingArmor`, `CobraKingThrows`, `CobraKingAttacks`, `CobraKingMinions`, `CobraKingEnding`, and `CobraKingFeedback`, which share the state in `CobraKingRig` and read every tuned value from `CobraKingConfig`, the Config asset on the prefab; `WorldBalanceConfig` stays on `CobraKingFightController`.

- Trigger: once the monkey has climbed the location of `cobraKingArena` (`WorldBalanceConfig`, 525 u, the number on the trunk height markers, inside the bare zone `location - height / 2` ~ `location + height / 2`, 500~550) in Playing, the screen flashes white and the run enters the boss arena. The zone sits well past the basic run's whole cast, so a player has met and practised each hazard first: webs, pineapples, falling cobras, coconuts and rough bark, each first appearing where its own curve leaves zero; lower the location in the asset to test
- Bare Zone: from the arena's bottom to its top (`BossArenaLayout`, 500~550) the tree grows as anywhere till the fight begins, so the climb up to it never looks empty; at the fight's start what grew there goes (branches of every kind w/ their fruit, webs, falling cobras, rough bark; `ClearRushArena`, both modes) and from then on nothing but the fight is generated there (`SetExtraBossZone`, read by `RampedDifficultyManager.IsInBossZoneY`), so the arena's own branches only ever bear bananas; the ramp holds its top value through the zone and ordinary generation resumes above the zone end
- Height Marker: the trunk height marker at the arena's location keeps its number but sits on a bigger, red, beating plate (`HeightMarkerSystem`, Boss Marker fields) with a small living look-alike of the Cobra King holding it: coiled round both ends of the plate & draped along its top edge, slithering, its crowned head swaying over the right corner (`CobraKingBody.BuildFigure`, `BossMarkerFigure`; the number stays clear), so the player sees the fight coming; once the fight begins that marker is no longer shown
- Arena: the king coils round the trunk `nestHeightU` above the entry, its neck and head hanging toward the monkey; the zone is already bare, so only branches of a segment reaching past the zone end are cleared near the nest, and segments recycled during the fight lose their branches near the nest
- Arena Branches: the bare zone grows no tree branches, but the fight was tuned w/ the climb's own around it, so it grows the same itself once it begins (`SpawnArenaBranches`): from the guard up to the nest, `arenaBranchAttemptsPer10U` attempts per 10 u each growing a branch at `arenaBranchChance` (the climb's branch curve there b4 the zone), `arenaBranchSeparationU` apart, none within `arenaBranchStartClearU` of the monkey's start; `arenaBranchFruitChance` of them bear a fruit, shown as a watermelon and thrown like any arena fruit, but never growing back. They stay through a restart
- Great Cobra: stops chasing and guards `guardDepthU` below the entry without climbing, still circling the trunk (`CobraMotor.StartGuard`); every `peekIntervalRangeS` the first `peekNeckU` of its neck lifts off the coil in a smooth curve, bowing `peekCurlU` out from the trunk, and the head springs `peekRiseU` up with a small overshoot and a gentle sway, the coil staying put; contact stays fatal, so only a monkey lingering that low is at risk. A monkey more than `retreatLimitU` below the entry hears "Nowhere to run!"
- Pineapple Leap: a leap never carries the monkey past the arena: `PineappleLeapController` caps its pull at `CobraKingFightController.LeapTopY`, the fight's start height before the fight and the ceiling under the king during it, so a pineapple grabbed just below the arena lands right at its start
- Keep Away: the monkey can never reach the king: `MonkeyController.SetHeightCeiling` caps its climb `ceilingGapU` below the king's chin however long up is held, and a monkey within `pushRangeU` of the cap gets butted down
- King: built at runtime from Unity primitives, kept simple (`CobraKingBody`): a round bead coil, neck, a big round head with two eyes and a small gold crown; thrown bananas fly at an invisible target on the crown's front
- Camera: in the arena `CameraClimbFraming.SetBossFraming` pulls the climb camera back to `cameraDistanceScale` times its distance and tilts it up by `cameraFocusShare` of the height to the king's head (at most `maxCameraFocusU`), kept low so a knocked-down monkey stays in view

### Fight Loop

- Rest: a pause of `restS`, `restFinalS` in the last third; the first rest after the intro cut scene lasts `introToFirstAttackS` (2 s) instead, a revive restart keeps the normal one. A thrown banana on the crown takes `bossBananaDamage` off `bossMaxHealth` at any time, resting or attacking
- Attack Round: two bites, plus the tail sweep between them once `sweepFromLostShare` (a fifth) of the health is lost, plus minions first once two thirds are; warnings shrink to `finalWarnScale` in the last third. In normal mode the last third is the Minion Finale: each round is a single bite or sweep, taking turns, and minion waves stream alongside on their own, so at most two attacks run at once; a wave and a bite or sweep take turns, each waiting for the other to near its strike, so their dangerous parts overlap by at most `finaleOverlapS`; each re-aimed with a new gap, `minionStreamGapS` after the last one ended, until the king or the monkey falls. Waves lock their own aim and keep their own strips, so they never disturb a bite's or sweep's markers. The first minion attack of a game opens with "Minions, help me!", said once per try (a revive resets it); the king's lines go by priority: "Stay away from me!" first, then the minion call, then the rest, a held line blocking lower ones, and a minion call cut short by the push line is said again right after it
- Mode Choice: the first try is normal mode. After each revive time stops on a plain difficulty card (`BossFightHud.ShowModeChoice`, shared w/ the Spider King): "Difficulty" over two big buttons, EASY (green) & NORMAL (gold), NORMAL picked first in a cream ring; A / D or the arrows (the UI map's Navigate) move the pick, Space, Enter or E (its Submit) takes it after `MODE_READY_S` (0.4 s), and a click or tap takes a button at once (`ModeChosen`); then time runs on and the arena's banana branches grow. No choice bananas, no armor words on a revive
- Easy Mode: every attack is a notch softer: the king has `easyHealthScale` of `bossMaxHealth`; warnings last `easyWarnScale` times as long (in the last third the normal length instead of `finalWarnScale`); rests last `easyRestS` (`easyRestFinalS` in the last third) instead of `restS` / `restFinalS`; the last third keeps its rounds of bites, sweep and minions, no finale; a minion attack has `easyMinionWaves` waves. Normal mode is the fight as tuned
- First Hit: until it, the king only rests; the first hit ("How dare you!") starts the loop.

### Attacks

| Attack | Warning | Effect | Dodge |
| --- | --- | --- | --- |
| Bite | a dark red disc on the trunk at the monkey's spot whose bright center fills it, and a red "!" sign reading BITE!, `biteWarnS` | fatal within `biteRadiusU` of the spot | orbit or climb off the disc |
| Tail Sweep | a red band round the trunk at the monkey's height, growing to the swept height, and a "!" sign reading TAIL!, `sweepWarnS` | the tail loops the trunk in `sweepTimeS`, fatal within `sweepBandHalfU` of the ring | climb above or below the ring |
| Minions | `minionWaves` waves, each re-aimed at the monkey: a vertical danger strip down the trunk for each of `minionCount` - 1 fall lines spread `minionSpreadDeg` apart, covering the minion's whole fall path, from the king's coil down to where minions are gone (`guardDepthU` below the entry), all red from the start and beating faster and brighter as the drop nears, one inner line left empty as the gap, and one "!" sign reading LOOK UP! on a middle strip just above the monkey, `minionWarnS`; the first minion attack of a game holds "Minions, help me!" in the bubble | green minions appear under the king's coil and fall one after another (`minionStaggerS`) down their lines; their touch is fatal, unless the gold shield takes it | orbit into the gap |
| Head Butt | the head rears back, `pushWindUpS` | a knock-down; a monkey at the ceiling or touching the resting king (`CobraKingContactSensor`; a striking head's touch is ignored, as it reaches far below the rest pose) gets it any time, at most once per `pushCooldownS`, with "Stay away from me!"; while the head is busy with a bite the shove lands at once | stay below the ceiling |

Every warning sign is a red diamond with a white "!" and a word, built by `BossFightHud.AddWarning`, beating faster and growing as the hit nears. A knock-down is the usual stun and drop with the heavier shake (`HitBranchSensor.ReportHit`).

### Fruit

- Banana Branches: `bananaCount` real `Branch_Banana` prefabs, always bearing, on the segments' branch ring (`branchRadiusU`) round the trunk, plus `bananasPerThird` more at random spots each time the king loses a third of its health; tagged `Branch` as ever, so they knock the monkey down like any branch. Every arena fruit, the tree's own plain bananas included, shows the watermelon mesh (`watermelonMesh`, `watermelonScale`, `watermelonOffset`) in place of the banana model, so the grab and the throw are unchanged and the thrown copy is a watermelon. A taken banana grows back after `bananaRespawnS`, shortened by `bananaRespawnScaleByThird` later in the fight
- Throw: in the arena every grabbed banana, the arena's or the tree's own, still restores stamina and is also thrown: `ArmController` hands it to `CobraKingFightController.TryThrow`, which flies a larger copy (`thrownBananaScale`) in an arc (`throwArcU`, `throwTimeS`) onto the crown, spinning and dropping a trail of green dots, and bursts it into green cubes on impact
- Golden Banana: the same banana branch, its banana tinted gold with a thick gold outline (a copy of `goldenOutlineMaterial`, `goldenOutlineWidthScale` times its width, so it follows the banana model's scale); it first shows up `goldenFirstDelayS` after the first hit on the king, then `goldenIntervalS` after each visit, beside the monkey (`goldenSideDeg` round the trunk, `goldenAboveMonkeyU` above it, under the ceiling) with a "Golden watermelon!" word, and vanishes after `goldenShowS`; grabbed, it refills stamina and raises a shield, gold armor on the monkey (a back plate, two shoulder pads and a helmet), that turns the next fatal hit into a knock-down ("Saved!"); none shows up while the shield is on
- Golden Hint: each time the golden watermelon shows up, the first of a session shows the `GoldenWatermelonFirst` popup, a pineapple-style plate (gold watermelon icon, "Golden watermelon! Hold", keycap or finger hint) w/ a line to the melon, `GoldenMelonHint`; it holds while the melon is up and stops for good once one is grabbed (`TutorialItem.GoldenWatermelonGrab`). The grab flies a gold armor sprite from the melon to the armor mark beside the hearts (`BossFightHud.FlyArmor`, `FruitFlyTarget.ArmorMark`). The floating word and the big toast are gone (`BossGoldenWatermelon` stays in the enum, unused). A taken arena watermelon grows back after `bananaRespawnS` (9 s), scaled by `bananaRespawnScaleByThird` in the later thirds, unchanged; the arena branches' own fruit never grows back
- After The Win: the king's defeat takes every arena watermelon away, the arena's and its branches' own (`RemoveArenaFruit`), their branches left bare, so none can be grabbed and eaten like a banana on the climb after
- Starting Armor: none. A first fight of a king (Loop 1 and later, the hardcore rush's included) begins without armor and without an armor popup, so the first fatal hit costs a heart; the golden watermelon is the only source, and armor won earlier (the win reward, the golden banana) stays. A retry or revive restart, the EASY fight (Loop 0) and the Hardcore start still hand it out. `TutorialItem.ArmorWords` and `PopUpId.BossArmorIntro` are unused now but stay in their enums. The armor also takes the guarding great cobra's bite (see Win Reward)
- Revive: every time (`canRevive`), a loss in the boss fight stops after the slow-motion K.O. on a "Revive?" card: time stands still and Space or Watch Ad plays a full-screen mock ad that stays until skipped, with no countdown; its Skip button (Space) shows up after `adSkipAfterS`, that plugs USC CSCI 526 (Advanced Mobile Devices and Game Consoles), the course this game is made in, with a Course Page button (Enter) opening `courseUrl`; R, Give Up or `reviveOfferS` running out ends the run as usual. The Skip wait holds while the game is paused. From the K.O. until a revive lands, the monkey is untouchable like in a pineapple leap (`RunController.SetLeaping`), so no web, cobra or branch can catch it on the way off the tree or back; a web holding it is let go at once (`SpiderWebStruggle.ForceRelease`) and the guard ends any peek. After the ad the fight starts over: the monkey flies back (`reviveReturnSpeedU`) to where the fight began and lands on the ring there (`MonkeyController.SyncOrbitAngle`), a spot kept clear of webs, in the armor with full stamina, against a full-health king, and picks a mode again; no grace time and no extra rest

### Spider Webs

`webCount` webs (the segments' `SpiderWeb` prefab) hang at random spots on the trunk when the fight begins, from `webBelowEntryU` below the entry up to just under the ceiling, `websPerThird` more with each lost third, kept `webFruitGapDeg` round the trunk from any banana and never on the monkey. They trap and release as usual, but in the arena each escape press counts `webEscapeGainScale` times (`SpiderWebStruggle.EscapeGainScale`), so mashing Space shakes a web off within the king's attack gaps; outside the arena the scale is back to 1. No two webs overlap: a web keeps `webSeparationU` from any other and `webBranchGapU` from an arena branch's root. Below the arena floor, from the guard up to 3 u under the entry, the climb's own webs grow too, `lowWebAttemptsPer10U` rolls per 10 u at `lowWebChance`, as it had there b4 the bare boss zone.

### Rough Bark

The teammates' rough bark (`RoughBarkZone`, `roughBarkMaterial`) grows on the arena's trunk when the fight begins as the climb's `RoughBarkSpawner` grew it there b4 the bare boss zone: from the guard up to the nest, per 10 u `roughBarkAttemptsPer10U` rolls at `roughBarkChance` (the climb's curve at that height), the climb's sizes (`roughBarkHeightRangeU` 5 to 8.5 u, `roughBarkArcRangeDeg` 110 to 170 deg), each patch at its own height band, its arc clear of the fruit branches and webs (the climb's capsule check, `IsArcBlocked`; an obstacle branch may stick out over a patch, else the arena's many branches leave no room), and never over the monkey's start spot; if the rolls leave none where the monkey fights, one is placed there. Each is built on the tree segment at its height, so it hugs the faceted trunk, then moved under the fight so no segment recycle carries it off; patches stay through a restart.

### Finisher

The last blow either way plays in slow motion: time runs at `finisherTimeScale` for `finisherRealS` of real time. A win flashes the screen white once, then the king shatters (the win reward below); a loss flashes the screen red, shows a K.O. banner and spins the monkey off the tree (`MonkeyController.IsHeld` & `PullTo`), then the revive offer shows. A catch by the guarding great cobra below the arena counts as a boss fight loss too: `CobraSensor` hands it to `CobraKingFightController.TryAbsorbCobraCatch`, which plays the same slow-motion K.O. and offers the revive.

### Victory

At zero health, after the finisher, the king shatters into tumbling cubes; its crown flies in an arc onto the monkey's head in `crownFlyS`, shrinking to `crownScaleOnMonkey`, and is removed as it lands, so the swirling armor crown below is the only one worn.

### Win Reward

The run does not end: `victoryDelayS` after the crown lands the boss bar goes, the armor pieces swirl in from around the monkey and snap on with a gold burst, flash and pulse (`armorRewardS`, `armorRewardRadiusU`); then time stops on the win popup (`BossWin`), "You win!" / "Golden Armor is yours to keep!" / "It blocks 1 fatal hit" (`winTitle`, `winLine`, `winDetailLine`), till Space or its Continue button, and only then does the climb go on, as `ScoreManager` adds `ScoreConfig.cobraKingDefeatPoints` (1000) on `FightEnded`, once per win, each of the hardcore rush included. The hazard spawners the fight stopped start again and the great cobra stops guarding (`CobraMotor.StopGuard`), chasing again from `winCobraDropU` (45 u) further down as a head start, about 60 u below the monkey, and a second after Continue a short "The cobra is coming!" / "Climb!" banner calls the chase; the ceiling and camera return to normal. The armor keeps following the monkey and takes one great cobra catch: `CobraSensor` asks `CobraKingFightController.TryAbsorbCobraCatch`, which spends the armor (a gold -1 flying to the armor mark, a gold flash, the armor pieces shattering off in gold bursts), throws the head `armorKnockBackU` (20 u) back down the trunk (`CobraMotor.KnockBack`) and freezes it for `armorCobraFreezeS` (15 s, longer than a coconut's 10 s, with the same freeze tint, popup and timer); further contacts within a second are ignored. In the fight the armor's save on the guard neither throws nor freezes it: it only ends the guard's peek and shows the same gold -1 as any fatal hit, and flies the monkey back up to where the fight began, untouchable on the way and safe from the king's hits till it lands (`ReturnToStart`), so an armored monkey never ends up below the guard, where it could not climb back alive. `RunController.WinGame` and `GameState.Won` have no caller now

UI (`BossFightHud`) is built at runtime on the root Canvas, under the screens: entry flash, name (Creepster, shown big in the lower half at the fight's start, then shrinking as it glides up above the bar, `NameIntro*` in the config; no banner repeats it) and health bar (w/ a heart just left of it, in the bar's red w/ a brown rim, the health left in cream on it, popping as it drops; `SetHealth(health, maxHealth)`, both kings), speech bubble over the king's head while it is well in view, else docked under the health bar so no line is missed, EASY / NORMAL tags, damage numbers and words, damage numbers (a deep red -n in Anton flying from the head or weak spot to the health bar; the bar and heart count drop as it lands), the -1 loss numbers (Anton; `PopLoss`: a red one flies to the heart row and dims a heart as it lands, a gold one to the armor mark and takes it away as it lands, no words), banners (armor intro, K.O., win), the revive card and the mock course ad.

## Spider King (Boss 2)

The `BossSpiderKing/SpiderKingFight` prefab (`SpiderKingFightController`, `SpiderKingBody`, `BossFightHud`) is spawned by `CobraKingFightController` (`spiderFightPrefab`) if the scene has none; everything is built at runtime from primitives. Every tuned value sits in `SpiderKingConfig`, so the asset, not the script's defaults, is what the game uses; change them there (Inspector).

Code: `SpiderKingFightController` is the Coordinator (the public API, the lifecycle, and the phase dispatch); the work is split by role into `SpiderKingArena`, `SpiderKingMelons`, `SpiderKingMovement`, `SpiderKingAttacks`, `SpiderKingShots`, `SpiderKingParry`, `SpiderKingTeaching`, `SpiderKingDamage`, `SpiderKingEnding`, and `SpiderKingFeedback`, which share the state in `SpiderKingRig` and read every tuned value from `SpiderKingConfig`, the Config asset on the prefab; `WorldBalanceConfig` stays on `SpiderKingFightController`.

- Trigger: in the hardcore run at its turn of the boss rush (see Hardcore Boss Rush); else once the Cobra King is beaten (`CobraKingFightController.IsDone`) and the monkey has climbed the location of `spiderKingArena` (1025 u, so its height marker reads 1025 m), not mid leap; never in Hardcore mode. From one arena height below its location (`SeenWaitingU`, 975 u) the spider is already seen waiting above, crawling round the trunk (120°/s) to stay right above the monkey, and the fight starts w/ it right above the monkey as it enters, never across the trunk
- Monkey Speed: in the arena the monkey climbs & orbits `monkeySpeedScale` (1.2) times as fast (`MonkeyController.ArenaSpeedScale`), back to 1 when the fight is over
- Height Marker: as the Cobra King's, the 1,050 m marker sits on a bigger, red, beating plate w/ a small Spider King perched on its top edge, 4 legs over the face & 4 hooked round the sides, breathing, its legs flexing in turn & a front leg tapping the plate (`SpiderKingBody.BuildMarkerFigure`, `BossMarkerFigure`); gone once the fight begins (`IsMarkerDone`)
- Test: `isTestAtStart` (off: the fight is at its real height) begins the fight at `testStartHeightU` (30 u), w/o the Cobra King; `DEVBossSpiderKingScene` (see [Boss Dev Scenes](monkobra-tdd.md#boss-dev-scenes)) moves the whole fight down to 5 u above the start, w/o a web intro and the Cobra King counted as beaten. The arena's bare range is only set when the fight begins and lifted after the win, so w/ the test off the climb near the start grows as always
- Bare Zone: the `spiderKingArena` zone (1000~1050) grows as the rest of the tree till the fight begins (only the web intro event keeps clear of it, `IsInBossLayoutY`); the arena itself, from 4 u below the guard (`guardDepthU` under the entry) to 6 u above its top, so no climb fruit grows anywhere in the boss area, is also made bare when the fight begins (`SetExtraBossZone`, also for the test fight): the climb's branches, fruit, webs, falling cobras and rough bark there go and none grow there till the win
- Arena: `arenaHeightU` (18 u) above the entry, a bit bigger than the Cobra King's, the climb capped there; the great cobra guards `guardDepthU` (20 u) below; the camera pulls back
- Air Wall: the cap is shown as a see-through sheet just over it, out to the horizon (`SKY_WIDE_U`, 1200 u wide, a flat disc of a copy of `airWallMaterial`, `Materials/BossSpiderKing/AirWall`, a see-through sheet w/o any picture, kept apart from the webs' own material so their brighter, glowing look never reaches the sky), unseen far off, fading in within `SKY_SHOW_U` (6 u) below it, only faintly tinted (a clearer patch just round the trunk at the monkey's ring), hidden while the camera is up at it so it never veils the view, softly shimmering, rippling white where the monkey bumps it

### How to Win

- The spider (`spiderMaxHealth`, 15) follows the monkey round the arena, keeping `stalkDistanceU` (4.8 u) off, just inside the dash range, so it dashes often but its slashes still come; a monkey within `dashStartU` (5 u) is dashed at (at most every `dashCooldownS` 4.2 s, down to `lateDashCooldownS` 2.4 s); the weaker it gets, the shorter its rests (`restS` 3.2 s down to `minRestShare` 0.4375 of it, 1.4 s), so it is calmer early on; b/t attacks it never stands still: once at its distance it circles the monkey (`Prowl`, `PROWL_SHARE` 0.4 of its stalk speed); its chase & circling speed up only to `lateChaseScale` (1.04) as its health goes, less than its attacks (`lateSpeedScale`), turning the other way every 1.2~2.6 s or at the arena's floor & top
- `melonCount` melon branches (the banana branch w/ the melon model, like the Cobra King's arena) regrow `melonRespawnS` after a grab; a grabbed melon (or banana) restores stamina and a copy arcs round the trunk to the spider (`melonFlyS`): `melonDamage` (1), stuck or not
- A web breaks in as many Space presses as in the Cobra King's arena (`CobraKingFightController.WebEscapeGainScale`)
- The arena starts w/o webs: the spider spins all the way it crawls (each a copy of one light template, the `SpiderWeb` prefab w/ its 157 strand cubes merged into 1 mesh, `LaidWebTemplate`, as it lays several a second), a sticky web every `webLayEveryU` (1.5 u) behind it as it crawls at `stalkSpeedU` (4.8 u/s) (not in the lesson, not while dashing), never within `webMonkeyGapU` of the monkey, near a melon or within `webGapU` of another web; each goes by itself after `webLifeS` (10 s), its last second shrinking, never while it holds the monkey; no cap on their number

### Attacks

| Attack | Look | Effect | Counter |
| --- | --- | --- | --- |
| Web shot | only while it is in view (`IsInView`: well inside the screen, `VIEW_EDGE` (0.18 of it) in from every edge, and clearly on the trunk's near side; out of view it rushes at the monkey at `rushSpeedU` first); the charge (`webShotWindUpS`): it rears up off the bark, tilted back & quivering (its size & colors stay), a white orb grows at its head w/ white sparks and white silk rings drawn in | one silk bullet (a long glowing capsule) homing in at `webShotSpeedU` (20 u/s), turning into the web as it flies: from `webMorphStartShare` (0.15) of the flight a decor copy of the laid web (no trap, no collider) swells on it to `webMorphEndScale` (1) of the laid size while the capsule shrinks to `webMorphBulletEndScale` (0.35), so it lands as the web it hands over to; white, gold & flashing within `waveGoldU` (4.5 u); a sticky web on the monkey when it arrives | parry: double tap Space once it turns gold |
| Dash | always, once the monkey is within `dashStartU` (5 u), at most every `dashCooldownS`; legs rear up, "DASH!" sign, and a red lane on the bark showing exactly where it catches: two edges `dashHitU` to either side of its way, from the spider out to its run's end plus `dashHitU`, following the monkey till `dashLockS` before the dash, then bright & flashing (`dashWindUpS` in all) | a fast charge at `dashSpeedU` exactly along the locked lane, never turning (`dashStartAngle`, `dashWayU/V`, `dashLengthU`), `dashOvershootU` past where the monkey was, its lane cut where it would leave the arena (whose floor for the spider is 4 u below the entry), so the lane drawn is the whole run; once the lane shows the dash is never called off: not by a trap, nor a touch (its own hit counts), nor another attack, and the armor saving the monkey lets it charge on through; catching the monkey within `dashHitU` is fatal | step off the lane once it locks; cannot be parried |
| Slash | from afar, within `slashRangeU` (16 u) but never closer than `slashMinRangeU` (4 u), `slashChance` (0.5) of its attacks, 0.75 beyond twice that range; only in view; first a charge unlike the web shot's, so the two are told apart (`slashChargeS`: it rears up, front legs high, eyes blazing & flickering red, a red blade sign opening & flickering over its head, red rings bursting out & red streaks spitting off; the web shot's charge is calm & white, silk rings drawn in to a white orb, `UpdateSlashChargeFx`), then a row of slashes (`slashesPerStage`: 1, then 2, then 3 by stage), each: the front leg rears & a dashed red aim line runs along the bark at the monkey (`slashWindUpS`, following it), then a silk blade (three silk strands tied by spokes, `slashWidthU` (4.5 u) wide, hard to step out of but not impossible, so batting it back pays, bulging forward) flies along the bark that way at `slashSpeedU` (18 u/s; drawn thick, its strands up to 0.42 u, its white flickering toward red so it reads from afar, its width & hit unchanged); the gaps after a slash slow then fast or fast then slow (`slashSlowGapS`, `slashFastGapS`); white, gold & flashing within `waveGoldU` of the monkey | fatal where a blade passes the monkey (swept over its step, so a fast one never skips past) | step out of its way, or parry it once it turns gold: it flies back and takes `slashParryDamage` (1) off the spider |

A trapped monkey is crawled to and wrapped on arrival (fatal) unless it breaks free first. Touching the spider is harmless: only its attacks (the dash, its bullets & slashes, the cocoon) hurt.

### Getting Harder

The fight has three stages by the share of its health lost (`stageLostShares`: half & four fifths of its health lost); each new stage starts w/ a roar (three red rings, red sparks, and its words: a stage whose volleys grow to 2 or more bullets is called out once, "Rapid fire ready!" (2) / "Triple fire ready!" (3), in a bubble at its head that glides up to dock under the health bar and stays there for the rest of the stage, till the next call out or the fight's end (`BossFightHud.CallOut`, `ClearCallOut`); while it calls out (`CALL_OUT_S`, 1.5 s) it starts no new attack and only follows the monkey, but plays out what it had begun (`HoldForCallOut`); otherwise "You'll pay for that!" / "ENOUGH!" in its speech bubble); a stage whose volleys are 2 or more bullets opens w/ at least `VOLLEYS_FIRST` (2) volleys b4 any slash (`websBeforeSlash`, counted as each volley goes off):

| | Stage 1 | Stage 2 | Stage 3 |
| --- | --- | --- | --- |
| Web bullets per charge (`webShotsPerStage`) | 1 | 2 | 2 |
| Slashes in a row (`slashesPerStage`) | 1 | 1 | 1 |

A volley's bullets follow, each charged again at its head through its gap (the orb swells, sparks & rings drawn in, `UpdateVolley`), w/ gaps slow then fast or fast then slow (`volleySlowGapS` 1.1 s, `volleyFastGapS` 0.7 s), never under `MIN_VOLLEY_GAP_S` (0.6 s) however late, so each can really be batted back in turn. On top, as its health goes, everything lerps smoothly: rests shorten (`minRestShare`), the speed of bullets, slashes, crawl & dash rises to `lateSpeedScale` (1.25), wind ups & gaps shrink to `lateTimeScale` (0.85), the dash cooldown to `lateDashCooldownS`. The lessons are never sped up.

### Tail Parry

A double tap of Space (`doubleTapS`), only while a web bullet or a slash is charging or on its way, swings the monkey's own tail (the `Tail` transform of `_Monkey`, its colliders off while it swings): a wind up drawing back (`tailWindUpS`), the swing itself, a hard swish across w/ a flick up (`tailActiveS`), and a follow through swinging back (`tailRecoverS`), all in real time. It bats things back from the double tap to the end of the swing (the wind up is only the look). A swing that bats something back readies the tail at once, so all three slashes of a chain (gaps `slashSlowGapS` 0.75 s / `slashFastGapS` 0.25 s, plus each slash's wind up) can be met; a whiff waits its whole follow through (`tailRecoverS`, 0.45 s), so mashing never works, only timing.

- All parry reaches count from the monkey's edge on the side the attack comes from (`MONKEY_EDGE_U`, 0.7 u out from its middle), not its middle
- A web bullet within `parryReachU` (2 u; it turns gold within `waveGoldU`, 3.2 u) is batted back: it does no damage (`webParryDamage` 0), it only sticks the spider in its own web for `parryStunS` ("STUCK!"), a fixed time, and its slashes still to come are called off; a volley it began is still fired out to the end while it is stuck
- A slash blade within `parryReachU` ahead of the monkey (and on its way) is batted back along its way and takes `slashParryDamage` (-1) off the spider
- The clash, in real time, hard: the tail glows gold through its swing; the batted thing snaps into the monkey's edge facing it (`EdgeToward`, `CrescentContact`), speeding up (`CLASH_IN_S`); at the touch time stops dead (`CLASH_STOP_S`), the camera punches in tighter and shakes (`SHAKE_S`), two short white strokes cross, a small white orb pops, a gold & an orange shock ring open facing the camera as drawn (the parry shot's, `ViewRotation`), orange & yellow spark streaks fly off, the tail flashes white, no words; it holds there shaking & grinding out sparks (`CLASH_HOLD_S`), then is kicked off back to the spider, fastest at once, gold, leaving a gold trail (`CLASH_OUT_S`); the damage pops on the spider when it lands
- A parry plays in slow motion (`parrySlowS` real s at `parrySlowTimeScale`) w/ its own camera shot in real time (laid over the follow camera just b4 each draw and taken off after, `RenderPipelineManager.beginCameraRendering`): it swoops in to `parryCloseUpU` (4.6 u) from the monkey, swinging `parryOrbitDeg` (32°) round it & tilted `parryRollDeg` (10°), looking a bit toward the incoming thing; at the clash it slams in, kicks its tilt & shakes; then it pans after the thing kicked back at the spider and eases back out; with more still coming (a volley's next bullet, the next slash, `IsMoreComing`) the slow motion is only `QUICK_SLOW_S` (0.25 s) and the camera only 0.3 of the way in, and a full shot is cut short the moment another attack comes, so the next one is always seen in time; no flash
- While the monkey is stuck in a web, Space taps never swing the tail

### Lessons

The lessons show until the Spider King is beaten in the session (`TutorialItem.SpiderKingLesson`, marked seen on the win only, so a lost fight teaches again); `TutorialSkipManager` then starts a fight with both lessons counted as taught.

At the start the spider only fires web bullets (slowed, `teachSlowScale`) and nothing of it can hurt the monkey (only the guard below can) till the first one is batted back: as it turns gold time stops (a monkey stuck in a web is freed first, `FreeForLesson`, so the double tap is the parry, never a struggle) w/ "Now!" over the animated double tap icon (`BossFightHud.ShowDoubleTapHint`, the keycap or the finger by control style, no words) till the double tap, which always parries it; the clash, and the fight is on. The first slash later stops time the same way once. Both are taught once a run (`hasTaughtWeb`, `hasTaughtSlash`); a revive before the first parry starts that lesson again.

In normal play the slashes come one at a time, as two or three in a row proved too hard; rows of them only come from Loop 2 on in the hardcore run's Spider King fights, see Hardcore Loops.

### Boss Intro Cut Scene

Both fights open on `BossIntroCutScene`: the `BossIntro` shot (`CameraRigManager`, on the spider intro camera, `bossIntroShot` & `bossIntroHoldS` 3.5 s in `CameraConfig`) draws the cinema bars, hides the UI, locks the monkey & frames the monkey and the boss; the fight waits (the controller's update returns early while `IsPlaying`) and the boss plays its part through `Playing(elapsedS)`: the Cobra King makes harmless feints left then right round the monkey (`CobraKingIntro`, `introFeint*`), the Spider King drops in on a silk line, lands, rears & screeches (`SpiderKingIntro`, `intro*`). As the shot ends the bars draw out and the boss name shows (`BossFightHud.Show`, held `nameIntroHoldS` 1.8 s), then the fight starts: the Cobra King's first rest starts at once, lasting `introToFirstAttackS` (`CobraKingLoop.Intro` runs `StartRest`, never waiting on a first hit), the Spider King's timers & lessons start, its first attack `introToFirstAttackS` later; both values are 2 s, one in each King's config. The scene skips by `TutorialItem.CobraKingIntro` / `SpiderKingIntro` (seen once per session, the dev skip box); the name always plays.

### Spider King Tips

`SpiderKingTips` shows 4 popups w/ the animated key icon of the control style (`PopUpId.SpiderTipParry`, `SpiderTipMelon`, `SpiderTipDash`, `SpiderTipWebEscape`; double tap, hold, hold, rapid), each a `TutorialItem` of the same name: the parry tip on the first incoming bullet or slash, till the tail swings; the melon tip once the lessons are done, till a melon is grabbed; the dash tip during the first dash; the web tip while trapped.

### Revive Difficulty

A revive in either arena goes straight back into the fight, w/o a difficulty card: the Cobra King restarts at Loop 0 (EASY); the Spider King keeps its Loop. EASY: `easyHealthScale` of the health, rests, wind ups & gaps `easyTimeScale` slower, attacks & crawl at `easySpeedScale`, bullets' & slashes' gold & parry reach `easyReachScale` wider, never past the 2nd stage (now `easyHealthScale` 0.45, `easyTimeScale` 1.7, `easySpeedScale` 0.7, `easyReachScale` 1.3).

### Armor, Loss & Win

- Armor: none at the fight's start, as in the Cobra King's arena; a retry (`RestartFight`) & the golden watermelon give it: `CobraKingFightController.GiveArmor` swirls it onto the monkey (also works before the Cobra King's fight, for the test fight); it saves one fatal hit (`TrySpendArmor`; only `saveGraceS`, 0.25 s, so the same hit can't count twice, no real grace) and shatters off at once: a gold -1 and the usual knock down, as in the Cobra King's arena, but a dash instead throws the monkey `DASH_THROW_U` (8 u) sideways off its lane (the side it was caught on, the other if the arena's top or floor is in the way, `ThrowOffDash`), so the spider running on never catches it again right after, out of any web, untouchable on the way; the spider is neither thrown off nor stunned
- Golden Melon: as the Cobra King's golden watermelon: while no armor is worn, a gold melon w/ the Cobra King's thick gold outline (`MakeGolden`, `goldenOutlineMaterial`) grows in a pair, one 30 deg to either side of the monkey (3 u & 1.5 u up, `goldenTwin`), for `goldenShowS` (8 s); grabbing either gives the armor & both go, w/ the first-time `GoldenMelonHint` popup; it shows at once when the armor goes (once the monkey lands, if thrown off), and if missed the next comes `GOLDEN_AFTER_ARMOR_S` (5 s) after it went, then every `goldenIntervalS` (10 s) (`goldenSinceArmor`), counted afresh at each lost armor; grabbing it gives the armor back & full stamina, nothing thrown
- Great Cobra: a catch by the guard is a fatal hit too (`SpiderKingFightController.TryAbsorbCobraCatch`)
- Loss: slow K.O., revive offer and mock ad; a revive restarts at full health w/o webs, the armor swirling on again; only the K.O., as in the Cobra King's arena, no other words
- Win: the spider falls, then the Silk Gloves are given, only as their effect, nothing worn on the monkey; the screen flashes as in the Cobra King's fight: white at the start & on the last blow of a win, red on the K.O., gold on a spent armor; never on a revive or a reward (both kings); then the win popup stops time (the same `BossWin` popup as the Cobra King's; it can be closed only after `REWARD_READY_S` (0.5 s), `IsWinReady`, so a Space mashed in the fight never skips it): Silk Gloves, `SpiderWebStruggle.EscapeGainScale` = `glovesEscapeGainScale` (2) for the run; closing it adds `ScoreConfig.spiderKingDefeatPoints` (2000) on `FightEnded`, once per win, each of the hardcore rush included; the great cobra chases again from `winCobraDropU` down

## Boss Entry

- A fight begins `bossEnterEarlyU` (3 u, `WorldBalanceConfig`) below its trigger height, both kings & both modes, so the monkey counts as there a little sooner; a pineapple leap stops there too
- From a fight's start to its reward (`HardcoreBossRush.IsFightOn`) no fruit grab prompt shows (`FruitGrabPrompt`) and no falling cobra wakes: each stays dormant where it hangs
- The Cobra King's height marker figure is the look-alike lying on the plate's top, its crowned head facing the player (`CobraKingBody.BuildLyingFigure`), not the coil of loose beads round the plate (`BossMarkerFigure`, still the Spider King's)

## Hardcore Boss Rush

The hardcore run is a boss rush (`HardcoreBossRush`): every `hardcoreBossIntervalU` (100 u) of climbed height a boss waits, the Cobra King first (100, 300, 500, ...), then the Spider King (200, 400, ...), taking turns, each with its height marker. The monkey and the great cobra climb at their normal speed (`hardcoreSpeedScale`, 1; `HardcoreBossRush.ClimbSpeedScale`, read by `MonkeyController` & `CobraMotor`, fights included). Every hardcore boss has the same moves as in Normal Play; only its Loop changes how hard it is, see Hardcore Loops below. The run starts without armor, as Normal Play does, and each king's Loop 1 plays exactly as its Normal Play fight; a won armor saves on the climb b/t bosses as after a win. After a win the king waits again two bosses on (`ArmNextRush`): the Cobra King is cleared & rebuilt, its last crown making way for the new one; the Spider King's gloves' effect stays. Each arena is built by the shared `BossArenaLayout` from its trigger height & `hardcoreArenaHeightU` (40 u): Cobra King Loop 1 bare 80~120 u, Spider King Loop 1 bare 180~220 u, so 60 u of real climbing lies between two fights, & the great cobra drops 40 u after a win. Each coming arena is kept bare as the tree grows toward it (`RampedDifficultyManager.SetExtraBossZone`, one range per boss), and what grew there b4 is cleared at its start.

## Monkey Hearts

In a boss fight the monkey has hearts (`MonkeyHearts`, shared by both kings), `monkeyHearts` (3) at Loop 0 & 1, fewer from Loop 2 on (`hearts` in the Loop Growth sets: 3 / 2 / 2 / 1 / 1 at Loop 2 ~ 6, never under 1). They start full with each fight & again on a revive, and end with the fight; the climb shows none. The hardcore run instead carries its hearts from fight to fight, w/o the Loop's fewer hearts (see Hardcore Boons).

- A fatal fight hit (a bite, sweep or minion, the Spider King's bullet, slash, dash or touch, the guard cobra's catch): the gold armor takes it first, as before, else it costs 1 heart; either way the existing save runs (the knock down or `ReturnToStart`, untouchable till landed)
- 0 hearts lose the fight, by the finisher & the revive offer as before; at Loop 1 the monkey survives 2 hits & the 3rd ends the fight, the armor adding one more save
- The climb is unchanged: a great cobra catch ends the run, the armor saves once

## Revive and Points by Mode

- Revive: Normal Play offers it on every lost fight, unlimited, w/o a difficulty card: the Cobra King restarts at Loop 0 (EASY), the Spider King on the same Loop, the hearts refilled; Hardcore Mode has none, so a lost fight (hearts at 0) ends the run at once, w/o the offer
- Defeat points: `ScoreConfig`'s 1000 (Cobra King) & 2000 (Spider King) at Loop 0 & 1, scaled from Loop 2 on by the `points` Loop Growth (+0.5 per Loop: x1.5, x2, x2.5, ~), the total floored; `ScoreManager` reads the scale of the Loop just beaten (`PointsScale` of each fight controller)

## Hardcore Loops

Each repeat of a king in the hardcore run is a Loop, counted per king (`HardcoreBossRush.LoopOf`, encounter / 2 + 1): Cobra King Loop 1 at 100 u, Spider King Loop 1 at 200 u, Cobra King Loop 2 at 300 u, ~. A fight reads its Loop from `bossLoop` on its rig, 1 int that replaces the old EASY flag:

- Loop 0: the EASY fight, reached only through the Cobra King's revive in Normal Play; reads the EASY fields of the king's config, as before
- Loop 1: that king's fight exactly as in Normal Play; reads the Normal fields (`bossMaxHealth` 8, `spiderMaxHealth` 15)
- Loop 2 and up: generated per feature, `v(n) = clamp(round(v1 + step x (n - 1)), limit)` with `v1` the Loop 1 value, from `cobraKingLoopGrowth` & `spiderKingLoopGrowth` in `WorldBalanceConfig` (`LoopGrowth`: `step`, `rounding` of Floor / Ceil / None, `limit` as a cap for a rising value & a floor for a falling one); no stored rows
- Features: Cobra King health (+2.5, ceil: 11 / 13 / 16 / 18 / 21 at Loop 2 ~ 6), wind ups, warnings & rests (x1 - 0.12 per Loop, floor 0.5), minion waves (+0.75, ceil, cap 8); Spider King health (+5, ceil: 20 / 25 / 30 ...), wind ups, gaps & rests (as the Cobra King's), shot, slash & dash speeds (+0.1, cap 1.5), slashes in a row in stage 2 (+0.5, ceil, cap 5) & stage 3 (+1, floor, cap 5), stage 1 always one
- Lessons: the first throw & the parry lesson play in Loop 0 and 1 only, the armor words at the first Cobra King only

## Hardcore Boons

The hardcore run is a little roguelike (`HardcoreBuffs`, static; `HardcoreBuffPicker`, its UI; `HardcoreBuffIcons`, its icons):

- Hearts carry over: the run has its own max hearts (`monkeyHearts`, 3, at the start) & hearts left; each fight begins w/ them as they are (`HardcoreBuffs.BeginHearts`, `MonkeyHearts.Begin(max, current)`), a heart lost stays lost, and the Loop's `hearts` growth no longer applies in this run; Normal Play still starts each fight full
- After each win, once the win popup is closed (`ContinueAfterReward`, after `ArmNextRush`), time stops on 2 cards & the player picks 1 (A / D or the arrows, then Space or Enter; a tap or click takes a card); keys wait 0.5 s, so a Space mashed to close the popup never picks
- A card is a big icon in a frame & a few English words; the frame tells only how long it lasts: sky blue for once (the next fight, or at once), gold for the whole run; the 2 cards are for 2 different ends (survive, attack, weaken the boss, risk) when the pool allows; above them the run's hearts, the lost ones dark
- The left edge then shows the run's hearts (in a fight, its temporary armors left in their place, as the fight's own row counts the hearts), each whole run boon owned (a count when stacked) & each waiting for the next fight (faded)

| Boon | Lasts | Effect | Offered |
| --- | --- | --- | --- |
| +1 Max Heart | run | max hearts +1 & 1 heart back | up to 3 times |
| 2 Armor Next Fight | once | 2 temporary armors for the next fight only, taking fatal hits b4 the gold armor & the hearts; gone at its end | once at a time |
| Refill All Hearts | once | hearts back to max at once | never at full hearts; weight 1 (as the rest) w/ 1 lost, 1.8 w/ 2 or more lost (`FULL_HEAL_BIG_WEIGHT`) |
| Golden Fruit Sooner | run | the golden banana / melon waits x0.7 | once |
| +1 Fruit Damage | run | a thrown banana / melon hurts 1 more | up to 2 times, never at the first pick (from the 2nd win on), then as likely as the rest |
| Fruit Regrows Faster | run | arena fruit regrows in x0.75 the time, never under 2.5 s (`RegrowS`) | once |
| Next Boss -25% HP | once | the next boss's health x0.75 (ceil) | once at a time |
| Next Boss Slower | once | the next boss's wind ups, warnings, gaps & rests x1.2, its shots, slashes & dashes x0.88 | once at a time |
| Invincible 2s After Hit | run | 2 s (real) invincible after any fatal hit a heart or an armor takes, the monkey blinking; its icon the monkey's face in a glowing gold aura | once |
| -1 Max Heart, +2 Damage | run | the icon a heart top left, an arrow down to a melon bottom right, the same size (the heart turned into damage): max hearts -1, thrown fruit +2 damage | once, only w/ 4 or more max hearts & half or fewer of them left (weight 0.6) |
| Score x2, Next Boss Harder | run | every reward's points x2 for the rest of the run (`ScoreManager`; the climbed meters as they are), the next boss 1 Loop higher | once (weight 0.5) |

The once boons wait (`pending`) & take hold when the next fight begins (`HardcoreBuffs.BeginFight`, b4 its Loop & health are read), lasting through it; the rest last the run. Each roll weighs the boons still offerable (weight 1 unless noted). The numbers are kept mild on purpose: the fruit & golden waits never drop below about half, the slower boss only a fifth slower, no damage boon at the first pick. All the effects read 1 / 0 outside the hardcore run. A new scene clears the run's boons & hearts.

The hardcore run's wins give nothing else: no armor, no gloves; the win popup shows only "<BOSS NAME> DEFEATED!", and the Cobra King's crown bursts where it fell instead of flying to the monkey. The monkey wears a crown only while it has the gold armor (the armor's crown, `CobraKingArmor`), gone w/ the armor. In Normal Play the king's flown crown becomes that armor crown as it lands, so 2 crowns never stack.

## Known Gaps

- Mob tuning for the web escape and web geometry lives on scene components, not in a shared ScriptableObject; only the web density curve is in `WorldBalanceConfig`, and the falling cobra and great cobra numbers in `CobraBalanceConfig`
- Stamina is not linked to branch hits
- Hack key 3 (`HackPineappleSpawner.SpawnFallingCobra`) never calls `AttachToBranch`, so by the code its cobra stays hidden and never wakes
- `GameplayScene`'s Canvas holds 2 objects named `ProgressBar`, the climb progress and the web escape bar, so look them up by path
