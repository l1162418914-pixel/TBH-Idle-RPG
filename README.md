# TBH Idle RPG · v2（主开发）

> **Legacy 参考仓**：[TBH-Idle-RPG-legacy](https://github.com/l1162418914-pixel/TBH-Idle-RPG-legacy)（归档标签 `archive/pre-world-reel`）  
> **产品定案**：[docs/design-world-reel-CTO.md](docs/design-world-reel-CTO.md)  
> **迁移手册**：[docs/V2_REPO_MIGRATION.md](docs/V2_REPO_MIGRATION.md)

Godot **4.2+** · 从域逻辑取经 legacy，**壳子按 WORLD-REEL 重写**。

## 运行

1. Godot 打开本目录 `project.godot`。
2. 当前入口：`scenes/CharacterCreate.tscn`（存档/创角后切 `scenes/main.tscn` 待接）。
3. v2 主壳：`scripts/shell/cq_shell_root.gd` + `WorldReelPlane`。

## AI 会话规则

| 角色 | 文档（文末有开场白） | Cursor 启用 |
|------|----------------------|-------------|
| **AI CTO** | [docs/session_rules/PM_RULES.md](docs/session_rules/PM_RULES.md) | `@cto-pm` 或 Rules 里选 `cto-pm` |
| **AI 开发** | [docs/session_rules/FEATURE_DEV_RULES.md](docs/session_rules/FEATURE_DEV_RULES.md) | `@feature-dev` |
| 全员基线 | — | `project-baseline`（默认 alwaysApply） |

索引：[docs/session_rules/README.md](docs/session_rules/README.md)

## 当前指针

见 [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) — **T-UI-REEL-1**。

## 远程

```text
origin → https://github.com/l1162418914-pixel/TBH-Idle-RPG.git
```

（GitHub 建仓后 `git push -u origin main`）
