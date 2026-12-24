---
title: AttackBarbarians 模块架构与核心代码 Demo
status: 已完成
version: 1.0
date: 2026-12-20
source: E:/Yun/Project/AttackBarbarians/AttackBarbarians
tags:
  - 架构分析
  - Unity
  - 代码导读
related:
  - "[[AttackBarbarians_架构对标与优化路线]]"
---

# AttackBarbarians 模块架构与核心代码 Demo

> 基线:Unity 6000.3 LTS · 分支 UnityBranch · `Assets/Scripts/` 404 个 .cs / 50,349 行 · 单程序集 `Assembly-CSharp`
> 全部结论取自**磁盘当前代码**(工作区含 23 个未提交的 P0 修复文件,与 12-18 那份对标报告的差异处已逐条标注)。
> 行号是写作时的快照,代码改动后请以符号名检索。

---

> ## ⚠ 2026-12-24 复核更正(读本文前先看这段)
>
> ### ① 上面那行基线已过期
>
> 现况(分支 `UnityBranch` @ `a7c859c`):`Assets/` 下自有 .cs **447 个**(不含 Spine);`Assets/Scripts` + `Assets/Editor` **444 个 / 61,758 行**;**早已不是单程序集 `Assembly-CSharp`** —— 拆成了 **14 个 asmdef / 48 个 asmref / 9 个 `AB.*` 程序集**(`AB.App` `AB.Combat` `AB.Config` `AB.Core` `AB.Editor` `AB.Gameplay` `AB.MetaGame` `AB.Presentation` `AB.Skills`,目录在 `Assets/Scripts/_Assemblies/AB.*/`)。测试程序集仍为 **0**。
>
> ### ② 本文有 17 个文件名全仓不存在(共 18 处引用)
>
> 下列名字 `grep` 全仓 **0 命中**,且 `git log --all -S<名字>` 显示它们**只在本文所在的那一次提交里出现过**,从未进过任何 `.cs` 文件。读到这些名字时按「未确认」处理,不要拿它们当检索锚点。(按小节定位,不用行号 —— 行号会随本文改动漂移。)
>
> | 小节 | 文中写的 | 全仓实际 |
> |---|---|---|
> | §5.1 Boss | `Boss/BossPhaseEntry.cs:22-28` | 无此类型;阶段表逻辑在 `Boss/BossPhaseController.cs` |
> | §5.1 Boss | `RushChargeAbility.cs` | 无此类型 |
> | §5.2 SpecialEnemy | `SpecialEnemy/SpecialEnemyAbilityType.cs:4` | 无此类型,也无 `SpecialEnemy/` 目录;只有 `Contracts/EnemyAbilityTag.cs` **一份**(所以"两份重复枚举"这个说法也不成立) |
> | §5.3 Wave | `WaveEnemyResolutionUtility.cs:201` | 无此类型 |
> | §6.1 UpgradeManager | `Upgrade/Core/UpgradeCatalogUtility.cs:218` | 无此类型;`UpgradeCategory` 枚举也全仓 0 命中。选池逻辑实际在 `Upgrade/Core/UpgradeRunPoolRules.cs` 与 `Upgrade/UpgradeManager.cs` |
> | §6.1 UpgradeManager | `Upgrade/Core/UpgradeRuleUtility.cs:74/130/141` | 无此类型;常量 `MAX_DIMENSION_STAT_LEVEL` 全仓 0 命中 |
> | §6.2 UpgradeCard | `Meta/UpgradeCard/UpgradeCardDataSO.cs` | 无此类型,也无 `Meta/UpgradeCard/` 目录;`UpgradeCard/` 下只有 `UpgradeCardManager` / `MetaRewardService` / `UpgradeCardDisplayNames` 三个 |
> | §6.2、§6.4 | `Upgrade/Core/UpgradeProgressionResolver.cs:27` | 无此类型;真正并存的是 `Upgrade/Core/MetaSkillBuffProgressResolver.cs` |
> | §6.3 BuffUnlock | `Meta/BuffUnlock/Data/BuffUnlockTableSO.cs:23` | 无此类型,也无 `Meta/BuffUnlock/Data/` 目录 |
> | §6.3 BuffUnlock | `BuffUnlockCatalog.cs:8`、`BuffUnlockCardLogicMap.cs:8`、`BuffUnlockCardIconCatalog.cs:8`、`Meta/SaveMetaProgressNormalizer.cs:15` | 四个全不存在。`Meta/BuffUnlock/` 下实际只有六个:`BuffUnlockCardConstants` / `BuffUnlockPathModels` / `BuffUnlockPresentationResolver` / `BuffUnlockProgressionCalculator` / `BuffUnlockService` / `BuffUnlockSkillDefinitions` |
> | §6.4 | `UpgradeCardCatalogUtility.cs` | 无此类型 |
> | §6.5 存档 | `Meta/SaveMetaProgressNormalizer.cs:92 TrimToExpectedIds` | 无此类型 |
> | §6.6 Talent/Equipment | `TechPanelUI.cs:42` | 无此类型;科技页实际是 `UI/Panels/TechSceneView.cs` + `TechBuffUnlockCardBagPanel.cs` + `TechBuffUnlockPathPanel.cs`(`TalentManager` / `EquipmentManager` 两个 Manager 本身是存在的) |
> | §6.6 Talent/Equipment | `PlayerEquipmentContent.cs:61` / `PlayerTalentContent.cs:57` | 两个都无此类型 |
>
> **这 14 处所在的整段结论本轮都没有复核**,行号更是对不存在的文件 —— 引用到时请自行回代码确认。已逐条复核并改正的只有 §5.3 的 WaveManager 推进段与 §5.3 末尾的精英模式段(两处都在正文里标了「2026-12-24 复核更正」)。
>
> 另有两类**不是**错的:`XxxPanelUI.cs` / `XxxAdSdk.cs` 是模板占位符;`Assets/Editor/Config/*BootstrapMenu.cs` 是通配写法。

## 0. 一页速览

**怎么用这份文档**:每个模块五段 —— 职责 / 关键类型(带 `路径:行号`)/ 协作与数据流 / 核心代码 Demo(逐字摘自当前工作区)/ 扩展点与坑。行号以 `UnityBranch` @ `f361860` 为准,改过文件后请先复核行号再引用。

