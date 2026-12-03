# Analytics Cloud Setup

Play analytics upload to the same Firebase project as the
[leaderboard](leaderboard-doc.md). Each run is stored as 1 Firestore document
in `analyticsRuns`, read back later by
[pull_firebase_analytics.py](analytics-pull-doc.md). This page covers the
console steps the leaderboard setup does not: the rules, the reader account,
and the data limits.

## Console steps

Do these after the [leaderboard setup](leaderboard-doc.md#enable-the-online-board),
in the same project:

1. Under Authentication, check that the **Anonymous** provider is enabled. The
   game signs players in anonymously; analytics share that identity.
2. Under Authentication, enable the **Email/Password** provider. Only the
   reader account uses it.
3. Under Cloud Firestore > Rules, publish
   [firestore.rules](../tools/firebase/firestore.rules). It adds the
   `analyticsRuns` and `analyticsReaders` rules beside the leaderboard rules.
4. Under Authentication > Users, add the reader user with an email and password
   of your choice. Copy its **User UID**.
5. Under Cloud Firestore, create the document `analyticsReaders/{uid}` with
   the reader's User UID as its ID. Any field is fine; a boolean `enabled`
   set to `true` is the usual choice.

The reader email, password, and UID never enter git. The pull script prompts
for the email and password at each run and never stores them.

## Who can read and write

| Client | `analyticsRuns` | `analyticsReaders` |
| --- | --- | --- |
| Player, signed in | create and update own run only | no access |
| Reader, has `analyticsReaders/{uid}` | read | no access |
| Anonymous, or other signed-in user | no access | no access |

- No client deletes a run.
- A run document is accepted only with exactly these fields: `uid`,
  `sessionStart`, `run`, `appVersion`, `source`, `platform`, `json`,
  `updatedAt`.
- The document ID must be `{uid}_{sessionStart}_{run}` and match those fields.
- `source` is `editor`, `development`, or `release`.
- `json` is at most 500,000 characters.
- `updatedAt` is the server request time.
- Leaderboard rules are unchanged.

## Data written

| Field | Type | Value |
| --- | --- | --- |
| `uid` | string | anonymous Auth UID |
| `sessionStart` | string | `yyyy-MM-dd_HH_mm_ss` |
| `run` | integer | run number, from 1 |
| `appVersion` | string | `Application.version` |
| `source` | string | `editor`, `development`, or `release` |
| `platform` | string | `Application.platform` name |
| `json` | string | whole playledger JSON holding this 1 run |
| `updatedAt` | timestamp | server request time |

## Quota and limits

- Free Spark quota: 20,000 document writes a day, shared with the leaderboard.
  Uploads are not sent on every event. A run uploads at its start, at its end,
  at app pause, and every 30 seconds while it runs (`uploadIntervalS` in
  `AnalyticsConfig`).
- Firestore's 1 MiB document limit: `json` is capped at 500,000 characters, so
  an oversize run is skipped with a warning instead of written.
- A failed upload keeps only the newest copy of the run in memory and retries
  at the next upload. Gameplay never waits for the network.
- Closing the tab or game mid-run can lose the last 30 seconds in the cloud.
  Desktop keeps the local `.json`; web does not.
- Keep the project on Spark with no billing account, as the leaderboard does.

## Rules tests

The emulator tests for these rules run with the leaderboard tests' toolchain
(Node.js 20 and Java 17). From the repository root:

```powershell
npx --yes firebase-tools@13.35.1 emulators:exec --config tools/firebase/firebase.json --project demo-monkobra --only auth,firestore "node --test tools/firebase/analytics-rules.test.mjs"
```

The tests refuse to run without emulator environment variables and clear only
the local demo database.
