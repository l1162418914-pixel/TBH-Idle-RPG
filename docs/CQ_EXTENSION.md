# CQ 基础版 — 扩展指南

> 项目：`TBH_CQ`（Unity 2022.3）  
> **范围定案：** 只实现 **CQ / Hero Town 底栏交互**；TBH 远征 / 跑图 / 战斗 / 背包等 **只留接口**。  
> 详见 **[CQ_SCOPE.md](CQ_SCOPE.md)**。

## 运行

| 命令 | 用途 |
|------|------|
| `BUILD.cmd` | 编译 Windows 独立版 |
| `PLAY_DESKTOP.cmd` | 桌面穿透模式（Win32 鼠标/滚轮） |
| `PLAY.cmd` | 普通窗口（Editor 式预览） |

日志：`Build/TBH_CQ_last_run.txt`

---

## 架构分层

```
CqRuntimeSetup / CqUiBuilder     → 运行时搭建 CQ_Canvas
ShellBootstrap                     → 条带布局、穿透 block 区域
WinPassthrough / CqStripInput      → 桌面点击、弹窗、单位拖拽
MapPanController                   → 城镇横拖 + 滚轮
CqPopupService / CqPopupBuilder    → 弹窗 UI 骨架
CqGameplayBootstrap + *Service     → 玩法空壳（默认不跑逻辑）
```

---

## Shell 层（已完成，一般不改）

| 文件 | 职责 |
|------|------|
| `Assets/Scripts/Shell/CqRuntimeSetup.cs` | Play 时创建 Canvas、绑定 ShellBootstrap |
| `Assets/Scripts/Shell/CqUiBuilder.cs` | 代码生成底栏、地图、建筑/单位占位 |
| `Assets/Scripts/Shell/ShellBootstrap.cs` | 条带比例、MapLayer 裁剪、穿透刷新 |
| `Assets/Scripts/Shell/CqStripInput.cs` | Win32 轮询点击/拖拽入口 |
| `Assets/Scripts/Platform/WinPassthrough.cs` | 窗口透明 + 点击穿透 |
| `Assets/Scripts/Platform/WinMouseInput.cs` | Win32 鼠标键/滚轮 |
| `Assets/Scripts/UI/MapPanController.cs` | 3200px 地图横拖 |
| `Assets/Scripts/Interaction/CqPickable.cs` | 建筑/单位可点选 |
| `Assets/Scripts/Interaction/PickableProbe.cs` | Hover 探测 |
| `Assets/Scripts/UI/CqPopup*.cs` | 弹窗布局、拖拽、服务 |
| `Assets/Scripts/UI/CqQuestPanelStub.cs` | 任务占位面板 |
| `Assets/Scripts/UI/CqHudGoldLabel.cs` | 右下角金币占位 |

**扩展 Shell 时**：优先改 `CqUiBuilder` 增加节点，或在 `ShellBootstrap.CollectBlockRects` 注册新的交互区域。

联测：[`docs/TEST_CHECKLIST.md`](TEST_CHECKLIST.md)

---

## 拖拽 / 弹射动画（表现层 — 逻辑已稳定，在此改效果）

**逻辑**（勿随意改）：`CqShellController` — 模式判定、坐标、物理、落点。  
**表现**（后续美术 / 动画主战场）：`ICqPickableDragPresenter` 实现。

### 分层

```
CqShellController          → 输入、模式、物理、Commit 落点
CqPickable                 → 转发 Presenter 回调（不改逻辑）
ICqPickableDragPresenter   → 缩放 / 旋转 / 粒子 / DOTween 等
CqSlingshotBand            → Shell 级弹弓线（可单独换皮）
```

### 默认实现

| 文件 | 说明 |
|------|------|
| `CqPickableDragPresenter.cs` | 接口 + `CqPickableDragContext` + `CqPickableDragPhase` |
| `CqPickableDragFx.cs` | 默认缩放 / 飞行旋转；Inspector 可调参数 |
| `CqModules.PickableDragFx` | `true` 时 `ConfigureAsUnit` 自动挂 `CqPickableDragFx` |

### 扩展方式

1. **调参**：选中单位 → `CqPickableDragFx` 组件改 `slingshotStartScale`、`rotateWhileFlying` 等。
2. **替换组件**：写新类实现 `ICqPickableDragPresenter`，挂到单位上并移除 `CqPickableDragFx`。
3. **DOTween / Animator**：在 `OnSlingshotPull` / `OnFlying` / `OnDragEnded` 里驱动；用 `ctx.Pull01`、`ctx.Velocity`、`ctx.OverlayFeet`。
4. **弹弓线**：改 `CqSlingshotBand` 或抽 `ICqSlingshotBandPresenter` 由 Shell 注入。

