extends Control
## CQ 底条壳：窗口恒为 0.40 屏高贴底（不随弹窗 resize，避免闪屏）
## 城镇条恒在窗底 0.16 屏高；上方透明区平时鼠标穿透

const STRIP_RATIO := 0.16
const WINDOW_RATIO := 0.40
const SKY_RATIO := 0.10
const HUD_W := 248
const HUD_H := 108
const LAYOUT_POSITION := 0

const POPUP_SCENE := preload("res://scenes/ui/cq_popup.tscn")

var _popup: CqPopup
var _popup_source: Node
var _pending_popup: Dictionary
var _interactives_wired := false
var _popup_open := false
var _pick_guard: Dictionary = {}
var _shell_ready := false
var _layout_frame := -1
var _passthrough_queued := false


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_setup_transparent_window()
	_setup_popup()
	_wire_interactives()
	_apply_cq_window()
	await get_tree().process_frame
	_layout_shell()


func _is_popup_active() -> bool:
	return _popup_open and _popup != null and _popup.is_open()


func _viewport_ready() -> bool:
	return _viewport_size().y > 16.0


func _viewport_size() -> Vector2:
	return get_viewport().get_visible_rect().size


func _setup_transparent_window() -> void:
	var win := get_window()
	if win == null:
		return
	var vp := get_viewport()
	if vp:
		vp.transparent_bg = true
	win.transparent = true
	win.borderless = true
	win.unresizable = true
	if "mouse_passthrough" in win:
		win.set("mouse_passthrough", false)


func _screen_strip_height() -> float:
	var win := get_window()
	if win == null:
		return 224.0
	var usable := DisplayServer.screen_get_usable_rect(win.current_screen)
	return float(usable.size.y) * STRIP_RATIO


func _apply_cq_window() -> void:
	var win := get_window()
	if win == null:
		return
	var usable := DisplayServer.screen_get_usable_rect(win.current_screen)
	var w: int = usable.size.x
	var h: int = int(usable.size.y * WINDOW_RATIO)
	win.size = Vector2i(w, h)
	win.position = Vector2i(
		usable.position.x,
		usable.position.y + usable.size.y - h
	)


func _layout_shell() -> void:
	if not _viewport_ready():
		return
	var frame: int = Engine.get_process_frames()
	if _layout_frame == frame:
		return
	_layout_frame = frame
	var sky: Control = get_node_or_null("Shell/Sky") as Control
	var stage: Control = get_node_or_null("Shell/StageBand") as Control
	var pass_zone: Control = get_node_or_null("Shell/PassZone") as Control
	var hud: Control = get_node_or_null("Shell/HudDock") as Control
	var map_layer: Control = get_node_or_null("Shell/StageBand/MapLayer") as Control
	var shell: Control = get_node_or_null("Shell") as Control
	if stage == null or shell == null:
		return
	var vp: Vector2 = _viewport_size()
	var win_w: float = vp.x
	var win_h: float = vp.y
	var strip_h: float = _screen_strip_height()
	var strip_top: float = win_h - strip_h
	var sky_h: float = strip_h * SKY_RATIO
	var stage_h: float = strip_h - sky_h
	var horizon: float = strip_top + sky_h
	_pin_rect(shell, 0.0, 0.0, win_w, win_h)
	if pass_zone:
		pass_zone.visible = strip_top > 1.0
		if pass_zone.visible:
			pass_zone.mouse_filter = Control.MOUSE_FILTER_IGNORE
			_pin_rect(pass_zone, 0.0, 0.0, win_w, strip_top)
	if sky:
		sky.visible = true
		sky.modulate = Color.WHITE
		_pin_rect(sky, 0.0, strip_top, win_w, sky_h)
	_pin_rect(stage, 0.0, horizon, win_w, stage_h)
	stage.visible = true
	stage.mouse_filter = Control.MOUSE_FILTER_PASS
	if hud:
		var hud_y: float = strip_top + strip_h - float(HUD_H)
		_pin_rect(hud, win_w - float(HUD_W) - 8.0, hud_y, float(HUD_W), float(HUD_H))
		hud.visible = true
	if map_layer:
		_pin_rect(map_layer, 0.0, 0.0, win_w, stage_h)
		var content: Control = map_layer.get_node_or_null("Content") as Control
		if content:
			content.layout_mode = LAYOUT_POSITION
			content.position = Vector2.ZERO
			content.size = Vector2(content.custom_minimum_size.x, stage_h)
	shell.visible = true
	_queue_mouse_passthrough()
	_shell_ready = true


func _pin_rect(ctrl: Control, x: float, y: float, w: float, h: float) -> void:
	ctrl.layout_mode = LAYOUT_POSITION
	ctrl.set_anchors_preset(Control.PRESET_TOP_LEFT)
	ctrl.position = Vector2(x, y)
	ctrl.size = Vector2(maxi(w, 1.0), maxi(h, 1.0))


