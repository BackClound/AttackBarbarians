# AI 提问模板 · AB 仓专用

> 把外面流传的 10 条「神仙提示词」压成 4 条，并按本仓库的实际坑改写过。
> 结论进文档：这 4 条 + 文末两张表是长期有效的部分，正文里的行号会随代码漂移，引用前回 grep。
>
> 最后更新：2026-12-24
> 事实来源：对 `Assets/Editor/` 全部 38 个 .cs 做过逐文件提取，63 条 `MenuItem` 路径与 90 条资产路径/字段断言经回源码复核。
> **注意：全部为静态读码结论。本机无 Unity，没有任何一条经过实际运行验证。**

---

## 0. 使用说明

- 四条骨架各管一种症状，别叠着用。填不满的插槽就写「不适用」，不要留空让 AI 自己编。
- 四条共有的强制项：**先声明程序集落点**、**先声明是否需跑菜单**、**给 AI 留"不知道"的出口**。最后一条最容易被省，也是本仓库最需要的。
- 数字配额（3 个 / N 条）按你能验证的量往下调，别照抄。

---

## A. 反问 —— 需求还没想清、落点还不确定

```
不要先写代码。先用 3 行内复述你判断我真正要解决的问题，
再问我最多 3 个会改变实现方案的问题，只问影响落点的：
1) 这份代码进哪个程序集（AB.Core / Config / Combat / Skills / Gameplay / MetaGame / Presentation / App）
2) 是 Presenter 还是 Service —— Presenter 只刷显示 + 红点 + 按钮回调
3) 状态是否跨模块 —— 跨就必须走 GameEvents，不许反向引用高层 Manager
我答完之前不要动手。
```

**为什么这么改**：外传版本只说"提 3 个问题"，AI 会问一堆无关痛痒的。把问题范围钉在"会改变落点的"，才问得出真信息。本仓 8 套运行时代码程序集 + 48 个 `AttackBarbarians.asmref`，新文件落在引用范围外是静默失效，不是编译错。

---

## B. 反推 —— 要做一条完整功能 / 场景接线

```
目标：【功能一句话】。约束：本机无 Unity、无 Library/，不能编译、不能开场景、不能跑 Play。
从「用户跑一次菜单就算通过」倒推，按下面四段输出，每段标「怎么算完成」：

1. 代码：新增/修改哪些 .cs，逐个标注落在哪个 AB.*，以及靠哪个目录的 asmref 挂进去
2. 接线：builder 里 FindProperty 要写全的序列化字段清单 —— 逐个写出字段名，
   并与目标组件的 [SerializeField] 字段名逐字对照，不一致的标红
3. 菜单：要跑 `Attack Barbarians/【分类】/【条目】`，并回答三件事：
   - 幂等吗（同名节点有没有先 DestroyImmediate 再建）
   - 会不会冲掉手改内容（ClearArray / 无条件覆盖字段 / SaveAsPrefabAsset）
   - 落盘吗（只 MarkSceneDirty 的必须提醒我手动 Ctrl+S）
4. 验收：进哪个页面、点哪个按钮、期望哪条状态文案，写成可点清单

砍掉所有不改变验收结果的步骤，并单独指出你认为最可能翻车的一步。
```

**为什么这么改**：外传版本止步于"规划路径"，本仓库的失败模式在**资产层**不在代码层。漏一个 `FindProperty` 就是运行时 `{fileID: 0}`，调用点全走 `?.` 时静默空转不报错 —— 所以第 2 段强制把字段清单摊开对字。

---

## C. 反打 —— 改完，交付之前

```
不要站队，不要说"整体没问题"。按四段回：

1. 列 3 个最可能让它在 Unity 里翻车的原因，按证据强弱排序，每条附 file:line
2. 枚举与签名专项：把本轮新写的每个 Unity/TMP 枚举成员名和方法签名 grep 全仓找现例，
   全仓独一份的单独列出并标「未经仓库佐证」
3. 明确列出你没 grep 到、纯按代码读出来的推断，单独成段
4. 什么证据出现会让你改口 —— 需要 Play 模式才能定的，直说「需 Play 模式验证」

凑不满 3 个就给 1 个并说明原因，禁止为凑数编造风险。
```

