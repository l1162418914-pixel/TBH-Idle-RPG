# TBH CQ Shell Preview

Godot **4.2+** · CQ 式底条 UI 空壳模板（透明叠层窗）。

## 运行

1. 用 Godot 打开 `project.godot`
2. F5 运行 `scenes/main.tscn`

## 行为

- 窗口恒为屏高 **40%**，贴底；城镇条占底部 **16%**
- 上方透明区平时鼠标穿透桌面
- 点建筑 / 人物 / 右侧菜单 → 弹窗；再点同一元素或 ✕ 关闭
- 地图可左键拖动、滚轮横向滚动

## 入口文件

| 路径 | 说明 |
|------|------|
| `scripts/main.gd` | 窗口、布局、弹窗开关 |
| `scenes/main.tscn` | 城镇条 + HUD 场景 |
| `scripts/ui/cq_popup.gd` | 弹窗壳 |
| `scripts/ui/cq_map_layer.gd` | 地图拖动/滚轮 |
