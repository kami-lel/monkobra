# Monkobra Analytics Metrics

The analytics methodology of Monkobra, the 7 metrics it reports with the hypothesis each one tests, and what the recorded sessions found. How the system records, writes and tunes them is in [Analytics](analytics-doc.md); balance context for the hypotheses is in [Balance Design](balance-doc.md) and [Mobs](mob-doc.md).

## Methodology

The analytics system is a one-way pipeline of two parts, data collection and data visualization. Each part has its own script and knows nothing about the other except through the plain data handed over, so the process can be read part by part.

```mermaid
graph LR
  Game[Game events] -->|observed| Collect[Data Collection<br/>AnalyticsManager.cs]
  Collect -->|fills| Data[SessionData and RunData]
  Data -->|read by| Viz[Data Visualization<br/>AnalyticsMarkdownWriter.cs]
  Viz -->|markdown text| File[Session file<br/>AnalyticsSessionFile]
```

### Data Collection

- Script: [AnalyticsManager.cs](../Assets/_Monkobra/Scripts/Analytics/AnalyticsManager.cs), the one file that shows the whole collection process. It only gathers data: it never draws a chart and never builds a file path
- Input: the game's own events (`RunController.StateChanged`, `ScoreManager.BananaCollected`, `HitBranchSensor.BranchHit`, `SpiderWebTrap.Encountered`, and others), so no third-party service is needed
- Lifetime: a scene singleton kept across scene reloads, so one launch is one session and every attempt in it is one run
- What It Records Per Run: start and end stamps, the final score split into height score and the score of each reward kind, banana pickups, new height markers reached, web escapes, branch hits, and web encounters (each with time, and height where it matters), and the run status (Lost or Interrupted)
- Timed Samples: height and stamina are sampled together on a fixed interval, plus once at run start and once at run end, so both curves share one time axis
- Death Cause: the game does not report one, so `DeathCauseResolver` infers it when the run closes: a branch hit or web encounter shortly before the loss names the cause, otherwise the great cobra did it
- Tuning: sample interval, autosave interval, and the death cause window live in `AnalyticsConfig.asset`, never in code
- Hand-Off: everything collected is stored in `RunData` and `SessionData`, plain data with no logic. They are the only link to the visualization, so either part can change, or the mock generator can stand in for the collection, without touching the other

### Data Visualization

- Script: [AnalyticsMarkdownWriter.cs](../Assets/_Monkobra/Scripts/Analytics/AnalyticsMarkdownWriter.cs), the one file that shows the whole visualization. It turns the data into text and charts, and reads no scene and writes no file
- Input: only `SessionData` and `RunData`, never the live game
- Output: one markdown document per session with embedded Mermaid charts
- Idea: a chart type is picked by the question it answers. A part of a whole is a pie, a comparison across runs is a bar, a change over time is a line, and a single moment is a table row. The document is split the same way, a summary across runs first, then the detail of each run

Session Summary, drawn from Lost runs only so a quit or reload does not pollute it, answers "how do the attempts compare":

