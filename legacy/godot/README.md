# Godot 4 原型（只读参考）

本目录已从完整 Godot 工程**精简**，仅保留与 Unity 壳层对照用的脚本与场景。

**不再维护。** Unity 实现在 `Assets/Scripts/`。

## 保留内容

| 路径 | 说明 |
|------|------|
| `scripts/` | main.gd、cq_shell.gd、地图/UI/穿透 |
| `scenes/` | main.tscn、cq_shell.tscn |
| `shaders/cq_outline.gdshader` | hover 白边（待移植到 Unity） |
| `project.godot` | 工程元数据 |

## 已删除（Unity 已替代）

- `camp_shell/` — 独立 Godot 实验
- `addons/win_hit_test/` — GDExtension DLL（Unity 用 `WinPassthrough.cs`）
- `tools/` — 构建/诊断脚本