**为什么这么改**：`csc.dll` 那条校验只保证语法，`SomeEnum.Member` 对不对它查不出 —— 本仓就在 `TextAlignmentOptions.MiddleLeft` 上被打出过 `CS0117`（正确名 `MidlineLeft`）。第 2 段把这个盲区单独拎出来当一道检查。第 4 段是给"必须跑 Play 模式"留的正门，避免它把推断说成结论。

---

## D. 萃取 —— 读 SDD / 竞品 / TODO 之后要待办

```
读【文件路径】。不要总结。给三样：
1. 能直接转成待办的 N 条，每条标它对应 docs/TODO.md 现有条目编号，对不上就写「需新建」
2. 反直觉的：文档声称做了、但 grep 不到调用点的
3. 你判断已过时或写错的，附 file:line
凑不满 N 条就给实际条数，并说明缺哪些信息才能补齐。
```

**为什么这么改**：外传版本的"提取最有价值的经验"没有落点，产出是一篇读后感。加第 2 条（声称做了但 grep 不到）才逼得它去比文档与代码 —— 本仓的 Fix-1 就是这类：面板类早就存在，只是从没进过场景。

---

## 症状 → 用哪条

| 症状 | 用 |
| --- | --- |
| 新模块 / 新页面，还没定进哪层 | A |
| 已知要做什么，要一条可执行路径 | B |
| 自己改完，准备交付 | C |
| 读完一份 SDD / 竞品分析，要拆待办 | D |
| 「战略顾问 / 该优先做什么」 | B + C + D 的合体，不必单独一条 |

---

## 附表 1：菜单的破坏性分级（跑之前先查这张表）

静态读码所得，行号是 `MenuItem` 特性所在行。**T1 / T5 / T6 跑之前先备份。**

### T1 整场景重建

| 菜单 | 出处 | 后果 |
| --- | --- | --- |
| `UI/Create MainScene` | `Assets/Editor/MainSceneBuilder.cs:30` | L33 `NewScene(EmptyScene)` 后 L41 覆盖 `Assets/Scenes/MainScene.unity`；**本文件不调 ShopPageBuilder / TechPageBuilder**，商城页与科技页的增量不在重建范围内，跑一次就丢 |
| `UI/Build BattleScene UI` | `Assets/Editor/BattleSceneUiBuilder.cs:30` | L41-45 `Find("UICanvas")` → L44 `DestroyImmediate` 整个 canvas，L47 全量重建 HUD/升级/暂停/结算/波次五面板；**只 `MarkSceneDirty`（L48），全文无 `SaveScene`，必须手动存盘** |

### T2 同名节点先删后建（页级增量，重跑幂等但会丢手工挂载）

`UI/Build Shop Page In MainScene`（`ShopPageBuilder.cs:39`）、`UI/Build Tech Buff Unlock Page In MainScene`（`TechPageBuilder.cs:31`）、`UI/Build Meta Reward Page And Card Popup In MainScene`（`MetaRewardPageBuilder.cs:68`）、`UI/Build Daily Reward Panel In MainScene`（`DailyRewardPanelBuilder.cs:60`，Fix-5 新增，只影响 `BattlePagePanelRoot/DailyRewardPanel` 一个节点并回写 `MainSceneBattlePageView.dailyRewardPanel`）、`UI/Sync Top Resource Bars In MainScene`（`TopResourceBarEditorUtility.cs:52`）、`UI/Apply Chinese Font To MainScene`（`UiChineseTmpFontBuilder.cs:33`，L222-235 遍历覆盖场景全部 TMP_Text 的 font）。

⚠ 同档里 `UI/Build Shop Crate Popups In MainScene`（`ShopCratePopupBuilder.cs:13`）**只 `MarkSceneDirty` 无 `SaveScene`**，跑完不手动存就白跑；`Build Daily Reward Panel In MainScene` 自己会 `SaveScene`，不用补存。

### T3 ClearArray 后按脚本硬编码重灌 —— 手工加进 Catalog 的条目会丢

