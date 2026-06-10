extends CqMapPickable
class_name CqMapUnit
## 弹弓式弹射：向后拖拽蓄力，松手抛物线飞出并在底条内落地

@export var unit_label: String = "英雄"
@export var popup_body: String = "点击英雄查看详情。"
@export var slingshot_max_pull: float = 78.0
@export var slingshot_min_launch: float = 14.0
@export var slingshot_power: float = 10.5
@export var slingshot_gravity: float = 520.0
@export var slingshot_wall_bounce: float = 0.42

var _idle_tween: Tween
var _body_size := Vector2.ZERO
var _landed_global := Vector2.INF
var _rest_global := Vector2.ZERO


func _ready() -> void:
	ground_bottom_inset = 6.0
	drag_mode = DragMode.SLINGSHOT
	super._ready()
	add_to_group("cq_unit")
	call_deferred("_start_idle")


func get_drag_body() -> Dictionary:
	if _body_size == Vector2.ZERO:
		_body_size = size
	var color := Color.WHITE
	if _visual is ColorRect:
		color = (_visual as ColorRect).color
	return {"color": color, "size": _body_size}


func get_slingshot_params() -> Dictionary:
	return {
		"max_pull": slingshot_max_pull,
		"min_launch_pull": slingshot_min_launch,
		"launch_power": slingshot_power,
		"gravity": slingshot_gravity,
		"wall_bounce": slingshot_wall_bounce,
	}


func get_drag_anchor_global() -> Vector2:
	return global_position


func get_ground_global_y() -> float:
	var home := get_parent() as Control
	if home == null:
		return global_position.y
	return home.global_position.y + home.size.y - size.y - ground_bottom_inset


func get_flight_bounds_global() -> Rect2:
	var home := get_parent() as Control
	if home == null:
		return get_global_rect()
	return Rect2(home.global_position, home.size)


func clamp_slingshot_pull_global(anchor: Vector2, global_pos: Vector2) -> Vector2:
	var max_pull: float = slingshot_max_pull
	var anchor_c: Vector2 = anchor + size * 0.5
	var pos_c: Vector2 = global_pos + size * 0.5
	var offset: Vector2 = pos_c - anchor_c
	if offset.y < 0.0:
		offset.y = 0.0
	if offset.length() > max_pull:
		offset = offset.normalized() * max_pull
	pos_c = anchor_c + offset
	return pos_c - size * 0.5


func borrow_drag_visual(_overlay: Node) -> CanvasItem:
	_kill_idle_tween()
	_restore_visual()
	set_as_top_level(true)
	z_index = 4096
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	visible = true
	modulate = Color.WHITE
	rotation = 0.0
	if _visual is CanvasItem:
		(_visual as CanvasItem).visible = true
		(_visual as CanvasItem).modulate = Color.WHITE
	return self


func return_drag_visual() -> void:
	var had_land := _landed_global != Vector2.INF
	var target := global_position
	if had_land:
		target = _landed_global
		_landed_global = Vector2.INF
	set_as_top_level(false)
	z_index = 0
	rotation = 0.0
	scale = Vector2.ONE
	mouse_filter = Control.MOUSE_FILTER_STOP
	var home := get_parent() as Control
	if home:
		var local: Vector2 = home.get_global_transform().affine_inverse() * target
		position = _clamp_to_parent(local)
	_sync_base_y()
	_restore_visual()
	if had_land:
		moved.emit(position)
	_start_idle()


func on_global_drag_started() -> void:
	_kill_idle_tween()
	_rest_global = global_position


func on_global_drag_move(global_pos: Vector2) -> void:
	var pull: Vector2 = _rest_global - global_pos
	var t: float = clampf(pull.length() / slingshot_max_pull, 0.0, 1.0)
	scale = Vector2(1.0 + t * 0.1, 1.0 - t * 0.14)


func on_global_drag_cancel() -> void:
	_landed_global = Vector2.INF
	scale = Vector2.ONE
	_start_idle()


func on_global_drag_landed(landed_global: Vector2) -> void:
	_landed_global = landed_global


func prepare_for_popup() -> void:
	CqShell.cancel_for(self)
	_kill_idle_tween()
	scale = Vector2.ONE
	return_drag_visual()
	_snap_to_ground()


func _kill_idle_tween() -> void:
	if _idle_tween:
		_idle_tween.kill()
		_idle_tween = null


func _start_idle() -> void:
	_kill_idle_tween()
	_idle_tween = create_tween().set_loops()
	_idle_tween.tween_property(self, "position:y", _base_y - 3.0, 0.55)\
		.set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)
	_idle_tween.tween_property(self, "position:y", _base_y, 0.55)\
		.set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)


func play_press() -> void:
	return_drag_visual()
	_kill_idle_tween()
	position.y = _base_y
	scale = Vector2.ONE
	var tw := create_tween()
	tw.tween_property(self, "position:y", _base_y - 12.0, 0.07)
	tw.parallel().tween_property(self, "scale", Vector2(1.08, 0.92), 0.07)
	tw.tween_property(self, "position:y", _base_y, 0.14)
	tw.parallel().tween_property(self, "scale", Vector2.ONE, 0.14)
	tw.tween_callback(_start_idle)
