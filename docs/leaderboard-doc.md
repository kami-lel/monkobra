# Firebase Leaderboard

The lose screen can show real, persistent top scores through Firebase Anonymous
Authentication and Cloud Firestore. It reuses the existing ten rows, fonts and
score source. Gameplay and score calculation are unchanged. The client uses
UnityWebRequest and REST, without a native Firebase SDK or Cloud Functions.

## Enable the online board

1. Create a Firebase project on the **Spark** plan. Do not link a Cloud Billing
   account or upgrade to Blaze. Analytics is optional for this integration.
2. Under Authentication, enable the **Anonymous** sign-in provider.
3. Create a **Cloud Firestore Standard edition** database named `(default)` in
   production mode. Choose its location before continuing.
4. Publish [firestore.rules](../tools/firebase/firestore.rules) in the database's
   Rules tab. These rules are for this game's dedicated database; review before
   replacing rules in a project that already contains other applications.
5. Under Project settings > General, register a Web app if needed to see its
   configuration. Copy `projectId` and `apiKey`. These are public client settings,
   **never** a service-account JSON file or private key.
6. The config `Settings/Firebase/FirebaseConfig.asset` already exists
   and is assigned to `Prefabs/LoseScreen/Leaderboard.prefab`; no menu step is
   needed, and nothing is typed into it for a build.
