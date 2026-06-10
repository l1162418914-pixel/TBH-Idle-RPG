extends Control
## CQ 壳：全屏透明 usable 区域 + 底条贴底 + 右上角任务条 + 矩形穿透

const STRIP_RATIO := 0.16
const SKY_RATIO := 0.10
const STRIP_MIN_HEIGHT := 160.0
const HUD_W := 248
const HUD_H := 108
const QUEST_HUD_W := 220.0
const QUEST_HUD_H := 52.0
const QUEST_HUD_MARGIN := 12.0
const POPUP_SCENE := preload("res://scenes/ui/cq_popup.tscn")

var _popup: CqPopup
var _popup_source: Node
var _pending_popup: Dictionary
var _interactives_wired := false
var _popup_open := false
var _pick_guard: Dictionary = {}
var _shell_ready := false
var _layout_frame := -1
var _shell_layout: Dictionary = {}


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var win := get_window()
	if win:
		win.visible = false
	_setup_popup()
	_ensure_quest_hud()
	_wire_interactives()
	_apply_shell_window()
	_apply_window_transparency()
	if win and not win.size_changed.is_connected(_on_window_size_changed):
		win.size_changed.connect(_on_window_size_changed)
	await get_tree().process_frame
	_layout_shell()
	if win:
		win.visible = true
	await get_tree().process_frame
	CqShell.refresh_hit_regions()
	var pt: Dictionary = WinPassthrough.diag_status()
	var layout: Dictionary = get_shell_layout()
	print("========== CQ 全屏透明壳 ==========")
	print("  窗口: ", _viewport_size(), " (usable 全屏)")
	print("  底条: ", layout.get("strip_h", 0), "px  顶线 y=", layout.get("stage_top_y", 0))
	print("  Win32: ", pt.get("dll", false), "  已挂: ", pt.get("native_attached", false))
	print("==================================")


func get_shell_layout() -> Dictionary:
	return _shell_layout


func _is_popup_active() -> bool:
	return _popup_open and _popup != null and _popup.is_open()


func _viewport_ready() -> bool:
	return _viewport_size().y > 16.0


func _viewport_size() -> Vector2:
	return get_viewport().get_visible_rect().size


func _apply_window_transparency() -> void:
	var win := get_window()
	if win == null:
		return
	var vp := get_viewport()
	if vp:
		vp.transparent_bg = true
	RenderingServer.set_default_clear_color(Color(0, 0, 0, 0))
	win.borderless = true
	win.unresizable = true
	win.transparent = true
	win.mouse_passthrough = false
	win.mouse_passthrough_polygon = PackedVector2Array()
	var wid: int = win.get_window_id()
	if wid >= 0:
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED, wid)
		DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_BORDERLESS, true, wid)
		DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_ALWAYS_ON_TOP, true, wid)
		DisplayServer.window_set_mouse_passthrough(PackedVector2Array(), wid)


func _screen_usable_rect() -> Rect2i:
	var win := get_window()
	var screen: int = win.current_screen if win else 0
	return DisplayServer.screen_get_usable_rect(screen)


func _compute_shell_layout(window_h: float) -> Dictionary:
	var strip_h: float = maxf(window_h * STRIP_RATIO, STRIP_MIN_HEIGHT)
	strip_h = minf(strip_h, window_h)
	var strip_top_y: float = window_h - strip_h
	var sky_h: float = strip_h * SKY_RATIO
	var horizon: float = strip_top_y + sky_h
	return {
		"strip_h": strip_h,
		"headroom_h": strip_top_y,
		"window_h": window_h,
		"strip_top_y": strip_top_y,
		"sky_h": sky_h,
		"horizon": horizon,
		"stage_h": strip_h - sky_h,
		"stage_top_y": horizon,
	}


func _shell_window_rect() -> Rect2i:
	return _screen_usable_rect()


func _layout_metrics(vp: Vector2) -> Dictionary:
	return _compute_shell_layout(vp.y)


func _apply_shell_window() -> void:
	var win := get_window()
	if win == null:
		return
	var rect := _shell_window_rect()
	var wid: int = win.get_window_id()
	win.mode = Window.MODE_WINDOWED
	if wid >= 0:
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED, wid)
		DisplayServer.window_set_size(rect.size, wid)
		DisplayServer.window_set_position(rect.position, wid)
	win.size = rect.size
	win.position = rect.position


