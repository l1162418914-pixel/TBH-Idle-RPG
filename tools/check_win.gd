extends SceneTree
func _init():
    var u = DisplayServer.screen_get_usable_rect(DisplayServer.window_get_current_screen())
    print("usable=", u)
    print("ratio032_h=", int(u.size.y * 0.32))
    print("clamp_h=", clampi(int(u.size.y * 0.32), 300, 440))
    quit()
