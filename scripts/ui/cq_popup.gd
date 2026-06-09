extends Control
class_name CqPopup

signal closed

enum Style { LARGE_LEFT, SMALL_RIGHT }

const LARGE_SIZE := Vector2i(380, 300)
const SMALL_SIZE := Vector2i(280, 168)
const MARGIN := 16
const STRIP_IN_EXPANDED := 0.16 / 0.40

@onready var _title: Label = $Frame/VBox/TitleBar/HBox/Title
@onready var _close: Button = $Frame/VBox/TitleBar/HBox/CloseBtn
@onready var _body: Label = $Frame/VBox/Body/VBox/BodyText
@onready var _slots: GridContainer = $Frame/VBox/Body/VBox/Slots
@onready var _footer: HBoxContainer = $Frame/VBox/Footer


func _ready() -> void:
	hide()
	mouse_filter = Control.MOUSE_FILTER_STOP
	_close.pressed.connect(close_popup)


func open_popup(title: String, body: String = "", style: Style = Style.LARGE_LEFT) -> void:
	_title.text = title
	_body.text = body
	_body.visible = body != ""
	_slots.visible = style == Style.LARGE_LEFT
	_footer.visible = style == Style.SMALL_RIGHT
	_apply_pixel_layout(style)
	show()


func is_open() -> bool:
	return visible


func hide_silent() -> void:
	if visible:
		hide()


func close_popup() -> void:
	if not visible:
		return
	hide()
	closed.emit()


func _apply_pixel_layout(style: Style) -> void:
	var vp: Vector2 = get_viewport().get_visible_rect().size
	var win_h: int = int(vp.y)
	var strip_h: int = int(win_h * STRIP_IN_EXPANDED) if win_h > 260 else win_h
	var sky_h: int = maxi(win_h - strip_h, 80)
	var pop_size: Vector2i = LARGE_SIZE if style == Style.LARGE_LEFT else SMALL_SIZE
	pop_size.y = mini(pop_size.y, sky_h - MARGIN * 2)
	var pop_pos := Vector2(MARGIN, MARGIN)
	if style == Style.SMALL_RIGHT:
		pop_pos.x = vp.x - float(pop_size.x) - MARGIN
	set_anchors_and_offsets_preset(Control.PRESET_TOP_LEFT)
	position = pop_pos
	size = Vector2(pop_size)
