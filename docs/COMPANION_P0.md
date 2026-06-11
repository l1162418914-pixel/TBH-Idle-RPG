# 桌面营火伴侣 · v1 主交付与差评排查

> **定案**：v1 **主要做下面 10 条**（Steam 高频好评点）；每条对照差评雷区做 **风险排查**。  
> **产品细节**：[DECISIONS.md](DECISIONS.md)（番茄主入口、自动远征、图纸等）  
> **关联**：[DESIGN_VISION.md](DESIGN_VISION.md) · [STEAM_COMPANION_INSIGHTS.md](STEAM_COMPANION_INSIGHTS.md) · [TEST_CHECKLIST.md](TEST_CHECKLIST.md)

---

## 总原则

```
先让壳可信（差评 A 类）→ 再让 Quiet 成立（好评 2/3/4）→ 再补慢链与可调（好评 5/6）
```

**工作顺序**：按表中 **ID P1～P10** 的「优先级」列；**R** 列为必须过的差评排查项。

---

## v1 主交付（10 条）+ 差评风险排查

| ID | 高频好评 · 我们要做什么 | 优先级 | 现网（2026-06-05） | 差评雷区（Steam 多数在骂） | 我们可能出的问题 | 排查 / 验收 |
|----|-------------------------|--------|-------------------|---------------------------|------------------|-------------|
| **P1** | **不挡工作**：条外穿透、条内可点；将来可缩条 | **P0** | `WinPassthrough` + `ShellBootstrap` 在；用户反馈天空未穿、条内偶发异常 | 点穿/点不进；黑条挡屏；失焦无法再点；其它窗盖不住条 | `StageTopY` 与 DPI 错位；`WS_EX_TRANSPARENT` 与 Unity 射线冲突；拖出时 `SetCaptureAll` 未释放 | **R1** `TEST_CHECKLIST` 1.1–1.2、4.4；条外点桌面图标；条内建筑/单位/HUD；Esc 链。日志看 `hwnd`/`stage_top_y` |
| **P2** | **不抢注意力**：7:3 Quiet；番茄中远征静默累计 | **P0** | 见 DECISIONS D-20～D-22；现网仍有启动 Toast、默认 Neutral | 太吵/太瘾；弹窗逼盯 | 启动 Toast；番茄中弹出远征结算；Map 轨过响 | **R2** 番茄进行中无 LargeLeft/号角；Map ≤0.05；奖励休息末 flush |
| **P3** | **可爱 + chill 音画**：营火 Lo-fi；Quiet 时 Map 几乎静音 | **P1** | `CampAmbience`、`MusicPlayerUi` 开；音频多为 Stub | 音乐太响；实时渲染吃电（Chill 差评） | 双轨未真接音频仍 log 吵；粒子/GPU 常开无低功耗 | **R3** 设置可关 BGM/SFX；营火可 **静态帧** 降级（预留）。30min 写文档体感不烦 |
| **P4** | **零学习成本**：启动直接进营火，无 PREPARE 挡路 | **P0** | `CqBootstrap` 直进 CQ 壳；无四态 PREPARE 页 | 教程过长；第一屏不知道点哪 | Hud 钮过多；建造模式默认开；任务条逼定计划 | **R4** 冷启动：见营火+闲逛，**无强制弹窗**；首次 Hint 仅一次且可关 |
| **P5** | **挂机也能长**：番茄链+自动升级+远征后台 | **P1** | `CampTaskQueue`、`IdleSlowChain`；升级驱动待接 D-34 | 打卡上班（Rusty 冬更） | 休息后还要手点继续（与 D-15 冲突） | **R5** 默认 Idle 不逼定计划；休息完 **自动下一番茄**；升级 A+B+D 自动 |
| **P6** | **可调认真程度**：音频沉浸+习惯微调 | **P1** | `StageBandPresentation`；音频低开→沉浸（DECISIONS D-41） | Focus 名存实亡 | 音量不学习；远征抢番茄 | **R6** 启动 7:3 Camp；沉浸模式恢复常用音量；习惯微调可关 |
| **P7** | **多屏 / DPI / 可选置顶** | **P1** | `WinWorkArea` 有 Monitor API；**无**选屏 UI、无 AlwaysOnTop 设置 | 副屏掉刷新率；缩放错位点击 | 多屏 `StageTopY` 错误；透明窗在副屏 DWM 更卡 | **R7** 主屏+副屏各跑 1.2；125%/150% DPI 各跑 1.2；记录 `TBH_CQ_last_run.txt` |
| **P8** | **老本也能跑**：透明窗/DWM 不拖垮整机 | **P0** | 未系统测 DWM；全屏透明 Unity | **整机像 30fps**；DWM 20% CPU；笔记本续航崩 | 每帧 `SetWindowLong` + 全屏透明合成；无帧率上限；Chill 式全 GPU 营火 | **R8** 开伴侣 30min 写文档：任务管理器看 DWM/游戏 CPU；目标 DWM 无明显飙升。必要时 **物理底条窗** 降级（CQ-U-9） |
| **P9** | **持续 QoL**：v1 先打透壳再堆内容 | **流程** | 建造/Hud/布局档已有 | 早期砍功能；更新变 grind | scope  creep 做远征深度；壳未验收就加 Fusion | **R9** Phase 0 勾完 `TEST_CHECKLIST` 再开新玩法；CHANGELOG 只写壳/QoL |
| **P10** | **陪伴工作流**：番茄主入口+营地自动动画 | **P1** | `CampTaskSessionService`；收获=休息(D-13) | 番茄变上班；比 crack 上瘾 | 收获流程不清晰；动画与钟不同步 | **R10** 设钟→自动动画→收获→休息5min→自动下一项；远期拖延检测 |

---

