# 程序集分阶段迁移（asmdef）

> 对应 `architecture_design.md` §6.1 · 阶段 6 工作流项
> **实测状态更新：2026-12-21（`UnityBranch`）** —— 本文的"目标结构"仍然成立，但原来的阶段表被静态依赖分析证伪了：按原表点 `Apply Phase N` 一定编译失败。改前先读 §"实测状态"。

## 实测状态（2026-12-21）

分析方式：对 `Assets/Scripts` + `Assets/Editor` 的 442 个 `.cs` 做类型引用图（441 个源文件、2266 条类型引用边），按下面的目录绑定把每个文件归到目标程序集，再统计**逆向边**（低层引用高层）。分析脚本是一次性的，逻辑：解析 `AssemblyMigrationCatalog.FolderBindings` → 建 `类型 → 文件` 表 → 逐文件取标识符与声明比对 → 按程序集排名判断方向。

| 结论 | 数值 |
|---|---|
| 今天的文件违规边（改前） | 242 |
| 今天的文件违规边（改后） | **139** |
| `AB.Core` 出边 | **1**（原 12） |
| `AB.Config` 出边 | 10 |
| 完全未绑定的运行时代码 | 0（原 `Ads/`、`Meta/`、`UpgradeCard/` 三处共 19 个文件没有绑定，永远留在 `Assembly-CSharp`） |
| 文件级强连通分量 | 1 个巨型 blob（145 个文件互相依赖）+ `Common` 内一个 3 环 |

**关键更正**：原表的阶段顺序是错的。
- Phase 1 单独应用会直接编译失败：`Core/Singleton/SingletonHost.cs` 引用 `ServiceLocator`，而 `ServiceLocator.cs` 原本要到 Phase 2 才进 `Core/L0`。
- `Events/` 不能进 `AB.Core`：`GameEvents` 门面聚合了全部层的事件类型（`UpgradeChoicesPayload`、`Enemy`、`Player`…），放进去等于把整张依赖图塞进最底层。现已改绑 `AB.Config`。
- 只要 145 文件 blob 还在，`Apply Phase 4..8` 之间的任何一刀都会红 —— 那不是搬文件能解决的，需要改代码。

## 本次已完成的准备（全部只搬文件 + 一处 API 收敛，未启用任何 `.asmref`）

**当前工作区的编译产物与改动前完全一致**：没有新增 `.asmref`，所有脚本仍编进 `Assembly-CSharp`。改动是 100 个 `.cs`（连 `.cs.meta` 一起 `git mv`，GUID 未变，场景与 Prefab 引用不受影响）+ 3 处代码。

