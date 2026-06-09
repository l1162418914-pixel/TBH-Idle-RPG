extends CqMapPickable
class_name CqMapBuilding

@export var popup_title: String = "建筑"
@export var popup_body: String = ""
@export var popup_style: int = 0


func _ready() -> void:
	super._ready()
	add_to_group("cq_building")
