extends Node
## 壳层中枢：底条几何、弹弓蓄力/弹射物理、拖动时单位挂 Overlay 显示

const STRIP_RATIO := 0.16
const DRAG_THRESHOLD := 5.0
const OVERLAY_LAYER := 50

var strip_top := 0.0
var strip_height := 0.0
var strip_horizon := 0.0
var _layout_vp := Vector2.ZERO

var _overlay: CanvasLayer
var _drag_item: CanvasItem
var _drag_item_is_visual := false
var _popup: Control
var _slingshot_band: Line2D

var _owner: Node
var _armed := false
var _dragging := false
var _press_mouse := Vector2.ZERO
var _grab_offset := Vector2.ZERO
var _body_size := Vector2.ZERO
var _slingshot_anchor := Vector2.ZERO

var _flying := false
var _fly_vx := 0.0
var _fly_vy := 0.0
var _fall_ground_y := 0.0
var _land_bounce_left := 1


func _ready() -> void:
	_overlay = CanvasLayer.new()
	_overlay.name = "CqOverlay"
	_overlay.layer = OVERLAY_LAYER
	_overlay.follow_viewport_enabled = true
	get_tree().root.add_child(_overlay)
	set_physics_process(false)
	set_process(true)


func get_overlay() -> CanvasLayer:
	return _overlay


func register_popup(popup: Control) -> void:
	_popup = popup


func set_strip_layout(top: float, height: float, horizon: float = -1.0, vp_size: Vector2 = Vector2.ZERO) -> void:
	strip_top = top
	strip_height = height
	strip_horizon = horizon if horizon >= 0.0 else top
	if vp_size.y > 0.0:
		_layout_vp = vp_size
	refresh_hit_regions()


func screen_strip_height() -> float:
	var win := get_window()
	if win == null:
		return get_viewport().get_visible_rect().size.y * STRIP_RATIO
	return float(DisplayServer.screen_get_usable_rect(win.current_screen).size.y) * STRIP_RATIO


func refresh_hit_regions() -> void:
	var capture_all := _armed or _dragging or _flying
	_set_stage_clipping(not capture_all)
	var tree := get_tree()
	if tree == null:
		return
	var probe: Node = tree.root.get_node_or_null("PickableProbe")
	if probe:
		probe.call("refresh")


func collect_hit_rects() -> Array:
	var out: Array = []
	if not is_global_drag_active():
		return out
	if _drag_item is Control:
		out.append((_drag_item as Control).get_global_rect())
	elif _drag_item != null:
		out.append(Rect2(_drag_item.global_position, _body_size))
	return out


func begin_pickable_drag(pickable: Node, press_global: Vector2) -> void:
	_cancel_session()
	_owner = pickable
	_armed = true
	refresh_hit_regions()
	_dragging = false
	_press_mouse = press_global
	if _owner.has_method("get_drag_body"):
		var body: Dictionary = _owner.call("get_drag_body")
		_body_size = body.get("size", Vector2(24, 32))
	else:
		_body_size = Vector2(24, 32)
	if _owner.has_method("get_drag_anchor_global"):
		_slingshot_anchor = _owner.call("get_drag_anchor_global")
		_grab_offset = _slingshot_anchor - press_global
	elif _owner is Control:
		_slingshot_anchor = (_owner as Control).global_position
		_grab_offset = _slingshot_anchor - press_global
	else:
		_slingshot_anchor = Vector2.ZERO
		_grab_offset = Vector2.ZERO


func is_global_drag_active() -> bool:
	return _armed or _dragging or _flying


func is_tracking_pickable(node: Node) -> bool:
	return _owner == node and (_armed or _dragging or _flying)


func is_dragging_pick() -> bool:
	return _dragging


func finish_press(was_click: bool) -> void:
	if _armed:
		_end_session(was_click)


func _process(_delta: float) -> void:
	if _armed and not Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
		_end_session(not _dragging)


func cancel_for(node: Node) -> void:
	if _owner != node:
		return
	if _flying and _drag_item:
		_land(_drag_item_global_position())
		return
	_cancel_session()


func _input(event: InputEvent) -> void:
	if _owner == null:
		return
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		var btn := event as InputEventMouseButton
		if not btn.pressed and _armed:
			_end_session(not _dragging)
			get_viewport().set_input_as_handled()
	elif event is InputEventMouseMotion and _armed:
		var motion := event as InputEventMouseMotion
		var delta: Vector2 = motion.global_position - _press_mouse
		if not _dragging:
			if delta.length() < DRAG_THRESHOLD:
				return
			_dragging = true
			refresh_hit_regions()
			if not _attach_drag_item():
				_dragging = false
				_armed = false
				_owner = null
				return
			if _owner.has_method("on_global_drag_started"):
				_owner.call("on_global_drag_started")
				if _owner.has_method("get_drag_anchor_global"):
					_slingshot_anchor = _owner.call("get_drag_anchor_global")
		var pos: Vector2 = motion.global_position + _grab_offset
		_move_drag_item(pos)
		if _owner.has_method("on_global_drag_move"):
			_owner.call("on_global_drag_move", pos)
		if _is_slingshot():
			_update_slingshot_band(pos)
		refresh_hit_regions()
		get_viewport().set_input_as_handled()


