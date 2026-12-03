# Analytics Pull Script

`tools/firebase/pull_firebase_analytics.py` downloads the play analytics the
game uploads to Firestore, then writes each session as a playledger `.json`
and renders it to `.md`. It needs only the Python standard library, plus the
playledger tool for the `.md` files.

The upload contract and the access rules are in
[Analytics Cloud Setup](analytics-cloud-setup-doc.md). Reader account setup
is there too.

## Install

Python 3.14 runs the script. Install the playledger tool from its release
tag (needs Git):

```text
python -m pip install "git+https://github.com/kami-lel/u3d-playledger-md.git@v1.0.0#subdirectory=md-report-generator"
```

Without the tool the script still writes every `.json`, then prints this
install command in place of each `.md`.

## Config File

The script reads `tools/firebase/firebase-config.local.json`, which is
git-ignored and holds 2 keys:

```json
{
  "projectId": "your-project-id",
  "webApiKey": "your-web-api-key"
}
```

Use `--config` to read another file. The script never prints the file's
contents or the key.

## Pull Command

```text
python tools/firebase/pull_firebase_analytics.py <folder> [--config tools/firebase/firebase-config.local.json]
```

- `<folder>`: **required**, where the reports land. The folder is created when
  missing. The script has no default location, so it never writes anywhere
  you did not name.
- `--config <file>`: optional, the config file above.
- `--help`: prints the command.

The script asks for the reader's email and password, then signs in. It never
stores them. The reader account must already exist; see
[Analytics Cloud Setup](analytics-cloud-setup-doc.md).

## Output Files

Each session becomes 2 files, one per subfolder of `<folder>`:

```text
<folder>/json/v<appVersion>/0<sessionStart>-<source>-<uid>.json
<folder>/md/v<appVersion>/0<sessionStart>-<source>-<uid>.md
```

- `<appVersion>`: the game version the run was played on
- `<sessionStart>`: the session start, `yyyy-MM-dd_HH_mm_ss`
- `<source>`: `editor`, `development`, or `release`
- `<uid>`: the first 6 characters of the anonymous player ID

A session's runs are merged into one file, ordered by run number. Running the
command again overwrites the same files.

## Errors

The script exits `0` on success and `1` on an error. A missing `<folder>`
exits `2` before any sign-in.

| Message | Cause |
| --- | --- |
| `config not found: <path>` | the config file is missing |
| `config is not valid JSON: <path>` | the config file does not parse |
| `config is not an object: <path>` | the config file is not a JSON object |
| `config lacks projectId or webApiKey: <path>` | a key is missing or empty |
| `HTTP <code>: <message>` | sign-in or a read failed; the message comes from Firebase |
| `network error: <reason>` | the request never reached Firebase |
| `error: cannot write reports: <reason>` | the folder cannot be written |

Some documents are skipped, not fatal. Each prints `skipped <document id>:
<reason>`, and the other runs still merge:

| Reason | Cause |
| --- | --- |
| `missing uid or sessionStart` | the document lacks an ID field |
| `run is not an integer` | the run number is not a whole number |
| `json is not readable` | the `json` field does not parse |
| `json is not an object` | the `json` field is not a JSON object |
| `json is not playledger format 1` | the `playledger` version is not `1` |
| `json does not hold exactly 1 run` | the session does not hold 1 run |
| `duplicate run number` | an earlier document already holds that run |

A session whose names are unsafe as file names, such as an `appVersion` with
a slash, is not written. Its result reads `name text not written`.

A `.md` that cannot be rendered fails the whole pull with `playledger failed:`
followed by the tool's error, while the `.json` stays on disk.

## Tests

The offline tests need no network and no installed playledger:

```text
python -m unittest discover -s tools/firebase
```
