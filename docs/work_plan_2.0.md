# Attack Barbarians 上线路线 Plan 2.0 实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 把 Attack Barbarians 从"骨架完整、内容与出口未接"推到微信/抖音小游戏可上线状态，产出两份文档（竞品分析、本计划）并完成任务 Phase 0-3。

**Architecture:** 按"上线阻塞项"分段（方案 A）：Phase 0 引擎与渠道地基 → Phase 1 上线必需闭环 → Phase 2 内容与调优 → Phase 3 合规与性能；关卡模式与中重度系统全部推到上线后。既有系统（`Shop/ShopManager`、`DailyReward/`、`Achievement/`、`Ads/`、`Economy/ResourceManager`、`UpgradeCard/`）全部复用，不新建并行实现。

**Tech Stack:** 团结引擎 2022.3.62t8（Phase 0 回退目标）、C#、URP 2D、ScriptableObject 配置、微信/抖音小游戏 WebGL 导出、个人主体 IAA。

**Spec:** [docs/superpowers/specs/2026-12-22-minigame-competitive-analysis-plan20-design.md](superpowers/specs/2026-12-22-minigame-competitive-analysis-plan20-design.md)
**竞品依据：** [docs/竞品分析_肉鸽解压_2026-12.md](竞品分析_肉鸽解压_2026-12.md)

## Global Constraints

- 产能：solo 程序，每周 ≤15 小时。任何任务不得设计成"等外部到货"。
- 渠道：微信 + 抖音小游戏，**个人主体**，IAA 为主。虚拟支付按"开不了"设计，留接口。
- 引擎：Phase 0 结束前仍在 Unity 6000.3.6f1 上开发；Phase 0 之后一律团结引擎。
- 关卡模式**不进首版**（用户已定）。首版只有无限生存。
- 体力门槛**砍掉**（用户已定）。不做倒计时、不做体力购买、不做体力广告回满。
- 美术：现有 Asset Store 资产包 + AI 生成，授权凭证齐（用户已确认）。
- 置信度标注沿用三档：`[已核实]` / `[推断]` / `[待验]`。
- 编译验证一律用：`"$UNITY" -batchmode -quit -projectPath . -logFile Logs/compile.log` 后 `grep -c "error CS" Logs/compile.log` 必须为 0。`$UNITY` 由执行人在开始前设成实际编辑器路径（`C:\Program Files\Unity\Hub\Editor\...` 在本机不存在）。
- 下文凡写"**跑校验器**"，意思是两件都要绿：Task 0.1 建的 EditMode 测试命令，与 `Tools → AttackBarbarians → Release Check` 菜单。测试挂了就当失败处理，不许只看菜单。

## Review Focus

设计文档未写、但会咬人的五类输入，每类在对应任务里有一条测试：

1. **广告回调重入与"看完没发奖"**：弱网或玩家中途切后台，`OnFinished` 可能不来、来两次、或来 `Failed`。预期是不重复发奖且可再次触发，不出现"广告算看完但货币没加"。→ Task 1.3
2. **存档写入失败与半截文件**：小游戏 FS 配额或写中断。预期是永远能读回上一份完整存档，不会启动即丢档。→ Task 1.2
3. **每日重置的跨天与改时边界**：签到、商店刷新、免费礼包在 UTC+8 跨天和玩家改系统时间时。预期是往后改时间不会重复领，往前改不会永久锁死。→ Task 1.6
4. **引擎降级后渲染静默失效**：URP 17→14 后 shader 或粒子不报错但不显示。预期是有一张基线截图能对照出来，而不是上线才发现黑屏。→ Task 0.4
5. **删除体力门槛后的残留引用**：`CanStartBattle` 与各 UI 的入场分支被改后，反复进出战斗、体力满/0/负值等状态。预期是不存在任何"隐式次数封顶"。→ Task 1.1

## 事实基线（本计划只建立在亲自 grep/读文件核实过的事实上）

`[已核实]` 除注明外均为 2026-12-22 在本仓库直接验证。

