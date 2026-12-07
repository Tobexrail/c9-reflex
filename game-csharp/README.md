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

- Godot 4.7.2 (.NET edition), C#
- All art drawn in code; all sound effects synthesized in code (Sfx.cs) — no external assets
- Built for JetBrains Rider (open `C9Reflex.csproj` or the project folder in Rider)
- High scores are stored locally in `user://c9reflex_scores.json` (top 5)

## Toolchain (portable, lives under ~/workspace/tools)

- Godot: `~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64`
- .NET 8 SDK: `~/workspace/tools/dotnet` (add to PATH before building)

## Run

```bash
export PATH="$HOME/workspace/tools/dotnet:$PATH"
~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64 --path game
```

## Headless smoke test (auto-plays a short round and quits)

```bash
export PATH="$HOME/workspace/tools/dotnet:$PATH"
~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64 --headless --path game --quit-after 1200 -- --smoke-test
```

Look for `SMOKE-TEST RESULT score=...` in the output and no `SCRIPT ERROR` lines.

## Export

Export templates live in `~/.local/share/godot/export_templates/4.7.2.stable.mono/`
(install from `Godot_v4.7.2-stable_mono_export_templates.tpz`).

```bash
export PATH="$HOME/workspace/tools/dotnet:$PATH"
cd game
~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64 --headless --export-release "Web" ../export/web/index.html
~/workspace/tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64 --headless --export-release "Linux" ../export/linux/c9-reflex.x86_64
```

Note: C# projects cannot export to Web in Godot 4 — see BUILD_NOTES.md if the Web
export fails. The Linux build is the verified fallback.
