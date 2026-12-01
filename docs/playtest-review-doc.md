# Monkobra Playtest Review

The raw notes of every in-class playtest, and the Alpha and Beta survey findings, in date order, then the four issues hypothesized from them for Gold. What each week changed in answer is in the [DEVLOG](../DEVLOG.md); the recorded session data is in [Analytics Metrics](analytics-metrics-doc.md#alpha-analytics-findings).

## Playtest 02026-10-13 (Pods, in Class)

Build: Monkobra `0.9.0`

Controls and Tutorial:

- Players got stuck near the beginning
- The grabbing mechanic was unclear. Players did not realize they needed to hold the space bar
- Some players tried to click the bananas with the mouse
- Players did not notice or use the stamina bar

Goal and Progression:

- Players were unsure about the goal and whether the game continued indefinitely
- Escaping the snake and avoiding obstacles were not clearly communicated

Professor's Feedback:

- The game lacked a clear sense of progression

## Playtest 02026-10-27 (Pods, in Class)

Build: Monkobra `1.0.0-alpha.2`

Player 1:

- Kept climbing without an incentive to collect bananas in the tutorial area
- Progressed beyond the tutorial area before learning the grabbing mechanic
- Suggested adding a flyover introduction

Player 2:

- Assumed that an empty stamina bar meant death, so they kept collecting bananas. Previous experience with the game may have influenced this assumption
- Died when multiple obstacles, including falling snakes and webs, appeared together
- Encountered a bug: staying near a banana after being hit by a falling snake caused repeated hits and continuous falling
- Was unsure about the goal and assumed it was simply to keep climbing
- Seemed bored during the middle and later stages

## Playtest 02026-11-03 (Pods, in Class)

Build: the class playtest build

Player 1:

- Suggested providing more stamina for climbing and delaying the cobra's start by one second
- Did not realize the starting area was safe and that the cobra would not chase them there
- Interpreted the game as similar to *Temple Run*, with bananas as collectibles and stamina decreasing over time
- Could not tell how long to hold the space bar to grab a banana
- Held the space bar too long, causing the hand to move past the banana
- Thought the falling snake was another chasing enemy rather than an obstacle
- Did not understand each fruit's function, including whether the pineapple provided a special ability
- Did not recognize the blue objects or understand their purpose

Player 2:

- Also struggled to judge how long to hold the space bar
- Only discovered the arm's maximum reach later in the session
- Noticed the snake approaching from below, but the mechanic needed clearer explanation

Professor's Feedback:

- Make the different levels or stages more recognizable. Fruit placement currently appears random
- Give players strategic reasons to choose when to collect bananas, pineapples, or coconuts

## Playtest 02026-11-17 (Pods, in Class)

- Player 1: players who have not encountered spider webs earlier may not know what to do when they reach them in the boss stage. Add a brief story sequence to introduce the mechanic
- Player 2: the boss stages are too difficult. Even the first stage was challenging, with only one of the five players able to complete it
- Player 3: there was a long stretch with no items between the two boss encounters. Adjust the random item generation algorithm to distribute items more evenly
- Player 4: the tutorials for both boss stages need clearer, more complete instructions
- Player 5: the camera feels better than in the previous version, and motion sickness has been significantly reduced

## Playtest 02026-11-24 (in Class)

Player 1:

- The branches are too similar in color to the tree trunk, making it easy to miss branches that need to be avoided. Solution: change the branch color to make them stand out more clearly from the trunk
- The boss attacks too frequently, leaving insufficient time to grab watermelons and use them to attack the boss. This makes the level overly difficult. Solution: reduce the boss's attack frequency to give players more time to collect watermelons and counterattack

## Alpha Survey Findings

The Alpha survey (*Peel Five - Alpha Prototype Feedback*) received 11 responses.

![Alpha survey rainbow sheet: each row an issue, each column a respondent (P1 to P11)](../devlog-assets/wk10-alpha-survey-rainbow-sheet.png)

Four respondents rated the game as somewhat or very easy to learn, four rated it as somewhat difficult, and three selected neutral, indicating mixed experiences with onboarding.

Recurring feedback concerned banana grabbing. Respondents described uncertainty about extending the arm, difficulty collecting bananas, and a need for clearer instructions and feedback. Four respondents also reported dizziness or nausea associated with camera movement, shaking, or transitions between climbing and grabbing.

Difficulty feedback varied: some respondents found the cobra too fast or difficult to escape, while another felt that difficulty increased too slowly. Some objective descriptions referred to reaching the top, suggesting that the endless-climbing goal was not consistently understood.

Positive feedback highlighted the stretching-arm mechanic, the climbing concept, and the tension of escaping spider webs. Respondents also requested additional power-ups and more benefits from collecting fruit. These findings support clearer grab tutorialization, improved camera comfort, clearer communication of the endless objective, and further testing of difficulty progression.

## Beta Survey Findings

![Beta survey rainbow sheet: each row an issue, each column a submission, with the total per issue](./playtest-review-doc-assets/beta-survey-rainbow-sheet.png)

The Beta survey received 52 submissions, including two repeat submissions. On the rainbow sheet, the widest rows are Want More Fruits / Power-ups (11), Grab Timing / Reach Length Unclear (10), and Tutorial / Onboarding Unclear (8), followed by Boss / Difficulty Too Hard or Spiky, Want More Obstacle / Mechanic Variety, and Want More Boss Fights (7 each). Recurring concerns included unclear fruit-grab timing, brief coconut instructions, and difficulty recognizing falling snakes. Falling snakes and spider webs were each selected as sources of pressure in 48.1% of submissions, while missing a grab was selected in 23.1%.

Difficulty feedback varied. Some respondents found the cobra too slow, while others reported a difficult boss fight or a sudden difficulty increase afterward. One described long gaps without fruit between bosses, and another reported lag. Positive feedback highlighted boss fights and fruit abilities, with pineapple named in 67.3% of submissions to the satisfying-item question. These findings identify grab clarity, hazard readability, difficulty progression, and performance as priorities for Gold improvements.

## Hypothesized Issues from Feedback (Gold)

### Hypothesized Issue \#1: Grab Release Timing

*The fruit grab gives no clear signal of when to release Space, so players miss fruit they believe they reached.*

#### Significance

The hold-and-release grab is our core twist: bananas are the only stamina refill, and the pineapple, the coconut and both kings' melon throws all reuse the same input. A player who cannot judge the release misses every fruit mechanic built on it, and blames the controls rather than their own timing.

#### Feedback/Data points

* Missing a Grab was picked as a source of pressure in 12 of 52 Beta survey submissions (23.1%), and 17 submissions (15 respondents) described the grab as unclear in their own words: "My first three grabs failed because I let go too early... nothing tells me how long to hold or shows the moment it has reached the banana", "The white and yellow outlines are too similar, making it hard to tell when a fruit is within grabbing range", and "It was hard to tell how long to hold Space, so I'd overshoot the banana".
* On the Beta survey rainbow sheet, Grab Timing / Reach Length Unclear (No Cue) is the widest problem row at 10 submissions, with Grab Hit Detection Inconsistent (6) and Hold-Space Controls Awkward / Hard (6) beside it: 22 marks on the grab, more than any other part of the game.
* The same respondents liked the mechanic itself ("The hold-and-release fruit grab is really satisfying and a bit addictive once you get the timing"), and several asked for "a clear cue when the hand overlaps a reachable fruit", which points at the missing feedback, not at the input.
* Metric \#7 (Event Counts per Run) and the Score Split pie: in the Alpha Analytics Findings all 5 recorded runs had zero banana pickups. In 1.0.0-alpha, 58 of 207 runs (28%) still ended with no banana, at 2.5 bananas per run. By the Beta survey builds (1.0.0-beta to 1.0.0-beta.3) pickups had risen to 7.3 per run, yet 8% of runs still ended with none, and the recorder logs no failed release, so every miss the survey describes is invisible in the data. Sessions: https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-alpha and https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta, https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.2 and https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.3. Examples of runs ending with no banana: https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-alpha/02026-10-19_17_45_50.md and https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-beta.3/02026-11-15_22_39_45.md.
* The Alpha survey (11 responses) already showed banana grabbing as the widest row of the rainbow sheet, and in both the 02026-10-13 and 02026-11-03 playtests players could not tell how long to hold Space, and found the arm's maximum reach only late.

#### Potential Fixes

1. Make the release moment visible: a distinct outline when the hand overlaps the fruit, clearly apart from the outline of a fruit merely in reach
2. Widen the grab tolerance, so a release just short of the fruit still counts
3. Replace hold-and-release with a single tap that grabs the nearest fruit automatically

#### Implemented Solution

We rebuilt the fruit outlines into 3 uniform tiers in one asset (FruitOutlineStyle): a thin, muted outline at rest, a whitish 0.065 u outline when the fruit is the one a reach would aim at, and a fully saturated 0.090 u outline in the fruit's own color the moment the hand overlaps it, so a release grabs. Fruit hidden behind the trunk shows a soft halo, and the first-grab popup now points at the nearest visible fruit. This solution was chosen because respondents enjoyed the hold-and-release skill and only lacked a cue for when to let go; a single-tap grab would have removed the mechanic they liked, and the grab zone had already been enlarged after the 02026-11-03 playtest.

We can test the efficacy of this adjustment by adding a Grab Miss event (a release that grabs nothing) to the analytics, graphing misses per successful pickup for each run, and checking that the ratio falls and that fewer survey submissions pick Missing a Grab than the 23.1% before the fix.

![Before: the reachable and grabbable outlines were both white, told apart only by width](../devlog-assets/wk8%20Screenshot%202026-10-12%20165048.png)
Before: the reachable and grabbable outlines were both white, told apart only by width

![After: the first-banana popup names the input and points at the nearest banana, whose outline turns saturated once the hand overlaps it](./tutorialization-doc-assets/first-banana-prompt.png)
After: the first-banana popup names the input and points at the nearest banana, whose outline turns saturated once the hand overlaps it

### Hypothesized Issue \#2: Falling Snake Readability

*The falling snake is hard to recognize, so players cannot tell what hit them or how to avoid it.*

#### Significance

Falling snakes are the main hazard from above and grow more frequent with height. A hit knocks the monkey down the trunk and makes the Great Cobra surge, so a hazard the player cannot read turns into losses they cannot explain, which breaks our Readable Mistakes pillar.

#### Feedback/Data points

* Falling Snake was picked as the hazard that made players feel most pressured in 25 of 52 Beta survey submissions (48.1%), tied for first with spider webs.
* On the Beta survey rainbow sheet, Falling Snake Unclear / Hard to Dodge holds 6 submissions.
* 5 respondents could not tell what it was or how it worked: "the green stuff hung on the tree (It is a snake or something else?)", "What does the green thing in the middle of the branch do?", "I didn't really understand what those green things were that attacked me on the tree, I thought the serpent was below me", "The dropping snake on tree doesn't look like snake", and "I dont understand how the falling snake works".
* Metric \#1 (Death Cause): a falling snake hit is recorded as a Branch hit, since its hit capsule is tagged Branch. In 1.0.0-alpha.2 the Branch slice caused 50 of 111 losses (45%), the largest share after the Great Cobra itself. Metric \#7 still counted 1.9 Branch knock-downs per run in the Beta survey builds (1.0.0-beta to 1.0.0-beta.3). Sessions: https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-alpha.2 and https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta, https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.2 and https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.3. Examples: https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-alpha.2/02026-11-13_16_10_27.md (a loss to a Branch hit) and https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-beta.3/02026-11-15_12_49_20.md (25 Branch knock-downs in 3 runs).
* In the 02026-11-03 playtest, a player took the falling snake for a second chasing enemy rather than an obstacle.

#### Potential Fixes

1. Give the falling snake a body that reads as a snake at a glance: a hooded head, eyes and a coiled body on its branch
2. Add a sound warning, so the snake is heard before it drops
3. Let the first falling snake hit cost nothing, as a lesson
4. Slow its sideways tracking, so it is easier to dodge

#### Implemented Solution

We replaced the bead-chain falling snake with a cartoon snake: a hooded head with eyes, a smooth body coiled round its branch, and a proximity hiss along its whole body. It still pulses red during its warning before it drops, and it now matches the Great Cobra's cartoon look, so both read as snakes. This solution was chosen because the survey complaint was recognition ("what is the green thing"), not difficulty, so changing how the snake looks and sounds fixes it without touching the balance; a free first hit would add one more tutorial step, and slower tracking would weaken a hazard many respondents enjoyed dodging. The same pass made falling snakes cheaper to draw (8.4 to 4.2 ms a frame), which also answers the one lag report.

We can test the efficacy of this adjustment by recording falling snake hits as their own event, apart from branch hits, graphing them per 100 u climbed for each build, and asking in the next survey what the green hazard is.

![Before: the falling snake was a chain of green beads hanging over the trunk](../devlog-assets/wk8%20Screenshot%202026-10-12%20165130.png)
Before: the falling snake was a chain of green beads hanging over the trunk

![After: a hooded cartoon snake with eyes, coiled on its branch](../devlog-assets/wk15-cobra-warning-close-after.png)
After: a hooded cartoon snake with eyes, coiled on its branch

![After: 0.5 s into its fall, uncoiling off its branch toward the monkey below](../devlog-assets/wk15-cobra-falling-after.png)
After: 0.5 s into its fall, uncoiling off its branch toward the monkey below

### Hypothesized Issue \#3: Boss Difficulty

*The boss fights are too hard for a first attempt, and difficulty jumps after the Cobra King.*

#### Significance

Beating the kings is the goal of Normal Play and unlocks Hardcore Mode, and the boss fight was the most liked part of the Beta (named in 21 of 52 submissions). If most players stall at the first king, the goal becomes a wall and the content they enjoy most is the part they cannot get past.

#### Feedback/Data points

* In the 02026-11-17 playtest, only 1 of 5 players cleared the first boss stage, and players asked for clearer, more complete boss tutorials; in the 02026-11-24 playtest, a player found the boss attacked too often to grab watermelons and strike back.
* On the Beta survey rainbow sheet, Boss / Difficulty Too Hard or Spiky holds 7 submissions, as many as Want More Boss Fights (7): players want the fights, but cannot get through them.
* Beta survey: "the boss is too difficult", "the boss fight is sometimes frustrating", "The boss fight felt really hard, and if you hadn't run into spider webs before, you wouldn't know what to do in the boss stage", "I would love to see a little bit more progression before the difficult boss fight", and "a very sudden increase in difficulty with the obstacles being spawned after the king cobra fight".
* Metric \#3 (Highest Height vs Run): in the Beta survey builds (1.0.0-beta to 1.0.0-beta.3), 19 runs peaked inside the Cobra King arena (500 to 560 u), that is, the run ended in or right after the fight. In 1.0.0-beta.4, the first build with both kings, the recorded event counts show 23 Cobra King fights, only 14 Spider King fights reached, and 6 Spider King wins. Sessions: https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta, https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.2 and https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.3, and https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.4. Examples: https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-beta.3/02026-11-15_22_16_04.md (a run peaking in the Cobra King arena) and https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-beta.4/02026-11-23_18_53_43.md (2 Cobra King fights, then a lost Spider King fight).

#### Potential Fixes

1. Lower the kings' health and attack frequency, with longer rests between attacks
2. Teach every attack before it can hurt: an intro, attack signs, and stop-time lessons
3. Make a lost fight cheaper: revive straight into the fight at an easier level, or a checkpoint at the boss
4. Give the monkey more protection in the arena, such as extra hearts or armor

#### Implemented Solution

We made both kings fairer and taught them. The Spider King crawls slower, rests longer, starts above the monkey, and in Normal Play slashes one at a time; the Cobra King went from 12 to 8 health. Each fight now opens with an intro cut scene and a short wait before the first attack, every boss attack shows a standard attack sign, the Spider King's parry is taught by stop-time lessons and tip popups, a forced Spider King web intro on the climb teaches the web escape before the arena, and a revive goes straight back into the fight, the Cobra King at EASY. This solution was chosen because players loved the boss fights, so we kept the attacks and the structure and removed the two causes they named, attacks coming too fast and missing instructions; players who wanted a harder fight get it in Hardcore Mode, where every repeat of a king grows harder.

We can test the efficacy of this adjustment by graphing, for each build, the boss fights started against those won for each king (Cobra Fight Start, Spider Fight Start, Spider Win, and the revives), and checking that the win share rises and that fewer runs peak inside the arenas on Metric \#3.

![Before: the Cobra King fight had no intro, and danger zones were the only warning of an attack](../devlog-assets/wk12-boss-fight2.png)
Before: the Cobra King fight had no intro, and danger zones were the only warning of an attack

![Before: the first Spider King, with short rests, a fast crawl, and rows of slashes](../devlog-assets/wk14-spider-king-fight.png)
Before: the first Spider King, with short rests, a fast crawl, and rows of slashes

![After: each fight opens with an intro cut scene, then the boss name, the hearts, and a lesson popup on how to throw a melon](../devlog-assets/wk15-boss-intro-end.png)
After: each fight opens with an intro cut scene, then the boss name, the hearts, and a lesson popup on how to throw a melon

![After: time stops on the first gold bullet until the player parries it](./tutorialization-doc-assets/spider-king-parry-lesson.png)
After: time stops on the first gold bullet until the player parries it

### Hypothesized Issue \#4: Goal and Progression

*Players do not know what they are climbing toward, so the endless climb feels aimless and they stop early or lose interest midway.*

#### Significance

A run is built for quick retries, and a retry needs a reason. Without a goal, the climb has no milestone to aim for, the middle of the tree has nothing new to look forward to, and the score alone does not pull a player into another run. The professor named this directly: the game lacked a clear sense of progression.

#### Feedback/Data points

* On the Alpha survey rainbow sheet (11 responses), the top row is "No Realize/Confused about Endless Game / Purpose of Game", and respondents described the objective as reaching the top of a tree that has no top.
* In the 02026-10-13 playtest, players were unsure about the goal and whether the game continued indefinitely, and the professor said the game lacked a clear sense of progression; in the 02026-10-27 playtest, a player took the goal to be simply climbing and seemed bored in the middle and later stages.
* The doubt carried into the Beta survey: the rainbow sheet holds No Sense of Progress / Goal (3) and Want Checkpoints / Save Progress (2), and one respondent wrote: "Not sure how much you have left of the tree to reach the top, I only see a score. Also, not clear if there are different levels or checkpoints where the game gets harder."
* Metric \#4 (Run Duration vs Run): in 1.0.0-alpha the median run lasted 20.7 s, below the 30 to 90 s the metric names as the intended range, and Metric \#3 (Highest Height vs Run) put the mean peak at only 156 u. Sessions: https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-alpha. Example: https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-alpha/02026-11-09_22_09_38.md, where both runs end within 11 s.

#### Potential Fixes

1. End the climb at a fixed summit, turning the endless tree into a finite level
2. Give the climb boss fights as milestones and a goal, while the tree stays endless
3. Make progress visible on the tree itself: height markers, and new hazards and fruit arriving at set heights
4. Give the player a score to beat, such as a leaderboard on the lose screen

#### Implemented Solution

We restructured the game around goals. The Cobra King waits at 525 m and the Spider King at 1025 m, each opening with an intro cut scene and marked from below by a figure on its height marker. Every hazard and fruit first appears at its own height, so the climb has recognizable stages, and height markers every 50 m pulse the first time the monkey passes them. The game now opens on a Title screen, an intro comic and a Level Select, where a second mode stays locked until the player reaches the Spider King; that mode, Hardcore Mode, is a boss rush in rising Loops with a choice of boons after each win, and 22 achievements give goals beyond it. This solution was chosen because it keeps the endless climb at the heart of the game while giving it destinations: a fixed summit would have ended the core loop, and a leaderboard alone, which we added after the 02026-10-27 playtest, still left the professor asking for recognizable stages in the next one.

We can test the efficacy of this adjustment by graphing, for each build, the median run duration on Metric \#4 and the mean peak on Metric \#3, and asking the survey's open objective question again. The first readings point that way: in 1.0.0-beta.4 the median run rose from 20.7 s to 86.3 s and the mean peak from 156 u to 455 u, and in the Beta survey 14 of 52 submissions named beating the boss as the objective. Sessions: https://github.com/kami-lel/monkobra/tree/dev/analytics-reports/v1.0.0-beta.4. Example: https://github.com/kami-lel/monkobra/blob/dev/analytics-reports/v1.0.0-beta.4/02026-11-18_14_43_00.md, where one run lasts 293.7 s and climbs past the Cobra King to the Spider King's fight.

![Before: an endless climb with only score and height, and no summit or milestone](../devlog-assets/wk8%20Screenshot%202026-10-12%20165020.png)
Before: an endless climb with only score and height, and no summit or milestone

![After: height markers on both trunk edges, and the progress bar showing the gap to the cobra in meters](../devlog-assets/wk12-height-markers.png)
After: height markers on both trunk edges, and the progress bar showing the gap to the cobra in meters

![After: Level Select, with the second mode locked until the boss is reached](../devlog-assets/wk13-level-select.png)
After: Level Select, with the second mode locked until the boss is reached

![After: the unlocked Hardcore Mode wears a NEW! tag beside the Achievements button](../devlog-assets/wk15-hardcore-mode-menu.png)
After: the unlocked Hardcore Mode wears a NEW! tag beside the Achievements button