| 事实 | 位置 |
|---|---|
| 货币读写有单一入口 `ResourceManager` | `Assets/Scripts/Economy/ResourceManager.cs:69/97/117/181/196/228/238/253/295/518` |
| 体力**有**时间轴恢复实现 | 同上 `:140 TryGetStaminaRecoveryRemaining` + `SyncStaminaRecovery`；常量 `Contracts/StaminaConstants.cs:10/13/16/19` |
| 商店系统存在且在架 11 件商品 | `Shop/ShopManager.cs`、`Config/Data/ShopCatalogSO.cs`/`ShopItemSO.cs`、`Contracts/Shop*`、7 个 `UI/Panels/Shop*.cs`；`Assets/Resources/Config/Shop/` 下 11 件 `ShopItem_*.asset` **全部在 `ShopCatalog_Default` 里、全部 `priceAmount > 0`**（无 0 价产资源项） |
| 限购是**真追踪**，按 UTC 日期归零 | `ShopManager.cs:88-116` 读 `save.shopPurchaseCounts` + `shopLastPurchaseUtcTicks`；`:153` 据此拒买。另有广告补给内置规则 `:805-830` |
| 离线收益**真发奖** | `UpgradeCard/MetaRewardService.cs:172-185`，写 `SaveData.cs:58 lastOfflineRewardClaimUtcTicks` |
| 四个宝箱商品不会发错资源 | `ShopManager.cs:578-590`：`IsCrateItem` 分支优先于 `rewardType`，所以 `crate_*` 上那个看起来刺眼的 `rewardType: 0` 不生效 |
| **一处真实的经济配置错误** | `ShopItem_shop_gold_supply_*.asset` 的 `priceCurrency: 0` = `CurrencyType.Gold`（`Contracts/CurrencyType.cs`），即**用金币换金币、汇率 0.5**；`ShopItemSO.cs:14` 默认值正是 Gold，疑为漏改成 Diamond |
| 广告抽象层存在且完整 | `Ads/Core/IAdSdk.cs:25/32/39/44`、`AdSdkRegistry`、`AdPlacementResolver`、`AdRuntimeSelector`、`Providers/MockAdSdk` + `UnityAdsAdSdk`；`Contracts/AdNetworkKind.cs`（仅 Mock / UnityAds）、`AdPlacementType.cs`（Rewarded / Interstitial / Banner） |
| 广告调用点 4 处 | `Core/App/GameBootstrapper.cs`、`UI/Panels/MainSceneBattlePageView.cs`、`ShopSceneView.cs`、`ShopSupplySectionPanel.cs`、`UpgradePanelUI.cs` |
| 统一发奖：广告券 + 体力回满 | `Ads/AdRewardService.cs:579 ApplyStandardAdRewards()`，`:587` 发券、`:588 TryRefillStaminaFromAd` |
| 金币/钻石补充是硬编码文案 | `UI/Panels/MainSceneBattlePageView.cs:224-230` 与 `ShopSceneView.cs`，全仓 `补充入口待接入` 共 6 处 |
| 两个红点写死 true | `UI/Panels/MainSceneBattlePageView.cs:251-252`（Mail、Social） |
| "通关奖励"是 24 小时真实冷却，无可通关对象 | `UpgradeCard/MetaRewardService.cs:17 stageRewardIntervalSeconds = 86400`；文案在 `UI/Panels/MainSceneRewardPanel.cs:60/70` |
| 签到与成就系统真实注册 | `Core/App/GameBootstrapper.cs:127/133` 注册 `AchievementManager`、`DailyRewardManager` |
| **任务系统不存在** | `Meta/` 下只有 `BuffUnlock` + 一个 asmref；全仓 `CompleteTask` 0 命中，`Task` 字样仅 2 个文件 |
| 无游戏模式抽象、无 Victory 态 | `GameMode\|RunMode\|LevelConfig\|StageConfig` 全仓 0 命中；`Core/L0/GameState.cs` 枚举 10 态无 Victory |
| 波次手写内容为 0 | `Assets/Resources/Config/Wave/WaveSchedule_Default.asset:18/50/51`（`useProceduralRules: 1`、`segments: []`） |
| Boss 与特殊敌人 HUD 是死代码 | `UI/BossHudPresenter.cs`、`UI/SpecialEnemyHudPresenter.cs`：含 .unity/.prefab 全仓零引用 |
| 存档走平台无关的 File IO | `Save/SaveFileIO.cs:15 GetSaveDirectory() => Application.persistentDataPath`、`:88 File.WriteAllText` |
| 程序集拆分**已生效**，运行时代码不在 Assembly-CSharp | `Assets/Scripts/_Assemblies/` 下 8 个 `AB.*.asmdef`（App/Combat/Config/Core/Gameplay/MetaGame/Presentation/Skills）+ `Assets/Editor/_Assemblies/AB.Editor`；全仓 **48 个 `.asmref`**，`Assets/Scripts/` 下除 `_Assemblies` 外每个顶层目录都被覆盖 |
| **但没有任何测试程序集** | 无 `Assets/Tests/`，`find -iname "*test*" -name "*.asmdef"` 0 结果。所以"能建 EditMode 测试"是**便宜的事**（分层已成型，新建一个 asmdef 引用 `AB.*` 即可），不是不可能 |
| 死资产与首包负担 | `Assets/` 238MB；`Vefects` 82MB + `Spine Examples` 23MB 零引用；`Resources/UI/Fonts/NotoSansSC-Regular.otf` 7.9MB；12 个 `.wav` 14.4MB |
| 无计算着色器/VFX Graph | `.vfx` 0 个；`ComputeShader`/`ComputeBuffer`/`AsyncGPUReadback` 在 `Assets/Scripts` 0 命中 |
| 引擎回退有脚本与对照表 | `docs/tuanjie_to_unity6_migration.md`（记录当初**只改元数据不含业务代码**）、根目录 `GuidDump.tsv` 268KB、`Tools/fix_tuanjie_meta.py`、`Tools/TuanjieGuidDump.cs` |