1. 新建 `Assets/Scripts/Contracts/`（62 个文件）：跨层共用的枚举、结构体、接口、常量表。含 `ElementType`、`ProjectileMotionType`、`EnemyAbilityTag`、`StatType`、`SkillType`、`DamageInfo/Result/Tag/Type`、`CollisionRole`、`CurrencyType`、`EquipmentSlot/Quality`、`ShopRewardType`、各 `*FailedReason`、`Wave*Entry/Plan/Curve/Override` 等。
2. 事件参数下沉到 `Assets/Scripts/Events/`（15 个 `*EventArgs.cs` 从 Shop / Talent / Equipment / Economy / Achievement / DailyReward / UpgradeCard / Ads 迁入），并把原先写在 `BuffUnlockService.cs` 末尾的 `BuffUnlockChangedEventArgs` 拆成独立文件。这是 `GameEvents` 出边从 21 降到 2 的原因。
3. 配置资产类下沉到 `Assets/Scripts/Config/Data/`（18 个：`MapDataSO`、`GameplayEventDataSO`、`TalentDataSO`、`EquipmentDataSO`、`ShopItemSO`、`ShopCatalogSO`、`AchievementDataSO/CatalogSO`、`DailyRewardEntrySO/CatalogSO`、`UpgradeOptionSO`、`RewardPoolSO`、`UpgradeCardSO`、`UpgradeCardRewardPoolSO`、`CollisionDataSO`、`AudioConfigSO`、`AudioDatabaseSO` 等）。`ConfigDatabaseSO` 的 22 张表现在几乎全在本层内解析。
4. `Core/` 根目录拆分：`EventBus`、`ServiceLocator`、`IGameSystem`、`GameState`、`GameStateChange`、`GameStateMachine`、`GameConstants`、`GameDebug`、`AssemblyMigration*` → `Core/L0/`；`GameBootstrapper` → `Core/App/`；`Utils/DeviceInfoUtils` → `Utils/DeviceInfo/`；`Save/SaveConstants` → `Config/`。
5. 目录绑定补齐：`Ads` / `Meta` / `UpgradeCard` → `AB.MetaGame`，`Core` 根 → `AB.App`，`Editor/Playtest|Save|Vfx` → `AB.Editor`。`Editor/AssemblyMigration` 与 `Assets/Editor` 根目录**故意不绑定**（迁移工具必须留在 `Assembly-CSharp-Editor`）。
6. 一处 API 收敛：删掉 `GameDebug.SyncFromConfig()`，改为由 `ConfigManager.Initialize` 调 `GameDebug.SetRuntimeLogsEnabled(GameConfig.EnableRuntimeLogs)`。`GameDebug` 因此在运行期不再解析 `ConfigManager` / `PerformanceManager`（`PerformanceManager.SyncRuntimeLogs` 原本就已在推同一个开关，这是 §"三把日志开关"里的第二把）。
7. `AssemblyMigrationCatalog.AssetMoves` 清空 —— 原表 15 项搬移已全部落库，Editor 工具今后只生成 / 撤销 `.asmref`，不再搬资源。

## 剩余 139 条逆向边怎么分

| 边界 | 边数 | 主要成因 |
|---|---|---|
| `AB.Combat → AB.Gameplay` | 24 | `EnemyController` / `EnemySpawnerManager` 直接调 `BossController`、`SpecialEnemyController`、`MapManager`、`SpawnAreaController`、`Run*Context` |
| `AB.Gameplay → AB.App` | 22 | `WaveManager`、`GameFlowManager`、`GameManager`、`ConfigManager`、`PlayerSceneAccess` 都在 `Managers/`(AB.App) |
| `AB.Presentation → AB.App` | 21 | UI 直接 `ServiceLocator.Get<ConfigManager/GameManager/WaveManager>` + `GameBootstrapper` |
| `AB.MetaGame → AB.App` | 12 | 同上（`ConfigManager`、`PlayerSceneAccess`） |
| `AB.Config → AB.Combat` | 7 | `EnemyDataSO → Enemy`、`ConfigStatBridge / StatRuntimeSnapshot → Entity_Stats`、`ConfigDatabaseSO → AutoAttackDataSO` |
| `AB.Gameplay → AB.MetaGame` | 14 | `SaveManager`、`ResourceManager`、`ConfigIdIntPair` |
| 其余 | 39 | 见下表逐条 |

### 要动的只有这几类

1. **`ConfigManager` 必须下沉到 `AB.Config`**（解除 66 条 `→AB.App` 边的主来源）。它现在住在 `Managers/`，被 Core 以下每一层解析。搬完之后 `Managers/` 里剩下的 `GameManager` / `GameFlowManager` / `WaveManager` 才是真的 AB.App。
2. **`PlayerSceneAccess` 必须下沉**（9 条边）。它现在返回 `Player` 类型，所以只能待在 AB.App —— 改成返回 `GameObject` 或抽 `IPlayerHost` 到 `Contracts/` 才能下沉。
3. **`Entity_Stats` / `Enemy` / `Player` 的强类型引用**（`Config` 与 `Events` 侧共 5 条）→ 用 `Contracts/` 里的接口（`IStatOwner`、`IEnemyView`）或 `GameObject` 替代。`GameEventArgs.EnemyEventArgs` 已经带 `GameObject EnemyObject`，只剩少数 `Enemy` 强类型出口。
4. **`GameStateMachine → GameRunSpeedSettings`**（`AB.Core` 唯一剩下的出边）：把"状态 → timeScale"的策略收进 `Core/L0`（`GameStateMachine` 自己按状态与倍速算），`GameRunSpeedSettings` 反过来调 `SetTimeScaleMultiplier`。做完这一条，Phase 1–2 的 `.asmref` 才可能点亮。
5. **`GameConfig → PerformanceBudgetSO`**：`PerformanceBudgetSO` 引用了 `Enemy` / `DamageNumber`（只为写默认值），把那两个默认值换成常量即可下沉。
6. **UI / Managers 的向上解析**（`→AB.App` 66 条）不打算用引用解决，而是让 `AB.App` 继续当最上层：这些边方向本来就是对的，只是 `Managers/` 里混了 `ConfigManager` 这种应当下沉的东西（见第 1 条）。

