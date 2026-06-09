extends CqMapPickable
class_name CqMapUnit

@export var unit_label: String = "英雄"
@export var popup_body: String = "点击英雄查看详情。"

var _idle_tween: Tween


func _ready() -> void:
	super._ready()
	add_to_group("cq_unit")
	call_deferred("_start_idle")


func _start_idle() -> void:
	if _idle_tween:
		_idle_tween.kill()
	_idle_tween = create_tween().set_loops()
	_idle_tween.tween_property(self, "position:y", _base_y - 3.0, 0.55)\
		.set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)
	_idle_tween.tween_property(self, "position:y", _base_y, 0.55)\
		.set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)


func play_press() -> void:
	if _idle_tween:
		_idle_tween.kill()
	position.y = _base_y
	var tw := create_tween()
	tw.tween_property(self, "position:y", _base_y - 12.0, 0.07)
	tw.parallel().tween_property(self, "scale", Vector2(1.08, 0.92), 0.07)
	tw.tween_property(self, "position:y", _base_y, 0.14)
	tw.parallel().tween_property(self, "scale", Vector2.ONE, 0.14)
	tw.tween_callback(_start_idle)