| 菜单 | 出处 | 被清的列表 |
| --- | --- | --- |
| `Shop/Create Default Shop Assets` | `ShopConfigBootstrapMenu.cs:17` | L135 `items` 清空重灌 11 条；L200-207 无条件覆盖每个 ShopItem 的全部字段。`rewardAmount` 按金币/钻石数写（L57-58 等）——Fix-3 之后它**不再等于发卡数**（发卡数归 `drawCount`，本菜单不写），但 4 个宝箱的货币值仍是死配置，见已知缺陷 12 |
| `Upgrade Card/Create All Upgrade Cards & Reward Pools` | `UpgradeCardConfigBootstrapMenu.cs:19` | L399-400 对 `upgradeCards` / `upgradeCardRewardPools` 先清后写；L217 重写 `attributeModifiersPerLevel`；L480-489 只写 ShopItem 的 `rewardConfigId` / `drawCount`，**不碰 `rewardAmount`**（Fix-3 拆字段后的口径） |
| `Meta/Create Default Achievement & Daily Reward Assets` | `AchievementDailyConfigBootstrapMenu.cs:19` | L64 / L76 清空成就与签到目录，只重填 4 + 7 条硬编码 |
| `Audio/Create Default Audio Assets` | `AudioConfigBootstrapMenu.cs:37` | L52 清空 `AudioDatabase.entries` 重填 17 条；**clip 全程不写**（L64 日志要求手动分配 AudioClip） |
| `Config/Create All Buff Assets` | `BuffConfigBootstrapMenu.cs:45` | L206 把每个 skill buff 的 `modifiers` 数组清零后逐字段覆盖 |
| `Config/Create More Skills Assets` | `SkillConfigBootstrapMenu.cs:16` | L103 `entries.arraySize = 7` 全量覆写解锁表 |
| `Config/Create Default Upgrade Assets` | `UpgradeConfigBootstrapMenu.cs:16` | L199 全量重写 `RewardPool_Default.entries`，L204 `weightOverride` 一律写 -1 |
| `Config/Create Default Map Assets` | `MapConfigBootstrapMenu.cs:15` | L61 `linkedEvents`、L94 `effects` 清空后只写回第 0 条 |
| `Config/Create Default Wave Schedule` | `WaveScheduleBootstrapMenu.cs:19` | L283 `SetStringList` 按脚本内容整表重写已存在资产 |

`ConfigDatabase` 侧多数是 `AddUnique` / `MergeUnique` 去重追加，不清旧 —— 所以注册表只会越跑越长，不会缩。

### T4 顺手改了别的资产（隐蔽，容易漏进提交）

- `Config/Create Default Wave Progression`（`WaveProgressionConfigBootstrapMenu.cs:17`）：L66 **无条件把 `GameConfig.useWaveProgressionV2` 写 true**，L67 覆写 `waveProgressionConfig` 引用。
- `Performance/Create Default Performance Assets`（`PerformanceConfigBootstrapMenu.cs:16`）：把预算引用覆盖写进 `GameConfig.asset`。

### T5 会搬移或删除资源 —— CLAUDE.md 危险菜单清单里没有

- `Assembly/Apply Complete Migration (Phase 10 Editor)`（`AssemblyMigrationMenu.cs:96`）：经 `AssemblyMigrationUtility.cs:160` `AssetDatabase.MoveAsset` 搬资产；提示文案 L102 自陈「首次执行前请备份」。
- `Assembly/Reset All Asmrefs`（`AssemblyMigrationMenu.cs:113`）：`AssemblyMigrationUtility.cs:90` 对每个绑定目录 `DeleteAsset` 删掉 `.asmref`，L96 把阶段记回 None。**L118 自陈「不会撤销资源搬移」** —— 也就是说搬完再 reset 回不去，`.asmref` 没了、文件还在新位置。
- 相邻的 `Assembly/Apply Phase 1..9`（同文件 L20-L61）是分阶段搬移，同样动资产。

### T6 覆盖 prefab / 重建 AnimatorController

