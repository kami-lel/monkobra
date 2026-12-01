# Monkobra Level Design

Monkobra is one continuous climb, not separate levels. In Normal Play each new hazard or fruit first appears alone at its own height, so players learn it before it mixes with the others. Two boss fights close the two stages of the climb. Hardcore Mode, unlocked by beating the Cobra King or reaching the Spider King, turns the same tree into a boss rush. Heights are climbed meters, the numbers on the trunk height markers; the rules behind them are in [Balance Design](balance-doc.md), the teaching in [Tutorialization](tutorialization-doc.md).

## Mechanic Sketch

The climb drawn as one trunk, from the great cobra and the stamina bar at the base, past each hazard and fruit at its first height, up to the two kings, with the Normal Play and Hardcore Mode goals beside it.

![Mechanic and level sketch of the climb](./level-design-doc-assets/mechanic-sketch.png)

## Sections

| Height / Section | Description | Picture |
| --- | --- | --- |
| 0~50 m: Safe Zone | The great cobra does not chase yet. Stamina starts at 30% and only banana branches grow, so players practice the grab without pressure. | ![Safe zone](./level-design-doc-assets/safe-zone.png) |
| 50 m: Chase Begins | "Run! The Great Cobra is chasing you!" and a camera shot of the cobra mark the start of the chase. | ![Chase begins](./level-design-doc-assets/chase-begins.png) |
| 100 m: Rough Bark | Raised bark patches slow the monkey while touched, always leaving a way around. | ![Rough bark](./level-design-doc-assets/rough-bark.png) |
| 150 m: Pineapple | The first pineapple always grows here on the monkey's side. Grabbing it restores stamina, adds points, and launches the monkey upward. | ![Pineapple](./level-design-doc-assets/pineapple.png) |
| 200 m: Falling Snake | It hangs on the trunk, pulses red when the monkey comes near, then falls while sliding toward the monkey. A branch stops it, so staying under a branch is covered. A hit knocks the monkey down. | ![Falling snake](./level-design-doc-assets/falling-snake.png) |
| 250 m: Coconut | The first coconut always grows here. It is stored and spent with a double-tap to freeze the cobra for 10 s. | ![Coconut](./level-design-doc-assets/coconut.png) |
| 300 m: Spider Web | At 250 m, the web intro: the Spider King scuttles in and spits a web onto the monkey, so every player learns the rapid-press escape before webs grow on the trunk at 300 m. | ![Spider web](./level-design-doc-assets/spider-web.png) |
| 500~550 m: Cobra King | The fight starts at 525 m with a short intro cut scene. The monkey has 3 hearts and no crown. Grabbed watermelons are thrown at the king's crown (8 health) while it bites, sweeps its tail, calls minions, and head-butts; red danger zones with BITE! / TAIL! / LOOK UP! signs warn of each attack. A golden watermelon gives a Golden Crown that blocks one fatal hit before a heart is lost. At 0 hearts, a mock ad revives the monkey as often as needed, restarting the fight on EASY. A win gives +1000 points, keeps the Golden Crown for the climb, and unlocks Hardcore Mode. | ![Cobra King](./level-design-doc-assets/cobra-king.png) |
| 975~1050 m: Spider King | Seen waiting above from 975 m; the fight starts at 1025 m with an intro cut scene as it drops in on a silk line. The spider circles the trunk, lays webs behind it, and attacks in 3 stages with web bullets, slashes, and dashes along a red lane. Double-tap as a bullet or slash turns gold to bat it back with the tail; dashes must be dodged. The first gold bullet stops time until the player parries. Grabbed melons hit it (15 health), and a pair of golden melons gives the Golden Crown. The monkey has 3 hearts and moves 1.2x faster in the arena; at 0 hearts a mock ad revives it on the same fight. A win gives +2000 points and the Silk Gloves (webs break 2x faster). | ![Spider King](./level-design-doc-assets/spider-king.png) |
| After 1050 m | Over the next 300 m (1050~1350 m) difficulty rises one last time, then holds flat for good, so hazards stop getting denser. Through that stretch the great cobra's base speed rises from the monkey's top climb speed to 1.3 times it. | ![After the Spider King](./level-design-doc-assets/after-spider-king.png) |
| Hardcore Mode | A boss rush from the tree base, starting without a crown like Normal Play; between fights the climb holds Normal Play's post-boss difficulty. A king waits every 100 m, taking turns: Cobra King at 100, 300, 500 m; Spider King at 200, 400, 600 m. Each arena is 40 m tall, so 60 m of climbing lies between fights. Each repeat is a harder Loop: Cobra King health 8, 11, 13, 16, ~; Spider King 15, 20, 25, 30, ~, with shorter wind-ups, more minion waves and longer slash chains. Hearts carry over between fights, and after each win the player picks 1 of 2 boons (e.g. +1 Max Heart, +1 Fruit Damage, Next Boss -25% HP). No revive; every score x1.5. | ![Hardcore Mode](./level-design-doc-assets/hardcore-mode.png) |
