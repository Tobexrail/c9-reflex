# C9 Reflex — Cloud9 x JetBrains Hackathon 2026, Category 3 (Event Mini Game)

A 60-second aim trainer built for a Cloud9 event booth: walk up, play a round,
chase the high score, instant restart. Mouse on desktop, touch on a booth tablet.

## Rules

- Standard target (blue ring): **100 pts**
- Bonus target (small, fast, cyan diamond): **250 pts**
- Decoy target (red ring, white X): hitting it costs **150 pts** and breaks the combo
- Combo multiplier: consecutive hits raise ×1 → ×2 → ×3 → ×5; a miss resets it
- Difficulty ramps through the round: faster spawns, smaller and faster targets

## Tech

- Godot 4.7.2 (plain edition), GDScript
- All art drawn in code; all sound effects synthesized in code (sfx.gd) — no external assets
- Built for JetBrains IntelliJ IDEA with the Godot plugin (see BUILD_NOTES.md) —
  open the project folder in the IDE
- High scores are stored locally in `user://c9reflex_scores.json` (top 5)

## Toolchain (portable, lives under ~/workspace/tools)

- Godot: `~/workspace/tools/godot/Godot_v4.7.2-stable_linux.x86_64`
- The C# v1 of this game is preserved at `../game-csharp/` (Godot 4.7.2 .NET
  edition + .NET 8 SDK, same folder layout). Godot 4 has no C# web export, so
  the game was ported to GDScript to ship as a web link — see BUILD_NOTES.md.

## Run

```bash
~/workspace/tools/godot/Godot_v4.7.2-stable_linux.x86_64 --path game
```

## Headless smoke test (auto-plays a short round and quits)

```bash
~/workspace/tools/godot/Godot_v4.7.2-stable_linux.x86_64 --headless --path game --quit-after 6000 -- --smoke-test
```

Look for `SMOKE-TEST RESULT score=...` in the output and no `SCRIPT ERROR` lines.

## Export (Web)

Export templates live in `~/.local/share/godot/export_templates/4.7.2.stable/`
(install from `Godot_v4.7.2-stable_export_templates.tpz`).

```bash
cd game
~/workspace/tools/godot/Godot_v4.7.2-stable_linux.x86_64 --headless --export-release "Web" ../export/web/index.html
```

Then serve `../export/web/` over HTTP (single-threaded build, no special
headers needed) and open `index.html` in a browser.