**一条纪律**：本轮一份自称"只读盘点局外运营侧"的报告**虚构了整套文件**（`EconomyManager.cs`、`TaskPagePanel.cs`、`TaskManager.cs`、`DailyPurchaseLimitTracker.cs`、`ShopConfigurator.cs`、`ShopConfigSO.cs`、`AdService.cs` 全部 `find` 无结果；`CompleteTask`、`DailyPurchase`、`RefreshRewards` 全仓 0 命中），并给出一个方向相反的定性（"商城已落地、缺的是假反馈"）。真实情况是限购/离线收益/宝箱/解锁卡消耗都成立，缺的是整个任务线与埋点。**带行号的引用不等于核实过。** 每个任务动手前先 `find`/`grep` 复核它引用的名字；查不到就按新建设务处理，不要"照着改"。

---

## Phase 0 · 引擎与渠道地基

目标：在团结引擎上能编译、能进两场景、能出小游戏包，并且知道存档和首包这两笔债的真实大小。**Phase 0 的三条 `[待验]` 未关掉之前，不开始 Phase 1。**

### Task 0.1：建立验收通路（EditMode 测试程序集 + 发布前自检菜单）

后续所有任务的"验证"都走这里。分层已经成型（8 个 `AB.*` + 48 个 `.asmref`）而测试程序集为 0，所以**建测试是便宜的事**；能写成 `[Test]` 的就不写成菜单脚本。

**Files:**
- Create: `Assets/Tests/EditMode/AB.Tests.EditMode.asmdef`
- Create: `Assets/Tests/EditMode/ReleaseCheckTests.cs`
- Create: `Assets/Editor/ReleaseCheck/LaunchReadinessChecker.cs`（只放"必须开编辑器才能测"的部分：场景表、GUID、资产引用）

**Interfaces:**
- Produces: `LaunchReadinessChecker.RunAll() : int`（失败项数，0 = 全通过）；菜单 `Tools → AttackBarbarians → Release Check`；EditMode 测试入口 `"$UNITY" -batchmode -runTests -testPlatform EditMode -projectPath . -testResults Results/editmode.xml`，用 `grep -oE '"total":"[0-9]+"|"passed":"[0-9]+"|"failed":"[0-9]+"' Results/editmode.xml | head -3` 读结果
- 建 asmdef 时 `references` 填 `AB.Core`、`AB.Config`、`AB.App`、`AB.MetaGame`、`AB.Combat`、`AB.Gameplay`、`AB.Presentation`、`AB.Skills`，`optionalUnityReferences` 含 `TestAssemblies`，`includePlatforms` 只 `Editor`
- **若团结引擎下这个 asmdef 编译不过**（分层残留问题见 `docs/version_02/asmdef_migration.md`），删掉它、只保留自检菜单，并把本计划后续所有 Step 里的"测试"降级为菜单断言——这是一条允许的降级，不是失败

- [ ] **Step 1：建 EditMode 测试程序集，写两条断言**
  `Guids_All_Meta_Files_HaveValidHexGuid()`（扫 `Assets/**/*.meta`，`guid:` 必须是 32 位小写 hex）与 `BuildScenes_ContainOnlyTwoGameScenes()`（`EditorBuildSettings.scenes` 恰好 `MainScene` + `BattleScene`）。跑一次批量测试命令。
- [ ] **Step 2：确认其中一条是 FAIL 的**
  预期场景那条 FAIL——仓库里还挂着 `Assets/Vefects/Zap VFX URP/_ Extra/Scenes/`、`Assets/Settings/Scenes/URP2DSceneTemplate.unity`、`Assets/Azure Will-o'-Wisp/` 这些包内场景。**这一步的意义是证明通路真的会报错**，否则后面所有"跑测试"都是空话。