## 差评分类 · 对照排查表（必扫）

上线前按 **A → B → C** 顺序扫；A 不过不修玩法。

### A. 技术壳（一票否决 · 最多差评）

| 编号 | 差评现象 | 我们相关模块 | 是否已验收 | 处理 |
|------|----------|--------------|------------|------|
| A1 | 条外点不进桌面 | `WinPassthrough.cs` | ❌ 用户反馈 | P1 / CQ-U-4 |
| A2 | 条内点穿或点不动 | `ShellBootstrap` block rects、`CqStripInput` | 🟡 条内部分可点 | 校准 footprint；拖/popup 时 capture 释放 |
| A3 | 拖出单位消失 | `CqShellController.AttachOwnerToOverlay` | ❌ 用户反馈 | CQ-U-6 |
| A4 | 失焦后无法再操作 | Unity 焦点 + 透明窗 | 未测 | R1：浏览器 ↔ 游戏切换 20 次无需重启 |
| A5 | 全桌面卡顿 / DWM | 透明全屏 + 无 cap | 未测 | P8 / R8；备选底条窗 |
| A6 | 多屏刷新率异常 | 窗口在副屏 | 未测 | P7 / R7 |
| A7 | 加载时切 app 黑屏透明坏 | 启动顺序 | 未测 | 启动时勿切屏；`PLAY_DESKTOP` 说明 |

### B. 打扰与节奏（违背伴侣）

| 编号 | 差评现象 | 我们相关模块 | 风险 | 处理 |
|------|----------|--------------|------|------|
| B1 | 启动就吵 | `ExpeditionService.Start` Toast | **有** | 改 Hint 为一次静音或设置关闭 |
| B2 | 右图默认挂机 | `ExpeditionDemo` + Presentation | 低（需点战） | 确认 `RunLoopActive` 默认 false |
| B3 | 定时逼上线 | `CampTaskQueue` 倒计时 | **中** | 默认 Idle；时长用户自定；无惩罚 |
| B4 | 胜利大窗 | `NotificationService` / 弹窗 | 低 | Quiet 仅 `VisualFirst` 飘字 |
| B5 | 建造误放不能撤 | `CampPlacementService` | 待查 | P10：支持拆除/移动（Rusty 差评点） |
| B6 | 太成瘾 | 弹射 +5、频繁 toast | 中 | 降频；Quiet 关弹射金提示或极弱 |

### C. 预期错位（商店页可解）

| 编号 | 差评现象 | 我们策略 |
|------|----------|----------|
| C1 | 3 天没内容 | 商店写清 **伴侣** 非主游；靠慢链不是机制爆炸 |
| C2 | 玩法太浅 | v1 接受；用营火+建造+慢链 |
| C3 | 碎 DLC / 砍功能 | v1 不做 |

---

## 代码开关 · 与 P 条对齐（联调建议）

| 目标 | 建议开关 / 行为 |
|------|-----------------|
| 纯 Quiet 伴侣联调 | `ExpeditionDemo = false`（Camp 壳仍完整） |
| 含委托演示 | `ExpeditionDemo = true`，但 **默认不** `StartRunLoop` |
| 番茄任务可选 | `CampTaskQueue = true`，存档 phase=Idle 为默认 |
| 慢链 | `IdleSlowChain = true` |
| Presentation | `StageBandPresentation = true`，启动 focus 宜 **Camp** 非仅 Neutral（待改默认值） |

**待改项（对齐 [DECISIONS.md](DECISIONS.md)）**

1. 启动 **7:3 Camp + Quiet**；远征 **自动跑**（现 `Neutral`、需点战 Toast）  
2. 番茄中远征奖励 **静默队列**，休息/番茄末 flush  
3. `CampTaskSessionService` 新档 `Idle`；休息完 **自动下一番茄**  
4. 穿透 **间隙可穿**，block 不铺整条地面  
5. 图纸默认布局 + 升级 A+B+D 自动（待实现）

---

## 联测扩展（挂到 TEST_CHECKLIST）

在 [TEST_CHECKLIST.md](TEST_CHECKLIST.md) 基础上，伴侣 P0 追加：

| # | 操作 | 预期 |
|---|------|------|
| 7.1 | `PLAY_DESKTOP` 启动后 10min 不操作 | 无 LargeLeft；无战斗音效；无循环弹窗 |
| 7.2 | 点浏览器 5min 再点回铁匠铺 | 无需重启；建筑弹窗正常 |
| 7.3 | 任务管理器 30min | DWM CPU 无异常持续尖峰 |
| 7.4 | 副屏 + 125% DPI 重复 1.1–1.2 | 穿透与 block 仍正确 |
| 7.5 | 训练场慢训 → 关游戏 → 次日开 | 金币/进度续上（P5） |
| 7.6 | 点 Camp 区 | 远征停；比例回 7:3；≤8s（P6） |

---

## 与任务板映射

| P 条 | CQ 任务 / 文件 |
|------|----------------|
| P1、P8 | CQ-U-4 `WinPassthrough`、CQ-U-9 壳路线 |
| P1 | CQ-U-6 `CqShellController` |
| P2、P6 | `StageBandPresentationService`、`ExpeditionService` |
| P3 | `CampAmbience`、`StageBandAudioPresentationStub` → 真音频 |
| P4 | `CqBootstrap`、`CqUiBuilder` |
| P5 | `IdleChainService`、`GameSaveService` |
| P7 | `WinWorkArea`、设置页（待做选屏/置顶） |
| P10 | `CampTaskSessionService`、`CqHeroWander`、建造拆除 |

---

## 修订

| 日期 | 说明 |
|------|------|
| 2026-06-05 | 初版：10 条主交付 + 差评 A/B/C 排查 + 联测扩展 |
