class_name Main
extends Node2D

## C9 Reflex — 60-second aim trainer.
## Menu → countdown → round → results → instant replay.
## Mouse and touch. High scores saved locally (user://c9reflex_scores.json).
## Run with "-- --smoke-test" for a headless auto-played round (see _ready).

enum GameState { MENU, COUNTDOWN, PLAYING, RESULTS }

# Cloud9 blue on dark. All art is drawn in code; nothing is copied from any game.
const BG_COLOR := Color(0.027, 0.043, 0.086)
const GRID_COLOR := Color(0.10, 0.20, 0.35, 0.35)
const NEON_BLUE := Color(0.21, 0.77, 1.0)
const TEXT_SOFT := Color(0.72, 0.83, 0.94)
const GOLD := Color(1.0, 0.83, 0.30)
const DANGER := Color(1.0, 0.23, 0.19)
const FOOTNOTE := Color(0.35, 0.48, 0.62)

const ROUND_DURATION := 60.0
const TEST_DURATION := 8.0
const MAX_TARGETS := 6
const TOP_SCORES := 5
const SCORES_PATH := "user://c9reflex_scores.json"

const ARENA := Rect2(40, 100, 1200, 580)

var _state: int = GameState.MENU
var _arena_node: Node2D
var _sfx: Sfx
var _ui: CanvasLayer

var _hud: Control
var _score_label: Label
var _timer_label: Label
var _combo_label: Label
var _countdown_label: Label
var _menu: Control
var _best_label: Label
var _results: Control
var _results_score: Label
var _results_new_best: Label
var _results_stats: Label
var _results_table: Label

var _round_time_left: float = 0.0
var _round_duration: float = ROUND_DURATION
var _spawn_timer: float = 0.0
var _countdown_t: float = 0.0
var _countdown_step: int = -1
var _go_timer: float = 0.0
var _score: int = 0
var _hits: int = 0
var _shots: int = 0
var _streak: int = 0
var _multiplier: int = 1
var _best_streak: int = 0
var _best_multiplier: int = 1
var _spawned: int = 0

var _targets: Array[Target] = []
var _rng := RandomNumberGenerator.new()
var _high_scores: Array[Dictionary] = []

var _smoke_test: bool = false
var _auto_click_timer: float = 0.0


func _ready() -> void:
	_rng.randomize()
	_arena_node = $Arena
	_sfx = $Sfx
	_ui = $UI
	get_viewport().size_changed.connect(queue_redraw)

	_build_ui()
	_load_scores()
	_show_menu()

	var args: PackedStringArray = OS.get_cmdline_user_args()
	_smoke_test = args.has("--smoke-test")
	if _smoke_test:
		print("SMOKE TEST MODE — auto-playing a short round")
		call_deferred("start_round")


func _draw() -> void:
	var size: Vector2 = get_viewport_rect().size
	draw_rect(Rect2(Vector2.ZERO, size), BG_COLOR)
	var x := 0.0
	while x <= size.x:
		draw_line(Vector2(x, 0), Vector2(x, size.y), GRID_COLOR, 1.0)
		x += 64.0
	var y := 0.0
	while y <= size.y:
		draw_line(Vector2(0, y), Vector2(size.x, y), GRID_COLOR, 1.0)
		y += 64.0
	draw_rect(ARENA, Color(0.21, 0.77, 1.0, 0.25), false, 2.0)


func _process(delta: float) -> void:
	match _state:
		GameState.COUNTDOWN:
			_countdown_t -= delta
			var step: int = ceili(_countdown_t)
			if step != _countdown_step and step > 0:
				_countdown_step = step
				_countdown_label.text = str(step)
				_sfx.play_count()
			if _countdown_t <= 0.0:
				_state = GameState.PLAYING
				_round_time_left = _round_duration
				_countdown_label.text = "GO!"
				_sfx.play_go()
				_go_timer = 0.6
				_spawn_timer = 0.2
				_update_hud()

		GameState.PLAYING:
			if _go_timer > 0.0:
				_go_timer -= delta
				if _go_timer <= 0.0:
					_countdown_label.text = ""

			_round_time_left -= delta
			_timer_label.text = "%.1f" % maxf(0.0, _round_time_left)
			if _round_time_left <= 10.0:
				_timer_label.add_theme_color_override("font_color", DANGER)

			_spawn_timer -= delta
			if _spawn_timer <= 0.0:
				var progress: float = 1.0 - _round_time_left / _round_duration
				_spawn_timer = lerpf(0.9, 0.45, progress)
				_prune_targets()
				if _targets.size() < MAX_TARGETS:
					_spawn_target()
			_prune_targets()

			if _smoke_test:
				_auto_click(delta)

			if _round_time_left <= 0.0:
				_end_round()


