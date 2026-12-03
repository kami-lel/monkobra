# MonKobra: Build Documentation

Unity `6000.3.22f1`. Every build uses its own Build Profile in `Assets/Settings/Build Profiles/` and goes to `builds/Monkobra v<version>+<Target>`, version from Player Settings. The profiles carry no Player Settings override, so every build reads the project's Player Settings and the version needs bumping only there; keep it that way, since a profile with its own override keeps a stale copy (WebGL-only values such as the exception support, IL2CPP code generation, and stripping level sit in the global Player Settings under their WebGL keys). No build is committed; `builds/` stays gitignored. Build only from the profile; change a setting in the profile, never per build.

## Leaderboard Config

Every build takes the Firebase project key from
`tools/firebase/firebase-config.local.json`, ignored by git, so write it once on
each machine that builds, in the shape given in
[Leaderboard](leaderboard-doc.md#local-file). The build fills the config asset
from it and restores the asset afterwards. Every build is a release build
(Development Build off), so each one uploads analytics and shows the online
leaderboard; a development build or the Editor does so only when its
`AnalyticsManager` box is ticked. Without the file the build warns and goes on
with no key: the lose screen shows **LEADERBOARD UNAVAILABLE** and nothing
uploads; an invalid file fails the build.

## Deploy Steps

Steps for publishing all 3 builds:

1. Cut all 3 builds from 1 commit, with 1 version in Player Settings, the same for each
2. Build `GithubPages`, `ItchIO`, and Windows, each with Development Build off
3. Publish the itch page per [itch.io](#itchio), its zip from `builds/Monkobra_v<version>_Itch`
4. Copy the GitHub export into `Team4-Lu_Lu` as a new folder `Monkobra_v<version>`, dots dropped (eg `Monkobra_v100alpha` for 1.0.0-alpha), then commit and push; older folders stay
5. Check the differences in [Known Differences](#known-differences) before announcing

## GitHub Pages

Profile: `GithubPages` (WebGL)
Location: `builds/Monkobra v1.0.1+GitHub`

Profile settings (Pages cannot set response headers):

- Compression Format: `Disabled`; a `Gzip` or `Brotli` build fails to load
- Decompression Fallback: off; tick it only if size forces compression back on
- WebGL Template: `FitWindow` (`Assets/WebGLTemplates/FitWindow/`): keeps the game at 16:9 and scales it to the largest box the browser window allows, black bars filling the rest, rendering at the screen's real pixel density; a Fullscreen button sits at the bottom right once the game is up. For touch play it sets `touch-action: none`, switches off text selection and the tap highlight, and blocks the long-press context menu, so no drag scrolls or zooms the page and a held finger (the grab) stays with the game. It reaches a build only on the next export; never edit `Monkobra/` by hand. Set `MAX_RENDER_HEIGHT` in its `index.html` to cap the render resolution if frame rate drops. It also draws the [Loading Page](#loading-page)
- Splash Screen: "Show Splash Screen" off (Player Settings > Splash Image), so the loading page hands straight over to the title
- Development Build: off, a release build, so the export is smaller and faster; the hack keys stay live with no hints ([Dev Keys](#dev-keys))
- Default Canvas: 1280×720 (720p), only the starting size, since `FitWindow` resizes the canvas to the window; the `GameplayScene` Canvas Scaler uses the same 1280×720 reference, so the UI lays out the same at any size
- Scenes: the global list, in order `TitleScene` (the startup scene), `IntroComicScene`, `LevelSelectScene`, `GameplayScene`; `Monkobra > Build > Intro Comic` puts the comic scene after the title

Phones: iOS browsers (all WebKit) have no Fullscreen API for a canvas and cannot lock the orientation. The `FitWindow` template therefore hides the Fullscreen button there and shows an Add to Home Screen hint, links `manifest.webmanifest` for a chrome-less launch from the home screen, and, on a touch phone held in portrait, covers the page with a rotate message and calls `RunController.PauseFromBrowser`, so a live run waits behind the pause screen

Steps:

1. Put the [leaderboard's local file](#leaderboard-config) in place
2. `File > Build Profiles`, select `GithubPages`, click Build, choose the location
3. Test, since WebGL will not run from `file://`:

```bash
python3 -m http.server 8000 --directory "builds/Monkobra v1.0.1+GitHub"
```

## itch.io

Profile: `ItchIO` (WebGL)
Location: `builds/Monkobra_v<version>_Itch`

Profile settings: same as GitHub Pages, Development Build off (a release build; `Disabled` works; gzip is the fallback, avoid Brotli).

Steps:

1. Put the [leaderboard's local file](#leaderboard-config) in place
2. `File > Build Profiles`, select `ItchIO`, click Build, choose the location
3. Zip the folder's contents, so `index.html` sits at the zip root
4. Page settings: Kind of project `HTML`, tick "played in the browser"; Mobile friendly on, orientation landscape; description from [itch-description.html](itch-description.html): open it in a browser, copy all, paste into the editor's normal view
5. Embed options: "Embed in page" with a manual size of 1280×720; `FitWindow` fits the game into whatever frame size is set
6. Frame options: leave "Fullscreen button" unticked; the game's own Fullscreen button does the job
7. Set visibility to Draft while testing, then Public
8. Re-upload: upload the new zip, delete the old one
9. Check: load in a private window, watch the devtools Network tab

Limits: 1,000 files, 240 characters per path, 500 MB total, 200 MB per file.

## Known Differences

- itch: keys reach the game only after 1 click inside the frame
- saves (Hardcore unlock, achievements, nickname, leaderboard identity) are tied to the host: itch, GitHub, and Windows keep separate ones; the online board is shared
- iPhone: the itch frame, the own tab, and the home screen icon are expected to keep separate saves
- an itch re-upload is expected to change the game's own address, so a home screen icon must then be added again
- an itch re-upload is expected to reset saves, unverified on Unity 6

## Loading Page

Both WebGL builds open on a loading page drawn by `FitWindow/index.html` (HTML and JS, before Unity starts), over the game canvas:

- Team logos: first USC Games (left, on the background) and Peel Five (right, on its light plate) side by side, a thin divider on the centre line; they fade in, hold, and fade out to the background colour (never black), and after a short pause the loading picture fades in, all while the game downloads; a click or a key cuts the hold short but keeps the fades, and a reload in the same tab skips them too (`LOGOS_ONCE_PER_SESSION`); `LOGOS_USC_PLATE` puts a dark plate behind USC Games, off by default; the timings sit at the top of the script
- Picture: the TitleScreen picture (vines, Monkobra logo, branch) on `#0A1F12`; the cobra eats a row of dots along the branch, each dot becoming one body segment, while the monkey hops ahead and lands at the end
- Progress: the cobra's head follows the real download progress of `createUnityInstance`, smoothed, and never faster than `LOADER_MIN_DURATION_S` (1.3 s) allows, counted from when the loading picture is fully in, so a cached, near-instant load still shows one short chase; the tuning constants sit at the top of the script
- Hand-over: its last frame is the `TitleScreen` prefab picture, with "Loading" where the title shows its start prompt; `TitleScreen` calls `Plugins/WebGL/TitleScreenLoader.jslib` after its first frame and the page then fades out, or after 8 s if no call comes
- Input: while the page is up it takes every click, tap and key, so none reaches Unity underneath and starts the title unseen; keys keep their browser default
- Art: `WebGLLoaderArt` (Editor script) copies `Sprites/TitleScreen/*.png` and the UI font (`Fonts/Baloo2/Baloo2-SemiBold.ttf`, see [UI Style](ui-style-doc.md)) into the build's `TemplateData/TitleScreen/` after every WebGL build, so the page and the prefab share one set of files
- Layout: one 1280×720 table, written twice: the `LAYOUT` block of `index.html` and the table in `TitleScreenLayoutBuilder` (Editor script), which builds the `TitleScreen` prefab picture from `Monkobra > Build > Title Screen`; change both together and rebuild, or the hand-over shows a jump

The Windows build has no page: it opens on the title and shows no team logos.

## Dev Keys

The hack keys (F1~F3 cheats, F4 Hardcore lock, F9 Spider King jump, 1~4 spawns, see [Hack Shortcuts](monkobra-tdd.md#hack-shortcuts)) and their hints show only when `Debug.isDebugBuild` is true. Every shipped build (`GithubPages`, `ItchIO`, Windows) has Development Build off, so the keys stay live with no hints, F12 is dead, and a player who knows the keys can use them, including posting an inflated score to the online board. This is known and not fixed.

## Windows

Location: `builds/Monkobra v1.0.1+Win`

Profile settings: Development Build off, a release build. The box is a per-machine setting, so check it on each machine before building.

1. `File > Build Profiles`, select Windows, click Build, choose the location
2. Run the `.exe`
3. Zip the whole folder
