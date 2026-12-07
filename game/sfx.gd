class_name Sfx
extends Node

## Synthesized sound effects — every blip is generated in code as a 16-bit PCM
## AudioStreamWAV. No audio files, no licensed audio.

const MIX_RATE := 22050

var _players: Array[AudioStreamPlayer] = []
var _cache: Dictionary = {}
var _next_player: int = 0


func _ready() -> void:
	for i in 8:
		var p := AudioStreamPlayer.new()
		p.volume_db = -8.0
		add_child(p)
		_players.append(p)


func play_hit(bonus: bool = false) -> void:
	play(_tone("hit-bonus", 1320.0, 880.0, 0.09) if bonus else _tone("hit", 880.0, 660.0, 0.08))


func play_combo_up() -> void:
	play(_tone("combo", 660.0, 1320.0, 0.14))


func play_decoy() -> void:
	play(_tone("decoy", 220.0, 110.0, 0.22, 0.4, true))


func play_miss() -> void:
	play(_tone("miss", 300.0, 200.0, 0.05, 0.15))


func play_count() -> void:
	play(_tone("count", 440.0, 440.0, 0.10))


func play_go() -> void:
	play(_tone("go", 880.0, 880.0, 0.22))


func play_end() -> void:
	play(_melody("end", [523.0, 659.0, 784.0], 0.14))


func play(stream: AudioStreamWAV) -> void:
	if stream == null:
		return
	var p: AudioStreamPlayer = null
	for i in _players.size():
		var idx: int = (_next_player + i) % _players.size()
		if not _players[idx].playing:
			p = _players[idx]
			_next_player = (idx + 1) % _players.size()
			break
	if p == null:
		p = _players[_next_player]
		_next_player = (_next_player + 1) % _players.size()
	p.stream = stream
	p.play()


func _tone(key: String, f0: float, f1: float, dur: float, vol: float = 0.4, square: bool = false) -> AudioStreamWAV:
	if _cache.has(key):
		return _cache[key]
	var frames: int = int(MIX_RATE * dur)
	var data := PackedByteArray()
	data.resize(frames * 2)
	var phase := 0.0
	for i in frames:
		var frac: float = float(i) / float(frames)
		var freq: float = lerpf(f0, f1, frac)
		phase += TAU * freq / MIX_RATE
		var env: float = 1.0 - frac
		var s: float = signf(sin(phase)) if square else sin(phase)
		var v: int = int(s * env * vol * 32767.0)
		data.encode_s16(i * 2, v)
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = MIX_RATE
	wav.stereo = false
	wav.data = data
	_cache[key] = wav
	return wav


func _melody(key: String, freqs: Array, note_dur: float, vol: float = 0.4) -> AudioStreamWAV:
	if _cache.has(key):
		return _cache[key]
	var per_note: int = int(MIX_RATE * note_dur)
	var frames: int = per_note * freqs.size()
	var data := PackedByteArray()
	data.resize(frames * 2)
	var phase := 0.0
	for n in freqs.size():
		for i in per_note:
			var frac: float = float(i) / float(per_note)
			phase += TAU * float(freqs[n]) / MIX_RATE
			var env: float = 1.0 - frac * 0.7
			var v: int = int(sin(phase) * env * vol * 32767.0)
			var idx: int = (n * per_note + i) * 2
			data.encode_s16(idx, v)
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = MIX_RATE
	wav.stereo = false
	wav.data = data
	_cache[key] = wav
	return wav
