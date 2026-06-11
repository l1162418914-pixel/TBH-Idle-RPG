# CQ 壳 · 任务进度（Unity · TBH_Idle_RPG_v2）

> **工程**：Unity **2022.3.30f1** · `C:\Users\19173\Desktop\TBH_Idle_RPG_v2`  
> **最后更新**：2026-06-05  
> **入口**：`START.vbs` / `PLAY_DESKTOP.cmd`（须带 `--desktop`）

---

## 一句话

**定案：番茄主入口 + 自动陪跑** — [DECISIONS.md](DECISIONS.md)。壳层：间隙穿透、底条可点；天空穿透与上拖色块仍待验收。

（与 Godot / `legacy/godot` 无关；主交付即本 Unity 工程。）

---

## 当前阶段

| 轨道 | 状态 |
|------|------|
| **Camp 建造 + 布局存档** | ✅ 代码交付（见 [WORKLOG_2026-06-09.md](WORKLOG_2026-06-09.md)） |
| **REEL-1a 左营右图** | ✅ `CqModules.Reel1a = true` |
| **桌面穿透壳** | 🟡 架构在 · **用户反馈天空点不穿** |
| **单位拖出桌面（PullOut）** | 🟡 `CqShellController` 在 · **用户反馈方块丢失** |
| **联测清单** | 🟠 部分未勾（[TEST_CHECKLIST.md](TEST_CHECKLIST.md)） |

---

## 任务板（Unity CQ）

| ID | 名称 | 状态 | 关键文件 |
|----|------|------|----------|
| **CQ-U-1** | 运行时搭 UI（`CqUiBuilder`） | ✅ | `CqRuntimeSetup.cs` |
| **CQ-U-2** | 底条布局 `ShellMetrics` | ✅ | `ShellBootstrap.cs`, `ShellLayout.cs` |
| **CQ-U-3** | 桌面模式 `--desktop` | ✅ | `CqLaunchOptions.cs`, `PLAY_DESKTOP.cmd` |
| **CQ-U-4** | Win32 穿透 `WS_EX_TRANSPARENT` | 🟡 **未验收** | `WinPassthrough.cs` |
| **CQ-U-5** | 舞台内 block 命中（建筑/单位/HUD） | ✅ 用户确认可点 | `ShellBootstrap.CollectBlockRects` |
| **CQ-U-6** | 全局拖动 `CqShellController` | 🟡 **拖出可见未过** | `CqShellController.cs` |
| **CQ-U-7** | 建造 / Hud / 布局档 | ✅ | `CampPlacementService`, `WORKLOG_2026-06-09` |
| **CQ-U-8** | Camp×Map 融合 MVP | 📋 | [FUSION_MVP.md](FUSION_MVP.md) |
| **CQ-U-9** | 壳层路线定案 | 📋 **待讨论** | 见下节 |

---

## 穿透机制（现网实现）

```
PLAY_DESKTOP.cmd  →  TBH_CQ.exe --desktop
    → ShellPlatform.UseNativeDesktopShell = true
    → WinPassthrough.LateUpdate：
         光标在舞台顶边 (StageTopY) 之上  → 默认 WS_EX_TRANSPARENT（点穿桌面）
         光标在舞台内                    → 仅 block 矩形可点（建筑/单位/UI/地面条）
    → 拖动/弹窗打开时 SetCaptureAll(true) 整窗可点
```

**日志**：`Build/TBH_CQ_last_run.txt` 应有  
`[WinPassthrough] attached hwnd=...`、`[WinPassthrough] stage_top_y=...`

---

## 拖动机制（现网实现）

| 手势 | 模式 | 表现 |
|------|------|------|
| 横向拖 | `GroundSlide` | 留在地图 Content，贴地移动 |
| 向上拖 | `PullOut` | 挂到 `OverlayCanvas`（sortingOrder=200） |
| 向下拖 | `Slingshot` | 橡皮筋 + 抛物线 |

视觉：`CqPickable` 子节点 `Visual` + 可选 `CqPickableDragFx`（缩放，不隐藏）。

---

## 用户反馈（2026-06-05 · 待复现）

| 现象 | 状态 |
|------|------|
| 底条内建筑/角色/菜单可点 | ✅ |
| 城镇条**上方**无法点穿桌面 | ❌ |
| 拖动角色时**色块消失** | ❌ |

**注意**：必须用 **`PLAY_DESKTOP.cmd` 或带 `--desktop` 的 exe**；编辑器 Play **默认无穿透**。

---

## 联测待勾（摘录 TEST_CHECKLIST）

- [ ] 1.2 点上方桌面图标能点到后面程序
- [ ] 4.4 往上拖到绿条外，英雄留在桌面且可见
- [ ] 4.5～4.8 弹射 / 横拖 / 屋顶
- [ ] 建筑间空地穿透（WORKLOG 2026-06-09 待联测）
- [ ] 重启后 `cq_camp_layout_v1` 布局还原

---

## 架构速查

```
CqBootstrap
  └── CqRuntimeSetup → CqUiBuilder → CQ_Canvas
        ShellBootstrap + WinPassthrough + TransparentWindowController
        CqShellController（Overlay 拖动）
        MapPanController + CqPopupService
  └── CqGameplayBootstrap → Building / Hero / Quest / CampPlacement
```

---

## 文档索引

| 文档 | 内容 |
|------|------|
| **[DECISIONS.md](DECISIONS.md)** | **Q&A 产品定案（实现优先）** |
| [DESIGN_VISION.md](DESIGN_VISION.md) | 游戏思路、借鉴总表 |
| [CQ_SCOPE.md](CQ_SCOPE.md) | 功能边界 |
| [TEST_CHECKLIST.md](TEST_CHECKLIST.md) | 联测步骤 |
| [WORKLOG_2026-06-09.md](WORKLOG_2026-06-09.md) | 建造/Hud/穿透 StageTopY |
| [WORKLOG_2026-06-05_unity_shell.md](WORKLOG_2026-06-05_unity_shell.md) | 壳层阻塞与讨论议题 |
| [FUSION_MVP.md](FUSION_MVP.md) | Camp×Map 融合验收 |

---

## 下一讨论（实现 · Unity only）

**产品定案已完成**：桌面营火伴侣 → [DESIGN_VISION.md](DESIGN_VISION.md)  
**v1 主交付 + 差评排查**：[COMPANION_P0.md](COMPANION_P0.md)（P1～P10）  
**Steam 口碑背景**：[STEAM_COMPANION_INSIGHTS.md](STEAM_COMPANION_INSIGHTS.md)

1. **穿透**：全屏透明 + `WS_EX_TRANSPARENT` 是否继续修，还是改「物理底条小窗」？
2. **拖动**：`AttachOwnerToOverlay` 坐标 / Canvas 层级 / `CqDesktopRenderScope` 哪一环导致色块不可见？
3. **范围**：先收口 **CQ-U-4 + CQ-U-6**，再开 FUSION MVP 深度口？
