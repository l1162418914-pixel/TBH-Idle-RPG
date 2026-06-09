extends Control

@export var content_width: int = 3200

@onready var _content: Control = $Content

const WHEEL_STEP := 96.0

var _dragging := false
var _scroll_x := 0.0


func _ready() -> void:
	clip_contents = true
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	set_process_input(true)
	if _content:
		_content.custom_minimum_size = Vector2(content_width, 0)
	call_deferred("_init_scroll")


func _notification(what: int) -> void:
	if what == NOTIFICATION_RESIZED:
		_scroll_x = _clamp_scroll(_scroll_x)
		_apply_scroll()
		if _content:
			_content.size.y = size.y


func _init_scroll() -> void:
	if _content:
		_content.size.y = size.y
	_scroll_x = _clamp_scroll(float(size.x) - float(content_width))
	_apply_scroll()


func _input(event: InputEvent) -> void:
	if _is_popup_open():
		return
	if not _is_in_scroll_zone():
		return
	if event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			_scroll_by_wheel(1.0, event.factor)
			return
		if event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			_scroll_by_wheel(-1.0, event.factor)
			return
	if _is_over_hud() or _is_over_pickable():
		if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
			_dragging = false
		return
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		_dragging = event.pressed
	elif event is InputEventMouseMotion and _dragging:
		_scroll_x = _clamp_scroll(_scroll_x + event.relative.x)
		_apply_scroll()


func _scroll_by_wheel(direction: float, factor: float = 1.0) -> void:
	var step: float = WHEEL_STEP * maxf(factor, 1.0) * direction
	_scroll_x = _clamp_scroll(_scroll_x + step)
	_apply_scroll()


func _is_popup_open() -> bool:
	var n: Node = self
	while n:
		if n.has_method("_is_popup_active"):
			return n.call("_is_popup_active")
		n = n.get_parent()
	return false


func _is_in_scroll_zone() -> bool:
	var pos := get_global_mouse_position()
	if _is_over_hud():
		return false
	if get_global_rect().has_point(pos):
		return true
	var pass_zone := get_node_or_null("../../PassZone") as Control
	return pass_zone != null and pass_zone.visible and pass_zone.get_global_rect().has_point(pos)


func _is_over_hud() -> bool:
	var hud := get_node_or_null("../../HudDock") as Control
	return hud != null and hud.visible and hud.get_global_rect().has_point(get_global_mouse_position())


func _is_over_pickable() -> bool:
	var pos := get_global_mouse_position()
	for node in get_tree().get_nodes_in_group("cq_pickable"):
		var ctrl := node as Control
		if ctrl and ctrl.visible and ctrl.get_global_rect().has_point(pos):
			return true
	return false


func _clamp_scroll(x: float) -> float:
	var min_x: float = mini(0.0, float(size.x) - float(content_width))
	return clampf(x, min_x, 0.0)


func _apply_scroll() -> void:
	if _content:
		_content.position.x = _scroll_x