func _physics_process(delta: float) -> void:
	if not _flying or _drag_item == null:
		set_physics_process(false)
		return
	var params: Dictionary = _owner.call("get_slingshot_params") if _is_slingshot() else {}
	var gravity: float = float(params.get("gravity", 520.0))
	var bounce: float = float(params.get("wall_bounce", 0.42))
	_fly_vy += gravity * delta
	var pos: Vector2 = _drag_item_global_position()
	pos.x += _fly_vx * delta
	pos.y += _fly_vy * delta
	pos = _bounce_flight_x(pos, bounce)
	_set_drag_item_global_position(pos)
	_set_flight_rotation()
	refresh_hit_regions()
	if pos.y >= _fall_ground_y and _fly_vy >= 0.0:
		if _land_bounce_left > 0 and absf(_fly_vy) > 120.0:
			_land_bounce_left -= 1
			pos.y = _fall_ground_y
			_fly_vy = -absf(_fly_vy) * 0.38
			_fly_vx *= 0.72
			_set_drag_item_global_position(pos)
			_set_flight_rotation()
			return
		_land(pos)


func _attach_drag_item() -> bool:
	_release_drag_item()
	if _owner and _owner.has_method("borrow_drag_visual"):
		_drag_item = _owner.call("borrow_drag_visual", _overlay) as CanvasItem
		if _drag_item:
			_drag_item_is_visual = true
			refresh_hit_regions()
			return true
	if _owner == null or not _owner.has_method("get_drag_body"):
		return false
	var body: Dictionary = _owner.call("get_drag_body")
	var fallback := ColorRect.new()
	fallback.name = "UnitSprite"
	fallback.color = body.get("color", Color.WHITE)
	fallback.size = body.get("size", _body_size)
	fallback.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_overlay.add_child(fallback)
	_drag_item = fallback
	_drag_item_is_visual = false
	if _owner is Control:
		fallback.global_position = (_owner as Control).global_position
	refresh_hit_regions()
	return true


func _drag_item_global_position() -> Vector2:
	if _drag_item is Control:
		return (_drag_item as Control).global_position
	return _drag_item.global_position


func _set_drag_item_global_position(global_pos: Vector2) -> void:
	if _drag_item is Control:
		(_drag_item as Control).global_position = global_pos
	else:
		_drag_item.global_position = global_pos


func _move_drag_item(global_pos: Vector2) -> void:
	if _is_slingshot() and _owner.has_method("clamp_slingshot_pull_global"):
		global_pos = _owner.call("clamp_slingshot_pull_global", _slingshot_anchor, global_pos)
	elif _owner and _owner.has_method("clamp_global_drag_position"):
		global_pos = _owner.call("clamp_global_drag_position", global_pos)
	_set_drag_item_global_position(global_pos)


func _bounce_flight_x(pos: Vector2, bounce: float) -> Vector2:
	if _owner == null or not _owner.has_method("get_flight_bounds_global"):
		return pos
	var bounds: Rect2 = _owner.call("get_flight_bounds_global")
	var min_x: float = bounds.position.x
	var max_x: float = bounds.position.x + bounds.size.x - _body_size.x
	if pos.x < min_x:
		pos.x = min_x
		_fly_vx = absf(_fly_vx) * bounce
	elif pos.x > max_x:
		pos.x = max_x
		_fly_vx = -absf(_fly_vx) * bounce
	return pos


func _set_flight_rotation() -> void:
	if _drag_item is Control:
		var ctrl := _drag_item as Control
		ctrl.rotation = atan2(_fly_vy, _fly_vx)


func _is_slingshot() -> bool:
	return _owner != null and _owner.has_method("get_slingshot_params")


func _ensure_slingshot_band() -> void:
	if _slingshot_band != null:
		return
	_slingshot_band = Line2D.new()
	_slingshot_band.name = "SlingshotBand"
	_slingshot_band.width = 4.0
	_slingshot_band.default_color = Color(0.42, 0.28, 0.14, 0.9)
	_slingshot_band.antialiased = true
	_overlay.add_child(_slingshot_band)


