# UI Icon 切图导出清单（Figma → Unity）

> 在 Figma `99_Export_Slices` 页面统一导出。格式：**PNG**（透明底），@1x 基准以 **1080 宽** 设计稿为准，Unity 导入 **@2x**（2160 设计稿导出或 Figma 2x）。  
> **造型风格：** 科技废土见 `prompt_ui_tech_wasteland_visual_design.md` §5；文件名不变。

---

## 导出规范

| 项 | 值 |
|----|-----|
| 格式 | PNG-24，透明 |
| 倍率 | @1x + @2x（或仅 @2x，Unity PPU=100） |
| 命名 | `snake_case`，前缀表见下 |
| Unity 目录 | `Assets/UI/Sprites/Icons/{category}/` |
| Sprite Mode | Single；UI 用 Mesh Type Full Rect |
| 九宫格 | 仅面板/按钮底图，见「可拉伸资源」 |

---

## 命名前缀

| 前缀 | 含义 |
|------|------|
| `ui_icon_` | 功能图标 |
| `ui_curr_` | 货币 |
| `ui_attr_` | 四维属性 |
| `ui_skill_` | 技能 |
| `ui_buff_` | Buff/升级选项 |
| `ui_equip_` | 装备部位/品质框 |
| `ui_nav_` | 底栏导航 |
| `ui_frame_` | 品质框/头像框 |
| `ui_panel_` | 可拉伸面板底 |

---

## A. 导航与系统（@1x 推荐尺寸）

| 文件名 | 尺寸 | 页面 | 说明 |
|--------|------|------|------|
| `ui_nav_home` | 96×96 | 主菜单 | 山门 |
| `ui_nav_battle` | 96×96 | 主菜单 | 历练 |
| `ui_nav_shop` | 96×96 | 商城 | 宝阁 |
| `ui_nav_rank` | 96×96 | 排行 | 榜 |
| `ui_nav_more` | 96×96 | 更多 | 设置入口 |
| `ui_icon_settings` | 88×88 | 设置 | 齿轮→云纹齿 |
| `ui_icon_pause` | 88×88 | HUD | 暂停符箓 |
| `ui_icon_close` | 64×64 | 弹窗 | 关闭 |
| `ui_icon_back` | 64×64 | 子页 | 返回 |
| `ui_icon_share` | 64×64 | 结算 | 分享占位 |
| `ui_icon_refresh` | 64×64 | 排行 | 刷新 |
| `ui_icon_info` | 48×48 | 抽奖 | 概率说明 |
| `ui_badge_red_dot` | 24×24 | 全局 | 红点 |

---

## B. 货币与资源

| 文件名 | 尺寸 |
|--------|------|
| `ui_curr_gold` | 64×64 |
| `ui_curr_diamond` | 64×64 |
| `ui_curr_ticket_gacha` | 64×64 |
| `ui_curr_stamina` | 64×64 |
| `ui_curr_energy` | 64×64 |
| `ui_curr_card_attr` | 80×80 |
| `ui_curr_card_skill` | 80×80 |
| `ui_curr_card_skill_universal` | 80×80 |

---

## C. 属性四维

| 文件名 | 尺寸 |
|--------|------|
| `ui_attr_hp` | 96×96 |
| `ui_attr_damage` | 96×96 |
| `ui_attr_move_speed` | 96×96 |
| `ui_attr_attack_speed` | 96×96 |

---

## D. 技能（与 `Requirement_document.md` skillId 对齐）

| 文件名 | skillId |
|--------|---------|
| `ui_skill_shoot` | skill_shoot |
| `ui_skill_lightning` | skill_lightning |
| `ui_skill_thunder_fall` | skill_thunder_fall |
| `ui_skill_fire_rain` | skill_fire_rain |
| `ui_skill_water_slow` | skill_water_slow |
| `ui_skill_fire_ring` | skill_fire_ring |
| `ui_skill_locked` | 未解锁遮罩 |

槽位底：`ui_skill_slot_empty` 96×96，`ui_skill_slot_cd_mask` 96×96 半透明。

---

## E. Buff / 升级三选一

| 文件名 | 尺寸 | 说明 |
|--------|------|------|
| `ui_buff_atk` | 128×128 | 攻击类 |
| `ui_buff_def` | 128×128 | 防御类 |
| `ui_buff_spd` | 128×128 | 速度类 |
| `ui_buff_crit` | 128×128 | 暴击类 |
| `ui_buff_heal` | 128×128 | 治疗类 |
| `ui_buff_skill_up` | 128×128 | 技能升级 |
| `ui_frame_rarity_common` | 300×520 边框 | 灰 |
| `ui_frame_rarity_rare` | 300×520 | 青 |
| `ui_frame_rarity_epic` | 300×520 | 紫 |
| `ui_frame_rarity_legendary` | 300×520 | 金 |

