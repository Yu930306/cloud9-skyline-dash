# SKYLINE DASH

A 60-second neon arcade dash made for the **Cloud9 booth** — Cloud9 × JetBrains:
Sky's The Limit Hackathon 2026, **Category 3: Event Mini Game** (Devpost).

Pilot a Cloud9-blue hover drone through a neon skyline. Grab energy orbs,
dodge buildings, mines and holo-panels, chain combos, dash through gaps.
One run lasts 60 seconds; the local top-5 board keeps the booth rivalry going.

![Title screen](media/title.png)
![Gameplay](media/gameplay.png)
![Game over](media/gameover.png)

## Play it

- **Linux:** download `skyline-dash-linux.zip` from the itch.io page, unzip,
  run `./skyline-dash.x86_64`.
- **Windows:** download `skyline-dash-windows.zip`, unzip, run
  `skyline-dash.exe`.
- **Demo video:** `build/skyline-dash-demo.mp4` (80 s, real gameplay) — kept in
  this workspace for the YouTube upload; not committed to git (see below).

## Controls

| Input | Action |
|---|---|
| Arrows / WASD | Steer the drone |
| Space / Shift | Dash (burst of speed + brief invulnerability, 1.2 s cooldown) |
| Esc / P | Pause |
| R | Restart run |
| Enter / tap | Start, restart after game over |
| On-screen buttons | Touch controls (move + DASH) — works with mouse too |

## Rules

- 60 seconds on the clock. The city scrolls faster as the run goes on.
- Energy orb: **+10 × combo multiplier** (x1 → x5 as your combo grows).
  Combo lasts 3 s per orb; a hit resets it.
- Near miss (threading past an obstacle): **+15**.
- Surviving earns +2/s. Three hearts — a hit costs one, plus 1.5 s of
  invulnerability. Lose all three and the run ends early.
- Top 5 local scores are saved on the machine (`user://highscores.json`).

## Booth design (why it fits a Cloud9 event stand)

- **10 seconds to learn:** one screen, two inputs (move, dash). No menus to
  read, no account, no loading.
- **60 seconds a run:** a passer-by finishes a full game while waiting for a
  signing or a match break; instant restart keeps the queue moving.
- **Built for spectating:** big score, combo counter and hearts readable from
  two metres away; a persistent top-5 board turns strangers into rivals.
- **Attract mode:** with no input the game plays itself (autopilot), so the
  stand is never a dead screen — anyone can grab the controls mid-flight.
- **Runs anywhere:** keyboard and touch; Linux and Windows builds.

## Tech

- **Engine:** Godot 4.3 (.NET / C#), Compatibility renderer.
- **Language:** 100% C# (9 scripts, ~1,900 lines) — no GDScript.
- **JetBrains tooling:** the C# code was opened and code-inspected in
  **JetBrains Rider 2026.3.0.2** — headless `inspect.sh` completed with
  exit 0 (twice), and the Rider GUI opened the loaded solution; see
  [AI_SHOWCASE.md](AI_SHOWCASE.md) for the exact steps and the one step
  still pending (license activation needs a JetBrains account or the
  Devpost trial code). The `.idea/` folder is in this repo, and
  `media/rider-solution.png` shows Rider with the solution loaded.
- **Art:** 100% procedural / drawn in code (parallax skyline, drone, orbs,
  particles). No third-party game art, no Riot/VALORANT assets — the name,
  drone and "C9" marks are original work for the Cloud9 event itself.
- **Audio:** 100% synthesized WAV (see `tools/gen_audio.py`) — no licensed
  music or samples. An 8-second synthwave loop plus 8 sound effects.
- **Testing:** headless self-test mode (`--selftest`) plays full runs with the
  autopilot; see [BUILD_LOG.md](BUILD_LOG.md) for the real numbers.

## Build from source

Requirements: Godot 4.3 mono editor + .NET SDK 8.

```sh
# import + generate the C# project, then build
godot --headless --editor --import --path .
dotnet build SkylineDash.csproj -c Debug
# run (add --demo for autopilot attract mode, --selftest for a headless full run)
godot --path . -- --demo
```

Exports use `export_presets.cfg` (Linux + Windows). The project was verified
with: `dotnet build` 0 errors, 4 headless self-test runs (scores 9974 / 7316 /
10404 / 1069, 0 errors), exported Linux binary run-tested under Xvfb.

## Why no browser build

This project intentionally has **no Web export**. Godot 4 C# projects cannot
be exported to the web in any official release — verified 2026-11-30 against
the Godot docs (still true in 4.7.2) and issue godotengine/godot#70796, and
the 4.3 mono export templates ship no web templates at all. The brief asked
for Godot 4 + C# (to use Rider) *and* a web build; those two requirements are
mutually exclusive in Godot 4, so the playable demo is the desktop builds +
the demo video. A GDScript port (web-capable) or a Unity build (C#-on-web)
are the alternatives — see [SUBMISSION.md](SUBMISSION.md).

## Project layout

```
Main.tscn / project.godot   entry point, Godot 4.3 C# project
scripts/                    Main, Player, Skyline, Orb, Obstacle, Hud,
                            FxLayer, Sfx, Scores, GameConfig  (all C#)
assets/audio/               synthesized WAVs (pickup, dash, hit, music loop…)
tools/gen_audio.py          regenerates every sound from formulas
tools/record_video.sh       records the demo video under Xvfb + ffmpeg
media/                      real screenshots (title / gameplay / game over /
                            Rider with the solution loaded)
build/                      demo video + desktop builds + itch.io zips
```

## License

MIT — see [LICENSE](LICENSE). Copyright (c) 2026 Yu Hongyi.
