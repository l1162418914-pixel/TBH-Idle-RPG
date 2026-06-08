# 项目状态 · v2（PROJECT_STATUS）

> 最后更新：2026-06-09 · **TBH Idle RPG v2** 脚手架  
> 定案：[design-world-reel-CTO.md](design-world-reel-CTO.md)

---

## CTO 结论

| 维度 | 状态 |
|------|------|
| **仓库** | v2 新工程；legacy 归档 |
| **域逻辑** | 从 legacy 复制 `core/combat/run/data` |
| **壳子** | 🟡 脚手架：`CqShellRoot` + `WorldReelPlane` |
| **探针** | 待迁子集；全表未跑 |

---

## 当前唯一程序指针

| ID | 名称 | 状态 |
|----|------|------|
| **T-UI-REEL-1** | 单窗 StageBand + WorldReelPlane 接 GameManager 状态/选图 | 📋 **进行中** |

### REEL-1 验收

- [ ] Godot 打开 v2 无致命报错
- [ ] BASE：见 Camp 横滑 + 右侧 chunk0/雾锁
- [ ] 选图后雾锁消失、显示地图入口占位
- [ ] 单窗 1280×720；StageBand 贴底 ~300px

---

## 后续队列（勿并行）

| 顺序 | ID |
|------|-----|
| 2 | T-UI-REEL-2a 单 ChunkHost + far/near |
| 3 | T-UI-REEL-2b 双 Host 并行卷轴 |
| 4 | T-UI-REEL-2c 动态雾带 blend |
| 5 | T-UI-REEL-3 CombatSlice |
| 6 | T-UI-CQ-SHELL-2 HudDock |

---

## 铁律

见 legacy [ARCHITECTURE.md](ARCHITECTURE.md) · [TASK_PROTOCOL.md](TASK_PROTOCOL.md)。
