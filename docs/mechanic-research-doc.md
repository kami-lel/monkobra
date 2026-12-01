# Monkobra Mechanic Research

The reference games each core mechanic of Monkobra was studied from: what the reference does, why it matters here, how it interacts with the rest of its game, and how Monkobra twists it. The resulting mechanics are in the [Game Design Document](monkobra-gdd.md#mechanics).

## Score

| Field | Notes |
| --- | --- |
| Game Title | *Subway Surfers* |
| Mechanic/System | Scoring and score multipliers. Players earn points as they continue running. Completing missions increases the permanent score multiplier, while collecting a 2x Multiplier temporarily increases scoring speed. These systems encourage players to survive longer and improve their high scores. |
| Interest | The scoring system in Monkobra rewards climbing height and fruit collection. *Subway Surfers* is relevant because it turns endless movement into measurable progress. Its scoring system gives players immediate feedback and a reason to replay, even without a fixed finish line. |
| Interaction with Other Mechanics | Scoring is closely connected to movement, obstacle avoidance, power-ups, and missions. Switching lanes, jumping, and rolling help players survive and continue earning points. Hoverboards protect players from a crash, helping extend a run. Players can also collect temporary score multipliers, while completing missions improves their scoring potential in future runs. |
| Innovation | A proposed fruit-collection combo: collecting consecutive fruits within a short time window would increase a temporary fruit-score multiplier, and missing the window would reset the combo. Placing fruit along more challenging climbing routes would create a choice between climbing safely to gain height points and taking risks to earn larger fruit bonuses while the cobra approaches. Not built: the shipped score has no combo, see [Score](monkobra-tdd.md#score). |

## Trap Escape

| Field | Notes |
| --- | --- |
| Game Title | *The Outlast Trials* |
| Mechanic/System | The Steel Trap briefly immobilizes a player. The trapped player must rapidly mash a button to escape. |
| Interest | A simple button-mashing action creates pressure: the player must react quickly while facing danger. |
| Interaction with Other Mechanics | The trap interrupts movement and can leave the player vulnerable to enemies. It makes players consider stealth, timing, and where they move. |
| Innovation | In Monkobra, a spider web obstacle requires the player to rapidly press Space to escape, while the cobra keeps climbing from below. The escape bar drains while the player stops pressing, keeping the player under pressure until they break free, see [Mobs](mob-doc.md#trap-and-escape). |

## Endless Traversal and Obstacle Avoidance

| Field | Notes |
| --- | --- |
| Game Title | *Temple Run 2* |
| Mechanic/System | Endless traversal with obstacle avoidance and collectible rewards. |
| Interest | Simple movement controls create a continuous challenge that encourages players to improve through repeated attempts. It is relevant to Monkobra, where players climb endlessly, collect bananas for points, and try to beat their personal height records. |
| Interaction with Other Mechanics | Players combine turning, jumping, sliding, and lateral movement to avoid obstacles and collect coins. Collecting rewards while navigating hazards divides the player's attention, creating a balance between pursuing rewards and surviving longer. |
| Innovation | Monkobra transforms forward running into vertical climbing around a tree and replaces passive collectible pickups with timed hold-and-release fruit grabs. Players must decide when to collect fruit while avoiding hazards and escaping the cobra. Different fruits support stamina recovery, rapid upward movement, or temporary control of the pursuer. The online leaderboard gives players persistent score targets, while an offline practice board preserves the ranking experience when the online service is unavailable. |

## Climbing Stamina

| Field | Notes |
| --- | --- |
| Game Title | *The Legend of Zelda: Breath of the Wild* |
| Mechanic/System | Every movement costs climbing stamina; when the stamina runs out, players have to stay and refill it. |
| Interest | Stamina is the other half of the cobra chase's pressure. *Breath of the Wild* is relevant because it turns a simple resource into constant decision-making: every climb becomes a question of whether the player has enough stamina to reach the top, and when to stop and rest. |
| Interaction with Other Mechanics | Stamina connects climbing to exploration, weather, and items. Players plan routes around ledges where they can rest, rain makes surfaces slippery and wastes stamina, and cooking food or elixirs lets them restore stamina mid-climb or push further. Upgrading stamina over time opens up higher cliffs and longer routes. |
| Innovation | In *Breath of the Wild*, players can always stop and rest safely. In Monkobra, the cobra keeps climbing from below, so resting to recover stamina costs distance. Stamina can only be restored quickly by a timed banana grab, which also takes attention away from branches and spider webs. So players constantly balance climbing fast, resting, and risking a grab. |

## Banana Grab

| Field | Notes |
| --- | --- |
| Game Title | *Sekiro: Shadows Die Twice* |
| Mechanic/System | Players aim the grappling hook at a highlighted grapple point in range. One button press launches the hook and pulls the player to the target. |
| Interest | The banana grab is how stamina gets restored. *Sekiro* is relevant because its grapple turns a movement action into a targeting decision: the game marks which points are in range, and the player decides whether the reach is worth the moment it takes. |
| Interaction with Other Mechanics | The grapple connects traversal, combat, and positioning. Players use it to reach rooftops and ledges, to close distance on enemies, and to escape a bad fight. Every use trades safety against speed and height. |
| Innovation | In *Sekiro*, a grapple point in range is reached with a single press. In Monkobra, the player holds interact to stretch an arm along a locked line and must release while the hand overlaps the banana, so releasing too early or too late is a miss. A hit restores stamina and scores points, while a miss only wastes time as the cobra gains ground. The camera also swings toward the reaching side, away from branches and spider webs, and reaching is locked while a web holds the monkey. So players constantly weigh a risky grab against the climb ahead. |