## 目标结构（未变）

| 程序集 | 脚本目录（asmref） | 依赖 |
|--------|-------------------|------|
| `AB.Core` | Core/L0、Core/Singleton、Contracts、Pool、Utils/DeviceInfo | UnityEngine |
| `AB.Config` | Config、Data、Stats、Events | AB.Core |
| `AB.Combat` | Player、Enemy、Damage、Projectile、Collision、AutoAttack、Common、Wall、Interface | AB.Core、AB.Config |
| `AB.Skills` | SkillSystem | + AB.Combat |
| `AB.Gameplay` | Wave、Boss、SpecialEnemy、Map、Upgrade、Elite、Content | + AB.Skills |
| `AB.MetaGame` | Save、Talent、Equipment、Shop、Economy、Achievement、DailyReward、Ads、Meta、UpgradeCard | + AB.Gameplay |
| `AB.Presentation` | UI、Audio、Performance、ObjectVFX | + AB.MetaGame |
| `AB.App` | Core/App、Core（根）、Managers、Utils（根） | 全部运行时程序集 |
| `AB.Editor` | Editor/Config、Editor/Playtest、Editor/Save、Editor/Vfx | 全部运行时 + Editor |

程序集定义：`Assets/Scripts/_Assemblies/{Name}/{Name}.asmdef`（不放业务脚本）。绑定与阶段的关系写在 `Assets/Scripts/Core/L0/AssemblyMigrationCatalog.cs`。

## Unity 菜单（工具本身未改）

```
Attack Barbarians/Assembly/
├── Status Report
├── Apply Phase 1 (Core Singleton)
├── Apply Phase 2 (Core Foundation)
├── Apply Phase 3 (Config)
├── Apply Through Phase...
├── Apply Complete Migration (Phase 10 Editor)
└── Reset All Asmrefs
```

**推荐流程**：每应用一阶段 → 等编译 → Console 无 error → 跑一次 BattleScene 冒烟 → 再进下一阶段。
按 §"剩余 139 条"的 1–5 条做完之前，只有 Phase 1（`Core/Singleton`）与 Phase 2 之间的差别是干净的，**不要直接点 `Apply Complete Migration`**。

## 回滚

- `.asmref`：`Reset All Asmrefs` 只删引用文件。
- 本次的文件搬移：未提交前用 `git checkout -- .`；已提交则 `git revert`。搬移都是 `git mv`（`.cs` 与 `.cs.meta` 成对），GUID 不变，因此 Prefab / 场景 / `.asset` 的脚本引用不需要修。
- ⚠️ 协作提醒：这属于大规模 rename，同分支协作者需要 `git pull` 后让 Unity 重新导入；若他们本地对这些文件有未提交改动，rename 会产生位置冲突，先让他们提交。

## 验收清单（更新）

- [x] 目录绑定覆盖全部运行时代码（`Ads` / `Meta` / `UpgradeCard` 已补）
- [x] Phase 1 与 Phase 2 之间无文件级违规
- [x] `AB.Core` 出边降到 1（`GameStateMachine → GameRunSpeedSettings`）
- [ ] `ConfigManager` 下沉到 `AB.Config`
- [ ] `PlayerSceneAccess` 下沉（需先抽接口）
- [ ] Phase 1–2 的 `.asmref` 在 Editor 内点亮并编译通过
- [ ] Phase 3（Config）编译通过：还需处理 `Config → Combat` 的 7 条
- [ ] 无 asmdef 循环依赖警告
