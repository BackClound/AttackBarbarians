# 升级卡系统 — 待办事项

> 最后更新：2026-12-25（Fix-5 代码已落地：结算带卡列表 + 七日签到 7 格面板 + 修掉结算面板 +0 的时序 bug；**两个菜单待跑**，BattleScene 那份暂停面板挖出新缺陷第 14 条。上一版为同日 Fix-4：图标绘制器 + 绑定菜单 + 清单 L 段规格，PNG 与 21 个 `icon` 绑定同样待跑菜单）
> 范围：升级卡数据、奖励发放、各场景领取页面

---

## 复核结论摘要

系统此前的形态是「**只进不出的抽卡器**」：抽取、发放、爆率预览、展示全都通了，但没有任何消费端——卡用不掉、卡上的效果载荷没人读、配套的存档字段连写入方都不存在。

2026-12-24 之后：**出口已经打通**（`UpgradeCardManager.TryUseCard` 扣卡并写 `skillLevels` / `attributeBaseLevels`，`PlayerRuntimeStats` 会读属性等级），**宝箱发卡数与金币数额已分字段**（Fix-3：`ShopItemSO.drawCount` 只管抽卡次数），**结算与签到两条展示链路代码已接通**（Fix-5：结算事件带卡列表、签到改成 7 格面板，均待跑菜单进场景）。剩下的缺口是**用卡的 UI 入口（Fix-6 背包）**、**属性卡每级加成数值待跑菜单写入**，以及一堆「builder 少写字段」留下的场景资产债（`ShopCrateRewardPopup` 4 字段、BattleScene 暂停面板三个按钮 —— 后者见已知缺陷第 14 条）。

下面的 23 项计数是 2026-12-23 的快照，未随本轮更新。

结构性事实，写文档时注意：

- 数据类不在 `Assets/Scripts/UpgradeCard/` 下，而在 [Assets/Scripts/Config/Data/](Assets/Scripts/Config/Data/)（`UpgradeCardSO.cs`、`UpgradeCardRewardPoolSO.cs`）；`Assets/Scripts/UpgradeCard/Data/` 是个空目录。
- 索引方式是 `ConfigDatabaseSO` 上的两个序列化 List（静态列表，**不是扫目录**），21 个资产 guid 与 `ConfigDatabase.asset` 双向一致，无 missing。
- 奖池引用有效性 OK：13 张卡全部被至少一个奖池引用，0 孤儿 / 0 零权重。

---

## 修复顺序（本轮子任务）

按依赖与风险排序，一条一条做，每条独立可提交。

### Fix-1 · 场景接线：把两个已写好的面板接进 MainScene —— ✅ 已完成（2026-12-24 复核，剩 Play 模式验收）