### Context 字段（后续可加，Shell 不必动）

| 字段 | 用途 |
|------|------|
| `Phase` | Started / SlingshotPull / GroundSlide / PullOut / Flying / Ended |
| `Pull01` | 弹射蓄力 0~1 |
| `Velocity` | 飞行中 overlay 速度（px/s） |
| `OverlayFeet` / `MapPos` | 世界位置，接阴影 / 落地 dust |

飞行 tick：`CqPickable.NotifyDragFlying` ← `CqShellController.FixedUpdate`。

---

## 玩法层（空壳 — 在这里加逻辑）

### 模块开关

`Assets/Scripts/Gameplay/CqModules.cs`

```csharp
public const bool HeroWander = true;   // 城镇闲逛
public const bool PickableDragFx = true; // 拖拽默认表现组件
public const bool GameState = true;   // 金币 / HUD
public const bool Buildings = true;   // 建筑升级扣费
public const bool SaveLoad = true;    // PlayerPrefs 存档
public const bool Heroes = false;
public const bool Combat = false;
public const bool Quests = false;
```

### Service 入口

| Service | 挂钩点 | 待实现 |
|---------|--------|--------|
| `GameStateService` | 金币/资源/离线收益 | `CqModules.GameState` |
| `BuildingService` | `OnBuildingPopupOpened(id)`、`TryUpgrade(id)` | 读 `BuildingDef` 表 |
| `HeroService` | `OnHeroPopupOpened(id)`、`Update` 战斗 tick | 英雄数据、自动战斗 |
| `QuestService` | `OpenPanel()` ← QuestHud 点击 | 基础版弹出 `CqQuestPanelStub` 占位面板 |

引导：`CqGameplayBootstrap` 在 `AfterSceneLoad` 自动 `DontDestroyOnLoad` 创建上述 Service。

### 弹窗 UI 骨架

| 样式 | 用途 | UI 区域 |
|------|------|---------|
| `LargeLeft` | 建筑 | 2×2 `SlotCells` + 正文 |
| `SmallRight` | 英雄 | 正文 + `FooterButtons`（详情/操作） |

- 布局：`CqPopupBuilder.Build` / `ApplyStyle` / `LayoutAtAnchor`
- 打开时：`CqPopupController.OpenFor` → `NotifyGameplayHooks`

**加建筑升级 UI**：在 `BuildingService.OnBuildingPopupOpened` 里填充 `CqPopupService` 当前弹窗的 slot（或通过事件通知 UI 层）。

**加英雄面板**：在 `HeroService.OnHeroPopupOpened` 里绑定 `FooterButtons` 的 `onClick`。

### 数据表占位

| 文件 | 用途 |
|------|------|
| `BuildingDef.cs` | 建筑 id / 名称 / maxLevel |
| `HeroDef.cs` | 英雄 id / 基础 HP/ATK |

### 实体 ID

`CqPickable.ContentId` — 建筑/英雄逻辑主键（如 `blacksmith`、`hero`），Service 挂钩用此 id，不用 GameObject 名。

---

## 启用真实玩法

**当前已启用：** `GameState` + `Buildings` + `SaveLoad`

| 模块 | 行为 |
|------|------|
| GameState | 金币、`TrySpendGold` / `AddGold`、HUD 刷新 |
| Buildings | 升级扣费，表见 `BuildingCatalog.cs` |
| SaveLoad | PlayerPrefs：`cq_gold`、`cq_bld_*` |

**仍待实现：** Heroes / Combat / Quests / Achievements

**清档：** `PlayerPrefs.DeleteAll()` 后重启。

**后续：** Combat 挂机 tick → Quests 正式面板 → SO 表替换硬编码。

---

## 常见问题

**地图拖不动**  
确认 `CqRuntimeSetup.BindRuntime` 传入 `MapLayer` + `MapContent`（不是只传 Content）。`ShellBootstrap` 只对 `mapLayer` 做 `StretchFill`，Content 宽度由 `MapPanController.RefreshLayout` 设为 3200。

**滚轮无效（桌面模式）**  
滚轮走 `WinMouseInput.PollWheel`；需在 `CqMousePoll` 存在且指针在地图条带内、未悬停 pickable 上。

**弹窗被条外裁切**  
`CqPopupBuilder.ClampPopupTopLeftClient` 已按条带顶边 clamp；拖拽时 `anchorTopClientY <= 0` 走条内自由拖动。

---

## 不在 CQ 范围（勿在本项目展开）

WORLD-REEL 卷轴、KTC 里程、自动战斗、稳定/撤离、塔科夫网格、双半组远征、PvP、果园、技能树 — 见 [CQ_SCOPE.md](CQ_SCOPE.md) 预留表。
