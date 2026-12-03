# Monkobra Game UI

What each screen of Monkobra shows and how the player moves between them. The shared look (palette, type, buttons) is in [UI Style](ui-style-doc.md), every key in [Input](input-doc.md), and how the screens are built in the [Technical Design Document](monkobra-tdd.md#ui).

## Title Screen

The title screen displays the game's name. Pressing Space, clicking, or tapping continues. On the first launch, the intro comic plays next (Esc or the Skip button skips it); then Level Select opens.

![Title screen](./game-ui-doc-assets/title-screen.png)

## Menus

Under "Select Mode", players choose Play, Hardcore Mode, or Back. Hardcore Mode stays locked until the Cobra King has been defeated or the Spider King has been reached in Normal Play. Hardcore Mode is a boss rush: a boss waits every 100 m, the two kings taking turns, each repeat stronger than the last. Hearts carry over between fights, and after each win the player picks one of two boons, such as an extra heart or more fruit damage. All points are worth 1.5x. It starts without a crown and offers no revive. W/S changes the highlighted option, and Space confirms the selection.

![Select Mode menu](./game-ui-doc-assets/level-select.png)

## Start Screen

Before the run begins, a control panel introduces WASD movement and the hold-and-release Space interaction for grabbing fruit. Pressing Space begins the run in the safe starting zone.

![Start screen](./game-ui-doc-assets/start-screen.png)

## Pause Screen

Pressing Esc or P, or the on-screen pause button, pauses gameplay. The menu offers Resume, Restart, and Exit. Players can select options using the keyboard or mouse. Resume continues the current run, Restart begins a fresh run in the same mode, and Exit returns to Level Select.

![Pause screen](./game-ui-doc-assets/pause-screen.png)

## Game Over Screen

The "Game Over!" screen displays the final score, final height, and collected fruit counts. The leaderboard shows the online top 10 players, with separate rankings for Normal Play and Hardcore Mode; players can enter a nickname to save their best score. Without the online board, the leaderboard panel shows only **LEADERBOARD UNAVAILABLE**, with no table, name field, or button, see [Leaderboard](leaderboard-doc.md). Players can restart (R) or exit to Level Select.

![Game Over screen with the leaderboard](./game-ui-doc-assets/game-over-screen.png)

## HUD

![In-run HUD](./game-ui-doc-assets/hud.png)

The score shows points earned from maximum height, fruit collection, and boss wins. The Energy bar shows remaining stamina and warns when it runs low. The right-side indicator displays the monkey's position relative to the pursuing cobra and the distance between them, and the screen edges darken as the cobra gets close. A coconut icon shows the number of stored coconuts, and a countdown bar shows how long the cobra stays frozen. Height markers on the trunk communicate climbing progress. A pause reminder keeps the pause controls visible.

In a boss fight, the HUD adds the boss's name and health bar, the monkey's hearts and armor mark, and speech bubbles for the boss's lines.

## Boss Revive

![Revive card](./game-ui-doc-assets/boss-revive.png)

When the monkey loses all its hearts in a boss fight, a "Revive?" card appears. Watch Ad plays a full-screen mock advertisement; a Skip button appears after a few seconds. Give Up, or letting the offer expire, ends the run. After a revive, the monkey returns to the start of the fight with full hearts, full stamina, and the Golden Crown; the Cobra King restarts on EASY, and the Spider King at the same difficulty. Revives are unlimited in Normal Play, and Hardcore Mode has none.

## Boon Pick (Hardcore Mode)

![Boon pick cards](./game-ui-doc-assets/boon-pick.png)

After each boss win in Hardcore Mode, once the reward panel is closed, time stops on two boon cards and the player picks one. A/D or the arrow keys move between the cards, and Space or Enter confirms; players can also click or tap a card. Each card shows a large icon and a short name. Its frame color tells how long the boon lasts: sky blue for the next fight only, gold for the whole run. The run's hearts appear above the cards, with lost hearts shown dark. During the climb, the left edge of the screen shows the run's hearts and the boons collected.

## Achievements

![Achievements page](./game-ui-doc-assets/achievements.png)

The Achievements button in the top-right corner of Level Select opens a page listing all 22 achievements, with a count of how many are unlocked. Unlocked ones show a gold trophy. Ten are hidden: they show as "???" until the player unlocks them. A red dot on the button marks a new unlock. When an achievement unlocks during play, a short "ACHIEVEMENT UNLOCKED" message slides down from the top of the screen. Unlocks are saved on the player's device.

## UI Flowchart

Every screen and the moves between them: the menu screens, the climb, the boss fight with its revive and boon branches, and the pause and game over screens.

![UI flowchart](./game-ui-doc-assets/ui-flowchart.png)
