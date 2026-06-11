# 工作日志 2026-06-05 · Godot CQ 壳（路线 A 原型）【非主交付 · 可忽略】

> ⚠️ **主工程是 Unity `TBH_Idle_RPG_v2`**。Unity 进度见 [PROJECT_STATUS_CQ.md](PROJECT_STATUS_CQ.md)。

> **工程**：`TBH_Idle_RPG_v2` · Godot 4.2.2（`scenes/main.tscn` + `scripts/`）  
> **对标**：Unity `PLAY_DESKTOP.cmd` 桌面伴侣壳（`Assets/Scripts/Platform/WinPassthrough.cs`）  
> **状态**：🔴 **穿透 + 拖动未验收** — 底条交互 ✅

---

## 目标（路线 A）

| # | 要求 | 验收 |
|---|------|------|
| A1 | 全屏透明无边框窗 | ✅ 布局已有 |
| A2 | 城镇条上方点击穿透桌面 | ❌ 未通过 |
| A3 | 底条 16% 可点建筑/单位/HUD | ✅ 已通过 |
| A4 | 拖动单位可见、可拖到天空区 | ❌ 方块丢失 |
| A5 | 松手落回地面 | ⏸ 未稳定测（拖动先断） |

---

## 已完成

### 工程 / 构建

- `addons/win_hit_test/` GDExtension（`WM_NCHITTEST` → `HTTRANSPARENT` / `HTCLIENT`）
- `tools/setup_win_hit_test.cmd`、`tools/build_win_hit_test.cmd`（自动找 `../godot-cpp`）
- `build/`、`bin/` 加 `.gdignore`（避免 `.obj` 被 Godot 当 3D 模型导入）
- DLL 可编出：`libwin_hit_test.windows.template_debug.x86_64.dll`

### 架构（Autoload）

| 组件 | 路径 | 职责 |
|------|------|------|
| `CqShell` | `scripts/shell/cq_shell.gd` | 底条几何、命中区、全局拖动、下落 |
| `WinPassthrough` | `scripts/platform/win_passthrough.gd` | Win32 钩子 + Godot 多边形穿透 |
| `main.gd` | `scripts/main.gd` | 全屏窗布局、弹窗、启动自检 |

### 功能交付

- 全屏透明窗 + 底条 16% 布局（`STRIP_RATIO` / `SKY_RATIO`）
- 建筑/单位/HUD 点击与弹窗
- 单位 `GLOBAL_SESSION` 拖动（`CqShell` 中枢）
- 拖动时 `capture_all` 整窗捕获鼠标
- 启动「穿透自检」日志（DLL / HWND / 视口 / 底条高度）
- 多轮拖动修复尝试：Visual 挂 Overlay → 整节点 `top_level` + 关 `clip_contents`

### WinHitTest DLL 逻辑（当前版）

- 默认 `HTTRANSPARENT`（天空穿透）
- `set_client_rects`：底条可点区
- `set_force_client_rects`：弹窗
- `set_strip_ratio(0.16)` + `GetClientRect` 兜底
- `set_capture_all`：仅拖动/下落/按住时整窗 `HTCLIENT`

---

## 未通过 / 阻塞

| 现象 | 最新自检 | 可能原因 |
|------|----------|----------|
| 天空无法点桌面 | `hwnd_hook: false`，多边形已启用 | Win32 钩子在编辑器 F5 挂不上；多边形穿透仍无效（待查 DPI/窗体） |
| 拖动方块消失 | 用户反馈 | `CanvasLayer` 坐标 / `clip_contents` / 重挂载策略反复 |
| DLL 类已加载 | `dll_class: true` | 扩展 OK |
| Win32 钩子 | `hwnd_hook: false` | `HWND=0` 或 `SetWindowLongPtr` 失败（编辑器子窗常见） |

**用户实测（2026-06-05）**：底条内建筑/角色/菜单可点；穿透不行；拖角色方块丢。

---

## 方案混乱点（需定案）

曾并行尝试 **三条互斥路线**，导致改 A 破 B：

```
① 全屏 + Win32 DLL 穿透
② 全屏 + Godot mouse_passthrough_polygon
③ 平时仅底条物理小窗（上方无 HWND）
```

**结论**：必须先 **选定一条** 再改，不宜混用。

---

## 待选下一步（与用户谈思路）

| 路线 | 穿透 | 拖动 | 风险 |
|------|------|------|------|
| **1 · 物理底条窗** | 最稳（上方无窗） | 拖时扩全屏 | 闪屏需处理 |
| **2 · 全屏 + 仅多边形** | 依赖 Godot API | `top_level` 不关裁剪 | 现网仍失败 |
| **3 · 继续 DLL** | 导出 exe 可能才好 | 同 2 | 编辑器难验 |

---

## 关键文件

```
scripts/main.gd
scripts/shell/cq_shell.gd
scripts/platform/win_passthrough.gd
scripts/ui/cq_map_unit.gd
scripts/ui/cq_map_pickable.gd
addons/win_hit_test/src/win_hit_test.cpp
tools/build_win_hit_test.cmd
tools/setup_win_hit_test.cmd
```

---

## 运行 / 构建

```bat
cd /d C:\Users\19173\Desktop\TBH_Idle_RPG_v2
tools\setup_win_hit_test.cmd    :: 首次
tools\build_win_hit_test.cmd      :: 重编 DLL（先关 Godot）
```

Godot：**完全退出 → 打开项目 → F5** → 看输出「CQ 穿透自检」。

---

## 与 Unity 主工程关系

- Unity CQ（`Assets/`）见 `docs/WORKLOG_2026-06-09.md` — 建造/Hud/穿透 **StageTopY** 已交付。
- 本 Godot 目录为 **壳层对照原型**，`legacy/godot/README.md` 标注「不再维护」与现网 **不一致** — 以根目录 `scripts/` 为准直至定案。