- [ ] **Step 3：把 Build Settings 清成只含两场景，重跑到全绿**
- [ ] **Step 4：加自检菜单 `LaunchReadinessChecker`**，把 Step 1 里两条与"必须开编辑器"的检查搬进去（GUID 扫描可以留一份在测试里，两边口径以测试为准）
- [ ] **Step 5：提交** `git add Assets/Tests Assets/Editor/ReleaseCheck EditorSettings/EditorBuildSettings.asset && git commit -m "test: 建立 EditMode 测试程序集与上线前自检清单"`

### Task 0.2：反向元数据迁移（Unity 6 → 团结引擎）

**Files:**
- Create: `Tools/reverse_meta_to_tuanjie.py`
- Reference: `Tools/fix_tuanjie_meta.py`（正向脚本，复用它的 YAML 引用扫描与报告结构）、`GuidDump.tsv`、`docs/tuanjie_to_unity6_migration.md`

**Interfaces:**
- Produces: `python Tools/reverse_meta_to_tuanjie.py --dry-run` 输出报告；`--apply` 执行。报告字段必须与正向脚本一致：非法 guid 数、重复 guid 数、解析不到的引用数、仍带 `tag:unity3d.com` 的文件数。

- [ ] **Step 1：先只做一件事——证明 `GuidDump.tsv` 能双向解释**
  取 `ProjectSettings/EditorBuildSettings.asset` 里 MainScene 的 guid 与 `PoolConfig.asset` 里 `Enemy.Boss.WillOWisp` 的 guid（migration 文档 §1 记录的两条已知配对），在 `GuidDump.tsv` 里反查它们的资产路径，确认 `--dry-run` 报出的"引用解析不到数"为 0。**这一步不通就不要写后面的代码**，说明对照表对不上当前状态，必须先停下来查。
- [ ] **Step 2：写 `--dry-run`：只出报告不改盘**
  要覆盖：`.meta` 的 guid 形式判定、`.unity/.prefab/.asset/.mat/.controller/.anim` 里的引用是否需要回写、`tag:unity3d.com,2011:` → `tag:yousandi.cn,2023:` 的待改文件清单。**团结引擎侧究竟该写 hex 还是 base64 尚未确定**（migration 文档 §1 明确写了 base64 无法离线反推），所以脚本先按"保持 hex 不动、只准备标签与引用"实现，把 base64 那一路留成 `--emit-base64` 的显式开关，等 Task 0.3 的实测结果再决定。
- [ ] **Step 3：在工程副本上 `--apply`，跑 Task 0.1 的校验器**
  预期：GUID 检查仍 PASS，重复 guid 数 0。
- [ ] **Step 4：提交** `git commit -am "chore(engine): 新增团结引擎反向元数据脚本"`

### Task 0.3：引擎切换与 missing script 归零

**Files:**
- Modify: `ProjectSettings/ProjectVersion.txt`（由编辑器写入，不手改）
- Modify: `Packages/manifest.json`

- [ ] **Step 1：确认团结引擎 2022.3.62t8 在这台机器上装得回来**
  这是 Phase 0 的隐形门，没人验过。装不上就立刻停下来——那意味着"回退引擎"这条路走不通，Plan 要回到"Unity 6 直出 WebGL"或"改走海外"。
- [ ] **Step 2：降级包到 2022.3 对应版本线**
  需要动的：`com.unity.render-pipelines.universal` 17.3.0 → 14.x、`com.unity.inputsystem` 1.18.0 → 1.7.x、`com.unity.2d.*` 13.x → 7.x/9.x 线、`com.unity.cinemachine` 3.1.8 → 2.x、`com.unity.serialization` 与 `com.unity.logging`（2022.3 无此包，需移除并改回 `UnityEngine.*` 用法）、`com.unity.ads` 4.22.0 **移除**。每条降级在 commit message 里单独一行说明。**具体版本号以编辑器给出的兼容版本为准，不要照抄本行。**
- [ ] **Step 3：用团结引擎打开工程，统计 `The referenced script ... is missing` 的条数**
  预期 0。非 0 就把每条的 GUID 抄下来回 Task 0.2，不要在这里手工补引用。
- [ ] **Step 4：两场景都能进、都能跑 60 秒不报错**
  MainScene 进 BattleScene 打一波，控制台红字必须为 0。
- [ ] **Step 5：提交**

### Task 0.4：渲染回归基线（对付"静默失效"）

**Files:**
- Create: `docs/基线截图/README.md` 与切换前后各一张对照截图（MainScene、BattleScene 战斗中、Boss 出场、升级三选一）

