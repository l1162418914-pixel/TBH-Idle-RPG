extends CqMapPickable
class_name CqMenuBtn

@export var popup_title: String = "菜单"
@export var popup_body: String = ""
@export var popup_style: int = 1


func _ready() -> void:
	draggable = false
	super._ready()
	add_to_group("cq_menu")
