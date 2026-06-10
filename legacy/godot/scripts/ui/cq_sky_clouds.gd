extends Control
## 底条顶部天空：渐变底 + 缓慢漂移的云

const CLOUD_COUNT := 6

var _clouds: Control
var _bg: ColorRect
var _last_size := Vector2.ZERO


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	clip_contents = true
	_build_bg()
	_build_clouds()
	resized.connect(_on_resized)


func _on_resized() -> void:
	if _bg:
		_bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	if _clouds:
		_clouds.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	if size.distance_squared_to(_last_size) > 4.0:
		_last_size = size
		call_deferred("_spawn_clouds")


func _build_bg() -> void:
	_bg = ColorRect.new()
	_bg.name = "Bg"
	_bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_bg.color = Color(0.0, 0.0, 0.0, 0.0)
	add_child(_bg)
	_bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)


func _build_clouds() -> void:
	_clouds = Control.new()
	_clouds.name = "Clouds"
	_clouds.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_clouds)
	_clouds.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	call_deferred("_spawn_clouds")


func _spawn_clouds() -> void:
	if _clouds == null:
		return
	for child in _clouds.get_children():
		child.queue_free()
	var w: float = maxf(size.x, 320.0)
	var h: float = maxf(size.y, 12.0)
	var rng := RandomNumberGenerator.new()
	rng.randomize()
	for i in CLOUD_COUNT:
		var puff := _make_cloud_puff(rng, w, h)
		_clouds.add_child(puff)
		_animate_cloud(puff, w, rng)


func _make_cloud_puff(rng: RandomNumberGenerator, band_w: float, band_h: float) -> Control:
	var root := Control.new()
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var scale: float = rng.randf_range(0.7, 1.35)
	var base_w: float = rng.randf_range(36.0, 72.0) * scale
	var base_h: float = rng.randf_range(8.0, 16.0) * scale
	root.position = Vector2(
		rng.randf_range(-base_w * 0.3, band_w - base_w * 0.5),
		rng.randf_range(band_h * 0.08, maxf(band_h * 0.55, 2.0))
	)
	var alpha: float = rng.randf_range(0.82, 1.0)
	var col := Color(1.0, 1.0, 1.0, alpha)
	var parts: Array = [
		Vector2(base_w * 0.28, base_h * 0.75),
		Vector2(base_w * 0.42, base_h),
		Vector2(base_w * 0.36, base_h * 0.82),
		Vector2(base_w * 0.22, base_h * 0.65),
	]
	var xs: Array = [0.0, base_w * 0.18, base_w * 0.42, base_w * 0.62]
	for j in parts.size():
		var blob := ColorRect.new()
		blob.color = col
		blob.mouse_filter = Control.MOUSE_FILTER_IGNORE
		blob.size = parts[j]
		blob.position = Vector2(xs[j], base_h - parts[j].y)
		root.add_child(blob)
	return root


func _animate_cloud(puff: Control, band_w: float, rng: RandomNumberGenerator) -> void:
	var drift: float = rng.randf_range(8.0, 22.0)
	var duration: float = rng.randf_range(28.0, 52.0)
	var start_x: float = puff.position.x
	var end_x: float = start_x + drift
	if end_x > band_w + 40.0:
		end_x = start_x - drift
	var tw := create_tween().set_loops()
	tw.tween_property(puff, "position:x", end_x, duration)\
		.set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)
	tw.tween_property(puff, "position:x", start_x, duration)\
		.set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)
