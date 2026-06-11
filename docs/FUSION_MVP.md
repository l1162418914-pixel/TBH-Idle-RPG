# Camp × Map 融合 — MVP 边界与阶段门禁

> **定案（2026-06-05）**：**番茄主入口 + 自动陪跑**；默认 **7:3 Quiet**；远征 **启动即跑**、番茄中 **静默累计**。详见 **[DECISIONS.md](DECISIONS.md)**。  
> **产品句：** 设好番茄钟，营火与远征在底栏自动陪跑，上方是你的桌面。  
> **结构：** 一条 StageBand、CampSegment | MapSegment、一套存档；点左/点右换 **比例 + 打扰预算 + 音频**，不是两个游戏拼贴。  
> **关联：** [CQ_SCOPE.md](CQ_SCOPE.md) · [DESIGN_VISION.md](DESIGN_VISION.md) · [参考栈见下](#参考栈) · 代码 `Assets/Scripts/Presentation/`

---

## 为什么要写这份文档

「左陪伴 Lofi + 右接战 + Melvor 深度 + 桌面壳」**可以同时成立**，但 v1 若四项全开，容易变成 **两个半吊子**。

原则：

1. **结构一次做对**（REEL-1a、Presentation 总线）— 少结构债  
2. **内容分阶段灌** — 左右深度 **轮流做深**，不并行爆 scope  
3. **融合靠 MVP 闭环验收** — 不是功能表越长越好  

---

## 脊柱 vs 深度口（v1 只动这些）

```
脊柱（必须先好）
├── 桌面穿透壳 + 底栏布局
├── REEL-1a：CampSegment | MapSegment（左营右图）
├── 点击分区 → 7:3 / 3:7 比例 lerp
├── Presentation：Quiet（左）| Normal（右）
└── 双轨音频 crossfade（Camp Lo-fi / Map 行军·接战）

深度口 A — 左 Companion（v1 各 3 条，见下）
深度口 B — 右 Expedition（v1 各 3 条，见下）

Phase 2+（不进融合 MVP）
├── Chill 式慢剧情 / 大量曲目 / 番茄钟
├── 完整 Melvor 多 skill 网
├── 提灯稳定、塔科夫格、Boss 追击、雾锁选图
└── 有声小说级羁绊系统
```

---

## 融合 MVP（验收标准）

**目标：** 证明「点左陪 / 点右战 / 战后回营」**是一个世界、两种呼吸**。

| # | 场景 | 通过标准 |
|---|------|----------|
| 1 | 点左，挂着 **10 分钟** | Lo-fi 主奏、营火/慢动效、金币 **极慢** 涨、**零** 惊吓弹窗/stinger |
| 2 | 点右 / 「战」，**开启挂机循环** | 出征→接战→养伤 **自动重复**；进军停滚、前后排可读 |
| 3 | 每波胜利 | **不** 弹 LargeLeft；左栏 Quiet 飘 +金；**不** 强制切回 Camp |
| 4 | 点左 | **停止挂机**；比例与音频 **≤8s** 回到 Camp 档（7:3 + Quiet） |
| 5 | 关 Presentation / 关远征挂机 | Camp 壳（建造、Hud、穿透）**仍完整可玩** |

**远征挂机 stub** 可开关（`CqModules.ExpeditionDemo`）；完整四态 `ExpeditionService` 留 Phase 5+。

---

## 左态 v1 — Companion 档（3 条）

对标：*Chill with You*、Melvor hub、Hero Town 底栏常开。

| # | 交付 | 说明 |
|---|------|------|
| L1 | **Camp Lo-fi bed + 1 种环境 stem**（营火/雨） | `IStageBandAudioPresentation`；Quiet 时 Map 轨 ≤0.05 |
| L2 | **共处表现** | 单位闲逛 + 营火/慢粒子；无强制点击 |
| L3 | **一条 Melvor 慢链** | 例：训练场 idle 8h 或离线慢产金；SaveLoad 可续 |

**左态硬规则（Quiet）：**

- 无 victory fanfare、无战斗 stem 满音量  
- Toast：**VisualFirst**（飘字优先，可无声）  
- Hud / 建造弹窗打开 → 锁 Camp ≥60% 宽  

---

## 右态 v1 — Expedition 档（3 条）

对标：*Almost a Hero* 停滚节奏、*King's Raid* 前后排可读性。

| # | 交付 | 说明 |
|---|------|------|
| R1 | **RunMarchLane stub** | 进军向右 / 返程向左；接战 scroll=0 |
| R2 | **CombatView stub** | 色块前后排 + 弹道占位；逻辑不接 StatResolver |
| R3 | **挂机循环** | 右栏/`战` 开：出征(≥8s)→接战(~7s)→养伤回撤(≥5s)→下一波；点左栏停 |

**右态规则（Normal）：**

- 接战可抬 Map 轨与 SFX；Camp 轨保留极低 ambient（0.1～0.15）  
- 仅 MapSegment 内接战，不盖住整个 Camp  

---

## 阶段门禁（每 Phase 结束四句）

有一条 **不过** → 停加内容，修脊柱，不进下一 Phase。

1. **左态连开 2 小时**，会不会烦？（Chill 标准）  
2. **右态挂机 10 分钟**，节奏是否看得懂、不赶？（Almost a Hero / 挂机标准）  
3. **挂机收益回左 Quiet 飘字**，像不像 **同一个营**？（融合标准）  
4. **关掉 expedition 挂机**，Camp 是否仍完整？（Scope 标准）  

---

## 推荐实施顺序

```
Phase 0  联测收尾（穿透 / Hud / 建造）— 见 TEST_CHECKLIST.md、BUILD_HUD_TEST.md
Phase 1  REEL-1a：CampSegment | MapSegment + IStageBandLayoutPresentation  ← [REEL-1a_WORK.md](REEL-1a_WORK.md)
Phase 2  Presentation 真生效：7:3 lerp + 双轨音频（CqModules.StageBandPresentation = true）
Phase 3  融合 MVP：L1–L3 + R1–R3 + 战后 Quiet 反馈 — 跑通上表验收
Phase 4  选一条线做深：
         · 偏伴侣用户 → 加深 L（更多 ambient / 慢剧情）
         · 偏远征用户 → 加深 R（chunk 池、里程）
Phase 5+ 稳定 / 背包 / 完整 TBH 循环 — 见 Git GAME_BIBLE
```

**不要 Phase 3 与 Phase 4 双线同时拉到 80%。** 一条 90%、一条 40% 优于两条 60%。

---

## 代码与开关

| 项 | 位置 |
|----|------|
| 模块开关 | `CqModules.StageBandPresentation`（默认 `false`，Phase 2 起 true 联调） |
| 点击上报 | `CqStripInput` → `StageBandPresentationService.NotifyClickAtScreen` |
| 总线 | `IStageBandPresentation` / `Changed` 事件 |
| 音频 | `IStageBandAudioPresentation`（替换 `StageBandAudioPresentationStub`） |
| 布局 | `IStageBandLayoutPresentation`（REEL-1a 订阅 `CampShare`） |
| 设置 | `SettingsService.AudioAttentionPreference`（Auto / PreferCamp / PreferMap） |

比例常量：`StageBandPresentationLayout`（Neutral 5:5，Focus 7:3，clamp 3:7～7:3）。

---

## 参考栈（按层，不必 v1 全做）

| 层 | 参考 | 学什么 |
|----|------|--------|
| 桌面壳 | Hero Town、Rusty's Retirement | 底栏高度、常开、占屏克制 |
| 左 Companion | **Chill with You**、Melvor Idle | Lo-fi+环境音、慢解锁、少打扰 |
| 右接战 | Almost a Hero、King's Raid | 停滚、前后排、自动技能可读 |
| 空间 | Kingdom: Two Crowns、chunk 模板池 | 左营右深、块边界 |
| 压力/货（后期） | Darkest Dungeon、Backpack Hero | 稳定、格子 — Phase 5+ |

**反例（v1 不抄）：** AFK Arena 切屏战、Idle Slayer 跑酷、银河足球队消块、Mighty Quest room dungeon。

---

## 融合的产品特色（对外）

> **同一座营，两种陪伴** — 专注时 Lo-fi 与空闲时接战，只占屏幕一条；点一下，换重心。

特色来自 **切换是否顺、世界是否一个**，不来自 v1 功能表长度。

---

## 修订

| 日期 | 说明 |
|------|------|
| 2026-06-09 | 初版：融合 MVP、左右 v1 各 3 条、阶段门禁、与 Presentation 接口对齐 |
