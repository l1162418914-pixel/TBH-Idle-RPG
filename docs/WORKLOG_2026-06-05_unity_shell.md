# 工作日志 2026-06-05 · Unity CQ 桌面壳（阻塞记录）

> **工程**：`TBH_Idle_RPG_v2` · Unity 2022.3  
> **非 Godot** · 非 `TBH_Idle_RPG` 主工程 Godot 远征线

---

## 背景

用户在 Unity 桌面伴侣壳上反馈（与 Godot 原型无关）：

1. **天空区无法穿透桌面**
2. **拖动单位时色块（Visual）丢失**
3. 底条内建筑/角色/菜单 **可以正常点击** ✅

此前对话误改了 Godot 侧文档/脚本；**Unity 现网以 `Assets/Scripts/` 为准**。

---

## Unity 现网已实现（不必重做）

| 模块 | 说明 |
|------|------|
| `WinPassthrough.cs` | `WS_EX_TRANSPARENT` + 光标位置；`StageTopY` 分天空/舞台 |
| `ShellBootstrap.cs` | 布局、`CollectBlockRects`、每帧 `RefreshPassthrough` |
| `CqShellController.cs` | PullOut / Slingshot / GroundSlide + `OverlayCanvas` |
| `CqDesktopRenderScope.cs` | 透明清屏 + Overlay Canvas |
| `CqLaunchOptions.cs` | `--desktop` 开关 |
| REEL-1a | `CampSegment` \| `MapSegment`（`CqModules.Reel1a`） |

建造/Hud/布局档：见 [WORKLOG_2026-06-09.md](WORKLOG_2026-06-09.md)。

---

## 阻塞项

### CQ-U-4 · 天空穿透

**预期**（`PLAY_DESKTOP.cmd`）：

- 窗口上方见桌面壁纸
- 鼠标点桌面图标能激活后面程序
- 日志：`[WinPassthrough] attached hwnd=...`

**可能原因（待查）**

- 未用 `--desktop` 启动（编辑器 Play 无穿透）
- `WinNativeWindow.ResolveGameHwnd()` 拿到错误 HWND
- `WS_EX_TRANSPARENT` 与 Unity 输入/GraphicRaycaster 冲突
- `StageTopY` / DPI 缩放与 `ScreenToClient` 不一致
- `Reel1a` 下 `skyBand` 整块加入 block（仅影响条内天空带，不应挡条外）

### CQ-U-6 · 拖动色块丢失

**预期**（TEST_CHECKLIST 4.4）：向上拖出底条，单位留在桌面且可见。

**现网路径**：`BeginPullOutDrag` → `AttachOwnerToOverlay` → `UpdatePullOut`。

**可能原因（待查）**

- `AttachOwnerToOverlay` 的 `worldFeet` / `anchoredPosition` 坐标系
- Overlay `CanvasScaler` ConstantPixelSize 与主 Canvas 不一致
- `Visual` 被裁切或 alpha=0（`CqDesktopShellVisuals`）
- 拖动时 `SetCaptureAll(true)` 正常，但 **渲染** 在条外不可见（非命中问题）

---

## 运行方式（验收必看）

```bat
BUILD.cmd          :: 改代码后，先关 Unity
PLAY_DESKTOP.cmd   :: 必须 --desktop
```

或双击 `START.vbs`（若 VBS 已传 `--desktop`）。

日志：`Build/TBH_CQ_last_run.txt`

---

## 待定案（与用户谈思路）

| 选项 | 穿透 | 说明 |
|------|------|------|
| **A** | 继续全屏 + `WS_EX_TRANSPARENT` | 改 Unity 侧，不动窗口尺寸 |
| **B** | 物理底条小窗（上方无 HWND） | 对标早期 Godot 方案 C；拖时扩窗 |
| **C** | 先只修拖动可见，穿透次之 | 缩小范围 |

**拖动**：冻结 `CqShellController` + Overlay 方案，只修坐标/层级，避免再换第三套架构。

---

## 误轨说明

`docs/WORKLOG_2026-06-05_godot_cq.md` 记录的是 **Godot 对照原型**，**不是**本 Unity 项目的交付状态。可忽略或仅作历史参考。
