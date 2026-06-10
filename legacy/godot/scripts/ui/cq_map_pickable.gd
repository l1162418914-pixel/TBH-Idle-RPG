extends Control
class_name CqMapPickable

signal picked
signal moved(new_position: Vector2)

enum DragMode { LOCAL, GLOBAL_SESSION, SLINGSHOT }

@export var draggable: bool = true
@export var drag_mode: DragMode = DragMode.LOCAL
@export var ground_bottom_inset: float = 2.0
@export var hit_pad: float = 4.0

var _visual: CanvasItem
var _base_y: float
var _hovered := false
var _outline_mat: ShaderMaterial
var _drag := CqDragController.new()


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_STOP
	add_to_group("cq_pickable")
	_visual = _find_visual()
	_setup_outline_shader()
	_drag.drag_started.connect(_on_drag_started)
	_drag.drag_ended.connect(_on_drag_ended)
	gui_input.connect(_on_gui_input)
	call_deferred("_pin_to_position_mode")


func _find_visual() -> CanvasItem:
	var node := get_node_or_null("Visual") as CanvasItem
	if node:
		return node
	if get_child_count() > 0:
		return get_child(0) as CanvasItem
	return self


func _setup_outline_shader() -> void:
	if _visual == null:
		return
	var shader := load("res://shaders/cq_outline.gdshader") as Shader
	if shader == null:
		return
	_outline_mat = ShaderMaterial.new()
	_outline_mat.shader = shader
	_outline_mat.set_shader_parameter("hovered", false)
	if _visual is CanvasItem:
		_visual.material = _outline_mat


func get_hit_rect_global() -> Rect2:
	return get_global_rect().grow(hit_pad)


func get_hover_priority() -> int:
	return z_index * 100000 + int(global_position.y)


func set_hovered(on: bool) -> void:
	if _hovered == on:
		return
	_hovered = on
	if _outline_mat:
		_outline_mat.set_shader_parameter("hovered", on)


func is_map_dragging() -> bool:
	if drag_mode == DragMode.GLOBAL_SESSION or drag_mode == DragMode.SLINGSHOT:
		return CqShell.is_global_drag_active()
	return _drag.is_dragging()


func get_popup_anchor_global() -> Vector2:
	return Vector2(global_position.x + size.x * 0.5, global_position.y)


func prepare_for_popup() -> void:
	set_hovered(false)


func notify_drag_session_click() -> void:
	_restore_visual()
	play_press()
	picked.emit()


func _restore_visual() -> void:
	if _visual:
		_visual.visible = true
		_visual.modulate = Color.WHITE


func _pin_to_position_mode() -> void:
	if size == Vector2.ZERO:
		var rect: Rect2 = get_rect()
		set_anchors_preset(Control.PRESET_TOP_LEFT)
		position = rect.position
		size = rect.size
	_snap_to_ground()


func _ground_y() -> float:
	var parent_ctrl := get_parent() as Control
	if parent_ctrl:
		return parent_ctrl.size.y - size.y - ground_bottom_inset
	return _base_y


func _snap_to_ground() -> void:
	position.y = _ground_y()
	_sync_base_y()


func _clamp_to_parent(pos: Vector2) -> Vector2:
	var parent_ctrl := get_parent() as Control
	if parent_ctrl == null:
		return pos
	var max_x: float = parent_ctrl.size.x - size.x
	return Vector2(
		clampf(pos.x, 0.0, maxf(max_x, 0.0)),
		clampf(pos.y, 0.0, maxf(parent_ctrl.size.y - size.y, 0.0))
	)


func _clamp_drag_position(pos: Vector2) -> Vector2:
	return _clamp_to_parent(pos)


func _on_gui_input(event: InputEvent) -> void:
	if not draggable:
		return
	if drag_mode == DragMode.GLOBAL_SESSION or drag_mode == DragMode.SLINGSHOT:
		_handle_global_session_input(event)
		return
	_drag.enabled = true
	if event is InputEventMouseButton:
		var btn := event as InputEventMouseButton
		if _drag.handle_button(btn, position):
			accept_event()
	elif event is InputEventMouseMotion:
		var new_pos: Vector2 = _drag.handle_motion(
			event as InputEventMouseMotion,
			Callable(self, "_clamp_drag_position")
		)
		if new_pos != Vector2.INF:
			position = new_pos
			_sync_base_y()
			moved.emit(position)
			accept_event()


func _handle_global_session_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		var btn := event as InputEventMouseButton
		if btn.pressed:
			if CqShell.is_global_drag_active():
				return
			CqShell.begin_pickable_drag(self, btn.global_position)
			accept_event()
		elif CqShell.is_tracking_pickable(self):
			CqShell.finish_press(not CqShell.is_dragging_pick())
			accept_event()


func _on_drag_started() -> void:
	add_to_group("cq_drag_active")


func _on_drag_ended(was_click: bool) -> void:
	remove_from_group("cq_drag_active")
	if was_click:
		play_press()
		picked.emit()


func _sync_base_y() -> void:
	_base_y = position.y


func play_press() -> void:
	var tw := create_tween()
	tw.tween_property(self, "scale", Vector2(0.9, 0.9), 0.05)
	tw.tween_property(self, "scale", Vector2.ONE, 0.1)
