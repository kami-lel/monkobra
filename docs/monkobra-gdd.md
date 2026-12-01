# Monkobra Game Design Document

Design intent for Monkobra: what the player does, why it is tense, and what makes it different. Technical detail lives in [CONTEXT.md](../CONTEXT.md), controls and setup in the [README](../README.md).

## Design Documents

This document holds the pitch, pillars and rules. The rest of the design lives beside it:

| Document | Holds |
| --- | --- |
| [Mechanic Research](mechanic-research-doc.md) | the reference games each core mechanic was studied from, and the twist Monkobra puts on each |
| [Design Matrices](design-matrices-doc.md) | the Twist and Mechanics Matrix, the Mechanic Interaction Matrix, and a Single Mechanic Challenge Matrix per core and supporting mechanic |
| [Tutorialization](tutorialization-doc.md) | how each mechanic is introduced, taught, and checked |
| [Level Design](level-design-doc.md) | the climb section by section, from the safe zone to Hardcore Mode, with the mechanic sketch |
| [Gameplay Loop](gameplay-loop-doc.md) | the complete run loop, from climbing and hazards to the grab and the end of a run |
| [Game UI](game-ui-doc.md) | every screen, the HUD, the boss and Hardcore panels, achievements, and the UI flowchart |
| [Analytics Metrics](analytics-metrics-doc.md) | the analytics methodology, the 7 metrics, their hypotheses, and the recorded findings |
| [Playtest Review](playtest-review-doc.md) | the raw notes of every in-class playtest, the Alpha and Beta survey findings, and the four Gold issues hypothesized from them |
| [DEVLOG.md](../DEVLOG.md) | the weekly prototype descriptions: each week's findings, fixes, and screenshots |

## Concept

Monkobra is a 3D endless climbing game. You are a monkey climbing an infinite tree while a cobra chases you from below. On the way up you dodge branches and reach out an arm to pick fruit, the only quick way to keep your stamina from running dry.

- Genre: 3D obstacle-running, turned vertical
- Reference Games: *Temple Run 2*, *Subway Surfers*, *Minion Rush*
- Timing Reference: the hold-and-release reach borrows from *Gold Miner*
- Camera: monkey held low in view, looking up the tree, the frame sliding toward the fruit while the arm reaches; a brief look down at the cobra when it acts, a follow of a thrown coconut, a higher, wider view during a pineapple leap
- Session: short runs, built for quick retries

### Logline

Monkobra is a 3D endless climbing game in which players guide a monkey up an infinite tree, dodge hazards, and time hold-and-release fruit grabs to manage stamina and escape a pursuing cobra, aiming to climb higher, earn more points, and improve their leaderboard ranking.

### Player Goals

- Climb as high as possible while managing energy and avoiding the pursuing cobra and other hazards
- Collect bananas, pineapples, and coconuts to earn bonus points, and use fruit abilities strategically to survive
- Defeat the Cobra King to earn the Golden Crown, which blocks one fatal hit
- Defeat the Spider King to earn the Silk Gloves, which let the monkey break free from spider webs twice as fast
- Continue climbing after the boss fights and beat your previous high score

The game has no fixed endpoint. Defeating each boss is a milestone, and overall success is measured by the final score earned through climbing, collecting fruit, and beating bosses.

### Game Description

Monkobra is a 3D endless climbing game in which players control a monkey moving up and around an infinite tree while escaping a pursuing cobra. Players manage stamina and avoid branches, rough bark, spider webs, and falling cobras. Fruit collection uses a timed hold-and-release interaction: players hold Space to extend an arm and release when the hand overlaps the fruit. Bananas restore stamina and award points. Pineapples restore stamina, award points, and launch the monkey upward. Coconuts award points and can be stored and thrown to temporarily freeze the pursuing cobra.

