# REEL-1a 工作文档 — CampSegment | MapSegment

> **目标：** StageBand 拆 **左营 | 右图**，建造/Hud/单位仍在左栏完整可用。  
> **关联：** [FUSION_MVP.md](FUSION_MVP.md) Phase 1 · [CQ_SCOPE.md](CQ_SCOPE.md)

---

## 交付定义

| 项 | 标准 |
|----|------|
| UI 树 | `StageBand → CampSegment \| MapSegment` |
| 左栏 | 建筑/单位/建造/MapPan（Camp 宽 1280） |
| 右栏 | 占位远征带 + `MapSegmentScrollController`（宽 2400） |
| 比例 | 默认 5:5，`StageBandLayoutPresenter` 驱动 anchor |
| 点击分区 | `StageBandClickZoneResolver` 读 segment Rect |
| 模块 | `CqModules.Reel1a = true` |

**本阶段不做：** 7:3 lerp、双轨 BGM、接战 demo、chunk 池。

---

## UI 树（Reel1a 开）

```
StageBand
├── CampSegment                 ← anchor 0 … campShare
│   └── CampMapLayer            RectMask2D + MapPanController
│       └── CampContent         宽 ShellLayout.CampContentWidth (1280)
└── MapSegment                  ← anchor campShare … 1
    └── MapSegmentLayer         RectMask2D + MapSegmentScrollController
        └── MapExpeditionContent  宽 ShellLayout.MapSegmentContentWidth (2400)
```

**兼容别名：** `MapLayer` = `CampMapLayer`，`MapContent` = `CampContent`（现有建造/弹窗代码少改）。

---

## 文件清单

| 状态 | 文件 | 动作 |
|------|------|------|
| ✅ | `ShellLayout.cs` | `CampContentWidth` / `MapSegmentContentWidth` |
| ✅ | `CqModules.cs` | `Reel1a` |
| ✅ | `StageBandLayoutPresenter.cs` | `IStageBandLayoutPresentation` |
| ✅ | `MapSegmentScrollController.cs` | 右栏 scroll |
| ✅ | `CqUiBuilder.cs` | 拆栏建树 |
| ✅ | `ShellBootstrap.cs` | Bind + Layout 不 StretchFill 整栏 |
| ✅ | `CqCampMapLayout.cs` | 静态建筑坐标收进 Camp |
| ✅ | `CqBuildSession.cs` | 静态占格坐标 |
| ✅ | `StageBandClickZoneResolver.cs` | segment 命中 |
| ✅ | `MapPanController.cs` | pan 区 = Camp viewport |
| ✅ | `CqPickable.cs` | `CampContent` 父节点识别 |
| 🔲 | Phase 1 验收 | 见下方 checklist |

---

## 静态布局（Camp 1280）

| 实体 | X（中心锚） |
|------|-------------|
| Building_A 铁匠 | 120 |
| Building_B 训练 | 480 |
| Building_C 仓库 | 840 |
| Unit_1 | 320 |
| Unit_2 | 640 |
| Unit_3 | 200 |

---

## Phase 1 验收

- [ ] 左栏：点建筑、建造放置、单位拖拽、Hud 聚焦仍可用  
- [ ] 左栏：滚轮/拖动能 pan Camp（内容宽 > 视口时）  
- [ ] 右栏：滚轮/拖动能 pan 占位远征带  
- [ ] 穿透：条内 pick / 条外穿透正常  
- [ ] 重启：建造存档仍还原（grid 相对 Camp）  
- [ ] `Reel1a = false` 时仍走旧单栏（若保留分支）

---

## Phase 2 — Presentation（✅ 已实现）

| 项 | 说明 |
|----|------|
| 开关 | `CqModules.StageBandPresentation = true` |
| 点击左 | 7:3 lerp ~0.38s，`Quiet` |
| 点击右 | 3:7 lerp，`Normal` |
| 建造/建造面板 | `TargetCampShare ≥ 0.6` |
| 音频 | `StageBandAudioPresentation` 双轨音量 crossfade |
| 可选 BGM | `Resources/Presentation/camp_loop`、`map_loop` |

### Phase 2 验收

- [ ] 点左栏：Camp 渐宽到 ~70%，日志 `[Presentation] click=Camp`
- [ ] 点右栏：Map 渐宽，Camp 缩到 ~30%
- [ ] 点 Hud：比例不变
- [ ] 开「建」面板：Camp 不低于 60%
- [ ] 放入 `camp_loop`/`map_loop` 后可听 crossfade（无 clip 时仅音量逻辑）

---

## 后续 PR

| PR | 内容 |
|----|------|
| PR4 | `ExpeditionService` + Combat/March stub + Quiet 战后反馈 |

---

## 修订

| 日期 | 说明 |
|------|------|
| 2026-06-09 | 初版 + Phase 1 实现启动 |
