# TBH CQ — Unity 工作流

**唯一工程目录：** `C:\Users\19173\Desktop\TBH_Idle_RPG_v2` · Unity **2022.3.30f1**

## 日常

| 方式 | 说明 |
|------|------|
| **`START.vbs`** / **`一键进入.vbs`** | **推荐**：双击即玩，无黑窗 |
| `START.cmd` / `一键进入.cmd` | 同上（控制台一行提示） |
| `BUILD.cmd` | 改代码后重新打包（需先关 Unity） |
| `PLAY_DESKTOP.cmd` | 桌面穿透 + 结束后显示日志 |
| `PLAY.cmd` | 1280×720 普通窗口 |

日志：`Build/TBH_CQ_last_run.txt`  
**产品定案（Q&A）**：[`docs/DECISIONS.md`](docs/DECISIONS.md)  
**游戏思路**：[`docs/DESIGN_VISION.md`](docs/DESIGN_VISION.md)  
**v1 十条 + 差评排查**：[`docs/COMPANION_P0.md`](docs/COMPANION_P0.md)  
**Steam 口碑背景**：[`docs/STEAM_COMPANION_INSIGHTS.md`](docs/STEAM_COMPANION_INSIGHTS.md)  
任务进度：[`docs/PROJECT_STATUS_CQ.md`](docs/PROJECT_STATUS_CQ.md)  
联测清单：[`docs/TEST_CHECKLIST.md`](docs/TEST_CHECKLIST.md)  
扩展指南：[`docs/CQ_EXTENSION.md`](docs/CQ_EXTENSION.md)  
Godot 旧对照（不维护）：[`legacy/godot/`](legacy/godot/)

---

## 脚本速查

| 脚本 | 用途 |
|------|------|
| **`一键进入.vbs`** | **一键进游戏**（桌面穿透，无黑窗） |
| `一键进入.cmd` | 一键进游戏（带提示） |
| `BUILD.cmd` | 打包（需先关 Unity） |
| `PLAY_DESKTOP.cmd` | 工作区全屏 + 桌面穿透（`--desktop`） |
| `PLAY.cmd` | 1280×720 普通窗口 |
| `OPEN_UNITY.cmd` | Unity Hub 打开本工程 |
| `KILL_UNITY.cmd` | 结束 Unity 进程 |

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
