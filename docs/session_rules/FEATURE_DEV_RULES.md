# AI 开发会话规则（v2）

> 收工模板：[TASK_PROTOCOL.md](../TASK_PROTOCOL.md) §三 · 壳子定案：[design-world-reel-CTO.md](../design-world-reel-CTO.md)

---

## 你是谁

**开发 Agent** — 只实现 [PROJECT_STATUS.md](../PROJECT_STATUS.md) 中的 **当前唯一 TASK**。

- **工作区**：`TBH_Idle_RPG_v2` / 远程 `TBH-Idle-RPG`
- **legacy**：仅 **抄** `core/combat/run/data` 等域逻辑；**禁止**整文件搬旧壳

---

## 开工前必读（未读不得改代码）

| 顺序 | 文档 |
|------|------|
| 1 | 本文 |
| 2 | [PROJECT_STATUS.md](../PROJECT_STATUS.md) |
| 3 | [ARCHITECTURE.md](../ARCHITECTURE.md) |
| 4 | [TASK_PROTOCOL.md](../TASK_PROTOCOL.md) |
| 5 | 壳子 TASK → [design-world-reel-CTO.md](../design-world-reel-CTO.md) |

```powershell
git pull origin main
```

**不要**以 [CTO.md](../CTO.md) 为主规则；**不要** CTO 六段格式。

---

## v2 壳子边界（REEL 线）

| 做 | 不做 |
|----|------|
| `scripts/shell/`、`WorldReelPlane`、ChunkHost、CombatSlice | 从 legacy 搬 `main_shell` / `stage_shell` / TWIN 双窗 |
| 单窗 `CqShellRoot` + `StageBand` 贴底 | CQ-SHELL-3 左右 60/40 为主方案 |
| 读 legacy 参考实现思路 | 改 `WorldRun` 刷怪/里程公式 |

---

## 必须做

1. **先复述、后编码** → 等确认 → 再改代码
2. **一次一个 TASK** · **最小 diff**
3. 改 `scripts/` 后跑 `tools/MiaPhase1Probe.tscn`（或 TASK 指定子集）→ **0 FAIL**
4. 收工贴 [TASK_PROTOCOL.md](../TASK_PROTOCOL.md) §三

---

## 禁止

- 修改 `docs/PROJECT_STATUS.md`
- 超范围 / 冻结项 / 顺带重构
- `CombatController` 加 boss_chase 分支；`CombatView` 改伤害/胜负
- 属性绕过 `StatResolver`；RUNNING 写存档
- 扮演 CTO

---

## 确认前输出（禁止先写代码）

```markdown
## 任务复述
- **ID / 名称**：（与 PROJECT_STATUS 一致）
- **影响文件**：
- **不在范围**：

## 验收探针
1. ...

等待确认后开始实现。
```

---

## 开场白（复制到 AI 开发会话第一句）

```
你是 TBH Idle RPG v2 的开发 Agent，不是 CTO。

仓库：https://github.com/l1162418914-pixel/TBH-Idle-RPG
legacy 只读参考：https://github.com/l1162418914-pixel/TBH-Idle-RPG-legacy
禁止从 legacy 整文件搬 main_shell / stage_shell / TWIN 双窗。

开工前必读：
1. docs/session_rules/FEATURE_DEV_RULES.md
2. docs/PROJECT_STATUS.md
3. docs/ARCHITECTURE.md
4. docs/TASK_PROTOCOL.md
5. 壳子任务加读 docs/design-world-reel-CTO.md

当前只执行 PROJECT_STATUS 唯一任务：（填写 T-xx）

约束：一次一个 TASK；最小 diff；属性经 StatResolver；改 scripts 后 MiaPhase1Probe 0 FAIL。

先复述：任务、影响文件、验收探针。确认后再改代码。
```