func _open_popup_ui() -> void:
	_popup_open = true
	if not _pending_popup.is_empty() and _popup_source != null:
		_flush_pending_popup()
	else:
		_queue_mouse_passthrough()


func _close_popup_ui() -> void:
	var popup_visible: bool = _popup != null and _popup.is_open()
	if not _popup_open and not popup_visible:
		return
	_popup_open = false
	_pending_popup.clear()
	_popup_source = null
	if popup_visible and _popup != null:
		_popup.hide_silent()
	_queue_mouse_passthrough()


func _setup_popup() -> void:
	var layer := get_node_or_null("PopupLayer") as Control
	if layer == null:
		layer = Control.new()
		layer.name = "PopupLayer"
		layer.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		layer.mouse_filter = Control.MOUSE_FILTER_IGNORE
		add_child(layer)
	for child in layer.get_children():
		if child.name != "CqPopup":
			child.queue_free()
	_popup = layer.get_node_or_null("CqPopup") as CqPopup
	if _popup == null:
		_popup = POPUP_SCENE.instantiate() as CqPopup
		_popup.name = "CqPopup"
		layer.add_child(_popup)
	if not _popup.closed.is_connected(_on_popup_closed):
		_popup.closed.connect(_on_popup_closed)


func _wire_interactives() -> void:
	if _interactives_wired:
		return
	_interactives_wired = true
	for node in get_tree().get_nodes_in_group("cq_building"):
		if node.get_meta("wired", false):
			continue
		node.picked.connect(_on_building_picked.bind(node))
		node.set_meta("wired", true)
	for node in get_tree().get_nodes_in_group("cq_unit"):
		if node.get_meta("wired", false):
			continue
		node.picked.connect(_on_unit_picked.bind(node))
		node.set_meta("wired", true)
	for node in get_tree().get_nodes_in_group("cq_menu"):
		if node.get_meta("wired", false):
			continue
		node.picked.connect(_on_menu_picked.bind(node))
		node.set_meta("wired", true)


func _on_building_picked(node: Node) -> void:
	_toggle_popup(node, node.popup_title, node.popup_body, node.popup_style)


func _on_unit_picked(node: Node) -> void:
	_toggle_popup(node, node.unit_label, node.popup_body, 1)


func _on_menu_picked(node: Node) -> void:
	_toggle_popup(node, node.popup_title, node.popup_body, node.popup_style)


func _toggle_popup(source: Node, title: String, body: String, style: int) -> void:
	var frame: int = Engine.get_process_frames()
	var sid: int = source.get_instance_id()
	if _pick_guard.get(sid, -1) == frame:
		return
	_pick_guard[sid] = frame
	if _popup_source == source and _is_popup_active():
		_close_popup()
		return
	if _popup_source == source and not _pending_popup.is_empty():
		_cancel_popup_open()
		return
	_popup_source = source
	_request_popup(title, body, style)


func _cancel_popup_open() -> void:
	_pending_popup.clear()
	_close_popup()


func _request_popup(title: String, body: String, style: int) -> void:
	_pending_popup = {
		"title": title,
		"body": body,
		"style": style,
	}
	if _is_popup_active():
		_flush_pending_popup()
	else:
		_open_popup_ui()


func _flush_pending_popup() -> void:
	if _pending_popup.is_empty() or _popup_source == null or _popup == null:
		return
	var style: int = int(_pending_popup.get("style", 0))
	_popup.open_popup(
		str(_pending_popup.get("title", "")),
		str(_pending_popup.get("body", "")),
		style as CqPopup.Style
	)
	_pending_popup.clear()
	_popup_open = true
	_queue_mouse_passthrough()


func _close_popup() -> void:
	if _is_popup_active():
		_popup.close_popup()
	else:
		_close_popup_ui()


func _queue_mouse_passthrough() -> void:
	if _passthrough_queued:
		return
	_passthrough_queued = true
	call_deferred("_apply_mouse_passthrough")


func _apply_mouse_passthrough() -> void:
	_passthrough_queued = false
	if not _shell_ready:
		return
	var win := get_window()
	if win == null:
		return
	var wid: int = win.get_window_id()
	if wid <= 0:
		return
	if _is_popup_active():
		DisplayServer.window_set_mouse_passthrough(PackedVector2Array(), wid)
		return
	var w: float = float(win.size.x)
	var pass_h: float = float(win.size.y) - _screen_strip_height()
	if pass_h <= 1.0:
		DisplayServer.window_set_mouse_passthrough(PackedVector2Array(), wid)
		return
	var poly := PackedVector2Array([
		Vector2(0, 0),
		Vector2(w, 0),
		Vector2(w, pass_h),
		Vector2(0, pass_h),
	])
	DisplayServer.window_set_mouse_passthrough(poly, wid)


func _on_popup_closed() -> void:
	_close_popup_ui()


func open_popup(title: String, body: String, style: int = 0) -> void:
	_request_popup(title, body, style)
