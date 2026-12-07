# C9 Reflex — build notes (GDScript port, 7 Dec 2026)

## What this is

Godot 4.7.2 (plain edition), GDScript. Menu → 3-2-1 countdown → 60s round →
results (score, accuracy, best combo, hits, top-5 local high scores) →
instant replay. Standard targets 100 pts, bonus targets 250 pts, decoys
−150 pts + combo break, combo ×1→×2→×3→×5, difficulty ramp, mouse + touch,
synthesized SFX, all art drawn in code. No external assets, no Riot content.

Behaviour-for-behaviour port of the C# v1, which is preserved intact at
`../game-csharp/` (Godot 4.7.2 .NET edition + .NET 8 SDK). The port exists
because Godot 4 has no C# web export, and Tobex picked the link route:
judges must play the game from a web link.

## Toolchain (portable, under ~/workspace/tools — survives VM replacement)

- Godot (plain): `~/workspace/tools/godot/Godot_v4.7.2-stable_linux.x86_64`
  (`--version` → `4.7.2.stable.official.ed1daf0bf`)
- Godot (.NET, for the preserved C# project):
  `~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64`
- .NET 8 SDK: `~/workspace/tools/dotnet` (`dotnet --version` → `8.0.428`)
- Export templates: `~/.local/share/godot/export_templates/4.7.2.stable/`
  (plain) and `~/.local/share/godot/export_templates/4.7.2.stable.mono/`
- Install sources (for rebuilds): `~/workspace/tools/downloads/`
  (`Godot_v4.7.2-stable_linux_x86_64.zip`,
  `Godot_v4.7.2-stable_export_templates.tpz`, plus the mono equivalents)

## Install quirks on this VM (worth knowing for reinstalls)

- The mono export-templates package contains **no web templates** (C# can't
  export to web, so they are omitted). The plain
  `Godot_v4.7.2-stable_export_templates.tpz` (1.28 GB) is the one that has
  `web_nothreads_release.zip` etc. — download that, not the mono one.
- `curl` to github.com drops the connection mid-download (exit 18, partial
  file). Resume with `curl -C - --retry 5 --retry-all-errors` — it completed
  on the second attempt (744 MB → 1.28 GB).
- `dotnet-install.sh` reports failure but the SDK still extracts fine: the
  tarball preserves uid/gid 2001 and `tar` cannot chown in this container.
  The files land correctly anyway; `dotnet --version` proves it.
- Installers use `TMPDIR` for download/extraction — `/tmp` here is a 512 MB
  tmpfs and fills up. Point `TMPDIR` at a folder on the main disk, and extract
  the 1.28 GB tpz to a staging folder on the main disk, never /tmp.
- The Web export fails if the target folder does not exist
  ("Target folder does not exist or is inaccessible") — `mkdir -p
  ../export/web` before exporting.
- `export_presets.cfg`: `binary_format/architecture` is a **string**
  (`"x86_64"`), not an int.

## Port notes (C# → GDScript)

- `Main.cs` → `main.gd`, `Target.cs` → `target.gd`, `Sfx.cs` → `sfx.gd`.
  Same constants, same numbers, same order of operations (spawn chances
  70/15/15, combo thresholds 3/6/10 → ×2/×3/×5, spawn interval 0.9s→0.45s,
  lifetimes, radii, speeds, points 100/250/−150).
- GDScript gotchas applied: `maxi`/`maxf`/`lerpf`/`clampf`/`ceili` instead of
  `max`/`min`/`lerp`/`clamp` (the untyped variants return Variant and the
  warning is an error by default); explicit types on every `Dictionary.get`
  result; `JSON.parse_string` + `typeof` checks for the high-score file;
  `sort_custom` lambda for the top-5 table; `PackedByteArray.encode_s16`
  for the synthesized PCM in `sfx.gd`.
- One deliberate difference: the menu footer reads "Godot + GDScript" instead
  of "Godot + C#". Everything else is behaviour-identical.
- High scores share the same file (`user://c9reflex_scores.json`) and app
  name (`C9Reflex`), so scores earned in the C# build carry over — verified:
  the GDScript smoke run's 1150 topped the C# runs' 700 and 350 in one table.
- `game-csharp/` keeps its own `BUILD_NOTES.md` with the C# history.

## JetBrains tool (for the submission evidence)

- Do NOT install an IDE yet — the licence codes arrive ~14 Dec (one-off Gmail
  check scheduled, cron `cloud9-jetbrains-codes-check-dec14`).
- Honest fit for a GDScript Godot project: **IntelliJ IDEA with the Godot
  plugin** (JetBrains' official Godot support: GDScript syntax, run configs,
  debugging; Junie AI is available in IntelliJ IDEA too). Rider is
  .NET-focused and its Godot support is C#-oriented — it is the right tool
  for the preserved C# project, not this one.
- Once IntelliJ IDEA is installed with the codes, open this `game/` folder in
  it and commit the resulting `.idea/` folder as the required evidence of
  JetBrains tool use.

## Verification (all 7 Dec 2026)

- Compile check (skill's `check_scripts_compile.gd`):
  `scripts checked: 3, broken: 0`.
- Headless smoke test (editor):
  `godot --headless --path game --quit-after 6000 -- --smoke-test` →
  `SMOKE-TEST RESULT score=1150 acc=31 hits=10 shots=32 bestCombo=x1 spawned=12 highscores=3`,
  exit 0, 0 errors. (Accuracy is low by design: the auto-clicker fires every
  0.25 s even when no target is alive; every spawned target was clicked or
  expired.) Same profile as the C# v1 smoke test.
- **Web export: `--export-release "Web"` → exit 0, no errors.**
  `export/web/index.html` + `index.js` + `index.pck` (28 KB) + `index.wasm`
  (39.5 MB). Single-threaded build (`thread_support=false`), so it serves
  from a plain `python3 -m http.server` with no special headers.
- **Real browser (Playwright Chromium, headless, 1280×720): PASS.**
  Served on http://127.0.0.1:8123/, engine started, menu rendered
  ("C9 REFLEX", PLAY, how-to, footer), a click on PLAY started the countdown
  and the round (timer seen counting 54.7 → 51.8 → 47.1), standard and bonus
  targets spawned and rendered, a blind click mid-round registered without
  errors. Zero page errors, zero console errors, zero failed requests;
  `index.js`, `index.wasm`, `index.pck` all HTTP 200. Screenshots in
  `/tmp/c9-web-test/` (01-menu, 03-round, 04-after-shot, 05-late-round).
  Test script: `hidden_files/browser-test.py`.

## Commands

```bash
GODOT=~/workspace/tools/godot/Godot_v4.7.2-stable_linux.x86_64
cd ~/workspace/goals/cloud9-x-jetbrains-mini-game/game

$GODOT --headless --path . --import                        # first import
$GODOT --headless --path . --script ~/workspace/custom-skills/godot-gdscript/assets/check_scripts_compile.gd  # compile check
$GODOT --headless --path . --quit-after 6000 -- --smoke-test   # headless auto-play test
$GODOT --path .                                        # play in editor (needs display)
mkdir -p ../export/web
$GODOT --headless --path . --export-release "Web" ../export/web/index.html
$GODOT --headless --path . --export-release "Linux" ../export/linux/c9-reflex.x86_64
cd ../export/web && python3 -m http.server 8123        # serve the web build
```

## Still to do (polish, after this port)

- Second mode ("Flick" single-target reaction time) — only if time, per the
  design doc.
- Sound: SFX are synthesized and wired; verify by ear on a machine with audio
  (headless cannot play audio). The browser test ran with autoplay allowed and
  reported no audio errors.
- `.idea/` folder (IntelliJ IDEA + Godot plugin evidence) — add once the IDE
  is installed with the JetBrains licence codes (~14 Dec).
- Public GitHub repo, demo video, methodology write-up, AI_SHOWCASE.md, Devpost
  submit — later steps, not part of this port.