7. Write the [local file](#local-file) with the 2 copied values, `apiKey` going
   in as `webApiKey`.
8. Make a release build of [Build](build-doc.md) and host it; the Windows
   release build also goes online.
   Finish a run, then finish a lower-scoring run: the saved highest score should
   remain. Use another browser profile/device to check shared rankings.

## Local file

`tools/firebase/firebase-config.local.json`, ignored by git:

```json
{ "projectId": "your-project-id", "webApiKey": "your-web-api-key" }
```

Every build reads it (`FirebaseBuildConfig`, an Editor script in
`Firebase/Editor/`): before the build it sets Project Id and Web Api Key on the
config asset, for every target, and after the build it restores the prior
values. A failed or cancelled build restores them on the
next Editor tick or, if the Editor closed first, the next time the project
loads; check `git status` before committing after one.

| Local file | WebGL release build | Windows release build |
| --- | --- | --- |
| valid | key set, online board, analytics upload | key set, online board, analytics upload |
| missing | warns and goes on; **LEADERBOARD UNAVAILABLE**, no analytics upload | warns and goes on; **LEADERBOARD UNAVAILABLE**, no analytics upload |
| not JSON, malformed `projectId`, or blank `webApiKey` | fails | fails |

A development build or the Editor goes online only with `Force Online
Leaderboard` ticked on `AnalyticsManager`; see the [gate](analytics-doc.md#gate).

The committed config stays an empty, disabled template. The Editor fills a
blank asset's keys from the local file for Play. Never commit a filled asset,
and never put private service credentials or a player's refresh token in it or
in the local file.

## The key ships in the build

The file keeps the key out of git, not away from players: every build
contains `projectId` and the Web API key, and anyone who downloads the game can
read them. Firebase treats both as public client identifiers, so the
[rules](../tools/firebase/firestore.rules) are what guard the data (see
[Cost and trust limits](#cost-and-trust-limits)).

The key may also be limited by HTTP referrer (Google Cloud console > APIs &
Services > Credentials > the key > Application restrictions > Websites). If it
is, allow both hosts the game is served from: GitHub Pages, and itch.io, which
runs the game in a frame from a separate file host. Take each exact host from the
Referer of a failing request in the browser's Network tab. A host left off shows
**OFFLINE | SAVED LOCALLY**.

## What is saved

- `/leaderboards/normal/scores/{uid}` and
  `/leaderboards/hardcore/scores/{uid}` hold separate rankings, the latter for
  Hardcore Mode.
- Each document contains only `displayName` and integer `score`. Before a
  nickname is saved, a new player gets a random themed name in `AbcDef` form, eg
  `BananaSwinger`: 2 different words from the 100-word board in
  `Settings/Scoring/PlayerNameConfig`. It is picked once and saved on the
  device; it is editable, and a saved name is never replaced. The online board
  has a name field and SAVE button; Enter also saves while editing. Names accept
  1–16 ASCII letters, digits, spaces, hyphens or underscores, starting with a
  letter or digit, to match the shipped font. Leading/trailing spaces are
  trimmed; markup, line breaks and empty names are rejected. Rendered names
  disable TMP rich text. A nickname is a display label, never a unique login or
  document ID. Names may repeat without merging scores. Renaming updates the
  current mode's existing UID document without reducing its score; the other
  mode adopts the new nickname on its next submission.
- A commit uses Firestore's `maximum` transform so a later lower submission or
  overlapping request cannot reduce a personal best. Equal scores retain
  Firestore's default document-name tie order, rather than favouring this device.
- The top ten are ordered by descending score. A highlighted player in those
  results gets a rank. Outside the top ten, the footer shows the player's best
  and **OUTSIDE TOP 10**, not a fabricated global rank.
- Auth refresh tokens, the chosen nickname and pending per-mode bests use PlayerPrefs,
  scoped to the Firebase project. Clearing browser data, changing browser origins or using another device creates
  another anonymous identity; existing cloud scores remain. There is no
  cross-device account recovery in this prototype.
- Submission starts when the lose screen opens, after the final score settles.
  The pending best is saved before networking. Failed submissions retry at the
  next loss. Uploads can complete across scene changes; stale results never
  repaint another run. Closing the browser can interrupt the upload.
- While connecting, only the local personal best is shown, with `--` as rank.
  Failure shows **OFFLINE | SAVED LOCALLY** and leaves gameplay usable.
  The client does not continuously poll or install background timers.
- Without the online board (no project key, or not a release build and not
  forced), the lose screen's leaderboard panel shows only **LEADERBOARD
  UNAVAILABLE**: no title, table, name field, or SAVE button. Nothing is
  submitted, and no standings are simulated.
- Name input is not auto-focused, so the existing restart controls still work.
  Click/tap the field to type; SAVE/Enter persists locally then resubmits the best.
  Offline renames remain pending until another submission. `TextInputFocus`
  suppresses gameplay/menu shortcuts and hack keys while editing and through the
  frame after focus ends, preventing R, P, E, Space or digits from acting on the run.
  The Latin-only field temporarily disables IME composition while focused,
  after TMP's activation step, and restores the prior IME mode on deselection
  or disable. This avoids Microsoft Zhuyin Shift-mode conflicts. Button hover
  does not steal selection while a text field is focused; explicit clicks work.
- The nickname input and SAVE button are part of `Leaderboard.prefab`; no menu
  builds them.

## Cost and trust limits

The intended deployment uses only Spark-compatible Anonymous Auth and Firestore.
Firestore currently includes 1 GiB storage, 50,000 document reads/day and 20,000
document writes/day. Reads are counted per document, not per leaderboard request.
Keep the project on Spark with no billing account: quota exhaustion limits
availability instead of starting usage-based billing. Pricing policies can change.

Rules require authentication, restrict writes to the signed-in user's document,
validate fields, prohibit score decreases/deletion and limit list queries to ten
documents. Other paths are denied. This is a course-project scoreboard:
client-submitted scores are **not proof of honest play**. A modified client can
submit a fabricated high score or create more anonymous identities; the existing
development/hack controls can also affect scores. Authoritative anti-cheat and
custom server-side rate limiting are outside this prototype.

Sources: [Spark plan](https://firebase.google.com/docs/projects/billing/firebase-pricing-plans),
[Firestore quotas](https://firebase.google.com/docs/firestore/quotas),
[Auth REST](https://firebase.google.com/docs/reference/rest/auth),
[Firestore REST authentication](https://firebase.google.com/docs/firestore/use-rest-api),
[maximum transform](https://firebase.google.com/docs/firestore/reference/rest/v1/Write).