- Death Causes (pie): the share of losses by cause, so the real killer among cobra, branch, and web shows at once; reflects whether hazard balance matches the Readable Mistakes pillar ([Metric #1](#metric-1-death-cause))
- Final Score vs Run (bar): score per attempt in order; reflects the learning curve, so a rising bar says the retry loop works ([Metric #2](#metric-2-final-score-vs-run))
- Highest Height vs Run (bar): the best point each attempt reached; reflects how far skill carries the player up the tree
- Death Height vs Run (bar): where each attempt ended; reflects difficulty walls, since deaths clustering at one height point to a hazard curve that turns on too sharply ([Metric #3](#metric-3-highest-height-and-death-height))
- Duration vs Run (bar): how long each attempt lasted; reflects whether runs stay short enough to retry yet long enough to build tension ([Metric #4](#metric-4-run-duration-vs-run))

Each Run Section answers "how did this one attempt go":

- Run Header: mode, status, highest and death height, death cause; the verdict of the run in one glance
- Height vs Time (line): sampled height over the run; reflects pace, so plateaus mark webs or empty stamina and dips mark branch hits ([Metric #5](#metric-5-height-vs-time))
- Stamina vs Time (line): sampled stamina over the run, placed under the banana table; reflects the core twist, since a healthy run is a drain and refill sawtooth ([Metric #6](#metric-6-stamina-vs-time))
- Score Split (pie): height score against the score of each reward kind (banana, coconut, pineapple, cobra freeze, height marker, web escape, Cobra King defeat, Spider King defeat); reflects what the player was rewarded for, climbing or grabbing, which checks the Earned Rewards pillar
- Event Tables (rows of time since start, and height where it matters): every banana, coconut, branch hit, web, leap, and boss event; reflect risk against reward, the grabs made against the hits taken ([Metric #7](#metric-7-event-counts-per-run)), and give the exact moment behind any shape seen in a line

- Reading Order: the summary finds the pattern across attempts, then the run sections explain it, so a doubt raised by a bar is answered by the line or table of the run behind it
- Delivery: `AnalyticsSessionFile` writes the text to one file per launch in `persistentDataPath/Analytics/`, rewritten on session open, run start, every recorded event, game over, quit or pause, and on a timer during a run, so a crash or a closed browser tab loses almost nothing; a WebGL player hands it to the browser as a download instead

### Showcase

All rendered by this same writer; each report opens directly anywhere markdown renders with Mermaid support, ie GitHub or VS Code:

- [Real playtest session](../analytics-mock-reports/02026-11-10_12_08_23.md): the actual report from a live playtest
- [Simulated session 1](../analytics-mock-reports/02026-11-10_11_24_55-mock.md): generated mock data
- [Simulated session 2](../analytics-mock-reports/02026-11-10_11_24_56-mock.md): generated mock data
- [Simulated session 3](../analytics-mock-reports/02026-11-10_11_25_20-mock.md): generated mock data
- [Session reports by version](../analytics-reports/): every recorded session, v0.9.0 to 1.0.0

## Metrics

### Metric #1: Death Cause

![Death Causes pie](./analytics-metrics-doc-assets/death-causes.png)

- Description: for each lost run, what ended it: the great cobra catching the monkey, a branch hit shortly before the loss, or a spider web encounter shortly before the loss
- Justification: chosen because the Readable Mistakes pillar demands the player know why a run was lost, and this shows which hazard is the real killer, so the `WorldBalanceConfig` spawn curves and the web escape bar can be tuned there
- Interpretation: mostly web means webs are too frequent or sticky, mostly branch means the hit drop or density is too harsh, mostly great cobra means stamina refill is too thin, and an even split means hazards are balanced
- Testable Hypothesis: across Normal Play runs ending in a loss, the great cobra will be the most frequently inferred death cause, exceeding both branch-related and web-related losses under the existing two-second classification rule

### Metric #2: Final Score vs Run

![Final Score vs Run bar chart](./analytics-metrics-doc-assets/final-score-vs-run.png)

- Description: the final score of each lost run in order, i.e. the player's learning curve across attempts within a session
- Justification: chosen because runs are built for quick retries, so a rising score bar shows the game is learnable and a flat one shows the tutorial or early difficulty needs work
- Interpretation: a rising trend means the retry loop works, a flat low trend means players miss the banana grab, and very low early runs mean onboarding is too harsh
- Testable Hypothesis: among sessions containing at least three Normal Play runs ending in a loss, the mean final score on the third run will be higher than the mean final score on the first run

### Metric #3: Highest Height and Death Height

![Highest Height vs Run bar chart](./analytics-metrics-doc-assets/highest-height-vs-run.png)

![Death Height vs Run bar chart](./analytics-metrics-doc-assets/death-height-vs-run.png)

- Description: two separate readings per lost run, both climbed height above the start in world units. Highest Height is the peak the monkey ever reached, and Death Height is where the cobra caught it. The gap between them is the ground lost to falls before the loss, and zero means the run ended at its peak
- Justification: chosen because difficulty follows height ([Balance Design](balance-doc.md)), so Highest Height shows how far skill carries the player, Death Height clusters reveal difficulty walls, and the gap between the two reveals falls, guiding reshaping of the ramped difficulty curve
- Interpretation: a Highest Height that barely grows across runs means a skill ceiling, Death Heights clustered at one height mean a hazard curve turns on too sharply there, and a Death Height well below the Highest Height means the branch hit drop is too large
- Testable Hypothesis: in at least 75% of Normal Play runs ending in a loss, the difference between the Highest Height and the Death Height will be no greater than 20 m

### Metric #4: Run Duration vs Run

![Duration vs Run bar chart](./analytics-metrics-doc-assets/duration-vs-run.png)

- Description: how many seconds each lost run lasted, from first input to loss
- Justification: chosen because runs should be short enough to retry yet long enough to build tension, and duration with height exposes stamina starvation and guides drain and restore tuning
- Interpretation: under 15 s means onboarding is too harsh, 30 to 90 s and growing is the intended range, and over 3 min means late hazards or stamina are too generous
- Testable Hypothesis: the median duration of Normal Play runs ending in a loss will fall between 30 and 90 seconds

### Metric #5: Height vs Time

![Height vs Time line chart](./analytics-metrics-doc-assets/height-vs-time.png)

- Description: the monkey's height every 2 s through one run. It shows pace, stalls, and falls
- Justification: chosen because the loss moment alone hides how a run went, while plateaus mark webs or empty stamina and dips mark branch hits, pinpointing where the hazard curves need changes
- Interpretation: a steady slope means a smooth run, plateaus mean a web or exhaustion, and sharp dips high up mean late branch density is too punishing
- Testable Hypothesis: across Normal Play runs ending in a loss, at least 70% of consecutive two-second sampling intervals will show an increase in player height

### Metric #6: Stamina vs Time

![Stamina vs Time line chart](./analytics-metrics-doc-assets/stamina-vs-time.png)

- Description: stamina every 2 s through one run, with bananas marked in the run's banana table
- Justification: chosen because stamina is the heart of the core twist, so the curve should be a drain-and-refill sawtooth, and it guides tuning of `staminaUpwardDrainPerU`, `fruitStaminaRestore`, and the banana spawn curve
- Interpretation: a sawtooth means the grab loop works, a long flat zero means refills are too scarce, and a curve never below 50 means the drain is too weak for bananas to matter
- Testable Hypothesis: across Normal Play runs ending in a loss, fewer than 25% of recorded stamina samples will be at or below 10 points on the 100-point stamina scale

### Metric #7: Event Counts per Run

Bananas, branch hits, and web encounters.

![Banana event table](./analytics-metrics-doc-assets/banana-table.png)

![Web encounter and branch hit tables](./analytics-metrics-doc-assets/web-and-branch-tables.png)

- Description: how many bananas were grabbed, branches hit, and webs met in each run, each with its time and height
- Justification: chosen because bananas against hits is direct evidence of the Earned Rewards and Risk Tied To Reward pillars, and it checks that spawn rolls match the curves in the asset
- Interpretation: many hits with few bananas means careless grabbing or overlapping branches, many bananas with few hits means grabbing is too safe, and hits concentrated high up mean late density outpaces skill
- Testable Hypothesis: across Normal Play runs ending in a loss, the mean number of banana pickups per run will exceed the mean combined number of branch hits and web encounters per run

## Alpha Analytics Findings

Across five recorded runs, average run duration was 48.8 s, and average final height was 139. Run durations ranged from 2.0 to 75.5 s, while final heights ranged from 0 to 216. This variation highlights early-run progression as an area for further investigation.

All five runs recorded zero banana pickups and zero banana score, with all points coming from climbing height. This suggests that the intended fruit-grabbing loop was not evident in these recordings. Further testing should determine whether players need clearer grabbing instructions and confirm that successful pickups are recorded correctly.

Four web encounters were recorded across three runs, while no branch hits were recorded. These results show that players encountered webs, but do not establish their effect on survival. Together, these findings identify early-run progression and event-tracking verification as priorities for Beta testing. Combined with the playtest observations and survey responses in [Playtest Review](playtest-review-doc.md), they also support further investigation of fruit-grab tutorialization.
