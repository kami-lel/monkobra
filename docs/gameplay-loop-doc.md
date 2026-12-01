# Monkobra Gameplay Loop

The complete moment-to-moment loop of a run: climbing, hazards, the banana grab, and how a run ends. Design intent is in the [Game Design Document](monkobra-gdd.md), the grab rules in the [Grab System](grab-doc.md), the hazards in [Mobs](mob-doc.md), and the tuning in [Balance Design](balance-doc.md).

## Loop

The whole game on one page: the menus, both modes, the climb with its hazards and fruit, the boss fights, and the lose screen.

![Gameplay loop overview](./gameplay-loop-doc-assets/gameplay-loop.png)

The run itself, step by step:

```mermaid
graph TD
  Start([Run starts]) --> Climb[Climb and circle the trunk]
  Cobra[Cobra chases from below] -.-> Climb
  Climb -.->|drains| Stamina[(Stamina)]

  Climb --> Hazard{Hazard ahead?}
  Hazard -->|branch or falling cobra| Hit[Knocked down the trunk]
  Hazard -->|spider web| Stuck[Stuck until escape bar fills]
  Hit --> Cost[Time lost, cobra closes in]
  Stuck --> Cost
  Cost -.->|mistake| Surge[Cobra surges]
  Surge -.-> Cobra
  Cost --> Climb

  Hazard -->|clear| Banana{Banana in reach?}
  Banana -->|no| Climb
  Banana -->|yes| Grab[Hold to reach, release to grab]
  Grab -->|hit| Restore[Stamina restored, points gained]
  Grab -->|miss| Cost
  Grab -->|hit, pineapple| Leap[Pulled up a set height, hazards off]
  Leap -.-> Stamina
  Leap --> Climb
  Restore -.-> Stamina
  Grab -->|hit, coconut| Kept[Coconut kept, points gained]
  Kept --> Climb
  Kept -.->|double-tap| Freeze[Cobra frozen for a while]
  Freeze -.-> Cobra
  Restore --> Climb

  Stamina -.->|empty| Slow[Climb slows down]
  Slow -.-> Climb

  Climb -->|cobra touches monkey| Lose([Lose])
  Lose --> Result[Final height and score shown]
  Result -->|play again| Start
```

- Solid Arrows: the player's flow from action to action
- Dashed Arrows: the pressures that run beside the player's actions, the cobra and stamina
- Cylinder Node: the stamina resource

## Stages

1. climb and circle the trunk: the main way to dodge, costing stamina and gaining height
2. read the hazards ahead: branches, falling cobras, and spider webs
3. spot a banana in a side's detection zone and decide whether the pause is worth it
4. hold interact to reach, release when the hand overlaps the banana
5. a hit restores stamina and scores points, a miss only costs time spent exposed; a pineapple scores half a banana's points and also pulls the monkey up a set height, past every hazard on the way; a coconut, found higher up, scores double, restores no stamina, and is kept to freeze the cobra with a quick double-tap
6. at 525 u the climb meets the Cobra King and at 1025 u the Spider King: a boss fight on its own rules, see [Boss Fights](#boss-fights)
7. repeat until the cobra touches the monkey, or a fight takes the last heart

## Pressures

- Cobra: constant pursuit, so every pause (a web, a miss, a hit, an empty bar) is paid for in distance; each hit or web also makes it surge, stacking with repeated mistakes ([Mobs](mob-doc.md#motion)); a spent coconut freezes it for a while ([Mobs](mob-doc.md#coconut-freeze))
- Stamina: an empty bar does not end the run, it slows the upward climb, see [Technical Design Document](monkobra-tdd.md#stamina)
- Attention: a reach slides the camera frame toward the banana's side, away from the branches and webs ahead

## Boss Fights

- Normal Play: the Cobra King waits at 525 u and the Spider King at 1025 u; each opens with a short cut scene, then the fight runs in a bare arena on the trunk until the king falls or the monkey's hearts run out; past the Spider King the climb goes on, endless
- Hardcore Mode: a boss rush with a short climb between kings, a king every 100 u, each repeat a harder Loop; every win offers a choice of 2 boons
- Hearts: a fight starts the monkey with 3 hearts (fewer in later Hardcore Loops); a fatal hit costs 1 heart, or the gold armor first, and flings the monkey back to the fight start
- Revive: in Normal Play a lost fight offers an unlimited revive; Hardcore Mode has none
- Details: [Mobs](mob-doc.md#cobra-king-boss), the [Game Design Document](monkobra-gdd.md#win-and-lose)

## Win and Lose

- Win: no fixed endpoint, the tree is endless; beating each king is a milestone, and the final score measures success
- Lose: the cobra touches the monkey on the climb, or a boss fight takes the monkey's last heart and the revive is declined
- Result: the loss ends the run and shows the final score, height, fruit counts, and the leaderboard

## Before and After a Run

```mermaid
graph TD
  Title[Title: Space, click or tap] -->|first time a launch| Comic[Intro comic]
  Comic -->|last page, Esc, Skip| Select[Level selection]
  Title -->|later| Select
  Select -->|Normal Play| Run[Run, both kings included]
  Select -->|Hardcore Mode, once unlocked| Hardcore[Run, endless boss rush]
  Select -->|Back| Title
  Run --> Lose[Lose]
  Hardcore --> Lose
  Lose -->|R, or Restart| Run
  Lose -->|Exit| Select
  Run -.->|pause: Exit| Select
  Lose -.->|from Hardcore| Hardcore
```

- Start: the game opens on the title, then the intro comic the first time a launch, then the level selection, where Normal Play or Hardcore Mode begins a run; Hardcore Mode unlocks once the Cobra King is beaten or the Spider King's fight reached, and a one-time card on the lose screen after that points to it
- Restart: R restarts inside the same scene, so an Hardcore run restarts as Hardcore
- Exit: the pause and lose screens each offer Exit, next to Restart (and Resume while paused), which returns to the level selection
