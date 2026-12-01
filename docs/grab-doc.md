# Monkobra Grab System

How the monkey reaches for and picks fruit: the detection zones, the arm reach, the release check, the pineapple leap, the camera framing, and the feedback. Design intent is in the [Game Design Document](monkobra-gdd.md), the wider system map in the [Technical Design Document](monkobra-tdd.md), and what a web does to a reach in [Mobs](mob-doc.md#trap-and-escape).

## Flow

```mermaid
graph TD
  Zones[DetectionZoneRelay x2] --> Fruit[UpwardFruitSensor]
  Fruit -->|reachable| Outline[FruitOutlineListener]
  Fruit -->|ReachSide| Cam[CameraRigManager]
  Press[Interact pressed] --> Arm[ArmController]
  Fruit -->|closest fruit on side| Arm
  Arm -->|hand overlaps fruit| Grabbable[SetGrabbableFruit]
  Grabbable --> Outline
  Release[Interact released] --> Arm
  Arm -->|overlap| Pickup[ScorePickup.TryCollect]
  Pickup --> Score[ScoreManager]
  Arm -->|overlap| Fly[FruitFlyEffect.Play]
  Fly -->|on landing, not a coconut| Stamina[StaminaBarController.AddStaminaByFruit]
  Arm -->|LeapOnGrab fruit| Leap[PineappleLeapController.Begin]
```

1. a banana enters a side's detection zone and becomes reachable
2. the player presses interact: the matching arm locks onto the banana closest to the monkey on that side and the camera frame shifts toward that side
3. while interact is held the arm keeps re-aiming at the locked banana every physics step while it stretches
4. on release, the grab succeeds only if the hand overlaps the banana at that instant

## Parts

| Script | Role |
| --- | --- |
| `Player/DetectionZoneRelay` | side-tagged trigger volume on the monkey that forwards enter and exit events |
| `Player/UpwardFruitSensor` | singleton (`I`) that keeps the reachable fruit per side, picks the reach side, and relays the grabbable fruit |
| `Player/ArmController` | one arm: hand-over-hand climb stroke, or the reach and the release check |
| `Player/MonkeyArmConfig` | reach speed and stroke tuning both arms read |
| `Player/MonkeyInputConfig` | the interact action both arms read and the camera polls |
| `Cameras/CameraClimbFraming` | shifts the climb camera's aim toward the fruit side while interact is held |
| `Environment/FruitOutlineListener` | three-tier outline and see-through ghost on a fruit |
| `Environment/BranchController` | shows the fruit its `BranchKind` names: a pineapple, a coconut, a banana, or none |
| `Scoring/ScorePickup` | on a fruit, hands its points to `ScoreManager` once and switches the fruit off |
| `Stamina/StaminaBarController` | `AddStaminaByFruit` restores stamina when a grab's flight lands |
| `FruitFly/FruitFlyEffect` | flies a grabbed fruit's sprite to its target, then calls back |
| `Environment/FruitFlyOnGrab` | on a fruit: which target and sprite its flight uses |
| `ItemPineapple/LeapOnGrab` | marks a fruit whose grab starts a leap |
| `ItemPineapple/PineappleLeapController` | on the monkey root: runs the leap |
| `ItemPineapple/PineappleLeapConfig` | the leap's distance, speed curve, hand rise, and landing grace |

## Detection

- Zones: two `DetectionZoneRelay` triggers (`LeftDetection`, `RightDetection`, under `Detections` on the monkey prefab) flank the monkey. Each forwards `Entered` and `Exited` with its side
- Filter: `UpwardFruitSensor` keeps only colliders tagged `FruitCollider`, in a set per side plus one entry-order list across both
- Reach Side: `ReachSide` is the side of the closest fruit across both zones, left when none is in reach; a fruit in both zones takes the side of the monkey's right vector it lies on. Only the arm on that side reaches
- Closest Fruit: any fruit in a zone is grabbable, and the target is the one nearest the monkey by 3D distance from the `_Monkey` root to the fruit collider's bounds centre, the older entry on a tie. `UpwardFruitSensor` re-evaluates it every physics step, so the choice follows the climb
- Reach Events: `FruitReachChanged` fires when a fruit enters or leaves both zones combined, so a fruit in the other zone still counts as reachable
- Reach Target: `ReachTarget` is the single fruit a reach would aim at, the closest on `ReachSide`, and `ReachTargetChanged` fires when it changes. While an arm reaches, `SetLockedTarget` pins it to the aimed fruit, so a closer fruit never steals the outline. Only that fruit is outlined
- Removal: a grabbed fruit is switched off inside a zone, where its trigger exit may never fire, so `RemoveFruit` clears it from both sides explicitly

## Reach and Release

`ArmController` has two modes on one `ConfigurableJoint`, and writes only the joint's drive targets, never its configuration.

- Climb Mode: while move input is held the arm sweeps a stroke, the two arms half a cycle apart, and the linear axis is locked
- Reach Mode: pressing interact on the matching side starts the reach. The locked fruit is chosen once, but the aim is re-pointed at it every physics step, so the arm follows the climb, turning at `ReachAimSpeedDeg` (0 snaps), while it stretches at the configured speed up to the joint's linear limit
- Release: `TryGrabFruit` runs on release. It does nothing if the game is paused or over. The grab succeeds only if `Physics.ComputePenetration` finds the hand collider overlapping the aimed fruit at that instant
- Lost Fruit: if the locked fruit is switched off or destroyed mid-hold, the arm drops it: the pin clears, no fruit counts as grabbable, and the release grabs nothing
- Miss: a release before the hand reaches the fruit, or after it stretched past, grabs nothing. The log names it as too short or too long. The arm then pulls back, and the cost is time spent exposed
- Grabbable Cue: while reaching, the arm reports the fruit under the hand through `SetGrabbableFruit`, so the outline can tell the player a release would grab it
- Hand Contacts: only collisions on the hand collider count as the hand's, and the arm ignores collisions with the body's own colliders

## On a Successful Grab

1. `ScorePickup.TryCollect` refuses if the game is over, paused, or the fruit was already collected. Otherwise it hands its reward to `ScoreManager` once, scored and counted by its `PickupKind`, a banana or a coconut, and switches the fruit off. A fruit with no `ScorePickup` is just switched off, from the object holding its `FruitFlyOnGrab` when it has one, so a model beside the collider goes too
2. every collider of that fruit is removed from the detection sets
3. `FruitFlyEffect.I.Play` launches the fruit's sprite from where the fruit sat, see [Fruit Fly](#fruit-fly)
4. on landing, `StaminaBarController.I.AddStaminaByFruit` restores stamina, capped at the maximum, and works from empty too; its `FruitConsumed` punches the bar. With no effect in the scene the restore runs at once. A coconut restores nothing, see [Coconut](#coconut)

Score lands at the grab (step 1), stamina one flight later. A fruit with `LeapOnGrab` also starts a leap at the grab, see [Pineapple Leap](#pineapple-leap).

## Pineapple Leap

A pineapple restores stamina like a banana but scores its own reward (`ScoreConfig`'s `pineapplePoints`, half a banana's) and no banana count. Its grab also skips a set height. `PineappleLeapController` on the monkey root runs these phases in physics steps, so a pause freezes them:

1. Hands Up: `RunController.SetLeaping(true)` is called, which also ends the starting zone, as a leap may carry the monkey past its exit. `MonkeyController.IsHeld` stops input, drain, and slip, and any stun is cleared. Both arms go kinematic with collisions off and rise to a point above the shoulder, the leap distance plus the arm's rest length, past the joint's reach, and `StretchVisual` spans the arm to the hand
2. Pull: `PullTo` carries the body straight up its ring, its speed re-read each step from the speed curve by the time since the pull began. A curve reaching 0 still finishes the leap at a small floor speed
3. Landing: at the target the hold releases and the arms return to their joints, at rest length again. Control is back, while hazards stay off for the landing grace
4. End: `SetLeaping(false)`, after which a fruit can be grabbed for a new leap as usual; a grab during the grace starts one at once

- Refused: a grab cannot start a leap while `IsHeld`, ie held by a web, so the release grabs nothing and the pineapple stays. This covers the forced release when a web catches a reaching monkey
- Interact: a press does nothing while the hands are up or the body is pulled
- Hazards: each one checks `IsLeaping` in its own code, see [Mobs](mob-doc.md#during-a-pineapple-leap). The body's physics stay on, so the detection zones keep reporting exits and fruit left below leaves the reachable sets
- Height: the distance score and the trunk height markers follow the monkey, so a leap counts as climbing

For a quick test press the [hack key](monkobra-tdd.md#hack-shortcuts) that spawns a pineapple branch straight above the monkey.

## Coconut

A rare fruit from higher up, kept instead of eaten: it scores more than a banana, restores no stamina, and is thrown to freeze the great cobra.

- Supply: a coconut hangs on a branch of the coconut kind (`Branch_Coconut`, a variant of the branch prefab), placed by `TreeSegmentController` like the other 3 kinds from the `TrunkScatter` items of its height range, spaced along the trunk by `coconutBranchDensityCurve` (`WorldBalanceConfig`) at each height's ramped difficulty, its zero stretch setting where coconuts begin. `BranchController.Setup` hangs the `Coconut` prefab (`fruitPrefab`) with its top pivot on the stem's lower tip; webs rolled later keep clear of it by its `FruitCollider` tag
- Grab: the same reach and release as a banana, with the same outline style, in its own hue; its `ScorePickup` is of kind `Coconut`, so `ScoreManager` adds the coconut points of `ScoreConfig` and raises `CoconutCollected` instead of counting a banana
- No Stamina: `ArmController` gives a coconut's flight no restore, so its sprite flies to the counter and only pops the icon
- Count: `CoconutManager` (on the `RunController` prefab) adds one per `CoconutCollected`; the count lives in the scene, so a restart's reload empties it
- Use: the `UseCoconut` input action, a double-tap of Space, E, or the gamepad north button, spends one and throws it: a `CoconutProjectile` falls straight down from just below the monkey at `coconutThrowSpeedU`, and when it touches the cobra or has fallen `coconutThrowDistanceU` the manager calls `CobraMotor.TryFreeze` for `cobraFreezeDurationS`, so the freeze starts at the landing, not at the tap, see [Mobs](mob-doc.md#coconut-freeze). One coconut flies at a time, and a pause holds it in the air. `UseCoconut` is an action of the Input Actions asset with a MultiTap interaction (2 taps, each press short, the gap between them short), so its timing and keys are edited in the asset, and a held reach never completes it. `CoconutManager` enables the action and listens to its `performed` event; the grab (`Interact`) is a separate action on the same keys, so a tap near fruit reaches like any short press and grabs only fruit already under the hand
- Refused: a double-tap does nothing outside a live run (the starting zone counts, the tutorial and the lose screen do not), while paused, in a boss fight (from its start to its reward, `HardcoreBossRush.IsFightOn`, as a double-tap there is a parry or a grab), while a web holds the monkey, or within `webEscapeGraceS` of an escape, so mashing out of a web never spends one; while the cobra is already frozen nothing is spent and "Cobra is already frozen" shows
- HUD: every part starts inactive in its prefab and an owner switches it on, since a script on an inactive object never runs. `CoconutManager` switches on `UI/CoconutHUD` (`CoconutWidget`: icon, count, dimmed at x0, and a "Double-tap Space" hint under it, flashing when the cobra surges, until the first use of the session) at the first coconut of the scene, and the `FreezeTimerHUD` prefab under `UI` (`FreezeTimerWidget`: countdown and shrinking bar) only while the cobra is frozen in a run. `CoconutMessageWidget` on `UI/CoconutMessage` stays active and hands the center prompts to `PopUpManager` ([PopUps](pop-up-doc.md)): the double-tap teaching on the first coconut, the freeze, a refused second one, and the thaw. The widgets are passive views reading the manager

For a quick test use the [hack key](monkobra-tdd.md#hack-shortcuts) that spawns a branch bearing a coconut straight above the monkey.

## Fruit Fly

`FruitFlyEffect` (singleton `I`) sits on `FruitFlyLayer`, a full-stretch child of `UI`, and flies a semi-transparent pooled `Image` from the fruit's screen point to its target.

| Target | Fruit | Flies To |
| --- | --- | --- |
| `EnergyBar` | banana (no `FruitFlyOnGrab`) | the `StaminaBar` |
| `TopRightCounter` | `Coconut` | the icon of `CoconutHUD` |
| `Monkey` | `Pineapple` | the monkey, found as the `MonkeyController` at start |
| `ArmorMark` | golden watermelon (both boss arenas; `BossFightHud.FlyArmor`, a gold armor sprite) | the armor mark beside the boss fight hearts (`BossFightHud.ArmorMarkTarget`); the armor counts as worn at once, its mark pops in on landing |

- Per Frame: the target's screen point is re-read every frame, so a punching bar or a moving camera never strands the sprite
- Time: the flight runs on scaled time, so a pause freezes it
- Run End: a loss drops every flight without its callback, and a restart reloads the scene, so a cut flight never restores into the next run
- Sprite: a fruit's `FruitFlyOnGrab` may name one; otherwise the effect's default, and a blank square while none is set

## Camera

`CameraClimbFraming` on the climb camera polls the interact action, never enabling or disabling it. At the press it picks the side once: right if only the right side has fruit, left if the left has any, no shift when neither has; the side holds until the release, so the view never flips while the key is held. The aim point slides toward that side, with no camera cut and no field of view change. If a web traps the monkey, the interact action is disabled, which counts as a release for the camera too. The other views are the event shots of the [Technical Design Document](monkobra-tdd.md#camera).

## Feedback

`FruitOutlineListener` adds extra material slots in three tiers. Each tier is a hue per fruit kind at a concentration: the lower the tier, the thinner the outline: Normal is muted, Reachable is whitish, Grabbable is fully saturated. Widths are in world units, the same for every fruit and the monkey, so a scaled model never thickens it.

| Tier | When | Priority | Width | Concentration |
| --- | --- | --- | --- | --- |
| Normal | at rest, no hand near | lowest | 0.018 u | muted (S 0.45, V 0.80) |
| Reachable | the fruit is `ReachTarget`, the one a reach would aim at | middle | 0.065 u | whitish (S 0.18, V 1.0) |
| Grabbable | a hand overlaps the fruit, so a release would grab it | highest, wins | 0.090 u | saturated (S 1.0, V 1.0) |

Hues: banana 48 deg (yellow), pineapple 35 deg (orange-gold), coconut 22 deg darkened by a value scale of 0.65 on its Normal and Grabbable tiers (brown, so it never reads as the orange pineapple), melon 345 deg (reddish pink, worn by the arena melons of both kings: they grow from `Prefabs/Environment/Branch_Watermelon`, a Prefab Variant of `Branch_Banana` whose listener kind is `Melon`, built by `Monkobra > Build > Watermelon Prefab` and held by each king's `WatermelonBranchPrefab`; the golden melon still wears the thick gold outline). Every number lives in one asset, `Settings/FruitOutline/FruitOutlineStyle.asset` (`FruitOutlineStyle`): retune the widths, the tier S and V, a hue, the monkey look or the ghost there, no code change. `FruitOutlineStyle.GetTierMaterial(kind, tier)` builds and caches 1 shared hull material per fruit kind and tier, so every banana shares one. The hull shader is `Shaders/Outline/OutlineHull`, hand written, which cancels the object's scale so the width stays in world units; it keeps the property names `_Outline_Color` and `_Outline_Width`, which the boss golden fruit sets.

The listener sits on the object holding the fruit's collider and outlines the meshes under it, or under its `meshRoot` when set, as on the `Pineapple` prefab, whose `PineappleCollider` and `PineappleModel` are siblings. Each prefab's listener holds the style asset and its fruit kind, set by `Monkobra > Build > Outline Prefab Wiring`, never by hand in prefab YAML.

**Whole-fruit silhouette**: a fruit of several meshes (the banana bunch) is outlined once round the whole shape, not once per part. Every fruit mesh also wears a shared mask slot (`Shaders/Outline/OutlineMask`, drawn just before any body or hull) that marks the fruit's body in stencil bit 8; the fruit hulls skip those pixels, so no outline shows between parts. The monkey does the same on its own bit 16 (`Outline_MonkeyMask`, wired by `Monkobra > Build > Outline Prefab Wiring` into `MonkeyOutline.maskMat`), so a fruit and the monkey never hide each other's outline. The boss golden fruit wear the fruit mask too.

**See-through ghost**: a third slot on every fruit mesh, in every tier, drawn by `Shaders/Outline/OutlineSeeThrough` only where something nearer covers the fruit (depth test Greater, no depth write). The player sees a hidden fruit through the trunk, a branch or the monkey: a misty halo round the fruit, 0.1 alpha next to it and fading to nothing 0.14 u out on a Gaussian curve (sigma 0.9, so it reads out of focus), while the fruit's own shape is cut out (a stencil pass marks the hidden fruit, the halo pass skips it), steady with no pulse. Its color is the Reachable one of the fruit, or the Grabbable one while grabbable. It relies on the occluder writing depth, so a transparent occluder would not hide a fruit.

**Golden fruit**: the boss golden banana and melon clone `Materials/Outline/Outline_Banana_Grabbable.mat` (the Grabbable width), set the gold color and scale the width by `goldenOutlineWidthScale`, as before.

The monkey wears the same outline always on, in cream: `MonkeyOutline` adds `Materials/Outline/Outline_Monkey.mat` to the skinned model's renderers at start, 0.040 u. Tune it in `FruitOutlineStyle`, then run `Monkobra > Build > Outline Materials`.

Menu: `Monkobra > Build > Outline Materials` writes the style asset, the monkey, ghost and golden base materials.

## Fruit Supply

Fruit comes from branches, not its own spawner: each branch is one of 4 kinds (empty, banana, coconut, pineapple), a prefab variant per kind, so a branch bears 1 fruit or none. `TreeSegmentController` rolls each kind from its own curve and instantiates its prefab; `BranchController.Setup` then keeps the stem, scales it between 0.5x and 2x, and turns the fruit randomly. A banana is the banana child; a pineapple or coconut is its `fruitPrefab` spawned on the stem with the banana child switched off; an empty branch disables both banana and stem. Branch density and kind mix by height are in [Mobs](mob-doc.md#placement).

## Tuning

The reach extend speed and the aim turn speed (`reachAimSpeedDeg`, deg/s, 0 snaps) are in `Settings/Player/MonkeyArmConfig.asset`, the maximum reach is the linear limit of the `ConfigurableJoint` on the `Arm` prefab, and the stamina and points per banana are in `Settings/Player/PlayerBalanceConfig.asset`. The branch kind density curves (`emptyBranchDensityCurve`, `bananaBranchDensityCurve`, `coconutBranchDensityCurve`, `pineappleBranchDensityCurve`) are in `Settings/Environment/WorldBalanceConfig.asset`; the leap distance and speed curve, the time the hands take to rise (`armExtendS`), and the landing grace (`landGraceS`) are in `Settings/Player/PineappleLeapConfig.asset`. The fruit flight's duration, look, and easing are in `Settings/FruitFly/FruitFlyConfig.asset`; its duration also delays the stamina restore. The coconut's start height, chance per segment, score multiplier, freeze time, and double-tap timing are in the Coconut group of `Settings/Player/PlayerBalanceConfig.asset`.

## Known Gaps

- A miss costs no stamina, only exposure
- Scenes without a `ScoreManager` restore stamina on a grab but score nothing, see [Score](monkobra-tdd.md#score)
- A double-tap near fruit briefly reaches, like any short press, before the coconut is spent
- A leap may land overlapping a web or a falling cobra: both act normally once the grace ends if the monkey is still inside
