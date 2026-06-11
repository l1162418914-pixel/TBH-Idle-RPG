# Godot 4 原型（只读参考）

本目录已从完整 Godot 工程**精简**，仅保留与 Unity 壳层对照用的脚本与场景。

**本目录为历史快照。** 活跃 Godot 原型在工程根目录 `scripts/`、`scenes/`、`addons/win_hit_test/`。  
进度见 [`docs/PROJECT_STATUS_CQ.md`](../docs/PROJECT_STATUS_CQ.md)。Unity 主交付在 `Assets/Scripts/`。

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
