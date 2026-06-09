extends Control
class_name CqMapPickable

signal picked

var _visual: CanvasItem
var _base_y: float
var _hover_mod := Color(1.12, 1.12, 1.12, 1.0)


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_STOP
	add_to_group("cq_pickable")
	_visual = _find_visual()
	_base_y = position.y
	mouse_entered.connect(_on_hover.bind(true))
	mouse_exited.connect(_on_hover.bind(false))
	gui_input.connect(_on_gui_input)


func _find_visual() -> CanvasItem:
	var node := get_node_or_null("Visual") as CanvasItem
	if node:
		return node
	if get_child_count() > 0:
		return get_child(0) as CanvasItem
	return self


func _on_hover(on: bool) -> void:
	if _visual:
		_visual.modulate = _hover_mod if on else Color.WHITE


func _on_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		accept_event()
		play_press()
		picked.emit()


func play_press() -> void:
	var tw := create_tween()
	tw.tween_property(self, "scale", Vector2(0.9, 0.9), 0.05)
	tw.tween_property(self, "scale", Vector2.ONE, 0.1)