The climb has two boss fights. At 525 m players face the Cobra King, at 1,025 m the Spider King. In both fights, grabbed watermelons are automatically thrown at the boss while players dodge its attacks. The monkey has 3 hearts in a boss fight: a fatal hit first breaks the Golden Crown if the monkey wears it, and otherwise costs a heart. The monkey starts its first fight without the crown, and grabbing a golden watermelon gives it. When all hearts are lost, the player can revive by watching a mock advertisement, as many times as needed; declining the offer or letting it expire ends the run. Defeating the Cobra King grants the Golden Crown for the climb ahead and unlocks Hardcore Mode, a boss rush in which the two kings take turns every 100 m. Defeating the Spider King grants the Silk Gloves. After each win, the same run continues.

### Controls

| Input | Action |
| --- | --- |
| W, S | climb up and down |
| A, D | move around the tree |
| Space (hold, then release) | grab fruit |
| Space (press repeatedly) | escape a spider web |
| Space (double-tap) | throw a coconut; bat back the Spider King's web shots and slashes |
| Esc or P | pause |

Every alternative key, the touch and gamepad schemes, and the menu keys are in the [README](../README.md#controls) and [Input](input-doc.md).

## Design Pillars

- Pressure From Two Sides: the cobra climbs from below while stamina drains from within, so the player is never safe
- Earned Rewards: stamina comes only from a deliberate, timed grab, never from touching an item
- Risk Tied To Reward: every grab costs attention and exposes the monkey, so each banana is a gamble
- Readable Mistakes: the player can always tell why a run was lost, a late release, a branch, or a slow climb

## Genre Conventions

3D obstacle-running games share a set of tropes. Monkobra keeps most of them and changes how collecting works.

- Kept: constant pursuit, obstacles to dodge, penalties for collisions, success measured by distance, short replayable runs
- Changed: the character does not advance on its own, the player climbs, and the cobra supplies the forward pressure
- Replaced: passive pickup on contact is replaced by the grab, a skill action of its own

## Core Twist

The twist is **banana grabbing and stamina balancing**.

- Grab: hold the interact key to reach an arm toward a banana on a nearby branch, release at the right moment to pick it up
- Restore: a successful grab refills stamina by a large margin, offsetting the steady drain of climbing
- Balance: climbing costs stamina and grabbing takes focus away from dodging, so the player weighs escape against sustain

### Why It Matters

- Timing as a Skill: collection becomes a skill challenge, not a matter of positioning
- Stationary Vulnerability: the reach trades the genre's uninterrupted reflex sprint for a tense, exposed pause
- Three Demands at Once: escape (climb away from the cobra), sustain (grab bananas), and precision (time the release)

## Core Loop

```mermaid
graph TD
  Climb[Climb and circle the trunk] --> Dodge[Dodge branches and webs]
  Dodge --> Spot{Banana in reach?}
  Spot -->|no| Climb
  Spot -->|yes| Reach[Hold to reach, release to grab]
  Reach -->|hit| Restore[Stamina restored, points gained]
  Reach -->|miss| Exposed[Time lost, cobra closes in]
  Restore --> Climb
  Exposed --> Climb
  Climb -->|cobra close, coconut kept| Freeze[Double-tap: cobra frozen]
  Freeze --> Climb
  Climb -->|cobra contact| Lose[Lose]
```

## Resources and Pressures

- Stamina: the survival resource, drained by movement, restored by grabbing or slowly by resting, and an empty bar slows the monkey instead of ending the run
- The Cobra: a pressure that never relents, it climbs nonstop unless a coconut freezes it for a while, surges after each mistake, and ends the run on any contact
- Coconuts: a rare resource found higher up, kept instead of eaten, and spent with a quick double-tap to freeze the cobra and buy distance
- Height: both the goal and the measure of progress, the tree is endless, so the run is a race for the highest point
- Attention: the hidden resource, since every grab spends focus that dodging would otherwise use

## Mechanics

| Mechanic | Design Intent | Outcome |
| --- | --- | --- |
| Climb and Circle | free vertical movement and circling of the trunk, the main way to dodge | climbing costs the most stamina, circling less, descending none |
| Stamina | moving drains it, so every climb is a spend | standing still slowly restores it, a banana restores 35 of 100; at zero the monkey climbs at only 20% speed |
| Starting Zone | a safe place to learn moving and grabbing | the cobra stays still while stamina starts low (30%); once the monkey climbs out, the chase begins |
| Banana Grab | hold-and-release timing as its own skill check | a hit restores stamina and scores points, a release too early or too late grabs nothing and wastes time |
| Pineapple Leap | a rare branch fruit that trades the same grab risk for a burst of escape | a hit restores stamina and scores points, then both hands shoot up and pull the monkey past a set height, untouchable by hazards on the way |
| Coconut | a rare, higher-up fruit kept as a panic button, so a good grab can be cashed in when the cobra is close | scores double a banana and restores no stamina; a double-tap throws it down to freeze the cobra for 10 s, but its coil stays fatal |
| Branch Hit | punishes careless movement without ending the run | camera shake, brief loss of control, a drop down the trunk |
| Rough Bark | a hazard that slows instead of stopping, found from 100 m up | patches of rough bark slow the monkey while it touches them, always leaving a way around |
| Falling Cobra | a hazard from above that rewards watching the branches | hangs on the trunk, flashes red and drops when the monkey comes close or reaches for a nearby banana, sliding toward it; a hit has the same penalty as a branch hit |
| Spider Web | a forced stop that lets the cobra gain ground, and a clash with the grab since reaching is locked while stuck; from about 300 m up, more common higher up | holds the monkey until rapid presses fill an escape bar, then brief immunity from further webs |
| Cobra Chase | constant pursuit from below, its coil wraps the trunk so orbiting or dropping into it is as fatal as being caught from behind | its speed follows climbing progress and its distance below the monkey; branch hits, falling cobra hits and webs make it surge for a while; any contact with its body ends the run unless the Golden Crown absorbs it, breaking the crown and knocking the cobra back |
| Boss Fight | a goal and a change of rules at the two milestones of the climb | the Cobra King blocks the way at 525 m and the Spider King at 1,025 m; grabbed watermelons are thrown at the king while the monkey dodges with 3 hearts; a golden watermelon gives the Golden Crown |
| Spider King | a boss that moves and must be read, not only dodged | it shoots webs and slashes from afar and dashes at a monkey that comes close; a double-tap while a web shot or slash turns gold bats it back with the tail: a slash hurts the spider, a web shot sticks it in its own web; webs it leaves on the trunk trap like other webs, and a monkey left trapped gets wrapped |
| Hardcore Mode | a replayable boss rush for players who finished the main line | the two kings take turns every 100 m, each repeat harder; hearts carry over between fights and there is no revive |
| Boons | a roguelike choice that changes how a grab-and-dodge fight plays | after each Hardcore win the player picks 1 of 2, such as an extra max heart, armor for the next fight, more fruit damage, a weaker or slower next boss, a short invincibility after a hit, or a gamble that doubles the score but makes the next boss harder; while invincible, no attack, web, branch or falling cobra can hurt the monkey |
| Achievements | meta goals that reward risky and skilful play | 22 achievements reward boss wins, Hardcore feats, skilful play and a few hidden jokes; each pops up at the top of the screen the moment it unlocks |
| Score | rewards height and risk | points per new meter of maximum height and a bonus for each good deed: a banana (100), a pineapple (50) or a coconut (200) grab, freezing the cobra, passing a new height marker, escaping a spider web, and a bigger bonus for beating the Cobra King (1000) or the Spider King (2000); falling and climbing back earns no height points twice; Hardcore Mode multiplies every score by 1.5 |
| Difficulty | the climb gets harder as the monkey rises | branches, rough bark, spider webs and falling cobras grow denser higher up; height markers on the trunk show how far the monkey has climbed |

## Win and Lose

- Goal: no fixed endpoint; beating the Cobra King and the Spider King are the milestones of a Normal Play run, and the final score measures success
- Lose: the cobra touches the monkey on the climb; in a boss fight, the monkey's hearts run out and the revive is declined or expires; an empty stamina bar only slows the climb
- Result: the loss ends the run and shows the final score, height, fruit counts, and the leaderboard
- Modes: Normal Play is the full run, starting zone and both kings included; Hardcore Mode is a boss rush with a short climb between kings; both end only in a loss
- Normal Play: the Cobra King waits at 525 m and the Spider King at 1025 m, both fixed; past the Spider King difficulty takes a short ramp then a plateau, so the climb feels constant forever
- Hardcore Mode: the boss rush mode; starts at the base of the tree without the Golden Crown, as Normal Play does; the kings take turns every 100 m (Cobra King at 100 m, Spider King at 200 m, Cobra King at 300 m, ~), each repeat a new Loop
- Loop: 1 pass of a king's fight; the Loop counts up per king, so the Cobra King at 100 m is Cobra King Loop 1 and at 300 m Loop 2
  - Loop 1 plays exactly as that king's first fight in Normal Play; only Loop 2 and up change, each growing harder than the last
  - Loop 0 is the EASY fight, reached only through Normal Play's revive card
- Monkey Hearts: each boss fight starts the monkey with 3 hearts (fewer in later Hardcore Loops); a fatal fight hit is absorbed by the Golden Crown first, else costs 1 heart, and the monkey flies back to the fight start; 0 hearts lose the fight; the climb keeps its old rules (a great cobra catch ends the run, the Golden Crown saves once)
- Revive: in Normal Play a lost fight offers an unlimited revive after a mock ad: the Cobra King comes back at Loop 0 (EASY), the Spider King on the same Loop; Hardcore Mode has no revive, so a lost fight ends the run
- Boons: in Hardcore Mode the hearts carry over from fight to fight, and each win stops time on a choice of 2 boons, some lasting 1 fight, some the whole run; details in [Mobs](mob-doc.md#hardcore-boons)
- Hardcore Score: every score in Hardcore Mode is multiplied by 1.5 (`ScoreConfig`'s `hardcoreScoreScale`)
- Achievements: 22 feats unlock a toast & fill an Achievements page in the mode menu, a few hidden until earned; see [Technical Design Document](monkobra-tdd.md#achievements)
- Climb Between Kings: in Hardcore Mode the climb holds Normal Play's plateau difficulty from the starting zone exit on, the same at every Loop; each fight arena is 40 m tall, so 60 m of real climbing separates two fights
- Unlock: Hardcore Mode stays greyed out until the Cobra King has been beaten once or the Spider King's fight reached in Normal Play, remembered on the player's device; the first time the main line is done, a one-time card on the lose screen points to it

## Player Experience

The intended arc is steady tension broken by short bursts of risk. The player climbs while the stamina bar shrinks, spots a banana, and decides whether the pause is worth it. A clean grab feels like relief, and a mistimed one is paid for in cobra distance.

## Difficulty

- Ramp: branches, spider webs, and falling cobras are spread along the trunk by height against a density curve of the ramped difficulty, so each grows denser the higher the monkey climbs, at rates tuned in the balance config. Numbers are in [Mobs](mob-doc.md#placement-1)
- Stages by Height: in Normal Play each new hazard or fruit first appears alone at its own height (rough bark 100 m, pineapple 150 m, falling cobra 200 m, coconut 250 m, spider web 300 m), so players learn it before it mixes with the others; see [Level Design](level-design-doc.md)
- Falling Cobra Ramp: hangs dormant on the trunk, wakes when the monkey comes near, and falls while sliding toward the monkey's side. Numbers are in [Mobs](mob-doc.md#falling-cobra)
- Post Boss Plateau: after the Spider King the ramped difficulty climbs over the next 300 m then holds flat, so the run never keeps getting harder by height alone; through that stretch the great cobra's base speed rises from the monkey's top climb speed to 1.3 times it; Hardcore Mode holds that same value for its whole climb
- Boss Loops: Hardcore Mode's difficulty comes from Loops, not height; every Loop 2 and up grows each king's health, speed, minion waves or slash chains, and shortens its wind ups, while the monkey's hearts shrink toward 1; numbers are in [Balance](balance-doc.md#hardcore-loops)
- Future Work: broader scaling, such as cobra speed or hazard frequency, is not yet designed

## Analytics

The analytics methodology, the 7 metrics with their hypotheses, and the recorded findings are in [Analytics Metrics](analytics-metrics-doc.md); the system that records them is in [Analytics](analytics-doc.md).