func _on_window_size_changed() -> void:
	_layout_frame = -1
	_layout_shell()
	CqShell.refresh_hit_regions()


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
	var quest: Control = get_node_or_null("Shell/QuestHud") as Control
	var map_layer: Control = get_node_or_null("Shell/StageBand/MapLayer") as Control
	var shell: Control = get_node_or_null("Shell") as Control
	if stage == null or shell == null:
		return
	var vp: Vector2 = _viewport_size()
	var win_w: float = vp.x
	var win_h: float = vp.y
	var metrics: Dictionary = _layout_metrics(vp)
	_shell_layout = metrics
	var strip_h: float = metrics.strip_h
	var headroom_h: float = metrics.headroom_h
	var strip_top_y: float = metrics.strip_top_y
	var sky_h: float = metrics.sky_h
	var stage_h: float = metrics.stage_h
	var horizon: float = metrics.horizon
	_pin_rect(shell, 0.0, 0.0, win_w, win_h)
	shell.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if pass_zone:
		pass_zone.visible = headroom_h > 1.0
		if pass_zone.visible:
			pass_zone.mouse_filter = Control.MOUSE_FILTER_IGNORE
			_pin_rect(pass_zone, 0.0, 0.0, win_w, headroom_h)
			_ensure_pass_backdrop(pass_zone, win_w, headroom_h)
	if sky:
		sky.visible = sky_h > 0.5
		sky.modulate = Color.WHITE
		sky.mouse_filter = Control.MOUSE_FILTER_IGNORE
		_pin_rect(sky, 0.0, strip_top_y, win_w, sky_h)
	_pin_rect(stage, 0.0, horizon, win_w, stage_h)
	stage.visible = true
	stage.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if quest:
		_pin_rect(
			quest,
			win_w - QUEST_HUD_W - QUEST_HUD_MARGIN,
			QUEST_HUD_MARGIN,
			QUEST_HUD_W,
			QUEST_HUD_H
		)
		quest.z_index = 110
		quest.mouse_filter = Control.MOUSE_FILTER_STOP
		quest.visible = true
	if hud:
		_pin_rect(hud, win_w - float(HUD_W) - 8.0, win_h - float(HUD_H), float(HUD_W), float(HUD_H))
		hud.z_index = 100
		hud.mouse_filter = Control.MOUSE_FILTER_STOP
		hud.visible = true
		if not hud.is_in_group("shell_interactive"):
			hud.add_to_group("shell_interactive")
	if map_layer:
		_pin_rect(map_layer, 0.0, 0.0, win_w, stage_h)
		var content: Control = map_layer.get_node_or_null("Content") as Control
		if content:
			content.set_anchors_preset(Control.PRESET_TOP_LEFT)
			content.position = Vector2.ZERO
			content.size = Vector2(content.custom_minimum_size.x, stage_h)
	shell.visible = true
	CqShell.set_strip_layout(strip_top_y, strip_h, horizon, vp)
	WinPassthrough.configure_strip_layout(metrics.stage_top_y, vp)
	_shell_ready = true
	if _popup and _popup.is_open():
		_popup.refresh_layout()


func _ensure_quest_hud() -> void:
	var shell: Control = get_node_or_null("Shell") as Control
	if shell == null:
		return
	var quest: CqQuestHud = shell.get_node_or_null("QuestHud") as CqQuestHud
	if quest == null:
		quest = CqQuestHud.new()
		quest.name = "QuestHud"
		shell.add_child(quest)
	quest.set_quest_text("击败怪物 (254/500)")


func _pin_rect(ctrl: Control, x: float, y: float, w: float, h: float) -> void:
	ctrl.set_anchors_preset(Control.PRESET_TOP_LEFT)
	ctrl.position = Vector2(x, y)
	ctrl.size = Vector2(maxi(w, 1.0), maxi(h, 1.0))


func _ensure_pass_backdrop(pass_zone: Control, w: float, h: float) -> void:
	var backdrop := pass_zone.get_node_or_null("Backdrop") as ColorRect
	if backdrop == null:
		backdrop = ColorRect.new()
		backdrop.name = "Backdrop"
		backdrop.color = Color(0, 0, 0, 0)
		backdrop.mouse_filter = Control.MOUSE_FILTER_IGNORE
		pass_zone.add_child(backdrop)
		pass_zone.move_child(backdrop, 0)
	_pin_rect(backdrop, 0.0, 0.0, w, h)


func _setup_popup() -> void:
	var popup_layer := get_node_or_null("PopupCanvas") as CanvasLayer
	if popup_layer == null:
		popup_layer = CanvasLayer.new()
		popup_layer.name = "PopupCanvas"
		popup_layer.layer = 60
		add_child(popup_layer)
	var popup_root := popup_layer.get_node_or_null("PopupRoot") as Control
	if popup_root == null:
		popup_root = Control.new()
		popup_root.name = "PopupRoot"
		popup_root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		popup_root.mouse_filter = Control.MOUSE_FILTER_IGNORE
		popup_layer.add_child(popup_root)
	for child in popup_root.get_children():
		if child.name != "CqPopup":
			child.queue_free()
	_popup = popup_root.get_node_or_null("CqPopup") as CqPopup
	if _popup == null:
		_popup = POPUP_SCENE.instantiate() as CqPopup
		_popup.name = "CqPopup"
		popup_root.add_child(_popup)
	if not _popup.closed.is_connected(_on_popup_closed):
		_popup.closed.connect(_on_popup_closed)
	CqShell.register_popup(_popup)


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
	_pending_popup = {"title": title, "body": body, "style": style}
	if _is_popup_active():
		_flush_pending_popup()
	else:
		_open_popup_ui()


func _open_popup_ui() -> void:
	_popup_open = true
	if not _pending_popup.is_empty() and _popup_source != null:
		_flush_pending_popup()


func _flush_pending_popup() -> void:
	if _pending_popup.is_empty() or _popup_source == null or _popup == null:
		return
	if _popup_source.has_method("prepare_for_popup"):
		_popup_source.call("prepare_for_popup")
	var style: int = int(_pending_popup.get("style", 0))
	_popup.open_popup(
		str(_pending_popup.get("title", "")),
		str(_pending_popup.get("body", "")),
		style as CqPopup.Style,
		_popup_source
	)
	_pending_popup.clear()
	_popup_open = true
	CqShell.refresh_hit_regions()


func _close_popup() -> void:
	if _is_popup_active():
		_popup.close_popup()
	else:
		_close_popup_ui()


func _close_popup_ui() -> void:
	var popup_visible: bool = _popup != null and _popup.is_open()
	if not _popup_open and not popup_visible:
		return
	_popup_open = false
	_pending_popup.clear()
	_popup_source = null
	if popup_visible and _popup != null:
		_popup.hide_silent()
	CqShell.refresh_hit_regions()


func _on_popup_closed() -> void:
	_close_popup_ui()


func open_popup(title: String, body: String, style: int = 0) -> void:
	_request_popup(title, body, style)
