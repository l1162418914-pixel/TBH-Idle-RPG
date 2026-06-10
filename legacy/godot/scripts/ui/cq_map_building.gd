extends CqMapPickable
class_name CqMapBuilding

@export var popup_title: String = "建筑"
@export var popup_body: String = ""
@export var popup_style: int = 0


func _ready() -> void:
	ground_bottom_inset = 2.0
	super._ready()
	add_to_group("cq_building")


func _clamp_drag_position(pos: Vector2) -> Vector2:
	var clamped: Vector2 = _clamp_to_parent(pos)
	return Vector2(clamped.x, _ground_y())


func _on_drag_ended(was_click: bool) -> void:
	remove_from_group("cq_drag_active")
	if was_click:
		play_press()
		picked.emit()
	else:
		_snap_to_ground()
