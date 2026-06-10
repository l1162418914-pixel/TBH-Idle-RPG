extends Node
## 每帧 polling：悬停 pickable、动态 Win32 穿透区

const HIT_PAD := 4.0

var _hovered: Node = null
var _map_pan_active := false


func _ready() -> void:
	set_process(true)


func _process(_delta: float) -> void:
	if CqShell.is_global_drag_active():
		_clear_hover()
	else:
		_update_hover()
	refresh()


func refresh() -> void:
	pass


func set_map_pan_active(active: bool) -> void:
	if _map_pan_active == active:
		return
	_map_pan_active = active
	refresh()


func get_hovered() -> Node:
	return _hovered


func grow_rect(rect: Rect2, pad: float = HIT_PAD) -> Rect2i:
	var r := rect.grow(pad)
	return Rect2i(
		int(floor(r.position.x)),
		int(floor(r.position.y)),
		int(ceil(r.size.x)),
		int(ceil(r.size.y))
	)


func _is_pickable(node: Node) -> bool:
	return node != null and is_instance_valid(node) and node.is_in_group("cq_pickable")


func _update_hover() -> void:
	var pick := _pick_topmost_pickable(_mouse_in_viewport())
	_set_hovered(pick)


func _clear_hover() -> void:
	_set_hovered(null)


func _set_hovered(node: Node) -> void:
	if _hovered == node:
		return
	if _is_pickable(_hovered):
		_hovered.call("set_hovered", false)
	_hovered = node
	if _is_pickable(_hovered):
		_hovered.call("set_hovered", true)


func _pick_topmost_pickable(viewport_pos: Vector2) -> Node:
	if viewport_pos.x < 0.0:
		return null
	var best: Node = null
	var best_z := -999999
	for node in get_tree().get_nodes_in_group("cq_pickable"):
		if not _is_pickable(node):
			continue
		if not node.call("get_hit_rect_global").has_point(viewport_pos):
			continue
		var z: int = int(node.call("get_hover_priority"))
		if z >= best_z:
			best_z = z
			best = node
	return best


func _mouse_in_viewport() -> Vector2:
	var vp := get_viewport()
	if vp == null:
		return Vector2(-1.0, -1.0)
	return vp.get_mouse_position()


func _pan_zone_global_rect() -> Rect2:
	var scene := get_tree().current_scene
	if scene == null:
		return Rect2()
	var map_layer := scene.get_node_or_null("Shell/StageBand/MapLayer") as Control
	if map_layer == null or not map_layer.visible:
		return Rect2()
	var map_rect := map_layer.get_global_rect()
	var pan_h: float = map_rect.size.y * 0.55
	return Rect2(map_rect.position.x, map_rect.end.y - pan_h, map_rect.size.x, pan_h)


func _collect_group_rects(group_name: StringName) -> Array:
	var out: Array = []
	for node in get_tree().get_nodes_in_group(group_name):
		var ctrl := node as Control
		if ctrl == null or not ctrl.is_visible_in_tree():
			continue
		if CqShell.is_tracking_pickable(ctrl):
			continue
		var rect := ctrl.get_global_rect()
		if rect.size.x <= 0.0 or rect.size.y <= 0.0:
			continue
		out.append(grow_rect(rect))
	return out