> 具体 Buff 图标按 `UpgradeOptionSO` / `BuffSO` 配置扩展，命名 `ui_buff_{optionId}`。

---

## F. 装备（与 `EquipmentSlot` / `EquipmentQuality`）

| 文件名 | 说明 |
|--------|------|
| `ui_equip_slot_weapon` | 武器槽 |
| `ui_equip_slot_head` | 头部 |
| `ui_equip_slot_chest` | 胸甲 |
| `ui_equip_slot_boots` | 足部 |
| `ui_equip_slot_accessory` | 饰品 |
| `ui_equip_quality_common` | 框 |
| `ui_equip_quality_uncommon` | 框 |
| `ui_equip_quality_rare` | 框 |
| `ui_equip_quality_epic` | 框 |
| `ui_equip_quality_legendary` | 框 |
| `ui_equip_icon_battle_axe` | 示例武器 |
| `ui_equip_icon_leather_cap` | 示例 |
| `ui_equip_icon_warrior_chest` | 示例 |
| `ui_equip_icon_warrior_boots` | 示例 |

---

## G. 商城 / 抽奖 / 签到

| 文件名 | 尺寸 | 说明 |
|--------|------|------|
| `ui_shop_banner_free_diamond` | 920×160 | 12h 免费钻 |
| `ui_shop_tag_hot` | 80×32 | 热卖 |
| `ui_shop_tag_limit` | 80×32 | 限购 |
| `ui_gacha_platform` | 600×400 | 莲台底图 |
| `ui_gacha_btn_single` | 240×120 | 单抽 |
| `ui_gacha_btn_ten` | 240×120 | 十连 |
| `ui_signin_stamp_claimed` | 120×120 | 已签印章 |
| `ui_signin_day7_skill` | 160×160 | 第7日大图标 |

---

## H. 排行榜 / 成就

| 文件名 | 尺寸 |
|--------|------|
| `ui_rank_medal_1` | 96×96 |
| `ui_rank_medal_2` | 96×96 |
| `ui_rank_medal_3` | 96×96 |
| `ui_rank_tab_wave` | 120×48 |
| `ui_rank_tab_time` | 120×48 |
| `ui_rank_tab_power` | 120×48 |
| `ui_achieve_cat_battle` | 64×64 |
| `ui_achieve_cat_growth` | 64×64 |
| `ui_achieve_cat_collect` | 64×64 |
| `ui_achieve_seal_done` | 64×64 |

---

## I. 战斗 HUD _misc

| 文件名 | 尺寸 |
|--------|------|
| `ui_icon_wave` | 48×48 |
| `ui_icon_timer` | 48×48 |
| `ui_icon_kill` | 48×48 |
| `ui_icon_boss` | 64×64 |
| `ui_icon_elite_mode` | 64×64 |
| `ui_icon_mode_normal` | 120×120 |
| `ui_icon_mode_elite` | 120×120 |

---

## J. 可拉伸资源（9-Slice）

| 文件名 | 建议 Border (L,T,R,B) @1x |
|--------|---------------------------|
| `ui_panel_scroll_md` | 32,32,32,32 |
| `ui_panel_modal_lg` | 48,48,48,48 |
| `ui_btn_primary` | 24,24,24,24 |
| `ui_btn_secondary` | 24,24,24,24 |

Unity：Sprite Editor → Border 填入；Image Type **Sliced**。

---

## K. 伤害飘字（已有 Prefab 扩展）

| 文件名 | 说明 |
|--------|------|
| `ui_dmg_normal` | 可选图集数字 0-9 |
| `ui_dmg_crit` | 暴击样式 |
| `ui_dmg_heal` | 治疗绿 |

当前工程：`Assets/Prefabs/UI/DamageNumber.prefab` — 替换 TMP 样式或 Sprite 数字图集。

---

## Figma 批量导出步骤

1. 所有 Icon 放入 `99_Export_Slices`，命名与上表一致。
2. 选中图层 → Export **PNG 2x**。
3. 使用 Rename 插件或导出后脚本保持 `snake_case`。
4. 复制到 `Assets/UI/Sprites/Icons/{category}/`。
5. Unity：**Texture Type = Sprite (2D and UI)**，**Compression**：ASTC/ETC2（移动端）。

## L. 升级卡 / 奖池图标（Fix-4，2026-12-25 补）

> 13 张升级卡与 9 个奖池的 `icon` 字段（基类 `ConfigDataBase.icon`）用图。
> 目录 `Assets/UI/Sprites/Icons/card/`；文件名与 [UpgradeCardIconAssetMenu.cs](../../Assets/Editor/Config/UpgradeCardIconAssetMenu.cs) 的 configId → 文件名映射表逐字一致。
> 本仓已有一套程序化占位图按同名落盘（菜单 `Attack Barbarians → Upgrade Card → Generate & Bind Upgrade Card Icons`）；
> Figma 真图**按同名 PNG 覆盖**后再跑一次该菜单即可换图，不需要改代码、也不需要重绑资产。

