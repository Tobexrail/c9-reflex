# C9 Reflex — build notes (v1, 7 Dec 2026)

## What v1 is

Godot 4.7.2 (.NET edition), C#. Menu → 3-2-1 countdown → 60s round → results
(score, accuracy, best combo, hits, top-5 local high scores) → instant replay.
Standard targets 100 pts, bonus targets 250 pts, decoys −150 pts + combo break,
combo ×1→×2→×3→×5, difficulty ramp, mouse + touch, synthesized SFX, all art
drawn in code. No external assets, no Riot content.

## Toolchain (portable, under ~/workspace/tools — survives VM replacement)

- Godot: `~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64`
  (`--version` → `4.7.2.stable.mono.official.ed1daf0bf`)
- .NET SDK: `~/workspace/tools/dotnet` (`dotnet --version` → `8.0.428`)
- Export templates: `~/.local/share/godot/export_templates/4.7.2.stable.mono/`
- Install sources (for rebuilds): `~/workspace/tools/downloads/`
  (`Godot_v4.7.2-stable_mono_linux_x86_64.zip`, `Godot_v4.7.2-stable_mono_export_templates.tpz`)

## Install quirks on this VM (worth knowing for reinstalls)

- `dotnet-install.sh` reports failure but the SDK still extracts fine: the tarball
  preserves uid/gid 2001 and `tar` cannot chown in this container
  ("Cannot change ownership to uid 2001, gid 2001: Operation not permitted").
  The files land correctly anyway; `dotnet --version` proves it. For a clean
  reinstall, download the tarball and extract with `tar --no-same-owner`.
- The installer uses `TMPDIR` for its download/extraction — `/tmp` here is a
  512 MB tmpfs and fills up ("No space left on device"). Point `TMPDIR` at a
  folder on the main disk before running it.

## Project gotchas fixed during v1

- **Assembly name = project name, not .csproj name.** Godot loads
  `.godot/mono/temp/bin/Debug/<config/name>.dll`. With `config/name="C9 Reflex"`
  it looked for `C9 Reflex.dll` and failed ("Failed to load project assembly").
  Fix: `config/name="C9Reflex"` in `project.godot`. Found via `strace`.
- **Named colours are `Colors.White`, not `Color.White`** in Godot 4 C#.
- **Variant pattern matching does not work** (`json.Data is Array` fails to
  compile). Use `json.Data.VariantType == Variant.Type.Array` +
  `AsGodotArray()` / `AsGodotDictionary()`.
- `OS.GetCmdlineUserArgs()` returns `string[]` — needs `using System.Linq;`
  for `.Contains()`.
- **`--quit-after N` counts main-loop iterations, not seconds.** Headless runs
  unthrottled (~240 it/s here), so 1200 iterations ≈ 5 s of game time — too
  short for the 3 s countdown + 8 s test round. Use `--quit-after 6000`.
- `export_presets.cfg`: `binary_format/architecture` is a **string**
  (`"x86_64"`), not an int — `0` made the exporter look for `linux_release.0`.

## Verification (all 7 Dec 2026)

- `dotnet build C9Reflex.csproj` → 0 warnings, 0 errors.
- Headless smoke test (editor):
  `godot --headless --path game --quit-after 6000 -- --smoke-test` →
  `SMOKE-TEST RESULT score=350 acc=25 hits=8 shots=32 bestCombo=x1 spawned=12 highscores=1`,
  0 errors. (Accuracy is low by design: the auto-clicker fires every 0.25 s
  even when no target is alive; every spawned target was clicked or expired.)
- High-score file written and verified:
  `~/.local/share/godot/app_userdata/C9Reflex/c9reflex_scores.json`
  → `[{"acc":25,"date":"2026-12-07","score":350}]`.
- Linux export: `--export-release "Linux"` → exit 0.
  `export/linux/c9-reflex.x86_64` (73.6 MB) + `c9-reflex.pck` +
  `data_C9Reflex_linuxbsd_x86_64/` (.NET runtime).
- Exported binary, headless smoke test → exit 0,
  `SMOKE-TEST RESULT score=700 acc=31 hits=10 shots=32 bestCombo=x1 spawned=12 highscores=2`,
  0 errors. Menu-only run (no smoke flag) → exit 0, 0 errors.
- Served locally (`python3 -m http.server`): binary HTTP 200 (73,672,920 bytes),
  pck HTTP 200.

## BLOCKER — Web export is impossible for this project as built

```
ERROR: Cannot export project with preset "Web" due to configuration errors:
Exporting to Web is currently not supported in Godot 4 when using C#/.NET.
Use Godot 3 to target Web with C#/Mono instead.
If this project does not use C#, use a non-C# editor build to export the project.
```

Godot 4 has no C# web export (confirmed in the godot-csharp and godot-export
skills, and by running the export — exit 1, no files produced). The design
doc's "web export so judges play it from a link" cannot be met in C#.

Decision needed (do NOT silently switch stacks):
- **(a) Port the game to GDScript** — same design, web export works, judges get
  a link. Loses the C#/Rider angle (Rider can still be the editor for GDScript,
  and the .idea folder still counts as JetBrains evidence, but the "Godot C# +
  Rider" tech story weakens).
- **(b) Keep C# and ship a desktop build** — the verified Linux binary (plus a
  Windows export) hosted on itch.io as a download. Judges download and run it;
  weaker than a link, but the C#/Rider story stays intact.

## Commands

```bash
export PATH="$HOME/workspace/tools/dotnet:$PATH" DOTNET_ROOT="$HOME/workspace/tools/dotnet"
GODOT=~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64
cd ~/workspace/goals/cloud9-x-jetbrains-mini-game/game

$GODOT --headless --path . --build-solutions --quit   # rebuild C#
$GODOT --headless --path . --quit-after 6000 -- --smoke-test   # headless auto-play test
$GODOT --path .                                        # play in editor (needs display)
$GODOT --headless --path . --export-release "Linux" ../export/linux/c9-reflex.x86_64
$GODOT --headless --path . --export-release "Web" ../export/web/index.html  # FAILS (see blocker)
```

## Still to do (polish, after the web-export decision)

- Second mode ("Flick" single-target reaction time) — only if v1 is done early.
- Sound: SFX are synthesized and wired; verify by ear on a machine with audio
  (headless cannot play audio).
- Visual check: menu/round/results screenshots on a machine with a display
  (headless cannot render).
- `.idea/` folder (Rider evidence for the submission) — add once Rider is
  installed with the JetBrains licence codes.
- Public GitHub repo, demo video, methodology write-up, AI_SHOWCASE.md, Devpost
  submit — later steps, not part of v1.
