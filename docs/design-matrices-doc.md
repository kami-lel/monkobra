# Monkobra Design Matrices

How the mechanics of Monkobra relate to the core twist, to each other, and to the challenges that teach and test them. The mechanics themselves are in the [Game Design Document](monkobra-gdd.md#mechanics), the teaching in [Tutorialization](tutorialization-doc.md), and the heights in [Level Design](level-design-doc.md).

## Twist and Mechanics Matrix

| Mechanic | Description | Interaction with Twist | Affected Genre Elements | Supports |
| --- | --- | --- | --- | --- |
| Fruit Grab (core) | hold to stretch an arm toward a fruit, release when the hand touches it | the player must time the release to collect | collectibles | n/a |
| Stamina | drained by moving (climbing up the most, circling less, climbing down free), recovers when idle; at 0, climbing slows to 20% | fruit is the only fast way to refill it | player movement | fruit grab |
| Climb and Circle | climb up and down, circle around an endless tree | fruit comes into reach while climbing | player movement, lane switching | fruit grab, stamina |
| Obstacles | branches: hitting one stuns the monkey and drops it; webs: trap the monkey until Space is pressed rapidly; falling cobras: drop on the monkey, same effect as a branch; rough bark: slows the monkey while touched | fruit grows on branches, so grabbing means moving near them; falling cobras wake from farther away while the monkey reaches for a banana, and some wait right above one; a trapped monkey cannot grab | player movement, hazards | fruit grab |
| Cobra Chase | a cobra climbs nonstop from below after the safe starting zone; every mistake makes it speed up for a while; any contact ends the run | every grab costs time the cobra uses to close in | pursuer, lose condition | fruit grab, stamina |
| Pineapple Leap | a rare pineapple restores stamina and awards points, then launches the monkey straight up, untouchable on the way | a grabbed pineapple is an escape burst | power-up | fruit grab, cobra chase |
| Coconut | a grabbed coconut awards points and is kept; double-tap Space to throw it down and freeze the cobra for 10 s | a grabbed coconut becomes a tool against the cobra | power-up, collectibles | fruit grab, cobra chase |
| Boss Fight | at 525 m the Cobra King and at 1,025 m the Spider King block the way; grabbed watermelons are thrown at them while the monkey dodges with 3 hearts, and a double-tap bats back the Spider King's shots | the grab is the weapon: every watermelon grabbed is a hit on the king | boss battle | fruit grab, climb and circle |
| Hardcore Mode | the two kings take turns every 100 m, each repeat harder; hearts carry over, and after each win the player picks 1 of 2 boons | boons change how many hits a grab-and-dodge fight allows and how hard each grabbed watermelon hits | boss rush, roguelike choice | boss fight, fruit grab |
| Achievements | 22 goals that pop up the moment they unlock, some hidden | several reward risky grabs: a pineapple leap past hazards, freezing the cobra right below, a boss won on the last heart | meta progression | boss fight, cobra chase |
| Score | points per new meter climbed, plus a bonus per banana, pineapple or coconut grab (a coconut is worth double a banana, a pineapple half) | each grab gives bonus points | distance-based score | fruit grab |

## Mechanic Interaction Matrix

Each cell reads as the row (subject) acting on the column (object).

| Subject / Object | Banana Grab | Stamina | Obstacles | Cobra | Cobra King |
| --- | --- | --- | --- | --- | --- |
| Banana Grab | n/a | restores 35 stamina | reaching takes attention away from dodging, and wakes falling cobras from farther away | reaching costs time, letting the cobra close in | n/a |
| Climb and Circle | brings bananas into reach | climbing up drains the most, circling less, moving down nothing | circling dodges branches, webs and falling cobras; rough bark slows it | climbing outruns the cobra | circling dodges its bites and tail sweeps; climbing too close gets the monkey butted back |
| Stamina | low stamina makes bananas more valuable | n/a | n/a | at 0, slow climbing lets the cobra catch up | at 0, slow dodging lets its attacks land |
| Obstacles | bananas grow on branches; falling cobras wait above them; a web blocks grabbing | n/a | n/a | every hit or trap speeds the cobra up, and it keeps climbing while the monkey is stuck | arena branches and webs get in the way of dodging its attacks |
| Pineapple | a rare fruit worth grabbing | restores stamina like a banana | nothing hits the monkey during the leap | the leap puts distance between the monkey and the cobra | n/a |
| Coconut | a fruit worth grabbing, though it restores no stamina | n/a | n/a | thrown, it freezes the cobra for 10 s | n/a |
| Watermelon Throw | grabbed like a banana, but in the arena it is thrown | restores stamina like a banana | reaching for one means moving near arena branches and webs | n/a | each hit takes 1 health; a golden one gives the Golden Crown instead |
| Golden Crown | n/a | n/a | n/a | blocks one catch, knocking the cobra back | blocks one fatal hit from either king |
| Cobra King | its attacks make the player grab and dodge at once | dodging its attacks means more moving, draining stamina | each lost third of its health adds webs to the arena | the great cobra guards below during the fight, then chases again after the win | n/a |

## Single Mechanic Challenge Matrices

Each matrix runs one mechanic from teaching (easy) to testing (hard), in the order the climb meets it.

### Fruit Grab (Core)

| Challenge | Location | Difficulty | Player Must Learn | Instructions | Required Skills |
| --- | --- | --- | --- | --- | --- |
| 1 | start screen | tutorial | controls: hold Space to reach, release to grab | control panel on the start screen | none |
| 2 | 0~50 m: safe zone, many bananas | easy | release only when the hand touches the fruit | "Banana! Hold [Space] then release to grab" popup with a line to the first banana; the outline turns strong when the fruit can be grabbed | controls |
| 3 | 50~150 m: chase begins | medium | grab while dodging branches as the cobra climbs | "Run! The Great Cobra is chasing you!" | fundamentals of grab |
| 4 | 150 m: pineapple | medium | a pineapple grab restores stamina, adds points, and launches the monkey upward to escape | "Pineapple! Hold [Space] then release to grab" popup with a line to the first pineapple | fundamentals of grab |
| 5 | 200 m: falling cobra | medium | reaching for a banana wakes falling cobras from farther away, so check above before grabbing | the falling cobra turns red before it drops | basics of grab |
| 6 | 250 m: coconut | medium | grab and keep a coconut, then double-tap Space to freeze the cobra | "Coconut! Hold [Space] then release to grab", then "Coconut! Double-tap to freeze the cobra"; the coconut icon keeps a double-tap hint until first use | basics of grab |
| 7 | 300 m: spider web | medium | a trapped monkey cannot grab; escape first, then grab to recover stamina | "Trapped in a web! Press [Space] rapidly to escape!" plus the escape bar | grab and stamina management |
| 8 | 525 m: Cobra King | hard | each grabbed watermelon is thrown at the crown (8 health) while dodging attacks; the monkey has 3 hearts, and a golden watermelon gives a Golden Crown that blocks 1 fatal hit | red danger zones with BITE! / TAIL! / LOOK UP! signs; "Throw it at the king! Hold, then release" on the first throw; "Golden watermelon! Hold" with a line to the melon | proficient grab |
| 9 | 1025 m: Spider King | very hard | grab melons between the attacks of a boss that moves (15 health); every melon hits it, wherever it is | "Grab to Attack!" tip; every attack is telegraphed; the melon branches regrow after a grab | proficient grab |
| 10 | Hardcore Mode | very hard | the same grab against a king every 100 m that gains health each Loop (Cobra King 8, 11, 13; Spider King 15, 20, 25); boons such as +1 Fruit Damage change what each grab is worth | boon cards after each win | mastery |

### Stamina (Core)

| Challenge | Location | Difficulty | Player Must Learn | Instructions | Required Skills |
| --- | --- | --- | --- | --- | --- |
| 1 | start screen | tutorial | moving drains energy; standing still slowly refills it | Energy label on the stamina bar | none |
| 2 | 0~50 m: safe zone | easy | stamina starts low; grab bananas to refill it | first low-stamina prompt | controls |
| 3 | 50~150 m: chase begins | medium | climbing up costs the most, circling less, climbing down nothing; resting costs distance to the cobra | vignette and zoom pulse when stamina is low | basics of stamina |
| 4 | 250 m: coconut | medium | a coconut gives points but no stamina, so choose between a banana for energy and a coconut for defense | coconut tutorial message | basics of grab and stamina |
| 5 | 300~500 m | hard | bananas sit among webs and falling cobras; never let stamina hit 0 (climb slows to 20%) with the cobra close | none | proficient stamina management |
| 6 | 550~1000 m: between the kings | very hard | hazards are densest here and bananas sit among webs, falling cobras and rough bark; the cobra chases again from 50 m below, so every rest costs ground | none | proficient stamina and grab |

### Cobra Chase (Core)

| Challenge | Location | Difficulty | Player Must Learn | Instructions | Required Skills |
| --- | --- | --- | --- | --- | --- |
| 1 | 0~50 m: safe zone | tutorial | the cobra waits below; the progress bar on the right shows the gap | progress bar on the HUD | none |
| 2 | 50 m: chase begins | easy | the cobra climbs nonstop; touching any part of it ends the run | "Run! The Great Cobra is chasing you!" | movement |
| 3 | 100~200 m | medium | every mistake (branch, falling cobra, web) makes the cobra speed up for a while | camera shake on hit; the gap on the progress bar shrinks | basics of movement and grab |
| 4 | 250 m: coconut | medium | throw a coconut to freeze the cobra for 10 s | "Coconut! Double-tap Space to freeze the cobra." | basics of grab |
| 5 | 525 m: Cobra King | hard | the great cobra guards below the arena; after the win it chases again with a head start, and the Golden Crown blocks one catch | win popup "You win! Golden Crown is yours to keep! It blocks 1 fatal hit"; "The cobra is coming! Climb!" | proficient movement |
| 6 | 550~1000 m | hard | hazards are denser between the two kings; a catch only breaks the Golden Crown, knocks the cobra 20 m back and freezes it for 15 s | gold −1, the crown shatters, "Cobra frozen for 15s!" with the freeze timer | proficient movement |
| 7 | Hardcore Mode | very hard | no crown at the start; between kings the climb holds post-boss difficulty; after each win the cobra chases again from 40 m below, and hearts carry over between fights | unlock hint on Level Select | mastery |

### Spider Web (Supporting)

| Challenge | Location | Difficulty | Player Must Learn | Instructions | Required Skills |
| --- | --- | --- | --- | --- | --- |
| 1 | 250 m: web intro cut scene | tutorial | the Spider King spits a web onto the monkey; press Space rapidly to break free | cut scene, then "Trapped in a web! Press [Space] rapidly to escape!" plus the escape bar | none |
| 2 | 300~400 m | easy | the first webs on the trunk | none | basics of movement |
| 3 | webs near fruit and branches | medium | avoid webs while reaching for fruit and dodging branches | none | basics of grab and movement |
| 4 | 525 m: Cobra King arena | hard | more webs appear with each third of the king's health lost; escape between attacks | none | proficient escape |
| 5 | 1025 m: Spider King | very hard | the spider lays webs behind it and fires web bullets; double-tap as a bullet turns gold to bat it back | time stops with "Now!" over the animated double-tap icon the first time; "Double-tap to swing your tail and bat it back!" and "Stuck in the king's web! Press rapidly to break free" tips | proficient escape and timing |
| 6 | after the Spider King | very hard | the Silk Gloves make webs break 2x faster, while webs keep getting more common | "SPIDER KING DEFEATED! You got the Silk Gloves. Get out of webs 2x faster" | mastery |