| 文件名 | 尺寸（@1x） | 绑定目标 configId |
|--------|------------|-------------------|
| `ui_card_skill_shoot` | 128×128 | `upgrade_card.skill.shoot` |
| `ui_card_skill_fire_rain` | 128×128 | `upgrade_card.skill.fire_rain` |
| `ui_card_skill_ice` | 128×128 | `upgrade_card.skill.ice` |
| `ui_card_skill_lightning` | 128×128 | `upgrade_card.skill.lightning` |
| `ui_card_skill_thunder` | 128×128 | `upgrade_card.skill.thunder` |
| `ui_card_skill_water_wave` | 128×128 | `upgrade_card.skill.water_wave` |
| `ui_card_skill_heal` | 128×128 | `upgrade_card.skill.heal` |
| `ui_card_skill_generic` | 128×128 | `upgrade_card.skill.generic` |
| `ui_card_attr_max_hp` | 128×128 | `upgrade_card.attr.max_hp` |
| `ui_card_attr_damage` | 128×128 | `upgrade_card.attr.damage` |
| `ui_card_attr_move_speed` | 128×128 | `upgrade_card.attr.move_speed` |
| `ui_card_attr_attack_speed` | 128×128 | `upgrade_card.attr.attack_speed` |
| `ui_card_attr_generic` | 128×128 | `upgrade_card.attr.generic` |
| `ui_card_pool_shop_crate_common` | 128×128 | `upgrade_card_pool.shop_crate_common` |
| `ui_card_pool_shop_crate_premium` | 128×128 | `upgrade_card_pool.shop_crate_premium` |
| `ui_card_pool_offline_reward` | 128×128 | `upgrade_card_pool.offline_reward` |
| `ui_card_pool_online_reward` | 128×128 | `upgrade_card_pool.online_reward` |
| `ui_card_pool_lottery` | 128×128 | `upgrade_card_pool.lottery` |
| `ui_card_pool_daily_reward` | 128×128 | `upgrade_card_pool.daily_reward` |
| `ui_card_pool_run_settlement` | 128×128 | `upgrade_card_pool.run_settlement` |
| `ui_card_pool_stage_reward` | 128×128 | `upgrade_card_pool.stage_reward` |
| `ui_card_pool_achievement` | 128×128 | `upgrade_card_pool.achievement`（第十轮新增的第 9 个池） |

造型约定（占位图已按此实现，Figma 出图可沿用或替换造型、**文件名不变**）：

- 技能卡按元素分族：射击=曳光子弹、火雨=下落火团、冰冻=六角冰晶、闪电=单道电芒、雷鸣=同心震波弧、水波=正弦波条、治疗=十字；通用技能卡=八角星。
- 属性卡：生命=心形、攻击=剑、移速=右向箭头组、攻速=双弧+箭头；通用属性卡=菱形+四点。
- 奖池=圆牌徽记，外圈刻度点数等于奖池条目数（条目增减后需重跑 Regenerate 菜单才会跟着变）。
- 卡边框色取稀有度（Common 灰 `#5C6670` / Rare 青 `#4CC9F0`），奖池边框与主色同色；色值抄 [UiTechWastelandPalette.cs](../../Assets/Scripts/UI/Core/UiTechWastelandPalette.cs)。

---

## M. 商城 / 签到 / 成就配置图标（缺陷 17，2026-12-30 补）

> 升级卡以外的三类配置资产的 `icon` 字段（同一个 `ConfigDataBase.icon`）：商城商品 13、七日签到 7、成就 4，共 24 个。
> 目录 `Assets/UI/Sprites/Icons/config/`（与升级卡的 `Icons/card/` 分开）；文件名 = `ui_` + configId 点号换下划线。
> 落盘与绑定：菜单 `Attack Barbarians → Config → Generate Config Icons And Bind`
> （[ConfigIconAssetMenu.cs](../../Assets/Editor/Config/ConfigIconAssetMenu.cs)，造型与配色仍归
> [UpgradeCardIconPainter.cs](../../Assets/Editor/Config/UpgradeCardIconPainter.cs)，与 L 段共用绘制器）。
> `Shop → Create Default Shop Assets` 末尾会自动补跑一次（不覆盖已有 PNG）。
> **当前这三类 `icon` 没有 UI 消费者**：`grep -rn "\.Icon\b" Assets/Scripts` 的读取点全在升级卡 / 技能 / Buff 那 5 个文件
> （`UpgradeCardDisplayView` / `UpgradeChoiceCardView` / `GameplaySkillSlotView` / `BuffUnlockPresentationResolver` / `UpgradeOptionPresentationResolver`），
> 没有一个读 `ShopItemSO` / `DailyRewardEntrySO` / `AchievementDataSO`。补上是为显示端接线时不再空图。