func _unhandled_input(event: InputEvent) -> void:
	if _state != GameState.PLAYING:
		return

	if event is InputEventMouseButton:
		var mb := event as InputEventMouseButton
		if mb.pressed and mb.button_index == MOUSE_BUTTON_LEFT:
			_handle_shot(get_global_mouse_position())
	elif event is InputEventScreenTouch:
		var st := event as InputEventScreenTouch
		if st.pressed:
			var p: Vector2 = get_canvas_transform().affine_inverse() * st.position
			_handle_shot(p)


func _show_menu() -> void:
	_state = GameState.MENU
	_results.visible = false
	_hud.visible = false
	_countdown_label.text = ""
	_best_label.text = "BEST " + _fmt_n0(int(_high_scores[0]["score"])) if _high_scores.size() > 0 else "BEST —"
	_menu.visible = true


func start_round() -> void:
	for t in _targets:
		if is_instance_valid(t):
			t.queue_free()
	_targets.clear()

	_score = 0
	_hits = 0
	_shots = 0
	_streak = 0
	_multiplier = 1
	_best_streak = 0
	_best_multiplier = 1
	_spawned = 0
	_round_duration = TEST_DURATION if _smoke_test else ROUND_DURATION

	_menu.visible = false
	_results.visible = false
	_hud.visible = true
	_timer_label.text = "%.1f" % _round_duration
	_timer_label.add_theme_color_override("font_color", Color.WHITE)
	_countdown_label.text = "3"
	_countdown_step = 3
	_countdown_t = 3.0
	_state = GameState.COUNTDOWN
	_sfx.play_count()
	_update_hud()


func _end_round() -> void:
	_state = GameState.RESULTS

	for t in _targets:
		if is_instance_valid(t):
			t.queue_free()
	_targets.clear()

	var acc: int = int(round(_hits * 100.0 / _shots)) if _shots > 0 else 0
	var is_best := false
	if _score > 0:
		is_best = _add_score(_score, acc)

	_results_score.text = _fmt_n0(_score)
	_results_new_best.visible = is_best
	_results_stats.text = "Accuracy %d%%  ·  Hits %d  ·  Shots %d  ·  Best combo ×%d (%d in a row)" % [acc, _hits, _shots, _best_multiplier, _best_streak]
	_results_table.text = _build_table_text()
	_hud.visible = false
	_countdown_label.text = ""
	_results.visible = true
	_sfx.play_end()

	print("ROUND END score=%d acc=%d hits=%d shots=%d bestCombo=x%d spawned=%d" % [_score, acc, _hits, _shots, _best_multiplier, _spawned])
	if _smoke_test:
		print("SMOKE-TEST RESULT score=%d acc=%d hits=%d shots=%d bestCombo=x%d spawned=%d highscores=%d" % [_score, acc, _hits, _shots, _best_multiplier, _spawned, _high_scores.size()])
		get_tree().quit()


func _spawn_target() -> void:
	var progress: float = 1.0 - _round_time_left / _round_duration
	var roll: float = _rng.randf()
	var kind: int = Target.Kind.STANDARD if roll < 0.70 else (Target.Kind.BONUS if roll < 0.85 else Target.Kind.DECOY)

	var target := Target.new()
	target.target_kind = kind
	target.arena_rect = ARENA

	if kind == Target.Kind.BONUS:
		target.radius = lerpf(20.0, 16.0, progress)
		target.lifetime = 0.9
		var angle: float = _rng.randf() * TAU
		var speed: float = lerpf(130.0, 230.0, progress)
		target.velocity = Vector2(cos(angle), sin(angle)) * speed
	else:
		target.radius = lerpf(34.0, 28.0, progress) if kind == Target.Kind.DECOY else lerpf(34.0, 26.0, progress)
		target.lifetime = lerpf(1.25, 0.85, progress)
		target.velocity = Vector2.ZERO

	# Find a spot that does not overlap other live targets (up to 6 tries).
	var pos := Vector2.ZERO
	for i in 6:
		pos = Vector2(
			_rng.randf_range(ARENA.position.x + target.radius, ARENA.end.x - target.radius),
			_rng.randf_range(ARENA.position.y + target.radius, ARENA.end.y - target.radius)
		)
		var ok := true
		for t in _targets:
			if is_instance_valid(t) and t.is_alive and t.position.distance_to(pos) < 100.0:
				ok = false
				break
		if ok:
			break

	target.position = pos
	_arena_node.add_child(target)
	_targets.append(target)
	_spawned += 1


