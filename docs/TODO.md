# 升级卡系统 — 待办事项

> 最后更新：2026-12-30（第十二轮：**「未修复（待办）」里的 12 / 15 / 17 / 18 全部推到代码已落地，12 连资产一起落盘**。① 缺陷 12 按「付费宝箱发卡**不**附带那笔货币」定稿：4 个 `ShopItem_shop_crate_{common,premium}_{single,ten}.asset:22-23` 直接改成 `rewardType: 5`(UpgradeCard) / `rewardAmount: 0`（照 Fix-11 的「校平落盘值」路子改磁盘，不必跑菜单），[ShopConfigBootstrapMenu.cs](Assets/Editor/Config/ShopConfigBootstrapMenu.cs) 从此也写 `UpgradeCard / 0`；`ShopItemSO.CollectValidationErrors` 加硬规则「`rewardType == UpgradeCard` 且 `rewardAmount > 0` 报错」，`ConfigValidator.ValidateUpgradeCardPoolConsumers` 对付费商品补「配了货币 = error / 配了非发卡类型 = warning / 0 价商品没配数额 = warning（会回落内置表）」⇒ 死配置再也写不出来。广告免费补给箱反过来：`ShopManager.TryResolveAdFreeSupply` 改**资产优先**（资产 `RewardAmount > 0` 时用资产，否则回落内置表），改资产从此能改行为。② 缺陷 15 的结构根治：新增 [IPopupPanel.cs](Assets/Scripts/UI/Core/IPopupPanel.cs)（`IsPopupOpen` / `ClosePopup`，`UiPanelBase` 在基类实现、四个 `MonoBehaviour` 弹窗各自实现）与 [PopupLayerEditorUtility.cs](Assets/Editor/PopupLayerEditorUtility.cs) + 菜单 `UI → Consolidate Popup Layer In MainScene`，把六个弹窗宿主提到与 `BottomNav` 同级的常驻 `PopupLayerRoot`（自带 `Canvas`(`overrideSorting`, `sortingOrder = 100`) + `GraphicRaycaster`）；`MainSceneView` 新增 `popupLayer` 字段并在 `ShowPage` 里 `CloseOpenPopups()` 逐个 `Hide()`；四条 Build 菜单（Meta / 签到 / 背包 / 商城弹窗）的父节点统一走 `ResolvePopupLayerOrDefault`，`PinBottomNavToCanvas` 顺带把弹窗层压回最后。字段没接线时**行为与本轮之前一致**。③ 缺陷 17：`UpgradeCardIconPainter` 加 6 种造型（Coin / Gem / Crate / AdPlay / Calendar / Medal）+ 24 条 Specs，新增 [ConfigIconAssetMenu.cs](Assets/Editor/Config/ConfigIconAssetMenu.cs) 与菜单 `Config → Generate Config Icons And Bind`（目录 `Assets/UI/Sprites/Icons/config/`，`Shop → Create Default Shop Assets` 末尾自动补跑一次），规格进 [ui_icon_export_manifest.md](version_02/ui_icon_export_manifest.md) 新增的 M 段（顺带补上 L 段漏掉的第 9 个池 `ui_card_pool_achievement`）。④ 缺陷 18：新增 [PopupTransitionEditorUtility.cs](Assets/Editor/PopupTransitionEditorUtility.cs) 与菜单 `UI → Add Popup Transitions In MainScene`，六个 builder 在各自 `Apply` 之后调 `EnsureFadeTransition`（顺序有坑，写在工具注释里）；四个 `MonoBehaviour` 弹窗补 `transition` 字段与 `Show` / `Hide` 里的 `PlayShow` / `PlayHide(DeactivateRoot)` 分支。`Root` 是全屏拉伸 ⇒ `slidePixels` 统一写 0 只做淡入淡出，避免位移让遮罩顶边露缝。编译侧 `Assembly-CSharp`（含新文件）与 `Assembly-CSharp-Editor` rsp 重放各 **0 `error CS`**。**资产待跑菜单**：`UI → Consolidate Popup Layer In MainScene`、`UI → Add Popup Transitions In MainScene`、`Config → Generate Config Icons And Bind`，加上第十一轮的 `UI → Block Popup Click-Through In MainScene` 与第十轮的 `UI → Build Pause Panel In BattleScene`（缺陷 14）。缺陷清单现在 **已修复 13 + 已定性关闭 1 + 未修复 4**（四条都只剩跑菜单 + Play 验收）。本轮故意没做：把 `EnsurePopupRootBlocking` 接进四个弹窗 builder、`UpgradeCardConfigBootstrapMenu` 里那套 private 的枚举写入没收敛到共用工具、BattleScene 侧弹窗的同款过渡（那边已有 4 个 `UiPanelTransition`，缺的是 Meta 那类宿主分层）。）
>
> 上一轮（2026-12-30 第十一轮：**「未修复」前五项 —— 缺陷 5 / 6 / 7 / 10 / 11 —— 全部推到代码已落地**。① 缺陷 5：`ShopManager.GrantRewardType` 的 `UpgradeCard` 分支不再静默 `return false`，改 `LogError` 并点名「这条路径给不出奖池 ID」（签名多带一个 `contextId`，三个调用点都传商品/补给位 ID，报错能直接定位链路）；`CanExchangeAdTickets` 在**扣券前**就拒掉配成 `UpgradeCard` 的兑换项（`ExchangeRule` 只有 `rewardType` + `rewardAmount`，本来就表达不了奖池）；`TryClaimAdFreeSupply` 的 `granted |=` 拆成两个独立判据 —— 先发**可回退**的货币、再发**不可回退**的卡，只成一半时按 Fix-12 的口径退款且**不记**每日次数 ⇒ 玩家可安全重试。**行为改动一条**：广告宝箱「卡发失败」过去记成功并吃掉一次次数，现在算失败且退钱。② 缺陷 6：补给箱预览改**以商品资产的 `rewardConfigId` 为准**（走早已存在、此前只被 `ShopSceneView` 用的 `TryGetCrateRewardPoolConfigId`），`RefreshCrate` 那个死参退为「资产没配引用时才兜底」，widget 新增 `SetPreviewPoolConfigId`（空串不覆写，免得把能用的预览刷成空池）⇒ 预览与发放同源；**现状行为不变**（6 个宝箱资产的 `rewardConfigId` 与场景里的 `previewPoolConfigId` 逐个相同），消掉的是漂移风险。③ 缺陷 7：`MetaRewardService.AccumulateOfflineTimeOnLoad` 两处补 `MarkDirty`（`:388` 早退分支与 `:403` 正常分支），少这行时「开机后立刻退出 / 心跳没跑起来」会把那段离线时长丢掉、下次开机重算。④ 缺陷 11：44 处 / 18 文件的 `enumValueIndex = (int)枚举` 全域审计完成 —— **真错值只有 1 处**：`BuffConfigBootstrapMenu` 把 `(int)StatType.Damage = 10` 当声明序号使，落到序号第 10 位的 `LightningDamage`（底层 15）⇒ 描述写「+5 基础伤害」的 buff 一直加在**闪电伤害**上，`BuffData_AttackUp.asset:23` 实测就是 `statType: 15`；另有 1 处靠越界钳位才写对（`SkillType.None = 99`）、3 处 `[Flags]` 的 `EnemyAbilityTag` 巧合正确（属别的模块，故意没动），其余 37 处目标枚举实测**从 0 连续**、写法成立。修法是新工具 [SerializedEnumPropertyWriter.cs](Assets/Editor/SerializedEnumPropertyWriter.cs)：先按 `enumDisplayNames` 精确同名、失配按托管序号 + 去空格同名校验、都不成立就 `LogError` 返回 false（**绝不回落到 `(int)value`**）+ 写后回读；Buff 侧四处已全部换掉，并把该资产的 `statType` 校平为 `10` ⇒ **跑不跑 `Config → Create All Buff Assets` 结果都一样**。⑤ 缺陷 10：新增 [MainScenePopupInputBlockerBuilder.cs](Assets/Editor/MainScenePopupInputBlockerBuilder.cs) 与增量菜单 `Attack Barbarians → UI → Block Popup Click-Through In MainScene`，给六个弹窗的序列化 `root` 补 `Canvas`(`overrideSorting`, `sortingOrder = 100`) + `GraphicRaycaster`；本轮顺带**更正原条目的说法** —— 六个 `Scrim` 实测全是全屏 + `m_RaycastTarget: 1`，缺的只是排序优先级（`UiPageStructureEditorUtility.PinBottomNavToCanvas` 刻意 `SetAsLastSibling` 让底栏压住遮罩），层级与底栏设计都没动。编译侧 `Assembly-CSharp` 与 `Assembly-CSharp-Editor` rsp 重放各 **0 `error CS`**。**资产待跑菜单**：`UI → Block Popup Click-Through In MainScene` 一条（跑过才有那六个子 Canvas；`Create MainScene` 全量重建会清掉它们，重跑本菜单即可）。缺陷清单现在 **已修复 12 + 已定性关闭 1 + 未修复 5**。本轮故意没做：把 `EnsurePopupRootBlocking` 接进四个弹窗 builder（重建后自动生效，独立一笔）、缺陷 12 的「宝箱要不要附带货币」决策、15 / 17 / 18 的根治。）
>
> 上一轮（2026-12-30 第十轮：**任务 1 三条待办与任务 2 的成就发卡推到「代码已落地」，另加暂停面板的 builder**。① [BattleSceneUiBuilder.cs](Assets/Editor/BattleSceneUiBuilder.cs) 新增 `CreatePausePanel`（与 `CreateGameOverPanel` 同形，把三个 Button 节点建出来 + `panelId` / `root` / `transition` / `titleText` / `resumeButton` / `restartButton` / `mainMenuButton` / `mainSceneName` 八个序列化字段逐个 `FindProperty` 写全）与**增量**菜单 `Attack Barbarians → UI → Build Pause Panel In BattleScene`（只 `DestroyImmediate` 重建 `PausePanel` 节点并回绑 `UIManager.pausePanel`，自动 `SaveScene`，不必为三个按钮吃一次全量重建）⇒ 缺陷 14 从「只能等人」变成「跑一条菜单」。② `AutoAttacks` / `UpgradeOptions` / `RewardPools` 三类进 `ConfigValidator` 两轮清单；加之前先按 `UpgradeOptionSO.CollectValidationErrors` 的规则静态预跑存量：119 个 upgradeOption（effectType 112×SkillBuff / 6×SkillUnlock / 1×StatBuff）+ 1 autoAttack + `RewardPool_Default` 的 119 条条目 ⇒ **0 预期 error、0 重复 configId**，不会给校验屏添红字。③ 删掉 `MainSceneBattlePageView.upgradeCardPopup` 死字段与两处 builder 写入（`MetaRewardPageBuilder.WireBattlePage` 少一个参数），弹窗仍靠自身 `OnEnable` 订阅 `UpgradeCard.Granted` 起来。④ 属性卡补 `UpgradeCardSO.maxLevel`（默认 10，与 `SkillDataSO` / `TalentDataSO` 同形）：用卡端 `TryApplyAttributeCard` 按上限截断、到顶整单失败并退回卡（同技能卡），部分到顶时张数全扣但文案标注；折算端 `PlayerRuntimeStats` 对超限的历史存档值夹一次并报 warning；背包格子文案改「累计 N/M 级 · 已满」；builder 保住策划手调值（只在该值非正时落默认 10）。⑤ 成就发卡接通：`AchievementDataSO` 补 `upgradeCardPoolConfigId` + `upgradeCardDrawCount`（与签到同形，可并存），`AchievementManager.GrantReward` 照签到侧加 `!= UpgradeCard` 守卫 + `TryGrantFromPool`，**缺引用时硬失败、绝不改发货币**；新增 `upgrade_card_pool.achievement` 奖池（5 条条目 + icon token）与 `UpgradeCardRewardSource.Achievement = 8`；领取文案改中文（原样会把枚举名 `UpgradeCard` 打上屏幕）。顺带审出 `AchievementTargetType` 是 0～6 连续 ⇒ [AchievementDailyConfigBootstrapMenu.cs:127](Assets/Editor/Config/AchievementDailyConfigBootstrapMenu.cs#L127) 的 `enumValueIndex = (int)` 写法成立。编译侧 `Assembly-CSharp` 与 `Assembly-CSharp-Editor` rsp 重放各 0 `error CS`。**资产待跑菜单**：`UI → Build Pause Panel In BattleScene`、`Upgrade Card → Create All Upgrade Cards & Reward Pools`（建成就池 + 给 4 张属性卡写 `maxLevel` + 绑新池图标）。本轮只落地代码与新池，没动 4 条成就是否发卡（策划在 Inspector 填两字段即可）。仍挂着：任务 2 的 lottery 池中档具体卡（方案已定：新增 3 张技能强化卡，见任务 2 待完成）、缺陷 15 / 18 的根治。）
>
> 再往前（2026-12-30 第九轮：**任务 1 / 2 / 3 与「已知缺陷」全量对账** —— 三路并行复核（代码 / 场景资产 / 配置资产）+ rsp 重放，把两份清单按实际状态重排：任务 1、任务 2 的**代码与资产项全部闭环**，待完成剩 5 条：任务 1 三条是刻意延后项，任务 2 两条分别是缺陷 4（成就发卡未接，当前无资产触发）与 `lottery` 池缺中档具体卡的数据债；任务 3 只剩 Play 表现验收；缺陷清单改成「已修复 / 已定性不修 / 未修复」三档，未修复 **11 条**（新增 2 条：`icon` 空引用在商店 / 签到 / 成就三类配置资产共 24 处、MainScene 全域 0 个 `UiPanelTransition`）。**最要紧的仍是缺陷 14**：`BattleScene.unity:5149-5151` 三个按钮仍是 `{fileID: 0}`，而 `GameManager.ResumeGame()` 全仓唯一调用点是 [PausePanelUI.cs:55](Assets/Scripts/UI/Panels/PausePanelUI.cs#L55) ⇒ 战斗中一暂停就出不来，且 `BattleSceneUiBuilder.cs:98` 仍走通用 overlay 工厂（全仓无 `CreatePausePanel`），**这条不是跑菜单能补的，得先写 builder**。顺带更正三处旧说法：`MigrateV4ToV5` 在 [SaveVersionMigrator.cs:56](Assets/Scripts/Save/SaveVersionMigrator.cs#L56) 而非 `SaveManager.cs`；`enumValueIndex` 实测 **44** 处不是 43；两个商城弹窗宿主挂在 `ShopPageRoot`（`MainScene.unity:16853`）下而非 `BattlePagePanelRoot`，缺陷 15 那段对它们不适用。本轮**只改文档，未动任何代码与资产**（HEAD `04673b4`，`git status` 除本文件外无改动）。）
>
> 上一轮（2026-12-30 第八轮）：**任务 3「配置与联调」收口 —— 把两处「静默发错奖」改成硬失败，并给三条来源加开机自检**。① 任务 3 的 bootstrap 跑序条目按代码定性闭环：两个菜单写的字段完全不相交（`ShopConfigBootstrapMenu.CreateOrUpdateItem` 只写价格/货币/`rewardAmount`，`UpgradeCardConfigBootstrapMenu.UpdateShopItem` 只写 `rewardConfigId`/`drawCount`），实测 6 个宝箱资产 6/6 两个字段都齐 ⇒ 跑序无关，不必再跑两遍回归；但**只跑 Shop 菜单**过去会留下「宝箱没奖池引用」的半成品，而 `GrantReward` 会静默改发 `rewardAmount` 那笔货币（缺陷 12）—— 现在 `CanPurchase` 在扣费前就拒，`GrantReward` 里也没有退回发货币的分支了。② `TryPurchase` 补退款：扣了钱才发奖失败过去只 `RaiseShopPurchaseFailed`，钱悬空（同文件 `TryExchangeAdTickets` 对券是有退的），新增 `ResourceChangeReason.ShopRefund = 14`。③ 三条自检：`MetaRewardService.Initialize` 校验自己那四个奖池 ID 解析得到吗（`TryResolvePool` 为此改 public，并补空 ID 的 NRE 守卫）、抽奖池的保底条目是否只有通用卡（**当前确实只有**：`lottery` 池 8 条里达 `Rare` 的就是 `skill.generic` / `attr.generic`，所以 Fix-11 那句「保底兑现不出中档卡」现在开机就有一条 `LogWarning` 顶着，不再靠文档记）、`ShopConfigBootstrapMenu` 跑完点名还缺 `rewardConfigId` 的宝箱。`ConfigValidator` 同步把「该发卡却没配奖池引用」从静默跳过改成 error。编译侧 `Assembly-CSharp` 与 `Assembly-CSharp-Editor` rsp 重放各 0 `error CS`。任务 3 剩下三小条纯 Play 表现验收，见下。）
>
> 再往前（2026-12-29 第七轮）：**枚举定性更正** —— 第六轮那句「原生枚举名缓存过期」是错的，真因（已验证）是 `SerializedProperty.enumDisplayNames` 返回 Unity 6 人性化拆词名字（`MaxHp` → `"Max Hp"`、`PercentAdd` → `"Percent Add"`），按成员名 `IndexOf` 只会漏多词成员；`SetEnumByName` 已改成按托管序号定位 + 去空格同名校验，反射兜底与回读校验留着当保险。**四张属性卡的资产在第六轮那次跑里已被兜底写对**（`statType: 1/10/2/3`、`modifierType: 1`），属性卡加成不再是 0。同日第六轮：**修掉两处让第五轮那两个菜单跑不动 / 跑错数据的坑** —— ① `ShopCratePopupBuilder` 改成用 `FindFirstObjectByType<ShopSceneView>(FindObjectsInactive.Include)` 找商城视图：`ShopSceneView` 挂在默认隐藏的 `ShopPageRoot` 上，`FindObjectOfType` 只遍历激活对象，所以明明跑过 Build Shop Page 也报「未找到」；② `UpgradeCardConfigBootstrapMenu` 的按名写枚举加了反射兜底（按底层数值写）+ 写后回读校验，并查明这是真 bug 不是噪音 —— 4 张属性卡的 `attributeModifiersPerLevel` 里 `statType` 有三张落成 `None`、`modifierType` 四张全落成 `Flat`，**用卡后属性加成实际为 0**，新记缺陷 16（含 10 秒定性判据与补救步骤）。同日第五轮：**任务 2 收尾 —— Fix-8 ~ Fix-11 代码全部落地**。Fix-8 广告免费宝箱发卡改走商品资产（新增两条 `shop.ad_crate_*` 资产由 Shop 菜单生成，奖池与抽数不再硬编码），顺带堵掉「弹窗再抽一次」能把 0 价广告位当普通商品买的洞；Fix-9 给 `ShopCratePopupBuilder` 的两个弹窗拆出常驻激活宿主 + 默认隐藏 `Root`（缺陷 9 的根因，builder 侧已修，**待跑菜单**）；Fix-10 主城侧边「幸运抽奖」改成只开面板、不再顺手直接领取，`DailyRewardPanelUI` / `MetaRewardPagePanel` 补上随页面切换自收口（缺陷 15 剩余两项）；Fix-11 抽奖多抽 + 保底落地：`SaveData.gachaPityCounter` + 存档版本 **4 → 5**（`MigrateV4ToV5` 已挂进 switch），阈值与次数是 `MetaRewardService` 上的序列化字段，默认 **10 抽 / Rare 起步 / 单抽**，改数不改代码。同日第四轮：**Fix-7 稀有度权重乘数代码落地** —— 抽取与爆率预览改读新属性 `UpgradeCardPoolEntryConfig.EffectiveWeight`（基础权重 × 条目覆写 × 稀有度乘数），乘数表在 `UpgradeCardConstants.GetRarityWeightMultiplier`，取值照抄局内 `UpgradeManager.GetEffectiveWeight`；条目上新增可覆写字段 `weightMultiplier`（默认 1，老资产不用重跑菜单）。至此**任务 1 的代码项全部收口**，只剩三处场景资产债（见下）。同日第三轮的 **Fix-6 代码全部落地并按评审补了 6 处** —— 升级卡背包面板 + 格子组件 + 主城「卡包」入口、四条 Meta 倒计时改 UI 侧每秒轮询、`ConfigValidator` 五类进清单并补双向引用 / 权重 / 奖池消费端校验；补修的是背包随页面切换不收口（新记为缺陷 15）、奖池消费端检查被空池守卫误屏蔽、商店校验口径与 `ShopManager` 不一致、通用卡展开导致的孤儿误报、点一次「使用」重建两遍格子列表。背包的场景资产**待跑** `Attack Barbarians → UI → Build Upgrade Card Bag Panel In MainScene`。上一轮的 Fix-1 ~ Fix-5 资产状态不变：`7ef779e 创建UI资源` 重建并入库了两个场景，`8774e4d` 带进 21 张图标 PNG 与 21 处 `icon` 绑定、4 张属性卡的 `attributeModifiersPerLevel`。缺陷 8 经复核**其实早已闭环**（4 个字段在场景里全绑），旧菜单待跑的说法只剩缺陷 9 那一个）

> 范围：升级卡数据、奖励发放、各场景领取页面

---

## 复核结论摘要

系统此前的形态是「**只进不出的抽卡器**」：抽取、发放、爆率预览、展示全都通了，但没有任何消费端——卡用不掉、卡上的效果载荷没人读、配套的存档字段连写入方都不存在。

2026-12-24 之后：**出口已经打通**（`UpgradeCardManager.TryUseCard` 扣卡并写 `skillLevels` / `attributeBaseLevels`，`PlayerRuntimeStats` 会读属性等级），**宝箱发卡数与金币数额已分字段**（Fix-3：`ShopItemSO.drawCount` 只管抽卡次数），**结算与签到两条展示链路已接通并入场景**（Fix-5）。到 2026-12-29 复核，Fix-1 ~ Fix-5 的代码与资产**都已落地**，用卡的数值出口不再悬空。同日第二轮 **Fix-6 代码落地**：背包面板 / 格子 / 主城入口、倒计时自刷新、配置校验接线都写完了（`GetCardCount` / `GetAllUpgradeCards` 首次有了 UI 消费者），但背包的场景资产还没跑菜单 ⇒ ~~现在点主城入口打不开背包，得先跑 `UI → Build Upgrade Card Bag Panel In MainScene`~~（**2026-12-30 复核：该菜单已跑，背包面板已入库**）。同日第四轮 **Fix-7 代码落地**：稀有度开始参与抽取权重（详见 Fix-7 小节），**任务 1「构建所有升级卡」的代码项至此全部收口**。当时列的三处场景资产债，**2026-12-30 复核只剩一处**：背包面板（`UpgradeCardBagPanel` 宿主 `m_IsActive: 1` + `Root` `m_IsActive: 0`，16 个序列化字段除 `transition` 全绑）与两个商城弹窗（`ShopCrateRewardPopup` / `ShopCratePoolPreview` 同样已拆成宿主 + `Root` 两层）都已随菜单跑完入库；只剩 BattleScene 暂停面板的三个按钮仍是 `{fileID: 0}`（缺陷 14，战斗中点暂停出不来）。同日第八轮 **Fix-12 落地**：宝箱缺 `rewardConfigId` 时不再静默改发货币、扣费后发奖失败补退款、`MetaRewardService` 开机自检四个奖池 ID 与保底可用性 —— 任务 3「配置与联调」里唯一还能用代码推进的部分已做完，剩下的是 Play 表现验收。同日第九轮把任务 1 / 2 / 3 与缺陷清单按实测状态重排（下述）。

2026-12-30 第十二轮更新后的计数（与下面三段一一对应，改完请同步）：任务 1 已完成 18 / 待完成 3，任务 2 已完成 20 / 待完成 1，任务 3 已完成 11 / 待完成 6（其中 5 条是 Play 验收，第 6 条是「跑一条增量菜单」）；已知缺陷 18 条 = 已修复 13（第十一轮移入 5 / 6 / 7 / 10 / 11，第十二轮移入 12）+ 已定性关闭 1 + 未修复 4（14 / 15 / 17 / 18 —— 四条的**代码与 builder 都已落地**，差的只是跑增量菜单与 Play 验收）。

结构性事实，写文档时注意：

- 数据类不在 `Assets/Scripts/UpgradeCard/` 下，而在 [Assets/Scripts/Config/Data/](Assets/Scripts/Config/Data/)（`UpgradeCardSO.cs`、`UpgradeCardRewardPoolSO.cs`）；`Assets/Scripts/UpgradeCard/Data/` 是个空目录。
- 索引方式是 `ConfigDatabaseSO` 上的两个序列化 List（静态列表，**不是扫目录**），21 个资产 guid 与 `ConfigDatabase.asset` 双向一致，无 missing。
- 奖池引用有效性 OK：13 张卡全部被至少一个奖池引用，0 孤儿 / 0 零权重。

---

## 修复顺序（本轮子任务）

按依赖与风险排序，一条一条做，每条独立可提交。

### Fix-1 · 场景接线：把两个已写好的面板接进 MainScene —— ✅ 已完成（2026-12-24 复核，剩 Play 模式验收）

- **原现状**：[MetaRewardPagePanel.cs](Assets/Scripts/UI/Panels/MetaRewardPagePanel.cs) 与 [UpgradeCardRewardPopupPanel.cs](Assets/Scripts/UI/Panels/UpgradeCardRewardPopupPanel.cs) 类是完整的，但两个面板当初未进场景，`metaRewardPage` / `upgradeCardPopup` 均为 `{fileID: 0}`；运行时调用点全走 `?.`，所以**静默空转、不报错、也不生效**。
- **改动点**：新增 [MetaRewardPageBuilder.cs](Assets/Editor/MetaRewardPageBuilder.cs)（菜单 `Attack Barbarians → UI → Build Meta Reward Page And Card Popup In MainScene`），在 `BattlePagePanelRoot` 下生成两个面板的占位层级（`Image` + `TextMeshProUGUI` + `Button` 纯色块，沿用 MainSceneBuilder 的霓虹色板），并写回 `MainSceneBattlePageView` 的 `metaRewardPage` / `upgradeCardPopup`；[MainSceneBuilder.cs](Assets/Editor/MainSceneBuilder.cs) 的全量生成路径同步调用这两个 builder（`MainSceneBuilder.cs:167-171`、绑定在 `:190-191`；2026-12-29 复核行号）。
- **2026-12-24 落盘复核**（菜单已跑过，结果已提交在 `c241e49`）：
  - `MainScene.unity:53277-53278` 两行已绑：`metaRewardPage: {fileID: 1688301487}`、`upgradeCardPopup: {fileID: 297415758}`，不再是 `{fileID: 0}`。
  - 两个组件的序列化字段逐个非空：`MetaRewardPagePanel` 的 `root / statusText / closeButton / onlineReward / offlineReward / lotteryReward / stageReward` 7 项、`UpgradeCardRewardPopupPanel` 的 `root / titleText / cardListText / confirmButton` 4 项全部有值。
  - 宿主 / Root 分层正确：`MetaRewardPagePanel` 与 `UpgradeCardRewardPopup` 两个宿主 `m_IsActive: 1`，其下 `Root` 子节点 `m_IsActive: 0`（弹窗 `Awake` 会调 `Hide()`，挂默认隐藏节点会导致首次不弹窗）。
  - 四条奖励行的 `action` 分别为 12 / 14 / 3 / 13，与 [MainSceneTypes.cs:4](Assets/Scripts/UI/Panels/MainSceneTypes.cs#L4) 的 `OnlineReward / OfflineReward / LuckyDraw / StageReward` 声明序一致（该枚举从 0 连续，`enumValueIndex = (int)value` 成立）。
  - `metaRewardPage.statusText`（`MainScene.unity:1017083025`）与 `MainSceneBattlePageView.statusText` 是同一节点，失败提示不掉。
- **2026-12-29 复核**（`7ef779e` 重建场景后行号已变，结论不变）：`MainScene.unity:59647-59648` 仍是 `metaRewardPage: {fileID: 1688301487}`、`upgradeCardPopup: {fileID: 297415758}`，两个 fileID 在文件内都能解到组件（宿主节点 `MetaRewardPagePanel` / `UpgradeCardRewardPopup` 均 `m_IsActive: 1`）。
- **剩余验收**：需 Play 模式确认——在线/离线/通关/签到四种来源发卡后能弹升级卡弹窗（战斗结算在 BattleScene，见 Fix-5）；幸运抽奖按钮点下去能真的领到卡（`TryClaimLottery` 唯一调用点在 `MetaRewardPagePanel`，[MetaRewardPagePanel.cs:114](Assets/Scripts/UI/Panels/MetaRewardPagePanel.cs#L114)，宿主已入场景）。
- **备注**：
  - `UpgradeCardRewardPopupPanel` 是 `OnEnable` 订阅 `UpgradeCard.Granted` 的，组件一进场景即自动生效；`upgradeCardPopup` 字段本身在代码库里其实无人使用（纯死字段，可考虑直接删）。
  - **宿主/Root 必须分层**：组件挂在常驻激活的宿主节点上，显隐交给序列化的 `root` 子节点。两个 Presenter 的 `Awake` 都调用 `Hide()`，把组件直接挂在默认隐藏节点上（`ShopCratePopupBuilder` 的写法）会让 `Awake` 推迟到首次 `Show()` 时执行并立刻自我关闭——首次发卡不弹窗，且弹窗的 `OnEnable` 订阅永远不发生。
  - 两个宿主放在 `BattlePagePanelRoot` 下而不是 Canvas 根：主城页 / 商城页由 `MainSceneView.ShowPage` 互斥激活，补给箱抽卡仍只由 `ShopPageRoot` 下的 `ShopCrateRewardPopupPanel` 弹窗，两条弹窗不会叠。
  - `MetaRewardPagePanel.statusText` 绑到主城已有的底部 `StatusText`（与 `MainSceneBattlePageView.statusText` 同一节点）：接线前在线/离线/通关领取失败的提示走 `MainSceneBattlePageView.SetStatus`，接线后失败分支被 `metaRewardPage.TryHandleAction` 提前接管，复用同一节点才不掉这条提示。


### Fix-2 · 用卡出口 + `attributeBaseLevels` 读取端 —— ✅ 代码 + 资产已落地（2026-12-29 复核），剩 Play 模式验收与用卡入口（Fix-6）

- **原现状**：`UpgradeCardManager` 只有 `TryAddCard`（`count <= 0` 直接 return false），只能加不能减；全项目没有任何 `TryConsume/Use/Spend/Apply` 路径。`UpgradeCardSO` 上的 `levelsPerCard / skillConfigId / targetStat` 在资产里填好了但零读者。`SaveData.attributeBaseLevels` 的两个访问器零调用者，`PlayerRuntimeStats.CollectAllModifiers` 的四源合并里根本没有它——**四维局外加成实际来自 `talentLevels + equipment + permanentUpgrades`**。
- **落地内容**：
  1. [UpgradeCardManager.cs:105](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L105) `TryUseCard(cardConfigId, count, out message)`（另有两张便利重载 `:86` `:91`）：先校验库存 → `TryConsumeCard`（`:163`，照 [BuffUnlockService.cs:198](Assets/Scripts/Meta/BuffUnlock/BuffUnlockService.cs#L198) 的模式，扣到 0 时条目移除）→ `TryApplyCardEffect` 按 `Category` 分派，结算失败原路退回卡。
     - 技能卡：`skillLevels[card.SkillConfigId] += levelsPerCard × 张数`，按 `SkillDataSO.MaxLevel` 截断；等级从 0 抬起时补发 `GameEvents.RaiseSkillUnlocked`。**副作用**：`SkillUnlockService.IsMetaUnlocked` 把 `skillLevels > 0` 当作解锁判据（[SkillUnlockService.cs:125](Assets/Scripts/SkillSystem/SkillUnlockService.cs#L125)），所以技能卡可以直接越过时长门槛解锁技能——要不要留这条，等产品拍。
     - 属性卡：`attributeBaseLevels[card.TargetStat] += levelsPerCard × 张数`，**当前无上限**（配置里也没有上限字段，留给策划）。
     - 通用卡（`GenericSkill` / `GenericAttribute`）在发放时已随机展开，库存里不该出现，用卡时直接拒绝并给文案。
  2. `GameConstants.EventKeys.UpgradeCardUsed = "UpgradeCard.Used"`（[GameConstants.cs:135](Assets/Scripts/Core/L0/GameConstants.cs#L135)）+ [GameEvents.cs:923-934](Assets/Scripts/Events/GameEvents.cs#L923-L934) 的 Raise/Subscribe/Unsubscribe 三件套 + 新负载 [UpgradeCardUsedEventArgs.cs](Assets/Scripts/Events/UpgradeCardUsedEventArgs.cs)（含 `AppliedLevels` 与结果文案）。
  3. [PlayerRuntimeStats.cs:319](Assets/Scripts/Player/PlayerRuntimeStats.cs#L319) 新增 `ApplyAttributeBaseLevelsFromSave`（在 `Initialize` 里与 `ApplyPermanentGrowthFromSave` 同批调用），把四维累计等级 × 属性卡每级修正折算进第五条修正源 `attributeBaseModifiers`（`CollectAllModifiers` `:226` 追加）。**用卡在主城、战斗场景进 `PlayerController` 时重建快照**，所以不需要运行时刷新通道。
  4. 每级加成的数值来源新增字段 `UpgradeCardSO.attributeModifiersPerLevel`（[UpgradeCardSO.cs:31](Assets/Scripts/Config/Data/UpgradeCardSO.cs#L31)，`List<StatModifierConfig>`，语义与 `TalentDataSO.modifiersPerLevel` 一致），由 [UpgradeCardConfigBootstrapMenu.cs:214](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L214) 写入。首版占位值（PercentAdd）：MaxHp 0.03 / Damage 0.02 / MoveSpeed 0.01 / AttackSpeed 0.01 —— 与现有天赋每级加成（`TalentData_MaxHp.asset` +5%、`TalentData_AttackDamage.asset` +3%）同量级，**待策划改数**。
- **顺带修掉的资产错值**：属性卡的 `targetStat` 原先用 `enumValueIndex = (int)StatType` 写入，而 `StatType` 带显式数值（`Damage = 10`，声明序号是 5），于是 `upgrade_card.attr.damage` 的 `targetStat` 被写成 15（= `LightningDamage`）。改为按成员名写入（`SetEnumByName`，[UpgradeCardConfigBootstrapMenu.cs:254](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L254)），并已把该资产的 `targetStat` 校平为 10。其余三张属性卡（1/2/3）原本就正确。同类坑仍在 `BuffConfigBootstrapMenu.cs:157`，见「已知缺陷」第 11 条。
- **你要做什么**：~~跑一次 `Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`~~ —— **已跑过**：2026-12-29 复核 4 张属性卡的 `attributeModifiersPerLevel` 均已写入（`UpgradeCard_upgrade_card_attr_max_hp.asset:25-29` = 0.03、`..._damage.asset` = 0.02 且 `targetStat: 10`、`..._move_speed.asset` / `..._attack_speed.asset` = 0.01），`..._attr_generic.asset` 为空列表（通用卡发放时已展开，符合预期）。
- **验收**：
  1. 用一张属性卡后 `attributeBaseLevels` 对应维度 +1，进战斗 `RebuildSnapshot()` 的该维度含加成（100 HP 基础上 +3%/级）。
  2. 用一张技能卡后目标技能等级 +`levelsPerCard`，满级时返回失败并退回卡；库存 -1，扣到 0 时条目从 `upgradeCardInventory` 消失。
  3. 存档重载后数值一致（`SaveImmediate` 已落盘）。
  4. 无 UI 入口时的自证路径：Play 模式选中 `GameSystems` 上的 `UpgradeCardManager` 组件 → 右键 `Debug/Use One Upgrade Card`（[UpgradeCardManager.cs:295](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L295)）→ Console 打印两张卡的成功/失败文案与剩余库存。
- **还剩**：用卡的 UI 入口 —— Fix-6 已建背包面板与主城入口，~~**资产待跑菜单**~~（`UI → Build Upgrade Card Bag Panel In MainScene` **已跑并入库**，2026-12-30 复核见 Fix-6 小节）；`UpgradeCard.Used` 原先零订阅，Fix-6 起由 `MainSceneView`（刷红点与状态栏）与背包面板自身订阅；属性等级无上限；`upgradeCardPopup` 仍是死字段（Fix-1 备注）。

### Fix-3 · 拆开 `rewardAmount` 的双语义 —— ✅ 代码 + 资产已落地（2026-12-24），剩 Play 模式验收

- **原现状**：修复前 `ShopManager.GrantReward` 的宝箱分支写作 `GrantUpgradeCardReward(item.RewardConfigId, Mathf.Max(1, item.RewardAmount))`（见 `88b8412` 版本的 ShopManager.cs），即**把 `rewardAmount` 当抽卡次数消费**；而 [ShopConfigBootstrapMenu.cs:55-90](Assets/Editor/Config/ShopConfigBootstrapMenu.cs#L55-L90) 给同样这 4 个宝箱硬写的是金币/钻石数额 800 / 8000 / 10 / 100，并在 `:211` 无条件落盘。修复前资产里 `rewardAmount` 恰好是 1/10/1/10（升级卡菜单跑得晚），**任何人跑一次 `Shop → Create Default Shop Assets`，普通箱单抽立刻发 800 张卡**。
- **改动点**：
  1. [ShopItemSO.cs:26](Assets/Scripts/Config/Data/ShopItemSO.cs#L26) 新增 `drawCount`（int，默认 1）+ `DrawCount` / `HasRewardConfig`（`:53` `:59`）；`rewardAmount` 的注释改为「只表示货币数额」。
  2. [ShopManager.cs:576-612](Assets/Scripts/Shop/ShopManager.cs#L576-L612)：原来两个发卡分支合并成一个，判据抽成 `GrantsUpgradeCard(item)`（`rewardType == UpgradeCard` 或「宝箱 + 配了奖池引用」），次数只读 `ResolveDrawCount(item)` → `item.DrawCount`，**不再回落 `RewardAmount`**；`drawCount <= 0` 时 `LogError` 并按 1 次兜底（`TryGrantFromPool` 对 `drawCount <= 0` 直接 return false，会让已扣钻石的购买静默不发奖，所以不能返回 0）。`CanPurchase`（`:144`）复用同一判据。
  3. 两个 bootstrap 各写各的字段：[UpgradeCardConfigBootstrapMenu.cs:464](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L464) `UpdateShopItem` 改写 `rewardConfigId` + `drawCount`，**不再写 `rewardAmount`**（两个 `FindProperty` 都加了空引用 `LogError`，商品资产缺失时改为 `LogWarning`——`ShopAdCrate*` 两个资产至今不存在，正好被这条日志暴露）；[ShopConfigBootstrapMenu.cs:52-54](Assets/Editor/Config/ShopConfigBootstrapMenu.cs#L52-L54) 继续只写 `rewardAmount`，并在注释里写明发卡数归 `drawCount`、`CreateOrUpdateItem` 的 param 注释同步（`:179`）。
  4. 4 个宝箱资产已补 `drawCount: 1 / 10 / 1 / 10`（`Assets/Resources/Config/Shop/ShopItem_shop_crate_*.asset`），与菜单输出一致，不跑菜单也不会退化成 1 张。
- **验收**：先跑 `Shop → Create Default Shop Assets` 再跑 `Upgrade Card → Create All Upgrade Cards & Reward Pools`，普通箱单抽仍发 1 张、十连仍 10 张；金币/钻石发放数值不受影响（宝箱路径本来就不发货币，见「已知缺陷」第 12 条）。反向顺序跑一遍，发卡数应完全相同。
- **顺带纠正**：原任务 3「执行 `Shop → Create Default Shop Assets` 后再次执行升级卡菜单」这条现在**可以放心做**了——但重跑 Shop 菜单仍然不会补奖池引用（`ShopConfigBootstrapMenu` 里 grep `rewardConfigId` 0 命中），补引用只能靠升级卡菜单。

### Fix-4 · 13 张升级卡正式图标 —— ✅ 代码 + 资产已落地（2026-12-29 复核），剩 Play 模式目视验收

- **原现状**：13 张卡 + 8 个奖池的 `icon` 字段全是 `{fileID: 0}`；`UpgradeCardDisplayView.Bind` 在 `card.Icon == null` 时把 `iconImage` 直接关掉，屏幕上剩下 builder 生成的纯色占位块（[MainSceneBuilder.cs:513](Assets/Editor/MainSceneBuilder.cs#L513)、[ShopCratePopupBuilder.cs:294](Assets/Editor/ShopCratePopupBuilder.cs#L294) 的 `CreatePanel(..., accent)`）。
- **改动点**：
  1. 新增 [UpgradeCardIconPainter.cs](Assets/Editor/Config/UpgradeCardIconPainter.cs)：纯像素数学（不碰 Texture2D / 文件 / AssetDatabase），按 21 个文件名出 128×128 RGBA；色值手抄 `UiTechWastelandPalette`，13 个 token 已逐一对过 [UiTechWastelandPalette.cs:11-30](Assets/Scripts/UI/Core/UiTechWastelandPalette.cs#L11-L30)。
  2. 新增 [UpgradeCardIconAssetMenu.cs](Assets/Editor/Config/UpgradeCardIconAssetMenu.cs)：菜单 `Attack Barbarians → Upgrade Card → Generate & Bind Upgrade Card Icons`（只补缺失 PNG + 绑定，已有 PNG 不覆盖）与 `Regenerate Upgrade Card Icons (Overwrite)`（重画）；把 sprite 写进 13 张卡与 8 个奖池的 `icon`（字段在基类 `ConfigDataBase` 上）。导入设置只改全仓有现例的成员（`alphaSource` / `spriteImportMode` / `textureType` / `filterMode` / `alphaIsTransparency`，现例在 Spine 的 `AssetUtility.cs:965-975`、`SkeletonGraphicInspector.cs:710`），落盘用 `SetDirty + ImportAsset` 同款写法。
  3. [UpgradeCardConfigBootstrapMenu.cs:32](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L32) 的 `CreateAllUpgradeCardAssets` 末尾调 `BindIcons(false)`：建卡 / 奖池流程顺带补绑图标，老用户只跑这一个菜单也能拿到图标。
  4. 规格补进 [ui_icon_export_manifest.md](docs/version_02/ui_icon_export_manifest.md) 新增的 **L 段**：21 个文件名 × 尺寸 × 绑定目标 configId + 造型约定。Figma 真图按同名 PNG 覆盖 `Assets/UI/Sprites/Icons/card/` 后再跑一次 Generate & Bind 即可换图，不用改代码、不用重绑资产。
- **你要做什么**：~~跑 `Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`（或单跑 Generate & Bind 菜单）~~ —— **已跑过**：2026-12-29 复核 `Assets/UI/Sprites/Icons/card/` 下 21 张 128×128 PNG 与 `.meta` 齐全，`grep -rn "icon: {fileID: 0}" Assets/Resources/Config/UpgradeCard/` 命中 0，21 处 `icon: {fileID: 21300000, guid: ..., type: 3}` 的 guid 全部能解到该目录里的 PNG（脚本逐个比对，无悬空引用）。PNG 与资产绑定随 `8774e4d` 入库（那笔提交同时做了换行符规范化，共 386 文件）。
- **验收**：跑完菜单后 `grep -c "icon: {fileID: 0}" Assets/Resources/Config/UpgradeCard/ -r` 应为 0；Play 模式开商城补给箱预览 / 抽卡弹窗，卡面是图标不是纯色块；Console 无 `[UpgradeCardIconAsset]` 报错。
- **没做的 / 残留**：
  - 奖池的 `icon` 补了也**没有运行时消费者**：UI 只读 `UpgradeCardSO.Icon`（[UpgradeCardDisplayView.cs:49](Assets/Scripts/UI/Widgets/UpgradeCardDisplayView.cs#L49)），奖池 icon 属数据层就位，显示端等消费它的页面。
  - `TextureImporterType.Sprite` / `SpriteImportMode.Single` / `FilterMode.Bilinear` / `Texture2D.SetPixels32` 全仓无代码现例（Roslyn 纯语法检查查不出成员名错）；若 Unity 报 CS0117 / CS1061，按报错改成员名即可，**别回退成凭记忆猜的 meshType / PPU / wrapMode 那批**。

### Fix-5 · 结算与签到 UI 补全（含 2 个既有未绑字段 bug）—— ✅ 代码 + 场景资产已落地（2026-12-29 复核），剩 Play 模式验收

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
- **你要做什么**：两个菜单**都已跑过并入库**（`7ef779e 创建UI资源`，2026-12-28，只动了两个 `.unity`）——留档备查：
  1. `Attack Barbarians → UI → Build BattleScene UI` —— **会 `DestroyImmediate` 整个 `UICanvas` 再全量重建**，且只 `MarkSceneDirty` 不 `SaveScene`：跑完要在 BattleScene 里**手动 Ctrl+S**；场景里若有手改过的局内 UI 节点会在这一步丢失。
  2. `Attack Barbarians → UI → Build Daily Reward Panel In MainScene` —— 只新增/替换 `DailyRewardPanel` 一个节点，自动 `SaveScene`。
- **2026-12-29 资产复核**：
  - `BattleScene.unity:9516-9532` 的 `GameOverPanelUI` 块内 `{fileID: 0}` **为 0**（含新增 `cardListText: {fileID: 69822973}`、`redeployButton` / `baseButton` / `transition` 都已指向节点），即原判据的 8 → 0 已达成。
  - `MainScene.unity:58916-58935` 的 `DailyRewardPanelUI`：`dayCells` 7 项全部非空，场景内 `DailyRewardDayCellView` 组件恰好 7 个；宿主 `DailyRewardPanel` `m_IsActive: 1`、其下 `Root`（`root` 字段所指）`m_IsActive: 0` — 分层规约成立；`MainSceneBattlePageView.dailyRewardPanel`（`MainScene.unity:59649`）已指向该组件。
  - 唯一一处小瑕疵：该块的 `transition: {fileID: 0}`（MainScene 全域仅此一处）—— `DailyRewardPanelBuilder` 没给宿主挂 `UiPanelTransition`。`UiPanelBase` 全程判空（[UiPanelBase.cs:68-76](Assets/Scripts/UI/Core/UiPanelBase.cs#L68-L76)），所以只是没有淡入淡出，开合功能不受影响。
- **怎么算通过**：
  1. 静态判据（跑完菜单并保存后）：`grep -A 15 "guid: 0fe5d737a30904ccfb6fc2e9f37f779b" Assets/Scenes/BattleScene.unity | grep -c "fileID: 0}"` 从 **8 → 0**（修复前是 `transition` + 7 个字段）。**已达成，2026-12-29 实测见上面的资产复核。**
  2. Play · BattleScene：打到 GameOver → 面板 5 行数值都有值（**金币/钻石不是 +0**，这条同时验时序修复）；卡列表那一行出现「获得升级卡 N 张 · 卡名」，没发到卡时显示「本局未获得升级卡」并在 Console 留一条 `配置了 … 张升级卡 … 但发放未成功` 的 `LogWarning`。日志里的 `cards+=` 需 `ConfigManager.ShouldLog()` 开着才有。点「再次部署」重开、点「返回基地」回 MainScene——修复前这两个按钮节点根本没被 builder 创建，结算屏没有任何可点的出口。
  3. Play · MainScene：首页点「七日登录」横幅或「签到奖励」→ 弹出面板，7 个格子中恰好 1 个显示「可领取」+ 红点、之前的显示「已领取」、之后的显示「未解锁」；每格同时显示货币与「升级卡 x1」（第 7 日 `x2`，且 `rewardType` 是量子钻 5 个）；点签到 → 状态文案变「签到成功：第 N 天 +…」，格子推进到下一天；再点一次应提示「今日已签到」。
  4. 兜底：把 `dailyRewardPanel` 手动清空后点签到，Console 出现 `dailyRewardPanel 未绑定…` 的 `LogWarning` 且奖励仍到账（退回旧的直接领取）。
- **没做的**：
  - 结算面板只做文字清单，不做卡面九宫格（`UpgradeCardDisplayView` 复用留给后续）。
  - BattleScene 那份签到面板 / `UIManager.dailyRewardPanel` 不补——链路无入口。
  - 补签（`DailyRewardManager.TryMakeupClaim`）不接 UI：存档只存连续天数 + 上次领取时间，**无法区分「已领」与「已错过」**，所以早于下一可领日的格子统一显示「已领取」。
  - 新建的签到面板宿主同样在页面根下、`BottomNav` 之前，遮罩盖不住底栏（已知缺陷第 10 条），本轮没顺手改。


### Fix-6 · 背包 UI + 计时 + 校验（收尾杂项）—— ✅ 代码 + 场景资产已落地（背包面板 2026-12-30 复核已入库），剩 Play 模式验收

原三条与本轮处理：

- **升级卡背包：代码已落地，场景资产已入库（2026-12-30 复核）**
  - 新增 [UpgradeCardBagPanelUI.cs](Assets/Scripts/UI/Panels/UpgradeCardBagPanelUI.cs)（`UiPanelBase`，筛选页签 + 汇总 + 卡格列表 + 状态文案）与格子组件 [UpgradeCardBagItemView.cs](Assets/Scripts/UI/Widgets/UpgradeCardBagItemView.cs)（卡面复用 `UpgradeCardDisplayView`，张数 / 等级 / 使用按钮 / 无库存遮罩）。卡面节点由 `ShopCratePopupBuilder.BuildCardView` 生成（改 `internal` 复用，不再抄第三份）。
  - 数据源首次被 UI 消费：`GetCardCount` / `GetAllUpgradeCards`（面板），并补 `GetSkillLevel(string)` 与 `HasUsableCards()` 两个只读访问器（[UpgradeCardManager.cs:85-124](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L85-L124)）。扣卡与写等级仍全在 `TryUseCard`，面板不碰存档。
  - 入口：`MainSceneAction.UpgradeCardBag`（枚举末尾追加，序号 24，从 0 连续 ⇒ `enumValueIndex` 写法成立）→ `MainSceneBattlePageView.TryHandleAction` → `Show()`；未绑定时走 `LogWarning` + 状态文案，不静默。左侧列红点 = `HasUsableCards()`。
  - 通用卡（`GenericSkill` / `GenericAttribute`）发放时已随机展开，库存常态为 0，所以**照旧列出但使用按钮置灰**，免得「卡去哪了」。
  - 场景接线：新增 [UpgradeCardBagPanelBuilder.cs](Assets/Editor/UpgradeCardBagPanelBuilder.cs)，菜单 `Attack Barbarians → UI → Build Upgrade Card Bag Panel In MainScene`；`MainSceneBuilder.CreateMainScene` 同步调用它，两条路径产物一致。入口按钮**按 `Action` 去重后追加**进 `MainSceneCardPanel.cards`（不整表覆盖，避免抹掉手工加过的入口）。
  - 没复用 `TechBuffUnlockCardBagPanel`：确认其类型硬绑 `BuffUnlockInventorySlot`。
  - **切页面不收口的坑已在面板内自处理**（面板宿主在 `BattlePagePanelRoot` 下，切页面只 `SetActive` 整页，`root.activeSelf` 不变，见缺陷 15）：`OnDisable` 里若 `IsRootActive` 为真就 `ForceHideImmediate()`，`OnEnable` 里若还开着就补一次 `RefreshAll()`（整页关着期间 `Granted` / `Used` 事件全丢）。同目录的 `DailyRewardPanelUI` / `MetaRewardPagePanel` 当时没这层兜底，已于 Fix-10（2026-12-29 同日第五轮）补上。
- **在线/离线/抽奖/通关倒计时：改为 UI 侧按秒轮询，代码已落地**
  - `MainSceneRewardPanel`（`OnEnable`/`OnDisable` 起停）与 `MetaRewardPagePanel`（`Show`/`Hide` 起停）各加一条 `WaitForSecondsRealtime(1f)` 协程，只在可见时刷。
  - 没选「在服务里按秒广播」：`MetaRewardService.Tick`（[MetaRewardService.cs:54-71](Assets/Scripts/UpgradeCard/MetaRewardService.cs#L54-L71)）每帧被调、每攒满 1 秒写一次存档，加事件等于每秒必定 `GameEvents.Publish` 一次，而 `Publish` 在 `EnableDebugLogging` 打开时每次打一行日志（[GameEvents.cs:1079-1083](Assets/Scripts/Events/GameEvents.cs#L1079-L1083)）。用 `WaitForSecondsRealtime` 而非 `WaitForSeconds`，因为四条计时都按 UTC 墙钟算（`GetOnlineRewardRemaining` 等），`Time.timeScale` 不该影响它。
- **`ConfigValidator`：代码已落地，且已核对存量资产 0 新增报错**
  - `ValidateDatabase` 的 `ValidateUniqueIds` / `ValidateEntries` 清单补上 `ShopItems` / `Achievements` / `DailyRewardEntries` / `UpgradeCards` / `UpgradeCardRewardPools` 五类，那些 override 不再是死代码（缺陷 13 已闭）。
  - 新增 `ValidateUpgradeCardReferences`：奖池条目引用的卡必须登记在 `UpgradeCards`、`RawWeight <= 0` 报警告（为此给 `UpgradeCardPoolEntryConfig` 加 `RawWeight`，`Weight` 的 `Mathf.Max(1, weight)` 语义不动）、反向孤儿警告（池表为空时只跳过孤儿段，商店 / 签到的错误级引用检查照跑）。孤儿判定会把通用卡条目能随机展开出的具体卡也算成已引用（[UpgradeCardManager.cs:578-592](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L578-L592) 按 `UpgradeCardConstants.AllSkillConfigIds` / `CoreAttributeStats` 展开），不然新加一张只靠通用卡产出的卡会被误报「玩家拿不到」。
  - 新增 `ValidateUpgradeCardPoolConsumers`：商店 `rewardConfigId` 与签到 `upgradeCardPoolConfigId` 必须解析到**升级卡奖池**。口径按运行时对齐：`ShopManager.GrantReward` 只在 `GrantsUpgradeCard`（[ShopManager.cs:591-593](Assets/Scripts/Shop/ShopManager.cs#L591-L593)，`rewardType == UpgradeCard` 或 configId 含 `crate`）为真时读这个字段，而 `TryGrantFromPool` 只解析 `UpgradeCardRewardPools`（[UpgradeCardManager.cs:493-503](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L493-L503)）——填成 `RewardPoolSO` 的 ID 现在报 error（旧写法接受它，属校验绿但运行时扣钱不发卡），非宝箱商品填了 `rewardConfigId` 则不报（运行时装死忽略它）。商店侧的判定是复刻的私有方法，两处规则要改得一起改。
  - 存量资产实测（按 guid 比对 `Assets/Resources/Config/UpgradeCard/**` 与 `ConfigDatabase.asset`）：13 张卡全部被至少一个池引用（孤儿 0）、8 个池 53 条条目 `weight` 全为正、4 个 crate 商品（`rewardType` 为 0/1，靠 configId 含 `crate` 命中发卡分支）与 7 条签到条目引用的池 ID 均在 `UpgradeCardRewardPools` 里 ⇒ 收紧口径后打开校验仍不新增红字。
- **本轮刻意没做**：稀有度权重乘数（任务 1 里同挂 Fix-6 的那条，属经济数值设计，要先定稀有度对概率的影响）；`AutoAttacks` / `UpgradeOptions` / `RewardPools` 三类仍未进校验清单（本轮只带 TODO 点名的四类）。

**验收**（菜单**已跑并入库**：2026-12-30 复核 `MainScene.unity:16722` 的 `UpgradeCardBagPanelUI` 组件块，宿主 `UpgradeCardBagPanel`（`550095716`）`m_IsActive: 1`、`root` 所指子节点 `Root`（`846597291`）`m_IsActive: 0`，序列化引用字段除 `transition` 外全部非空，`cardItemPrefab` / `cardGridRoot` / `cardScrollRect` 三个运行时建格子用的也都绑上了）：Play 进主城 → 左侧应多出「升级卡\n背包」按钮（第 6 个，y=-440）→ 点开背包：页签切「技能卡 / 属性卡」列表随之变化，张数为 0 的格子置灰并带半透明遮罩，点「使用」后状态文案给出等级变化、张数 -1；库存清空后入口红点消失。开著背包切到「商城」再切回「主城」，背包应当是关着的（不是带旧数据自己弹回来），再点入口要能再打开。倒计时：停在主城不动，在线奖励卡的 `00:xx:xx` 应每秒减一。编译侧已用 rsp 重放自证：`Assembly-CSharp`（412 源）与 `Assembly-CSharp-Editor`（43 源，含新 builder）各 0 `error CS`（2026-12-30 又跑过一次，仍 0）。


### Fix-7 · 稀有度权重乘数 —— ✅ 代码已落地（2026-12-29 同日第四轮），**不需要跑任何菜单**

- **原现状**：`UpgradeRarity` 的类注释写着「影响权重乘数与 UI 展示」，但乘数从来没有实现过——抽取走 [`UpgradeCardManager.TryDrawCard`](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs) 只加 `entry.Weight`，爆率预览走 `AccumulateExpandedPoolWeights` 同样只加 `entry.Weight`，`rarity` 实际只影响 UI 星级与边框配色。
- **改动点**：
  1. 新增 [`UpgradeCardConstants.GetRarityWeightMultiplier(UpgradeRarity)`](Assets/Scripts/Contracts/UpgradeCardConstants.cs)：`Common 1 / Uncommon 0.75 / Rare 0.5 / Epic 0.3 / Legendary 0.15` —— 取值与局内升级选项 [`UpgradeManager.GetEffectiveWeight`](Assets/Scripts/Upgrade/UpgradeManager.cs)（`UpgradeManager.cs:737-762`）一致，避免玩家在同一款游戏里感受到两套稀有度手感。两张表各留一份（`UpgradeCard` 反向调 `Upgrade` 模块会破 L0→L5 单向依赖，且 asmdef 未生效抓不到，见 CLAUDE.md §4），**改数要改两处**。
  2. [`UpgradeCardPoolEntryConfig`](Assets/Scripts/Config/Data/UpgradeCardRewardPoolSO.cs) 新增：条目级覆写 `weightMultiplier`（默认 1；`<= 0` 运行按「不覆写」处理，原值走 `RawWeightMultiplier` 给校验）＋ 新属性 `EffectiveWeight = Mathf.Max(1, Mathf.RoundToInt(Weight × WeightMultiplier × 稀有度乘数))`。
  3. **抽取与预览同时改读 `EffectiveWeight`**：`TryDrawCard` 的两处累加、`AccumulateExpandedPoolWeights` 的三处分发。只改一侧会让「奖励预览显示的爆率」与真实爆率分叉，那是本仓最贵的一类静默 bug。通用卡条目按**通用卡自身**的 `EffectiveWeight` 均分给具体卡，不按目标卡稀有度二次打折（抽取时也是先按条目权重抽中通用卡、再等概率展开）。
  4. [`ConfigValidator.ValidateUpgradeCardReferences`](Assets/Scripts/Config/Validation/ConfigValidator.cs) 补两条警告：`weightMultiplier` 非正（被静默当成 1，策划以为压过了概率其实没动）、以及 `RawWeight > 1` 的条目折算后只剩 1（被稀有度乘到地板，实际几乎抽不到）。
  5. [`UpgradeCardConfigBootstrapMenu.CreatePool`](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs) 重建条目时按 `configId` 保留手调的 `weightMultiplier`。原写法 `ClearArray()` + `InsertArrayElementAtIndex(末尾)` 有两个坑：策划的手调值整表抹掉，以及 Unity 复制上一个元素会把第 0 格的覆写粘到后面每一格。字段名对不上时改为 `LogError` 并中断，不留 `{fileID: 0}` 式的静默空转。
- **资产侧**：新字段带 C# 默认值 1，**8 个池资产不用重跑菜单行为不变**（推断：Unity 对 YAML 里缺失的 key 保留字段初始值，这条没法用命令行验；要确认就看跑菜单前打开 `shop_crate_common` 的 Inspector，`Weight Multiplier` 应显示 1）。要微调某一格直接在 Inspector 填 `weightMultiplier`，跑 `Upgrade Card → Create All Upgrade Cards & Reward Pools` 也不会被抹掉。
- **数值影响**（用脚本按同一公式复算 8 个池的条目得出，**不是运行时实测**）：13 张卡里只有 2 张通用卡是 `Rare`（`upgrade_card.skill.generic` / `attr.generic`，按 guid 逐个核过），其余 11 张全 `Common` ⇒ 本轮唯一的效果是通用卡条目抽中率减半、具体卡相对上升。

  | 奖池 | 总权重 | 通用卡条目抽中率 |
  |---|---|---|
  | `daily_reward` | 390 → 370 | 10.26% → 5.41% |
  | `lottery` | 500 → 420 | 32.00% → 19.05% |
  | `offline_reward` | 410 → 385 | 12.20% → 6.49% |
  | `online_reward` | 350 → 325 | 14.29% → 7.69% |
  | `run_settlement` | 430 → 430 | 0%（该池没有通用卡条目，完全不受影响） |
  | `shop_crate_common` | 800 → 750 | 12.50% → 6.67% |
  | `shop_crate_premium` | 765 → 722 | 11.11% → 5.82% |
  | `stage_reward` | 380 → 310 | 36.84% → 22.58% |

  摊到具体卡上最大的一档：`stage_reward` 的 4 张技能卡各 +2.55pp、`lottery` 的属性卡各 −1.62pp。存量 53 条条目折算后最低仍有 20，**校验侧 0 新增警告**。
- **怎么算通过**：
  1. 静态：`Assembly-CSharp` 与 `Assembly-CSharp-Editor` rsp 重放各 0 `error CS`（已跑，见 §5；Editor 那侧要先把 rsp 里的 `-r:...Assembly-CSharp.ref.dll` 指到 temp 里新编的 ref，否则查到的是上次编译快照的旧 API）。
  2. Play · 商城奖励预览：`shop_crate_common` 的 `upgrade_card.attr.max_hp` 应显示 **20.8%**（本轮前是 20.25%）、`shop_crate_premium` 的两张属性卡应显示 **0.69%**（本轮前 1.31%）；同一屏各格爆率之和仍应为 100%。
  3. Play · 配表自证：在 Inspector 里把 `Assets/Resources/Config/UpgradeCard/Pools/UpgradeCardPool_upgrade_card_pool_shop_crate_common.asset` 中 `upgrade_card.attr.damage` 那格的 `Weight Multiplier` 填 0.5，重开预览该格爆率约减半、其它格相应上升；填 0 时 Console 应出现 `weightMultiplier=0 非正` 的警告且爆率不变（按 1 处理）。
- **没做的**：
  - 没把两张表合并成一处（分层约束，见改动点 1）；`UpgradeManager` 那份一行没动。
  - 没给稀有度加「保底 / 硬gate」类机制——本轮只让 rarity 参与权重。
  - `DistributeWeight` 在条目权重小于目标卡数时会让预览偏斜（例如权重 2 摊给 7 张卡只有 2 张拿得到）：抽取是等概率的，预览会低估。本轮之前就用整数同一套逻辑，未改。


### Fix-8 · 广告免费宝箱发卡走商品资产 —— ✅ 代码 + 资产已落地（2026-12-30 复核），剩 Play 模式验收

- **原现状**：`ShopManager.TryClaimAdFreeSupply` 里奖池按 configId 二选一、抽数硬编码 `1`（原 `ShopManager.cs:448-453`），且 `Assets/Resources/Config/Shop/` 下**没有** `ShopItem_shop_ad_crate_*.asset`（本轮 `ls` 实测：11 个商品资产，`shop.ad_crate_common` / `shop.ad_crate_premium` 均缺）。付费宝箱那条链早已改成读 `ShopItemSO.rewardConfigId` + `drawCount`（Fix-3），广告这条是漏网。
- **改动点**：
  1. [`ShopConfigBootstrapMenu`](Assets/Editor/Config/ShopConfigBootstrapMenu.cs) 补建两条广告补给位商品资产（`shop.ad_crate_common` 奖金币 500、`shop.ad_crate_premium` 奖钻石 5，与 `TryResolveAdFreeSupply` 内置表同值），**只 `RegisterInDatabase`、不进 `catalog.items`** —— 它们是 0 价的广告位，不该出现在将来的可购买列表里；`ShopManager.TryResolveItem` 会回落到 `ConfigManager.TryGetShopItem`，照样解析得到。
  2. `ShopManager` 新增 `GrantAdCrateCards(configId)`：奖池与抽数走 `TryResolveItem` + `item.RewardConfigId` / `ResolveDrawCount(item)`，与 `GrantReward` 同一语义；资产缺或未配 `rewardConfigId` 时退回旧的「按 configId 猜池 + 1 抽」并 `LogWarning` 点名要跑的两个菜单，不留静默。
  3. `UpgradeCardConfigBootstrapMenu.UpdateShopCrates` 一行没动 —— 它早已包含这两条 configId（`:503-510`），此前只因为资产不存在而 `LogWarning` 跳过；资产建好后重跑该菜单会自动补上 `rewardConfigId` 与 `drawCount`。
  4. 顺带堵洞：`CanPurchase` 新增一条守卫，`TryResolveAdFreeSupply` 认得的 configId 一律拒绝按普通商品购买。资产价格写成 0 之后，`ShopCrateRewardPopupPanel` 的「再抽一次」回调是 `ShopSceneView.OnPurchaseRequested → shop.TryPurchase`（`ShopSceneView.cs:158-173`），不挡就等于给广告位开了一个不看广告、不受每日上限的白拿口子。
- **你要做什么**：~~按顺序跑 `Attack Barbarians → Shop → Create Default Shop Assets`（建两条资产）→ `Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`（往资产里写 `rewardConfigId` + `drawCount`）~~ —— **两菜单都已跑过并入库**：2026-12-30 复核 `Assets/Resources/Config/Shop/ShopItem_shop_ad_crate_{common,premium}.asset` 都在（随 `1753d0e` 提交），两条的 `rewardConfigId` 分别是 `upgrade_card_pool.shop_crate_common` / `upgrade_card_pool.shop_crate_premium`、`drawCount: 1`、`priceAmount: 0`，且只出现在 `ConfigDatabase.asset` 的 `shopItems`（13 条）里、不在 `ShopCatalog_Default.asset` 的 `items`（11 条）里 —— 与「广告位不进可购买列表」的设计一致。
- **注意**：Shop 菜单会把全部商品的 `rewardAmount` 重写成货币数额（缺陷 1 的老问题，Fix-3 后只影响货币字段），跑完不必再手工回改。

### Fix-9 · 补给箱两个弹窗补宿主/Root 分层 —— ✅ builder 已改 + 菜单已跑（2026-12-30 复核场景已分层），剩 Play 验首次弹窗

- **根因**（缺陷 9）：`ShopCratePopupBuilder` 把组件挂在默认隐藏的弹窗节点上、`root` 写成自身。`ShopCrateRewardPopupPanel.Awake` 末尾调 `Hide()`，挂默认隐藏节点时 `Awake` 推迟到首次 `Show()` 的 `SetActive(true)` 才执行 ⇒ **第一次抽卡不弹窗**。奖池预览弹窗同款。
- **改动点**：`CreateRewardPopup` / `CreatePoolPreviewPopup` 改成两层 —— 常驻激活的宿主（`ShopCrateRewardPopup` / `ShopCratePoolPreview`，组件挂这里）+ 默认隐藏的 `Root` 子节点（`root` 序列化字段指它），照 `MetaRewardPageBuilder.cs:102-146` 的写法；菜单末尾补了 `SaveScene`。`ShopCrateRewardPopupPanel.EnsureRewardGridReady` 的 `transform.Find("Panel")` 兜底加认 `Root/Panel`，否则分层后运行时自建滚动网格会找不到父节点。
- **你要做什么**：~~跑 `Attack Barbarians → UI → Build Shop Crate Popups In MainScene`（会自己存盘）~~ —— **已跑并入库**。2026-12-30 复核 `MainScene.unity:11112` 的 `ShopCrateRewardPopup` 宿主 `m_IsActive: 1`、组件挂宿主（`:11150-11162` 的 13 个序列化字段全非空），`root: {fileID: 1734870831}` 指向子节点 `Root`（`m_IsActive: 0`）；`MainScene.unity:15086` 的 `ShopCratePoolPreview` 同款（宿主 `m_IsActive: 1`、`root: {fileID: 981738735}` 另指子节点）。⇒ 缺陷 9 的「首次抽卡不弹窗」根因在场景里已消除。重跑幂等：`BuildAndWire` 先按名字 `DestroyImmediate` 旧节点再建。
- **这个菜单本身先前跑不动（同日第六轮修掉）**：入口用 `Object.FindObjectOfType<ShopSceneView>()` 找商城视图，而 `ShopSceneView` 挂在 `ShopPageRoot` 上，主城默认只激活战斗页 ⇒ 该节点在 `MainScene.unity:17097` 是 `m_IsActive: 0`（该节点的 `m_Script` 行在 `:17107`），`FindObjectOfType` 只遍历激活对象，于是**明明跑过 Build Shop Page 也报「未找到 ShopSceneView」**。已改成 `Object.FindFirstObjectByType<ShopSceneView>(FindObjectsInactive.Include)`。`Assets/Editor` 里其余 `FindObjectOfType` 找的是 `MainSceneView` / `EventSystem`（常驻激活），不受影响。
- **跑之前的场景状态**：缺陷 8 其实早已闭环（`MainScene.unity:52354-52357` 四个字段全绑非空），但缺陷 9 仍在 —— `:52316` `m_IsActive: 0`、`:52350` `root: {fileID: 1814271665}` 与自身 `m_GameObject` 同号。

### Fix-10 · 抽奖入口与两个面板随页面收口 —— ✅ 代码已落地（2026-12-29 同日第五轮），**不需要跑菜单**

- **入口不再双效果**：`MainSceneBattlePageView` 的 `LuckyDraw` 分支原先是 `metaRewardPage?.Show()` 之后又 `TryHandleAction(action)`，而后者会直接 `meta.TryClaimLottery()` ⇒ 点一次侧边入口既开面板又白扣一次 1 小时冷却。改成只 `Show()`；面板未接线时退回旧的直接抽取并 `LogWarning` 点名菜单（同 `DailySignIn` 分支的兜底写法）。
- **两面板自收口**：`DailyRewardPanelUI` 照背包面板补 `OnDisable` 里 `IsRootActive → ForceHideImmediate()`、`OnEnable` 里补刷；`MetaRewardPagePanel`（非 `UiPanelBase`，没有那两个 API）改成 `OnDisable` 里 `root.activeSelf` 为真就 `Hide()`、`OnEnable` 里还开着就补 `Refresh()` + 重启倒计时协程。缺陷 15 的两条剩余项至此清掉，**根治（宿主提到与 `BottomNav` 同级 + `ShowPage` 统一收口）仍未做**，见缺陷 15。

### Fix-11 · 抽奖多抽与保底 —— ✅ 代码已落地（2026-12-29 同日第五轮），**不需要跑菜单**

- **存档**：`SaveData.gachaPityCounter`（int，累计多少抽没出达标稀有度）+ `SaveConstants.CurrentVersion` **4 → 5** + `MigrateV4ToV5`（只把负数校平为 0，缺字段时 `JsonUtility` 留的默认值正好是 0）。按 CLAUDE.md 的规矩，常量上调与 switch 里的 `case 4` 同一轮落地，不留迁移链缺口。
- **可调数值都在 `MetaRewardService` 的 Inspector 上**（`GameSystems` 的**子节点** `MetaRewardService`，`MainScene.unity:37029`；`Header("Lottery (多抽 / 保底)")`）：场景值 `lotteryDrawCount: 1`（填 10 即十连）、`lotteryPityThreshold: 10`（`<=0` 关闭保底）、`lotteryPityMinRarity: 2` = `Rare`（[UpgradeRarity.cs:11](Assets/Scripts/Contracts/UpgradeRarity.cs#L11)，从 0 连续，落盘值与代码默认一致）。**放服务侧不放奖池资产**的理由：全项目只有一个 `gachaPityCounter`，挂池上会让商店宝箱 / 结算 / 签到那 7 条链路共用同一个计数器，玩家从商店抽卡就能蹭抽奖保底；现在只有抽奖这一条链路读写它（`TryGrantFromPool` 的 4 参重载 = 不计数，语义不变）。
- **计数语义**：`pity + 1 >= threshold` 的那一抽走「只从 `rarity >= pityMinRarity` 的条目里按 `EffectiveWeight` 抽」的分支，出达标卡或触发强制保底都归零，否则 +1。保底抽内部的相对爆率与普通抽同源（同一个 `EffectiveWeight`，只是先筛掉不够格的条目）。池里若没有达标条目，`TryDrawCard` 筛后总权重归 0 ⇒ 保底那抽退回普通抽取并 `LogWarning` 点名要补卡，不让整次领取空转。
- **UI**：抽奖行状态文案改成 `免费 · 保底 7/10`（下次触发时追加 `·下次必出`，`lotteryDrawCount > 1` 时再加 `N连抽`），由 `MetaRewardService.GetLotteryPityText()` 出。
- **⚠️ 保底目前兑现不出「稀有卡」**：13 张卡里只有 2 张通用卡是 `Rare`（Fix-7 已查明），所以「10 抽必出 Rare 及以上」现在等价于「必出一张随机技能卡 / 随机属性卡」。要在体感上真出中档卡，得先给 `lottery` 池补 Uncommon/Rare 的具体卡 —— 属经济数值方案，未替策划拍。**2026-12-30 起这条不再只活在文档里**：`MetaRewardService.VerifyLotteryPity()`（[MetaRewardService.cs:89](Assets/Scripts/UpgradeCard/MetaRewardService.cs#L89)）开机扫该池条目，达标条目全是通用卡就报一条 warning（当前资产实测必命中）。
- **怎么验**：免费抽奖按小时冷却，靠点入口等不到 10 抽。`GameSystems → MetaRewardService` 的右键菜单 `Debug/Draw Lottery 10 Times Ignore Cooldown` 连抽 10 次（不写 `lastLotteryUtcTicks`，冷却照旧），第 10 次应出达标卡并把计数打回 0。

### Fix-12 · 任务 3 配置联调：让「发错奖」不再静默 —— ✅ 代码已落地（2026-12-30），不需要跑任何菜单

- **原现状**：任务 3 的三条待办里有两条纯 Play，但「回归验证两个 bootstrap 的跑序」查下去挖到一个真洞，并且它正是跑序会踩到的那个：
  - `Shop → Create Default Shop Assets` 一行都不写 `rewardConfigId` / `drawCount`（Fix-3 之后归 Upgrade Card 菜单写），所以删库重跑时**只跑 Shop 菜单**会留下 6 个「有商品、没奖池」的宝箱；而 `ShopManager.GrantReward` 的判据把「配了引用」当成「该发卡」，引用为空就整条落到 `GrantRewardType(item.RewardType, item.RewardAmount)` —— 玩家扣 100 / 300 钻，拿到的是 bootstrap 写在宝箱上的 800 / 8000 金币或 10 / 100 钻，**不发卡、不报错、`ConfigValidator` 也不报**（旧判据 `GrantsUpgradeCardAtRuntime` 同样要求 `HasRewardConfig`，缺引用直接跳过不查）。这就是缺陷 12 的另一面。
  - `TryPurchase` 的扣费在发奖之前，`GrantReward` 返回 false 时只 `RaiseShopPurchaseFailed`，**钱不退回**（同文件 `TryExchangeAdTickets` 对广告券是有退的）。
  - `MetaRewardService` 的四个奖池 ID 是 `GameSystems` 子节点上的序列化字符串，填错或奖池没生成时症状只有「点领取没反应」，`TryGrantFromPool` 的那条 warn 要等玩家真点一次才出。Fix-11 留的「保底兑现不出中档卡」同样只写在文档里。
- **改动点**：
  1. [ShopManager.cs:654](Assets/Scripts/Shop/ShopManager.cs#L654) 新增 `ShouldGrantUpgradeCard(item)`：只看商品身份（`rewardType == UpgradeCard` 或 configId 含 `crate`），**不看有没有配引用**。`GrantReward`（`:629`）改用它 ⇒ 宝箱缺引用时 `LogError` 并整头发奖失败，绝不退回发货币；`CanPurchase`（`:163`）在扣费前就拒并给文案，玩家不会被扣钻。原来的 `GrantsUpgradeCard`（`:663`）保留，语义不变，只用于「该不该读 `rewardConfigId`」。
  2. `TryPurchase` 发奖失败分支补原路退款（[ShopManager.cs:219-230](Assets/Scripts/Shop/ShopManager.cs#L219-L230)），新枚举成员 `ResourceChangeReason.ShopRefund = 14`（`Debug = 99` 的数值没动；全仓无 `switch` / 数组按该枚举取值索引，已 grep 确认）。不计入购买次数，配置补好后可以直接重试。
  3. [MetaRewardService.cs:67](Assets/Scripts/UpgradeCard/MetaRewardService.cs#L67) `VerifyRewardPools()`（`Initialize` 末尾调，`:58`）：四个奖池 ID 逐个 `TryResolvePool`，解析不到就按**字段名**报 warning 并点名要跑的菜单；`UpgradeCardManager.TryResolvePool` 为此由 private 改 public（[:548](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L548)），顺带补了空 ID 进 `Resources.Load` 分支的 NRE 守卫。
  4. [MetaRewardService.cs:89](Assets/Scripts/UpgradeCard/MetaRewardService.cs#L89) `VerifyLotteryPity()`：保底开着（`lotteryPityThreshold > 0`）时扫 `lotteryPoolId` 的条目，达 `lotteryPityMinRarity` 的**全是通用卡**（或压根没有达标条目）就报一条 warning。当前资产实测会命中前者：`lottery` 池 8 条里只有 `upgrade_card.skill.generic`（rarity 2 / category 2）与 `upgrade_card.attr.generic`（rarity 2 / category 3）达标，其余 6 条全 `Common` ⇒ 开机必出现这条，把 Fix-11 那句「保底等价于必出一张随机卡」钉在 Console 上，补卡决策仍在策划手里。
  5. [ShopConfigBootstrapMenu.cs:215](Assets/Editor/Config/ShopConfigBootstrapMenu.cs#L215) `WarnMissingCrateRewardPools`：跑完 Shop 菜单就把还缺 `rewardConfigId` 的宝箱逐个点名，并说明「两个菜单先后顺序不影响结果、只跑这一条会留半成品」；`UpgradeCardConfigBootstrapMenu.UpdateShopItem` 的「未找到商品资产」警告同样补上要反跑的菜单名。
  6. [ConfigValidator.cs:861](Assets/Scripts/Config/Validation/ConfigValidator.cs#L861) 商店侧口径同步收紧：判据换成复刻的 `ShouldGrantUpgradeCardAtRuntime`（`:921`），宝箱缺引用报 **error**（原先静默跳过）、`drawCount <= 0` 报 warning（十连会只发 1 张）；引用填了但解析不到奖池仍报 error。
- **存量资产实测（本轮 grep 资产得出，非运行时）**：6 个宝箱商品（4 付费 + 2 广告）`rewardConfigId` 与 `drawCount` **6/6 齐全**，`rewardAmount` 是货币数额（800 / 8000 / 10 / 100 / 500 / 5），`ConfigDatabase.asset` 的 `shopItems` 13 条、`upgradeCardRewardPools` 8 条、`dailyRewardEntries` 7 条（第 7 日 `upgradeCardDrawCount: 2`）⇒ **收紧后打开校验不新增红字**，新加的三条自检只有抽奖保底那条会出（属已知现状）。
- **怎么算通过**：
  1. 静态：`Assembly-CSharp` 与 `Assembly-CSharp-Editor` rsp 重放各 0 `error CS`（已跑，2026-12-30）。
  2. Play · 主城/商城：现状配置完整，买宝箱与广告领取行为与修复前**一致**（这条改动不该改变任何现有表现）。
  3. 想验新守卫：把 `Assets/Resources/Config/Shop/ShopItem_shop_crate_common_single.asset` 的 `rewardConfigId` 清空 → 点购买应失败并提示「商品未配置升级卡奖池…」，**钻石不扣**；配置校验在下次载入时报 error。验完记得 `git checkout` 该资产（别手工改完忘了回滚）。
  4. Play · 任意场景开机：Console 应出现一条 `[MetaRewardService] 保底 10 抽必出 Rare 及以上…达标的条目全是通用卡…` 的 warning；把 `lotteryPityThreshold` 填 0 后该条消失（保底关闭即不兑现）。
- **没做的**：
  - 宝箱要不要附带货币（缺陷 12 的产品决策）仍没替策划拍；本轮只把「缺引用时改发货币」这条静默路径堵死。
  - 没给 `lottery` 池补 Uncommon/Rare 的具体卡，也没动 `UpgradeManager` 的局内稀有度表。
  - `TryClaimAdFreeSupply` 的「缺商品资产就按 configId 猜池 + 1 抽」兜底保留（它现在资产已入库，兜底走不到）。
  - 扣费后发奖失败的退款只覆盖 `TryPurchase`；`TryClaimAdFreeSupply` 用 `granted |=` 兜住、且本来不扣钱，没动。




---

## 任务 1：构建所有升级卡

> 状态（2026-12-30 第十轮）：三条刻意延后项的**代码全部落地** —— 属性卡上限（`maxLevel`）、`upgradeCardPopup` 死字段已删、三类进校验清单（存量预跑 0 红字）。待完成只剩「跑一次 Upgrade Card 菜单把 `maxLevel` 与成就奖池落盘」与 Play 验收，Play 统一挂任务 3。

### 已完成
- [x] 定义 `UpgradeCardCategory`（技能 / 属性 / 通用技能 / 通用属性）
- [x] 定义 `UpgradeCardSO`、`UpgradeCardRewardPoolSO` 数据模型 —— 在 [Assets/Scripts/Config/Data/](Assets/Scripts/Config/Data/)；`Assets/Scripts/UpgradeCard/Data/` 是**空目录**，全仓 `UpgradeCard.Data` 0 命中 ⇒ 不引发编译错，纯残留
- [x] 实现 `UpgradeCardManager`（库存、权重抽取、通用卡解析、用卡出口）—— `GetSkillLevel(string)` [:85](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L85)、`HasUsableCards()` `:97`、`TryUseCard` 三个重载 `:127` `:132` `:146`、`TryConsumeCard` `:204`（private）、`TryApplyCardEffect` `:223`（private）、`TryResolvePool` `:548`（**public**，`MetaRewardService.cs:96` `:139` 在用）
- [x] 实现 `UpgradeCardConstants`（13 张卡 + 8 个奖池 configId + `GetRarityWeightMultiplier`，[UpgradeCardConstants.cs:88-96](Assets/Scripts/Contracts/UpgradeCardConstants.cs#L88-L96)）
- [x] 扩展 `SaveData`：`upgradeCardInventory`、`attributeBaseLevels`（读写两端自 Fix-2 起通）、`gachaPityCounter`（[SaveData.cs:66](Assets/Scripts/Save/SaveData.cs#L66)）
- [x] 扩展 `ConfigDatabaseSO` / `ConfigManager` 索引升级卡与奖池 —— `ConfigDatabase.asset:352` `upgradeCards` **13** 条、`:366` `upgradeCardRewardPools` **8** 条，两段 guid 与磁盘资产集合逐个比对相同、missing 0（静态文本层校验，判不出「guid 对但 SO 类型错」）
- [x] 提供 Editor 菜单：`Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`
- [x] **生成 `Assets/Resources/Config/UpgradeCard/` 资产** —— 根下 13 个 + `Pools/` 下 8 个 = 21 个 `.asset`
- [x] 为 13 张卡 + 8 个奖池配置正式图标（Fix-4）—— `grep -rn "icon: {fileID: 0}" Assets/Resources/Config/UpgradeCard/` **0 命中**，21 个文件第 17 行都是可解析的 `{fileID: 21300000, guid: ..., type: 3}`
- [x] 实现升级卡**使用 / 消耗**逻辑（Fix-2：`TryUseCard` 先扣卡 → 按类别结算 → 失败原路退回，配 `UpgradeCard.Used` 事件）+ 用卡 UI 入口（Fix-6 背包面板与主城按钮）
- [x] `attributeBaseLevels` 对战力的实际加成 —— 读取端 [PlayerRuntimeStats.cs:319](Assets/Scripts/Player/PlayerRuntimeStats.cs#L319)（`Initialize` 里 `:50` 调用），第五条修正源 `attributeBaseModifiers`（字段 `:20`、写入 `:374`、在 `CollectAllModifiers` 的 `:226` 汇入，容量预算 `:222` 也算上）
- [x] 4 张属性卡每级加成的**落盘值已校平**（缺陷 16 的资产债）：`statType` = `1 / 10 / 2 / 3`、`modifierType` 全 = `1`（PercentAdd）、`value` = `0.03 / 0.02 / 0.01 / 0.01`；`UpgradeCard_upgrade_card_attr_damage.asset:24` 的 `targetStat` = **10**（曾为 15 = `LightningDamage`）
- [x] 升级卡背包 UI：查看库存、筛选技能卡 / 属性卡（Fix-6，**场景已入库**）—— `MainScene.unity:16713` 组件、宿主 `:16712` `m_IsActive: 1`、`root` 所指 `Root` `:25156` `m_IsActive: 0`，`cardScrollRect` / `cardGridRoot` / `cardItemPrefab` 均非空（`:16739-16741`），`MainSceneBattlePageView.upgradeCardBagPanel` 已绑（`:55714`）
- [x] 稀有度权重乘数（Fix-7）—— 第九轮**专项复核无分叉**：抽卡侧 `UpgradeCardManager.cs:601`（总权）与 `:622`（命中累加）、预览侧 `:709` `:720` `:727` `:731` 全读 `EffectiveWeight`；`RawWeight` / `RawWeightMultiplier` 只在 `ConfigValidator.cs:766` `:776` `:783` 作告警口径，不参与运行时
- [x] `ConfigValidator` 升级卡与奖池交叉校验（Fix-6 + Fix-12，细节见缺陷 13）
- [x] **属性卡累计等级上限**（第十轮，代码已落地）：`UpgradeCardSO.maxLevel` 新字段，默认 10，`MaxLevel => Mathf.Max(1, maxLevel)`，与 [SkillDataSO.cs:16](Assets/Scripts/Config/Data/SkillDataSO.cs#L16) / [TalentDataSO.cs:15](Assets/Scripts/Config/Data/TalentDataSO.cs#L15) 同形。用卡端 [UpgradeCardManager.cs:324-338](Assets/Scripts/UpgradeCard/UpgradeCardManager.cs#L324) 截断，到顶返回 false ⇒ `TryUseCard` 原路退卡；部分到顶时张数全额消耗、文案注明「多出的张数未产生加成」（与技能卡现状一致）。折算端 [PlayerRuntimeStats.cs:352-358](Assets/Scripts/Player/PlayerRuntimeStats.cs#L352) 对超限存档值取 `min` 并报 warning。背包格子文案改「累计 N/M 级」（[UpgradeCardBagPanelUI.cs](Assets/Scripts/UI/Panels/UpgradeCardBagPanelUI.cs) 新增 `ResolveAttributeLevelText`）。builder 侧只在该值非正时落默认，策划手调过的值重跑菜单不被抹（同 Fix-7 的 `weightMultiplier` 口径）。
- [x] `upgradeCardPopup` **死字段已删**（第十轮）：删 [MainSceneBattlePageView.cs](Assets/Scripts/UI/Panels/MainSceneBattlePageView.cs) 的序列化字段、`MainSceneBuilder` 的 `FindProperty("upgradeCardPopup")` 一行、`MetaRewardPageBuilder.WireBattlePage` 的第三个参数；两个 builder 仍照旧把 `UpgradeCardRewardPopupPanel` 建进场景，弹窗靠自身 `OnEnable` 订阅 `UpgradeCard.Granted` 起来 ⇒ 行为不变。**残留**：`MainScene.unity` 里那行 `upgradeCardPopup: {fileID: ...}` 要等场景下次存盘才会被 Unity 摘掉（跑一次 `UI → Build Meta Reward Page And Card Popup In MainScene` 即可），是无害的孤儿键。
- [x] `AutoAttacks` / `UpgradeOptions` / `RewardPools` 三类进校验清单（第十轮）：[ConfigValidator.cs](Assets/Scripts/Config/Validation/ConfigValidator.cs) 的 `ValidateUniqueIds` 与 `ValidateEntries` 各补三行。加之前静态预跑存量 ⇒ 119 个 upgradeOption + 1 个 autoAttack + `RewardPool_Default`（119 条条目，`option` 无空引用）**0 error、0 重复 configId**；`AutoAttackDataSO` 没有 override，那条只吃 configId 唯一性检查。

### 待完成
- [ ] **跑 `Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools`** —— 三件事一次带齐：建出新的 `upgrade_card_pool.achievement` 资产（9 号池，5 条条目）、给 4 张属性卡写 `maxLevel: 10`（现在 YAML 里还没这个键，读回来是 C# 字段初始值 10，行为已正确但键要落盘才好审计）、顺带绑新池图标。判据：`grep -c "maxLevel:" Assets/Resources/Config/UpgradeCard/UpgradeCard_*.asset` 13 张卡各命中 1（`CreateCard` 对所有卡片统一写这个字段，技能卡读了也没用，因为上限取的是 `SkillDataSO.MaxLevel`），`ls Assets/Resources/Config/UpgradeCard/Pools/` 出 9 个 `.asset`。
- [ ] Play · 属性卡到顶：同一维度累计到 10 级后再点「使用」应给「已达上限」文案、**张数不减**；部分到顶（差 1 级用 3 张）时张数全扣但文案写明多出的不计。
- [ ] Play · 弹窗仍要确认一次：删 `upgradeCardPopup` 字段属「无人读的引用」，理论上行为不变，但弹窗能起来这件事本身只有 Play 能证。

---

## 任务 2：各领取场景页面与随机奖励

> 状态（2026-12-30 第十轮）：奖励来源共 **9** 条，**代码侧 9/9 全通**（成就那条第十轮接通，见下）。剩两笔数据债：① 成就的发放路径通了但 4 条成就仍配成货币，想让哪条发卡就在 Inspector 填 `upgradeCardPoolConfigId`（可填新的 `upgrade_card_pool.achievement`）+ `upgradeCardDrawCount`；② `lottery` 池里达 `Rare` 的仍只有两张通用卡 ⇒ 保底只兑现成「随机一张卡」。Play 表现验收统一挂任务 3。

### 已完成
- [x] `MetaRewardService`：在线时长、离线巡逻、抽奖、通关奖励（四路发卡 + 红点查询接口都通），且 `Initialize`（[MetaRewardService.cs:47](Assets/Scripts/UpgradeCard/MetaRewardService.cs#L47)）末尾已挂开机自检：`VerifyRewardPools()`（`:58` 调用 / `:67` 声明）→ `VerifyLotteryPity()`（`:80` / `:89`）
- [x] 商城宝箱：`ShopManager` 读取 `rewardConfigId` 奖池随机发卡（发卡次数改由 `ShopItemSO.drawCount` 决定，与 `rewardAmount` 无关，见 Fix-3）；**缺引用改为扣费前拒买**（Fix-12，`ShopManager.cs:163` `:629` `:654`）
- [x] 七日签到：`DailyRewardEntrySO` 支持 `upgradeCardPoolConfigId` —— 资产 **7/7** 已配 `upgrade_card_pool.daily_reward`，第 7 日 `upgradeCardDrawCount: 2`
- [x] 战斗结算：`RunRewardSettlementSO` 支持 `upgradeCardDrawCount` —— 注意 `RunRewardSettlement_Default.asset`（全文 41 行）**两个键都没写**，生效值走 C# 默认 [RunRewardSettlementSO.cs:42-43](Assets/Scripts/Config/Data/RunRewardSettlementSO.cs#L42-L43)：池 `upgrade_card_pool.run_settlement`、**1 张**
- [x] `MainSceneRewardPanel` 接入真实计时与红点（只读不领，领取在 `MainSceneBattlePageView`）+ 倒计时改 UI 侧每秒轮询（Fix-6）
- [x] `MetaRewardPagePanel`：在线 / 离线 / 抽奖 / 通关奖励页 —— 组件 `MainScene.unity:51916`，宿主 `:51895` `m_IsActive: 1`、`Root` `:4942` `m_IsActive: 0`，块内 **0** 处序列化空引用
- [x] `UpgradeCardRewardPopupPanel`：升级卡发放弹窗 —— 组件 `MainScene.unity:9233`，宿主 `:9232` `m_IsActive: 1`、`Root` `:7568` `m_IsActive: 0`（能否真弹出待 Play）
- [x] `MainSceneBattlePageView` 四个绑定字段全非空 —— `MainScene.unity:55711-55714` = `metaRewardPage` / `upgradeCardPopup` / `dailyRewardPanel` / `upgradeCardBagPanel`
- [x] 四条奖励行的 `action` 落盘为 **12 / 14 / 3 / 13**（`MainScene.unity:52649` `:32432` `:42604` `:21105`），与 [MainSceneTypes.cs](Assets/Scripts/UI/Panels/MainSceneTypes.cs) 的 `MainSceneAction` 声明序逐条对得上（25 个成员、文件内无显式赋值 ⇒ 从 0 连续，`enumValueIndex = (int)value` 成立）
- [x] `LuckyDraw` 入口改成只开面板、不再顺手直接领取（Fix-10，[MainSceneBattlePageView.cs:127-135](Assets/Scripts/UI/Panels/MainSceneBattlePageView.cs#L127-L135)）
- [x] `GameBootstrapper` 注册 `UpgradeCardManager`、`MetaRewardService`（`ResolveOrCreate` + `RegisterSystem`），且**场景里确实挂着**：`GameSystems`（`MainScene.unity:42720`）的两个**子节点** `UpgradeCardManager`（`:3309`，组件 `:3324`）与 `MetaRewardService`（`:37014`，组件 `:37029`）
- [x] 商城页单抽 / 十连抽取后弹出 `ShopCrateRewardPopupPanel`；`ShopSceneView.crateRewardPopup` / `cratePoolPreview` 已回填（`MainScene.unity:16876-16877`）
- [x] 商城补给箱「奖励预览」按箱型展示奖池与爆率（区分 common / premium，不区分单抽 / 十连；正确性依赖 builder 一次性写入的 `previewPoolConfigId`，死参问题见缺陷 6）
- [x] `UpgradeCardDisplayView` 卡片组件
- [x] 离线收益与免费钻石逻辑拆分 — `TryClaimFreeDiamond` 现仅被 `ShopPanelUI` 的免费钻石按钮调用，离线走 `MetaRewardService.TryClaimOfflineReward`
- [x] 广告免费宝箱发卡走商品资产（Fix-8）—— `ShopItem_shop_ad_crate_{common,premium}.asset` 已入库，`rewardConfigId` 与 `drawCount: 1` 已写、`priceAmount: 0`，只进 `ConfigDatabase.shopItems`（**13** 条）不进 `ShopCatalog_Default.items`（**11** 条）；顺带堵掉「弹窗再抽一次能把 0 价广告位当普通商品买」的洞
- [x] 抽奖系统扩展：多抽、保底、`SaveData.gachaPityCounter`（Fix-11）—— 参数已在场景序列化：`lotteryDrawCount: 1` / `lotteryPityThreshold: 10` / `lotteryPityMinRarity: 2`（= `Rare`，`UpgradeRarity` 显式 `0..4` 连续）
- [x] 三个面板随页面切换自收口（Fix-10）—— [DailyRewardPanelUI.cs:108-111](Assets/Scripts/UI/Panels/DailyRewardPanelUI.cs#L108-L111)、[UpgradeCardBagPanelUI.cs:121-124](Assets/Scripts/UI/Panels/UpgradeCardBagPanelUI.cs#L121-L124)、[MetaRewardPagePanel.cs:74-77](Assets/Scripts/UI/Panels/MetaRewardPagePanel.cs#L74-L77)
- [x] 战斗结算 `GameOverPanelUI` 卡列表 + 七日签到 7 格面板 + 「先切状态后广播结算」的 +0 时序修复（Fix-5，两个场景均已入库，判据见任务 3）
- [x] **成就来源发卡接通（缺陷 4，第十轮）** —— `AchievementDataSO` 补 `upgradeCardPoolConfigId` + `upgradeCardDrawCount`（与签到同形，可与货币奖励并存），`GrantReward` 拆成 `GrantReward(achievement, out cardsGranted)`：货币分支加 `!= ShopRewardType.UpgradeCard` 守卫（[AchievementManager.cs:609](Assets/Scripts/Achievement/AchievementManager.cs#L609) 那条 `_ => CurrencyType.Gold` 的静默路径已堵），发卡走 `TryGrantFromPool(..., UpgradeCardRewardSource.Achievement = 8, out grants)`，**配了发卡却没填池 ID 时硬失败 + `LogError`，绝不回落发货币**。新池 `upgrade_card_pool.achievement`（5 条条目）+ 图标 token `ui_card_pool_achievement` 已进 builder；`AchievementClaimedEventArgs.CardsGranted` 与成就面板的中文领取文案（原样会把枚举名 `UpgradeCard` 打上屏幕）同步落地。**资产端无必需改动**：4 条成就仍配成货币，想让哪条发卡就在 Inspector 填那两字段，不必重跑菜单

### 待完成
- [ ] **`lottery` 池补 2~4 张中高档具体卡**（缺陷已定性，方案已拍：新增具体卡，不改保底阈值）：13 张卡里 `rarity` 只有 **0（`Common`，11 张）与 2（`Rare`，`attr.generic` / `skill.generic` 两张）**，`Uncommon`=1 / `Epic`=3 / `Legendary`=4 **各 0 张**（`UpgradeRarity` 显式 `0..4`）⇒ Fix-11 的「10 抽必出 `Rare` 及以上」只兑现成「必出一张随机卡」，开机自检有一条 warning 顶着。**下一笔独立提交**要做的三件：① `UpgradeCardConfigBootstrapMenu` 新增 3 张「同一技能的强化版」卡 —— `upgrade_card.skill.thunder_plus` / `skill.heal_plus`（均 `Uncommon`、`levelsPerCard: 2`）、`skill.lightning_plus`（`Rare`、`levelsPerCard: 3`），`skillConfigId` 直接复用现有的 `skill.thunder` / `skill.heal` / `skill.lightning`（`TryApplySkillCard` 按 `skillConfigId` 写 `skillLevels`，同技能双卡只是每次加的级数不同，不需要新 `SkillDataSO`）；② `UpgradeCardIconPainter.Specs` + manifest 补 3 个图标 token；③ 把 3 张卡以低权重加进 `lottery` 池。两个风险点：新卡的 `skillConfigId` 必须解析得到（用卡时 `UpgradeCardManager.cs:270` 会报「未找到技能配置」），以及**新卡必须至少进一个池** —— 孤儿豁免名单只覆盖 `AllSkillConfigIds` 推导出的 `upgrade_card.skill.{id}`（[ConfigValidator.cs:817-823](Assets/Scripts/Config/Validation/ConfigValidator.cs#L817-L823)），`*_plus` 这类别名卡不在其中，漏配池就会被校验点名为孤儿。

---

## 任务 3：配置与联调

> 状态（2026-12-30 第十轮）：配置层与自检代码**全部闭环**；缺陷 14 的 builder **代码已落地**（新增专用 `CreatePausePanel` + 增量菜单，不必再吃一次全量重建），剩一条「跑菜单 + 手动 SaveScene 已被菜单代做」。待完成 = 5 条 Play 表现验收 + 1 条跑菜单，跑菜单那条要**排在所有战斗侧 Play 验收之前**。

### 已完成
- [x] 确认 `GameSystems` 已挂 `UpgradeCardManager`、`MetaRewardService` —— **场景里确实挂着**，形态是 `GameSystems`（`MainScene.unity:42720`）的两个**子节点**：`UpgradeCardManager`（节点 `:3309`、组件 `:3324`）与 `MetaRewardService`（节点 `:37014`、组件 `:37029`），后者的奖池 ID / 计时 / 保底参数也都落进了 YAML（`onlineRewardIntervalSeconds: 900` 起若干行）。旧描述写的「`GameSystems` 物体上」不准，运行时 `ResolveOrCreate` 兜底这条路现在走不到
- [x] 执行 `Upgrade Card → Create All Upgrade Cards & Reward Pools` —— 13 卡 + 8 池 = 21 个资产齐，`ConfigDatabase.asset:352` 13 条 / `:366` 8 条与磁盘集合一致
- [x] 执行 `Meta → Create Default Achievement & Daily Reward Assets` —— 7 条签到 **7/7** 写入 `upgradeCardPoolConfigId: upgrade_card_pool.daily_reward`（各文件第 21 行），`upgradeCardDrawCount` 第 1～6 日为 1、**第 7 日为 2**
- [x] 回归验证两个 bootstrap 的执行顺序 —— **按代码定性闭环，不必再跑两遍**：两个菜单写的字段完全不相交，`ShopConfigBootstrapMenu.CreateOrUpdateItem`（[ShopConfigBootstrapMenu.cs:270-279](Assets/Editor/Config/ShopConfigBootstrapMenu.cs#L270-L279)）只写 configId / 名称 / 价格 / 限购 / 刷新 / `rewardType` / `rewardAmount`，`UpgradeCardConfigBootstrapMenu.UpdateShopItem`（[UpgradeCardConfigBootstrapMenu.cs:650-676](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L650-L676)）只写 `rewardConfigId` + `drawCount` ⇒ 顺序无关。**第九轮逐资产复核**：6 个宝箱（4 付费 + 2 广告）`rewardConfigId` **6/6** 齐、`drawCount` = 1 / 10 / 1 / 10 / 1 / 1，`rewardAmount` 是货币数额（800 / 8000 / 10 / 100 / 500 / 5，现均为死配置，见缺陷 12）
- [x] 商城普通 / 高级宝箱单抽与十连（配置层）—— 十连没有独立代码，等价于 `drawCount = 10`
- [x] 主场景在线 / 离线 / 通关奖励发卡（配置层）—— 三条奖池 ID 由 `MetaRewardService.VerifyRewardPools()` 开机逐个解析，填不了会按字段名报 warning
- [x] 广告免费宝箱发卡（配置层）—— 走商品资产 `rewardConfigId` / `drawCount`，不再硬编码（Fix-8）
- [x] 旧存档迁移 —— `SaveConstants.CurrentVersion = 5`（[SaveConstants.cs:14](Assets/Scripts/Config/SaveConstants.cs#L14)，**在 `Config/` 不在 `Save/`**），`case 4: MigrateV4ToV5(data)` 见 [SaveVersionMigrator.cs:56-57](Assets/Scripts/Save/SaveVersionMigrator.cs#L56-L57)、声明在 `:208`，`default` 走 `ReportMissingStep` 硬报错（`:65`）。**更正**：迁移代码不在 `SaveManager.cs`，那里只有 `:154` / `:294` 两处 `SaveVersionMigrator.Migrate` 调用点；原描述里的「v2 → v3」已过时
- [x] Fix-12 的三条开机自检与校验收紧 —— `VerifyRewardPools` / `VerifyLotteryPity`（`MetaRewardService.cs:67` / `:89`）、`ShopConfigBootstrapMenu.WarnMissingCrateRewardPools`（`:215`，`:197` 调用）、`ConfigValidator` 商店侧 `ShouldGrantUpgradeCardAtRuntime`（`:921`，`:861` 使用）+ 扣费失败退款（`ShopManager.cs:228`，`ResourceChangeReason.cs:39` `ShopRefund = 14`）
- [x] 编译侧自证（第九轮重跑）—— rsp 重放 `Assembly-CSharp`（412 源）与 `Assembly-CSharp-Editor`（**43** 源）各 0 `error CS`；rsp 内 412 个源文件在磁盘上全部存在，12-29 之后无新增 / 删除 `.cs`，快照未过期
- [x] 缺陷 14 的 builder **代码已落地**（第十轮）—— [BattleSceneUiBuilder.cs:545](Assets/Editor/BattleSceneUiBuilder.cs#L545) 新增专用 `CreatePausePanel`（与 `CreateGameOverPanel`（`:476`）同形：宿主 `PausePanel` + `Scrim` + `Content` + `PanelBg` + `HeaderText` + `Divider` + 三个 Button 节点，`panelId` / `root` / `transition` / `titleText` / `resumeButton` / `restartButton` / `mainMenuButton` / `mainSceneName` 八个序列化字段逐个 `FindProperty` 写全，宿主末尾 `SetActive(false)`），`:137` 的通用工厂调用已换成它；另加**增量**菜单 `Attack Barbarians → UI → Build Pause Panel In BattleScene`（`:62`，`RebuildPausePanel` `:588` 按名 `DestroyImmediate` 保幂等 + `BindPausePanel` `:602` 回绑 `UIManager.pausePanel`、找不到即 `LogError`，末尾自己 `SaveScene`）。rsp 重放 `Assembly-CSharp` 与 `Assembly-CSharp-Editor` 各 0 `error CS`

### 待完成
- [ ] Play · **幸运抽奖按钮**：能不能领到、`gachaPityCounter` 是否在出达标卡后归零。免费抽奖按小时冷却，用 `MetaRewardService` 组件右键 `Debug/Draw Lottery 10 Times Ignore Cooldown` 连抽 10 次（不写冷却时间戳）。开机自检已答一半（会报「达标条目全是通用卡」那条 warning）
- [ ] Play · **七日签到**：7 格三态（恰好 1 格「可领取」+ 红点、之前「已领取」、之后「未解锁」）、第 7 日额外抽 2 张、重复点击提示「今日已签到」。格子与绑定已入库（`MainScene.unity:54976-54983` 的 `dayCells` 7 项全非空、`dayIndex` 恰为 1～7，场景内 `DailyRewardDayCellView` 组件恰好 7 个）
- [ ] Play · **战斗结束结算**：金币 / 钻石不再是 `+0`（同时验 `GameManager` 的时序修复）、卡列表文案、两个出口按钮可点。`GameOverPanelUI` 块内序列化空引用已实测为 **0**（`BattleScene.unity:9520-9531`，含 `transition` / `cardListText` / `redeployButton` / `baseButton`）
- [ ] Play · **首次抽卡是否真弹窗**（缺陷 9 的收尾）：场景侧分层已确认 —— 弹窗宿主 `MainScene.unity:11117` `m_IsActive: 1`、`root` `:11150` 指向子节点 `Root`（`:52906` `m_IsActive: 0`），预览弹窗同款（`:15091` / `:15104` / `:29563`）
- [ ] Play · **Fix-12 两处行为改动回归**：
  1. 商城买普通箱单抽 → 照旧扣 100 钻 + 弹窗发卡（证明新守卫没误伤正常配置）。
  2. 看广告领普通箱 → 照旧 +500 金币 + 1 张卡。
  3. 故意把 `ShopItem_shop_crate_common_single.asset` 的 `rewardConfigId` 清空 → 点购买应被拒且**不扣钻**，Console 有配置校验的 error；验完 `git checkout` 该资产。
  4. 任意场景开机 → 有一条 `[MetaRewardService] 保底 10 抽必出 Rare 及以上…全是通用卡` 的 warning。
- [ ] **先跑 `Attack Barbarians → UI → Build Pause Panel In BattleScene`，再跑战斗侧 Play 回归**（缺陷 14，builder 第十轮已落地，**这条现在只是一条菜单**）：菜单自己开场景、按名 `DestroyImmediate` 旧 `PausePanel`、重建带三个 Button 的新面板、回绑 `UIManager.pausePanel`、末尾 `SaveScene`，**不需要**再跑会 `DestroyImmediate` 整个 `UICanvas` 的 `UI → Build BattleScene UI`，也不需要手动 Ctrl+S。验收：`BattleScene.unity` 里 `PausePanelUI` 块的 `resumeButton` / `restartButton` / `mainMenuButton` 与 `transition` 四处不再是 `{fileID: 0}`（改前实测：`transition` 与三个按钮四处均为 `{fileID: 0}`，`root` 自指），且战斗 HUD 顶栏按暂停后「继续」能把游戏解暂停。**若不跑这条菜单**，下面「战斗结束结算」那条 Play 会被暂停屏直接打断。旁证：`UIManager.pausePanel` 本身在场景里已绑到旧组件（`BattleScene.unity:6822`），坏的只是那个组件自己的四个引用 ⇒ 菜单里的回绑是把指针从被销毁的旧对象挪到新面板，属必需步骤

---

## 已知缺陷（复核挖到，TODO 之外）

> 2026-12-30 第九轮按状态重排成三档：**已修复** / **已定性关闭（不修）** / **未修复**。编号沿用原编号不重排（`docs/` 与 commit message 里有引用），新增两条为 17、18。每条的行号与落盘值都是本轮自己 grep 到的；演进史见文首轮次记录，此处只留最终状态与证据。

### 已修复（代码与资产都已落盘）

1. **`rewardAmount` 双语义，跑一次 Shop bootstrap 就炸发卡数** → **Fix-3 已修**（2026-12-24）：抽卡次数改读新增的 `ShopItemSO.drawCount`，`rewardAmount` 归还货币语义；`ResolveDrawCount`（[ShopManager.cs:674](Assets/Scripts/Shop/ShopManager.cs#L674)）注释即写明「绝不回落到 `RewardAmount`」。拆完后暴露的新问题见第 12 条。
2. `GameOverPanelUI` 除标题外 7 个字段未绑定，结算面板只显示标题 → **Fix-5 已修并已入库**：`CreateGameOverPanel` 逐字段写入（[BattleSceneUiBuilder.cs:437](Assets/Editor/BattleSceneUiBuilder.cs#L437)，`cardListText` 绑定在 `:477`）。**第九轮复核**：`BattleScene.unity:9520-9531` 块内序列化空引用 **0** 处（`transition` / `cardListText` / `redeployButton` / `baseButton` 全非空）。同类问题在 `PausePanelUI` 上第十轮已写专用 builder（`BattleSceneUiBuilder.cs:545`，见第 14 条，**资产待跑增量菜单**）；`UpgradePanelUI` 只剩 `BattleScene.unity:6263` 的 `pausedHintText: {fileID: 0}` 一处（同块 `transition` 已绑）。
4. `AchievementManager.GrantReward` 完全不发升级卡、`rewardType = UpgradeCard` 会被静默发成金币 → **第十轮已修（代码）**：`AchievementDataSO` 补 `upgradeCardPoolConfigId` + `upgradeCardDrawCount`（与签到同形，可与货币并存），[AchievementManager.cs:536](Assets/Scripts/Achievement/AchievementManager.cs#L536) 的 `GrantReward` 拆成 `GrantReward(achievement, out cardsGranted)` —— 货币分支加 `!= ShopRewardType.UpgradeCard` 守卫（原 `_ => CurrencyType.Gold` 在 `:609`），发卡走 `TryGrantFromPool(..., UpgradeCardRewardSource.Achievement = 8, ...)`，**配了发卡却没填池 ID 时硬失败 + `LogError`、绝不回落发货币**（同签到侧 [DailyRewardManager.cs:308](Assets/Scripts/DailyReward/DailyRewardManager.cs#L308) 的守卫口径）。`AchievementClaimedEventArgs` 加 `CardsGranted`，成就面板领取文案改走 `BuildRewardText`（原样会把枚举名 `UpgradeCard` 打上屏幕）。资产端**无需改动**：4 条成就仍配成货币，想让哪条发卡就在 Inspector 填两字段（可用新池 `upgrade_card_pool.achievement`）⇒ 这条不再需要跑菜单，只留「配了之后真能弹卡」的 Play 确认（挂任务 3）。
5. `ShopManager.GrantRewardType` 对 `ShopRewardType.UpgradeCard` 恒 `return false`，任何绕过 `GrantReward` 直调它的路径（券兑换）都会**静默不发卡** → **2026-12-30 第十一轮已修**：① 该分支改 `LogError` 并点名「这条路径给不出奖池 ID，发卡须走 `GrantReward(ShopItemSO)` / `GrantAdCrateCards`」（[ShopManager.cs:711](Assets/Scripts/Shop/ShopManager.cs#L711) 签名多带一个 `contextId`，三个调用点都传了商品/补给位 ID，报错能一眼定位到来源链路）；② `CanExchangeAdTickets`（`:556`）在扣券前就拒掉配成 `UpgradeCard` 的兑换项——`ExchangeRule` 只有 `rewardType` + `rewardAmount`，本来就表达不了奖池；③ 顺带把 `TryClaimAdFreeSupply` 的 `granted |=` 可读性陷阱拆成两个独立判据（`:480-481`）：先发**可回退**的货币、再发**不可回退**的卡，只成一半时按 `TryPurchase` / `TryExchangeAdTickets` 的退款口径把货币退回（`:489` → `RefundAdFreeSupplyReward` `:736`），本次领取**不记**每日次数，玩家可安全重试。
    **行为改动一条**：广告宝箱「卡发失败」过去记成功并吃掉一次次数，现在算失败且退钱。现状配置下（6 个宝箱 `rewardConfigId` 齐全）走不到这个分支。
6. `ShopSupplySectionPanel.RefreshCrate` 的 `previewPoolId` 形参在方法体内 0 次引用（误导性死参），预览纯靠 builder 一次性写进场景的 `ShopCrateWidget.previewPoolConfigId` → **2026-12-30 第十一轮已修**：预览奖池改**以商品资产的 `rewardConfigId` 为准**——`RefreshCrate` 走 `shop.TryGetCrateRewardPoolConfigId(singleId, ...)`（[ShopSupplySectionPanel.cs:95](Assets/Scripts/UI/Panels/ShopSupplySectionPanel.cs#L95)，该方法早已存在、此前只被 `ShopSceneView.ResolvePoolConfigId` 用）取资产里的池 ID，取不到才用形参兜底，再刷进 widget（新 API [ShopCrateWidget.cs:159](Assets/Scripts/UI/Panels/ShopCrateWidget.cs#L159)，传空串不覆写、保留场景原值，免得把能用的预览刷成空池）。⇒ 策划改资产不会出现「预览 A 池、发到 B 池」。**现状行为不变**：`ShopItem_shop_crate_*.asset:25` 的 `rewardConfigId` 与场景里 builder 写的 `previewPoolConfigId`（`MainScene.unity:48536` common / `:10024` premium）逐个相同。
7. `MetaRewardService.AccumulateOfflineTimeOnLoad` 写了 `accumulatedOfflineSeconds` 但没 `MarkDirty` → **2026-12-30 第十一轮已修**：[MetaRewardService.cs:403](Assets/Scripts/UpgradeCard/MetaRewardService.cs#L403) 补上（`:388` 的 `lastSessionEndUtcTicks <= 0` 分支同样补，那处原本也漏）。`SaveManager` 只在 `isDirty` 时才落盘（`SaveManager.cs:409` `OnApplicationPause` / `:418` `OnApplicationQuit`），此前该写入要等下一次在线心跳（`Tick` 每 1 秒 `MarkDirty`，`:168`）才顺带保存 ⇒ 开机后立刻退出的场合会丢这段时长。本文件 8 处存档写入现在全部配齐 `MarkDirty`。

8. `ShopCrateRewardPopup` 的 4 个字段曾是 `{fileID: 0}`（会让 `PopulateRewardGrid` 报「奖励网格未就绪」并跳过九宫格）→ **已闭环**：**第九轮复核** `MainScene.unity:11154-11157` = `rewardCountText` / `cardScrollRect` / `cardGridRoot` / `cardSlotPrefab` 四个全部指向可解析节点。同节点的 `root` 自指是另一条，见第 9 条。
9. **`root` 自指 + 宿主默认隐藏 ⇒ 首次抽卡不弹窗**（组件挂默认隐藏节点时 `Awake` 推迟到首次 `Show()` 的 `SetActive(true)` 才执行，而 `Awake` 末尾调 `Hide()`）→ **已闭环**：builder 已按 Fix-9 拆两层，**第九轮场景实测** —— `ShopCrateRewardPopup` 宿主 `MainScene.unity:11117` `m_IsActive: 1`、组件挂宿主（`:11150` `root: {fileID: 1734870831}` → 子节点 `Root`，`:52906` `m_IsActive: 0`）；奖池预览弹窗同款（`:15091` 宿主 active / `:15104` root / `:29563` Root inactive）。只剩「首次真能弹出」需 Play 看一眼，挂在任务 3。
10. **弹窗遮罩盖不住底栏、底栏可点穿** → **2026-12-30 第十一轮：代码与新菜单已落地，资产待跑一条增量菜单**：MainScene 全场景只有 **1** 个 `Canvas`（`MainScene.unity:56343`，`m_SortingOrder: 0` / `m_OverrideSorting: 0`）与 **1** 个 `GraphicRaycaster`（`:56304`），两者同属 `MainSceneUI`；而 [UiPageStructureEditorUtility.cs:70](Assets/Editor/UiPageStructureEditorUtility.cs#L70) 的 `PinBottomNavToCanvas` **刻意**把 `BottomNav` `SetAsLastSibling()`（要它盖住页面内容）⇒ 同一 Canvas 内按层级顺序定优先级，排在最后的底栏压在所有页面弹窗之上。**本轮复核更正原条目一处说法**：六个弹窗的 `Scrim` 实测**全部**是全屏拉伸 + `m_RaycastTarget: 1`（逐个组件核过，`MainScene.unity` 里 6 个 `Scrim` 节点 = 6 个弹窗宿主，一一对应），所以缺的不是遮罩、只是**排序优先级** —— 于是修法只需给弹窗补一层排序身份：新增 [MainScenePopupInputBlockerBuilder.cs](Assets/Editor/MainScenePopupInputBlockerBuilder.cs) 与**增量**菜单 `Attack Barbarians → UI → Block Popup Click-Through In MainScene`，对六个弹窗面板（`MetaRewardPagePanel` / `UpgradeCardRewardPopupPanel` / `DailyRewardPanelUI` / `UpgradeCardBagPanelUI` / `ShopCrateRewardPopupPanel` / `ShopCratePoolPreviewPanel`，六个的序列化 `root` 字段本轮逐个 grep 确认都非空）取 `root` 节点补 `Canvas`(`overrideSorting = true`, `sortingOrder = 100`) + `GraphicRaycaster`，幂等可重跑，`Scrim` 若不吃的点击只 `LogWarning` 不代写。
    - **为什么加在 `root` 而不是宿主上**：宿主按 builder 规约常驻激活（Presenter 的 `Awake` 与 `OnEnable` 订阅要发生），把拦截层挂宿主等于留一层永久的全屏 Canvas；`root` 只在弹窗打开时激活，关掉时子 Canvas 与它的 raycaster 一起停用。MainScene 全域 0 个 `CanvasGroup`（第 18 条）⇒ `root.activeSelf` 就等价于「弹窗是否打开」，不需要额外的 `blocksRaycasts` 开关。
    - **没动的东西**：`PinBottomNavToCanvas` 与整条层级结构原样保留（页面级的 `ShopPageRoot` / `TechPageRoot` / `TopResourceBar` 一律不抬，否则整页压到底栏之上，反而破坏分页）；只动 MainScene —— BattleScene 没有 `BottomNav`（`grep -c "m_Name: BottomNav" Assets/Scenes/BattleScene.unity` = 0），该场景的四个弹窗不在本条症状范围内。
    - **需 Play 验（命令行给不出）**：机制部分（同一 Canvas 内层级顺序决定渲染与点击优先级）是从 `PinBottomNavToCanvas` 的注释与场景结构读出来的，子 Canvas 的 `overrideSorting` 会**同时**抬升渲染与 raycast 优先级属 Unity 行为、**推断**，只能进 Play 看。判据：进主城点「福利领取」→ 打开 Meta 奖励页 → 底栏应既被黑色遮罩盖住、点四个 tab 任一个都**不切页**；关掉面板后底栏恢复正常可点。商城侧同法验补给箱抽卡结果弹窗与奖池预览（预览从结果弹窗的「奖励预览」按钮进，两者同排序值，压叠关系与今天一致）。
    - **遗留**：跑 `UI → Create MainScene` 全量重建会清掉这六个子 Canvas（重建出的宿主只有 RectTransform + 面板脚本），需重跑本菜单；把 `EnsurePopupRootBlocking` 直接接进四个弹窗 builder 的 `root` 创建处可让重建后自动生效，属独立一笔。第 15 条那条「把弹窗宿主提到与 `BottomNav` 同级的常驻节点」的根治方案本条**不覆盖**，两者不冲突。
11. **`enumValueIndex = (int)枚举` 会写错成员** —— **Buff 侧已修 + 全域 44 处审计完成（2026-12-30 第十一轮）**：`SerializedProperty.enumValueIndex` 是**声明序号**、不是底层数值，所以 `= (int)SomeEnum.Member` 只在枚举从 0 连续时成立。本轮把 44 处 / 18 个文件逐处对回枚举声明：
    - **真错值 1 处**：[BuffConfigBootstrapMenu.cs:162](Assets/Editor/Config/BuffConfigBootstrapMenu.cs#L162)（原 `:157`）的 `statType = (int)StatType.Damage` —— `Damage = 10` 但声明序号第 10 位是 `LightningDamage`（底层 15，见 [StatType.cs:21](Assets/Scripts/Contracts/StatType.cs#L21) / `:31`）⇒ 描述写「+5 基础伤害」的 buff 一直加在**闪电伤害**上，`BuffData_AttackUp.asset:23` 实测就是 `statType: 15`，该资产自 `5b1bb9a` 后没重生成过。builder 已改成按成员身份写入，并把该资产的这一键校平为 `statType: 10`（与 `UpgradeCard_upgrade_card_attr_damage.asset` 的 `statType: 10` 同值，可 grep 对拍）。⇒ **跑不跑 `Config → Create All Buff Assets` 结果都一样**，资产现在已是对的。
    - `modifierType` 保持 `0`（Flat）：**代码本意就是固定值 +5**，第九轮文档里「而且是固定值不是百分比」那句是推断不是既定设计。要不要改百分比属经济数值，没替策划拍，挂在任务 1 之外的策划待办。
    - **靠越界钳位才写对 1 处**：同文件 `:225`（原 `:209`）的 `skillBuffTarget = (int)target`，`SkillType.None = 99` 而该枚举只有 8 个成员（[SkillType.cs](Assets/Scripts/Contracts/SkillType.cs)）——旧写法是把序号 99 钳到末位 `None` 才落对（磁盘 26 个资产实测 `skillBuffTarget: 99`），换成按成员身份写入后不再依赖这个巧合，**产物不变**。
    - **巧合正确、本轮故意没动 3 处**：`EnemyAbilityTag`（`[Flags]`）在 [DarkKnightBossBootstrapMenu.cs:326](Assets/Editor/Config/DarkKnightBossBootstrapMenu.cs#L326) / [FantasyMonsterEnemyBootstrapMenu.cs:321](Assets/Editor/Config/FantasyMonsterEnemyBootstrapMenu.cs#L321) / [WillOWispBossBootstrapMenu.cs:195](Assets/Editor/Config/WillOWispBossBootstrapMenu.cs#L195) 只写 `Normal`（值 1 == 序号 1）。改天有人写 `Shield`(4) / `Split`(8) 就会写成别的成员——不属本次模块，要改是一行 `SerializedEnumPropertyWriter.Set`。
    - 其余 **37 处**目标枚举实测**从 0 连续**，写法成立：`AchievementTargetType` / `ShopRewardType` / `ShopRefreshPeriod` / `CurrencyType` / `AudioChannel` / `AdNetworkKind` / `AdNetworkSelectionMode` / `ConfigModifierType` / `SkillBuffKind` / `BossPhaseTransitionMode` / `BossSelectionMode` / `GameplayEventTriggerType` / `GameplayEventEffectType` / `UpgradeEffectType` / `UpgradeCardCategory` / `UpgradeRarity` / `BootstrapPostFlow` / `BootstrapManagerSet` / `MainSceneAction` / `UiRectLayout.LayoutPreset`。[GameSystemsHierarchyEditor.cs:194](Assets/Editor/GameSystemsHierarchyEditor.cs#L194) / `:205` 是**反方向**的 `(枚举)enumValueIndex` 读，同样只在连续时成立，那两个枚举连续 ⇒ 现在没事。
    - **修法**：新增共用工具 [SerializedEnumPropertyWriter.cs](Assets/Editor/SerializedEnumPropertyWriter.cs) —— 先按 `enumDisplayNames` 精确同名；失配则按托管声明序号定位，并校验该槽位的名字去空格后与成员名同名（Unity 6 会把 `MaxHp` 显示成 `"Max Hp"`，见第 16 条）；都不成立就 `LogError` 返回 false，**绝不回落到 `(int)value`**；写完回读一次序号再校验。算法照抄升级卡 bootstrap 那份已验证的 `SetEnumByName`。**剩余**：`UpgradeCardConfigBootstrapMenu` 里的 private 那份没收敛过来（不顺手重构别的模块），两套实现并存，合并属独立一笔。
12. **宝箱商品的 `rewardType` / `rewardAmount` 是死配置** → **2026-12-30 第十二轮已修（产品决策：付费宝箱发卡不附带货币）**：
    - **资产已改（不需跑菜单）**：4 个付费宝箱 [ShopItem_shop_crate_{common,premium}_{single,ten}.asset](Assets/Resources/Config/Shop/) 的 `:22-23` 由 `rewardType: 0/1` + `rewardAmount: 800/8000/10/100` 校平为 `rewardType: 5` / `rewardAmount: 0` —— 那笔货币本来就**读得到、不到账**，留着只会让人以为改了它会多发钱。
    - **builder 同口径**：[ShopConfigBootstrapMenu.cs](Assets/Editor/Config/ShopConfigBootstrapMenu.cs) 的四个宝箱改传 `ShopRewardType.UpgradeCard, 0`，重跑 `Shop → Create Default Shop Assets` 不会把死配置写回来；`rewardType` 的枚举写入同时换成 `SerializedEnumPropertyWriter.Set`。
    - **校验兜底**：`ShopItemSO.CollectValidationErrors` 新增「`rewardType == UpgradeCard` 且 `rewardAmount > 0`」= error（文案点名「这笔货币不会到账」）；`ConfigValidator.ValidateUpgradeCardPoolConsumers` 的商城循环按 `priceAmount > 0` 判付费商品，配了货币报 error、`rewardType` 不是发卡报 warning；0 价商品（广告补给）没配数额时报 warning，因为那种情况会回落到 `ShopManager` 的内置表。
    - **另一面顺带补齐**：广告免费补给箱的数额从此**以资产为准** —— `ShopManager.TryResolveAdFreeSupply` 改成先读商品资产的 `RewardType` / `RewardAmount`，为空或 0 才回落内置表（原内置表无条件优先，改资产不改行为，是缺陷 12 原文里「只是巧合」那句）。内置表退为兜底，注释已改。
    - **仍需 Play 验**：进商城点付费宝箱，结果弹窗只出升级卡、状态栏不再出现「获得 800 金币」之类文案；点广告宝箱仍到账那 500 金币 / 5 钻石（数值现在真由资产决定，改资产能看出来）。
13. `ConfigValidator.ValidateDatabase` 的类别清单缺商店 / 升级卡 / 签到 / 成就 → **Fix-6 已闭**：五类（`ShopItems` / `Achievements` / `DailyRewardEntries` / `UpgradeCards` / `UpgradeCardRewardPools`）全部进 `ValidateUniqueIds`（[ConfigValidator.cs:40-44](Assets/Scripts/Config/Validation/ConfigValidator.cs#L40-L44)）与 `ValidateEntries`（`:60-64`）两轮，两个 SO 的 override 不再是死代码；另有 `ValidateUpgradeCardReferences`（`:729`，`:76` 调用）→ `ValidateUpgradeCardPoolConsumers`（`:733` 调用 / `:854` 声明）。`AutoAttacks` / `UpgradeOptions` / `RewardPools` 三类仍未进清单 ⇒ 记在任务 1 待完成。
16. **`SerializedProperty.enumDisplayNames` 返回的是 Unity 6 人性化拆词名字（`MaxHp` → `"Max Hp"`、`PercentAdd` → `"Percent Add"`），按成员名 `IndexOf` 会成批静默漏写枚举字段**（第六轮暴露、第七轮定性）：当时 10 条「无成员 …，字段未写入」日志恰好等于 3 张卡 ×（`targetStat` + `statType` + `modifierType`）+ `damage` 卡的 `modifierType`，且只涉及多词名字、`None` / `Damage` / `Flat` 一次都没报错 —— 后果是三张属性卡加成恒为 0 而 `attributeBaseLevels` 照常涨，是最坏的一种静默。→ **已修**：`SetEnumByName`（[UpgradeCardConfigBootstrapMenu.cs:297](Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs#L297)）先精确匹配、失配按托管声明序号定位并用 `NormalizeEnumName`（`:335`，去空格）校验同名，两条都不成立才回落反射按底层数值写，写后 `VerifyEnumField`（`:373`）回读；调用点 `:229-230`（`statType` / `modifierType`）与 `:458`（`targetStat`）。**第九轮资产实测已对**：四张属性卡 `statType` = `1 / 10 / 2 / 3`、`modifierType` 全 = `1`、`attr.damage` 的 `targetStat` = 10。全仓 `enumDisplayNames` 只此一处使用，无同类待修；同族的 `enumValueIndex = (int)枚举` 写法见第 11 条。

### 已定性关闭（不修）

3. ~~`UIManager.dailyRewardPanel` 在 `BattleScene.unity` 里是 `{fileID: 0}`，`MainMenuPanelUI` 的签到入口 `ShowPanel("ui.sign_in")` 无效~~ → **前提有误**（2026-12-25 更正，第九轮复核仍成立）：`MainMenuPanelUI` / `DailyRewardPanelUI` 在两个场景与全部 prefab 里按脚本 GUID grep 均 0 命中 ⇒ 该链路根本没有入口，`UIManager.dailyRewardPanel` 属死字段。旁证：`DailyRewardDayCellView` 的 guid 在 `BattleScene.unity` 0 命中。活着的签到入口在 MainScene（Fix-5 建的面板 + `MainSceneBattlePageView` 打开），**不补**。

### 未修复（待办）
14. **BattleScene 的暂停面板进得去出不来** —— **builder 已落地（第十轮），资产待跑一次增量菜单**。scene 侧现状（第十轮复核，与第九轮一致）：`PausePanelUI` 块 `BattleScene.unity:5146` 的 `transition` 与 `:5149-5151` 的 `resumeButton` / `restartButton` / `mainMenuButton` 四处仍是 `{fileID: 0}`，宿主 `PausePanel`（`:5126`）的 `root: {fileID: 688552149}`（`:5145`）仍自指，而同块 `titleText: {fileID: 1762039584}` 是绑上的 —— 正是通用工厂只写标题的指纹。⇒ `GameManager.ResumeGame()` 全仓唯一调用点是 [PausePanelUI.cs:55](Assets/Scripts/UI/Panels/PausePanelUI.cs#L55)，靠 `resumeButton.onClick` 在 `:23-25` 挂载，按钮为空即永不挂上 ⇒ 战斗中点一次 HUD 顶栏暂停就永久卡在暂停屏。修法照 Fix-5 已写完：`CreatePausePanel`（[BattleSceneUiBuilder.cs:545](Assets/Editor/BattleSceneUiBuilder.cs#L545)）建出 Scrim / Content / PanelBg / HeaderText / Divider + 三个 Button，八个序列化字段逐个 `FindProperty` 写全，`:137` 的通用工厂调用已替换；并另开**增量**菜单 `UI → Build Pause Panel In BattleScene`（`:62`），只重建 `PausePanel` 子树 + 回绑 `UIManager.pausePanel` + 自己 `SaveScene`，**不再需要**跑全量 `UI → Build BattleScene UI`、也不需要手动 Ctrl+S。跑完判据见任务 3 待完成。
15. **MainScene 的弹窗面板不随页面切换收口** —— **代码与 builder 都已落地（第十二轮），资产待跑一条增量菜单**。根治做法分两半：契约侧新增 [IPopupPanel.cs](Assets/Scripts/UI/Core/IPopupPanel.cs)（`IsPopupOpen` + `ClosePopup`），`UiPanelBase` 在基类实现（取 `IsRootActive` 而非 `IsVisible`，宿主随整页被关掉时 `IsVisible` 会残留），`DailyRewardPanelUI` / `UpgradeCardBagPanelUI` 继承即得，四个 `MonoBehaviour` 弹窗（`MetaRewardPagePanel` / `UpgradeCardRewardPopupPanel` / `ShopCrateRewardPopupPanel` / `ShopCratePoolPreviewPanel`）各自实现。场景侧新增 [PopupLayerEditorUtility.cs](Assets/Editor/PopupLayerEditorUtility.cs) 与菜单 `Attack Barbarians → UI → Consolidate Popup Layer In MainScene`：建出与 `BottomNav` 同级、排在它之后的常驻 `MainSceneUI/PopupLayerRoot`（全屏拉伸 + `Canvas`(`overrideSorting`, `sortingOrder = 100`) + `GraphicRaycaster`，排序值取 `MainScenePopupInputBlockerBuilder.PopupSortingOrder`），再按**面板组件**（不是节点名）把六个宿主搬进去，`MainSceneView.popupLayer` 硬绑（字段读不到就 `LogError`）。`MainSceneView.ShowPage` 结尾调 `CloseOpenPopups()` 遍历 `GetComponentsInChildren<IPopupPanel>(true)` 逐个 `ClosePopup()`，结果缓存一次。四条 Build 菜单（`MetaRewardPageBuilder` / `DailyRewardPanelBuilder` / `UpgradeCardBagPanelBuilder` / `ShopCratePopupBuilder.BuildAndWire`）的父节点统一走 `ResolvePopupLayerOrDefault`，它顺带把场景里遗留的宿主先搬进层里 —— 否则「先跑 Consolidate、再单独重跑某条 Build」会留下两份带 `OnEnable` 订阅的组件（症状：点一次发卡弹两次）。`UiPageStructureEditorUtility.PinBottomNavToCanvas` 每次把弹窗层重新压回最后，防重建商城页 / 科技页时底栏回到层之上；`MainSceneBuilder` 的全量重建路径同步接上。**兼容性**：`popupLayer` 为空（没跑本菜单）时 `CloseOpenPopups` 直接返回，弹窗仍在页面根下、靠各面板 `OnDisable` 自收口（Fix-10），行为与本轮之前一致。⇒ 需 Play 验：打开主城任一弹窗 → 切到底栏其它页 → 回来不应看到该弹窗、再点入口还能重新打开；商城侧从补给箱结果弹窗进奖池预览同法验一遍（这两个宿主过去挂在默认隐藏的 `ShopPageRoot` 下，首次进商城页前 `Awake` / 订阅压根没发生，搬进常驻层后应首次即生效）。
17. **（第九轮新增）`icon: {fileID: 0}` 在升级卡以外的三类配置资产里成片存在** —— **造型与绑定菜单已落地（第十二轮），资产待跑一条 Config 菜单**。24 处（`Assets/Resources/Config/Shop/` 13 + `Config/DailyReward/` 7 + `Config/Achievement/` 4，各文件第 17 行，字段在 [ConfigDataBase.cs:15](Assets/Scripts/Config/ConfigDataBase.cs#L15)；升级卡那 21 处 Fix-4 已补）现由 [ConfigIconAssetMenu.cs](Assets/Editor/Config/ConfigIconAssetMenu.cs) 补齐：菜单 `Attack Barbarians → Config → Generate Config Icons And Bind`（配套 `... Regenerate Config Icons (Overwrite)`），PNG 落 `Assets/UI/Sprites/Icons/config/`，绘制器与导入设置复用 Fix-4 那两个文件 —— [UpgradeCardIconPainter.cs](Assets/Editor/Config/UpgradeCardIconPainter.cs) 新增 `Coin` / `Gem` / `Crate` / `AdPlay` / `Calendar` / `Medal` 六种造型与 24 条 Specs，签到那 7 张靠 `Calendar` 的刻度点亮数（= 第几日）彼此区分。文件名 = `ui_` + configId 点号换下划线，与 [ui_icon_export_manifest.md](version_02/ui_icon_export_manifest.md) 新增的 M 段逐字一致（顺带补上 L 段漏记的第 9 个池 `ui_card_pool_achievement`）；Figma 真图按同名 PNG 覆盖后再跑一次 Generate 即可换图，不用改代码。`Shop → Create Default Shop Assets` 末尾自动补跑一次（`overwrite: false`，不会覆盖真图）。**消费者仍未接**：全仓 `.Icon` 的读取点还是升级卡 / 技能 / Buff 那 5 个文件（`UpgradeCardDisplayView` / `UpgradeChoiceCardView` / `GameplaySkillSlotView` / `BuffUnlockPresentationResolver` / `UpgradeOptionPresentationResolver`），没有一个读 `ShopItemSO` / `DailyRewardEntrySO` / `AchievementDataSO` ⇒ 这条修的是数据层债，跑完菜单画面不会有任何变化，判据改成看 Inspector：任挑一个 `ShopItem_*.asset` 的 `icon` 不再为空。
18. **（第九轮新增）MainScene 全域 0 个 `UiPanelTransition` 组件**（BattleScene 有 4 个）—— **代码与 builder 都已落地（第十二轮），资产待跑一条增量菜单**。新增 [PopupTransitionEditorUtility.cs](Assets/Editor/PopupTransitionEditorUtility.cs) 与菜单 `Attack Barbarians → UI → Add Popup Transitions In MainScene`：按面板组件找六个弹窗，在各自序列化 `root` 上补 `CanvasGroup` + `UiPanelTransition` 并把 `transition` 字段写回（字段读不到硬 `LogError`）；`slidePixels` 统一写 **0** —— 这六个 `Root` 是全屏拉伸，位移会让整张遮罩跟着下移、淡入的零点几秒里屏幕顶边露出一条没压暗的缝（BattleScene 那几个定尺寸面板不受影响，照旧带 16px 位移）。六个 builder 侧同步在 `ApplyModifiedPropertiesWithoutUndo()` **之后**调 `PopupTransitionEditorUtility.EnsureFadeTransition`（先调会被那次 Apply 把 `transition` 写回 null）。代码侧四个直接继承 `MonoBehaviour` 的弹窗补了 `[SerializeField] UiPanelTransition transition` 与 `Show` 的 `PlayShow()` / `Hide` 的 `PlayHide(DeactivateRoot)` 分支（语义与 `UiPanelBase` 一致：`root` 未激活时 `UiPanelTransition` 内部的 `isActiveAndEnabled` 守卫会自动退化成 `Snap` + 立即停用，不会给隐藏对象起协程）；`DailyRewardPanelUI` / `UpgradeCardBagPanelUI` 走基类现成的分支，此前只缺场景里的组件与引用。**已知取舍**：`IsPopupOpen` 取 `root.activeSelf`，退场动画那 0.18s 内它仍是 `true`；「再抽一次」是 `Hide()` 紧跟 `Show()`，`PlayShow` 开头的 `StopRoutine` 会掐掉未播完的退场协程，所以刚弹出的窗口不该被上一次那次延迟的 `DeactivateRoot` 关掉 —— 这条要 Play 复验。⇒ 需 Play 验：六个弹窗开合都应看到约 0.18s 淡入淡出；跑过 `UI → Create MainScene` 全量重建后不用再跑本菜单（builder 已内置），但**没跑 `Consolidate Popup Layer` 时弹窗结构仍是旧的**。

---

## 奖励来源对照表

| 来源 | 服务 / Manager | 奖池 configId | UI 入口 | 现状 |
|------|----------------|---------------|---------|------|
| 商城开宝箱 | `ShopManager` | `upgrade_card_pool.shop_crate_common/premium` | `ShopSceneView` | 通（单抽 1 / 十连 10，走 `ShopCrateRewardPopupPanel`） |
| 广告免费宝箱 | `AdRewardService` → `ShopManager` | 走商品资产 `rewardConfigId`（Fix-8，**资产 2026-12-30 复核已入库**，缺则回落到按 configId 猜池 + 警告） | `ShopSceneView` | 通；抽数由资产 `drawCount` 决定（两条广告箱均写 1），货币部分走 `ShopManager` 内置广告补给表 |
| 离线奖励 | `MetaRewardService` | `upgrade_card_pool.offline_reward` | `MainSceneRewardPanel` | 发卡通；弹窗面板已入场景（Fix-1），弹出与否待 Play |
| 在线奖励 | `MetaRewardService` | `upgrade_card_pool.online_reward` | `MainSceneRewardPanel` | 发卡通；倒计时已改为 UI 侧每秒轮询（Fix-6，代码层），剩 Play 看它真走字 |
| 抽奖 | `MetaRewardService` | `upgrade_card_pool.lottery`（开机自检该池 ID 与保底可达性，Fix-12） | `MetaRewardPagePanel` / 侧边抽奖按钮（Fix-10 起两条入口同源：侧边只开面板） | 发卡通，多抽 + 保底机制已落地（Fix-11）；**一次抽几张是 Inspector 参数，代码默认与场景值都是 1**（`lotteryDrawCount: 1`，见 Fix-11），不是十连；保底阈值 10 / `Rare` 起步已落盘。**能否领到与保底归零待 Play**；池里达 `Rare` 的只有两张通用卡 ⇒ 保底目前只兑现成随机卡 |
| 七日签到 | `DailyRewardManager` | `upgrade_card_pool.daily_reward`（7/7 已配，第 7 日 2 张） | MainScene 签到横幅 / 签到按钮 → `DailyRewardPanelUI` | 发卡通 + 7 格面板**已入库**（2026-12-29 复核格子与绑定齐全），剩 Play 验三态 |
| 战斗结算 | `RunRewardSettlementService` | `upgrade_card_pool.run_settlement`（资产未写该键，走 `RunRewardSettlementSO.cs:42-43` 的 C# 默认值） | `GameOverPanelUI` | 发卡通 + 卡列表展示**已入库**（`BattleScene.unity:9516-9532` 字段全绑），剩 Play 验 +0 时序修复 |
| 通关奖励 | `MetaRewardService` | `upgrade_card_pool.stage_reward` | `MainSceneRewardPanel` | 发卡通，无弹窗 |
| 成就 | `AchievementManager` | `upgrade_card_pool.achievement`（**第十轮新增**，`Assets/Resources/Config/UpgradeCard/Pools/` 从 8 个池变 **9** 个，待跑 Upgrade Card 菜单落盘） | 成就面板（`MainSceneAction.Achievements`） | 发卡**代码已接通**（第十轮，缺陷 4）：`rewardType` 与两个新字段 `upgradeCardPoolConfigId` / `upgradeCardDrawCount` 可并存，缺引用硬失败不改发货币。**4 条成就仍配成货币**（`rewardType` = 0 / 1 / 0 / 0，全库 `rewardType: 5` 0 命中）⇒ 想让哪条发卡就在 Inspector 填两字段，不必重跑菜单 |

奖池条目数与权重（**磁盘现存 8 池 / 53 条**；跑完 Upgrade Card 菜单后为 **9 池 / 58 条**，全为正整数，`drawCount` 均为 1）：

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
| `achievement` | 5（**第十轮新增，资产待跑菜单**） | 30–60 |

稀有度实际分布：11 张 `Common`(0)，2 张通用卡（`attr.generic` / `skill.generic`）为 `Rare`(2)；`Uncommon`(1) / `Epic`(3) / `Legendary`(4) **各 0 张**（`UpgradeRarity` 显式 `0..4`，[UpgradeRarity.cs](Assets/Scripts/Contracts/UpgradeRarity.cs)）⇒ 抽奖保底（阈值 10 / `Rare` 起步）当前只能兑到那两张通用卡，补中档具体卡见任务 2 待完成。自 Fix-7（2026-12-29）起 rarity 参与抽取权重（`Rare ×0.5`，表见 `UpgradeCardConstants.GetRarityWeightMultiplier`），同时仍影响 UI 星级与边框配色；条目级还可用 `weightMultiplier` 再覆写一次。基础层仍是策划手写的扁平权重表。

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

> 本表是意图，也是资产现状：`attributeModifiersPerLevel[0]` 实测 `statType` = `1 / 10 / 2 / 3`、`modifierType` = `1`（PercentAdd）、`value` = `0.03 / 0.02 / 0.01 / 0.01`。第六轮之前这三张卡的 `statType` 曾是 `None`、四张的 `modifierType` 曾是 `Flat`（加成实际为 0），成因与修法见缺陷 16。

> 上限（第十轮新增）：**属性卡**读 `UpgradeCardSO.maxLevel`（C# 默认 10，YAML 键待跑 Upgrade Card 菜单落盘；行为已按默认值生效）——用卡端 `TryApplySkillCard` / `TryApplyAttributeCard` 到顶整单失败并退回卡，折算端 `PlayerRuntimeStats` 对超限存档值夹一级并报 warning；**技能卡**读的是 `SkillDataSO.MaxLevel`，与本字段无关。一个约束记在这儿免得踩：`attributeBaseLevels` 是按 `StatType` 存的，**同一维度两张属性卡会共用累计等级**，per-card `maxLevel` 语义就会打架 ⇒ 后续补中档卡只做技能强化卡（同 `skillConfigId` + 更高 `levelsPerCard`），不加同维度第二张属性卡。
