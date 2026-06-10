# TBH CQ — Unity 工作流

**路径：** `C:\Users\19173\Desktop\TBH_CQ` · Unity **2022.3.30f1**

## 日常（3 步）

1. **Cursor 改代码**
2. **关 Unity** → 双击 **`BUILD.cmd`**
3. **`PLAY_DESKTOP.cmd`**（穿透）或 **`PLAY.cmd`**（窗口）

日志：`Build/TBH_CQ_last_run.txt`  
联测清单：[`docs/TEST_CHECKLIST.md`](docs/TEST_CHECKLIST.md)  
扩展指南：[`docs/CQ_EXTENSION.md`](docs/CQ_EXTENSION.md)

---

## 脚本速查

| 脚本 | 用途 |
|------|------|
| `BUILD.cmd` | 打包（需先关 Unity） |
| `PLAY_DESKTOP.cmd` | 全屏透明 + 穿透 |
| `PLAY.cmd` | 1280×720 普通窗口 |
| `OPEN_UNITY.cmd` | 打开 Editor |

---

## 基础版功能（Shell + 交互骨架）

- 桌面穿透 + 底栏 UI
- 地图横拖 / 滚轮 / 方向键
- 建筑大弹窗（2×2 槽位占位）
- 英雄小弹窗（底部按钮占位）
- 单位弹射拖拽 + 悬停描边
- 任务条 → 占位任务面板
- 右下角 HUD 金币占位
- 玩法 Service 空壳（`Assets/Scripts/Gameplay/`）

**玩法（Phase 1 已启用）：** 金币 + 建筑升级扣费 + PlayerPrefs 存档  
**仍占位：** 英雄战斗、任务领奖、成就

**玩法逻辑开关：** `Assets/Scripts/Gameplay/CqModules.cs`

---

## 架构

```
CqBootstrap (场景入口)
    └── CqRuntimeSetup → CqUiBuilder → CQ_Canvas
            ShellBootstrap + WinPassthrough
            MapPanController + CqPopupService
CqGameplayBootstrap → GameState / Building / Hero / Quest Service
```

不用在 Hierarchy 手摆 UI。
