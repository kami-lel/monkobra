# Monkobra Playtest Review

The raw notes of every in-class playtest, and the Alpha and Beta survey findings, in date order. What each week changed in answer is in the [DEVLOG](../DEVLOG.md); the recorded session data is in [Analytics Metrics](analytics-metrics-doc.md#alpha-analytics-findings).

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

![Alpha survey rainbow sheet: each row an issue, each column a respondent (P1 to P11)](./playtest-review-doc-assets/alpha-survey-rainbow-sheet.png)

Four respondents rated the game as somewhat or very easy to learn, four rated it as somewhat difficult, and three selected neutral, indicating mixed experiences with onboarding.

Recurring feedback concerned banana grabbing. Respondents described uncertainty about extending the arm, difficulty collecting bananas, and a need for clearer instructions and feedback. Four respondents also reported dizziness or nausea associated with camera movement, shaking, or transitions between climbing and grabbing.

Difficulty feedback varied: some respondents found the cobra too fast or difficult to escape, while another felt that difficulty increased too slowly. Some objective descriptions referred to reaching the top, suggesting that the endless-climbing goal was not consistently understood.

Positive feedback highlighted the stretching-arm mechanic, the climbing concept, and the tension of escaping spider webs. Respondents also requested additional power-ups and more benefits from collecting fruit. These findings support clearer grab tutorialization, improved camera comfort, clearer communication of the endless objective, and further testing of difficulty progression.

## Beta Survey Findings

The Beta survey received 52 submissions, including two repeat submissions. Recurring concerns included unclear fruit-grab timing, brief coconut instructions, and difficulty recognizing falling snakes. Falling snakes and spider webs were each selected as sources of pressure in 48.1% of submissions, while missing a grab was selected in 23.1%.

Difficulty feedback varied. Some respondents found the cobra too slow, while others reported a difficult boss fight or a sudden difficulty increase afterward. One described long gaps without fruit between bosses, and another reported lag. Positive feedback highlighted boss fights and fruit abilities, with pineapple named in 67.3% of submissions to the satisfying-item question. These findings identify grab clarity, hazard readability, difficulty progression, and performance as priorities for Gold improvements.
