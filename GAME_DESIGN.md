# C9 Reflex — Cloud9 booth aim trainer (game design v1)

Working title: **C9 Reflex**. Category 3 (Event Mini Game), Cloud9 x JetBrains Hackathon 2026.
Deadline: 12 Jan 2027, 20:00 WAT. Picked by Tobex 7 Dec 2026.

## The game
A 60-second aim trainer built for a Cloud9 event booth: walk up, play a round, chase the high score, instant restart. Mouse on desktop, touch on a booth tablet. Web export so judges play it from a link — no download.

## Core loop
1. Menu: title, best score, "Play" (one click, no setup), how-to in one line.
2. Round (60s): targets spawn at random positions on a dark arena.
   - Standard target: 100 pts.
   - Small fast bonus target: 250 pts.
   - Decoy target (marked clearly, e.g. red X): hitting it costs 150 pts and breaks the combo.
   - Combo multiplier: consecutive hits without a miss raise x1 → x2 → x3 → x5; a miss resets it.
   - Difficulty ramps: spawn interval shortens and targets shrink/move faster as the round goes on.
3. Results screen: score, accuracy (hits/shots), best combo, hits, top-5 local high-score table, "Play again" (instant).

## Modes (v1 scope)
- One core mode: Gridshot-style (multiple targets, 60s). A second mode (single-target reaction-time "Flick") only if v1 is done early — do not let it delay the core.

## Look and sound
- Cloud9 blue on dark, neon targets, clean vector-style shapes drawn in Godot — all original art, no Riot content, no external assets.
- Simple synthesized SFX in Godot (hit blip, combo-up, countdown, round end). No licensed audio needed.

## Tech
- Godot 4.7.2 (plain edition), GDScript, built in JetBrains IntelliJ IDEA with the Godot plugin (commit the .idea folder as the required evidence of JetBrains tool use). The C# v1 is preserved at `game-csharp/` — Godot 4 has no C# web export, so the game was ported to GDScript to ship as a web link (Tobex picked the link route, 7 Dec 2026). Port verified 7 Dec: Web export exit 0, real-browser play test passed (menu → PLAY → live round, zero errors).
- Web export (HTML5) as the judge-playable demo link; itch.io as backup host.
- Public GitHub repo (tobexrail) with licence + setup instructions.
- Demo video under 3 min on public YouTube, showing menu → round → results end-to-end.
- Methodology write-up + AI_SHOWCASE.md (JetBrains AI / Junie use during the build) for the $1,000 AI Workflow Story bonus.

## Judging fit
- Tech Implementation: Godot GDScript + IntelliJ IDEA (Godot plugin) + web export.
- Design: complete loop (menu → play → results → replay), booth-ready.
- Potential Impact: gives a Cloud9 booth a playable attraction and fans a real aim warm-up.
- Quality of Idea: the combo/decoy twist on the classic aim trainer.
- Presentation: video shows the full loop working.

## Timeline (loose)
- v1 playable (core loop + results + web export): DONE 7 Dec 2026 — GDScript port verified in a real browser.
- Polish + sound + second mode if time: late Dec.
- Repo public, demo video, methodology write-up, submit: early Jan, well before 12 Jan 20:00 WAT.
- CODEGEIST runs to 22 Dec in parallel (autonomous); Tobex's steps there are the 13 Dec demo video + 22 Dec submit.
