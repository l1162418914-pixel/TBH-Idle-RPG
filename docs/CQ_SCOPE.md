# CQ 功能范围 · 与 TBH 主玩法边界

> **定案（2026-06-05）**：v2 Unity **桌面营火伴侣**；**番茄钟主入口**，营地/远征自动陪跑。定案见 **[DECISIONS.md](DECISIONS.md)** · 总思路 **[DESIGN_VISION.md](DESIGN_VISION.md)**。  
> **当前目标**：做完 **《英雄之城》式桌面伴侣 / 大营底栏** 的 CQ 交互；  
> **不做**：KTC 跑图、提灯稳定、塔科夫背包、自动战斗、WORLD-REEL 卷轴出征。  
> 后者只留 **Service / 模块开关 / 空方法**，以后 TBH 主玩法再接。

---

## CQ 范围内 — 做完即可

对标 CQ / Hero Town **底栏壳 + 营地操作**，不是完整 TBH 远征。

| # | 功能 | 说明 | 状态 |
|---|------|------|------|
| 1 | **桌面穿透壳** | 全屏透明，条外点穿，条内 block 捕获 | 🟡 **架构在** · 用户反馈天空未穿透（须 `--desktop`） |
| 2 | **底栏布局** | 天空带 + 城镇条 + StageBand | ✅ |
| 3 | **地图横拖 / 滚轮** | 营地 Content 左右浏览 | ✅ |
| 4 | **建筑点击弹窗** | LargeLeft：槽位 + 正文 + 升级钮 | ✅ |
| 5 | **单位点击弹窗** | SmallRight：正文 + 底部按钮 | ✅ |
| 6 | **单位交互** | 短按弹窗；**上拖**拉出到桌面；**下拖**弹射；**横拖**地面移动 | 🟡 **底条交互 ✅** · **上拖色块丢失待修** |
| 7 | **英雄城镇闲逛** | 出生点附近慢走；屋顶上不走 | ✅ |
| 8 | **悬停描边** | 建筑 / 单位白框 | ✅ |
| 9 | **弹窗跟随 / 拖拽 / Esc** | 锚点定位、条内 clamp、关闭链 | ✅ |
| 10 | **任务条 QuestHud** | 点击 → 占位任务面板 | ✅ |
| 11 | **HudDock 资源角** | 右下金币条（CQ 角标位） | ✅ 占位 |
| 12 | **HudDock 菜单钮** | 地图 / 背包 / 设置 → 占位面板 | ✅ |
| 13 | **正式美术** | 建筑 / 单位 / 背景图 | 🔲 占位色块即可 |

**联测清单：** [`TEST_CHECKLIST.md`](TEST_CHECKLIST.md)

---

## CQ 内可选演示（轻量，非 TBH 主循环）

已接好、可当作「大营里点建筑有反馈」的 **Demo**，不是远征玩法：

- 金币显示 + 升级扣费 + PlayerPrefs（`CqModules.GameState/Buildings/SaveLoad`）
- 弹射落地 +5 金（测 HUD 刷新）
- 英雄城镇闲逛（`CqModules.HeroWander` + `CqHeroWander`）：仅 BASE 表现层；出征/战斗仍走 `HeroService` / 将来 `ExpeditionService`

若只要纯 CQ 壳、不要数值：**把 `CqModules` 里这三项改回 `false`** 即可，接口仍在。

---

## 明确不做 · 只留接口

来自 Git `GAME_BIBLE` / `WORLD-REEL`，**本 Unity CQ 项目不实现**：

| 领域 | 预留位置 | 说明 |
|------|----------|------|
| **KTC 跑图 / 里程** | 无节点；将来 `WorldReelService` | 版图推进、分块换屏、雾锁选图 |
| **CQ 接战 / 自动战斗** | `HeroService.Update`、`CqModules.Combat` | 停滚接战、CombatSlice |
| **提灯压力 / 稳定** | 将来 `StabilityService` | 强制撤、稳定条 |
| **塔科夫网格 / 撤离** | 将来 `InventoryService` | 安全箱、外露、返程掉货 |
| **远征四态** | 将来 `ExpeditionService` | BASE→PREPARE→RUNNING→RESULT |
| **双半组编组** | 将来 `FormationService` | A/B 4+2、养伤锁 |
| **Boss 追击 / 返程** | 将来 `RetreatService` | — |
| **任务 / 成就领奖** | `QuestService.OpenPanel` | 现为 Stub 面板 |
| **PvP / 果园 / 技能树** | `CqModules` 各位 | 默认 false |

**原则：** Shell 层（`CqUiBuilder`、穿透、弹窗）不出现「里程 / 稳定 / 网格格数」等业务字段；业务只进 `Gameplay/*Service`。

---

## 预留接口速查

```
CqModules.cs              → 模块总开关
CqGameplayBootstrap       → Service 单例创建
GameStateService          → 金币、任务进度文案
BuildingService           → OnBuildingPopupOpened / TryUpgrade / OnSlotClicked
HeroService               → OnHeroPopupOpened / OnFooterAction / Update(Combat)
QuestService              → OpenPanel
BuildingDef / HeroDef     → 配置表
BuildingCatalog           → 内置表（可换 SO）
CqPopupService.SetBodyText → Service 改弹窗文案
CqPickable.ContentId      → 实体 id
```

---

## 与 Git 第一版（TBH v2）的关系

| Git 文档方向 | 本项目 |
|--------------|--------|
| GAME_BIBLE 全套远征 | **不做**；接口预留 |
| WORLD-REEL 卷轴出征 | **不做** |
| CQ 底栏 + 营地点击 + 弹窗 | **正在做** ← 当前 |

---

## 当前阻塞（Unity · 2026-06-05）

| 项 | 状态 |
|----|------|
| 底条点击（建筑/单位/HUD） | ✅ |
| 天空穿透桌面 | ❌ 用户反馈 |
| 上拖单位色块可见 | ❌ 用户反馈 |
| 建造/Hud/布局档 | ✅ 代码在，联测待勾 |

**进度总览**：[PROJECT_STATUS_CQ.md](PROJECT_STATUS_CQ.md)  
**壳层日志**：[WORKLOG_2026-06-05_unity_shell.md](WORKLOG_2026-06-05_unity_shell.md)

---

## 下一步（仍属 CQ 范围）

1. **与用户定壳层路线**（全屏 `WS_EX_TRANSPARENT` vs 物理底条小窗）
2. 收口 **穿透 + 上拖可见**（`WinPassthrough.cs` + `CqShellController.cs`）
3. 联测 `TEST_CHECKLIST.md`（建筑间穿透、布局存档、弹射回归）
4. Camp×Map 融合 MVP（[FUSION_MVP.md](FUSION_MVP.md)）— 壳层验收后再加深

**Camp × Map 融合边界（左 Lofi / 右接战、MVP 验收）：** [`FUSION_MVP.md`](FUSION_MVP.md)

其余等 TBH 主工程接 `ExpeditionService` 等再开。
