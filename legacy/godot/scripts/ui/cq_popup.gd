extends Control
class_name CqPopup

signal closed

enum Style { LARGE_LEFT, SMALL_RIGHT }

const LARGE_SIZE := Vector2i(380, 300)
const SMALL_SIZE := Vector2i(280, 168)
const MARGIN := 16
const STRIP_RATIO := 0.16
const ANCHOR_GAP := 10.0

@export var draggable: bool = true

@onready var _title_bar: PanelContainer = $Frame/VBox/TitleBar
@onready var _title: Label = $Frame/VBox/TitleBar/HBox/Title
@onready var _close: Button = $Frame/VBox/TitleBar/HBox/CloseBtn
@onready var _body: Label = $Frame/VBox/Body/VBox/BodyText
@onready var _slots: GridContainer = $Frame/VBox/Body/VBox/Slots
@onready var _footer: HBoxContainer = $Frame/VBox/Footer

var _drag := CqDragController.new()
var _anchor_source: Node = null
var _anchor_style: Style = Style.LARGE_LEFT
var _user_moved: bool = false
var _anchor_moved_connected: bool = false


func _ready() -> void:
	hide()
	set_process(false)
	mouse_filter = Control.MOUSE_FILTER_STOP
	_title_bar.mouse_filter = Control.MOUSE_FILTER_STOP
	_close.pressed.connect(close_popup)
	_title_bar.gui_input.connect(_on_title_bar_input)
	_drag.drag_started.connect(_on_popup_drag_started)
	_drag.drag_ended.connect(_on_popup_drag_ended)


func refresh_layout() -> void:
	if visible:
		_apply_layout_for_anchor(_anchor_style)
		_notify_passthrough()


func _notify_passthrough() -> void:
	CqShell.refresh_hit_regions()


func open_popup(
	title: String,
	body: String = "",
	style: Style = Style.LARGE_LEFT,
	anchor: Node = null
) -> void:
	_title.text = title
	_body.text = body
	_body.visible = body != ""
	_slots.visible = style == Style.LARGE_LEFT
	_footer.visible = style == Style.SMALL_RIGHT
	_user_moved = false
	_bind_anchor(anchor)
	_anchor_style = style
	_apply_layout_for_anchor(style)
	add_to_group("shell_force_interactive")
	show()
	set_process(_anchor_source != null)
	_notify_passthrough()


func is_open() -> bool:
	return visible


func hide_silent() -> void:
	if visible:
		hide()
	remove_from_group("shell_force_interactive")
	_unbind_anchor()
	set_process(false)
	_notify_passthrough()


func close_popup() -> void:
	if not visible:
		return
	_drag.cancel()
	remove_from_group("cq_drag_active")
	remove_from_group("shell_force_interactive")
	_unbind_anchor()
	set_process(false)
	hide()
	_notify_passthrough()
	closed.emit()


func _bind_anchor(anchor: Node) -> void:
	_unbind_anchor()
	_anchor_source = anchor
	if _anchor_source != null and _anchor_source.has_signal("moved"):
		if not _anchor_source.moved.is_connected(_on_anchor_moved):
			_anchor_source.moved.connect(_on_anchor_moved)
			_anchor_moved_connected = true


func _unbind_anchor() -> void:
	if _anchor_moved_connected and _anchor_source != null:
		if _anchor_source.moved.is_connected(_on_anchor_moved):
			_anchor_source.moved.disconnect(_on_anchor_moved)
	_anchor_moved_connected = false
	_anchor_source = null


func _on_anchor_moved(_pos: Vector2) -> void:
	if visible and not _user_moved and not _drag.is_dragging():
		_apply_layout_for_anchor(_anchor_style)


func _process(_delta: float) -> void:
	if not visible or _anchor_source == null or _user_moved or _drag.is_dragging():
		return
	if not is_instance_valid(_anchor_source):
		return
	_apply_layout_for_anchor(_anchor_style)


func _apply_layout_for_anchor(style: Style) -> void:
	var anchor_local_y: float = _anchor_local_y()
	var pop_size: Vector2i = _popup_size(style, anchor_local_y)
	size = Vector2(pop_size)
	set_anchors_and_offsets_preset(Control.PRESET_TOP_LEFT)
	if _anchor_source is Control:
		var desired: Vector2 = _anchor_popup_pos(style, pop_size)
		position = _clamp_popup_pos(desired, Vector2(pop_size), anchor_local_y)
	else:
		position = _clamp_popup_pos(_fallback_pos(style, pop_size), Vector2(pop_size))



