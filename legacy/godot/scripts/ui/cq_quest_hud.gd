extends Control
class_name CqQuestHud
## 右上角任务条（CQ 式全局 HUD）

const PANEL_W := 220.0
const PANEL_H := 52.0

var _label: Label


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_STOP
	add_to_group("shell_interactive")
	custom_minimum_size = Vector2(PANEL_W, PANEL_H)
	_build_ui()


func _build_ui() -> void:
	var panel := PanelContainer.new()
	panel.name = "Panel"
	panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(panel)
	var margin := MarginContainer.new()
	margin.add_theme_constant_override("margin_left", 10)
	margin.add_theme_constant_override("margin_top", 6)
	margin.add_theme_constant_override("margin_right", 10)
	margin.add_theme_constant_override("margin_bottom", 6)
	panel.add_child(margin)
	_label = Label.new()
	_label.text = "击败怪物 (0/500)"
	_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	margin.add_child(_label)


func set_quest_text(text: String) -> void:
	if _label:
		_label.text = text
