extends SceneTree

const MainScene := preload("res://scenes/main.tscn")


func _init() -> void:
	call_deferred("_run")


func _run() -> void:
	var main: Node = MainScene.instantiate()
	root.add_child(main)
	await process_frame
	await process_frame
	var building: Node = main.get_node_or_null(
		"Shell/StageBand/MapLayer/Content/Buildings/B_Hut1"
	)
	if building == null:
		push_error("building missing")
		quit(1)
		return
	for i in 2:
		print("cycle=", i, " open")
		building.emit_signal("picked")
		await process_frame
		await process_frame
		print("cycle=", i, " close")
		building.emit_signal("picked")
		await process_frame
		await process_frame
	print("ok")
	quit(0)