func _handle_shot(pos: Vector2) -> void:
	if _state != GameState.PLAYING:
		return

	_shots += 1
	var hit: Target = null
	for t in _targets:
		if is_instance_valid(t) and t.is_alive and t.position.distance_to(pos) <= t.radius:
			hit = t
			break

	if hit == null:
		# Miss: the combo breaks.
		_streak = 0
		_multiplier = 1
		_sfx.play_miss()
		_update_hud()
		return

	if hit.target_kind == Target.Kind.DECOY:
		_score = maxi(0, _score - 150)
		_streak = 0
		_multiplier = 1
		_sfx.play_decoy()
		_spawn_float_text(hit.position, "-150", DANGER)
		hit.hit()
		_update_hud()
		return

	var base_pts: int = 250 if hit.target_kind == Target.Kind.BONUS else 100
	_hits += 1
	_streak += 1
	_best_streak = maxi(_best_streak, _streak)

	var new_mult: int = _multiplier_for_streak(_streak)
	if new_mult > _multiplier:
		_multiplier = new_mult
		_best_multiplier = maxi(_best_multiplier, new_mult)
		_sfx.play_combo_up()
		_flash_combo()
	else:
		_sfx.play_hit(hit.target_kind == Target.Kind.BONUS)

	var pts: int = base_pts * _multiplier
	_score += pts
	_spawn_float_text(hit.position, "+" + str(pts), GOLD if hit.target_kind == Target.Kind.BONUS else NEON_BLUE)
	hit.hit()
	_update_hud()


func _multiplier_for_streak(streak: int) -> int:
	if streak >= 10:
		return 5
	if streak >= 6:
		return 3
	if streak >= 3:
		return 2
	return 1


func _prune_targets() -> void:
	var alive: Array[Target] = []
	for t in _targets:
		if is_instance_valid(t) and t.is_alive:
			alive.append(t)
	_targets = alive


func _update_hud() -> void:
	_score_label.text = "SCORE " + _fmt_n0(_score)
	_combo_label.text = "COMBO ×" + str(_multiplier)


func _flash_combo() -> void:
	_combo_label.modulate = GOLD
	var tw := create_tween()
	tw.tween_property(_combo_label, "modulate", Color.WHITE, 0.5)


func _spawn_float_text(pos: Vector2, text: String, color: Color) -> void:
	var label := Label.new()
	label.text = text
	label.add_theme_font_size_override("font_size", 28)
	label.add_theme_color_override("font_color", color)
	label.add_theme_color_override("font_outline_color", Color(0, 0, 0, 0.8))
	label.add_theme_constant_override("outline_size", 6)
	label.position = pos + Vector2(-24, -16)
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_hud.add_child(label)

	var tw := label.create_tween()
	tw.tween_property(label, "position:y", label.position.y - 48.0, 0.7)
	tw.parallel().tween_property(label, "modulate:a", 0.0, 0.7)
	tw.tween_callback(label.queue_free)


func _auto_click(delta: float) -> void:
	# Headless smoke test: play the round by clicking live targets.
	_auto_click_timer -= delta
	if _auto_click_timer > 0.0:
		return
	_auto_click_timer = 0.25
	_prune_targets()
	if _targets.size() > 0:
		var t: Target = _targets[_rng.randi_range(0, _targets.size() - 1)]
		_handle_shot(t.position)
	else:
		_handle_shot(Vector2(_rng.randf_range(60, 1220), _rng.randf_range(120, 660)))


