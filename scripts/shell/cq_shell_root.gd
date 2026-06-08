extends Control
class_name CqShellRoot
## v2 主壳：单窗 1280×720 · StageBand 贴底 · WorldReelPlane

const STAGE_BAND_MIN_HEIGHT := 300

var _world_reel: WorldReelPlane = null
var _stage_band: Control = null
var _upper_hint: Label = null


func _ready() -> void:
	_build_layout()
	GameManager.state_changed.connect(_on_state_changed)
	call_deferred("_on_state_changed", GameManager.state)


func _build_layout() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	var root := VBoxContainer.new()
	root.set_anchors_preset(Control.PRESET_FULL_RECT)
	root.offset_left = 0
	root.offset_top = 0
	root.offset_right = 0
	root.offset_bottom = 0
	root.add_theme_constant_override("separation", 0)
	add_child(root)

	_upper_hint = Label.new()
	_upper_hint.text = "TBH v2 · 上区占位（HudDock / 面板后续接 SHELL-2）"
	_upper_hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_upper_hint.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_upper_hint.modulate = Color(0.55, 0.6, 0.7)
	root.add_child(_upper_hint)

	_stage_band = Control.new()
	_stage_band.name = "StageBand"
	_stage_band.custom_minimum_size = Vector2(0, STAGE_BAND_MIN_HEIGHT)
	_stage_band.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_stage_band.size_flags_vertical = Control.SIZE_SHRINK_END
	_stage_band.clip_contents = true
	root.add_child(_stage_band)

	_world_reel = WorldReelPlane.new()
	_world_reel.name = "WorldReelPlane"
	_world_reel.set_anchors_preset(Control.PRESET_FULL_RECT)
	_world_reel.offset_left = 0
	_world_reel.offset_top = 0
	_world_reel.offset_right = 0
	_world_reel.offset_bottom = 0
	_stage_band.add_child(_world_reel)


func _on_state_changed(state: int) -> void:
	if _world_reel:
		_world_reel.apply_game_state(state)
	var map_id := ""
	if GameManager.has_method("get_selected_map_id"):
		map_id = str(GameManager.get_selected_map_id())
	elif GameManager.get("selected_map_id") != null:
		map_id = str(GameManager.selected_map_id)
	if _world_reel and map_id != "":
		_world_reel.set_selected_map(map_id)
