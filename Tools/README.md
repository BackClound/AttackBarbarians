# Tools/ — 一次性迁移脚本

**本工程（`UnityBranch`）只运行在 Unity 6（6000.3 LTS）上，不运行在团结引擎 / Tuanjie Hub 上。**

本目录下的脚本只允许是**把团结引擎产物清洗回 Unity 格式**的单向工具。
任何会往 `Assets/` 里写入团结引擎痕迹的脚本一律禁止存在：

- `%TAG !u! tag:yousandi.cn,2023:` —— 团结的 YAML 命名空间，Unity 6 不认识
- 非 16 进制（base64 形式）的 `.meta` guid —— **只能在 Tuanjie 里还原真值，绝不允许随机重生成**

## 现存文件

| 文件 | 性质 | 说明 |
|---|---|---|
| `fix_tuanjie_meta.py` | 一次性，**已完成** | 单向清洗器：base64 guid 按 `GuidDump.tsv` 还原真值、截断 meta 从 `--base` 恢复、目录补 meta、`yousandi` → `unity3d.com`。默认 dry-run，`--apply` 才写盘，`--trust-dump` 需显式授权。**不会反向产生团结文件。** |
| `TuanjieGuidDump.cs` | 只读导出器，**必须在 Tuanjie 侧运行** | 用于生成 `GuidDump.tsv`（路径 → guid 对照表）。不在 `Assets/` 下，Unity 不会编译或导入它。仅当需要从团结再导一次 guid 表时使用。 |

## 已删除（勿恢复）

| 文件 | 删除原因 |
|---|---|
| `fix_unity_guids.py` | `main()` 无 dry-run、无 `--apply`、无 git-clean 检查，一跑无条件写盘；用 `secrets.token_hex(16)` **随机生成 guid**（违反上面的约束，不可恢复）；并把 `yousandi` TAG 硬编码在写盘模板里 |
| `generate_upgrade_tier_assets.py` | 与 Unity 菜单 `Attack Barbarians → Config → Create Default Upgrade Assets` 生成同一批资产，但会写入 `yousandi` TAG，且缺 `.meta` 时随机生成 guid。**权威入口是上述 C# 菜单，不是脚本。** |

## 纪律

1. 生成/重建配置资产一律走 `Assets/Editor/Config/*ConfigBootstrapMenu.cs` 的 Unity 菜单，不走脚本。
2. 移动资产只用 `AssetDatabase.MoveAsset`；删除 `.cs` 必须连同其 `.meta` 一起删。
3. `GuidDump.tsv` 是团结侧唯一的路径 → guid 对照表，**删了无法重生成**，改动前先备份。
