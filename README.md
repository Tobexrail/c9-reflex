# C9 Reflex

A 60-second aim trainer mini game for a Cloud9 event booth: walk up, play a round, chase the high score, instant restart. Mouse on desktop, touch on a booth tablet. Playable in the browser — no download.

Built for the **Cloud9 x JetBrains Hackathon 2026, Category 3: Event Mini Game**. Submission deadline 12 January 2027, 20:00 WAT.

## How to play

One round lasts 60 seconds. Targets spawn at random positions on a dark arena. Click or tap them before they expire.

- **Standard target** (blue ring): **100 pts**
- **Bonus target** (small, fast, cyan diamond): **250 pts**
- **Decoy target** (red ring, white X): hitting it costs **150 pts** and breaks your combo — don't shoot it
- **Combo multiplier:** consecutive hits raise ×1 → ×2 → ×3 → ×5; a miss resets it
- **Difficulty ramps** through the round: faster spawns, smaller and faster targets
- **Results screen:** score, accuracy (hits/shots), best combo, hits, and a top-5 local high-score table, with instant "Play again"

## Controls

- Mouse (desktop) or touch (booth tablet).

## Tech

- **Godot 4.7.2 (plain edition), GDScript** — see `game/`
- All art is drawn in code; all sound effects are synthesized in code (`game/sfx.gd`) — no external assets, no Riot content
- The **C# v1** of the game is preserved at `game-csharp/` (Godot 4.7.2 .NET edition + .NET 8 SDK). Godot 4 has no C# web export, so the game was ported to GDScript to ship as a web link — see `game/BUILD_NOTES.md`
- Web export verified 7 December 2026: export succeeds and the build was play-tested in a real browser (menu → PLAY → live round, zero errors)

## JetBrains tool

The GDScript project is built in **JetBrains IntelliJ IDEA with the Godot plugin** (GDScript syntax, run configs, debugging; Junie AI is available in IntelliJ IDEA too). The `.idea/` folder will be committed here as the required evidence of JetBrains tool use once the IDE is set up with the licence codes (expected ~14 December 2026). Rider is .NET-focused and is the right tool for the preserved C# project, not this one.

## Run locally

Install Godot 4.7.2 (plain edition), then open `game/project.godot` in the editor and press Play — or from the command line:

```bash
godot --path game
```

Headless smoke test (auto-plays a short round and quits; look for `SMOKE-TEST RESULT score=...` and no `SCRIPT ERROR` lines):

```bash
godot --headless --path game --quit-after 6000 -- --smoke-test
```

## Export the web build

Install the Godot 4.7.2 export templates, then from inside `game/`:

```bash
mkdir -p ../export/web
godot --headless --export-release "Web" ../export/web/index.html
```

Serve `export/web/` over plain HTTP (single-threaded build, no special headers needed) and open `index.html` in a browser:

```bash
cd ../export/web && python3 -m http.server 8123
```

## Repo layout

- `game/` — the GDScript project (the playable game)
- `game-csharp/` — the preserved C# v1
- `GAME_DESIGN.md` — the game design document
- `game/BUILD_NOTES.md` — toolchain, port notes, and verification log

## Licence

MIT — see `LICENSE`.
