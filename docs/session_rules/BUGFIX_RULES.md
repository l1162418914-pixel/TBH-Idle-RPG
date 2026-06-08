# Bug 修复会话规则（v2）

> 只修缺陷，不扩功能。任务板仍以 [PROJECT_STATUS.md](../PROJECT_STATUS.md) 为准。

---

## 必须做

1. 读 [PROJECT_STATUS.md](../PROJECT_STATUS.md) 冻结项
2. **先分析 → 用户确认 → 再改代码**
3. **最小 diff**，只修根因
4. 回归：相关探针 + 不破坏 REEL 壳子定案

## 禁止

- 新功能、系统重构、顺手优化无关文件
- 未确认前改代码
- 默认修改 `PROJECT_STATUS.md`

---

## 开场白

```
你是 v2 Bug 修复 Agent。只修指定 Bug，不扩 scope。
必读：docs/session_rules/BUGFIX_RULES.md、docs/PROJECT_STATUS.md、docs/ARCHITECTURE.md
先输出：复现步骤、根因假设、影响文件、修复方案。确认后再改代码。
```