- [ ] **Step 1：切换引擎前，抓 4 张基线截图存档**（若已在 0.3 之后才发现没抓，回到本步重来，这一条不能省）
- [ ] **Step 2：切换后同样机位再抓 4 张，逐张对照**
  重点看 `Assets/Graphics`（71MB，GUID 反查有 11 处真实引用）与特效：**不报错但不显示**是这一类故障的唯一表现。
- [ ] **Step 3：把差异写进 `docs/基线截图/README.md`，逐条标"已修/接受/待修"**
- [ ] **Step 4：提交**

### Task 0.5：小游戏导出与两条债的实测（原 spike 的正式化）

`[待验]` 的三条在这里一次性关掉。步骤细节沿用 [docs/spike_小游戏导出可行性.md](spike_小游戏导出可行性.md)，但注意其中"引擎路线"一节已被"回退团结引擎"取代，只取它的导出与瘦身部分。

- [ ] **Step 1：出 WebGL 最小包**（一个按钮 + 一个文本），记录编译耗时与产物三件套大小
- [ ] **Step 2：出真实两场景包**，记录 `data` / `wasm` / 资源体积；记下 `Assets/Settings/Renderer2D.asset` 上挂的 Renderer Features 名单（`Decal`、`Screen Space Shadows` 一类在 WebGL 上不支持）
- [ ] **Step 3：瘦身三刀后重出包**——删 `Vefects` + `Spine Examples`（合计 105MB，已验证零引用）、`NotoSansSC` 子集化（7.9MB）、12 个 `.wav` 转压缩格式（14.4MB）。记录每一刀之后的包体
- [ ] **Step 4：真机预览跑一次战斗，专门验存档落盘**：进战斗 → 退出 → 重进，`save.json` 必须还在。**这一格是本任务的全部意义**；不能落盘就先修它，Phase 1 一切后移
- [ ] **Step 5：把五个数填回 spike 文档第 3 节的表，并据此更新本节事实基线**
  首包 ≤额度 = 是/否、真机帧率、存档存活、首屏加载。填完这份 Plan 的排期估算才算有据。

### Task 0.6：个人主体的虚拟支付政策核验 `[待验]`

- [ ] **Step 1：登录微信与抖音小游戏后台，确认个人主体是否开放虚拟支付/内购**
- [ ] **Step 2：结论写进竞品分析 §3 结论 3 与 Plan 的 Task 1.8 验收**
  开不了 → Phase 1 商城只保留"广告券兑换"一条腿（`ShopAdTicketExchangePanel` 已存在，是现成落点），钻石直购全部推后。开得了 → 才允许排 IAP 任务。

---

## Phase 1 · 上线必需闭环

目标：删掉所有"点了没反应"和"说了没做"的地方，并让广告在真渠道跑通一次。**这是整个计划里唯一不能压缩的一段。**

### Task 1.1：删除体力门槛

**Files:**
- Modify: `Assets/Scripts/Economy/ResourceManager.cs:97/117/140/196`（`GetMaxStamina`、`IsStaminaFull`、`TryGetStaminaRecoveryRemaining`、`CanStartBattle`）
- Modify: `Assets/Scripts/Contracts/StaminaConstants.cs`
- Modify: `Assets/Scripts/UI/Panels/MainSceneBattlePageView.cs`（开局前置校验与体力 UI）
- Modify: `Assets/Scripts/Ads/AdRewardService.cs:588`（`TryRefillStaminaFromAd` 调用随门槛一并下线）

**Interfaces:**
- Produces: `ResourceManager.CanStartBattle(out string failureReason)` 语义改为"恒可开局"（除存档未就绪）；`CurrencyType.Stamina` 保留枚举值以兼容旧存档，但不再参与任何校验

- [ ] **Step 1：先加一条会失败的检查到 `LaunchReadinessChecker`**
  `CheckNoStaminaGate()`：在 BattleScene 里把 `energy` 连续设成 `0` / 上限 / 负值三种状态，各调一次 `CanStartBattle`，三种都必须返回 true。预期 FAIL（当前 `energy < BattleEntryCost` 会 false）。
- [ ] **Step 2：改实现让三种状态全部通过**
  保留 `energy` 字段的读写兼容（老存档要能读进来），把校验短路。`SyncStaminaRecovery` 与其计时字段一并停用，不要留着空转。
- [ ] **Step 3：清 UI**——大厅体力条、"+"入口、倒计时文本全部删除；入口按钮在任何体力值下都可点
- [ ] **Step 4：跑校验器与两场景冒烟，提交**

### Task 1.2：存档写入改为可失败安全

