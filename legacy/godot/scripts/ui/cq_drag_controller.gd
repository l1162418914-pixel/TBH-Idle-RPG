extends RefCounted
class_name CqDragController
## 共享拖拽：移动超过阈值才算拖动，否则算点击

const THRESHOLD := 5.0

signal drag_started
signal drag_ended(was_click: bool)

var enabled := true

var _armed := false
var _dragging := false
var _start_mouse := Vector2.ZERO
var _start_pos := Vector2.ZERO


func is_dragging() -> bool:
	return _dragging


func is_armed() -> bool:
	return _armed


func handle_button(event: InputEventMouseButton, node_pos: Vector2) -> bool:
	if not enabled or event.button_index != MOUSE_BUTTON_LEFT:
		return false
	if event.pressed:
		_armed = true
		_dragging = false
		_start_mouse = event.global_position
		_start_pos = node_pos
		return true
	if not _armed:
		return false
	var total_delta: Vector2 = event.global_position - _start_mouse
	var was_click: bool = (not _dragging) or (total_delta.length() < THRESHOLD)
	drag_ended.emit(was_click)
	_reset()
	return true


func handle_motion(event: InputEventMouseMotion, clamp_fn: Callable = Callable()) -> Vector2:
	if not _armed:
		return Vector2.INF
	var delta: Vector2 = event.global_position - _start_mouse
	if not _dragging and delta.length() < THRESHOLD:
		return Vector2.INF
	if not _dragging:
		_dragging = true
		drag_started.emit()
	var new_pos: Vector2 = _start_pos + delta
	if clamp_fn.is_valid():
		new_pos = clamp_fn.call(new_pos)
	return new_pos


func cancel() -> void:
	if _dragging:
		drag_ended.emit(false)
	_reset()


func reset_origin(pos: Vector2) -> void:
	_start_pos = pos


func _reset() -> void:
	_armed = false
	_dragging = false