# ---- High scores (local top 5) ----

func _add_score(score: int, acc: int) -> bool:
	_high_scores.append({"score": score, "acc": acc, "date": Time.get_date_string_from_system()})
	_high_scores.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return int(a["score"]) > int(b["score"]))
	var is_best: bool = _high_scores.size() > 0 and int(_high_scores[0]["score"]) == score and score > 0
	if _high_scores.size() > TOP_SCORES:
		_high_scores.resize(TOP_SCORES)
	_save_scores()
	return is_best


func _build_table_text() -> String:
	if _high_scores.size() == 0:
		return "No scores yet — be the first!"

	var lines: Array[String] = ["TOP SCORES"]
	for i in _high_scores.size():
		var e: Dictionary = _high_scores[i]
		lines.append("%d.  %s  —  %d%%  —  %s" % [i + 1, _fmt_n0(int(e["score"])), int(e["acc"]), str(e["date"])])
	return "\n".join(lines)


func _load_scores() -> void:
	_high_scores = []
	if not FileAccess.file_exists(SCORES_PATH):
		return

	var f := FileAccess.open(SCORES_PATH, FileAccess.READ)
	if f == null:
		return

	var parsed: Variant = JSON.parse_string(f.get_as_text())
	if typeof(parsed) != TYPE_ARRAY:
		return

	var arr: Array = parsed
	for item in arr:
		if typeof(item) == TYPE_DICTIONARY:
			var d: Dictionary = item
			var score: int = int(d.get("score", 0))
			var acc: int = int(d.get("acc", 0))
			var date: String = str(d.get("date", ""))
			_high_scores.append({"score": score, "acc": acc, "date": date})


func _save_scores() -> void:
	var arr: Array = []
	for e in _high_scores:
		arr.append({"score": e["score"], "acc": e["acc"], "date": e["date"]})

	var f := FileAccess.open(SCORES_PATH, FileAccess.WRITE)
	if f == null:
		return
	f.store_string(JSON.stringify(arr))


# ---- Helpers ----

func _fmt_n0(n: int) -> String:
	# Thousands-separated integer, like C# "N0" (1,250).
	var s: String = str(absi(n))
	var out := ""
	while s.length() > 3:
		out = "," + s.right(3) + out
		s = s.left(s.length() - 3)
	out = s + out
	return ("-" if n < 0 else "") + out


# ---- UI (built in code so the scene file stays trivial) ----

func _make_label(text: String, font_size: int, color: Color) -> Label:
	var l := Label.new()
	l.text = text
	l.add_theme_font_size_override("font_size", font_size)
	l.add_theme_color_override("font_color", color)
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return l


func _make_button(text: String, font_size: int) -> Button:
	var b := Button.new()
	b.text = text
	b.add_theme_font_size_override("font_size", font_size)
	b.custom_minimum_size = Vector2(280, 72)

	var normal := StyleBoxFlat.new()
	normal.bg_color = Color(0.05, 0.35, 0.75)
	normal.set_corner_radius_all(12)
	normal.content_margin_left = 24
	normal.content_margin_right = 24
	normal.content_margin_top = 12
	normal.content_margin_bottom = 12

	var hover := normal.duplicate() as StyleBoxFlat
	hover.bg_color = Color(0.08, 0.45, 0.95)
	var pressed := normal.duplicate() as StyleBoxFlat
	pressed.bg_color = Color(0.03, 0.25, 0.55)

	b.add_theme_stylebox_override("normal", normal)
	b.add_theme_stylebox_override("hover", hover)
	b.add_theme_stylebox_override("pressed", pressed)
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	b.add_theme_color_override("font_color", Color.WHITE)
	b.add_theme_color_override("font_hover_color", Color.WHITE)
	b.add_theme_color_override("font_pressed_color", Color.WHITE)
	return b


