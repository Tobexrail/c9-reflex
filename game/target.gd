class_name Target
extends Node2D

## One aim target. All art is drawn in code (vector-style, original) — no external assets.
## Standard: blue ring, 100 pts. Bonus: small fast cyan diamond, 250 pts.
## Decoy: red ring with a white X — hitting it costs 150 pts and breaks the combo.

enum Kind { STANDARD, BONUS, DECOY }

var target_kind: int = Kind.STANDARD
var radius: float = 34.0
var lifetime: float = 1.2
var velocity: Vector2 = Vector2.ZERO
var arena_rect: Rect2 = Rect2(40, 100, 1200, 580)
var is_alive: bool = true

var _age: float = 0.0
var _pulse: float = 0.0


func _process(delta: float) -> void:
	_age += delta
	_pulse += delta * 7.0

	if velocity != Vector2.ZERO:
		position += velocity * delta
		# Bounce inside the arena.
		if position.x < arena_rect.position.x + radius or position.x > arena_rect.end.x - radius:
			velocity = Vector2(-velocity.x, velocity.y)
			position = Vector2(
				clampf(position.x, arena_rect.position.x + radius, arena_rect.end.x - radius),
				position.y
			)
		if position.y < arena_rect.position.y + radius or position.y > arena_rect.end.y - radius:
			velocity = Vector2(velocity.x, -velocity.y)
			position = Vector2(
				position.x,
				clampf(position.y, arena_rect.position.y + radius, arena_rect.end.y - radius)
			)

	if _age >= lifetime:
		is_alive = false
		queue_free()
	queue_redraw()


func hit() -> void:
	if not is_alive:
		return
	is_alive = false
	queue_free()


func _draw() -> void:
	var pulse: float = 1.0 + 0.05 * sin(_pulse)
	var remaining: float = clampf(1.0 - _age / lifetime, 0.0, 1.0)

	match target_kind:
		Kind.STANDARD:
			draw_circle(Vector2.ZERO, radius * 1.5, Color(0.11, 0.56, 1.0, 0.08))
			draw_arc(Vector2.ZERO, radius * pulse, 0.0, TAU, 48, Color(0.21, 0.77, 1.0), 4.0, true)
			draw_circle(Vector2.ZERO, radius * 0.55, Color(0.12, 0.55, 1.0, 0.9))
			draw_circle(Vector2.ZERO, radius * 0.16, Color.WHITE)
		Kind.BONUS:
			draw_circle(Vector2.ZERO, radius * 1.5, Color(0.0, 0.9, 1.0, 0.10))
			draw_arc(Vector2.ZERO, radius * pulse, 0.0, TAU, 48, Color(0.0, 0.9, 1.0), 3.0, true)
			var diamond := PackedVector2Array([
				Vector2(0, -radius * 0.6),
				Vector2(radius * 0.6, 0),
				Vector2(0, radius * 0.6),
				Vector2(-radius * 0.6, 0),
			])
			draw_colored_polygon(diamond, Color(0.0, 0.85, 1.0))
			draw_circle(Vector2.ZERO, radius * 0.14, Color.WHITE)
		Kind.DECOY:
			draw_circle(Vector2.ZERO, radius * 1.4, Color(1.0, 0.23, 0.19, 0.08))
			draw_arc(Vector2.ZERO, radius * pulse, 0.0, TAU, 48, Color(1.0, 0.23, 0.19), 4.0, true)
			draw_circle(Vector2.ZERO, radius * 0.62, Color(0.45, 0.05, 0.05, 0.9))
			var x: float = radius * 0.38
			draw_line(Vector2(-x, -x), Vector2(x, x), Color.WHITE, 5.0, true)
			draw_line(Vector2(-x, x), Vector2(x, -x), Color.WHITE, 5.0, true)

	# Lifetime ring: depletes as the target expires.
	draw_arc(Vector2.ZERO, radius + 9.0, -PI / 2.0, -PI / 2.0 + TAU * remaining,
		48, Color(1, 1, 1, 0.45), 2.0, true)