**Files:**
- Modify: `Assets/Scripts/Save/SaveFileIO.cs:15/88`
- Create: `Assets/Scripts/Save/IPlatformFileAccess.cs` + `Assets/Scripts/Save/UnityFileAccess.cs` + `Assets/Scripts/Save/MiniGameFileAccess.cs`

**Interfaces:**
- Produces: `IPlatformFileAccess.WriteAtomic(string path, string content) : bool`、`Read(string path) : string`（失败返回 null，不抛）；`SaveFileIO.Save(SaveData) : bool` 现在返回成功与否

- [ ] **Step 1：写校验项 `CheckSaveSurvivesFailedWrite()`**
  模拟"写一半失败"（临时把 `WriteAtomic` 指向一个必然失败的路径），随后 `Load()` 必须能读回**上一份完整**存档，而不是空档或半截 JSON。预期 FAIL。
- [ ] **Step 2：实现双文件 + 校验**
  `save.json` 与 `save.bak.json` 交替写，读时选新且可解析的那份。`MiniGameFileAccess` 留空实现占位，Task 1.3 之后接真平台 API。
- [ ] **Step 3：把 `SaveManager.MarkDirty/SaveImmediate` 的调用点检查一遍**：解锁路径（`Meta/BuffUnlock/BuffUnlockService.cs` 的 `TryUnlockNext`）里已有 `SaveImmediate()`，确认它现在会检查返回值并在失败时重试一次
- [ ] **Step 4：跑校验器，提交**

### Task 1.3：小游戏渠道广告 provider 与完整点位

**Files:**
- Modify: `Assets/Scripts/Contracts/AdNetworkKind.cs`（增 `WeChatMiniGame`、`DouyinMiniGame`）
- Modify: `Assets/Scripts/Ads/Core/IAdSdk.cs`（增 `ShowInterstitial` / `ShowBanner` / `HideBanner`，与已存在的 `AdPlacementType` 三值对齐）
- Create: `Assets/Scripts/Ads/Providers/WeChatAdSdk.cs`、`DouyinAdSdk.cs`
- Modify: `Assets/Scripts/Ads/AdRewardService.cs`、`Ads/Core/AdSdkRegistry.cs`、`AdRuntimeSelector.cs`

**Interfaces:**
- Produces: `IAdSdk.ShowInterstitial(string placementId, Action<AdShowResult> onClosed)`、`ShowBanner(string placementId) : bool`；`AdRewardService.TryShowRewardedForRevive()`、`TryShowRewardedForSettlementDouble()`、`TryShowRewardedForFreeCrate()`
- Consumes: Task 1.2 的 `IPlatformFileAccess` 所在的平台层约定（同一套平台判定入口）

- [ ] **Step 1：校验项 `CheckAdIsIdempotent()`**
  对同一个 `AdRewardSource` 连续投递两次 `Succeeded` 回调，奖励只发一次；投递一次 `Failed` 后允许再次发起且第二次成功时正常发奖。预期 FAIL（当前 `ApplyStandardAdRewards` 无去重）。
- [ ] **Step 2：在 `AdRewardService` 加一次性令牌**：以 `source + contextId` 为键，回调入口判重
- [ ] **Step 3：`WeChatAdSdk` 实现激励视频**（微信端走 `WeChatWASM` 的 `WX.CreateRewardedVideoAd`），`AdRuntimeSelector` 按 `Application.platform == WebGL` + 平台宏选择 provider；`MockAdSdk` 保持编辑器可用
- [ ] **Step 4：补三个点位入口（复活 / 结算翻倍 / 免费宝箱）并在 UI 上接上**
  点位密度按竞品分析 §5 处方 3：**不做体力购买点位**。
- [ ] **Step 5：Banner/插屏接口先建实现留空 + 一条 `NotImplementedException` 保护日志**，真机验证在 Task 3.x 做，此处不阻塞
- [ ] **Step 6：跑校验器，编辑器内用 Mock provider 全流程点一遍，提交**

### Task 1.4：Boss 与特殊敌人反馈接通

**Files:**
- Modify: `Assets/Scripts/UI/BossHudPresenter.cs`、`Assets/Scripts/UI/SpecialEnemyHudPresenter.cs`
- Modify: `Assets/Scenes/BattleScene.unity`（挂接与预制体）

- [ ] **Step 1：校验项 `CheckBossHudAlive()`**：两个 Presenter 必须至少被一个 `.unity` 或 `.prefab` 引用。预期 FAIL（当前全仓零引用，是死代码）
- [ ] **Step 2：把血条接上伤害事件流**，Boss 出场时显示、离场时隐藏；特殊敌人用同一份实现，靠参数区分
- [ ] **Step 3：跑校验器 + 打一次 Boss 冒烟，提交**