- `Config/Bootstrap Dark Knight Boss`（`DarkKnightBossBootstrapMenu.cs:32`）：L145-150 先 `DeleteAsset` 再重建 AnimatorController（**状态机与参数全丢**），L292-294 `SaveAsPrefabAssetAndConnect` 覆盖既有 prefab。
- `Config/Bootstrap Fantasy Monster Enemies`（`FantasyMonsterEnemyBootstrapMenu.cs:32`）：同上，8 个怪各建 prefab + SO。资产名里的 `{Folder}` 取 `L22-29`，是 **首字母大写的 `Bat/Boar/Wolf/Slime/Shroom/Skeleton/Golem/Troll`**（落盘实证 `EnemyFantasy_Bat.prefab`、`Clips/Bat/`、`BatGameplay.controller`）—— 不是 id 字段那套小写。
- `Config/Bootstrap Will-o'-Wisp Boss`（`WillOWispBossBootstrapMenu.cs:30`）：L158-160 覆盖既有 Boss prefab，L247 清后重写 BossData 的 float 列表。
- `VFX/Create Copy Lightning Prefab`（`CopyLightningPrefabBuilder.cs:17`）/ `VFX/Create Skill Lightning Link Prefab`（`SkillLightningLinkPrefabBuilder.cs:23`）：都是 `force: true` 无条件 `SaveAsPrefabAsset`，**且各带 `[InitializeOnLoadMethod]` 钩子**（`CopyLightningPrefabBuilder.cs:24-28`、`SkillLightningLinkPrefabBuilder.cs:17-21`），三个目标资产任一缺失时**不点菜单也会在编译后自动重建写盘**。

### 只读，可放心跑

`Assembly/Status Report`、`Config/Audit Enemy Visual Tint Capability`、`Playtest/Level Exp Test Window`、`UI/Refactor MainScene Page Structure`（`MainSceneUiStructureRefactor.cs:17`，`SetParent` 重排，全文件无 `DestroyImmediate`）。`Playtest/Run Speed/*`、`Playtest/Skill Buff Focus/*` 只改运行时静态字段。`Save/Reset Skills & Buffs (Shoot Only)` 会 `WriteToDisk` 覆盖存档，属运行时但动磁盘，单算一档。

---

## 附表 2：取材文件的 frontmatter 实况（CLAUDE.md §2 的补正）

逐个看过头 5 行，与 CLAUDE.md 「只有 `project_rules.md`、`architecture_rules.md`、`work_flow.md` 没有 frontmatter」这句对照：

| 文件 | frontmatter | 会不会自动注入 |
| --- | --- | --- |
| `project_rules.md` | 无 | 不会，需主动读 |
| `architecture_rules.md` | 无 | 不会，需主动读 |
| `work_flow.md` | 无 | 不会，需主动读 |
| `game_rules.md` | 有，`alwaysApply: true` | 无条件注入 |
| `ui_prompt_preload.mdc` | 有，`alwaysApply: true` | 无条件注入（该目录下唯一 .mdc） |
| `csharp_standards.md` | 有，globs 限 `Assets/Scripts/**/*.cs` | 只在命中 cs 文件时注入 |
| `core_framework_setup.md` | 有，globs 限 Core/Managers/PoolManager/GameConfig | **只在命中这些路径时注入** —— CLAUDE.md 提了要主动读，但没说是条件注入，改 Core 以外的场景接线时它不会自己出现 |

---

## 本轮挖到、值得单独处理的三件事

1. **CLAUDE.md §3 的危险菜单清单不完整**：`Assembly/*` 那 12 条会 `MoveAsset` / `DeleteAsset`，其中 `Reset All Asmrefs` 明说不撤销搬移（`AssemblyMigrationMenu.cs:118`）。建议补进 §3。
2. **两个 builder 只 `MarkSceneDirty` 不 `SaveScene`**：`BattleSceneUiBuilder.cs:48`、`ShopCratePopupBuilder.cs:24`。跑完不手动 Ctrl+S 就丢，文档里没有任何地方提示 —— 属于会白白浪费一轮验收的坑。
3. **两个 VFX builder 带 `[InitializeOnLoadMethod]` 自动重建**：平时不点菜单也会在编译后覆盖 prefab，排查"prefab 怎么自己变了"时先想到这里。

以上三条都只是静态读码所得，**未在 Unity 里验证**。第 2 条要确认很简单：跑对应菜单后看场景是否已存盘。
