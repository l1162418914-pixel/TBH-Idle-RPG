extends Node
## 全屏透明窗：Win32 GetCursorPos 驱动穿透（不依赖 Godot 鼠标事件）

const MAX_ATTACH_RETRIES := 120

var _game_window: Window
var _native: Object
var _native_ok := false
var _attached := false
var _stage_top_y := 0.0
var _attach_retries := 0
var _warned_no_dll := false


func _ready() -> void:
	if ClassDB.class_exists("WinHitTest"):
		_native = ClassDB.instantiate("WinHitTest")
		_native_ok = _native != null
	if not _native_ok and not _warned_no_dll:
		_warned_no_dll = true
		push_warning("WinHitTest DLL 未加载：穿透需运行 tools\\build_win_hit_test.cmd")
	set_process(true)


func _exit_tree() -> void:
	detach_native()


func _process(_delta: float) -> void:
	if not _native_ok:
		return
	if not _attached:
		if _attach_retries >= MAX_ATTACH_RETRIES:
			return
		_attach_retries += 1
		_try_attach_native()
		return
	if _stage_top_y < 1.0:
		return
	if CqShell.is_global_drag_active():
		_native.call("set_click_through", false)
		return
	var block: Array = _collect_block_rects()
	if _native.has_method("update_auto_passthrough"):
		_native.call("update_auto_passthrough", _stage_top_y, block)


func configure_strip_layout(stage_top_y: float, _window_size: Vector2) -> void:
	_stage_top_y = stage_top_y
	_attach_retries = 0
	_clear_godot_passthrough()
	_try_attach_native()
	if _attached and _native.has_method("set_click_through"):
		_native.call("set_click_through", false)


func detach_native() -> void:
	if _native_ok and _attached and _native.has_method("set_click_through"):
		_native.call("set_click_through", false)
	if _native_ok and _native.has_method("detach"):
		_native.call("detach")
	_attached = false
	_clear_godot_passthrough()


func diag_status() -> Dictionary:
	return {
		"mode": "fullscreen_transparent",
		"stage_top_y": _stage_top_y,
		"dll": _native_ok,
		"native_attached": _attached,
	}


func _collect_block_rects() -> Array:
	var out: Array = []
	for group_name in [&"shell_force_interactive", &"shell_interactive"]:
		for node in get_tree().get_nodes_in_group(group_name):
			var ctrl := node as Control
			if ctrl == null or not ctrl.visible or not ctrl.is_visible_in_tree():
				continue
			var r := ctrl.get_global_rect()
			if r.size.x <= 0.0 or r.size.y <= 0.0:
				continue
			out.append(Rect2i(int(r.position.x), int(r.position.y), int(r.size.x), int(r.size.y)))
	for rect in CqShell.collect_hit_rects():
		if rect is Rect2:
			var r2: Rect2 = rect
			out.append(Rect2i(int(r2.position.x), int(r2.position.y), int(r2.size.x), int(r2.size.y)))
		elif rect is Rect2i:
			out.append(rect)
	return out


func _try_attach_native() -> bool:
	if not _native_ok:
		return false
	var win := _resolve_game_window()
	if win == null:
		return false
	var wid: int = _window_id_for(win)
	if wid < 0:
		return false
	var hwnd: int = int(DisplayServer.window_get_native_handle(DisplayServer.WINDOW_HANDLE, wid))
	if hwnd == 0:
		hwnd = int(DisplayServer.window_get_native_handle(DisplayServer.WINDOW_VIEW, wid))
	if hwnd == 0:
		return false
	if _attached and _native.has_method("is_attached") and _native.call("is_attached"):
		return true
	if _native.has_method("attach") and _native.call("attach", hwnd):
		_attached = true
		_native.call("set_click_through", false)
		print("[WinPassthrough] DLL attached hwnd=", hwnd)
		return true
	return false


func _clear_godot_passthrough() -> void:
	var win := _resolve_game_window()
	if win == null:
		return
	var wid: int = _window_id_for(win)
	win.mouse_passthrough = false
	win.mouse_passthrough_polygon = PackedVector2Array()
	if wid >= 0:
		DisplayServer.window_set_mouse_passthrough(PackedVector2Array(), wid)


func _resolve_game_window() -> Window:
	if _game_window and is_instance_valid(_game_window):
		return _game_window
	var root := get_tree().root
	if root is Window:
		_game_window = root as Window
		return _game_window
	var win := get_window()
	if win:
		_game_window = win
	return _game_window


func _window_id_for(win: Window) -> int:
	var wid: int = win.get_window_id()
	if wid >= 0:
		return wid
	return DisplayServer.MAIN_WINDOW_ID