| 文件名 | 尺寸（@1x） | 造型 | 绑定目标 configId |
|--------|------------|------|-------------------|
| `ui_shop_crate_common_single` | 128×128 | 宝箱（青） | `shop.crate_common_single` |
| `ui_shop_crate_common_ten` | 128×128 | 宝箱（浅蓝） | `shop.crate_common_ten` |
| `ui_shop_crate_premium_single` | 128×128 | 宝箱（金） | `shop.crate_premium_single` |
| `ui_shop_crate_premium_ten` | 128×128 | 宝箱（琥珀） | `shop.crate_premium_ten` |
| `ui_shop_ad_crate_common` | 128×128 | 竖屏+播放三角（青） | `shop.ad_crate_common` |
| `ui_shop_ad_crate_premium` | 128×128 | 竖屏+播放三角（紫） | `shop.ad_crate_premium` |
| `ui_shop_gold_pack_small` | 128×128 | 双硬币（黄） | `shop.gold_pack_small` |
| `ui_shop_gold_pack_large` | 128×128 | 双硬币（金） | `shop.gold_pack_large` |
| `ui_shop_gold_supply_low_single` | 128×128 | 双硬币（灰，白描边） | `shop.gold_supply_low_single` |
| `ui_shop_gold_supply_low_ten` | 128×128 | 双硬币（青） | `shop.gold_supply_low_ten` |
| `ui_shop_gold_supply_std_single` | 128×128 | 双硬币（琥珀） | `shop.gold_supply_std_single` |
| `ui_shop_gold_supply_std_ten` | 128×128 | 双硬币（金，琥珀描边） | `shop.gold_supply_std_ten` |
| `ui_shop_diamond_pack` | 128×128 | 切面钻石（蓝） | `shop.diamond_pack` |
| `ui_daily_reward_day_1` | 128×128 | 日历，点亮 1 个刻度 | `daily_reward.day_1` |
| `ui_daily_reward_day_2` | 128×128 | 日历，点亮 2 个刻度 | `daily_reward.day_2` |
| `ui_daily_reward_day_3` | 128×128 | 日历，点亮 3 个刻度 | `daily_reward.day_3` |
| `ui_daily_reward_day_4` | 128×128 | 日历（琥珀），点亮 4 个刻度 | `daily_reward.day_4` |
| `ui_daily_reward_day_5` | 128×128 | 日历（琥珀），点亮 5 个刻度 | `daily_reward.day_5` |
| `ui_daily_reward_day_6` | 128×128 | 日历（琥珀），点亮 6 个刻度 | `daily_reward.day_6` |
| `ui_daily_reward_day_7` | 128×128 | 日历（金），点亮 7 个刻度 | `daily_reward.day_7` |
| `ui_achievement_boss_slayer` | 128×128 | 圆章+绶带（红） | `achievement.boss_slayer` |
| `ui_achievement_first_blood` | 128×128 | 圆章+绶带（血红） | `achievement.first_blood` |
| `ui_achievement_gold_collector` | 128×128 | 圆章+绶带（黄） | `achievement.gold_collector` |
| `ui_achievement_wave_5` | 128×128 | 圆章+绶带（青） | `achievement.wave_5` |

造型约定（占位图已按此实现，Figma 出图可沿用或替换造型、**文件名不变**）：

- 新增 6 种造型：`Coin` / `Gem` / `Crate` / `AdPlay` / `Calendar` / `Medal`，底板沿用 L 段的卡片底板（圆角深色面 + 描边 + 四角刻度）。
- 七日签到靠 `Calendar` 的刻度点亮数区分第几日（上排 4 + 下排 3），所以 `pipCount` 由 `ConfigIconAssetMenu` 按日序传值；其余造型 `pipCount` 传 0。
- 同造型不同档位只靠主色分（宝箱/硬币），Figma 真图若改用角标或数字更清楚，可换造型但**保持文件名**。

---

## 统计

| 类别 | 数量（约） |
|------|------------|
| 导航/系统 | 13 |
| 货币 | 7 |
| 属性 | 4 |
| 技能 | 8+ |
| Buff/框 | 10+ |
| 装备 | 14+ |
| 商城/抽奖/签到 | 10 |
| 排行/成就 | 10 |
| HUD | 8 |
| 九宫格 | 4 |
| **合计** | **~88**（随 Buff/商品配置递增） |
| 升级卡 / 奖池（L 段，已有占位图） | 22 |
| 商城 / 签到 / 成就配置（M 段，已有占位图） | 24 |
