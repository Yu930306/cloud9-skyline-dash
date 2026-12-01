# SKYLINE DASH — build & verification log

All entries are real runs on this machine (Linux sandbox, Godot 4.3 mono,
.NET SDK 8.0.428). No numbers are invented.

## Toolchain (installed 2026-11-30, all free)
- Godot 4.3 stable mono (C#): `Godot_v4.3-stable_mono_linux_x86_64.zip`
  (github.com/godotengine/godot/releases/download/4.3-stable), verified
  `4.3.stable.mono.official.77dcf97d8`. Installed to `~/.godot-bin-mono/`.
  (Kept outside the repo: it is a 500 MB+ engine binary, not project source.)
- .NET SDK 8.0.428 via dotnet-install.sh (`~/.dotnet`). First install failed:
  the installer extracts to `$TMPDIR` and /tmp is a 512 MB tmpfs — fixed by
  setting TMPDIR to a directory on the home disk. (Lesson recorded.)
- Mono export templates 4.3 (`~/.local/share/godot/export_templates/4.3.stable.mono/`).
- Rider 2026.3.0.2 stable (released 2026-11-24, build RD-263.7307.355),
  downloaded from the JetBrains releases API
  (`data.services.jetbrains.com/products/releases?code=RD`, 2,722,723,089
  bytes) to `~/.tools/rider-2026.3.0.2/`. The 2026.3 EAP9 build (2026-10-30)
  was tried first and refused to start — its 30-day EAP expiry passed on
  2026-11-30. Full Rider outcome: see "Rider verification" below.

## Build
- `dotnet build SkylineDash.csproj -c Debug` — **0 errors**. Two compile errors
  fixed on the way: `AudioStreamWAV` → `AudioStreamWav` (Godot 4 rename), and
  a `<Nullable>enable</Nullable>` I added myself produced 28 CS8618 warnings —
  removed to match Godot's generated project file. One deprecation warning
  fixed: `Image.Create` → `Image.CreateEmpty`.
- Godot's headless editor did NOT generate `.csproj`/`.sln` on its own in this
  sandbox, so both files were written by hand in exactly the form Godot 4.3
  generates (SDK `Godot.NET.Sdk/4.3.0`, target `net8.0`). They build and the
  assembly lands in `.godot/mono/temp/bin/Debug/` where the editor expects it.

## Headless self-test (`--selftest`, autopilot plays a full run)
- Run 1: **PASS** — 60.0 s survived (timeUp), score 9974, 219 orbs, 2 hits,
  53 near-misses, 9544 frames, exit 0, no errors.
- Run 2 (after HUD fixes): drone down at 48.6 s, score 7316, 167 orbs, 3 hits,
  42 near-misses, exit 0, no errors. (Autopilot is not invincible; difficulty
  varies run to run, as designed.)
- Run 3 (final code): **perfect run** — 60.0 s survived, 0 hits, score 10404,
  208 orbs, 43 near-misses, 9903 frames, exit 0, no errors.
- Code-review catch after run 3: `Scores.Best()` was called every frame in
  `UpdatePlaying` (a file read + JSON parse per frame). Fixed by caching the
  best score in `Main.cs` (set at title / game-over). Rebuilt, re-exported
  both platforms, re-created both itch.io zips after the fix.
- Run 4 (after the caching fix, final code): drone down at 19.9 s, score
  1069, 45 orbs, 3 hits, 18 near-misses, exit 0, no errors. (Early-death
  variance — the autopilot is not invincible; the fix is validated by the
  clean run, not by the score.)

## Keyboard-input test (real X11 key events via XTest, `tools/keytest.py`)
The autopilot never touches the keyboard path, so it was tested separately
on the exported Linux binary under Xvfb: Enter starts, arrows/WASD steer
(drone visibly moved, collected orbs blind: score 160, combo x3, 1 hit taken),
Space dashes, Esc opens the "PAUSED — ESC TO RESUME" panel, Enter resumes,
R restarts (score 0, timer 60, countdown "1", hearts 3/3). All stages
screenshot-verified (`/tmp/keytest_*.png`).

## Game-over screen
Verified visually: "TIME UP!" panel with score, best, top-5 board and
"PRESS R / ENTER TO FLY AGAIN"; hearts correctly show 1 filled + 2 empty
after a 2-hit run. The drone-down variant (explosion + hidden drone) is
covered by the self-test runs (timeUp=False paths).

## Visual verification (Xvfb 1280x720, real frames, not mockups)
- 22 screenshots across two sessions + video frame extracts. Checked: title
  panel, countdown, gameplay, game-over, HUD (score/time/combo/hearts/dash),
  touch buttons, popups. Fixes made from what the frames showed:
  1. popup text overlapping when two orbs were collected the same frame
     → random jitter on popup position;
  2. "DASH READY [SPACE]" label overlapping the DASH touch button
     → moved to the bottom strip;
  3. hearts drawn on top of the moon → moon moved to (1150, 150);
  4. combo label clipped at the right edge → right-aligned;
  5. video title overlay collided with the countdown number → dropped the
     burned-in text; the game's own title panel is the title card;
  6. mouse cursor visible in gameplay footage → cursor hidden while flying,
     shown on menus.

## Exports (Godot 4.3 mono, export templates 4.3.stable.mono)
- Linux (`--export-release Linux`): exit 0. `build/linux/skyline-dash.x86_64`
  (66 MB) + `skyline-dash.pck` + data dir. **Run-tested**: launched the exported
  binary under Xvfb with `--demo`, screenshotted live gameplay (score 82,
  combo x6, "CLOSE! +15") — plays.
- Windows (`--export-release Windows`): exit 0. `build/windows/skyline-dash.exe`
  (84 MB) + `.pck` + data dir. First attempt completed with one warning
  (rcedit missing — only affects embedding the icon into the .exe); fixed by
  setting `application/modify_resources=false` in the preset; re-export clean.
  (The .exe was not executed here — no Windows machine in this sandbox;
  it is the standard Godot mono Windows export of the same verified build.)
- First Linux export failed: `export_presets.cfg` used `#` comments, which
  Godot's config parser rejects — the file then parses as having zero presets.
  Fixed by switching comments to `;`.

## Web export — NOT possible with C# in Godot 4 (verified, not assumed)
- Godot 4.3 mono export templates contain **no web templates at all** (only
  android/ios/linux/macos/windows). Godot's own docs (4.0–4.7): "Projects
  written in C# using Godot 4 currently cannot be exported to the web."
  Verified against a live check 2026-11-30: still true in 4.7.2 (18 Aug 2026);
  4.8 dev snapshots do not include it; issue godotengine/godot#70796 was locked
  19 Jun 2026 ("evaluating solutions"). So the brief's "Godot 4 + C# + web
  export" combination is impossible as specified. Decision: keep Godot 4 + C#
  (the JetBrains/Rider requirement — the point of the hackathon) and ship the
  playable demo as downloadable desktop builds + the demo video. Alternatives
  for the parent: a GDScript port for a web build, or Unity for C#-on-web.
  This is documented in README.md, SUBMISSION.md and AI_SHOWCASE.md — not hidden.

## Rider verification (2026-11-30, JetBrains Rider 2026.3.0.2 stable)
- EAP9 first: refused to start, "This IDE build has expired" (EAP 30-day
  expiry, build dated 2026-10-30, expired 2026-11-30).
- Headless code inspection: `bin/inspect.sh SkylineDash.sln -e
  inspection-report -v1` — completed, **exit 0** ("Analyzing code… Done.").
  A second run with `-format json` also exited 0. Both runs wrote only the
  inspection profile description (`.descriptions.xml`, 453,040 bytes) — this
  Rider version's `inspect.sh` did not emit a results file with a problem
  count, so no "0 problems" number is claimed. Log: `rider-inspect.log`.
  (The first inspect run was interrupted by a sandbox service restart
  before finishing; it was re-run to completion afterwards.)
- GUI run under Xvfb (`bin/rider.sh SkylineDash.sln`): EULA accepted,
  anonymous data sharing declined ("Don't Send"), solution loaded (Solution
  tree: SkylineDash · 1 project, Dependencies, scripts — screenshot
  `media/rider-solution.png`). The GUI was driven with `tools/xclick.py`
  (XTest pointer clicks, written for this verification). License dialog then
  appeared: Free Non-commercial use / Paid license / Start trial — **every
  path requires a JetBrains account login**; no JetBrains account exists in
  this sandbox and none was created, so no license was activated and no
  interactive editing/building was done inside Rider here. That step waits
  for the Devpost trial code (or a JetBrains account) on a desktop machine.
- `.idea/` generated by Rider (2026.3 layout: `.idea/.idea.SkylineDash/.idea/`
  with `encodings.xml`, `.gitignore`, two doctool stamps) — in the repo.

## Demo video
- `build/skyline-dash-demo.mp4`: 80 s, 1280x720, 30 fps, H.264 + AAC,
  11.9 MB. Real gameplay captured with ffmpeg x11grab under Xvfb (demo
  autopilot: title → countdown → full run → game over → instant restart),
  with the game's own 8 s synthwave loop mixed underneath.
  Frame-checked at t=2 (title), t=10 (gameplay), t=55 (mid-run).

## Remaining work (needs the parent / a browser — not done here)
- Create the GitHub repo, push this directory, make it public.
- Create the itch.io page; upload `build/linux/` + `build/windows/` zips
  (or the video + download links).
- Upload `build/skyline-dash-demo.mp4` to YouTube.
- Devpost registration, JetBrains trial-code email (arrives ≤ 5 business days
  after registration), then activate Rider with the trial code (or a JetBrains
  account) on a desktop machine, open the project in Rider and re-verify —
  this is the one Rider step that could not be done in the sandbox (no
  JetBrains account here; every license path needs an account login).
- Submit on Devpost before 2027-01-12 11:00 PT (2027-01-13 03:00 Beijing).
