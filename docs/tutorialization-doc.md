# Monkobra Tutorialization

How Monkobra teaches each mechanic. Mechanics are introduced in stages, giving players time to practice familiar actions before encountering new challenges. The challenge ladders behind this order are in [Design Matrices](design-matrices-doc.md#single-mechanic-challenge-matrices); how a tutorial popup or cut scene shows once a session is in [Tutorial Skip Manager](monkobra-tdd.md#tutorial-skip-manager).

## Before the Run

On the first launch, a short intro comic tells the story before Level Select.

![Intro comic panel: a father monkey tells of a faraway rainforest, and the young monkey says "I'll go!"](./tutorialization-doc-assets/intro-comic.png)

![Level Select: Play, Hardcore Mode, Back, and the Achievements button](./tutorialization-doc-assets/level-select.png)

Before each run, the start screen introduces the basic controls: "Move" with WASD, and "Grab Fruit" with Space ("Hold to reach, release to grab"). The player presses Space to begin the run. On touch devices, the same screen shows the on-screen controls instead.

![Start screen with the Move and Grab Fruit controls](./tutorialization-doc-assets/start-screen.png)

## Movement and Basic Fruit Grabbing

![First banana prompt in the safe zone](./tutorialization-doc-assets/first-banana-prompt.png)

- Introduction: during the first 50 m the cobra does not chase the player, providing a safe area to practice
- Teaching Method: the start screen introduces WASD movement. A prompt above the first banana displays "Space" and "hold, then release". Fruit outlines indicate when the fruit is reachable and when the hand overlaps it
- Learning Goal: learn to move up, down, and around the tree, and release Space when the hand overlaps a fruit
- Observable Success: the player moves around the tree and collects a banana with the hold-and-release interaction

## Stamina Management

![Low energy reminder](./tutorialization-doc-assets/low-energy-prompt.png)

- Introduction: the first time the player's Energy becomes low
- Teaching Method: an on-screen reminder ("Low energy — eat bananas before you slow down!") tells the player to collect a banana to restore Energy. The Energy bar gives immediate feedback after a successful grab
- Learning Goal: understand that movement consumes stamina and collecting bananas restores it
- Observable Success: the player grabs a banana, sees the Energy bar rise, and continues climbing

## Pineapple Leap

![First pineapple prompt](./tutorialization-doc-assets/first-pineapple-prompt.png)

- Introduction: the first pineapple encounter, at 150 m
- Teaching Method: the familiar hold-and-release Space prompt guides the player to grab the pineapple. Collecting it restores Energy, awards points, and launches the monkey upward
- Learning Goal: understand that pineapples provide both Energy recovery and an upward leap that creates distance from the cobra
- Observable Success: the player grabs a pineapple and triggers the upward leap

## Coconut Storage and Throwing

![First coconut prompt](./tutorialization-doc-assets/first-coconut-prompt.png)

- Introduction: the first coconut encounter, at 250 m
- Teaching Method: the first pickup message explains that double-tapping Space throws a coconut to freeze the cobra. A coconut icon and count show stored coconuts, while a persistent input reminder helps players remember the control
- Learning Goal: understand that coconuts are stored for later use, do not restore Energy, and freeze the cobra for 10 s when thrown
- Observable Success: the player collects a coconut, then double-taps Space to throw it and freeze the cobra

## Cobra Chase

![Cobra chase alert](./tutorialization-doc-assets/cobra-chase-alert.png)

- Introduction: at 50 m, when the player leaves the safe starting zone
- Teaching Method: the camera cuts to the great cobra for 2 s as it rears its head. Black cinema bars slide in from the top and bottom, the HUD is hidden, and the controls are locked, so the player knows this is a look away from the climb. Back on the monkey, the message "Run! The Great Cobra is chasing you!" announces the chase, and the right-side indicator shows the monkey's position relative to the cobra
- Learning Goal: understand that the cobra now actively pursues the monkey, and delays allow it to close the distance
- Observable Success: the player responds to the warning by continuing to climb while keeping separation from the cobra

## Spider Web Escape

![Spider web intro: the spider spits a web onto the monkey](./tutorialization-doc-assets/spider-web-intro.png)

- Introduction: a scripted event at 250 m, before webs start to grow on the trunk at 300 m, so every player learns the escape even if they would never touch a web
- Teaching Method: the cobra pauses and the camera cuts away as a spider crawls around the trunk and spits a web onto the monkey. An on-screen message then tells the player to press Space rapidly, and an escape bar shows progress as the player presses the key. The cobra resumes the chase once the monkey breaks free
- Learning Goal: understand that escaping a web requires repeated Space presses, unlike the hold-and-release input used for grabbing fruit
- Observable Success: the player presses Space rapidly until the escape bar fills, breaks free, and resumes movement

## Cobra King Encounter

![Cobra King intro and first melon lesson](./tutorialization-doc-assets/cobra-king-intro.png)

- Introduction: at 525 m, when the player first meets the Cobra King, the fight opens with a short intro cut scene of the monkey and the king, followed by a 2 s wait before the first attack
- Teaching Method: the short rest before the first attack gives players time to practice. A grab prompt guides the player to collect watermelons, which are automatically thrown at the boss's crown. The boss health bar gives feedback when a throw deals damage, and every attack is warned by a danger zone first. The monkey has 3 hearts and starts without armor; the first golden watermelon shows a grab prompt, and grabbing it gives the Golden Crown, which absorbs the next fatal hit before a heart is lost
- Learning Goal: apply the familiar hold-and-release grab to attack the boss, read the danger zones to dodge its attacks, and recognize the crown's protective effect
- Observable Success: the player grabs a watermelon to damage the crown and avoids a boss attack. Defeating the boss grants the Golden Crown for the climb ahead and lets the same run continue

## Spider King Encounter

![Spider King parry lesson](./tutorialization-doc-assets/spider-king-parry-lesson.png)

- Introduction: at 1,025 m, when the player first meets the Spider King
- Teaching Method: the fight opens with slowed web bullets only, and the spider cannot hurt the monkey yet. As the first bullet turns gold, time stops and "Now!" appears over an animated double-tap icon; the fight begins only after the player double-taps Space to bat the bullet back. The first slash stops time the same way once. These lessons repeat until the player has beaten the Spider King
- Learning Goal: understand that double-tapping Space when an attack turns gold parries it, and combine parrying with the familiar watermelon grab
- Observable Success: the player parries a gold attack and damages the spider with a grabbed watermelon. Defeating it grants the Silk Gloves, which make webs break twice as fast for the rest of the run