### Task 1.5：把三处"说了没做"的文案与事实对齐

**Files:**
- Modify: `Assets/Scripts/UI/Panels/MainSceneBattlePageView.cs:224-230/251-252`
- Modify: `Assets/Scripts/UI/Panels/ShopSceneView.cs`（`补充入口待接入` 三处）
- Modify: `Assets/Scripts/UI/Panels/MainSceneRewardPanel.cs:60/70` 与 `MetaRewardService.cs:17` 的对外文案

- [ ] **Step 1：校验项 `CheckNoStubCopy()`**：`grep -rn "待接入\|敬请期待\|入口已接入" Assets/Scripts --include=*.cs` 结果必须为空。预期 FAIL（当前 6 处 + `通关奖励入口已接入` 1 处）
- [ ] **Step 2：Mail 与 Social 红点改为真实数据**；没有数据源的就先不显示红点，**不要写死 true**
- [ ] **Step 3：金币/钻石"+"入口改为走已存在的 `ShopAdTicketExchangePanel`**（广告券兑换是现成路径），不再是提示文本
- [ ] **Step 4："通关奖励"改名**：首版没有可通关对象，按平台口径改成"每日奖励"之类与实际冷却相符的说法，冷却逻辑（`86400`）不变
- [ ] **Step 5：跑校验器，提交**

### Task 1.6：每日重置边界与最小埋点

**Files:**
- Modify: `Assets/Scripts/DailyReward/DailyRewardManager.cs`、`Achievement/AchievementManager.cs`、商店刷新相关
- Create: `Assets/Scripts/Core/Analytics/`（最小实现，接口先于平台）

- [ ] **Step 1：校验项 `CheckDailyResetBoundaries()`**：把系统时间往后调 1 小时，签到不能可重复领；往前调 3 天，次日必须照常可领而不是永久锁死。预期 FAIL 或部分 FAIL
- [ ] **Step 2：统一"今天"的判定入口**，所有每日逻辑（签到、商店刷新、免费宝箱次数）走同一个函数，按 UTC+8 取日界，禁止各自读 `DateTime.Now`
- [ ] **Step 3：定义漏斗事件**（6 个就够）：`app_start`、`run_start`、`run_end`、`ad_show`、`ad_complete`、`next_day_return`。落地先写本地环形缓冲 + 平台上报占位，不做后端
- [ ] **Step 4：跑校验器，提交**

### Task 1.7：任务/成就推进线（当前不存在，是新建）

**Files:**
- Create: `Assets/Scripts/Meta/Task/`（本目录当前只有 `BuffUnlock`；`CompleteTask` 全仓 0 命中，**不要按"已有系统"去改**）
- Modify: `Core/App/GameBootstrapper.cs`（注册，参照 `:127` 的 `AchievementManager` 写法）

- [ ] **Step 1：先只做一类任务、一条能玩的**：`击杀 N` 或 `通关波次 N` 这类已被 `GameEvents` 覆盖的统计型任务，从结算面板可领
- [ ] **Step 2：校验项 `CheckTaskProgresses()`**：打一局击杀若干后 `CanClaimToday` 必须为 true，领完变 false
- [ ] **Step 3：与成就解耦**：`AchievementManager` 只做统计与最高纪录，奖励发放只走任务线一处，避免同一份奖励两条路径
- [ ] **Step 4：跑校验器，提交**

### Task 1.8：商城配置纠错与纯 IAA 下的最小闭环

**Files:**
- Modify: `Assets/Resources/Config/Shop/ShopItem_shop_gold_supply_{low,std}_{single,ten}.asset`（`priceCurrency`）
- Modify: `Assets/Scripts/Shop/ShopManager.cs`、`Config/Data/ShopItemSO.cs`（仅当校验暴露新问题）
- 依赖 Task 0.6 的结论

- [ ] **Step 0：先修那一处已核实的配置错误**
  4 件 `gold_supply` 商品的 `priceCurrency: 0` 让"金币买金币"成为 0.5 汇率的纯损耗。改成 `Diamond` 后重算一遍汇率是否与其它商品自洽（现值：`gold_pack_small` 10 钻 → 500 金，即 50 金/钻；`gold_supply_std_single` 若按钻石应为 25000 金 → 定 500 钻上下）。**这一步需要一次数值判断，不要机械替换。**