- **原现状**：[MetaRewardPagePanel.cs](Assets/Scripts/UI/Panels/MetaRewardPagePanel.cs) 与 [UpgradeCardRewardPopupPanel.cs](Assets/Scripts/UI/Panels/UpgradeCardRewardPopupPanel.cs) 类是完整的，但两个面板当初未进场景，`metaRewardPage` / `upgradeCardPopup` 均为 `{fileID: 0}`；运行时调用点全走 `?.`，所以**静默空转、不报错、也不生效**。
- **改动点**：新增 [MetaRewardPageBuilder.cs](Assets/Editor/MetaRewardPageBuilder.cs)（菜单 `Attack Barbarians → UI → Build Meta Reward Page And Card Popup In MainScene`），在 `BattlePagePanelRoot` 下生成两个面板的占位层级（`Image` + `TextMeshProUGUI` + `Button` 纯色块，沿用 MainSceneBuilder 的霓虹色板），并写回 `MainSceneBattlePageView` 的 `metaRewardPage` / `upgradeCardPopup`；[MainSceneBuilder.cs](Assets/Editor/MainSceneBuilder.cs) 的全量生成路径同步调用这两个 builder（`MainSceneBuilder.cs:167-170`、`:186-187`）。
- **2026-12-24 落盘复核**（菜单已跑过，结果已提交在 `c241e49`）：
  - `MainScene.unity:53277-53278` 两行已绑：`metaRewardPage: {fileID: 1688301487}`、`upgradeCardPopup: {fileID: 297415758}`，不再是 `{fileID: 0}`。
  - 两个组件的序列化字段逐个非空：`MetaRewardPagePanel` 的 `root / statusText / closeButton / onlineReward / offlineReward / lotteryReward / stageReward` 7 项、`UpgradeCardRewardPopupPanel` 的 `root / titleText / cardListText / confirmButton` 4 项全部有值。
  - 宿主 / Root 分层正确：`MetaRewardPagePanel` 与 `UpgradeCardRewardPopup` 两个宿主 `m_IsActive: 1`，其下 `Root` 子节点 `m_IsActive: 0`（弹窗 `Awake` 会调 `Hide()`，挂默认隐藏节点会导致首次不弹窗）。
  - 四条奖励行的 `action` 分别为 12 / 14 / 3 / 13，与 [MainSceneTypes.cs:4](Assets/Scripts/UI/Panels/MainSceneTypes.cs#L4) 的 `OnlineReward / OfflineReward / LuckyDraw / StageReward` 声明序一致（该枚举从 0 连续，`enumValueIndex = (int)value` 成立）。
  - `metaRewardPage.statusText`（`MainScene.unity:1017083025`）与 `MainSceneBattlePageView.statusText` 是同一节点，失败提示不掉。
- **剩余验收**：需 Play 模式确认——在线/离线/通关/签到四种来源发卡后能弹升级卡弹窗（战斗结算在 BattleScene，见 Fix-5）；幸运抽奖按钮点下去能真的领到卡（`TryClaimLottery` 唯一调用点在 `MetaRewardPagePanel`，现已入场景）。
- **备注**：
  - `UpgradeCardRewardPopupPanel` 是 `OnEnable` 订阅 `UpgradeCard.Granted` 的，组件一进场景即自动生效；`upgradeCardPopup` 字段本身在代码库里其实无人使用（纯死字段，可考虑直接删）。
  - **宿主/Root 必须分层**：组件挂在常驻激活的宿主节点上，显隐交给序列化的 `root` 子节点。两个 Presenter 的 `Awake` 都调用 `Hide()`，把组件直接挂在默认隐藏节点上（`ShopCratePopupBuilder` 的写法）会让 `Awake` 推迟到首次 `Show()` 时执行并立刻自我关闭——首次发卡不弹窗，且弹窗的 `OnEnable` 订阅永远不发生。
  - 两个宿主放在 `BattlePagePanelRoot` 下而不是 Canvas 根：主城页 / 商城页由 `MainSceneView.ShowPage` 互斥激活，补给箱抽卡仍只由 `ShopPageRoot` 下的 `ShopCrateRewardPopupPanel` 弹窗，两条弹窗不会叠。
  - `MetaRewardPagePanel.statusText` 绑到主城已有的底部 `StatusText`（与 `MainSceneBattlePageView.statusText` 同一节点）：接线前在线/离线/通关领取失败的提示走 `MainSceneBattlePageView.SetStatus`，接线后失败分支被 `metaRewardPage.TryHandleAction` 提前接管，复用同一节点才不掉这条提示。


### Fix-2 · 用卡出口 + `attributeBaseLevels` 读取端 —— 代码已落地（2026-12-24），属性卡每级加成待跑菜单

- **原现状**：`UpgradeCardManager` 只有 `TryAddCard`（`count <= 0` 直接 return false），只能加不能减；全项目没有任何 `TryConsume/Use/Spend/Apply` 路径。`UpgradeCardSO` 上的 `levelsPerCard / skillConfigId / targetStat` 在资产里填好了但零读者。`SaveData.attributeBaseLevels` 的两个访问器零调用者，`PlayerRuntimeStats.CollectAllModifiers` 的四源合并里根本没有它——**四维局外加成实际来自 `talentLevels + equipment + permanentUpgrades`**。
- **落地内容**：
  1. [UpgradeCardManager.cs:105](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L105) `TryUseCard(cardConfigId, count, out message)`（另有两张便利重载 `:86` `:91`）：先校验库存 → `TryConsumeCard`（`:163`，照 [BuffUnlockService.cs:198](Assets/Scripts/Meta/BuffUnlock/BuffUnlockService.cs#L198) 的模式，扣到 0 时条目移除）→ `TryApplyCardEffect` 按 `Category` 分派，结算失败原路退回卡。
     - 技能卡：`skillLevels[card.SkillConfigId] += levelsPerCard × 张数`，按 `SkillDataSO.MaxLevel` 截断；等级从 0 抬起时补发 `GameEvents.RaiseSkillUnlocked`。**副作用**：`SkillUnlockService.IsMetaUnlocked` 把 `skillLevels > 0` 当作解锁判据（[SkillUnlockService.cs:125](Assets/Scripts/SkillSystem/SkillUnlockService.cs#L125)），所以技能卡可以直接越过时长门槛解锁技能——要不要留这条，等产品拍。
     - 属性卡：`attributeBaseLevels[card.TargetStat] += levelsPerCard × 张数`，**当前无上限**（配置里也没有上限字段，留给策划）。
     - 通用卡（`GenericSkill` / `GenericAttribute`）在发放时已随机展开，库存里不该出现，用卡时直接拒绝并给文案。
  2. `GameConstants.EventKeys.UpgradeCardUsed = "UpgradeCard.Used"`（[GameConstants.cs:135](Assets/Scripts/Core/L0/GameConstants.cs#L135)）+ [GameEvents.cs:923-934](Assets/Scripts/Events/GameEvents.cs#L923-L934) 的 Raise/Subscribe/Unsubscribe 三件套 + 新负载 [UpgradeCardUsedEventArgs.cs](Assets/Scripts/Events/UpgradeCardUsedEventArgs.cs)（含 `AppliedLevels` 与结果文案）。
  3. [PlayerRuntimeStats.cs:319](Assets/Scripts/Player/PlayerRuntimeStats.cs#L319) 新增 `ApplyAttributeBaseLevelsFromSave`（在 `Initialize` 里与 `ApplyPermanentGrowthFromSave` 同批调用），把四维累计等级 × 属性卡每级修正折算进第五条修正源 `attributeBaseModifiers`（`CollectAllModifiers` `:226` 追加）。**用卡在主城、战斗场景进 `PlayerController` 时重建快照**，所以不需要运行时刷新通道。
  4. 每级加成的数值来源新增字段 `UpgradeCardSO.attributeModifiersPerLevel`（[UpgradeCardSO.cs:31](Assets/Scripts/Config/Data/UpgradeCardSO.cs#L31)，`List<StatModifierConfig>`，语义与 `TalentDataSO.modifiersPerLevel` 一致），由 [UpgradeCardConfigBootstrapMenu.cs:207](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L207) 写入。首版占位值（PercentAdd）：MaxHp 0.03 / Damage 0.02 / MoveSpeed 0.01 / AttackSpeed 0.01 —— 与现有天赋每级加成（`TalentData_MaxHp.asset` +5%、`TalentData_AttackDamage.asset` +3%）同量级，**待策划改数**。
- **顺带修掉的资产错值**：属性卡的 `targetStat` 原先用 `enumValueIndex = (int)StatType` 写入，而 `StatType` 带显式数值（`Damage = 10`，声明序号是 5），于是 `upgrade_card.attr.damage` 的 `targetStat` 被写成 15（= `LightningDamage`）。改为按成员名写入（`SetEnumByName`，[UpgradeCardConfigBootstrapMenu.cs:254](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L254)），并已把该资产的 `targetStat` 校平为 10。其余三张属性卡（1/2/3）原本就正确。同类坑仍在 `BuffConfigBootstrapMenu.cs:157`，见「已知缺陷」第 11 条。
- **你要做什么**：跑一次 `Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`，把 4 张属性卡的 `attributeModifiersPerLevel` 落进资产（不跑也能用卡，但属性加成会是 0，用卡时 Console 与文案会明确报「未配置 attributeModifiersPerLevel」，不会静默）。
- **验收**：
  1. 用一张属性卡后 `attributeBaseLevels` 对应维度 +1，进战斗 `RebuildSnapshot()` 的该维度含加成（100 HP 基础上 +3%/级）。
  2. 用一张技能卡后目标技能等级 +`levelsPerCard`，满级时返回失败并退回卡；库存 -1，扣到 0 时条目从 `upgradeCardInventory` 消失。
  3. 存档重载后数值一致（`SaveImmediate` 已落盘）。
  4. 无 UI 入口时的自证路径：Play 模式选中 `GameSystems` 上的 `UpgradeCardManager` 组件 → 右键 `Debug/Use One Upgrade Card`（[UpgradeCardManager.cs:295](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L295)）→ Console 打印两张卡的成功/失败文案与剩余库存。
- **还剩**：用卡的 UI 入口没有（背包在 Fix-6），`UpgradeCard.Used` 目前零订阅者；属性等级无上限；`upgradeCardPopup` 仍是死字段（Fix-1 备注）。

### Fix-3 · 拆开 `rewardAmount` 的双语义 —— ✅ 代码 + 资产已落地（2026-12-24），剩 Play 模式验收

- **原现状**：修复前 `ShopManager.GrantReward` 的宝箱分支写作 `GrantUpgradeCardReward(item.RewardConfigId, Mathf.Max(1, item.RewardAmount))`（见 `88b8412` 版本的 ShopManager.cs），即**把 `rewardAmount` 当抽卡次数消费**；而 [ShopConfigBootstrapMenu.cs:55-90](Assets/Editor/Config/ShopConfigBootstrapMenu.cs#L55-L90) 给同样这 4 个宝箱硬写的是金币/钻石数额 800 / 8000 / 10 / 100，并在 `:211` 无条件落盘。修复前资产里 `rewardAmount` 恰好是 1/10/1/10（升级卡菜单跑得晚），**任何人跑一次 `Shop → Create Default Shop Assets`，普通箱单抽立刻发 800 张卡**。
- **改动点**：
  1. [ShopItemSO.cs:26](Assets/Scripts/Config/Data/ShopItemSO.cs#L26) 新增 `drawCount`（int，默认 1）+ `DrawCount` / `HasRewardConfig`（`:53` `:59`）；`rewardAmount` 的注释改为「只表示货币数额」。
  2. [ShopManager.cs:576-612](Assets/Scripts/Shop/ShopManager.cs#L576-L612)：原来两个发卡分支合并成一个，判据抽成 `GrantsUpgradeCard(item)`（`rewardType == UpgradeCard` 或「宝箱 + 配了奖池引用」），次数只读 `ResolveDrawCount(item)` → `item.DrawCount`，**不再回落 `RewardAmount`**；`drawCount <= 0` 时 `LogError` 并按 1 次兜底（`TryGrantFromPool` 对 `drawCount <= 0` 直接 return false，会让已扣钻石的购买静默不发奖，所以不能返回 0）。`CanPurchase`（`:144`）复用同一判据。
  3. 两个 bootstrap 各写各的字段：[UpgradeCardConfigBootstrapMenu.cs:464](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L464) `UpdateShopItem` 改写 `rewardConfigId` + `drawCount`，**不再写 `rewardAmount`**（两个 `FindProperty` 都加了空引用 `LogError`，商品资产缺失时改为 `LogWarning`——`ShopAdCrate*` 两个资产至今不存在，正好被这条日志暴露）；[ShopConfigBootstrapMenu.cs:52-54](Assets/Editor/Config/ShopConfigBootstrapMenu.cs#L52-L54) 继续只写 `rewardAmount`，并在注释里写明发卡数归 `drawCount`、`CreateOrUpdateItem` 的 param 注释同步（`:179`）。
  4. 4 个宝箱资产已补 `drawCount: 1 / 10 / 1 / 10`（`Assets/Resources/Config/Shop/ShopItem_shop_crate_*.asset`），与菜单输出一致，不跑菜单也不会退化成 1 张。
- **验收**：先跑 `Shop → Create Default Shop Assets` 再跑 `Upgrade Card → Create All Upgrade Cards & Reward Pools`，普通箱单抽仍发 1 张、十连仍 10 张；金币/钻石发放数值不受影响（宝箱路径本来就不发货币，见「已知缺陷」第 12 条）。反向顺序跑一遍，发卡数应完全相同。
- **顺带纠正**：原任务 3「执行 `Shop → Create Default Shop Assets` 后再次执行升级卡菜单」这条现在**可以放心做**了——但重跑 Shop 菜单仍然不会补奖池引用（`ShopConfigBootstrapMenu` 里 grep `rewardConfigId` 0 命中），补引用只能靠升级卡菜单。

### Fix-4 · 13 张升级卡正式图标 —— 代码已落地（2026-12-25），PNG 与绑定待跑菜单

- **原现状**：13 张卡 + 8 个奖池的 `icon` 字段全是 `{fileID: 0}`；`UpgradeCardDisplayView.Bind` 在 `card.Icon == null` 时把 `iconImage` 直接关掉，屏幕上剩下 builder 生成的纯色占位块（[MainSceneBuilder.cs:513](Assets/Editor/MainSceneBuilder.cs#L513)、[ShopCratePopupBuilder.cs:294](Assets/Editor/ShopCratePopupBuilder.cs#L294) 的 `CreatePanel(..., accent)`）。
- **改动点**：
  1. 新增 [UpgradeCardIconPainter.cs](Assets/Editor/Config/UpgradeCardIconPainter.cs)：纯像素数学（不碰 Texture2D / 文件 / AssetDatabase），按 21 个文件名出 128×128 RGBA；色值手抄 `UiTechWastelandPalette`，13 个 token 已逐一对过 [UiTechWastelandPalette.cs:11-30](Assets/Scripts/UI/Core/UiTechWastelandPalette.cs#L11-L30)。
  2. 新增 [UpgradeCardIconAssetMenu.cs](Assets/Editor/Config/UpgradeCardIconAssetMenu.cs)：菜单 `Attack Barbarians → Upgrade Card → Generate & Bind Upgrade Card Icons`（只补缺失 PNG + 绑定，已有 PNG 不覆盖）与 `Regenerate Upgrade Card Icons (Overwrite)`（重画）；把 sprite 写进 13 张卡与 8 个奖池的 `icon`（字段在基类 `ConfigDataBase` 上）。导入设置只改全仓有现例的成员（`alphaSource` / `spriteImportMode` / `textureType` / `filterMode` / `alphaIsTransparency`，现例在 Spine 的 `AssetUtility.cs:965-975`、`SkeletonGraphicInspector.cs:710`），落盘用 `SetDirty + ImportAsset` 同款写法。
  3. [UpgradeCardConfigBootstrapMenu.cs:32](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L32) 的 `CreateAllUpgradeCardAssets` 末尾调 `BindIcons(false)`：建卡 / 奖池流程顺带补绑图标，老用户只跑这一个菜单也能拿到图标。
  4. 规格补进 [ui_icon_export_manifest.md](docs/version_02/ui_icon_export_manifest.md) 新增的 **L 段**：21 个文件名 × 尺寸 × 绑定目标 configId + 造型约定。Figma 真图按同名 PNG 覆盖 `Assets/UI/Sprites/Icons/card/` 后再跑一次 Generate & Bind 即可换图，不用改代码、不用重绑资产。
- **你要做什么**：跑 `Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`（或单跑 Generate & Bind 菜单）。本机无 Unity，PNG 一个都还没生成。
- **验收**：跑完菜单后 `grep -c "icon: {fileID: 0}" Assets/Resources/Config/UpgradeCard/ -r` 应为 0；Play 模式开商城补给箱预览 / 抽卡弹窗，卡面是图标不是纯色块；Console 无 `[UpgradeCardIconAsset]` 报错。
- **没做的 / 残留**：
  - 奖池的 `icon` 补了也**没有运行时消费者**：UI 只读 `UpgradeCardSO.Icon`（[UpgradeCardDisplayView.cs:49](Assets/Scripts/UI/Widgets/UpgradeCardDisplayView.cs#L49)），奖池 icon 属数据层就位，显示端等消费它的页面。
  - `TextureImporterType.Sprite` / `SpriteImportMode.Single` / `FilterMode.Bilinear` / `Texture2D.SetPixels32` 全仓无代码现例（Roslyn 纯语法检查查不出成员名错）；若 Unity 报 CS0117 / CS1061，按报错改成员名即可，**别回退成凭记忆猜的 meshType / PPU / wrapMode 那批**。

### Fix-5 · 结算与签到 UI 补全（含 2 个既有未绑字段 bug）—— 代码已落地（2026-12-25），场景资产待跑菜单

- **原现状**：
  - 战斗结算：`GameOverPanelUI` 只有时长/波次/击杀/金币/钻石，无卡列表；上游 `RunRewardSettledEventArgs` 不带升级卡发放结果——发放本身早已通了，`UpgradeCardManager.TryGrantFromPool` 的 `out grants` 一直**有人给、没人接**。
  - 七日签到：`DailyRewardPanelUI` 只有单行文案，既不是动态格子也不是 Inspector 数组；数据侧 `upgradeCardPoolConfigId` 7/7 已配好（第 7 天 `drawCount = 2`），面板把卡包部分整块漏了。
  - 结算面板除 `headerText` 外的字段在 `BattleScene.unity` 里全是 `{fileID: 0}`（通用 overlay 工厂只写标题），两个出口按钮也点不动。
- **改动点**：
  1. 事件负载扩一项：[GameEventArgs.cs:149](Assets/Scripts/Events/GameEventArgs.cs#L149) `CardsGranted`（`IReadOnlyList<UpgradeCardGrantEntry>`，`default` 结构体上归空列表）+ `:175` `HasCardRewards`；构造函数加的是**可选参数**，唯一调用点无需改。
  2. [RunRewardSettlementService.cs:109-132](Assets/Scripts/Managers/RunRewardSettlementService.cs#L109-L132)：发卡分支接住 `out grants` 并随 `RaiseRunRewardSettled`（`:137`）一起广播；配了 `upgradeCardDrawCount > 0` 但发放失败时打 `LogWarning`，不再静默；调试日志补 `cards+=`。奖池仍按「资产 → C# 默认 `upgrade_card_pool.run_settlement`」回落。
  3. [GameOverPanelUI.cs:20](Assets/Scripts/UI/Panels/GameOverPanelUI.cs#L20) 新增 `cardListText`，`:163-169` 渲染**文字清单**（`获得升级卡 N 张` + `• 名称 xN`；无卡时「本局未获得升级卡」，有卡琥珀色、无卡次级灰）。
  4. **顺带挖到一个没记录过的时序 bug**：[GameManager.cs:131](Assets/Scripts/Managers/GameManager.cs#L131) 先 `TryChange(GameState.GameOver)`（→ `UIManager.ApplyState` → `gameOverPanel.Show()` → `RefreshDisplay`），`:136` 才 `RaiseGameOver`（→ 结算 → `RaiseRunRewardSettled`）。也就是说结算面板**历来显示的金币/钻石恒为 +0**。修法是 `OnRunRewardSettled` 里若面板已可见就补刷一次（[GameOverPanelUI.cs:88-100](Assets/Scripts/UI/Panels/GameOverPanelUI.cs#L88-L100)）。
  5. 新增 [DailyRewardDayCellView.cs](Assets/Scripts/UI/Widgets/DailyRewardDayCellView.cs)：单日格子（天数 / 货币行 / 升级卡行 / 状态行 / 红点），三态 `DailyRewardCellState`（Upcoming / Claimable / Claimed），点击只向上回发天数。
  6. [DailyRewardPanelUI.cs:25](Assets/Scripts/UI/Panels/DailyRewardPanelUI.cs#L25) 新增 `dayCells` 数组，`RefreshDayCells` 按 `ResolveNextClaimDay()` + `CanClaimToday()` 推每格状态；数组未接线时 `LogError` 一次并写清菜单路径（不 `?.` 静默空转）；点格子只允许领「下一可领日」，其余情况给提示文案。
  7. 新增 [DailyRewardPanelBuilder.cs](Assets/Editor/DailyRewardPanelBuilder.cs)：菜单 `Attack Barbarians → UI → Build Daily Reward Panel In MainScene`，在 `BattlePagePanelRoot` 下生成 `DailyRewardPanel`（宿主常驻激活 + `Root` 默认隐藏）——7 个格子（上排第 1～4、下排第 5～7，第 7 日金色强调）+ 连续签到 / 今日奖励 / 状态三行 + 签到与关闭按钮，并把面板写回 `MainSceneBattlePageView.dailyRewardPanel`；[MainSceneBuilder.cs:174](Assets/Editor/MainSceneBuilder.cs#L174) / `:192` 在全量重建路径里同步调用与绑定。
  8. [MainSceneBattlePageView.cs:34](Assets/Scripts/UI/Panels/MainSceneBattlePageView.cs#L34) 新增 `dailyRewardPanel`，`:91-104` 把 `MainSceneAction.DailySignIn` 从「直接领取」改成「开面板」；**未绑定时 `LogWarning` 并退回原来的直接领取**，保证没跑菜单也不会把签到入口做没了。
- **签到面板为什么建在 MainScene 而不是 BattleScene**（原「已知缺陷」第 3 条的前提是错的）：按脚本 GUID grep `Assets/Scenes/*.unity` 与全部 prefab，`DailyRewardPanelUI` / `MainMenuPanelUI` / `ShopPanelUI` / `AchievementPanelUI` **均 0 命中**——`UIManager.dailyRewardPanel → ShowPanel("ui.sign_in")` 这条链路的宿主面板根本不在场景里，是死路；`BattleSceneUiBuilder` 也只写 `UIManager` 的 5 个字段。活着的入口是 MainScene 的 `SignInBannerButton` / `DailySignInButton`（[MainSceneBuilder.cs:254](Assets/Editor/MainSceneBuilder.cs#L254)、[:288](Assets/Editor/MainSceneBuilder.cs#L288)），所以走 `MainSceneBattlePageView` 直连，`UIManager.dailyRewardPanel` 继续留空。
- **你要做什么**：
  1. `Attack Barbarians → UI → Build BattleScene UI` —— **会 `DestroyImmediate` 整个 `UICanvas` 再全量重建**，且只 `MarkSceneDirty` 不 `SaveScene`：跑完要在 BattleScene 里**手动 Ctrl+S**；场景里若有手改过的局内 UI 节点会在这一步丢失。
  2. `Attack Barbarians → UI → Build Daily Reward Panel In MainScene` —— 只新增/替换 `DailyRewardPanel` 一个节点，自动 `SaveScene`。
- **怎么算通过**：
  1. 静态判据（跑完菜单并保存后）：`grep -A 15 "guid: 0fe5d737a30904ccfb6fc2e9f37f779b" Assets/Scenes/BattleScene.unity | grep -c "fileID: 0}"` 从 **8 → 0**（修复前是 `transition` + 7 个字段）。
  2. Play · BattleScene：打到 GameOver → 面板 5 行数值都有值（**金币/钻石不是 +0**，这条同时验时序修复）；卡列表那一行出现「获得升级卡 N 张 · 卡名」，没发到卡时显示「本局未获得升级卡」并在 Console 留一条 `配置了 … 张升级卡 … 但发放未成功` 的 `LogWarning`。日志里的 `cards+=` 需 `ConfigManager.ShouldLog()` 开着才有。点「再次部署」重开、点「返回基地」回 MainScene——修复前这两个按钮节点根本没被 builder 创建，结算屏没有任何可点的出口。
  3. Play · MainScene：首页点「七日登录」横幅或「签到奖励」→ 弹出面板，7 个格子中恰好 1 个显示「可领取」+ 红点、之前的显示「已领取」、之后的显示「未解锁」；每格同时显示货币与「升级卡 x1」（第 7 日 `x2`，且 `rewardType` 是量子钻 5 个）；点签到 → 状态文案变「签到成功：第 N 天 +…」，格子推进到下一天；再点一次应提示「今日已签到」。
  4. 兜底：把 `dailyRewardPanel` 手动清空后点签到，Console 出现 `dailyRewardPanel 未绑定…` 的 `LogWarning` 且奖励仍到账（退回旧的直接领取）。
- **没做的**：
  - 结算面板只做文字清单，不做卡面九宫格（`UpgradeCardDisplayView` 复用留给后续）。
  - BattleScene 那份签到面板 / `UIManager.dailyRewardPanel` 不补——链路无入口。
  - 补签（`DailyRewardManager.TryMakeupClaim`）不接 UI：存档只存连续天数 + 上次领取时间，**无法区分「已领」与「已错过」**，所以早于下一可领日的格子统一显示「已领取」。
  - 新建的签到面板宿主同样在页面根下、`BottomNav` 之前，遮罩盖不住底栏（已知缺陷第 10 条），本轮没顺手改。


### Fix-6 · 背包 UI + 计时 + 校验（收尾杂项）

- 升级卡背包：库存查看 + 技能卡/属性卡筛选。数据源 `upgradeCardInventory` 已就绪，但 `GetCardCount` / `GetAllUpgradeCards` 在 UI 层零消费者。注意 `TechBuffUnlockCardBagPanel` 类型硬绑 `BuffUnlockInventorySlot`，**不能**当升级卡背包复用；可复用的只有 `UpgradeCardDisplayView`。
- 在线奖励计时：`MetaRewardService.Tick` 每帧累加在线秒数但**不广播任何事件**，UI 只在别的事件（资源/商店/签到）顺带刷新，所以主城倒计时会停在原地。补一个 Coroutine 或在服务里按秒广播。
- `ConfigValidator`：两个 SO 的 `CollectValidationErrors` override **已经写好了**，但 `ValidateDatabase` 的类别清单里没有升级卡，导致 override 是永不被调用的死代码。把它们接进 `ValidateEntries` 即完成本条；再补「卡是否被任何奖池引用」的反向孤儿检查与 `weight == 0` 检查（目前 `Mathf.Max(1, weight)` 静默钳制，不报错）。接线时顺带把商店也带上——`ShopItemSO.CollectValidationErrors` 同样不在清单里，Fix-3 新加的 `drawCount` 校验现在不生效，见「已知缺陷」第 13 条。

---

## 任务 1：构建所有升级卡

### 已完成
- [x] 定义 `UpgradeCardCategory`（技能 / 属性 / 通用技能 / 通用属性）
- [x] 定义 `UpgradeCardSO`、`UpgradeCardRewardPoolSO` 数据模型（在 `Assets/Scripts/Config/Data/`）
- [x] 实现 `UpgradeCardManager`（库存、权重抽取、通用卡解析）
- [x] 实现 `UpgradeCardConstants`（13 张卡 + 8 个奖池 configId）
- [x] 扩展 `SaveData`：`upgradeCardInventory`、`attributeBaseLevels`（后者自 2026-12-24 起有读写两端，见 Fix-2）
- [x] 扩展 `ConfigDatabaseSO` / `ConfigManager` 索引升级卡与奖池（静态序列化 List，资产 guid 双向一致）
- [x] 提供 Editor 菜单：`Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`
- [x] **生成 `Assets/Resources/Config/UpgradeCard/` 资产** — 13 张卡 + `Pools/` 下 8 个奖池全部落盘，`m_Script` 指向的 SO 脚本 guid 全部可解析（原标 `[ ]`，实际已完成）

### 待完成
- [ ] 为 13 张升级卡配置图标（`icon` 字段全部 `{fileID: 0}`）→ Fix-4（绘制器 + 绑定菜单代码已落地 2026-12-25；PNG 与绑定待跑菜单）
- [ ] 实现升级卡**使用/消耗**逻辑 → Fix-2（代码已落地：`UpgradeCardManager.TryUseCard` + `UpgradeCard.Used` 事件；只剩用卡的 UI 入口，归 Fix-6）
- [ ] `attributeBaseLevels` 对战力的实际加成（接入 `PlayerRuntimeStats` 属性管线）→ Fix-2（读取端已落地；每级加成数值需先跑 `Upgrade Card → Create All Upgrade Cards & Reward Pools` 写入 `attributeModifiersPerLevel` 才生效）
- [ ] 升级卡背包 UI：查看库存、筛选技能卡/属性卡 → Fix-6
- [ ] 稀有度权重乘数（确认未实现：抽取只用 `entry.Weight`；池条目类只有 `card` + `weight`，`rarity` 只进 UI 星级与边框）→ Fix-6
- [ ] `ConfigValidator` 升级卡与奖池交叉校验（校验代码已存在于两个 SO 的 override，但从未被调用）→ Fix-6

---

## 任务 2：各领取场景页面与随机奖励

### 已完成
- [x] `MetaRewardService`：在线时长、离线巡逻、抽奖、通关奖励（四路发卡 + 红点查询接口都通）
- [x] 商城宝箱：`ShopManager` 读取 `rewardConfigId` 奖池随机发卡（发卡次数改由 `ShopItemSO.drawCount` 决定，与 `rewardAmount` 无关，见 Fix-3）
- [x] 七日签到：`DailyRewardEntrySO` 支持 `upgradeCardPoolConfigId`
- [x] 战斗结算：`RunRewardSettlementSO` 支持 `upgradeCardDrawCount`
- [x] `MainSceneRewardPanel` 接入真实计时与红点（只读不领，领取在 `MainSceneBattlePageView`；倒计时刷新问题见 Fix-6）
- [x] `MetaRewardPagePanel`：在线 / 离线 / 抽奖 / 通关奖励页 —— **类可用但未进场景，抽奖实际点不动**（Fix-1）
- [x] `UpgradeCardRewardPopupPanel`：升级卡发放弹窗 —— **类可用但未进场景，除商城箱外五种来源发卡无弹窗**（Fix-1）
- [x] `MainSceneBattlePageView` 绑定 Meta 奖励领取流程（3/4：Online/Offline/Stage 已绑，LuckyDraw 落到 `_ => false`，Fix-1）
- [x] `GameBootstrapper` 注册 `UpgradeCardManager`、`MetaRewardService`（`ResolveOrCreate` + `RegisterSystem`，`Tick` 名单 = 注册名单）
- [x] 商城页单抽/十连抽取后弹出 `ShopCrateRewardPopupPanel`
- [x] 商城补给箱「奖励预览」按箱型展示奖池与爆率（区分 common/premium，不区分单抽/十连；正确性依赖 builder 一次性写入的 `previewPoolConfigId`）
- [x] `UpgradeCardDisplayView` 卡片组件
- [x] 离线收益与免费钻石逻辑拆分 — `TryClaimFreeDiamond` 现仅被 `ShopPanelUI` 的免费钻石按钮调用，离线走 `MetaRewardService.TryClaimOfflineReward`，误绑已不存在（原标 `[ ]`，实际已完成）

### 待完成
- [x] ~~在 `MainSceneBuilder` 中生成并绑定 `MetaRewardPagePanel`、`UpgradeCardRewardPopupPanel` 节点~~ → Fix-1 已完成：builder 代码在 `MainSceneBuilder.cs:167-170` / `:186-187`，菜单已跑过，资产于 `c241e49` 落盘
- [x] ~~在 `MainScene.unity` Inspector 中绑定 `metaRewardPage`、`upgradeCardPopup`~~ → Fix-1 已完成：`MainScene.unity:53277-53278` 已指向两个组件（原先是 `{fileID: 0}`）
- [ ] 为 13 张升级卡配置正式图标 → Fix-4（代码已落地，待跑菜单）
- [ ] 战斗结算 `GameOverPanelUI` 展示本局获得的升级卡列表 → Fix-5（代码已落地 2026-12-25：args 扩 `CardsGranted` + 面板文字清单 + 顺带修「先切状态后广播结算」导致的 +0 时序 bug；**资产待跑** `UI → Build BattleScene UI`）
- [ ] 七日签到 `DailyRewardPanelUI` 增加 7 日格子布局与卡奖励预览 → Fix-5（代码已落地 2026-12-25：新增 `DailyRewardDayCellView` + `dayCells` 数组 + `DailyRewardPanelBuilder`；**资产待跑** `UI → Build Daily Reward Panel In MainScene`）
- [ ] 在线奖励计时改为独立 Coroutine 实时刷新 → Fix-6
- [ ] 抽奖系统扩展：多抽、保底、`SaveData.gachaPityCounter`（全项目 C# 0 命中，只在文档里出现过）→ 依赖经济数值方案，暂不进本轮
- [ ] 广告免费宝箱发卡时同步触发升级卡弹窗 —— 半完成：发卡 + 弹 `ShopCrateRewardPopupPanel` 已通，但 drawCount 在 `ShopManager` 里硬编码 1，且 `ShopItem_shop_ad_crate_*.asset` 资产并不存在（靠 configId 字符串硬编码选池绕过）→ Fix-1 后顺手补
- [x] ~~重新执行 `Shop Config Bootstrap` 与 `Achievement & Daily Reward Bootstrap` 以写入宝箱/签到奖池引用~~ —— 值已落盘（4/4 宝箱 `rewardConfigId`、7/7 签到 `upgradeCardPoolConfigId` 且第 7 天 = 2），且**这条指的菜单是错的**：`ShopConfigBootstrapMenu` 不写 `rewardConfigId`，补引用得跑升级卡菜单。Fix-3 之后重跑 Shop 菜单只剩「把 `rewardAmount` 写成货币数额」这一件事，不再影响发卡数。

---

## 任务 3：配置与联调

### 待完成
- [x] ~~确认 `GameSystems` 物体已挂载 `UpgradeCardManager`、`MetaRewardService`~~ → 功能上不阻塞：`GameBootstrapper` 的 `ResolveOrCreate` 在 prefab 没挂时会运行时 `AddComponent` 兜底，序列化字段回落 C# 默认值，而奖池 ID 默认值本就等于常量
- [x] ~~执行 `Upgrade Card → Create All Upgrade Cards & Reward Pools`~~ → 资产已全部存在
- [x] ~~执行 `Meta → Create Default Achievement & Daily Reward Assets`~~ → 7 条签到均已写入奖池
- [ ] 回归验证两个 bootstrap 的执行顺序：先 `Shop → Create Default Shop Assets` 再 `Upgrade Card → Create All Upgrade Cards & Reward Pools`，然后反序再跑一遍，两次结果里宝箱发卡数必须一致（Fix-3 之后这条不再危险，但也别照旧当作补引用的手段——Shop 菜单始终不写 `rewardConfigId`）
- [ ] 验证各来源发卡（7 条通路目前只通 4 条）：
  - [x] 商城普通/高级宝箱单抽与十连 —— 通，注意十连没有独立代码，等价于 `drawCount = 10`
  - [x] 主场景在线 / 离线 / 通关奖励卡片 —— 发卡通，**无弹窗**
  - [ ] 幸运抽奖按钮 —— 点了只亮红点，领不到（唯一调用点未入场景）→ Fix-1
  - [ ] 七日签到（第 7 日应额外抽 2 张）—— 发放逻辑与格子展示都已落地，**面板待跑菜单进 MainScene** → Fix-5
  - [ ] 战斗结束结算 —— 发卡通、结算数据现在会带卡列表并展示，**BattleScene UI 待跑菜单** → Fix-5
- [x] ~~旧存档迁移：确认 v2 → v3 后 `upgradeCardInventory` 字段正常初始化~~ → **版本号实际是 `SaveConstants.CurrentVersion = 4`**（v2→v3 与 v3→v4 两段迁移都有），两个字段在迁移里显式 `??=`，另有 `EnsureCollections` 在全链路与断链两条路径上兜底，正常。描述里的 v3 已过时。

---

## 已知缺陷（本轮复核挖到，TODO 之外）

1. ~~**`rewardAmount` 双语义，跑一次 Shop bootstrap 就炸发卡数**~~ → **Fix-3 已修**（2026-12-24）：抽卡次数改读新增的 `ShopItemSO.drawCount`，`rewardAmount` 归还货币语义；拆完之后暴露出新问题，见第 12 条。
2. ~~`GameOverPanelUI` 除标题外 7 个字段在 `BattleScene.unity` 里全未绑定，结算面板目前只显示标题（`BattleSceneUiBuilder` 的通用 overlay 工厂只写 `headerText`）~~ → **Fix-5 已改 builder**（新增 `CreateGameOverPanel` 逐字段写入，`BattleSceneUiBuilder.cs:437`），**资产待跑菜单**：`UI → Build BattleScene UI` 后该组件块内 `{fileID: 0}` 应为 0（修复前实测 8 处，含 `transition`）。同类问题在走通用工厂的另两个面板上仍在（2026-12-25 实测 `PausePanelUI` 块内 4 处 `{fileID: 0}`：`transition` + `resumeButton` / `restartButton` / `mainMenuButton`；`UpgradePanelUI` 只有 `pausedHintText` 一处，只是少一行提示文案），暂停面板的后果见第 14 条。
3. ~~`UIManager.dailyRewardPanel` 在 `BattleScene.unity` 里是 `{fileID: 0}`，`MainMenuPanelUI` 的签到入口 `ShowPanel("ui.sign_in")` 因未注册而无效~~ → **本条前提有误，2026-12-25 更正**：`MainMenuPanelUI` / `DailyRewardPanelUI` 在两个场景与全部 prefab 里按脚本 GUID grep 均 0 命中，这条链路根本没有入口，`UIManager.dailyRewardPanel` 属死字段。活着的签到入口在 MainScene，Fix-5 已把面板建到 MainScene 并由 `MainSceneBattlePageView` 打开；`UIManager.dailyRewardPanel` 继续留空，不补。
4. `AchievementManager.GrantReward` 完全不发升级卡：`MapRewardToCurrency` 的 `_ => CurrencyType.Gold` 会把 `RewardType = UpgradeCard` 的成就**静默发成金币**，无警告无日志。
5. `ShopManager.GrantRewardType` 对 `ShopRewardType.UpgradeCard` 恒 `return false`，任何绕过 `GrantReward` 直接调它的路径（如券兑换）都会静默不发卡；`TryClaimAdFreeSupply` 里靠 `granted |=` 才兜住，属可读性陷阱。
6. `ShopSupplySectionPanel` 的 `previewPoolId` 形参在方法体内从未被使用，传进来的正确池 ID 被丢弃——奖励预览的正确性目前纯靠 builder 一次性写进场景的 `previewPoolConfigId`。
7. `MetaRewardService.AccumulateOfflineTimeOnLoad` 写了 `accumulatedOfflineSeconds` 但未 `MarkDirty`，靠每次读档重算兜住。
8. **`ShopCrateRewardPopup` 的 4 个字段在 `MainScene.unity` 里是 `{fileID: 0}`**（`rewardCountText` / `cardScrollRect` / `cardGridRoot` / `cardSlotPrefab`，见 `MainScene.unity:37781-37784`），与 Fix-1 是同一类「builder 少写字段」问题：抽到卡后 `PopulateRewardGrid` 直接 `LogError("奖励网格未就绪…")` 并跳过九宫格，弹窗只剩标题和按钮。`ShopCratePopupBuilder` 现在 13 个字段全写，跑一次 `Build Shop Crate Popups In MainScene` 即可补齐。**2026-12-24 复核：仍未跑，4 行还是 `{fileID: 0}`**（跑 Fix-1 菜单时不会带上它）。
9. **同一个节点上的 `root: {fileID: 1314022816}` 指向自己且 `m_IsActive: 0`**：`ShopCrateRewardPopupPanel` 组件挂在默认隐藏节点上，`Awake`（内含 `Hide()`）推迟到首次 `Show()` 才执行并立刻把弹窗关掉，**第一次抽卡不弹窗、第二次起才正常**。修法见 Fix-1 备注的宿主/Root 分层。**2026-12-24 复核：仍在**（Fix-1 新增的两个宿主已按分层写法落盘，只有这个旧弹窗没改）。
10. MainScene 里的弹窗宿主（`ShopCrateRewardPopup` 与 Fix-1 新增的两个）都挂在页面根下、Canvas 同级 `BottomNav` 之前，遮罩盖不住底栏，弹窗打开时底栏仍可点穿。需要硬阻断时给宿主节点补 `Canvas` + `GraphicRaycaster` 并抬高 `sortingOrder`。
11. **`enumValueIndex = (int)StatType.X` 会写错成员**：`SerializedProperty.enumValueIndex` 是声明序号，而 `StatType` 带显式数值（`Damage = 10` 但声明序号是 5，[StatType.cs:8](Assets/Scripts/Contracts/StatType.cs#L8)），于是 `Damage` 被写成声明第 10 位的 `LightningDamage`（落盘值 15）。升级卡侧已在 Fix-2 修掉（builder 改按成员名写入 + `upgrade_card.attr.damage` 的 `targetStat` 校平为 10）；**同类坑在别处仍在**，已确认一处：[BuffConfigBootstrapMenu.cs:157](Assets/Editor/Config/BuffConfigBootstrapMenu.cs#L157) → `BuffData_AttackUp.asset:23` 的 `statType: 15`，即描述写着「+5 基础伤害」的 buff 实际加在 `LightningDamage` 上，`AttackUp` 目前不加攻击。其余 builder 里的 `enumValueIndex` 用法（`Assets/Editor` 全域共 43 处）**本轮未逐个审计枚举是否从 0 连续**，需要时可 sweep 一遍。
12. **宝箱商品的 `rewardType` / `rewardAmount` 是死配置**（Fix-3 拆字段后暴露）：`ShopManager.GrantReward` 的宝箱分支（[ShopManager.cs:576-584](Assets/Scripts/Shop/ShopManager.cs#L576-L584)）只发升级卡，商店 bootstrap 配在 4 个宝箱上的货币（800 / 8000 金币、10 / 100 钻，[ShopConfigBootstrapMenu.cs:55-90](Assets/Editor/Config/ShopConfigBootstrapMenu.cs#L55-L90)）**一分钱都不到账**；资产里现存的 `rewardAmount: 1/10/1/10` 是拆分前的残留，现在没人读，也不影响发卡数（按 `Shop → Create Default Shop Assets` 跑一遍后会变成货币数额，同样不发放）。**要不要宝箱附带货币属产品决策，本轮没替它拍**：要 → 在该分支补 `GrantRewardType(item.RewardType, item.RewardAmount)` 并把资产里的 `rewardAmount` 校平成货币数额；不要 → 把 4 个宝箱的 `rewardType` 改成 `UpgradeCard`、`rewardAmount` 归 0，让资产和行为一致（改前先看第 5 条：`GrantRewardType` 对 `UpgradeCard` 恒 `return false`）。展示端已按 configId 屏蔽这条歧义：`ShopSceneView` 的购买成功回调对宝箱不发货币文案，只走升级卡弹窗（[ShopSceneView.cs:228-231](Assets/Scripts/UI/Panels/ShopSceneView.cs#L228-L231)）；旧面板 `ShopPanelUI` 会照直显示 `args.RewardAmount`，但它在 `Assets/Scenes/` 里按脚本 GUID grep 为 0 命中，运行时不参与。
13. **`ConfigValidator.ValidateDatabase` 的类别清单里没有商店/升级卡/签到/成就**：`ConfigValidator.cs` 里 grep `ShopItems` / `UpgradeCards` / `RewardPools` / `DailyReward` / `Achievement` 均 0 命中，这几类 SO 的 `CollectValidationErrors` override 全是死代码（Fix-6 那条只提了升级卡两个 SO，商店侧同样中招，Fix-3 新加的 `drawCount` 校验也一起不生效）。
14. **BattleScene 的暂停面板进得去出不来**（Fix-5 扫同一个通用工厂时挖到，本轮没修）：`PausePanelUI` 的 `resumeButton` / `restartButton` / `mainMenuButton` 在 `BattleScene.unity` 里全是 `{fileID: 0}`（通用工厂只写 `panelId` / `root` / `titleText`，连按钮节点都没建），而全仓唯一的恢复入口是 `PausePanelUI.OnResume` → `GameManager.ResumeGame()`（`GameplayHudTopPanel.cs:152` 只调 `PauseGame()`，`KeyCode.Escape` 全仓 0 命中）。⇒ 战斗中点一次暂停键（HUD 顶栏）就永久卡在暂停屏，只能重启场景。修法同 Fix-5：像 `CreateGameOverPanel`（`BattleSceneUiBuilder.cs:437`）那样给暂停面板单独写一个 builder，把三个按钮建出来并写全字段——现在它走通用工厂 `CreateSimpleOverlayPanel<PausePanelUI>`（`BattleSceneUiBuilder.cs:98`）。

---

## 奖励来源对照表

| 来源 | 服务 / Manager | 奖池 configId | UI 入口 | 现状 |
|------|----------------|---------------|---------|------|
| 商城开宝箱 | `ShopManager` | `upgrade_card_pool.shop_crate_common/premium` | `ShopSceneView` | 通（单抽 1 / 十连 10，走 `ShopCrateRewardPopupPanel`） |
| 广告免费宝箱 | `AdRewardService` → `ShopManager` | 硬编码二分，`ad_crate` 资产缺失 | `ShopSceneView` | 通但恒 1 张 |
| 离线奖励 | `MetaRewardService` | `upgrade_card_pool.offline_reward` | `MainSceneRewardPanel` | 发卡通，无弹窗 |
| 在线奖励 | `MetaRewardService` | `upgrade_card_pool.online_reward` | `MainSceneRewardPanel` | 发卡通，无弹窗；倒计时不自动走 |
| 抽奖 | `MetaRewardService` | `upgrade_card_pool.lottery` | `MetaRewardPagePanel` / 侧边抽奖按钮 | **不可领取**（面板未入场景） |
| 七日签到 | `DailyRewardManager` | `upgrade_card_pool.daily_reward`（7/7 已配，第 7 日 2 张） | MainScene 签到横幅 / 签到按钮 → `DailyRewardPanelUI` | 发卡通 + 7 格展示已落地，**面板待跑菜单进 MainScene**（Fix-5） |
| 战斗结算 | `RunRewardSettlementService` | `upgrade_card_pool.run_settlement`（资产未写该键，走 `RunRewardSettlementSO.cs:42-43` 的 C# 默认值） | `GameOverPanelUI` | 发卡通，文字清单展示已落地，**BattleScene UI 待跑菜单**（Fix-5） |
| 通关奖励 | `MetaRewardService` | `upgrade_card_pool.stage_reward` | `MainSceneRewardPanel` | 发卡通，无弹窗 |

奖池条目数与权重（53 条，全为正整数，`drawCount` 均为 1）：

| 奖池 | 条目 | weight 区间 |
|---|---|---|
| `daily_reward` | 5 | 40–100 |
| `lottery` | 8 | 50–80 |
| `offline_reward` | 5 | 50–100 |
| `online_reward` | 5 | 50–90 |
| `run_settlement` | 6 | 50–90 |
| `shop_crate_common` | 8 | 50–150 |
| `shop_crate_premium` | 10 | 40–110 |
| `stage_reward` | 6 | 60–70 |

稀有度实际分布：11 张 `Common`，2 张通用卡（`attr_generic` / `skill_generic`）为 `Rare`。rarity 目前只影响 UI 星级与边框配色，**不参与抽取权重**——数值平衡目前靠策划手写的扁平权重表实现。

---

## 升级卡清单（13 张）

### 技能升级卡（7 + 1 通用）
| configId | 对应技能 |
|----------|----------|
| `upgrade_card.skill.shoot` | Shoot |
| `upgrade_card.skill.fire_rain` | Fire Rain |
| `upgrade_card.skill.ice` | Ice |
| `upgrade_card.skill.lightning` | Lightning |
| `upgrade_card.skill.thunder` | Thunder |
| `upgrade_card.skill.water_wave` | Water Wave |
| `upgrade_card.skill.heal` | Heal |
| `upgrade_card.skill.generic` | 随机技能卡 |

### 属性升级卡（4 + 1 通用）
| configId | 对应属性（StatType） |
|----------|---------------------|
| `upgrade_card.attr.max_hp` | MaxHp |
| `upgrade_card.attr.damage` | Damage |
| `upgrade_card.attr.move_speed` | MoveSpeed |
| `upgrade_card.attr.attack_speed` | AttackSpeed |
| `upgrade_card.attr.generic` | 随机属性卡 |