func _anchor_local_y() -> float:
	if _anchor_source is Control:
		var layer := get_parent() as Control
		var src := _anchor_source as Control
		var anchor_global: Vector2
		if src.has_method("get_popup_anchor_global"):
			anchor_global = src.call("get_popup_anchor_global")
		else:
			anchor_global = Vector2(
				src.global_position.x + src.size.x * 0.5,
				src.global_position.y
			)
		return (layer.get_global_transform().affine_inverse() * anchor_global).y
	return -1.0


func _popup_size(style: Style, anchor_local_y: float = -1.0) -> Vector2i:
	var pop_size: Vector2i = LARGE_SIZE if style == Style.LARGE_LEFT else SMALL_SIZE
	if anchor_local_y > 0.0:
		var max_h: int = int(anchor_local_y - ANCHOR_GAP - float(MARGIN))
		pop_size.y = mini(pop_size.y, maxi(max_h, 56))
	return pop_size


func _anchor_popup_pos(style: Style, pop_size: Vector2i) -> Vector2:
	var src := _anchor_source as Control
	var layer := get_parent() as Control
	var anchor_global: Vector2
	if src.has_method("get_popup_anchor_global"):
		anchor_global = src.call("get_popup_anchor_global")
	else:
		anchor_global = Vector2(
			src.global_position.x + src.size.x * 0.5,
			src.global_position.y
		)
	var anchor_local: Vector2 = layer.get_global_transform().affine_inverse() * anchor_global
	var pop := Vector2(pop_size)
	if style == Style.SMALL_RIGHT:
		return Vector2(
			anchor_local.x + ANCHOR_GAP,
			anchor_local.y - pop.y - ANCHOR_GAP
		)
	return Vector2(
		anchor_local.x - pop.x * 0.25,
		anchor_local.y - pop.y - ANCHOR_GAP
	)


func _fallback_pos(style: Style, pop_size: Vector2i) -> Vector2:
	var vp: Vector2 = get_viewport().get_visible_rect().size
	var pop_pos := Vector2(MARGIN, MARGIN)
	if style == Style.SMALL_RIGHT:
		pop_pos.x = vp.x - float(pop_size.x) - MARGIN
	return pop_pos


func _clamp_popup_pos(pos: Vector2, pop_size: Vector2, anchor_local_y: float = -1.0) -> Vector2:
	var vp: Vector2 = get_viewport().get_visible_rect().size
	var x: float = clampf(pos.x, 0.0, maxf(vp.x - pop_size.x, 0.0))
	var y_min: float = float(MARGIN)
	var y_max: float
	if anchor_local_y > 0.0:
		y_max = anchor_local_y - ANCHOR_GAP - pop_size.y
		y_max = maxf(y_max, y_min)
	else:
		y_max = maxf(vp.y - pop_size.y - float(MARGIN), y_min)
	var y: float = clampf(pos.y, y_min, y_max)
	return Vector2(x, y)


func _on_title_bar_input(event: InputEvent) -> void:
	if not draggable:
		return
	_drag.enabled = draggable
	if event is InputEventMouseButton:
		if _drag.handle_button(event as InputEventMouseButton, position):
			_title_bar.accept_event()
	elif event is InputEventMouseMotion:
		var new_pos: Vector2 = _drag.handle_motion(
			event as InputEventMouseMotion,
			Callable(self, "_clamp_popup_drag_pos")
		)
		if new_pos != Vector2.INF:
			position = new_pos
			_user_moved = true
			set_process(false)
			_notify_passthrough()
			_title_bar.accept_event()


func _clamp_popup_drag_pos(pos: Vector2) -> Vector2:
	return _clamp_popup_pos(pos, size, _anchor_local_y() if not _user_moved else -1.0)


func _on_popup_drag_started() -> void:
	add_to_group("cq_drag_active")


func _on_popup_drag_ended(was_click: bool) -> void:
	remove_from_group("cq_drag_active")
	if not was_click:
		_user_moved = true
		set_process(false)