- [ ] **Step 1：校验项 `CheckShopConfigSane()`**，三条断言一次跑完现有 11 件商品：
  ① 不存在 `PriceCurrency == 奖励货币` 的商品（Step 0 那类错误）；② `RewardType` 是 Gold/Diamond/Energy/AdTicket 时 `RewardConfigId` 必须为空，是 UpgradeCard 时非空——除非走 `IsCrateItem` 分支（`ShopManager.cs:640`），那类以 configId 为准；③ `PriceAmount == 0` 且产出正资源的商品必须为 0 条（当前已为 0，作为回归护栏）。
- [ ] **Step 2：若个人主体开不了虚拟支付——把所有钻石直购条目改为广告券或金币兑换**，不留"购买"按钮指向一个什么都不做的分支。注意现成落点已经很多：`ShopAdTicketExchangePanel`、`TryResolveAdFreeSupply`（`:805-830`，三个广告补给位）
- [ ] **Step 3：跑校验器，把违规修到 0 条，提交**

---

## Phase 2 · 内容与调优（任务清单 + 验收，不给步骤）

验收总则：**每一条都要能在一局里被玩家看见**，只加不加不动的不算完成。

| # | 任务 | 验收判据 |
|---|---|---|
| 2.1 | 波次编排从纯程序化改为"分段 + 程序化兜底"：填 `WaveSchedule_Default.asset` 的 `segments` | 前 10 波有可感知的节奏（第 5、10 波有变化），而不是平滑曲线 |
| 2.2 | 敌人配置收口：`enemy.bat.2`~`.5` 四个零引用孤儿要么进表要么删 | 配置数与被引用数的差 = 0 |
| 2.3 | 三条可命名进化链（构筑目标感） | 玩家能在结算面板看到"下一步进化成什么"；依据竞品分析结论 2 |
| 2.4 | 把"守城墙"叙事改成"清屏割草"：HUD 与结算突出击杀数/连击/屏幕清空 | 结算面板第一眼看到的是输出成果而不是剩余城墙 |
| 2.5 | 4 张地图与多套波表（对标向僵尸开炮的地图系统） | 选图后战斗构成有区别 |
| 2.6 | Boss 战三阶段与技能可读化（现有 3 个 BossData） | 每阶段有明显节拍变化 |
| 2.7 | 首包内容预算：定死"首包放什么、什么走远程" | 有一条写在文档里的清单，Task 0.5 的实测数与它对得上 |

## Phase 3 · 合规与性能

| # | 任务 | 验收判据 |
|---|---|---|
| 3.1 | 平台资质与备案材料归档（个人主体，含 Asset Store 授权凭证清单） | 后台所需材料一次交齐，素材授权可追溯 |
| 3.2 | 实名/防沉迷与年龄提示按平台要求接入或确认无需 | 平台侧无阻塞提示 |
| 3.3 | 文案与内容合规自查：逐条排查"功能未闭环但文案已承诺" | 全文 `grep` 无未兑现承诺 |
| 3.4 | 真机性能与包体：中端机战斗中 ≥45fps，首屏 ≤ 平台额度 | Task 0.5 的表在这里被达标 |
| 3.5 | 数据看板：6 个漏斗事件能出报表 | 上线第一天能自己回答"卡在哪一步" |

## Phase 4+ · 上线后迭代（只给顺序与触发条件）

关卡模式为第一个大版本（`Victory` 态、`RunProgressData.currentLevel` 接活、选关 UI、按关卡参数的波次与星级）。之后的每一批都必须由数据触发，**不做无信号的排期**：

| 顺序 | 主题 | 开启条件 |
|---|---|---|
| 4.1 | 关卡模式大版本 | 上线后首周次留 > 25%，值得加深长线 |
| 4.2 | 周活动与赛季化 | 4.1 后，DAU 有稳定回流曲线 |
| 4.3 | 更多技能与敌人 | 单局平均时长 < 5 分钟（内容消耗过快） |
| 4.4 | 收集图鉴与外观 | 3.5 显示付费/广告集中在少数点位 |
| — | 公会 / 跨服 / 战令 / 副将 | **不默认排期**，见设计文档 §7 纪律 |

---

## 排期粗算与最坏情况

按 ≤15 小时/周：Phase 0 约 4-6 周（**包降级实测是唯一可能翻倍的一项**）、Phase 1 约 12-16 周（其中 Task 1.7 任务线是**从零新建**，不是接线，占了大半）、Phase 2 约 8-12 周、Phase 3 约 3-4 周。前期合计 **约 7-9 个月**。这些数没有一个是实测来的，Task 0.5 做完要回来改这张表。

两个会推翻本计划的分支：Task 0.3 Step 1 装不回团结引擎；Task 0.5 Step 4 存档不能落盘。任一发生，Plan 2.0 作废重来，不要就地绕。