func _build_ui() -> void:
	# HUD (full-rect, click-through)
	_hud = Control.new()
	_hud.set_anchors_preset(Control.PRESET_FULL_RECT)
	_hud.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_ui.add_child(_hud)

	_score_label = _make_label("SCORE 0", 32, Color.WHITE)
	_score_label.position = Vector2(24, 14)
	_hud.add_child(_score_label)

	_timer_label = _make_label("60.0", 44, Color.WHITE)
	_timer_label.anchor_left = 0.5
	_timer_label.anchor_right = 0.5
	_timer_label.offset_left = -120
	_timer_label.offset_right = 120
	_timer_label.offset_top = 6
	_timer_label.offset_bottom = 62
	_timer_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_hud.add_child(_timer_label)

	_combo_label = _make_label("COMBO ×1", 32, NEON_BLUE)
	_combo_label.anchor_left = 1.0
	_combo_label.anchor_right = 1.0
	_combo_label.offset_left = -280
	_combo_label.offset_right = -24
	_combo_label.offset_top = 14
	_combo_label.offset_bottom = 56
	_combo_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_hud.add_child(_combo_label)

	_countdown_label = _make_label("", 120, NEON_BLUE)
	_countdown_label.set_anchors_preset(Control.PRESET_FULL_RECT)
	_countdown_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_countdown_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_hud.add_child(_countdown_label)

	# Menu
	_menu = Control.new()
	_menu.set_anchors_preset(Control.PRESET_FULL_RECT)
	_menu.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_ui.add_child(_menu)

	var menu_center := CenterContainer.new()
	menu_center.set_anchors_preset(Control.PRESET_FULL_RECT)
	menu_center.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_menu.add_child(menu_center)

	var menu_box := VBoxContainer.new()
	menu_box.alignment = BoxContainer.ALIGNMENT_CENTER
	menu_box.add_theme_constant_override("separation", 18)
	menu_center.add_child(menu_box)

	var title := _make_label("C9 REFLEX", 96, NEON_BLUE)
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	menu_box.add_child(title)

	var sub := _make_label("Cloud9 booth aim trainer", 28, TEXT_SOFT)
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	menu_box.add_child(sub)

	_best_label = _make_label("BEST —", 24, GOLD)
	_best_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	menu_box.add_child(_best_label)

	var play := _make_button("PLAY", 36)
	play.pressed.connect(start_round)
	var play_center := CenterContainer.new()
	play_center.mouse_filter = Control.MOUSE_FILTER_IGNORE
	play_center.add_child(play)
	menu_box.add_child(play_center)

	var howto := _make_label("Click the blue targets — don't touch the red X.\nChain hits to raise your combo. 60 seconds.", 20, TEXT_SOFT)
	howto.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	menu_box.add_child(howto)

	var foot := _make_label("Godot + GDScript  ·  Cloud9 x JetBrains Hackathon 2026", 14, FOOTNOTE)
	foot.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	menu_box.add_child(foot)

	# Results
	_results = Control.new()
	_results.set_anchors_preset(Control.PRESET_FULL_RECT)
	_results.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_results.visible = false
	_ui.add_child(_results)

	var res_center := CenterContainer.new()
	res_center.set_anchors_preset(Control.PRESET_FULL_RECT)
	res_center.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_results.add_child(res_center)

	var res_box := VBoxContainer.new()
	res_box.alignment = BoxContainer.ALIGNMENT_CENTER
	res_box.add_theme_constant_override("separation", 14)
	res_center.add_child(res_box)

	var time_up := _make_label("TIME!", 72, NEON_BLUE)
	time_up.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	res_box.add_child(time_up)

	_results_score = _make_label("0", 64, Color.WHITE)
	_results_score.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	res_box.add_child(_results_score)

	_results_new_best = _make_label("NEW BEST!", 28, GOLD)
	_results_new_best.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	res_box.add_child(_results_new_best)

	_results_stats = _make_label("", 22, TEXT_SOFT)
	_results_stats.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	res_box.add_child(_results_stats)

	_results_table = _make_label("", 20, TEXT_SOFT)
	_results_table.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	res_box.add_child(_results_table)

	var btn_row := HBoxContainer.new()
	btn_row.alignment = BoxContainer.ALIGNMENT_CENTER
	btn_row.add_theme_constant_override("separation", 16)
	res_box.add_child(btn_row)

	var again := _make_button("PLAY AGAIN", 28)
	again.pressed.connect(start_round)
	btn_row.add_child(again)

	var menu_btn := _make_button("MENU", 28)
	menu_btn.pressed.connect(_show_menu)
	btn_row.add_child(menu_btn)

	_hud.visible = false
