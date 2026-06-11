# 建造 ↔ Hud 联测清单

启动：`BUILD.cmd` → `START.cmd`（或 `PLAY_DESKTOP.cmd`）  
日志：`Build/TBH_CQ_last_run.txt`

---

## A. Hud → 建造面板

| # | 操作 | 预期 | 日志 |
|---|------|------|------|
| A1 | 点 Hud **「建」** | 右侧弹出「建造」面板（在 Hud 上方） | `[Build] panel open` |
| A2 | 再点 **「建」** | 面板关闭 | `[Build] closed` |
| A3 | 打开面板后点 **×** 或 **Esc** | 面板关闭 | `[Build] closed` |
| A4 | 打开面板后点面板外地图 | 面板关闭 | `[Build] closed` |
| A5 | 金币不足时 | 对应行文字变红（可先花光金测） | — |

---

## B. 选类型 → 放置预览

| # | 操作 | 预期 | 日志 |
|---|------|------|------|
| B1 | 点「帐篷 · 200 金」 | 半透明建筑跟随鼠标；脚下绿/红占格 | `[Build] select tent ...` |
| B2 | 移到静态建筑上 | 占格变红，左键无效 | — |
| B3 | 移到空地 | 占格变绿 | — |
| B4 | **右键** 或 **Esc** | 取消预览，回到面板列表 | — |
| B5 | 打开面板时拖地图 | 地图**不应**横拖（建造模式锁定） | — |

---

## C. 放置 → 扣费 → 存档

| # | 操作 | 预期 | 日志 |
|---|------|------|------|
| C1 | 绿格上 **左键** | 建筑落地；Hud 金币减少 | `[Build] placed tent @ grid=N` `[Gold] -200` |
| C2 | 连续放置多个 | 每次扣费；占格互斥生效 | `[CampPlacement] saved N placements` |
| C3 | **重启游戏** | 玩家放置的建筑仍在原格位 | `[CampPlacement] restored N/...` |
| C4 | 静态三建筑（铁匠/训练/仓库） | 重启后**不**写入布局档 | — |

---

## D. Hud 其它钮 ↔ 建筑（建造应让路）

| # | 操作 | 预期 | 日志 |
|---|------|------|------|
| D1 | 建造中点 **「图」** | 关闭建造；地图滚到训练场；弹窗打开 | `[CampFocus] training @ mapX=...` |
| D2 | 点 **「包」** | 滚到仓库 + 弹窗 | `[CampFocus] warehouse ...` |
| D3 | 点 **「设」** | 滚到铁匠铺 + 弹窗 | `[CampFocus] blacksmith ...` |
| D4 | 再点 **同一 Hud 钮** | 关闭当前窗口（CQ toggle） | `[HudDock] toggle close ...` |
| D5 | 放置模式下点 **「建」** | 全部关闭 | `[Build] closed` |

---

## E. 穿透 / 交互互斥

| # | 操作 | 预期 |
|---|------|------|
| E1 | 建造面板打开 | 面板区域可点；底栏建筑间空地仍可点穿桌面 |
| E2 | 放置预览中 | 左键只放置；不触发建筑/单位弹窗 |
| E3 | 关闭建造后 | 点建筑/单位/横拖/弹射恢复正常 |

---

## F. 快速回归（5 分钟）

1. `建` → 帐篷 → 放 1 个 → 看金币  
2. `图` → 训练场弹窗 → Esc 关  
3. 重启 → 帐篷还在  
4. 单位短按弹窗 + 横拖仍正常  

---

## 常见问题

**面板位置不对 / 不在 Hud 上方**  
→ 确认 exe 是今天编译；日志含 `hud dock bottom=...`

**点「建」无反应**  
→ 查日志是否有 `[HudDock] menu Build`；确认 `CqModules.BuildingPlacement = true`

**放置后重启消失**  
→ 查 `[CampPlacement] saved`；确认 `CqModules.SaveLoad = true`

**清除布局存档（调试）**  
→ 删 PlayerPrefs 键 `cq_camp_layout_v1` 或运行后查 `CampPlacementService.ClearSave()`