**目录**:
- [[#0. 一页速览]]
- [[#1. L0 基础设施]] — 组合根 / 单例 / 状态机 / Config / Save / Content / Utils / 事件面
- [[#2. L1 战斗核心:实体、属性与伤害]] — Entity / 状态机与池化 / Player / Enemy / Wall / Stats / Damage
- [[#3. L1 战斗机制:弹道、空间查询、节拍与池]] — Projectile / Collision / AutoAttack / Pool
- [[#4. L1 技能与 Buff]]
- [[#5. L2 内容编排:波次、Boss、精英、地图事件]]
- [[#6. L3 成长:局内三选一、局外永久]]
- [[#7. L4 表现层:UI、音频、性能、飘字]]
- [[#8. L5 元游戏:经济、商店、成就、签到、广告]]
- [[#9. 横向规律:把上面所有模块串起来的六条线]]

### 一句话读懂这套代码

**404 个 `.cs` / 5 万行,实际只有一条主线**:`GameBootstrapper` 按注册序拉起约 28 个 `IGameSystem`,它们把 SO 配置读成字典,再通过 `GameEvents`(一层静态门面,底下是一张 `Dictionary<string, Action<GameEventContext>>`)互相通知。所有"框架"都是这个形状的 miniature:注册表 + 字符串 key + 静态入口。真正有算法含量的只有三处 —— 伤害结算的公式顺序、三选一的 roll 权重、存档版本迁移链。

**架构文档比代码更"新"**:分层是 `docs/version_02/architecture_design.md` 里设计的 L0–L5,代码里的分层证据只有一条 —— `GameBootstrapper` 的注册顺序。所以 **编译期不存在任何层约束**,所有跨层调用是静态直连。

> **2026-12-21 更新**:这一条已经半边落地 —— `Contracts/`(62 个纯词汇文件)与 `Core/L0/` 目录已建立,约 100 个 `.cs` 连 meta 一起下沉(含 18 个 `*EventArgs`、18 个配置 SO),分层违规边从 242 降到 139,`AB.Core` 出边只剩 1 条。但**仍没有任何 `.asmref`**,所以编译期约束依旧为零、上表的所有跨层直连仍然成立。进度与剩余卡点见同目录的 `asmdef_migration.md`。

**这套代码的默认失败方式是"静默放行",不是报错。** 见 [[#9. 横向规律:把上面所有模块串起来的六条线]] 第一条 —— 这条比任何单个模块的 bug 都更影响排查效率。

### 模块状态一览

| 层 | 模块 | 状态 | 一句话结论 | 定位 |
|---|---|---|---|---|
| L0 | 组合根 / ServiceLocator / IGameSystem | 可用 | 注册序 = 初始化序 = Tick 序,EventBus 是 #13 | [[#1.1 组合根:GameBootstrapper + ServiceLocator + IGameSystem]] |
| L0 | 单例家族 | 可用 | 只有 `SingletonHost` 是真实现,`MonoSingleton` 是壳 | [[#1.2 单例家族:SingletonHost 才是唯一实现]] |
| L0 | GameState | 可用 | 状态机 + 全局倍速 | [[#1.3 游戏级状态机与运行倍速]] |
| L0 | Config | 可用 | SO 总表(22 表)→ 22 字典 → `StatRuntimeSnapshot` 快照 | [[#1.4 Config:SO 总表 → 字典索引 → 运行时快照]] |
| L0 | ConfigValidator | 半 | 校验项很全,**只打日志不阻断** | [[#1.5 ConfigValidator:成熟的校验器,只打日志不阻断]] |
| L0 | Save | 可用 | 常驻内存 + `MarkDirty` 防抖 + 链式迁移(v4) | [[#1.6 Save:常驻内存 + 脏标记防抖 + 链式迁移]] |
| L0 | Content | 死壳 | 名为注册表,实为转发 | [[#1.7 Content:名为注册表,实为转发壳]] |
| L0 | 事件面 | 可用有洞 | 60 个 `Raise`,**13 个事件只发不收**;无异常隔离 | [[#1.9 事件面:一层静态门面 + 一张委托表(13 个事件只发不收)]] |
| L1 | Entity / 状态机 | 已修 | 池化复位(`ResetState`/`Clear`)是这轮 P0 的现场 | [[#2.2 状态机与池化复位(这轮 P0 修复的现场)]] |
| L1 | Player | 可用 | 属性真相源是一条链,不是单点 | [[#2.3 Player:属性真相源链与两态状态机]] |
| L1 | Enemy | 可用 | 四态 + 降频(但降频开关当前不生效,见 Performance) | [[#2.4 Enemy:四态 + 降频 + 控制效果]] |
| L1 | Wall | 可用 | 不是血量池,是伤害转发代理 | [[#2.5 Wall:不是血量池,是伤害转发代理]] |
| L1 | Stats | 半 | `Stat` 目前**是纯 baseValue 容器**,修饰符层没接 | [[#2.6 Stats:Stat 目前是纯 baseValue 容器]] |
| L1 | Damage | 可用 | 四段式结算,公式顺序即文档 | [[#2.7 Damage:四段式结算,公式顺序即文档]] |
| L1 | Projectile | 有洞 | 命中判定完全委托 `CollisionQuery`,但**子弹不吃攻速** | [[#3.1 Projectile:命中判定完全委托 CollisionQuery,但子弹不吃攻速]] |
| L1 | Collision | 可用有热点 | 三套语义重叠的扫描 API + **每敌人每帧父链上溯** | [[#3.2 Collision:三套语义重叠的扫描 API + 每敌人每帧的父链上溯]] |
| L1 | AutoAttack | 断链 | 配置链完整,**驱动链已断** | [[#3.3 AutoAttack:配置链完整,驱动链已断]] |
| L1 | Pool | 半 | 池实现是好的;**Bat 全家 10 个变体 + 飘字 + 特效在裸实例化** | [[#3.4 Pool:池本身是好的,key 一半对得上(Bat 全家与飘字/特效在裸实例化)]] |
| L1 | Skill / Buff | 可用 | 效果实现齐,Profile 有死字段 | [[#4.1 核心运行时(SkillSystem/Core/ + 根文件)]] |
| L2 | Boss | 半死 | **配置是死的,数值是活的** | [[#5.1 Boss:配置是死的,数值是活的]] |
| L2 | SpecialEnemy | 半死 | 能力按枚举位掩码创建,**配置那行被注释掉了** | [[#5.2 SpecialEnemy:能力按枚举位掩码创建,配置那行被注释掉了]] |
| L2 | Wave / BossPool | 可用 | 刷怪闸门在 `WaveManager.cs:212` 一处 | [[#5.3 Wave / BossPool / SpecialEnemy 配置]] |
| L2 | Map / GameplayEvent | 已修 | 刷怪暂停改成**每帧从活跃列表重算**(派生态) | [[#5.4 地图与局内事件:刷怪暂停改成"每帧从活跃列表重算"]] |
| L3 | Upgrade 三选一 | 可用 | 两套并行 roll 漏斗(见 §6.4) | [[#6.1 UpgradeManager:三选一的 roll 与「4 属性 + 1 技能」循环]] |
| L3 | Talent / Equipment | 无入口 | 经济入口已修好,**没有任何 UI 能走到** | [[#6.6 Talent / Equipment:经济入口已修好,但没有任何 UI 能走到]] |
| L4 | UI | 可用 | 一个 `UIManager` + 8 个场景面板,无栈无加载器 | [[#7.3 UI]] |
| L4 | Audio | **静音** | 结构完整,资产为空 | [[#7.1 Audio:结构完整、当前静音]] |
| L4 | 特效 / 飘字 | 有死分支 | 池分支目前是死代码 | [[#7.2 战斗特效与飘字:池分支目前是死代码]] |
| L4 | Performance | **不生效** | 四处静默放行,因为**没有预算资产** | [[#7.4 Performance:子系统都写完了,但没有预算资产,四处静默放行]] |
| L5 | Economy / Shop / Ads | 可用 | 四种局外资源唯一读写口 + 四道 Mock 回退 | [[#8.1 Economy:四种局外资源的唯一读写口]] |
| L5 | Achievement / DailyReward | **数据全空** | 代码完整,没有一条配置 | [[#8.3 Achievement / DailyReward:代码完整、数据全空]] |

### 数据流主干(去掉全部枝节)

```
Editor 里的 SO
  └─ ConfigDatabaseSO(22 个 List)
       └─ ConfigManager:BuildXxxDictionary → 22 个 Dictionary<string, XxxDataSO>
            ├─ ConfigRuntimeFactory → StatRuntimeSnapshot(战斗期快照,与 live SO 并存 = 双账本)
            │      └─ ConfigStatBridge → Entity_Stats ← 只是投影,不是真相源
            └─ 各 Manager 运行时按 configId 直查 live SO(另一条账)
运行时:
  PlayerController --Tick--> StateMachine --AutoAttack/Skill--> Projectile
        → CollisionQuery → DamageCalculator(四段式)→ Entity_Stats.ApplyDamage
        → GameEvents.EnemyKilled → RewardManager / WaveManager / Achievement / HUD(扇入 8)
  局末 → RunRewardSettled → EconomyManager → SaveManager.MarkDirty --防抖--> JSON(v4)
```

### 与 2026-12-18 那份《架构对标与优化路线》的差

那份报告是**诊断**,这份是**现状**。工作区里已经落了它的 P0 修复,读旧报告时这几条要更新:
- `StateMachine` 增加 `ResetState`/`Clear`,`EnemyController:99` 出生强制复位 → 池化复用停在 `DeadState` 的问题已修;
- `SaveVersionMigrator:36` 的 `default:` 不再 `CreateDefault()` 抹档,改为报警 + 补齐集合;
- `SkillTypes.All`(`SkillType.cs:54`,由 `Enum.GetValues` 生成)替掉了 3 处手抄技能循环;
- `MapRuntimeContext` 的刷怪暂停由"计数器 ++/--"改成**从活跃列表推导**,`RecomputeEventModifiers()` 每波重算;
- 存档 spend / `PlaytestBootstrap` 的总线重订阅等 `&&`→`||` 类修正已合。
**没动的**:asmdef 的 `.asmref`(仍为 0,文件已就位但约束还没点亮)、PerformanceBudget / Audio / Achievement / DailyReward 四组缺失资产、Pool key 对账、`Stat` 的修饰符层。


---

## 1. L0 基础设施

### 1.1 组合根:GameBootstrapper + ServiceLocator + IGameSystem

**职责**:`GameBootstrapper` 在 Awake 一次性完成「解析 Manager → 注册 ServiceLocator → 顺序 Initialize → 触发后续流程」,是全项目**唯一**组合根;`ServiceLocator`(单 `Dictionary<Type, object>`)提供跨模块访问,`EventBus` 提供解耦通信。

**关键类型**
- `Assets/Scripts/Core/App/GameBootstrapper.cs:322` — `OnSingletonAwake` → `initializeOnAwake` 时立即 `Bootstrap()`
- `Assets/Scripts/Core/App/GameBootstrapper.cs:402 / :449 / :506` — `ResolveManagers` / `RegisterServices` / `InitializeSystems` 三阶段
- `Assets/Scripts/Core/App/GameBootstrapper.cs:331` — `Update` 逐个调 `systems[i].Tick(dt)`;`:346` 逆序 `Shutdown` 后 `ServiceLocator.Clear()`
- `Assets/Scripts/Core/L0/ServiceLocator.cs:13` — `Register<T>` 同类型后写覆盖、传 null 抛异常
- `Assets/Scripts/Core/L0/IGameSystem.cs:9` — `IsInitialized / Initialize / Tick / Shutdown` 四成员
- `Assets/Scripts/Core/L0/EventBus.cs:35` — `Dictionary<string, Action<GameEventContext>>` 多播委托表,非 MonoBehaviour

**启动数据流**
```
MonoSingleton.Awake → SingletonHost<GameBootstrapper>.TryClaim(重复实例走 DestroyNewest,
                    destroyedOwner=true 时整个 Awake 提前 return,不会二次 Bootstrap)
  → Bootstrap() → ResolveManagers()      // 19 个全局 Manager + 16 个战斗 Manager,末尾 new EventBus()
                → RegisterServices()     // 注册顺序 == Initialize 顺序 == Tick 顺序
                → InitializeSystems() → isBootstrapped = true → ApplyPostBootstrapFlow()
```

`GameBootstrapper.cs:451` 的注册序列(节选,序号即依赖顺序):
```csharp
systems.Clear();

ServiceLocator.Register(this);
RegisterSystem(configManager);
// ...
RegisterSystem(equipmentManager);
RegisterSystem(eventBus);          // 第 13 个
RegisterSystem(performanceManager);
RegisterSystem(poolManager);
RegisterSystem(gameManager);
RegisterSystem(gameRunSpeedController);

if (IncludesBattleManagers())
{
    RegisterSystem(gameFlowManager);
    // ...
    RegisterSystem(projectileManager);
}

RegisterSystem(skillUnlockService);
RegisterSystem(contentRegistry);
```

**扩展点**:新增一个 Manager 要改 `GameBootstrapper.cs` 三处(`[SerializeField]` 字段 + `ResolveManagers` 一行 + `RegisterServices` 一行;放战斗块内则受 `IncludesBattleManagers()` 门控)。被依赖方必须在自己的 `Initialize` 里用 `ServiceLocator.TryGet` —— 早于 EventBus(#13)注册的系统调 `Get<EventBus>()` 会抛 `InvalidOperationException`。

**坑**
1. 字段注释里的 `Register #N` 已与实际错位(`GameBootstrapper.cs:166` 写 performanceManager「#13」实为第 14;`:307` 写 eventBus「#12」实为 13)。排时序问题不能信注释,要数 `RegisterServices` 的调用顺序。
2. `ResolveOrCreate`(`:582`)在子物体与 `FindFirstObjectByType<T>` 都失败时直接 `gameObject.AddComponent<T>()` —— Bootstrap 物体可能被静默塞进意外组件。
3. `OnSingletonDestroy` 无条件 `ServiceLocator.Clear()`(`:354`),任一常驻系统销毁都会清空全局服务表;`GameEvents.Subscribe` 走 `TryGet`,总线未就绪时只打一条 warning 就把订阅丢了。

### 1.2 单例家族:SingletonHost 才是唯一实现

**职责**:以 `SingletonHost<T>` 静态泛型槽为唯一实现,向「能继承 MonoBehaviour 的 Manager」与「已有基类层次的类型(Player/Wall 等)」两套场景提供同一份去重与释放逻辑。

**关键类型**
- `Assets/Scripts/Core/Singleton/SingletonHost.cs:47` — `TryClaim(candidate, owner, options, out destroyedOwner)`:认领 + `DontDestroyOnLoad` + 可选注册 ServiceLocator
- `Assets/Scripts/Core/Singleton/SingletonHost.cs:101` — `HandleDuplicate`:`DestroyNewest`(默认) / `DestroyOldest`
- `Assets/Scripts/Core/Singleton/MonoSingleton.cs:12` — 抽象基类,`Instance/HasInstance/TryGet` 全部转发 `SingletonHost<T>`
- `Assets/Scripts/Core/Singleton/SingletonOptions.cs:17/25` — `SceneDefault` / `PersistentDefault`,两者 `RegisterWithServiceLocator = false`

```csharp
// Assets/Scripts/Core/Singleton/SingletonHost.cs:47
public static bool TryClaim(T candidate, MonoBehaviour owner, SingletonOptions options, out bool destroyedOwner)
{
    destroyedOwner = false;
    // ...
    if (instance != null && !ReferenceEquals(instance, candidate))
    {
        HandleDuplicate(candidate, owner, options, out destroyedOwner);
        return false;
    }

    instance = candidate;

    if (options.PersistAcrossScenes && owner != null)
    {
        Object.DontDestroyOnLoad(owner.gameObject);
    }

    if (options.RegisterWithServiceLocator)
    {
        ServiceLocator.Register(candidate);
        registeredWithServiceLocator = true;
    }
    // ...
}
```

**扩展点约定**:新 Manager 首选「纯 `MonoBehaviour, IGameSystem` + 由 `GameBootstrapper` 注册进 ServiceLocator」(与 ConfigManager/WaveManager 现状一致);只有确实需要静态 `Instance` 时才继承 `MonoSingleton<T>`;已有基类层次时用 `SingletonHost<T>.TryClaim/Release` 三行手写(`Player.cs:37`、`WallControlManager.cs:53`、`DamageNumberController.cs:35` 就是这个写法)。

**坑**
1. `RegisterWithServiceLocator` 全项目无一处置 true —— `SingletonHost` 的自动注册与 `Release` 里的 `Unregister` 都是死路径。**别指望继承单例基类就能被 `ServiceLocator.Get` 到**,服务注册只可能来自 `GameBootstrapper`。
2. `DestroyOldest` 分支(`:107-126`)把 `instance = candidate` 后 `TryClaim` 仍 `return false`,于是新实例成了 `Instance` 却永不执行 `OnSingletonAwake`。该策略当前不可用(全项目也无人用)。
3. `PersistentMonoSingleton<T>` 无任何子类(`GameBootstrapper` 实际继承 `MonoSingleton` 并覆写 `Options`),是重复的第三层抽象。

### 1.3 游戏级状态机与运行倍速

**职责**:`GameStateMachine` 用静态跳转表约束游戏级状态流转并独占 `Time.timeScale` 写入;`GameRunSpeedSettings` 提供 1~5x 测试倍速。

**关键类型**
- `Assets/Scripts/Core/L0/GameState.cs:9` — 10 个状态(Bootstrapping…Exiting)
- `Assets/Scripts/Core/L0/GameStateMachine.cs:123` — `IsTransitionAllowed` 静态跳转表
- `Assets/Scripts/Core/L0/GameStateMachine.cs:50` — `TryChangeState`:Exit 事件 → 写 timeScale → Enter 事件
- `Assets/Scripts/Core/GameRunSpeedSettings.cs:35` — `ResolveTimeScale`:Paused/UpgradeChoosing/GameOver → 0f,其余 → 倍速

```csharp
// Assets/Scripts/Core/L0/GameStateMachine.cs:125
switch (from)
{
    case GameState.Bootstrapping:
        return to == GameState.MainMenu || to == GameState.Loading || to == GameState.Playing;
    case GameState.MainMenu:
        return to == GameState.Loading || to == GameState.Exiting;
    case GameState.Playing:
        return to == GameState.Paused || to == GameState.WaveTransition
            || to == GameState.UpgradeChoosing || to == GameState.GameOver || to == GameState.Exiting;
    case GameState.WaveTransition:
        return to == GameState.UpgradeChoosing || to == GameState.Playing;
    case GameState.UpgradeChoosing:
        return to == GameState.Playing;
    case GameState.Exiting:
        return false;
    // ...
}
```

`GameManager.Initialize`(`GameManager.cs:45`)`new GameStateMachine(...)` → `TryChange` → 成功后 `GameEvents.RaiseGameStateChanged`(`GameManager.cs:194`)→ `GameRunSpeedController.OnGameStateChanged` 重新 `ApplyToUnityTimeScale`。**两条路径都写 timeScale**:状态机内部 `ApplyTimeScaleForState` 与事件回调重复写同一个值。

加一个状态要动三处:`GameState.cs` + `IsTransitionAllowed` 的 switch(漏加 case 落 `default: return false`,所有入边静默被拒)+ `ResolveTimeScale` 决定它是否 timeScale=0。跳转表当前缺 `Restarting` 入边(只有 `GameOver → Restarting`),且 `MainMenu`/`Loading`/`WaveTransition` 返回倍速而非 1,在菜单里按 `3` 会让菜单动画一起 3x。

### 1.4 Config:SO 总表 → 字典索引 → 运行时快照

**职责**:`ConfigDatabaseSO` 是唯一配置装配点(22 张列表 + 两个单例引用),`ConfigManager` 启动时摊平成 configId 字典供全局只读查询;运行时数值复制成 `StatRuntimeSnapshot`,不回写资产。

**关键类型**
- `Assets/Scripts/Config/ConfigDatabaseSO.cs:12` — 总表 SO:列表字段 + 只读属性 + 每类 `TryGetXxx`
- `Assets/Scripts/Config/ConfigDatabaseSO.cs:257` — 泛型 `TryGet`,对 List 做 **O(n) 线性扫描**
- `Assets/Scripts/Config/ConfigDataBase.cs:10` — 条目基类:`configId` / `DisplayName` 回退 `name` / `Icon` / 虚 `CollectValidationErrors`
- `Assets/Scripts/Managers/ConfigManager.cs:23-48` — 22 个 `Dictionary<string,T>`(**业务实际使用的入口在 Managers 层,不在 Config 层**)
- `Assets/Scripts/Config/ConfigStatBridge.cs:17` — snapshot → `Entity_Stats.SetBaseValue`,单向

```csharp
// Assets/Scripts/Config/ConfigDatabaseSO.cs:257
private static bool TryGet<T>(List<T> list, string configId, out T data) where T : ConfigDataBase
{
    data = null;
    if (list == null || string.IsNullOrWhiteSpace(configId))
    {
        return false;
    }
    for (int i = 0; i < list.Count; i++)
    {
        T entry = list[i];
        if (entry != null && entry.ConfigId == configId)
        {
            data = entry;
            return true;
        }
    }
    return false;
}
```

Bootstrap → `ConfigManager.Initialize`(`Managers/ConfigManager.cs:62`)按「Inspector override → `GameConfig.ConfigDatabase` → Resources」解析 Database → `RebuildCache`(:264) 填字典 → `ConfigValidator.ValidateDatabase`(:79) → 业务 `TryGetXxx` → `ConfigRuntimeFactory.CreateXxx` 出运行时快照。

**属性记账的实际形状**
```
PlayerRuntimeStats.RebuildSnapshot(:196)
  → StatRuntimeSnapshot.CopyFromBlock(基础 12 项)
  → Set(AttackRadius)
  → ApplyModifiers(extra + 天赋 + 装备 + 永久Buff + 局内Buff)
  → ConfigStatBridge.ApplyToEntityStats
  → RaisePlayerStatsChanged
敌人侧:EnemyController.ApplyScaledStats(:358) → CopyFrom → 波次曲线/移速 → ApplyEliteScaling → 同一 Bridge
```
聚合公式在 `Config/Validation/ConfigValidator.cs:751`:`value = base + flatSum; value += base * percentAddSum; value *= percentMultiply; value *= finalMultiplier;`

**扩展点**:新表要动 4 处 —— `ConfigDatabaseSO`(字段+属性+TryGet)、`ConfigManager`(字典 + `RebuildCache` + `ClearCache` + TryGet + 启动日志串)、`ConfigValidator`(`ValidateUniqueIds`/`ValidateEntries` 各一行)、资产本体与 `Assets/Editor/Config/*BootstrapMenu.cs` 生成器。

**坑**
1. **两套并行的查找入口**:字典侧(业务)与 SO 侧 `TryGetXxx`(Editor 工具 / `ContentRegistry`)。重复 configId 时两者返回**不同资产** —— SO 取列表首个(`ConfigDatabaseSO.cs:265`),字典取末个(`ConfigManager.cs:370` 的 `map[id] = entry` 后写覆盖),运行期不报错。
2. `StatRuntimeSnapshot.CopyFromBlock` **没写 `Cooldown`/`AttackRadius`/`ExperienceGain`**,而 `ApplyModifiers` 只遍历已有 key(:104) → 针对这三项的 `StatModifierConfig` 永不生效:`PlayerController.cs:258` 的 `1f + Get(StatType.ExperienceGain)` **恒为 1**。
3. `StatModifierConfig.Apply`(:49)与 `ConfigStatBridge.GetStat` 都是**零调用者的第二套语义**;`StatModifierConfig.Order` 在聚合式实现里被完全忽略,`EquipmentManager.cs:414`/`TalentManager.cs:273` 只是原样拷贝。改公式极易只改一处。

### 1.5 ConfigValidator:成熟的校验器,只打日志不阻断

`Assets/Scripts/Config/Validation/ConfigValidator.cs:17` 的 `ValidateDatabase` 覆盖 14 类表:空引用、重复 configId、条目自身规则(各 SO 覆写 `CollectValidationErrors`)、跨表引用存在性(Error)/软缺失(Warning)。触发点两处,都是**每次启动**:`ConfigManager.cs:79` 与 `ContentRegistry.cs:146`,同一份报告**打印两遍**;Editor 侧 `ConfigDatabaseSOEditor.cs:16` 有手动按钮。

三条要记住的:
- 校验失败**不阻断启动**,只在开机留一条 error,之后六个 `TryGetXxx` 一路静默返回 false。
- `UpgradeOptions`/`RewardPools`/`AutoAttacks`/`ShopItems`/`Achievements`/`DailyRewardEntries`/`UpgradeCards`/`UpgradeCardRewardPools` **8 类既无重复 ID 检查也不跑自身校验**。
- `ApplyModifiers` 是运行时热路径依赖,寄生在这个"校验器"类里,无法单独关掉或移出运行时。
- 顺带:`GameConfig.validateConfigOnBootstrap`(`Data/GameConfig.cs:27`)只有 getter、全项目无读取方 —— 这个开关是假的,校验无法关闭。

### 1.6 Save:常驻内存 + 脏标记防抖 + 链式迁移

**职责**:单文件 JSON(`Application.persistentDataPath/save.json`),内存对象常驻,`MarkDirty` 起 2 秒防抖落盘,版本号链式迁移,主档/`.bak` 双份。

**关键类型**
- `Assets/Scripts/Save/SaveManager.cs:15` — `IGameSystem`;`Load`(:136)/`Save`(:169)/`MarkDirty`(:210)/`SaveImmediate`/`Import*`/`Export*`
- `Assets/Scripts/Save/SaveData.cs:21` — 扁平 public 字段(JsonUtility 要求),配置引用一律存 configId
- `Assets/Scripts/Save/SaveFileIO.cs:67` — `TryWriteText`,写前 `File.Copy` 出 `.bak`
- `Assets/Scripts/Config/SaveConstants.cs:10` — `CurrentVersion = 4`
- `Assets/Scripts/Save/SaveVersionMigrator.cs:18` — `while + switch(case 0..3)` + `EnsureCollections`(:200)
- `Assets/Scripts/Save/ConfigIdIntPair.cs:68` / `ConfigIdLongPair.cs:69` — 用 list 模拟字典,写 0 即删条目

写侧纪律:`Initialize`(:78) 读 GameConfig 覆盖文件名/防抖 → `Load` 主档失败回退 `.bak`;各 Manager 改内存 + `MarkDirty` → `Tick`(:106) 归零才 `Save(autoSave:true)`;`WaveCompleted`/`UpgradeSelected` → `RequestAutoSave`;`GameOver`/`Exiting`/`OnApplicationPause`/`OnApplicationQuit` → `SaveImmediate`。

**`default` 分支已在当前工作区改掉**(12-18 报告 §9 那颗雷已拆):
```csharp
// Assets/Scripts/Save/SaveVersionMigrator.cs:36
while (version < SaveConstants.CurrentVersion)
{
    switch (version)
    {
        // ... case 0/1/2 → MigrateV0ToV1 / MigrateV1ToV2 / MigrateV2ToV3
        case 3:
            MigrateV3ToV4(data);
            version = 4;
            break;
        default:
            // 走到这里意味着有人把 SaveConstants.CurrentVersion 上调了,却没有挂上对应的 case ——
            // 而「把常量 +1」正是开始下一版存档工作的正常第一步。
            // 此时绝不能重置存档:那会让所有老玩家打开游戏的第一个动作就是清空自己的进度。
            ReportMissingStep(version);
            EnsureCollections(data);
            return data;
    }

    data.version = version;
}
```
配套:`ReportMissingStep`(:113) 置 `IsMigrationChainBroken` 并只 `LogError` 一次;`SaveManager.cs:179` 因此**不给存档伪造新版本号**;高于本构建的存档走 `ReportNewerSaveVersion`(:98),只警告、不降级回写。

**残留的坑**:`IsMigrationChainBroken` / `HasReadNewerSave` 除 `SaveManager.cs:179` 外**无任何读取方**,注释宣称的"供启动自检与打包闸门读取"并不存在;`ClearMigrationChainBreak` 无人调用,标记一旦置位则本次进程内后续存档都停在旧版本号。`SaveData.CreateDefault()` 把 `version` 直接设为 `CurrentVersion`(:74),新档绕过整条迁移链。`UpdateRunProgress`(:362) 零调用方,`runProgress.currentHp/currentLevel` 实际从不更新。

### 1.7 Content:名为注册表,实为转发壳

`ContentRegistry.cs:11` 是 `MonoBehaviour, IGameSystem`,`Initialize` 只缓存 `ConfigManager` 并跑一次 `ConfigValidator`,六个 `TryGetMap/GameplayEvent/Enemy/Skill/Boss/Buff`(:66-130)**全部转发** `configManager.TryGetXxx`,自身不持任何索引。`IContentAssetLoader`(`IContentAssetLoader.cs:15`,唯一成员 `TryLoadSync<T>`)有两个实现:`ResourcesContentAssetLoader`(真)与 `AddressablesContentAssetLoaderStub`(恒 false + warning)。

唯一消费者是 `MapManager.Initialize`(`MapManager.cs:41`)按 Inspector `useAddressablesLoader` 选实现,只用于 `MapDataSO.AddressableBackgroundKey → Sprite`,且排在 `BackgroundPrefab`/`BackgroundSprite` 之后作兜底。**勾上那个开关等于每次加载必败**。

```csharp
// Assets/Scripts/Content/ContentRegistry.cs:22
public void Initialize()
{
    configManager = ServiceLocator.TryGet(out ConfigManager cm) ? cm : null;
    if (configManager == null)
    {
        Debug.LogError("[ContentRegistry] ConfigManager 未就绪,内容索引不可用。");
        isInitialized = false;
        return;
    }

    ConfigValidationResult contentValidation = ValidateContent(configManager.Database);
    if (!contentValidation.IsValid)
    {
        Debug.LogError($"[ContentRegistry] 内容校验失败:\n{contentValidation.BuildReport()}");
    }
    // ...
    isInitialized = true;   // 校验失败也照常就绪
}
```

### 1.8 Utils / Interface:几个收口点

- `Utils/PlayerSceneAccess.cs:10` — 静态类,全部走 `Player.HasInstance/Instance`,是"从静态工具里拿局内 Player 组件"的唯一入口;`TryGetController`(:34) 额外要求 `controller.IsReady`。注意 `TryGetSkillSystem/TryGetHealth`(:72/:87) 每次 `player.GetComponent<T>()`,无缓存。
- `Contracts/IDamagable.cs:7` — 双重载 `TakeDamage(float)` + `TakeDamage(DamageInfo) : DamageResult`,实现者仅 `Entity`/`Enemy`,消费方是 `DamagePipeline.ApplyToDamagable` 与 `SkillObject_Base`。`IAttackable.DoDamage(Entity, float)` 只接受 float,与 `IDamagable` 的富上下文入口不对等。
- `Core/L0/GameDebug.cs:11` — 单一 `static bool runtimeLogsEnabled` 门控 Log/LogWarning,`LogError` 不门控。**但项目里有三把互不相通的日志开关**:`GameDebug.RuntimeLogsEnabled` / `ConfigManager.ShouldLog()` / `GameRunSpeedSettings.LogIfEnabled`,关掉 GameDebug 后仍会看到 `[ContentRegistry]`、`[GameRunSpeed]` 输出。`GameDebug.SyncFromConfig` 的 PerformanceManager 分支(:29-32)永不执行 —— 唯一调用点在 `ConfigManager.cs:82`,进入时前一分支必然已命中。
- `Core/L0/EventBus.cs:8` + `Core/L0/GameConstants.cs:28` — 事件上下文与约 70 个 `EventKeys` 常量。
- `Utils/DeviceInfo/DeviceInfoUtils.cs:7` — 空类占位,连 `static` 都没写。

---

### 1.9 事件面:一层静态门面 + 一张委托表(13 个事件只发不收)

`Events/` 只有 4 个运行时文件(`GameEvents.cs` 1111 行、`GameEventArgs.cs` 330 行、`BossEventArgs.cs` 137 行、`SpecialEnemyEventArgs.cs` 57 行)+ `GameEventSubscriberBase.cs`(70 行)。**只有一张总线**:`Core/L0/EventBus.cs:35` 的 `sealed class EventBus : IGameSystem`,内部就是一张 `Dictionary<string, Action<GameEventContext>> listeners`(容量 64)。`GameEvents` 是它的静态门面,60 个 `RaiseXxx` 每个都是一行 `Publish(GameConstants.EventKeys.Xxx, sender, payload)` 的转发 —— 全文件 75% 是文档注释 + 样板。

**关键类型**
- `Core/L0/EventBus.cs:8` — `public struct GameEventContext`(装 `object sender` + `object payload`)
- `Core/L0/EventBus.cs:63` — `Subscribe(string eventKey, Action<GameEventContext> handler)`,`:101` 用 `Delegate.Combine` 累积成多播
- `Core/L0/EventBus.cs:108` — `Publish`:命中 key 就 `handler.Invoke(new GameEventContext(sender, payload))`,**一次 Invoke 广播给全部订阅者**。**全文件没有任何 `try/catch`** —— 某个 handler 抛异常会同时做两件坏事:同事件里**后面的 handler 不再执行**(多播委托在此中断),异常继续**炸穿到发布方的调用栈**(发布点常常在 `WaveManager.Tick` / `DamageCalculator` 这类关键路径上)。想给某个订阅者加保护,只能自己包 `try/catch`
- `Events/GameEvents.cs:23` — 门面样板起点;`Core/L0/GameConstants.cs:28 EventKeys` 约 70 个字符串常量是唯一的 key 来源
- `Events/GameEventSubscriberBase.cs:12` — 订阅配对基类(`OnEnable` + `Start` 双保险订阅,`OnDisable` 退订),全项目仅 **5 个**子类

**扇入实测**(按 `GameEvents.SubscribeXxx(` 的调用点数,已排除门面自身):
```
12 个订阅者:GameStarted
 9:ResourceChanged   8:EnemyKilled   6:SaveLoaded  6:GameStateChanged
 5:WaveCompleted     5:GameOver      4:UpgradeCardGranted  4:BossDefeated
 3:WaveStarted 3:ShopPurchased 3:ShopPurchaseFailed ...
 1 个订阅者:22 个事件   ← 事件在这里退化成"带字符串的间接调用"
 0 个订阅者:13 个事件   ← 只发不收
```
那 13 个死事件:`BuffApplied` `BuffRemoved` `EquipmentChanged` `TalentChanged` `EnemySpawned` `EliteSpawned` `SkillUsed` `SkillLevelUp` `GamePaused` `GameResumed` `SaveCompleted` `PlayerAttackStarted` `UpgradeChoiceApplied`。
这张清单本身就是"设计了但没人用的扩展点":`EquipmentChanged`/`TalentChanged` 零订阅 ⟺ §6.6 的装备/天赋没有 UI 入口;`EnemySpawned`/`EliteSpawned` 零订阅 ⟺ §8.3 的成就统计挂在别处;`BuffApplied`/`BuffRemoved` 零订阅而 `BuffChanged` 有订阅者 ⟹ Buff 生命周期两条通道其中一条是死的(与 §4.3 的 Profile 死字段互相印证)。

另有一处门面自我重复:`GameEvents.cs:68 SubscribeGameStateChanged` 与 `:78 SubscribeOnGameStateChanged` 是**同一事件的别名**(`On...` 版直接转调常规版),`Unsubscribe` 同理 —— 自动生成留下的痕迹,选一个用就行。

**扩展点**:新增一个事件 = `GameConstants.EventKeys` 加常量 + `GameEvents` 加 `Raise/Subscribe/Unsubscribe` 三件套 + 一个 `XxxEventArgs`。两个约定要照抄现状:
1. **args 一律 `public readonly struct`** —— `Events/` 下 18 个 args 类型(GameEventArgs 11 + BossEventArgs 4 + SpecialEnemyEventArgs 2 + `GameEvents.cs:1096 SkillLevelUpPayload`)**全是 struct,没有一个 class**。因为 `Publish(string, object sender, object payload)` 收 `object`,每次 Raise 都会把 args **装箱一次**(短生命周期 GCAlloc)——这是本项目少数稳定的堆分配点,高频事件(`DamageEventArgs` 每次命中)尤其明显;真要省掉,得给 `EventBus` 加泛型通道而不是改 args 成 class。
2. **失败语义不对称**:`Subscribe`(`:63`)对空 key / null handler 直接 `throw`(全项目少见的真失败),`Unsubscribe`(`:82`)对同样的坏输入**静默返回**。也就是说写错的订阅会在初始化时就炸出来,写错的退订不会 —— 退订失效的后果是"对象销毁后 handler 仍在表里",而 handler 里访问已销毁的 `this` 会抛 MissingReference,正好落进上面那条"无 try/catch"的坑。新增订阅优先用 `GameEventSubscriberBase` 而不是手写 `OnEnable/OnDisable` 配对(现状:125 处 `SubscribeXxx` 调用点里只有 5 个类走了基类)。


## 2. L1 战斗核心:实体、属性与伤害

### 2.1 Entity 组合层:三个兄弟 MonoBehaviour + 一条继承链

**职责**:`Entity` 提供实体骨架(Animator/刚体/碰撞缓存、动画驱动解析、统一伤害入口),`Entity_Stats` / `Entity_Health` 是同 GameObject 上的**兄弟组件**。

**关键类型**
- `Common/Entity.cs:7` — `Entity : MonoBehaviour, IDamagable`,持有 `public StateMachine stateMachine`
- `Common/Entity_Stats.cs:7` — 三组 `Stat`(Major/Offense/Defense)的读取门面
- `Common/Entity_Health.cs:7` — 承接 `DamageResult`,派生 `ReduceHp/Die`
- `Common/EntityCombat.cs:7` — **全仓零引用的死基类**
- `Contracts/IEntityStateMachineHost.cs:5` — Controller 驱动状态机的约定

`grep "partial class"` 全项目**无命中** —— 拆分不是 partial,是"三个 MonoBehaviour + 一条继承链":`Player`/`Enemy` 继承 `Entity`,`Entity_Health.cs:43` 用 `GetComponent` 绑兄弟组件。

```csharp
// Assets/Scripts/Common/Entity.cs:62
public virtual DamageResult TakeDamage(DamageInfo info)
{
    DamageInfo resolved = info.Target != null ? info : info.WithTarget(gameObject);
    return DamagePipeline.ApplyToDamagable(this, resolved);
}

// Assets/Scripts/Common/Entity_Health.cs:24
public virtual void ApplyResolvedDamage(DamageResult result, DamageInfo info)
{
    if (result.FinalDamage <= 0f) return;
    OnBeforeDamageApplied(info, result);
    ReduceHp(result.FinalDamage);
}
```
伤害链固定为:`TakeDamage(DamageInfo)` → `DamagePipeline` → `DamageSystem` → `health.ApplyResolvedDamage`。

坑:`Entity_Stats.CanBeDamage()/ReduceHp/RaiseHp/Die`(`Entity_Stats.cs:70-84`)与 `Entity_Health` 同名 API 并存但**零调用者**,且 `CanBeDamage` 恒返回 `false` —— 是陷阱式遗留,别调;`Entity.TakeDamage(float)` 走 `DamageInfo.FromFloat`,带 `SkipCalculation`,**绕过护甲与暴击**。

### 2.2 状态机与池化复位(这轮 P0 修复的现场)

纯 C#、无 GC、不挂 MonoBehaviour,由 Controller 手动 tick:`Common/StateMachine.cs:7` 提供 `InitialState:17` / `ResetState:40` / `Clear:48` / `ChangeState:55` / `UpdateState:78` / `FixedUpdateState:84`;`Common/EntityState.cs:7` 提供 `OnEnter/OnUpdate/OnFixedUpdate/OnExit/OnAnimFinished/OnAnimAttackTrigger/ApplyAnimSpeedMulti`。派生出 `PlayerState`、`EnemyState`、`WallState` **三套互不相干的宿主状态基类**。

```
Controller.Update → TickStateMachine → stateMachine.UpdateState() → currentState.OnUpdate()
                                                              → ChangeState(其他状态)
Animator 事件 → EntityAnimatorTrigger.OnAnimationFinished → Entity.OnAnimatorFinished
              → currentState.OnAnimFinished() 置 isAnimFinished=true → 状态在 OnUpdate 里据此转换
```

**池化 API 现在确实存在了**(12-18 报告 §3.1 要求的正是这两个):
```csharp
// Assets/Scripts/Common/StateMachine.cs:40
public void ResetState(EntityState state)
{
    currentState?.OnExit();
    currentState = state;
    currentState?.OnEnter();
}

public void Clear()
{
    currentState = null;
}
```
`InitialState` 在已有状态时改为 `LogError` 并直接返回(不复位)—— 从"静默 no-op"变成"喊出来但仍不复位"。真正兜住复用的是调用方:`EnemyController.cs:99` 在每次生成时强制复位。
```csharp
// Assets/Scripts/Enemy/EnemyController.cs:99
enemyHealth.ResetForPool();
ApplyCombatFieldsFromConfig(data);
if (enemy != null && enemy.idleState != null)
{
    // 池化复用：实例可能仍停在上一世的 DeadState，必须强制复位而不是走 InitialState 的空操作分支。
    enemy.stateMachine.ResetState(enemy.idleState);
}
SetupSpecialEnemyMechanics(data, markAsSpecial);
NotifyAbilitiesSpawn();
```
`EnemyDeadState` 至今**没有任何出向转换**,它只负责把实例送回池 —— 所以任何漏调 `ResetState` 的复用路径都会"生成即死亡",这条约束完全靠上面那一行守住。
```csharp
// Assets/Scripts/Enemy/EnemyDeadState.cs:33
public override void OnUpdate()
{
    if (!isAnimFinished || hasRecycled) return;
    hasRecycled = true;
    enemy.Die();   // PoolManager.Despawn 或 Destroy
}
```

### 2.3 Player:属性真相源链与两态状态机

- `Player/PlayerController.cs:14` — `IEntityStateMachineHost`,`[DefaultExecutionOrder(-40)]`,配置/属性/扫描/状态机 tick 的唯一协调器
- `Player/PlayerRuntimeStats.cs:10` — **属性真相源**:`RebuildSnapshot:193` / `ApplyToEntityStats:181` / `TickBuffs:163`
- `Player/PlayerTargetScanner.cs:11` + `PlayerTargetPolicy.cs:7` — `Nearest / LowestHealth / NearestToWall / BossFirst`
- `Player/PlayerState.cs:6` — **只有 `idleState` 与 `deadState` 两态**;射击不进状态机,由 `SkillShoot` 走 `AnimationDriver.PlayPulse`

```
PlayerDataSO.BaseStats → StatRuntimeSnapshot workingSnapshot
   →(+ extraModifiers / 天赋 / 装备 / 永久Buff / 局内Buff,CollectAllModifiers:214)
   → ConfigStatBridge.ApplyToEntityStats → Entity_Stats 的 Stat 字段
   → Player_Health.MaxHp(每次 getter 现读 entity_Stats.GetMaxHp())
```
**`Entity_Stats` 是投影不是权威**:任何属性变更必须走 `ApplyBuff/ApplyModifier → RefreshEntityStats`。

```csharp
// Assets/Scripts/Player/PlayerController.cs:75
private void Update()
{
    TickStateMachine(Time.deltaTime);
    if (!IsReady) return;
    runtimeStats.TickBuffs(Time.deltaTime);
}

public void RefreshEntityStats()
{
    if (entityStats == null) return;
    runtimeStats.ApplyToEntityStats(entityStats, this);
    playerHealth?.OnMaxHpStatsChanged();
    player.skillManager?.sKillShoot?.RefreshAttackSpeedFromStats();
    ConfigureTargetScanner();
}
```
`RefreshEntityStats` 是**一次改动的全量重投放**入口 —— 换装、升级、Buff、开局都应最终落到它,少了这一步就是"数值改了但战斗没变"。

坑:复活路径不完整 —— `CanBeDamage()` 是 `currentHp > 0 && !isDead`(`Player_Health.cs:50`),`RestoreToFull`/`ApplyMaxHpMultiplierFromBuff` 会把 `isDead` 置 false 但**不切回 idleState**,复活后状态机仍停在 `PlayerDeadState`(其 `OnUpdate` 空实现,永不自行退出);`GrantExperience` 在 `levelUpPending` 期间**直接丢经验**(`PlayerController.cs:252`);`GetPrimaryTarget()` 只在有人调 `ScanCombatTargets` 时才新鲜。

### 2.4 Enemy:四态 + 降频 + 控制效果

四态转换:`Idle --冷却到期且检测到墙--> Attack`;`Idle --没检测到墙--> Move`;`Move --检测到墙--> Idle`;`Attack --动画结束或墙脱离--> Idle`;`任意 --HP 归零--> Dead`;`Dead --动画结束--> 回池(无状态转换)`。

降频入口在 `EnemyController.Update` 开头 `performance.ShouldRunEnemyUpdateThisFrame(transform, highPriority)`:Boss/Elite/Special **总是每帧跑**,远处普通怪按 `GetInstanceID() % EnemyFarUpdateInterval` 分桶 —— 注意**节流会连带跳过 `abilities[i].OnUpdate`**。

控制效果只有两个消费点,且都不暂停状态机:
```csharp
// Assets/Scripts/Enemy/EnemyStatusController.cs:33
public float MoveSpeedMultiplier
{
    get
    {
        if (IsMovementBlocked) return 0f;                 // stun || freeze
        return Time.time < slowUntil ? slowMoveMultiplier : 1f;
    }
}
```
`IsMovementBlocked` 只作用于 `EnemyState.ApplyMoveVelocity`,`IsActionBlocked` 只作用于 `EnemyController.ExecuteWallAttack` 开头的统一 return。两者都是时间戳比较(`Time.time < stunUntil`),**不暂停 `cooldownTimer`/`isAnimFinished`**,所以被冻住的敌人状态照常 Idle↔Move↔Attack 轮转,只是走不动、打不出伤害 —— 这正好是 12-18 报告 §3.5 那一条的现状。`OnDisable → ClearAll()` 保证回池干净。

坑:`Enemy.OnSpawn`(`Enemy.cs:203-211`)在 `controller != null` 时**只清零刚体就 return**,血量与状态机复位全押给 `InitializeForSpawn`;若某条生成路径拿到实例却没调它,实例会以 `Clear()` 后 `currentState == null` 跑起来(所有 `OnUpdate` 空转)。`Enemy.OnDespawn` 回池用 `Clear()` 而非 `OnExit`,新增状态若想在 `OnExit` 里复位会被静默跳过。`EnemyController.OnPoolDespawn:123` 注释明确禁止反向调 `Enemy.OnDespawn`(会互相递归栈溢出)。

### 2.5 Wall:不是血量池,是伤害转发代理

`Wall/WallControlManager.cs:10`(`SingletonHost` 单例)把敌人打墙转成打玩家:
```
EnemyAttackState.OnAnimAttackTrigger → EnemyController.ExecuteWallAttack →(闸口 IsActionBlocked)
  → CollisionManager.TryDetectWall(origin, distance, wallLayerMask, out _, out wall)
  → wall.TakeDamageFromEnemy(enemy, meleeDamage) → ResolvePlayerTarget() = Player.Instance.gameObject
  → DamageInfo.Create(enemy, playerGO, baseDamage) → DamagePipeline.Apply → DamageSystem → Player_Health.ReduceHp
```
```csharp
// Assets/Scripts/Wall/WallControlManager.cs:105
private DamageResult ApplyDamageToPlayer(DamageInfo info)
{
    GameObject target = ResolvePlayerTarget();
    if (target == null) return DamageResult.None;

    DamageInfo resolved = info.Target != null ? info : info.WithTarget(target);
    DamageResult result = DamagePipeline.Apply(resolved);
    beDamaged = true;
    return result;
}
```
因为 source 是敌人,**会走完整公式**(敌人的暴击/元素会作用到玩家);而 `ShouldPublishDamageNumber` 只放行 Enemy tag(`DamageSystem.cs:181`)→ 打墙不跳字。`beDamaged` 是**无计数布尔**,墙受击动画期间其余敌人的命中只结算伤害不重播动画(`:92` 自带 TODO 承认同帧多敌命中未同步)。`Update():87` 每帧无条件 `stateMachine.currentState.OnUpdate()` **无空判断**,`Clear()` 或单例抢占失败分支下必 NRE。

### 2.6 Stats:Stat 目前是纯 baseValue 容器

`Stats/Stat.cs:19` —— `GetValue()` 每次调用都重算 `finalValue = baseValue`,**`Stat` 这一层没有任何 modifier 管线**,`shouldUpdate` 字段未被读取:
```csharp
public void SetBaseValue(float value)
{
    baseValue = value;
    finalValue = value;
}

public float GetValue()
{
    finalValue = GetFinalValue();   // 目前只是 return baseValue
    return finalValue;
}
```
这正是 12-18 报告 §4.5 说的"缺失的那一块":修正是在 `StatRuntimeSnapshot` 侧一次性算完再拍平进 `baseValue`,而不是留成 `base + List<modifier>`。**别去 `Stat.cs` 找加成公式** —— 修饰符求值的真实实现住在 `Config/Validation/ConfigValidator.cs:714 ApplyModifiers(baseValue, modifiers, targetStat)`(在**校验器**命名空间里,和它旁边的"报错不阻断"是同一个文件的两个性格),由 `StatRuntimeSnapshot.ApplyModifiers:97` 逐 `StatType` 调用,上游两处:`PlayerRuntimeStats.cs:206`(合并后的 combinedModifiers)与 `BossPhaseController.cs:190`(阶段快照)。另两处不一致:`GetTotalDamage()`(`Entity_Stats.cs:40`)仍用旧公式 `critPower + 1` 且**无条件累加全部三种元素伤害**,只被 `Enemy_Health.GetDamage()` 用,与 `DamageSystem` 的 `1+critPower` + 单元素附加不一致;`attackSpeedMulti` 在 `MajorGroupStats` 与 `OffenseGroupStats` **重名重复**,前者才是 `GetAttackSpeedMultiplier()` 读的。

### 2.7 Damage:四段式结算,公式顺序即文档

`DamageInfo`(`readonly struct`:Source/Target/BaseDamage/SkillMultiplier/SkillId/ElementType/DamageType/Tags/IsDot/KnockbackForce)→ `DamagePipeline`(定位系统)→ `DamageSystem.Calculate:112` → `DamageResult`(FinalDamage/MitigatedAmount/IsCritical/IsKill/TriggeredTags)。

`DamagePipeline.cs:14` 就一句话概括了本项目的失效风格:`ServiceLocator.TryGet(out DamageSystem)`,**拿不到只 `LogWarning` 返 `DamageResult.None`** —— 整次攻击无声消失。

公式按代码顺序:`damage = BaseDamage × SkillMultiplier` → `+ 攻击方对应元素 Stat × ElementStatScale` → 护甲 `× ArmorDenominatorBase/(ArmorDenominatorBase + max(0, armor − armorPen))`(`DamageCalculationSO.ApplyArmor`,`TrueDamage` 跳过)→ `× GetElementMultiplier`(**`:235` 当前恒为 1f**)→ 暴击 `× (1 + critPower)`。`DamageTag.SkipCalculation` 在入口短路。
```csharp
// Assets/Scripts/Damage/DamageSystem.cs:116
if ((info.Tags & DamageTag.SkipCalculation) != 0)
{
    float rawDamage = info.BaseDamage * info.SkillMultiplier;
    return new DamageResult(rawDamage, 0f, false, false, info.Tags);
}

Entity_Stats attackerStats = ResolveAttackerStats(info.Source);
Entity_Stats defenderStats = targetHealth != null ? targetHealth.entity_Stats : ResolveDefenderStats(info.Target);
float damage = info.BaseDamage * info.SkillMultiplier;
if (attackerStats != null)
    damage += GetElementBonus(attackerStats, info.ElementType, rules.ElementStatScale);
// ... 护甲 → 元素乘数 → 暴击 → new DamageResult(damage, mitigated, isCritical, false, triggered)
```
三个要当心的:
1. **护盾实际上没减血** —— `Enemy_Health.ApplyResolvedDamage` 把吸收量加进 `mitigated` 后直接 `ReduceHp(finalDamage)`(`Enemy_Health.cs:99-104`),丢掉 adjusted 的语义;且 `RaiseDamageApplied` 用的是护盾修正前构造的 `result.FinalDamage`,飘字与真实扣血两个口径。
2. `IsKill` 是**结算后再问一次 `health.CanBeDamage()`** 推断的(`:83`),不是由本次伤害算出来的。
3. `DamageInfo.Source` 是 `object`,`ResolveAttackerStats` 只认 `Component/GameObject` —— 传纯逻辑对象(比如技能实例)时**攻击方属性与暴击静默失效**。

---

## 3. L1 战斗机制:弹道、空间查询、节拍与池

### 3.1 Projectile:命中判定完全委托 CollisionQuery,但子弹不吃攻速

`Projectile/ProjectileController.cs:9` 统一了两种表现(位移型 / 驻留型):`Tick` 每 0.02s 用 `IsHitValid` 复检目标有效性与存活,**不重新扫范围**。
```csharp
// Assets/Scripts/Projectile/ProjectileController.cs:497
private bool IsHitValid(Collider2D col)
{
    if (col == null)
    {
        return false;
    }

    if (hitColliders.Contains(col))
    {
        return false;
    }

    if (homingTarget != null)
    {
        if (col != homingTarget.collider && !IsSameEnemy(col, homingTarget.collider))
        {
            return false;
        }

        return CollisionManager.QueryMatchesRole(col, CollisionTargetMask, CollisionRoleMask);
    }
    // 驻留区分支：只按 mask 判定
    return CollisionManager.QueryMatchesRole(col, CollisionTargetMask, CollisionRoleMask);
}
```
`ProjectileRuntimeOverrides`(`ProjectileManager.cs:121`)是纯 C# struct,由 Shoot / Ice / SkillObject 三处使用 —— 子弹侧**没有** `attackRadiusMulti` 通道,`ScaleData.attackRadiusScaleMulti` 全项目无消费者。

三个坑:
- **子弹不吃攻速**:`attackSpeedMulti` 只作用于 `SkillShoot`(状态机射击路径),而玩家场景上根本没挂 `SkillShoot` —— 实际发弹的 `ShootProjectileCaster` 只读 `Cooldown` 与 `SkillManager.SetCooldownDivisor`。所以"攻速只加成一个根本不执行的组件",子弹流射速只能靠 `cooldownScaleMulti`。另注:该字段在两个 SO 里重复(`PlayerDataSO:17` / `SkillDataSO:32`),`SkillDataSO` 的那份无消费者。
- **穿透完全由数据决定**:`TryConsumeHit:590` 恒返 true,`pierce` 仅自减,`maxHitCount` 耗尽才 `Release`,且没有墙/障碍层判定 —— `ProjectileData_Ice` 配了 `pierce: 99` + `maxHitCount: 0`(无限)即"永不阻挡、无限穿透"。
- **`Release()` 无重入保护**:`OnTriggerStay2D`(`:284`,注释说明是给 kinematic 敌人兜底的备用路径)与 `Tick` 同帧各命中一次 → 第二次会 `base.Pool.Release` 他人拥有者、`Raycast` 命中自己刚重置的 collider 把位置传走、`OnProjectileExpired` 重发事件;`hitColliders` 在 Release 里被 `Clear`(`:649`)使二次命中判定不成立。同文件注释自陈"防御性兜底而非必要逻辑"。
- 另外 `ProjectileManager.Initialize` 在**场景重载时不调**(全项目仅 `GameBootstrapper:509` 与 `OnValidate` 两个入口),而 `Spawn` 在 `!isInitialized` 时直接返 null → 重进战斗场景后所有发弹静默失败。

### 3.2 Collision:三套语义重叠的扫描 API + 每敌人每帧的父链上溯

`Collision/` 只有 4 个运行时文件(399 行)但有三套语义重叠的入口:`CollisionQuery.Scan`(共享数组,无 role 过滤)/ `CollisionManager.QueryTargets`(走 Query,或走 `Physics2D.OverlapCircleNonAlloc` 分支)/ `CollisionManager.LinecastTargets`。`ScanResults`(`CollisionQuery.cs:143`)返回**共享数组本身**,注释要求"立即消费",但 `SkillContext` 的 `ChainTargets`/`ScanCircle` 都把它再拷进 scratch —— 一次技能结算产生两次拷贝。

热路径上有一条纯浪费:
```csharp
// Assets/Scripts/Collision/CollisionQuery.cs:119
for (int i = 0; i < count; i++)
{
    Collider2D col = results[i];
    if (col == null) continue;

    WallControlManager wall;
    if (!wallDetectionResolved)
    {
        wall = col.GetComponent<WallControlManager>();
        if (wall == null)
        {
            wall = col.GetComponentInParent<WallControlManager>();   // 未命中则上溯整条父链
        }

        if (wall != null)
        {
            wallDetectionResolved = true;
            currentWall = wall;
        }
    }
    // ...
}
```
两个 `out` 全被丢弃、只用返回值 bool。调用点 `EnemyController.cs:187` 每敌人每帧一次,`wallDetectionResolved` 只在 `TryDetectWall`(每次 Scan 都重置为 false)中置位 —— 所以是**每敌人每帧最多两次最坏 O(depth) 的组件搜索**,实测 1200~3600 次/秒,且整段结果除 `currentWall` 外对 `EnemyController` 毫无作用。

`CollisionDataSO`(`Config/Data/CollisionDataSO.cs:16`)被 `Wall/Enemy/Bullet/Hero/Special` **5 个 Manager 共用**,`IsInBounds`(受击方门)与 `AreRolesAllowed`(发起方门)语义重叠 —— 同一份数据里 bullet/hit 的 layerMask 与 roleMask 实际不被 `CollisionManager` 使用(那两门由 Query 与 Linecast 走);`CollisionManager.Initialize:42` 里字段覆盖 SO 时无条件 `LogInfo("已覆盖…")`,**值相同也打印**,开机日志每条碰撞配置都会出现一行"覆盖"。

**新增一条伤害通路必须同步 `CollisionRole` 位图**,否则只在 `TryDetectWall` 生效、对 `DamageRequest` 路径完全失效。

### 3.3 AutoAttack:配置链完整,驱动链已断

`AutoAttack/AutoAttackController.cs:11` 本身设计干净 —— 节奏器 + 投射物两职,纯配置驱动、无 SkillType 分支:
```csharp
// Assets/Scripts/AutoAttack/AutoAttackController.cs:42
private void Update()
{
    if (data == null) { return; }
    tickTimer += Time.deltaTime;
    if (tickTimer < data.AttackInterval) { return; }
    tickTimer = 0f;
    Fire();
}
```
但**它不是玩家普攻的驱动者**:场景上的 player 没有 `autoAttackController` 组件(`PlayerController.cs:31` 字段默认 null,`PlayerPrefab.prefab` 里也没有),全项目对它的唯一引用是 `PlayerController.cs:340` 的 `canAutoAttack = autoAttackController != null` 赋值 + `SkillContext.cs:180` 的只读消费,且**没有任何地方读 `context.canAutoAttack`**。实际驱动者是 `SkillManager.Update` 的自动施法循环。
`AutoAttackDataSO` 资产(`Resources/Config/AutoAttack/AutoAttack_Normal.asset`)的 `prefab` 与 `attackType` 因此是**永不生效的死配置**(注意 `attackRadius` 是**直径**,`attackRadius * 0.5f` 才是半径)。唯一活字段是 `attackInterval`,被 `SkillContext` 当攻速倍速倒数用。

**新增一个依赖攻速的发射路径,必须自己写 `interval / 攻速倍速`** —— `ShootSkillEffect:24` 用的就是 `runtime.Config.BaseCooldown / runtime.GetCooldownDivisor()`,完全不读 `autoData.attackInterval`。另:`AutoAttackController.Fire`(16 行)内嵌 `Physics2D.OverlapCircleNonAlloc` 与 `DamageRequest` 构造,是**独立的第二套伤害通路**(走 `DamageSystem`,不走 `DamagePipeline`),当前无调用方但一挂上就与 `DamagePipeline` 语义分叉。

### 3.4 Pool:池本身是好的,key 一半对得上(Bat 全家与飘字/特效在裸实例化)

`Pool/ObjectPool.cs:9` 的 `ObjectPool<T> where T : Component` 是标准定容池:`Queue<T> inactive`(初始容量 16)+ `LinkedList<T> activeOrder` + `Dictionary<T, LinkedListNode<T>>` 反查 + `Dictionary<T, IPoolable> poolableCache`,容量语义是 `maxCount`(`Mathf.Max(1, …)`)/`canExpand`/`overflowPolicy` 三件套。`PoolManager.cs:8` 按 key 分池,`Tick` 空实现,`HasPool`(`:66`)就是 `pools.ContainsKey`。

**配置侧是全对得上代码的 —— 之前记的"`OverflowPolicy` 开关是死的"不成立**:`RegisterEntry:228` 把三项原样转发给构造函数(`:244-250`),只额外叠了一个运行期总开关 `canExpand = entry.CanExpand && runtimeAllowPoolGrowth`,并在 `InitialCount<=0` 时退到 `runtimeDefaultPrewarm`(`:237-240`)。倒是同一函数的入口闸门值得记:`entry == null || !entry.IsValid`(`:230`,key 为空或 prefab 未指)直接 `return`,**不打日志** —— 一条配错的池会安静地不存在,之后所有 `Spawn` 返回 null。

**两边的 key 实测**:
```
GameConstants.PoolKeys(:309 四个常量) : Bullet, Enemy, DamageNumber, CombatVfx
PoolConfig.asset(11 条)              : Bullet,
                                       Enemy.Fantasy.{Bat,Boar,Wolf,Slime,Shroom,Skeleton,Golem,Troll},
                                       Enemy.Boss.{DarkKnight,WillOWisp}
```
但**取 key 的方式分两派**,结论因此不是"全落空":
- **常量派**只有两处 —— `DamageNumberController.cs:114`(`PoolKeys.DamageNumber`)与 `CombatEffectSpawner.cs:33`(`PoolKeys.CombatVfx`)。这两个 key 资产里都没有 → `HasPool` 恒 false → **静默**走回退(飘字用预建 `availableDamageNumbers` 列表,特效直接 `Instantiate`)。`PoolKeys.Enemy` 常量则根本没有消费者。
- **配置派**用 `data.PoolKey`(`EnemySpawnerManager.SpawnFromPool:307`、`ProjectileManager:194`),key 来自资产字段,与常量表无关。20 个敌人配置里:`Fantasy/` + `Boss/` 的 **10 个家族基础配置填的是家族 key,命中,真池在跑**;`EnemyData_Bat_1..5` 与 `Enemy/Special/EnemyData_Bat_*` 这 **10 个变体填的是裸 `"Enemy"`(资产里没有这条)→ 每次刷一只 Bat 都走 `Instantiate`,并且每次都打一条 `GameDebug.LogWarning`(`:318`)** —— 战斗里 Bat 是高频怪,这条既allocates又刷日志。
- `Projectile_BulletData.asset` 的 `poolKey: Bullet` 命中,是唯一"常量和配置两侧都一致"的池。

所以修 pool 的优先级不是"补常量",而是**把 10 个 Bat 变体的 `poolKey` 改成 `Enemy.Fantasy.Bat`**(或给 `Enemy.Fantasy.Bat` 条目提高 `maxCount`),再决定飘字/特效要不要建池 —— 后两者改成用配置里的 key 才能被 `PoolConfig` 管到。

---

## 4. L1 技能与 Buff

`SkillManager` 持有每技能的运行时(解锁/等级/冷却/Buff 聚合表),按帧驱动自动施法循环,并把 Buff 分流到「技能 Profile」或「玩家属性」。效果是**手写 C# 类**,数值是 **SO 驱动** —— 这个混合体决定了新增一个技能的成本。

### 4.1 核心运行时(SkillSystem/Core/ + 根文件)

**关键类型**
- `SkillSystem/Core/SkillManager.cs:13` — MonoBehaviour,挂在 Player;四张表 `runtimes` / `effects` / `buffStackCounts` / `autoCastOrder`(:23-26)
- `SkillSystem/Core/SkillRuntime.cs:6` — 单技能运行时(非 Mono):Config + BaseData + BuffProfile + 冷却
- `SkillSystem/Core/SkillContext.cs:7` — 施法上下文:目标扫描/链式/圆形查询/DamageInfo 构建,自带 scratch 缓冲
- `Contracts/SkillType.cs:43` — `SkillTypes.All`,**工作区新增**的枚举集中注册表
- `Config/Runtime/SkillRuntimeData.cs:4` — 等级表解析后的数值
- `SkillSystem/PlayerSkillManager.cs:9` — Player 上的门面,负责补挂 SkillManager/ShootSkillController/BuffManager

**运行流**
```
Awake  → RegisterEffectTypes():遍历 SkillTypes.All,逐个 SkillEffectFactory.Create → effects 表
Start  → new SkillContext(...) + UnlockSkill(shootSkillConfigId, 1) → runtimes/autoCastOrder 首次填充
Update → TickHealPassives → Shoot 特判 SetCooldownDivisor(攻速) → 遍历 autoCastOrder:
         IsUnlocked → IsCooldownReady → 有 effect → Config.AutoCast → TryAutoCast → StartCooldown
GameOver → ClearRunScopedBuffState():清 buffStackCounts + 每 runtime RebuildBuffProfile()
           + RuntimeStats.ClearRunScopedModifiers()
```

```csharp
// Assets/Scripts/SkillSystem/Core/SkillManager.cs:146
for (int i = 0; i < autoCastOrder.Count; i++)
{
    SkillType type = autoCastOrder[i];

    if (!runtimes.TryGetValue(type, out SkillRuntime runtime) || !runtime.IsUnlocked)
    {
        continue;
    }

    if (!runtime.IsCooldownReady)
    {
        continue;
    }

    if (!effects.TryGetValue(type, out ISkillEffect effect))
    {
        continue;
    }

    if (runtime.Config != null && !runtime.Config.AutoCast)
    {
        continue;
    }

    if (effect.TryAutoCast(context, runtime))
    {
        runtime.StartCooldown();
    }
}
```

**那三处硬编码枚举循环已经修掉了**。12-18 报告点名的 `for (t = 0; t <= (int)SkillType.Heal; t++)` 现在分别位于 `SkillManager.cs:187`、`Upgrade/Core/MetaSkillBuffProgressResolver.cs:32`、`Upgrade/Core/UpgradeRunPoolRules.cs:21`,全部改走 `SkillTypes.All`;全树 grep `<= (int)SkillType` / `Enum.GetValues(typeof(SkillType))` 仅命中 `SkillType.cs:56` 自身,无残留。

```csharp
// Assets/Scripts/Contracts/SkillType.cs:54
private static SkillType[] BuildAll()
{
    SkillType[] values = (SkillType[])Enum.GetValues(typeof(SkillType));
    Array.Sort(values);

    List<SkillType> usable = new List<SkillType>(values.Length);
    for (int i = 0; i < values.Length; i++)
    {
        if (values[i] != SkillType.None && !Contains(usable, values[i]))
        {
            usable.Add(values[i]);
        }
    }

    return usable.ToArray();
}
```
由枚举反射推导并排除 `None`,"忘记注册"在机制上已不可能 —— 这是本项目少数**靠机制而不是靠纪律**的扩展点。

### 4.2 效果实现(Effects/ + Shoot/ + SkillObject/ + Skills/ + Vfx/)

- `SkillSystem/Core/ISkillEffect.cs:5` — 仅 `SkillType` / `TryAutoCast` / `OnExternalCast` 三成员;所有实现的 `OnExternalCast` 都直接转发 `TryAutoCast`
- `SkillSystem/Effects/SkillEffectImplementations.cs:8` — `SkillEffectFactory`,一个 switch 建全部 7 个效果(纯 C# 类,非 SO 非 Mono);`:518` 的 `SkillAreaZone : MonoBehaviour` 是落雷持续圈
- `SkillSystem/Shoot/ShootProjectileCaster.cs:19` — 静态发弹工具:扇形 × 齐射 + `ProjectileRuntimeOverrides`
- `SkillSystem/Skills/SkillShoot.cs:11` 与 `SkillSystem/SkillObject/SkillObject_Base.cs:7`、`SkillObject_BulletSpawn.cs:10` — 标注 Legacy;前者只做目标扫描 + Animator 不发弹,后者已改为委托 Caster
- `SkillSystem/Vfx/SkillCastVfxPlayer.cs:7` — 静态闪电链池(上限 24)+ `SkillLightningLinkVfx` Shader 四边形

```csharp
// Assets/Scripts/SkillSystem/Effects/SkillEffectImplementations.cs:17
switch (type)
{
    case SkillType.Shoot:      return new ShootSkillEffect();
    case SkillType.Lightning:  return new LightningSkillEffect();
    case SkillType.Thunder:    return new ThunderSkillEffect();
    case SkillType.FireRain:   return new FireRainSkillEffect();
    case SkillType.WaterWave:  return new WaterWaveSkillEffect();
    case SkillType.Ice:        return new IceSkillEffect();
    case SkillType.Heal:       return new HealSkillEffect();
    default:                   return null;
}
```
数值侧走 `SkillDataSO`(BaseDamage/BaseCooldown/AreaRadius/AutoCast/SkillPrefab/ElementType + 等级表 `ScaleData`);Shoot 与 Ice 走 `ProjectileManager`,Ice 用 `PierceBonus = 99`、`MaxHitCountOverride = 32` 复用同一 Spawn 入口 —— **"变体靠参数不靠子类"在这里已经有了**。

### 4.3 Buff 子系统(SkillSystem/Buff/)

38 个 `SkillBuffKind`,按技能分组 + 末尾 5 个 `Global*`。`BuffManager.cs:30` 用 `buff.HasSkillBuff` 决定走 SkillManager 还是 `PlayerController.ApplyModifier`。

```csharp
// Assets/Scripts/SkillSystem/Core/SkillManager.cs:384
if (SkillBuffCatalog.IsGlobalKind(kind))
{
    if (kind == SkillBuffKind.GlobalCooldownReduction)
    {
        foreach (var pair in runtimes)
        {
            SkillBuffCatalog.Apply(pair.Value.BuffProfile, kind, tier);
        }
    }
    else
    {
        ApplyGlobalStatBuff(kind, tier);   // 攻速/伤害/暴击 → controller.ApplyModifier
    }

    GameEvents.RaiseBuffChanged(this, new BuffEventArgs(kind.ToString(), tier, 0f, player));
    return;
}

SkillType target = SkillBuffCatalog.GetTargetSkill(kind);
if (!runtimes.TryGetValue(target, out SkillRuntime runtime))
{
    Debug.LogWarning($"[SkillManager] 技能未解锁,无法应用 Buff: {kind} -> {target}");
    return;
}

SkillBuffCatalog.Apply(runtime.BuffProfile, kind, tier);
```
`SkillBuffProfile` 是扁平字段聚合表,`SkillBuffCatalog.Apply`(:91) 里 `+=` 与 `=` **混用**:半径类累加,`TrajectoryLines`/`ThunderStrikeCount`/Ice 的 `tier>=2?3:2` 是覆写封顶。`buffStackCounts`(`SkillManager.cs:25`)只服务 HUD 展示,不驱动效果。

### 4.4 扩展点与坑

**新增一个技能**:必改 5 处 —— `Contracts/SkillType.cs`(枚举)、`SkillSystem/Effects/SkillEffectImplementations.cs`(实现类 + 工厂 case)、`Core/L0/GameConstants.cs`(ConfigIds)、`SkillDataSO` 资产 + ConfigManager 注册、带 Buff 时 `SkillSystem/Buff/SkillBuffCatalog.cs:GetTargetSkill`。
另有 **7 个文件各存一份 per-SkillType switch**,漏改不报错:`MetaSkillBuffProgressResolver.cs:78`、`UpgradeOptionPresentationResolver.cs:162`、`BuffUnlockCardConstants.cs:34`、`BuffUnlockPresentationResolver.cs:139`、`BuffUnlockSkillDefinitions.cs:84`、`SkillBuffFocusPlaytestSettings.cs:109/124`、`Save/SaveMetaProgressTestUtility.cs:240`,再加 `SkillUnlockService.cs:23` 的 FallbackRules。枚举循环修好了,**散落的 switch 才是剩下那半条债**。
新增一种 Buff:4 个代码文件(`SkillBuffKind` / `SkillBuffProfile` 字段+`Reset` / `SkillBuffCatalog` 两个 case / 读取方)+ BuffDataSO 资产 + 卡池定义。

1. **Shoot 每次施法 `NotifyCast` 双发**:`ShootProjectileCaster.cs:83` 与 `ShootSkillEffect.cs:48` 各调一次,`PlayerController.cs:204-205` 每次 raise `PlayerSkillCast` + `SkillUsed` → `AudioManager.cs:322` 的音效与 `SkillShoot.cs:53` 的动画**每发子弹触发两遍**;`SkillObject_BulletSpawn.cs:64-73` 同型。
2. **全局 Buff 有四个字段是死数**:`GlobalBaseDamage` 在 `SkillManager.cs:395` 被改派 `ApplyGlobalStatBuff`,永不触达 `SkillBuffCatalog.cs:217-224` 那四个分支 → 各技能 `GetDamageMultiplier()` 实际恒为 1;`AttackSpeedBonus`/`CritChanceBonus`/`CritDamageBonus` 全项目无读点。同一段还漏掉后解锁的技能:CDR 只写给**当前已在 `runtimes` 里**的技能,而 runtime 是 `UnlockSkill` 懒创建的 —— 先买冷却缩减后解锁的技能拿到默认 1,静默不吃缩减。
3. **等级成长只有冷却生效**:`SkillRuntimeData.cs:78-89` 的 `ApplyScale` 只处理 `coolDownScaleMulti` 与 `attackSpeedScaleMulti`,`SkillScaleData.cs:16-22` 的 `damageScaleMulti`/`critChanceScaleMulti`/`critDamageScaleMulti`/`attackRadiusScaleMulti` 全树零读点 —— **SO 里配了也不改变任何数值**。另:`enableAutoCast=false` 会在 `TickHealPassives` 之前就 return(`SkillManager.cs:129-135`),把每秒回血一起关掉;落雷持续圈不池化(`:539-541` 每次 `new GameObject` + 到期 `Destroy`),与项目其余池化路线不一致。

---

## 5. L2 内容编排:波次、Boss、精英、地图事件

### 5.1 Boss:配置是死的,数值是活的

**职责**:阶段推进 + 技能时间轴编排 + Boss 专属规则(狂暴门、复活、目标策略)。

**关键类型**
- `Boss/BossController.cs:16` — 继承 `Enemy`,自持 `phaseController`/`skillRunner`,`Awake:67` 每次新建实例
- `Boss/BossPhaseController.cs:57` — 阶段表**构建后不再重读 SO**,且只读 `entry.phaseIndex`
- `Boss/BossPhaseEntry.cs:22-28` — `OnPhaseEntered` 里硬编码写血写速
- `Boss/BossSkillRunner.cs:57` — 时间轴驱动 + `skillCooldowns`;`:158` 每帧无条件重读 SO
- `Config/Data/BossSkillDataSO.cs:59` — 释放距离取**枚举名字典序**
- `Enemy/EnemySpawnerManager.cs:715` — 生成期唯一一次把 SO 灌进 runtime

阶段切换三闸口:
```csharp
// Assets/Scripts/Boss/BossPhaseController.cs:134
if (currentPhaseIndex >= phases.Count) { return false; }
if (currentPhaseIndex >= 0 && phaseTransitionTimes[currentPhaseIndex] > 0f
    && Time.time < phaseTransitionTimes[currentPhaseIndex]) { return false; }

float healthPercent = enemy.Health != null ? enemy.Health.GetHealthPercent() : 1f;
if (healthPercent > phaseEnterHealthPercent) { return false; }
EnterPhase(currentPhaseIndex + 1);
```
阶段间冷却计时基于 `phaseTransitionTimes[i]` **不扣 pause 时间**,所以暂停不能阻止阶段切换;`GetPhaseStatMultiplier`(:80) 的 `Mathf.Min(multiplier, 3f)` 让血倍率从第 3 阶段起被钳到 3x,而攻速倍率不钳。

`BossSkillRunner` 的释放条件按 type 分叉,`Targeted` 必须有 `WallControlManager.Instance`(`:120`),`Rush` 需要 `WallControlManager.Instance != null` 且 `EnemyController.CurrentWall != null`(`RushChargeAbility.cs:61`),否则静默不释放。

坑:
1. **`BossSkillType.Targeted`(技能 5)是死枚举** —— `CastTargeted`(:295) 全项目零调用者,唯一入口 `CastAtWall` 硬编码 `DamageType.Direct` 且不传 `SkillTag`;而 `BossDataSO:115` 给它生成了条目、`GameConfig:79` 注释说"5=全部 4 技能随机"(4 值数组装 5)—— 策划填了也不生效。
2. **`BossPhaseEntry` 的 hpPercent/attackMultiplier/phaseDuration 运行时从不读**,`BossSkillDataSO` 的 `damageMultiplier`/`projectileCount`/`bulletSpeed`/`phaseIndex`/`skillType` 全树零读点(后者只在 Editor 校验用),且 `CollectValidationErrors`(:67) **既不校验 targetWall 也不校验 skillType 重排**。
3. **场景里手改 Boss 参数在首次攻击后失效** —— `BossController.cs:248` 的 `ApplyScaledStats()` 用 `runtimeData.Stats` 整体覆盖,只在 `DamageEnemy`(:189)与 `OnTriggerBossFight`(:200) 调用,不是每次生成。另:狂暴门用 `remaining <= 0f`,而 `Time.phaseMaxTime = -1f` 的注释写"表示不限时长"—— `-1f <= 0` 为真,**填 -1 等于立刻狂暴**;`ReviveReviving` 状态在 `ChangeReviveState:265` 直接 return,复活动画期间 Boss 仍可被继续打死。

### 5.2 SpecialEnemy:能力按枚举位掩码创建,配置那行被注释掉了

`EnemyAbilityTag`(`Contracts/EnemyAbilityTag.cs:6`)与 `SpecialEnemyAbilityType`(`SpecialEnemy/SpecialEnemyAbilityType.cs:4`)是**两份重复的 [Flags] 枚举**,值一对一。`EnemyController.SetupSpecialEnemyMechanics`(`EnemyController.cs:256-260`)只读 tag 位掩码建能力:
```csharp
// Assets/Scripts/Enemy/EnemyController.cs:239
private void SetupSpecialEnemyMechanics(EnemyDataSO data, bool markAsSpecial)
{
    isSpecialEnemy = markAsSpecial || (data != null && data.AbilityTags != EnemyAbilityTag.None);
    RefreshAbilities();
    if (data != null && data.specialEnemyAbilityData != null)
    {
        // TODO: 通过 SpecialEnemyAbilityDataSO.Bindings 配置驱动能力创建,
        //       当前能力创建由 AbilityTags 位掩码驱动,配置暂不生效。
        // ApplyAbilityBindings(data.specialEnemyAbilityData);
    }
    // ...
}
```
`SpecialEnemyController.cs:12` **全项目零引用、从不 Awake**;`SpecialEnemyAbilityDataSO.Bindings` 是能力参数的唯一存放处,而 `GetBinding`(:36) 零调用 —— 能力全用类里的 C# 默认值:冲锋 9/1.5/2.5、护盾吸收比 0.5、召唤 `BatEnemy`/每波 2 只/上限 6、自爆 0.9/4f/2f、隐身前摇 0.6f。
配置入口 `EnemySpawnerManager.cs:591` 被 `data.specialAbility != SpecialEnemyAbilityType.None && specialEnemyConfig != null` **双条件门死** —— 当前所有 `EnemyDataSO` 资产都没配 `specialAbility`(全为 0),即使配了 `AbilityTags` 也走不到。

**唯一活着的配置入口是 `EnemyDataSO.Elite*` 六字段**(在 `EnemyController.ApplyEliteScaling:391` 直接读资产):额外生成数 / Boss 血量倍率 / 技能倍率 / 移速倍率 / 精英标记 / **tag 位掩码覆盖**(`EnemyDataSO.cs:59`,非零时**完全替换**资产里的 AbilityTags)。

**能力生命周期只有两个钩子真正生效**:`OnSpawn`(EnemyController:254)与 `OnUpdate`(经 `TickAbilities`,受性能门控)。接口声明的 `OnDeath`/`OnDamaged`/`OnWallHit` **无任何调用点**;`Enemy_Health.Die` 完全不调能力,`Shield`/`SelfDestruct` 只能靠 `OnUpdate` 轮询 hp 变化来推断。`EnemyAbilityBase.ResetForReuse:30` 也**无人调用**,靠各自 `OnDisable` 复位(SelfDestruct 漏复位,Summon/Split/Invisibility 各做各的)。

**坑**
1. `SpecialEnemyAbilityFactory.TryCreateFromConfig`(:75)与 `SpecialEnemyAbilityType` 那套枚举 API 整条**死链**,只有 `Create(AbilityTag)` 活着 —— 两套 API 语义相反,和 `GameDebug` 那个 push/pull 双版本是同一类毛病。
2. 同一敌人 `Shield + Revive` 时**护盾优先吃掉致死伤害并立即复活**,复活流程里的血量子类 `SetBaseValue(maxHp)` 会被护盾回写覆盖,`revivedOnce` 已消耗 → 真死机会只有一次。
3. `SummonOnDeath` 召唤出的蝙蝠会**继承父 enemy 的 `AbilityTags`** → 可递归召唤(`EnemySummonAbility.cs:104-105` 仅靠 `summonedBy` 链防 recursion);新增能力若忘在 `TickAbilities:271-280` 加 `enabled` 判断,会在 `OnDisable` 之后仍被每帧 tick。

### 5.3 Wave / BossPool / SpecialEnemy 配置

波次侧的关键事实:**没有 `WaveSpawnSelector` 这个类** —— 选怪策略分散在 `WaveManager` 私有方法 + `WaveProgressionConfigSO.GetXxx` + 一个 Editor-only `WaveProgressCurveUtility`。

`Managers/WaveManager.cs:11` 的推进:`Tick:82` 每帧依次调 `TrySpawnBoss():262` → `TrySpawnByInterval():205` → `TryCompleteWave():433`。完成判定**没有先后顺序**,三个条件是或运算;且现在带一整套 Boss 击败要求:
```csharp
// Assets/Scripts/Managers/WaveManager.cs:440-453
bool allSpawned = spawnedThisWave >= GetEffectiveMaxSpawnCount();
bool noAlive = spawner.AliveEnemyCount <= 0;
bool timedOut = waveElapsed >= GetEffectiveWaveDuration();
bool bossCleared = !currentWaveProfile.HasBoss || !currentWaveProfile.RequireBossDefeatToComplete ||
                   (spawnedBossPlanCount >= expectedBossCount && bossDefeated &&
                    spawner.AliveBossCount <= 0);
bool bossOnlyComplete = currentWaveProfile.HasBoss && currentWaveProfile.RequireBossDefeatToComplete &&
                        spawnedBossPlanCount >= expectedBossCount && bossDefeated &&
                        spawner.AliveBossCount <= 0;
bool allEnemiesCleared = allSpawned && noAlive && bossCleared;

if (bossOnlyComplete || allEnemiesCleared || timedOut)
{
    CompleteCurrentWave();   // :458 广播 WaveCompleted 后直接 StartWave(下一波)
}
```

> **2026-12-24 复核更正**:本段旧版描述已失效,勿再引用。旧版称完成判定「先判超时、再判剩余」、生成侧方法为 `TickSpawnIntervals:315`、完成方法在 `TryCompleteWave:399`,代码块含 `waveEndTime` / `PendingSpawnCount` / `spawnBossAfterWaveEnd` / `RunPostClearHeal()` / `enemySpawner?.ClearAllEnemies()` / `CompleteWave()`。除 `TryCompleteWave` 外,**以上符号全仓 0 命中**,行号亦全部位移。

三张配置表按 `wave <= Schedule.WaveCount` 二选一:**表驱动**(前 20 波,`WaveScheduleSO.Entries[i]` 直接给 enemyPoolConfigId + waveCountInterval + enemiesPerWave + bossEveryNWaves)或**程序生成**(第 21 波起,`WaveProceduralRulesSO` 的六条 AnimationCurve)。`maxWaves` 全代码零消费,是死配置。`WaveEnemyPoolSO` 的 `pool`/`elitePool` 运行时**完全不参与选种** —— 权重随机那套(`EnemySpawnerManager.GetRandomEnemyByWave:375`)是死代码,因为所有 `EnemyDataSO` 资产都没配 `wave`/`spawnWeight`(实测 24 个资产全为 0/1);精英同理,`IsElite = wave >= EliteStartWave` 是**唯一精英判据**,`elitePool` 里三个精英 prefab 从未进过任何生成路径。
Boss 池同样不走权重,用 `((long)(wave / n) * 7919 + poolSize * 31 + wave) % poolSize`(`WaveEnemyResolutionUtility.cs:201`)做确定性轮转,同 n 段内不重复。

**坑**
1. **`WaveEnemyPoolSO.weight` 与 `EnemyDataSO` 上的 `wave`/`spawnWeight`/`canSpawn`/`poolKey` 都不参与运行时选种**;真正生效的同名字段是 `WaveDataSO.wave`(`:21`,用作关卡进度阈值,不是波次索引)与 `WaveDataSO.spawnWeight`(`:27`)。资产里配的权重改了没反应是**设计如此**。
2. **`WaveProgressionConfigSO` 与 `WaveDataSO` 是两套并行的曲线真相源**:`WaveManager` 读前者,`EnemySpawnerManager:554` 读后者;而 `EnemyController` 的血量倍率**绕过两者**,改用 Editor-only 的 `WaveProgressCurveUtility` 按波次段写死(第 11 波起 `0.60 * (1 + 0.577*log2(w))` ≈ 9.7x)。资产曲线怎么改都不影响血量。`EnemySpawnerManager.TryCreateProceduralEntries:635` 注释声明"写入新 proceduralEntries 表而非修改 waveDataEntries"其实没发生 —— 它写的是临时 `temp`,原表不落地。
3. **三张表用 `Debug.LogError` 做控制流**:`TryResolveBossConfig:480/487`、`TryGetProceduralRule:509/514`、`CreateDefaultProgressionConfig:206` 都是"打日志 + return false/Unity 默认值",配置表缺项只在开机日志出现红字,运行时正常玩法不产生日志 —— 缺项的波次会静默不刷 Boss、血量曲线退回 1.0x。

顺带精英模式这段(**2026-12-24 复核更正**,旧版四条结论里三条已失效)。配置类实际在 `Config/Data/EliteModeConfigSO.cs:11`,不存在 `Assets/Scripts/Enemy/Elite/` 这个目录;资产 `Resources/Config/Elite/EliteModeConfig_Default.asset` **是有的**,五个倍率字段都序列化齐全(hp 1.5 / atk 1.3 / move 1.1 / atkSpeed 1.15 / eliteEnemyBonus 1.25)。两条加载路径都通:`Elite/RunDifficultyBootstrap.cs:24` 先取 `gameConfig.EliteModeConfig`、:27 用 `Resources.Load` 兜底,`UI/Panels/MainSceneBattlePageView.cs:281` 走同一条 `Resources.Load`;因为 `GameConfig.asset:24` 的 `eliteModeConfig` 是 `{fileID: 0}`,实际生效的一直是兜底那条。消费点两处:`Enemy/EnemyController.cs:386` 的 `ApplyEliteScaling()`(在 `ApplyScaledStats` 里 :379 调用)与 `Boss/BossController.cs:197`。

旧版那三条"配置失效"的判断都不成立:`ApplyToSnapshot` **有** null 检查(`EliteModeConfigSO.cs:36-39`),不会 NRE;`attackSpeedMultiplier` **被读**(:44 与 :45 各一次,精英加成分支 :52/:53 再叠一次);`projectileCountMultiplier` 全仓 0 命中(该字段从来不存在),`enemyHpMultiplier` 也已改名为 `hpMultiplier`(:14,只读包装 :23)。`hpMultiplier` 也没有被覆写 —— `ApplyScaledStats` 的顺序是 波次缩放(:364-377)→ `ApplyEliteScaling()`(:379)→ `ConfigStatBridge.ApplyToEntityStats`(:380 才写回 `Entity_Stats.majorStats.maxHp`),精英倍率排在最后。`EnemyDataSO` 上则**没有任何** `Elite*` 字段(grep 0 命中):精英标记走运行时 `Enemy.SetEliteFlag`(`EnemySpawnerManager.cs:264`、`EnemyController.cs:87`),组件由 `EnemySpawnerManager.cs:294` 在缺失时 `AddComponent<EliteController>`。

真正的问题是**入口关着**,不是配置空着:`GameConfig.asset:25` 的 `startWithEliteMode: 0` 被 `RunDifficultyBootstrap.cs:31` 原样读进 `RunDifficultyContext.IsEliteMode`,`MainSceneBattlePageView.cs:278` 在进战场前又硬写一次 `IsEliteMode = false`,而 `UI/Panels/MainMenuPanelUI.cs:152` 的精英按钮只打一行 `Debug.Log("[MainMenuPanelUI] 精英模式入口待接 EliteController。")`。于是 `EnemyController.cs:393` 的 `if (RunDifficultyContext.IsEliteMode || eliteEnemy)` 只剩后半边为真 —— **全局精英模式当前根本开不起来,只有被标记的单个精英怪会吃到 `eliteEnemyBonusMultiplier`(默认 1.25x)那一层**。要打开得同时改两处:`GameConfig` 的 `startWithEliteMode`(或把 `eliteModeConfig` 槽位接上真实资产)+ 去掉 `MainSceneBattlePageView.cs:278` 的硬写。

---

### 5.4 地图与局内事件:刷怪暂停改成"每帧从活跃列表重算"

`Map/` 4 文件 847 行 + `Map/Data/` 10 文件 291 行。`MapManager.cs` 走 `IGameSystem`(`Tick():70` 是空实现),职责就是"换地图 + 把配置写进全局状态";`GameplayEventManager.cs` 是局内随机事件的触发与到期撤销。

链路:`GameplayEventManager` 订阅 `WaveStarted`(`:130`)→ `TryTriggerEventsForType`(:208,权重累加 + `UnityEngine.Random`)→ `TryStartEvent`(:248)→ `activeEvents.Add` + **`RecomputeEventModifiers()`** → `RaiseGameplayEventStarted`;到期时 `RecomputeEventModifiers()`(`:362`)。消费侧只有一处闸门:`WaveManager.cs:212` 的 `if (ShouldPauseSpawnsForBoss() || MapRuntimeContext.PauseSpawns)`。

**12-18 报告 §3.4 那条改法换了方案**:字段仍是 `static int pauseSpawnsCount`(`MapRuntimeContext.cs:15`),但**不再靠"++ / --"配对维持** —— `ResetEventModifiers():52` 把四个事件修正全部归零,`RecomputeEventModifiers():64` 归零后遍历当前 `activeEvents` 逐个 `ApplyEventEffects` 重算。于是计数器变成**从活跃列表推导的派生态**,漏一次撤销在结构上不再可能。
配套还有一道配置校验闸门,把"永不结束又需要到期撤销"的事件直接丢掉:
```csharp
// Assets/Scripts/Map/GameplayEventManager.cs:258
// 时长 <= 0 的事件不参与 Tick 倒计时,只能靠 EndsOnWaveComplete 在波次结束时收尾。
// 若它同时带着需要到期撤销的效果(尤其 PauseSpawns),MapRuntimeContext 的修正会被永久锁死 ——
// 表现为「这一波之后再也不刷怪」,且没有任何报错。宁可丢弃该事件的持续效果,也不能锁死刷怪。
if (eventData.DurationSeconds <= 0f && !eventData.EndsOnWaveComplete && HasSustainedEffects(eventData))
{
    Debug.LogError(
        $"[GameplayEventManager] 事件 {eventData.ConfigId} 时长为 0 且未勾选 endsOnWaveComplete," +
        "但配置了需要到期撤销的效果(...)。该事件已跳过,以免刷怪被永久暂停。请补 DurationSeconds 或 EndsOnWaveComplete。");
    return;
}
```
这是本项目**少数"失败真的失败"的地方**(`LogError` + 拒绝执行),值得当作新增配置闸门时的样板。

**坑**
1. 暂停的粒度是整场战斗,不是"某个事件期间":`MapRuntimeContext` 是**进程级静态**,`Reset()` 只在 `MapManager.cs:78 Shutdown` 里调。任何绕过正常结束流程的分支都会把整场刷怪无限期锁住,全项目只有一条日志会喊。
2. `MapDataSO` 的 `BackgroundPrefab` 找不到时 `ApplyBackground` **直接 return 且不重置**,旧的 sprite 槽保持空 —— 换地图时背景静默不更新(`MapManager.cs` 内 `TryLoadSync` 那条 Addressables 分支同样只是兜底,`MapManager.cs:41` 的开关默认 Resources)。
3. 事件效果是纯乘数(`GameplayEventEffectType` 只有 `ModifySpawnInterval` / `ModifyEnemyStats` / `PauseSpawns` / `ModifyRewardMultiplier` 四种 + `SpawnElite` / `ForceWaveEnd` 两种即时效果)—— 想做"事件期间出怪种变化"这类真实内容,当前只能靠 `ModifyEnemyStats` 的乘数近似。


## 6. L3 成长:局内三选一、局外永久

### 6.1 UpgradeManager:三选一的 roll 与「4 属性 + 1 技能」循环

**职责**:roll 三个选项、应用选择、管已选等级与解锁门控,并驱动"每 4 次里前 3 次四维、第 4 次技能"的节奏。

**关键类型**
- `Upgrade/UpgradeManager.cs:23` — `RollOptions:185` / `ApplySelection:322` / `TryApplyStartupBuffs:486`
- `Upgrade/Core/UpgradeCatalogUtility.cs:218` — **选池权威**(`UpgradeCategory.Skill` 走技能池,其余走属性池)
- `Upgrade/Core/UpgradeRuleUtility.cs:74/130/141` — 槽位规则 + 四维 `MAX_DIMENSION_STAT_LEVEL = 20`
- `Upgrade/Core/UpgradeRunPoolRules.cs:113` — 技能池四重门:已解锁 / 前置满级 / 未达上限 / `IsMetaSkillBuffUnlocked`
- `Upgrade/Core/UpgradeApplicator.cs:21` — 应用侧唯一出口

```csharp
// Assets/Scripts/Upgrade/UpgradeManager.cs:252
// 每 4 次升级为一次技能升级(4k → 技能),其余三次按权重抽属性 Buff;
// 技能池为空时兜底回属性,保证不会出现空选项。
bool skillSlot =
    optionsPerRoll == UpgradeRuleUtility.SkillSlotPeriod
    && (upgradeSelectionCount + 1) % UpgradeRuleUtility.SkillSlotPeriod == 0;
if (skillSlot)
{
    UpgradeOptionSO skillOption = RollSkillBuffOption();
    if (skillOption != null)
    {
        options.Add(skillOption);
    }
    else
    {
        skillSlot = false;
    }
}

int attributeSlots = skillSlot ? totalOptions - 1 : totalOptions;
```
注意 `RollSkillBuffOption:275` **只从 `category == UpgradeCategory.Skill` 的卡池条目里取 buffId** —— 光有可 roll 的技能、卡池没配对应 Skill 选项,这一格会静默兜底成属性。

技能 tier 的来源是**存档里该 buffId 的全生涯累计次数**:`MetaSkillBuffProgressResolver.cs:60 ResolveMetaTier` = `GetTotalBuffSelectionCount(buffId) + 1`,与关卡、局数都无关。`ApplicableBuffLevels` 每次 roll 全量重建 → 天然支持"永久 Buff 改了实时生效"。

**坑**
1. **四维属性的硬上限 20 不查 unlockTable**:满级前靠 `CanReachNextLevel` 过滤,满级后 `UpgradeRuleUtility.CanSelect`(:58)因 `nextLevel(21) > 20` 直接不可选。若 `SkillUnlockTableSO` 配的解锁等级 > 20,那段配置**永远无法通过选择达成**(只能靠 startup buff 越级写入)。
2. **`UpgradeRuntimeData.isUnlocked` 只影响权重与 UI 排序,不是选择闸门** —— `CanSelect`(:74-86)与 `RollAttributeOptions`(:239-259)都只看 `CurrentLevel < maxLevel`,而 `RebuildRuntimeData`(:465)对表里每条都 `isUnlocked = IsStatUnlocked(...)`。若某 unlockTable 条目 `IsUnlocked=false`,它的等级照样继续涨、UI 照样显示为"已解锁"。
3. `TryApplyStartupBuffs:486` 与 `RefreshSkillOptions:409` 都**只判 `startupBuffsAppliedForRun` 布尔,不比较存档内容**,且 `ApplyStartupBuffChoice:559` 在 `currentLevel >= targetLevel` 时直接 return —— 永久表数值被下调后,同一 `skillUnlockTableConfigId` 的局不会回落,只有换 configId 或清标记才重算。

### 6.2 UpgradeCard:卡牌 = configId + 数量,效果固定

`UpgradeCard/UpgradeCardManager.cs:12` 是库存与发卡的单一入口(所有发卡路径汇聚于 `GrantCard:166`,`saveManager.AddUpgradeCard` 全项目只此一处)。`Meta/UpgradeCard/UpgradeCardDataSO.cs` **没有效果字段**,卡牌只有 `configId + 数量`,效果完全由 `UpgradeCardDefine`(:15) 的硬编码 switch 决定。
`UpgradeCardCatalogUtility.BuildDisplayEntries:69` 每次先 `EnsureDailyFreeGranted`(每日免费补给,按 UTC 自然日 +1 补到 `DailyFreeCount`),再遍历 `GameConstants.UpgradeCardConfigIds` 全部常量 —— **没有"注册表",加一张卡必须加常量**。消耗侧不写流水,`spendAudit` 只在 grant/convert 时记。

`Upgrade/Core/UpgradeProgressionResolver.cs:27` 与 `MetaSkillBuffProgressResolver` 并存两套 tier 算法:同一 buff 累计到第 5 次时卡池给 tier2 而元游 buff 给 tier1(前者 `ceil(count/3)`、后者 `(count-1)/upgradePerTier+1`)。

### 6.3 Meta/BuffUnlock:稳定 configId,但 6 张手抄表必须同步

`Meta/BuffUnlock/BuffUnlockService.cs:88` 用 `save.GetMetaSkillBuffSelectionCount(configId)` —— **稳定 configId 字符串,不是数组下标**。解锁判定靠对 `Meta/BuffUnlock/Data/BuffUnlockTableSO.cs:23 BuffUnlockSlot.configId` 列表做线性查找,`IsNodeUnlocked`(:179)/`GetUnlockedCountForBuff`(:188) 都以 table 为准。

因此 12-18 报告 §4.4 里那条"在数组中间插节点会让所有老玩家解锁错位"**不成立** —— 存档不按下标寻址,任意重排 `slots` 不改变任何已解锁 buff 的计数,`slotIndex` 只用于 UI 展示顺序与错误提示。代价是**节点身份被六个文件手抄了一遍**:
`BuffUnlockCatalog.cs:8` 是权威索引(静态构造把 7 个 buff × 41 个节点一次性登记);同一条 id 还要在 `BuffUnlockCardConstants.cs:9`(buffId ↔ 卡片 configId + 每卡层数,权威)、`BuffUnlockCardLogicMap.cs:8`(configId → 逻辑类型 + 参数,**只被 Editor 生成器消费**,运行时 `UpgradeCardLogicType` 字段零读点)、`BuffUnlockCardIconCatalog.cs:8`、`BuffUnlockSkillDefinitions.cs:10`、`Meta/SaveMetaProgressNormalizer.cs:15 MetaBuffUnlockIds.AllExpected`(写档裁剪 + 建缺失槽)各存一份。
`GetUnlockedCountForBuff`(:188) 会 `while (!IsNodeUnlocked(node+1)) node--` **沿列表顺序回退** —— 一个未解锁节点会让它**后面的所有已解锁节点一起失效**。这条顺序语义也写死在 Catalog 的注释里。

**坑**
1. `TryGrantRepeatedSelection:155` 把"累计次数"与"已花点数"两份账耦合:若 `save.metaSkillBuffSelectionCount[configId]` 被外部改坏(小于 spendCount),条件成立后**只递增 spendCount、不加 selectionCount**,`remaining` 恒 `>=0`,该 configId 的 spendCount 被永久钉在 selectionCount 上。
2. `SpendCount` 是 `Dictionary<string,int>` 实例字段且**无存档回读**:`GameBootstrapper.cs:516` 只 `new BuffUnlockService()` 后 `Initialize`(仅 TryGet 三个服务),重启后靠 `TryGrantRepeatedSelection` 里 `if (!SpendCount.ContainsKey(configId)) SpendCount[configId] = save.GetMetaSkillBuffSpendCount(configId)`(:144-147) 惰性回填 —— 只有 `GetBuffLevel` 路径不会回填,读出来恒 0。
3. `BuffUnlockNodeLogic` 的 5 个参数(`perStackPercent`/`upgradePerTier`/`damageScalePercent`/`maxSummonCount`/…)运行时**基本无消费者**,`skillBuffTierSums` 全项目唯一消费方是 Editor 生成器 `Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs:237`;`BuffUnlockTableSO.BuildDefault`(:82) 里的 tier/perStack(33/50 等)与 `BuffUnlockCatalog` 的 `UpgradePerTier=3`/`PerStackPercent=25` **是两套数**,靠生成器对齐,手改任一侧就分叉。

### 6.4 两套并行账本:UpgradeCatalogUtility vs UpgradeCardCatalogUtility

这是局内成长最该看懂的一张表(两者都进 roll 漏斗,来源与 tier 口径不同):

| 维度 | `UpgradeCatalogUtility`(卡池) | `UpgradeCardCatalogUtility`(卡牌) |
|---|---|---|
| tier 来源 | 元游节点解锁数 `MetaSkillBuffProgressResolver:17` | 卡配置写死 `SkillTier`(`BuildSkillOption:135`) |
| 权重来源 | `RewardPoolEntry.Weight` | 卡牌目录 `weight` |
| 前置条件 | 仅 `IsBuffSelected` 计数(`UpgradeRunPoolRules:135`) | `HasBuffCard + 同流派 + 已解锁 + 前置满级 + 未达上限`(`UpgradeCardPoolRules:154`) |
| 上限 | 每 buff `MAXBuffTier` | 每 `SkillType` 三元素合计 20(`:179`) |
| 入口 | `RollAttributeOptions` 消费 | 仅当卡池出现 `RewardType.UpgradeCard` 才进(`BuildDisplayEntries:75`) |

属性侧更简单:卡池 `Weight=0`,roll 权重由 `UpgradeProgressionResolver.GetAttributeWeight:39` 按当前等级算(衰减表 -5/-10/-15),**实际数值与 buffId 由 `StatUpgradeCatalog`(`UpgradeCardCatalogUtility.cs:20`)决定**。所以"卡池里那条 attribute 的 weight 怎么调都没反应"是**设计如此**。
新增一张卡/一个卡池条目 = **1 个代码文件 + 2 处资产**;若新增的是全新 SkillType,则代码侧 8 个文件(含 §6.3 那 6 张 id 表)。

### 6.5 存档侧的两条配对纪律

- **写档裁剪**:`Meta/SaveMetaProgressNormalizer.cs:92 TrimToExpectedIds` 把不在 `AllExpected` 白名单里的 configId **整条删除**。它只在 `SaveManager.Save`(`SaveManager.cs:176`)路径调用,`SaveImmediate` 走同一函数 —— 但 `SaveManager.AddMetaSkillBuffSelectionCount:536` 对任意传入 id 直接加计数,白名单外的 id 会在下一次保存时被静默抹掉。
- **configId 三处登记**:一个 buffId 要同时出现在 `GameConstants.ConfigIds.Skill*`、`SkillUnlockTableSO.DefaultSkillUnlockEntries` 硬编码数组、`MetaBuffUnlockIds.AllExpected`。漏第三处的后果是"计数功能正常但下次存盘被裁掉"—— **无报错,玩家进度丢失**。这是本模块最危险的一类静默降级。
### 6.6 Talent / Equipment:经济入口已修好,但没有任何 UI 能走到

**职责**:局外永久属性修正,按 `ownedLevels`/`enhanceLevels` 重建成 modifier 灌进 `PlayerRuntimeStats`,经 `PlayerController.RefreshEntityStats` 一次性全量投放。

```csharp
// Assets/Scripts/Talent/TalentManager.cs:142
public int GetMaxLevel(string configId)
{
    // ...
    TalentDataSO data = ResolveData(configId);
    return data != null ? Mathf.Max(1, data.MaxLevel) : 1;
}

public bool TryUpgrade(string configId)
{
    if (!TryGetLevel(configId, out int currentLevel) || currentLevel >= GetMaxLevel(configId))
    {
        return false;
    }
    // ... 扣费 + SetTalentLevel + Rebuild
}
```
`EquipmentManager.cs:245` 是同型代码(上限换成 `TierData.MaxEnhanceLevel`)。两边都是先判上限再扣费,`TrySpend` 失败即 return。
12-18 报告 §3.3 点名的 `!TryGet(...) && !TrySpend(...)` **已改成 `||`**,扣费正常了。

**但入口仍然是空的**:`TalentManager`/`EquipmentManager` 全部 public 方法外部调用者为 **0**,UI 只读不写;`TechPanelUI.cs:42` 那个按钮是空的 `TODO: 接入升级逻辑（扣除科技点）`,而 `Economy/ResourceType` 只有 Gold/Diamond/Energy/AdTicket —— **没有"科技点"这种货币**,这个功能缺的不是 UI,是先要定一套消耗资源。
`save.equipmentLevels`/`talentLevels` 的写入点只有 `TalentManager.cs:127`、`EquipmentManager.cs:193` 与存档迁移,`SetTalentLevel/SetEquipmentLevel` 也只被各自 Manager 的 private 路径与 `PlayerXxxContent` 调用 —— 即两条永久成长线在实机中等级恒为初始值。
唯一活的链路是 Meta 解锁:`ShopManager`/`UpgradeCardManager`/`BuffUnlockService` 读 `Meta*Unlocked` 表 → `RebuildUnlockedSkillIds:73` → `SkillUnlockService` → `SkillManager.UnlockSkill/LockSkill`(永久链路无 switch 分支,`PlayerSkillManager:82` 与 `SkillUnlockService:43` 双路都兜)。

**属性投放走两条不同管道,别混**:
```
PlayerController.ApplyModifier(configId, statType, value) → PlayerRuntimeStats.SetPersistentBuffModifier(:91)
PlayerRuntimeStats.SetTalentModifiers / SetEquipmentModifiers → RebuildSnapshot(:196) → ConfigStatBridge.ApplyToEntityStats(:39)
```
`SetEquipmentModifiers` 全项目唯一调用者是 `EquipmentManager.cs:392`,`ClearTalentModifiers` 与两个 `GetTalent/EquipmentModifiers` getter 零调用。`SkillBuffProfile` 那条是第三条通道(按 SkillType 聚合的 19 个字段),**不经 PlayerRuntimeStats**,由 Skill 效果自行读取 —— 这就是 §4.3 那四条全局字段恒为默认值的根:它落在一条没人读的本子上。

**坑**
1. **重复 configId 的后果是"静默扣费不升级"**:`TryUpgrade` 用的是聚合总等级 `TryGetLevel`(遍历全部 talent 累加),而 `SetTalentLevel`(:339)写的是第一个匹配项。同一 configId 出现两次时上限被翻倍算,写值只落第一个条目 → 实际有效等级被读低。`ConfigValidator.ValidateEntries` 只查 null,不查 configId 唯一性。
2. `PlayerEquipmentContent.cs:61` / `PlayerTalentContent.cs:57` 在 `Player.Awake` 阶段用 `FindFirstObjectByType<SaveManager>()` 取存档重建 modifier,`Initialize` 再 `Rebuild` 一遍 —— 两次都是全表 `SetBaseValue`,启动期重复计算;且若 `Player.Awake` 早于 `SaveManager.Initialize`,`TryGetLevel` 返回 0 → **首轮重建把所有 modifier 清零**,之后 `PlayerTalentContent.Initialize` 再灌一次才正常(靠 `EnsurePlayerRuntimeStats:75` 每批后跟一次 `RefreshEntityStats` 兜住)。
3. **两条等级持久化路径语义不对称**:`SaveMetaProgressUtility.SetMetaSkillBuffTier` 带"只升不降"守卫(`:27-31`),而 `SetSkillLevel`(:56) 无守卫 —— 低层技能卡可通过 `UpgradeManager.SetSelectedSkillLevel` 覆盖 meta 进度。



---

## 7. L4 表现层:UI、音频、性能、飘字

### 7.1 Audio:结构完整、当前静音

`AudioManager.cs:13` 订阅事件播 BGM/SFX,按存档设置施音量,SFX 走 AudioSource 池 + 节流 + 并发上限。`AudioChannel.cs:4` 的 Bgm/Sfx/Ui/Ambient/Boss 是**逻辑音量分组而非 Unity 总线** —— 物理只有 3 类源:bgmSource(Bgm+Ambient 共用)、bossBgmSource、池化 SFX(Sfx/Ui 共用);音量 = master × 通道量 × config.Volume,`AudioMixerGroup` 可选、无强制 Mixer。

```csharp
// Assets/Scripts/Audio/AudioManager.cs:521
float interval = config.MinIntervalSeconds > 0f ? config.MinIntervalSeconds : 0f;
if (interval > 0f && !CanPlayThrottled(config.AudioId, interval))
{
    return;
}

if (sfxPool.ActiveCount >= maxConcurrentSfx)
{
    return;
}

if (!sfxPool.TryRent(out AudioSource source))
{
    return;
}

lastPlayTimeById[config.AudioId] = Time.unscaledTime;
ConfigureSource(source, config, clip, loop: false);
source.volume = ResolveChannelVolume(config.Channel) * config.Volume;
```

**但当前是静音的,原因不是代码**:`GameConstants.cs:192` 的 `AudioDatabase = "Config/Audio/AudioDatabase"` 指向**不存在的目录**,场景里 `audioDatabase: {fileID: 0}`(BattleScene/MainScene 都是),`LoadDatabase:252` 得 null,且全项目 0 个 `AudioConfigSO` 资产。要出声得先在 `Assets/Resources/Config/Audio/` 生成 `AudioDatabase.asset`(已有 `Assets/Editor/Config/` 下的生成菜单)并填 entries。
另:`PlayMusicInternal:492-495` 的 Boss 分支不可达(`:481` 已先 `StopBossMusic()`);`AudioConfigSO.Priority` 零引用,并发满时 `:527` 直接丢弃新请求,与 Tooltip 承诺的"数值越大越不易被挤掉"相反。

### 7.2 战斗特效与飘字:池分支目前是死代码

- `Assets/Scripts/ObjectVFX/` 只有一个数据袋 `AttackInfo.cs:8`(`StatType statType` + `float value`),**没有任何生成逻辑**;真正的特效生成器在 Performance 层:`Performance/CombatEffectSpawner.cs:6`(静态)+ `PooledTimedVfx.cs:7`(`IPoolable`)。
  链路:`ProjectileController.cs:454` → `PerformanceManager.TryAcquire(CombatVfx)` 预算闸门 → `PoolManager.HasPool(PoolKeys.CombatVfx)` 借出,否则 `Instantiate` → 到期 `Recycle()` → Release 预算 + `IsManagedInstance` 判断 Despawn 还是 Destroy。
- 飘字在 `UI/DamageNumberController.cs:12`(不在 `Common/`):`SubscribeDamageApplied` → `ShowDamageNumber` → 预算 → `HasPool(DamageNumber)` → 未注册则回退本地 `Queue<DamageNumber>` + `Instantiate`。`DamageNumber.resetNumberText` 这个静态回调此前**全项目从未被赋值**导致实例泄漏,现已在 `:36-40` 修好。

```csharp
// Assets/Scripts/Performance/CombatEffectSpawner.cs:29
GameObject instance = null;
if (ServiceLocator.TryGet(out PoolManager poolManager) &&
    poolManager.HasPool(GameConstants.PoolKeys.CombatVfx))
{
    instance = poolManager.Spawn(GameConstants.PoolKeys.CombatVfx, position, rotation);
}

if (instance == null)
{
    instance = Object.Instantiate(prefab, position, rotation);
}
```
问题在数据侧:`PoolConfig.asset` 只注册了 11 个 key(`Bullet` + 10 个 `Enemy.*`),**`CombatVfx` 与 `DamageNumber` 都不在里面** → `HasPool` 恒 false,上面那段池分支每次命中都走 else, Instantiate/Destroy 抖动。补 key 是纯配置活,但顺序上要听 12-18 报告 §3.1 的裁决(先修状态机再动池)。
飘字侧另有 `recycleCallbackOwner` 静态"后进入者接管"(`DamageNumberController.cs:29-40`),场景重建期两个控制器并存时旧实例回收会进错队列;`GetDamageNumber:142-145` 只在拿不到实例时 Release 预算,拿到后由 `DamageNumber` 自己归还,两侧不配对易漏还。

### 7.3 UI

UI 是最大目录(8.7k 行 / 63 文件),但它的架构比想象的**简单且整齐**:一个 `UIManager` 持有 8 个面板引用,面板是场景物体而非 Prefab,没有面板栈、没有层级枚举、没有加载器。

**关键类型**
- `Assets/Scripts/UI/UIManager.cs:21` — `UIManager : GameEventSubscriberBase`,356 行,注释自称"UI 总线:面板注册、游戏状态驱动显隐、HUD 数值刷新入口"
- `Assets/Scripts/UI/UIManager.cs:37` — `Dictionary<string, UiPanelBase> panelById`,在 `Awake` 里由 `BuildRegistry`(:160) 从 8 个 `[SerializeField]` 面板引用登记,键是 `GameConstants.UiPanelIds.*` 字符串常量
- `Assets/Scripts/UI/Core/UiPanelBase.cs:10` — 抽象基类:`Show():56` / `Hide():79` / `ForceHideImmediate():100` / `IsVisible` / `IsRootActive`,派生钩子 `OnShow():136` / `OnHide():139`
- `Assets/Scripts/Events/GameEventSubscriberBase.cs:12` — **订阅纪律的唯一实现(注意在 `Events/`,不在 `UI/Core/`)**
- `Assets/Scripts/UI/Core/UiPanelTransition.cs` / `UiSafeAreaFitter.cs` / `UiCanvasScalerSetup.cs` / `UiTmpChineseFont*.cs` — 出场入场动画、刘海适配、Canvas 缩放、中文字体
- `Assets/Scripts/UI/Panels/` 32 个文件 + `Widgets/` 15 个 view widget(注意:`Panels/` 里只有 **8 个**继承 `UiPanelBase`,其余是挂在场景里的 Presenter/View,不走面板协议)

**订阅纪律怎么落的**:`GameEventSubscriberBase` 用 `isSubscribed` 布尔 + `OnEnable` 与 `Start` **两次**尝试订阅(因为 EventBus 在 `GameBootstrapper` 里是 #13 注册,可能晚于面板的 `OnEnable`),`OnDisable` 退订。子类只写 `RegisterHandlers` / `UnregisterHandlers` 两个抽象方法,配对由基类强制:

```csharp
// Assets/Scripts/Events/GameEventSubscriberBase.cs:41
private void TrySubscribe()
{
    if (isSubscribed)
    {
        return;
    }

    if (!ServiceLocator.TryGet(out EventBus bus))
    {
        return;          // 总线未就绪：Start() 会再试一次
    }

    RegisterHandlers();
    isSubscribed = true;
}

// Assets/Scripts/UI/UIManager.cs:73 —— 典型实现
protected override void RegisterHandlers()
{
    GameEvents.SubscribeOnGameStateChanged(OnGameStateChanged);
    GameEvents.SubscribeUiPanelOpened(OnUiPanelOpened);
    GameEvents.SubscribeUiPanelClosed(OnUiPanelClosed);
    GameEvents.SubscribeWaveStarted(OnWaveStarted);
    GameEvents.SubscribeWaveCompleted(OnWaveCompleted);
    GameEvents.SubscribeGameStarted(OnGameStarted);
    GameEvents.SubscribeResourceChanged(OnResourceChanged);
}
```

**面板生命周期**(`UiPanelBase.Show:56`):`IsVisible && IsRootActive` 早退 → `EnsureRootActive()` → `IsVisible = true` → `OnShow()` → 有 transition 且 `useTransition` 则 `PlayShow()`,否则 `SnapShown()`。`Hide()` 对称,区别是动画播完才由回调 `DeactivateRoot`,拿不到 transition 就直接 `ForceHideImmediate()`。`UIManager.HidePanel:148` 对 `WaveTransition` 这一个 id 特判走 `ForceHideImmediate()` —— 波次过渡面板不许播退场动画(流程兜底)。

**状态与显隐的唯一耦合点**是 `UIManager` 订阅的 `OnGameStateChanged`:面板切换不由状态机直接调用,而是 `GameFlowManager` 改状态 → `RaiseGameStateChanged` → `UIManager` 按当前状态同步七个面板的显隐。另有 `UiPanelOpened`/`UiPanelClosed` 两个事件(各有 7 处 Raise,是本项目 Raise 点数第二多的事件)供业务侧广播"某个面板开了"。

**表现层的另外三个入口**:`UI/BossHudPresenter.cs`、`UI/PlayerHealthBarView.cs`、`UI/SpecialEnemyHudPresenter.cs` 是 Presenter(订阅事件写 TMP/Image);`GameplayHudPresenter` + `GameplayHud{Top,Wall,SkillRail}Panel` 是战斗 HUD 的四块拼板;`MainSceneView` / `ShopSceneView` / `TechSceneView` 是主菜单侧的三个页面容器,页面内再用 `MainScenePage` + 各 `*PagePanel` 分页。

**扩展点 —— 新增一个面板的真实清单(3 个文件)**
1. `UI/Panels/XxxPanelUI.cs`:继承 `UiPanelBase`,重写 `OnShow/OnHide`,需要监听业务事件就继承 `GameEventSubscriberBase` 并实现两个 handler 方法;
2. `Core/L0/GameConstants.cs` 的 `UiPanelIds`:加一个 `const string`;
3. `UIManager.cs`:加一个 `[SerializeField]` 字段 + 在 `BuildRegistry:160` 加一行 `RegisterPanel(...)`(第 4 处若需要状态驱动显隐,还要在 `SyncPanelsToCurrentState` 里加分支)。
   面板 GameObject 需要在场景里手工挂在 Canvas 下并把 `panelId` 填成同一个字符串 —— **没有注册表扫描,三处字符串必须手抄一致**。

**风险与坑**
1. `panelById` 的键来自 `GameConstants.UiPanelIds`,而面板物体上的 `panelId` 是 **Inspector 里手填的另一个字段**(`UiPanelBase.cs:18` 的 `PanelId` 转发一个 Inspector 字段。两处不一致时 `ShowPanel(id)` 静默无事发生(`:135` 只在 `TryGetValue` 成功时动作),没有任何日志。排查"按钮点了没反应"要同时核对这两处。
2. 只有 8 个面板继承 `UiPanelBase`;其余 20 多个 `*Panel`/`*View`/`*PagePanel` 是普通 `MonoBehaviour`,自己的订阅自己配 —— 全项目继承 `GameEventSubscriberBase` 的类只有 **5 个**,`GameEvents.SubscribeXxx` 的 125 处调用点里绝大部分是手写 `OnEnable/OnDisable` 配对的,配对纪律靠人。
3. `UiCanvasScalerSetup` 在两个场景里挂载 **0 次**(代码在、场景没挂),而 `UiSafeAreaFitter` 挂了 4 次 —— 也就是说刘海适配有、Canvas 参考分辨率缩放由场景上的 `CanvasScaler` 直接配置。想改缩放基准得去场景,不要改这个类。
4. 列表构建侧仍是 `Clear()` + 逐行 `Instantiate`/`Destroy`(商店/科技/结算/签到/成就五处面板同型,无池化),进出页面会有可感知 hitch —— 这一条与 12-18 报告 §10.4 的非每帧热点一致。
---

### 7.4 Performance:子系统都写完了,但没有预算资产,四处静默放行

**必须先纠正一条误判**:这一度被读成"整套性能子系统空转,因为 `PerformanceBudget` 资产不存在"。**资产确实不存在**(全仓找不到任何 `PerformanceBudgetSO` 的 `.asset`,两个场景的 `budgetOverride` 槽也都是 `{fileID: 0}`),但代码的解析顺序不是指望那个资产:
```csharp
// Assets/Scripts/Performance/PerformanceManager.cs:213
private void ResolveBudget()
{
    activeBudget = budgetOverride;                                     // 场景槽,两个场景都是 {fileID: 0}
    if (activeBudget == null && ServiceLocator.TryGet(out ConfigManager configManager))
    {
        activeBudget = configManager.PerformanceBudget;                // → GameConfig.performanceBudget,资产里是 {fileID: 0}
    }

    if (activeBudget == null)
    {
        activeBudget = Resources.Load<PerformanceBudgetSO>(GameConstants.ResourcePaths.PerformanceBudget);
    }

    if (activeBudget == null)
    {
        Debug.LogWarning("[PerformanceManager] 未找到 PerformanceBudgetSO,预算限流与移动端配置将使用宽松默认值。");
    }
}
```
三条路全落空 → `activeBudget == null`,结论和旧报告一致:**限流、敌人降频、画质档应用、移动端限帧四件事当前都不生效**,而且只有一行受门控的 `LogWarning`。`GameConstants.cs:197` 那条 `Config/Performance/PerformanceBudget_Default` 路径指向的目录不存在,`Resources/Config/` 下确有 22 个子目录但没有 `Performance/`。

**设计本身是合格的**,恢复它只需要生成一次资产(或把 `GameConfig.performanceBudget` 槽指上):
- 并发闸门:`GetLimit():79` 在 `activeBudget == null` 时返回 0,配合 `TryAcquire` 的 `if (limit <= 0) return true` 是**全部放行**(不是全部禁止)—— 这个"0 = 不限"的语义很容易读反。
- 敌人分桶降频:`ShouldRunEnemyUpdateThisFrame` 的 `activeBudget == null → return true`,于是每个敌人每帧跑满 60 Hz,连带 §3.2 那条 `GetComponentInParent` 父链搜索一起跑满(这是本项目最大的一处纯浪费)。
- 画质与限帧:`ApplyGraphicsFromSave` 在 `activeBudget == null` 时首行 return;`targetFrameRate` 只在 `if (isMobileProfile && activeBudget != null)` 分支里设置(`:255`),叠加项目默认 `vSyncCount: 0` → **真机不限帧**,即"手机跑到烫然后降频"。
- `PerformanceManager.Shutdown:134` 置 `isInitialized = false` 后预算 API 会退回 `PerformanceBudgetSO.Default` 静态资产 —— 语义与启动期不同(启动是 null → 放开,Shutdown 是 Default → 按默认值限),这条差异要记住。
- `CombatEffectSpawner.cs:21` 的两道闸门是 `TryAcquire` + `HasPool`,前者现在恒放行、后者因 §3.4 的 key 缺失恒走 else。
- `PerformanceManager.cs:240` 的 `SyncRuntimeLogs` 会把 `GameDebug` 的开关按 `GameConfig.EnableRuntimeLogs` 再写一遍(注册序 #14 晚于 ConfigManager #1),这是 §1.8 那"三把日志开关"里的一把。

## 8. L5 元游戏:经济、商店、成就、签到、广告

### 8.1 Economy:四种局外资源的唯一读写口

`Economy/ResourceManager.cs:13`(`IGameSystem`):`GetAmount`(:69)/`CanAfford`(:181)/`TryAdd`(:253)/`TrySpend`(:295)/`TrySet`(:518)。货币是 `CurrencyType` 四种(废料金 Gold / 量子钻 Diamonds / 广告券 AdTicket / 体力 Stamina),`StaminaConstants.cs:8` 定 120 秒回 1 点、上限 30、起始 30、开局消耗 5。

体力用 UTC ticks 做**离线自然恢复**,由 `SyncStaminaRecovery`(:416) 承担,`Initialize`/`Tick`/几乎所有查询入口都会调它:
```csharp
// Assets/Scripts/Economy/ResourceManager.cs:445
DateTime lastUtc = new DateTime(lastTicks, DateTimeKind.Utc);
int recoveredPoints = (int)((now - lastUtc).TotalSeconds / StaminaConstants.SecondsPerPoint);
if (recoveredPoints <= 0)
{
    return;
}

int previous = save.energy;
int next = Math.Min(maxStamina, previous + recoveredPoints);
if (next == previous)
{
    return;
}

save.energy = next;
save.lastEnergyRecoverUtcTicks = lastUtc
    .AddSeconds(recoveredPoints * StaminaConstants.SecondsPerPoint)
    .Ticks;
saveManager.MarkDirty();
```
`TryAdd/TrySpend` → `ApplyAmount`(:479,唯一落盘写点)写 SaveData → `MarkDirty`(2s 防抖)→ `RaiseResourceChanged` → HUD/商店刷新;`TrySet`(:544) 额外立即 `SaveImmediate`。

坑:`SaveManager.Gold`/`Diamonds`(`SaveManager.cs:44/60`)是 **public setter**,任何模块可绕过 ResourceManager 直接改值且不广播,UI 不刷新;体力已满时无条件把 ticks 写成 `DateTime.UtcNow.Ticks`(:433)却不 `MarkDirty`;恢复点数纯由系统时钟差推导,**往前调系统时间可直接白拿体力**;广告券在存档里是 `int`、API 层是 `long`,靠 `Math.Min(int.MaxValue, amount)` 截断(:490)。新增货币要动 6 处(枚举 + `GetAmount` + `ApplyAmount` + `SaveData` + `ResourceChangeReason` + `FormatInsufficientFunds` 的中文名 switch)。

### 8.2 Shop:购买 + 广告补给 + 广告券兑换

`Shop/ShopManager.cs:13`(`IGameSystem`,975 行)配 `ShopCatalogSO`/`ShopItemSO`。链路:`ShopPanelUI` → `TryPurchase` → `ResourceManager.TrySpend` → `GrantReward`(发升级卡或货币)→ `RecordPurchase` 写 `shopPurchaseCounts` + `shopLastPurchaseUtcTicks` → `RaiseShopPurchased`。商品解析走 `catalog.TryGetItem`,失败回退 `configManager.TryGetShopItem`。**没有任何"货架轮换/刷新"算法** —— `ShopRefreshPeriod.Daily` 只是把限购计数按 UTC 自然日归零:

```csharp
// Assets/Scripts/Shop/ShopManager.cs:86
if (refreshPeriod == ShopRefreshPeriod.Daily)
{
    long lastTicks = ConfigIdLongPairListUtility.GetValue(save.shopLastPurchaseUtcTicks, configId);
    if (lastTicks > 0)
    {
        DateTime lastUtc = new DateTime(lastTicks, DateTimeKind.Utc);
        if (lastUtc.Date < DateTime.UtcNow.Date)
        {
            return 0;
        }
    }
}

return ConfigIdIntPairListUtility.GetValue(save.shopPurchaseCounts, configId);
```
普通商品是纯 SO 驱动(建 `ShopItemSO` + 追加 `ShopCatalog_Default.asset`);但**广告补给位与广告券兑换项不走 SO**,必须改 `TryResolveAdFreeSupply:813` / `TryResolveExchange:839` 两个硬编码 switch + `GameConstants.ConfigIds`。
坑:`TryPurchase:190-211` 扣费成功后 `GrantReward` 失败直接 return **不退费**,而同文件 `TryExchangeAdTickets:535-543` 做了回滚,两条路径行为不一致;`IsCrateItem:640-643` 用 `configId.Contains("crate")` **字符串匹配**决定是否发卡,改 ID 命名即静默退化成发金币;crate 商品资产 `rewardType: 0`(Gold) 但 `rewardConfigId: upgrade_card_pool.shop_crate_common`,实际发升级卡,而 `TryGetItemDisplay:367` 按 rewardType 渲染成"1 金币" —— 展示与实发不符。

### 8.3 Achievement / DailyReward:代码完整、数据全空

- **Achievement**(`AchievementManager.cs:13`):`SubscribeEvents:242` 订阅 7 个事件(EnemyKilled / WaveCompleted / BossDefeated / PlayerLevelUp / RunRewardSettled / ResourceChanged / SaveLoaded)累加 `save.statistics.*` → `EvaluateAchievementsForTarget` → `RaiseAchievementProgressChanged`;领奖 `CanClaim:146` 先查已领再查完成,标记在**发奖成功后**才写(`:224`),`SaveLoaded` 触发全量重评。目标类型 7 种(`AchievementTargetType`)。
- **DailyReward**(`DailyRewardManager.cs:13`):七日连续签到 + 补签,断签重置、满周期回绕;时间源 `DateTime.UtcNow`,唯一接缝是 `static GetTodayUtc():372`(注释声明可换服务器时间);**只存连续天数 `dailyRewardStreak`,不存累计**。
```csharp
// Assets/Scripts/DailyReward/DailyRewardManager.cs:133
    DateTime lastDate = new DateTime(lastTicks, DateTimeKind.Utc).Date;
    DateTime today = GetTodayUtc().Date;
    if (lastDate == today)
    {
        return save.dailyRewardStreak;
    }

    if (lastDate == today.AddDays(-1))
    {
        int next = save.dailyRewardStreak + 1;
        return next > catalog.MaxDay ? 1 : next;
    }

    return 1;
```

两个系统现在的共同状态是:**代码在、数据是空的**。`Resources/Config/Achievement/` 与 `Resources/Config/DailyReward/` 目录都不存在,`ConfigDatabase.asset:337-338` 是 `achievements: []` / `dailyRewardEntries: []`,场景里 `catalog: {fileID: 0}`,全项目 0 个 `AchievementDataSO` / `DailyRewardEntrySO` 资产 —— 成就永远 0 条可评,签到恒 `EntryNotFound`。这和 Audio 是同一个病:**`Assets/Editor/Config/` 下那 16 个生成菜单在这条仓库上没跑过**。
逻辑层面的两颗雷:**补签无幂等** —— `TryClaimDay:239-249` 对 `isMakeup` 跳过 `HasClaimedToday` 与天数匹配,`:270-274` 又不写任何"已补签"记录,`TryMakeupClaim:194` 只卡 `dayIndex >= ResolveNextClaimDay()` 上界,同一 dayIndex **可反复补签刷奖**;`OnWaveCompleted:300-303` 递增 `totalWavesCompleted` 后**漏了 `MarkDirty()`**(对比 `OnEnemyKilled:284`、`OnBossDefeated:317` 都有),该类进度可能不落盘。另外 `MapRewardToCurrency`(Achievement `:548` / Shop `:738`)的 `default => Gold` 会把 TechPoint/UpgradeCard 静默发成金币,Shop 那份还把 `Energy` 映到 `CurrencyType.AdTicket`(真正的体力是 `Stamina`)。

### 8.4 Ads:SDK 抽象 + 主备切换 + 四道 Mock 回退

结构是本项目少见的干净:`IAdSdk`(`Ads/Core/IAdSdk.cs:6`,8 成员)/ `IAdSdkFactory` / `AdSdkRegistry`(静态 Dictionary,静态构造注册 `MockAdSdkFactory` + `UnityAdsAdSdkFactory`)/ `AdRuntimeSelector`(主备重试链)/ `AdPlacementResolver`。链路:
```
UI → TryShowRewardedFor{Shop|AdTicket|UpgradeReroll|UpgradeSelectAll}
   → BuildRewardedShowChain(主用+备用去重,上限 MaxRewardedShowAttempts)
   → AdPlacementResolver.ResolveRewardedPlacement → AdSdkRegistry.TryCreate → ShowRewarded
   → OnRewardedShowFinished → 业务 GrantReward() + ApplyStandardAdRewards() → RaiseAdRewardCompleted
```
```csharp
// Assets/Scripts/Ads/AdRewardService.cs:457
PendingRewardedRequest request = pendingRequest;
pendingRequest = null;
isShowing = false;
PublishStateChanged();
RestorePrimaryNetworkAfterShow();

switch (result)
{
    case AdShowResult.Completed:
        if (request.GrantReward == null || request.GrantReward.Invoke())
        {
            ApplyStandardAdRewards();
            GameEvents.RaiseAdRewardCompleted(
                this,
                new AdRewardCompletedEventArgs(request.Source, request.ContextId, placement));
        }
```
Mock 回退有四道:config 为 null、`ShouldForceMock()`(编辑器默认 `useMockInEditor=true`)、`Normalize` 未注册网络、`ResolveFallbackNetwork` 未启用 —— 全部落到 Mock,所以编辑器里跑永远"广告成功"。
幂等只靠"回调前把 `pendingRequest` 置 null"(配合 `UnityAdsAdSdk.cs:241` 先摘回调),同一请求内安全;但 `ApplyStandardAdRewards:579-589` 对**每次**激励广告无条件叠发广告券 + 体力回满,与 Shop 补给自身的奖励(`TryClaimAdFreeSupply`)**双重发放**。另:ForceMock 时链第 2 位仍解析出真实 placement,`ActivateNetworkForShow:378` 只换 network 不换字符串;`AdPlacementResolver:40-51` 在 profile 与 Default* 全空时返回空串,UnityAds 侧 `:102` 直接判 Failed;`AdRewardSource.DailyReward`/`Generic` 零引用(没有对应播放入口)。
接新广告商 = `AdNetworkKind` 枚举 + `Providers/XxxAdSdk.cs` + `XxxAdSdkFactory` + `AdSdkRegistry` 注册 + `AdConfigSO.networkProfiles` 配 profile + 新的 `TryShowRewardedForXxx` 入口。

---

## 9. 横向规律:把上面所有模块串起来的六条线

### 线 1:默认失败方式是"静默放行",而且纪律不一致

同一个语义 —— "配置/资源缺失" —— 在四个模块里有四种处理:

| 场景 | 行为 | 定位 |
|---|---|---|
| 池 key 不存在 | `Spawn` 返回 **null,不打日志**;调用方 null-check 后 `Instantiate` | `Pool/PoolManager.cs:80` → `TryGetPool:262` |
| 池条目配错(key 空 / prefab 空) | 整条池**静默不注册**,连 null 都算"正常返回" | `Pool/PoolManager.cs:230` |
| 预算 SO 不存在 | 三条解析路径全落空 → 一行 `LogWarning`,限流/降频/画质/限帧**四件事全部放开** | `Performance/PerformanceManager.cs:213` |
| 面板 id 对不上 | `ShowPanel` 里 `TryGetValue` 失败就什么都不做 | `UI/UIManager.cs:135` |
| 总线未就绪就订阅 | `TrySubscribe` 直接 `return`,订阅静默丢失(靠 `Start` 再试一次) | `Events/GameEventSubscriberBase.cs:41` |
| 退订时 key/handler 为空 | **静默返回**(而订阅同情况 `throw`) | `Core/L0/EventBus.cs:82` vs `:67/:72` |
| 配置校验失败 | `LogError` 打完整报告,**但 `IsInitialized = true` 照样置上,一条都不拦** | `Managers/ConfigManager.cs:79-83` |
| 背景资源加载失败 | `ApplyBackground` 直接 `return`,旧槽保持空 | `Map/MapManager.cs:209` |
| 池缺失但 Prefab 在(敌人) | `LogWarning` **每次刷怪一条** + `Instantiate` | `Enemy/EnemySpawnerManager.cs:318` |
| 事件"永不结束又需到期撤销" | `LogError` + **拒绝执行该事件** | `Map/GameplayEventManager.cs:258` |
| 存档版本没有迁移步骤 | `LogError` + 补齐集合后放行(不再 `CreateDefault()` 抹档) | `Save/SaveVersionMigrator.cs:36` |

最后一行是唯一"报错且改了行为"的正解。**排查纪律**:在这个仓库里,"没反应"几乎从不抛异常,所以遇到任何静默功能先按"某处 `TryGet`/`TryGetValue` 失败"来查,并且第一步是**加日志而不是改逻辑** —— 十个这样的位置里有九个改下去会引入回归。

### 线 2:同一件事在两个地方记账(六次),只有一处修对了

| # | 第一本账 | 第二本账 | 谁读它 | 后果 |
|---|---|---|---|---|
| 1 | `StatRuntimeSnapshot`(战斗期快照) | live `XxxDataSO`(各 Manager 直查) | 两条路径并存 | 改配置后战斗内数值取决于"这条代码走快照还是走 SO" |
| 2 | `Stat.baseValue`(`Stats/Stat.cs:19`,纯容器) | `StatRuntimeSnapshot.values` + `ConfigValidator.ApplyModifiers:714` | 加成语义住在 **Validation** 里 | 读 `Stat.cs` 学不到加成规则 |
| 3 | `GameConstants.PoolKeys` 常量 | 资产里的 `poolKey` 字段 | 常量派只有 2 个消费者 | 见 [[#3.4 Pool:池本身是好的,key 一半对得上(Bat 全家与飘字/特效在裸实例化)]] |
| 4 | `UpgradeCatalogUtility` | `UpgradeCardCatalogUtility` | 两条 roll 漏斗各用一条 | 同一张卡在两条漏斗里权重/可用性可以不一致 |
| 5 | `metaSkillBuffSelectionCount`(累计) | `SpendCount`(已花,且**无存档回读**,惰性回填) | `TryGrantRepeatedSelection:155` | 前者被改坏 → 后者永久钉死 |
| 6 | `MapRuntimeContext` 静态修正字段 | `GameplayEventManager.activeEvents` | `WaveManager.cs:212` 只读前者 | **唯一修对的**:字段已降级为派生态,`RecomputeEventModifiers():64` 每波从活跃列表重算 |

第 6 条给出的样板就是其余五条的解法:**把第二本账变成第一本账的函数**(每次归零 + 遍历真相源重放),不要维护"++/-- 配对"或"两份字典同步"。同理,`StatModifierConfig.Apply`(`:49`)和 `ConfigStatBridge.GetStat` 这类**零调用者的第二套语义**应当直接删,而不是"以后可能用"。

### 线 3:身份是字符串和枚举整数,不是类型

`EventKeys` 约 70 个 `const string`、`UiPanelIds`(三处必须手抄一致)、`PoolKeys`、各表 `configId`(`enemy.bat.2`)、`SkillType` 枚举、`SaveData` 里的 `Dictionary<string,int>`。**整套代码没有任何一处用类型当身份**(没有 `readonly struct XxxId`,没有注册表扫描)。于是:
- 任何一处手抄错,编译期全绿,运行期要么静默放行(线 1)要么 NRE;
- 跨层依赖也全是静态调用(`GameEvents.RaiseXxx`、`ServiceLocator.Get<T>`、`SingletonHost<T>.Instance`),所以**"L(n) 不许引用 L(n+1)"这条规则在仓库里没有任何机器执行者**;
- `GameBootstrapper` 字段注释里的 `Register #N` 已经和实际注册序错位(`:166` 写 #13 实为 14,`:307` 写 #12 实为 13),连时序都是注释在口头承诺。

### 线 4:内容扩展成本 = 要手抄几处清单

| 想加的东西 | 要动的地方 | 处数 |
|---|---|---|
| 一个事件 | `EventKeys` + `GameEvents` 三件套 + 一个 `readonly struct` args | 3 |
| 一个 Manager | `GameBootstrapper` 字段 + `ResolveManagers` + `RegisterServices` | 3 |
| 一个 UI 面板 | 面板类 + `UiPanelIds` 常量 + `UIManager` 字段/`BuildRegistry`(+ 状态驱动分支)+ 场景物体手填 `panelId` | 3–4 + 场景 |
| 一种配置表 | `ConfigDatabaseSO` + `ConfigManager`(5 处) + `ConfigValidator` 2 行 + 资产 + Editor 生成器 | 4 |
| 一张升级卡 | 1 个代码文件 + 2 处资产 | 3 |
| **一个全新 SkillType** | 枚举 + 实现类与工厂 case + `ConfigIds` + `SkillDataSO` 资产 + `SkillBuffCatalog:GetTargetSkill`,**再加 7 个文件各存一份 per-SkillType switch** | 5 + 7 |
| 一种 Buff | `SkillBuffKind` + `Profile` 字段与 `Reset` + `SkillBuffCatalog` 两个 case + 读取方 + BuffDataSO + 卡池定义 | 4 + 2 资产 |
| 一个 BuffUnlock 节点 | `BuffUnlockCatalog`(权威)+ 5 个 id/表现/生成文件 + `SaveMetaProgressNormalizer.AllExpected` | 6 |
| 一种货币 | 枚举 + `GetAmount` + `ApplyAmount` + `SaveData` + `ResourceChangeReason` + 中文提示 switch | 6 |

**一条规律:越靠近"内容"(技能/卡牌/货币)的东西,手抄点越多;越靠近"机制"(伤害/弹道/状态机)的地方反而越干净。** 所以给这套代码加内容之前,先写一个 Editor 侧一致性校验(把所有 id 表 dump 成一张表比对)比先做重构更划算 —— 现有 `ConfigValidator` 已经是这个形状,只是它只查资产、不查"代码里的 switch 是否覆盖全枚举"。

### 线 5:asmdef 拆分的真正前置条件

**状态(2026-12-21)**:文件层准备已做完 —— `Contracts/`、`Core/L0/`、`Events/`、`Config/Data/` 建好,约 100 个 `.cs` 连 `.cs.meta` 一起 `git mv`(GUID 未变),分层违规边 242 → 139,`AB.Core` 出边 12 → 1。**`.asmref` 仍为 0**,点亮它需要先有一次 Editor 内编译(这台机器上没有 Unity 6 的可执行文件,无法验证)。细节见 `docs/version_02/asmdef_migration.md`。按线 3 和线 4,卡点从来不是"哪些类放哪个程序集",而是:

1. **静态门面跨层直连**:`GameEvents`(静态类)有 **372 处引用、分布在 66 个文件**里。实测出的解法不是搬门面而是搬词汇:把 args 与 `EventKeys` 沉进 `Events/`(归属 `AB.Config`,不是 `AB.Core` —— 门面聚合了全层类型,放进 Core 等于把整张依赖图压到最底层),`GameEvents` 的出边就从 21 降到 2。
2. **7 处 per-SkillType switch + 6 张 id 表**在拆分会暴露成编译错误,这是好事,但要先补一个"枚举全覆盖"检查,否则拆分只把静默 bug 变成红的 while 循环。
3. 第一块多米诺确实是 `ConfigManager`(11 个域都读它),但它**还没下沉** —— 它住在 `Managers/`(→ `AB.App`),独自造成 66 条 `→AB.App` 边。第二块是 `PlayerSceneAccess`(9 条,返回 `Player` 类型所以只能待在上层)。这两个不动,Phase 4 以后一刀都下不去。
4. 新增的一条经验:145 个文件构成一个互相依赖的强连通分量(文件级),所以**搬文件只能拆到 `AB.Core`/`AB.Config` 这一层**,再往上必须先做代码反向(接口下沉 / 事件化),不是菜单点击能完成的。

### 线 6:四套"代码写完、资产为空"的系统

`Audio`(无 `Resources/Config/Audio/`)、`Achievement`(同)、`DailyReward`(同)、`PerformanceBudget`(`Resources/Config/` 下 22 个子目录里没有 `Performance/`,两个场景的 `budgetOverride` 与 `GameConfig.performanceBudget` 全是 `{fileID: 0}`)。这四套的共同形状:**运行时逻辑完整、有默认值、有门控日志,只缺一个 `.asset`**,所以表现为"功能好像做了,实际全放开/全静音",CI 与 PlayMode 测试都看不出来。

最小修法不是补代码而是补**一道存在性断言**:在 `ConfigManager.Initialize` 末尾(校验报告已经在这里打)对 `GameConstants.ResourcePaths` 里的每条路径做一次 `Resources.Load` 非空检查,缺就 `LogError` 并列名 —— 这是全项目唯一还没有实现的"闸门",而它需要的东西一条不缺。

### 收尾:如果只做三件事

1. **补 4 个缺失资产 + 一道资产存在性断言** —— 半天的活,直接让 §7.1 / §7.4 / §8.3 从"静默不生效"变成"可用"。
2. **把 10 个 Bat 变体的 `poolKey` 改对**(改资产,不动代码),顺手把飘字/特效的 key 改成从配置取 —— 高频分配点少一处,日志也不再刷。
3. **把线 2 的 5 本双账改成派生**(照 `RecomputeEventModifiers` 的样子),并删掉零调用者的第二套语义 —— 这是后面 asmdef 拆分能否顺利推进的分水岭。

