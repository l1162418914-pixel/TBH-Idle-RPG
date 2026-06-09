extends SceneTree

const MainScene := preload("res://scenes/main.tscn")


func _init() -> void:
	call_deferred("_run")


func _run() -> void:
	var main: Control = MainScene.instantiate() as Control
	if main == null:
		push_error("main load failed")
		quit(1)
		return
	root.size = Vector2i(1280, 720)
	root.content_scale_size = Vector2i(1280, 720)
	root.add_child(main)
	main.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	await process_frame
	await process_frame
	await process_frame
	var shell: Control = main.get_node_or_null("CqShell") as Control
	if shell == null:
		push_error("CqShell missing")
		quit(1)
		return
	if shell.has_method("_apply_ratio_anchors"):
		shell.call("_apply_ratio_anchors")
	elif shell.has_method("sync_layout"):
		shell.call("sync_layout")
	await process_frame
	var vp := get_root().size
	var stage: Control = shell.get_node_or_null("StageBand") as Control
	var hud: Control = shell.get_node_or_null("HudDock") as Control
	print("godot=", Engine.get_version_info())
	print("viewport=", vp)
	print("shell_size=", shell.size)
	if stage:
		print("stage_rect=", stage.get_global_rect())
		var gap: float = vp.y - stage.get_global_rect().position.y - stage.size.y
		print("stage_bottom_gap=", gap)
	if hud:
		print("hud_rect=", hud.get_global_rect())
		if stage:
			var hud_bottom: float = hud.get_global_rect().position.y + hud.size.y
			var stage_top: float = stage.get_global_rect().position.y
			print("hud_above_stage=", stage_top - hud_bottom)
	for test_size in [Vector2i(1920, 1080), Vector2i(960, 540)]:
		root.size = test_size
		root.content_scale_size = test_size
		shell.sync_layout()
		await process_frame
		stage = shell.get_node_or_null("StageBand") as Control
		hud = shell.get_node_or_null("HudDock") as Control
		if stage and hud:
			var gap: float = test_size.y - stage.get_global_rect().position.y - stage.size.y
			var hud_gap: float = stage.get_global_rect().position.y - (
				hud.get_global_rect().position.y + hud.size.y
			)
			print("resize=", test_size, " stage_gap=", gap, " hud_gap=", hud_gap)
	quit(0)