func _update_slingshot_band(unit_pos: Vector2) -> void:
	_ensure_slingshot_band()
	var anchor_c: Vector2 = _slingshot_anchor + _body_size * 0.5
	var unit_c: Vector2 = unit_pos + _body_size * 0.5
	_slingshot_band.visible = true
	_slingshot_band.points = PackedVector2Array([anchor_c, unit_c])


func _hide_slingshot_band() -> void:
	if _slingshot_band:
		_slingshot_band.visible = false


func _set_stage_clipping(clipped: bool) -> void:
	var scene := get_tree().current_scene
	if scene == null:
		return
	for rel in ["Shell/StageBand", "Shell/StageBand/MapLayer"]:
		var node := scene.get_node_or_null(rel) as Control
		if node:
			node.clip_contents = clipped


func _release_drag_item() -> void:
	if _drag_item == null:
		return
	if _drag_item_is_visual and _owner and _owner.has_method("return_drag_visual"):
		_owner.call("return_drag_visual")
	elif is_instance_valid(_drag_item):
		_drag_item.queue_free()
	_drag_item = null
	_drag_item_is_visual = false


func _end_session(was_click: bool) -> void:
	if not _armed:
		return
	var launch := false
	if _is_slingshot() and _dragging and _drag_item:
		var params: Dictionary = _owner.call("get_slingshot_params")
		var min_pull: float = float(params.get("min_launch_pull", 14.0))
		var pos: Vector2 = _drag_item_global_position()
		var pull: Vector2 = (_slingshot_anchor + _body_size * 0.5) - (pos + _body_size * 0.5)
		if pull.length() >= min_pull:
			launch = true
			was_click = false
		else:
			was_click = true
	_armed = false
	_dragging = false
	_hide_slingshot_band()
	if was_click:
		_release_drag_item()
		if _owner and _owner.has_method("on_global_drag_cancel"):
			_owner.call("on_global_drag_cancel")
		if _owner and _owner.has_method("notify_drag_session_click"):
			_owner.call("notify_drag_session_click")
		_restore_owner_picking()
		_owner = null
	elif launch:
		_begin_launch()
	else:
		_begin_fall_legacy()
	refresh_hit_regions()


func _begin_launch() -> void:
	if _drag_item == null or _owner == null:
		_restore_owner_visual()
		_owner = null
		return
	var params: Dictionary = _owner.call("get_slingshot_params")
	var power: float = float(params.get("launch_power", 10.5))
	var pos: Vector2 = _drag_item_global_position()
	var pull: Vector2 = (_slingshot_anchor + _body_size * 0.5) - (pos + _body_size * 0.5)
	_fly_vx = pull.x * power
	_fly_vy = pull.y * power
	_fall_ground_y = _owner.call("get_ground_global_y")
	_land_bounce_left = 1
	_flying = true
	set_physics_process(true)


func _begin_fall_legacy() -> void:
	if _drag_item == null or _owner == null:
		_restore_owner_visual()
		_owner = null
		return
	if not _owner.has_method("get_throw_params"):
		_land(_drag_item_global_position())
		return
	var params: Dictionary = _owner.call("get_throw_params")
	_fall_ground_y = _owner.call("get_ground_global_y")
	var scale: float = float(params.get("velocity_scale", 0.88))
	var vy_min: float = float(params.get("vy_min", -240.0))
	var vy_max: float = float(params.get("vy_max", 60.0))
	_fly_vx = 0.0
	_fly_vy = clampf(0.0, vy_min, vy_max)
	var pos: Vector2 = _drag_item_global_position()
	if absf(pos.y - _fall_ground_y) < 0.5:
		_land(pos)
		return
	_flying = true
	set_physics_process(true)


func _land(pos: Vector2) -> void:
	var pickable := _owner
	var final_pos := Vector2(pos.x, _fall_ground_y)
	_flying = false
	set_physics_process(false)
	_fly_vx = 0.0
	_fly_vy = 0.0
	if pickable and pickable.has_method("on_global_drag_landed"):
		pickable.call("on_global_drag_landed", final_pos)
	_release_drag_item()
	_restore_owner_picking()
	_owner = null
	refresh_hit_regions()


func _restore_owner_visual() -> void:
	if _owner and _owner.has_method("on_global_drag_cancel"):
		_owner.call("on_global_drag_cancel")


func _cancel_session() -> void:
	if _flying:
		_flying = false
		set_physics_process(false)
	_hide_slingshot_band()
	_release_drag_item()
	_restore_owner_visual()
	_restore_owner_picking()
	_armed = false
	_dragging = false
	_owner = null


func _restore_owner_picking() -> void:
	if _owner is Control:
		(_owner as Control).mouse_filter = Control.MOUSE_FILTER_STOP
