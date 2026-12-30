using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Meta 升级卡管理器：维护局外卡片库存，负责奖池抽取、发放与通用卡解析。
/// </summary>
/// <remarks>
/// <para><b>挂载：</b><c>GameSystems</c>，由 <see cref="GameBootstrapper"/> 初始化。</para>
/// </remarks>
public class UpgradeCardManager : MonoBehaviour, IGameSystem
{
    private SaveManager saveManager;
    private ConfigManager configManager;
    private bool isInitialized;

    /// <summary>是否已完成初始化。</summary>
    public bool IsInitialized => isInitialized;

    /// <summary>初始化存档与配置依赖。</summary>
    public void Initialize()
    {
        if (isInitialized)
        {
            return;
        }

        ServiceLocator.TryGet(out saveManager);
        ServiceLocator.TryGet(out configManager);
        isInitialized = true;
    }

    /// <summary>每帧更新（升级卡系统无逐帧逻辑）。</summary>
    /// <param name="deltaTime">距上一帧的秒数。</param>
    public void Tick(float deltaTime) { }

    /// <summary>重置初始化状态。</summary>
    public void Shutdown()
    {
        isInitialized = false;
    }

    /// <summary>获取指定升级卡的库存数量。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <returns>库存数量。</returns>
    public int GetCardCount(string cardConfigId)
    {
        if (saveManager?.Current == null || string.IsNullOrWhiteSpace(cardConfigId))
        {
            return 0;
        }

        return ConfigIdIntPairListUtility.GetValue(saveManager.Current.upgradeCardInventory, cardConfigId);
    }

    /// <summary>向库存中添加指定数量的升级卡。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <param name="count">添加数量。</param>
    /// <returns>添加成功返回 <c>true</c>。</returns>
    public bool TryAddCard(string cardConfigId, int count)
    {
        if (!isInitialized || saveManager?.Current == null || string.IsNullOrWhiteSpace(cardConfigId) || count <= 0)
        {
            return false;
        }

        int current = GetCardCount(cardConfigId);
        ConfigIdIntPairListUtility.SetValue(saveManager.Current.upgradeCardInventory, cardConfigId, current + count);
        saveManager.MarkDirty();
        return true;
    }

    /// <summary>读取指定属性的局外基础等级（属性卡累计值，战斗内由 <see cref="PlayerRuntimeStats"/> 折算成属性修正）。</summary>
    /// <param name="statType">属性类型。</param>
    /// <returns>基础等级；未记录时返回 0。</returns>
    public int GetAttributeBaseLevel(StatType statType)
    {
        return saveManager?.Current != null ? saveManager.Current.GetAttributeBaseLevel(statType) : 0;
    }

    /// <summary>读取指定技能的局外等级（技能卡累计值，未记录时视为 1 级起点中的 0）。</summary>
    /// <param name="skillConfigId">技能配置 ID。</param>
    /// <returns>技能等级；存档或 ID 无效时返回 0。</returns>
    public int GetSkillLevel(string skillConfigId)
    {
        if (saveManager?.Current == null || string.IsNullOrWhiteSpace(skillConfigId))
        {
            return 0;
        }

        return saveManager.Current.GetSkillLevel(skillConfigId);
    }

    /// <summary>背包里是否有可直接使用的升级卡（通用卡发放时已展开，不计入）。</summary>
    /// <returns>有可使用的卡返回 <c>true</c>，供主城背包入口红点使用。</returns>
    public bool HasUsableCards()
    {
        IReadOnlyList<UpgradeCardSO> all = GetAllUpgradeCards();
        for (int i = 0; i < all.Count; i++)
        {
            UpgradeCardSO card = all[i];
            if (card == null || IsGenericCategory(card.Category))
            {
                continue;
            }

            if (GetCardCount(card.ConfigId) > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>判断是否通用卡类别（发放时随机展开为具体卡）。</summary>
    /// <param name="category">卡片类别。</param>
    /// <returns>通用技能卡或通用属性卡返回 <c>true</c>。</returns>
    public static bool IsGenericCategory(UpgradeCardCategory category) =>
        category == UpgradeCardCategory.GenericSkill || category == UpgradeCardCategory.GenericAttribute;

    /// <summary>消耗一张升级卡并写入对应养成等级。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <param name="message">成功时为结果文案，失败时为失败原因。</param>
    /// <returns>成功返回 <c>true</c>。</returns>
    public bool TryUseCard(string cardConfigId, out string message) => TryUseCard(cardConfigId, 1, out message);

    /// <summary>消耗一张升级卡并写入对应养成等级（忽略文案）。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <returns>成功返回 <c>true</c>。</returns>
    public bool TryUseCard(string cardConfigId) => TryUseCard(cardConfigId, 1, out _);

    /// <summary>
    /// 消耗升级卡并写入对应养成等级：技能卡 → <see cref="SaveData.skillLevels"/>，
    /// 属性卡 → <see cref="SaveData.attributeBaseLevels"/>。
    /// </summary>
    /// <remarks>
    /// 技能卡把等级从 0 抬起即等于解锁该技能 ——
    /// <see cref="SkillUnlockService.IsMetaUnlocked"/> 以 <c>skillLevels &gt; 0</c> 为解锁判据，会绕过时长门槛。
    /// </remarks>
    /// <param name="cardConfigId">卡片配置 ID（通用卡在发放时已展开为具体卡，此处不支持）。</param>
    /// <param name="count">消耗张数。</param>
    /// <param name="message">成功时为结果文案，失败时为失败原因。</param>
    /// <returns>成功返回 <c>true</c>。</returns>
    public bool TryUseCard(string cardConfigId, int count, out string message)
    {
        message = string.Empty;
        if (!isInitialized || saveManager?.Current == null)
        {
            message = "升级卡系统未初始化";
            return false;
        }

        if (string.IsNullOrWhiteSpace(cardConfigId) || count <= 0)
        {
            message = "用卡参数非法";
            return false;
        }

        if (!TryResolveCard(cardConfigId, out UpgradeCardSO card) || card == null)
        {
            message = $"未找到升级卡配置：{cardConfigId}";
            return false;
        }

        int owned = GetCardCount(cardConfigId);
        if (owned < count)
        {
            message = $"升级卡不足（需要 {count} 张，当前 {owned} 张）";
            return false;
        }

        // 先扣卡再结算效果，结算失败时原路退回，避免库存与等级出现半更新。
        if (!TryConsumeCard(cardConfigId, count))
        {
            message = "扣除升级卡失败";
            return false;
        }

        if (!TryApplyCardEffect(card, count, out int appliedLevels, out message))
        {
            TryAddCard(cardConfigId, count);
            return false;
        }

        saveManager.MarkDirty();
        saveManager.SaveImmediate();
        GameEvents.RaiseUpgradeCardUsed(this, new UpgradeCardUsedEventArgs(
            card.ConfigId, card.DisplayName, count, appliedLevels, message));

        if (configManager != null && configManager.ShouldLog())
        {
            Debug.Log($"[UpgradeCardManager] 使用升级卡 card={card.ConfigId} count={count} levels=+{appliedLevels}");
        }

        return true;
    }

    /// <summary>从库存扣除指定数量的升级卡（扣到 0 时由 <see cref="ConfigIdIntPairListUtility"/> 移除条目）。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <param name="count">扣除张数。</param>
    /// <returns>库存足够并扣除成功返回 <c>true</c>。</returns>
    private bool TryConsumeCard(string cardConfigId, int count)
    {
        int current = GetCardCount(cardConfigId);
        if (current < count)
        {
            return false;
        }

        ConfigIdIntPairListUtility.SetValue(
            saveManager.Current.upgradeCardInventory, cardConfigId, current - count);
        return true;
    }

    /// <summary>按卡片类别把效果写入存档。</summary>
    /// <param name="card">升级卡配置。</param>
    /// <param name="count">消耗张数。</param>
    /// <param name="appliedLevels">实际生效的等级增量。</param>
    /// <param name="message">结果文案或失败原因。</param>
    /// <returns>写入成功返回 <c>true</c>。</returns>
    private bool TryApplyCardEffect(
        UpgradeCardSO card,
        int count,
        out int appliedLevels,
        out string message)
    {
        appliedLevels = 0;
        int wantedLevels = card.LevelsPerCard * count;

        switch (card.Category)
        {
            case UpgradeCardCategory.Skill:
                return TryApplySkillCard(card, wantedLevels, out appliedLevels, out message);

            case UpgradeCardCategory.Attribute:
                return TryApplyAttributeCard(card, wantedLevels, out appliedLevels, out message);

            // 通用卡只在发放时随机展开（见 ResolveCardConfigId），库存里不应出现，用卡时直接拒绝。
            case UpgradeCardCategory.GenericSkill:
            case UpgradeCardCategory.GenericAttribute:
                appliedLevels = 0;
                message = "通用升级卡需在发放时解析为具体卡，无法直接使用";
                return false;

            default:
                appliedLevels = 0;
                message = $"未支持的升级卡类别：{card.Category}";
                return false;
        }
    }

    /// <summary>技能卡：目标技能等级 +<c>levelsPerCard × 张数</c>，受技能 <c>maxLevel</c> 截断。</summary>
    /// <param name="card">升级卡配置。</param>
    /// <param name="wantedLevels">期望提升的等级数。</param>
    /// <param name="appliedLevels">实际生效的等级增量。</param>
    /// <param name="message">结果文案或失败原因。</param>
    /// <returns>写入成功返回 <c>true</c>。</returns>
    private bool TryApplySkillCard(UpgradeCardSO card, int wantedLevels, out int appliedLevels, out string message)
    {
        appliedLevels = 0;
        string skillConfigId = card.SkillConfigId;
        if (string.IsNullOrWhiteSpace(skillConfigId))
        {
            message = $"技能卡 {card.ConfigId} 未配置 skillConfigId";
            return false;
        }

        if (!configManager.TryGetSkill(skillConfigId, out SkillDataSO skill) || skill == null)
        {
            message = $"未找到技能配置：{skillConfigId}";
            return false;
        }

        SaveData save = saveManager.Current;
        int current = save.GetSkillLevel(skillConfigId);
        int target = Mathf.Min(current + wantedLevels, skill.MaxLevel);
        if (target <= current)
        {
            message = $"{skill.DisplayName} 已达最高等级 {skill.MaxLevel}";
            return false;
        }

        save.SetSkillLevel(skillConfigId, target);
        appliedLevels = target - current;

        // 等级从 0 抬起即视为解锁，与 SkillUnlockService 的解锁判据保持一致。
        if (current <= 0)
        {
            GameEvents.RaiseSkillUnlocked(this, skillConfigId);
            message = $"{skill.DisplayName} 已解锁并升至 Lv.{target}";
            return true;
        }

        message = $"{skill.DisplayName} Lv.{current} → Lv.{target}";
        return true;
    }

    /// <summary>属性卡：目标属性基础等级 +<c>levelsPerCard × 张数</c>，按 <see cref="UpgradeCardSO.MaxLevel"/> 截断。</summary>
    /// <param name="card">升级卡配置。</param>
    /// <param name="wantedLevels">期望提升的等级数。</param>
    /// <param name="appliedLevels">实际生效的等级增量。</param>
    /// <param name="message">结果文案或失败原因。</param>
    /// <returns>写入成功返回 <c>true</c>。</returns>
    private bool TryApplyAttributeCard(UpgradeCardSO card, int wantedLevels, out int appliedLevels, out string message)
    {
        appliedLevels = 0;
        StatType statType = card.TargetStat;
        if (statType == StatType.None)
        {
            message = $"属性卡 {card.ConfigId} 未配置 targetStat";
            return false;
        }

        if (card.AttributeModifiersPerLevel == null || card.AttributeModifiersPerLevel.Count == 0)
        {
            message = $"{card.DisplayName} 未配置 attributeModifiersPerLevel，用卡不产生加成";
            return false;
        }

        SaveData save = saveManager.Current;
        int current = save.GetAttributeBaseLevel(statType);
        int maxLevel = card.MaxLevel;
        int target = Mathf.Min(current + wantedLevels, maxLevel);
        if (target <= current)
        {
            message = $"{card.DisplayName}：{statType} 基础等级已达上限 {maxLevel} 级";
            return false;
        }

        save.SetAttributeBaseLevel(statType, target);
        appliedLevels = target - current;

        // 与技能卡同形：本次请求的张数全额消耗，超出上限的那几级不产生加成（见 docs/TODO 任务 1 待完成）。
        message = appliedLevels < wantedLevels
            ? $"{card.DisplayName}：{statType} 基础等级 +{appliedLevels}（累计 {target}/{maxLevel} 级，已达上限，多出的张数未产生加成）"
            : $"{card.DisplayName}：{statType} 基础等级 +{appliedLevels}（累计 {target}/{maxLevel} 级）";
        return true;
    }

    /// <summary>
    /// 调试：各消耗一张属性卡与技能卡并打印结果，用于背包 UI（TODO Fix-6）落地前自证用卡出口。
    /// 需要库存里至少各有一张卡（商城十连即可），未初始化时只会打印失败原因。
    /// </summary>
    [ContextMenu("Debug/Use One Upgrade Card")]
    private void DebugUseOneCard()
    {
        LogUseResult(UpgradeCardConstants.CardIds.AttrDamage, "属性卡");
        LogUseResult(UpgradeCardConstants.CardIds.SkillLightning, "技能卡");
    }

    /// <summary>调试：用一张指定卡并把结论写进 Console。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <param name="label">日志标签。</param>
    private void LogUseResult(string cardConfigId, string label)
    {
        bool ok = TryUseCard(cardConfigId, out string message);
        Debug.Log($"[UpgradeCardManager][Debug] {label} {cardConfigId} 库存 {GetCardCount(cardConfigId)} → {(ok ? "成功" : "失败")}：{message}");
    }

    /// <summary>从指定奖池随机抽取并发放升级卡（不计保底）。</summary>
    /// <param name="poolConfigId">奖池配置 ID。</param>
    /// <param name="drawCount">抽取次数。</param>
    /// <param name="source">奖励来源。</param>
    /// <param name="grants">发放结果列表。</param>
    /// <returns>至少发放一张卡时返回 <c>true</c>。</returns>
    /// <remarks>
    /// 保底计数只在带保底的重载里累加：商店宝箱、结算、签到等链路共用同一个
    /// <c>SaveData.gachaPityCounter</c>，若每条链路都计数，玩家会从商店白蹭抽奖保底。
    /// </remarks>
    public bool TryGrantFromPool(
        string poolConfigId,
        int drawCount,
        UpgradeCardRewardSource source,
        out List<UpgradeCardGrantEntry> grants) =>
        TryGrantFromPool(poolConfigId, drawCount, source, 0, UpgradeRarity.Common, out grants);

    /// <summary>从指定奖池随机抽取并发放升级卡，带「累计 N 抽必出某稀有度及以上」保底。</summary>
    /// <param name="poolConfigId">奖池配置 ID。</param>
    /// <param name="drawCount">抽取次数。</param>
    /// <param name="source">奖励来源。</param>
    /// <param name="pityThreshold">保底阈值（累计多少抽必出）；&lt;= 0 表示关闭保底、不读写计数。</param>
    /// <param name="pityMinRarity">保底必出的最低稀有度。</param>
    /// <param name="grants">发放结果列表。</param>
    /// <returns>至少发放一张卡时返回 <c>true</c>。</returns>
    public bool TryGrantFromPool(
        string poolConfigId,
        int drawCount,
        UpgradeCardRewardSource source,
        int pityThreshold,
        UpgradeRarity pityMinRarity,
        out List<UpgradeCardGrantEntry> grants)
    {
        grants = new List<UpgradeCardGrantEntry>(drawCount);

        if (!isInitialized || saveManager?.Current == null || string.IsNullOrWhiteSpace(poolConfigId) || drawCount <= 0)
        {
            return false;
        }

        if (!TryResolvePool(poolConfigId, out UpgradeCardRewardPoolSO pool))
        {
            Debug.LogWarning($"[UpgradeCardManager] 未找到奖励池: {poolConfigId}");
            return false;
        }

        bool pityEnabled = pityThreshold > 0;
        int pity = pityEnabled ? Mathf.Max(0, saveManager.Current.gachaPityCounter) : 0;
        bool pityChanged = false;

        for (int i = 0; i < drawCount; i++)
        {
            bool forcePity = pityEnabled && pity + 1 >= pityThreshold;
            if (!TryDrawCard(pool, forcePity ? pityMinRarity : UpgradeRarity.Common, out UpgradeCardSO card))
            {
                // 保底那一抽池里没有够格的条目时退回普通抽取，别让整次领取空转。
                if (!forcePity || !TryDrawCard(pool, UpgradeRarity.Common, out card))
                {
                    continue;
                }

                Debug.LogWarning(
                    $"[UpgradeCardManager] 奖池 {poolConfigId} 没有稀有度 >= {pityMinRarity} 的条目，保底这抽退回普通抽取。" +
                    "请给该池补一张够稀有度的卡，否则保底形同虚设。");
            }

            string resolvedId = ResolveCardConfigId(card);
            if (string.IsNullOrWhiteSpace(resolvedId))
            {
                continue;
            }

            if (!TryAddCard(resolvedId, 1))
            {
                continue;
            }

            grants.Add(new UpgradeCardGrantEntry(resolvedId, GetDisplayName(resolvedId, card), 1));

            if (pityEnabled)
            {
                int previousPity = pity;
                pity = card.Rarity >= pityMinRarity ? 0 : pity + 1;
                pityChanged |= pity != previousPity;
            }
        }

        if (grants.Count == 0)
        {
            return false;
        }

        if (pityEnabled && pityChanged)
        {
            saveManager.Current.gachaPityCounter = pity;
        }

        saveManager.SaveImmediate();
        GameEvents.RaiseUpgradeCardGranted(this, new UpgradeCardGrantedEventArgs(source, grants));

        if (configManager != null && configManager.ShouldLog())
        {
            Debug.Log($"[UpgradeCardManager] 发放升级卡 source={source} pool={poolConfigId} count={grants.Count}" +
                      (pityEnabled ? $" pity={pity}/{pityThreshold}" : string.Empty));
        }

        return true;
    }

    /// <summary>幸运抽奖保底计数：累计多少抽没出保底稀有度及以上的卡。只对带保底的发放链路有意义。</summary>
    public int GachaPityCounter =>
        saveManager?.Current != null ? Mathf.Max(0, saveManager.Current.gachaPityCounter) : 0;

    /// <summary>获取所有升级卡配置。</summary>
    /// <returns>升级卡配置列表。</returns>
    public IReadOnlyList<UpgradeCardSO> GetAllUpgradeCards()
    {
        if (configManager?.Database?.UpgradeCards != null && configManager.Database.UpgradeCards.Count > 0)
        {
            return configManager.Database.UpgradeCards;
        }

        UpgradeCardSO[] loaded = Resources.LoadAll<UpgradeCardSO>("Config/UpgradeCard");
        return loaded != null && loaded.Length > 0 ? loaded : System.Array.Empty<UpgradeCardSO>();
    }

    /// <summary>获取指定奖池的爆率预览条目（含通用卡展开）。</summary>
    /// <param name="poolConfigId">奖池配置 ID。</param>
    /// <returns>按权重降序排列的预览条目列表。</returns>
    public IReadOnlyList<UpgradeCardPoolPreviewEntry> GetPoolPreviewEntries(string poolConfigId)
    {
        var result = new List<UpgradeCardPoolPreviewEntry>(16);
        if (!TryResolvePool(poolConfigId, out UpgradeCardRewardPoolSO pool))
        {
            return result;
        }

        var weightByCardId = new Dictionary<string, int>(16);
        AccumulateExpandedPoolWeights(pool, weightByCardId);

        int totalWeight = 0;
        foreach (KeyValuePair<string, int> pair in weightByCardId)
        {
            totalWeight += pair.Value;
        }

        if (totalWeight <= 0)
        {
            return result;
        }

        foreach (KeyValuePair<string, int> pair in weightByCardId)
        {
            if (pair.Value <= 0)
            {
                continue;
            }

            TryResolveCard(pair.Key, out UpgradeCardSO card);
            float rate = pair.Value * 100f / totalWeight;
            result.Add(new UpgradeCardPoolPreviewEntry(pair.Key, card, pair.Value, rate));
        }

        result.Sort((a, b) =>
        {
            int weightCompare = b.Weight.CompareTo(a.Weight);
            return weightCompare != 0
                ? weightCompare
                : string.Compare(a.CardConfigId, b.CardConfigId, StringComparison.Ordinal);
        });

        return result;
    }

    /// <summary>解析指定 ID 的升级卡配置。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <param name="card">解析到的升级卡配置。</param>
    /// <returns>解析成功返回 <c>true</c>。</returns>
    public bool TryResolveCard(string cardConfigId, out UpgradeCardSO card)
    {
        card = null;
        if (configManager == null || string.IsNullOrWhiteSpace(cardConfigId))
        {
            return false;
        }

        return configManager.TryGetUpgradeCard(cardConfigId, out card);
    }

    /// <summary>解析指定 ID 的升级卡奖励池。</summary>
    /// <param name="poolConfigId">奖池配置 ID。</param>
    /// <param name="pool">解析到的奖池配置。</param>
    /// <returns>解析成功返回 <c>true</c>。</returns>
    /// <remarks>
    /// 对外的只读用途只有一个：各发放来源在 <c>Initialize</c> 里自检自己配的奖池 ID 到底存不存在
    /// （<see cref="MetaRewardService"/> 用得上），免得配错之后要等玩家点「领取」才发现什么都不发。
    /// </remarks>
    public bool TryResolvePool(string poolConfigId, out UpgradeCardRewardPoolSO pool)
    {
        pool = null;
        // 字段被清空时（Inspector 里手工删掉奖池 ID）会带着空串进来，Resources 那条分支
        // 直接在 null 上调 Replace 会 NRE，所以先挡掉。
        if (string.IsNullOrWhiteSpace(poolConfigId))
        {
            return false;
        }

        if (configManager == null)
        {
            pool = Resources.Load<UpgradeCardRewardPoolSO>($"Config/UpgradeCard/Pools/{poolConfigId.Replace('.', '_')}");
            return pool != null;
        }

        return configManager.TryGetUpgradeCardRewardPool(poolConfigId, out pool);
    }

    /// <summary>从奖池按权重随机抽取一张升级卡（不做稀有度过滤）。</summary>
    /// <param name="pool">奖池配置。</param>
    /// <param name="card">抽中的升级卡。</param>
    /// <returns>抽取成功返回 <c>true</c>。</returns>
    /// <remarks>
    /// 权重取 <see cref="UpgradeCardPoolEntryConfig.EffectiveWeight"/>（基础权重 × 条目覆写 × 稀有度乘数），
    /// 与 <see cref="GetPoolPreviewEntries"/> 同源；改成各自乘一次就会让玩家看到的爆率与真实爆率分叉。
    /// </remarks>
    private bool TryDrawCard(UpgradeCardRewardPoolSO pool, out UpgradeCardSO card) =>
        TryDrawCard(pool, UpgradeRarity.Common, out card);

    /// <summary>从奖池按权重随机抽取一张稀有度达标的升级卡。</summary>
    /// <param name="pool">奖池配置。</param>
    /// <param name="minRarity">稀有度下限；<see cref="UpgradeRarity.Common"/> 等于不过滤。</param>
    /// <param name="card">抽中的升级卡。</param>
    /// <returns>抽取成功返回 <c>true</c>；池里没有达标条目时返回 <c>false</c>。</returns>
    /// <remarks>
    /// 过滤只筛掉不够格的条目，权重仍取 <see cref="UpgradeCardPoolEntryConfig.EffectiveWeight"/>，
    /// 所以保底抽内部各卡的相对爆率与普通抽一致，不会另开一套概率。
    /// </remarks>
    private static bool TryDrawCard(UpgradeCardRewardPoolSO pool, UpgradeRarity minRarity, out UpgradeCardSO card)
    {
        card = null;
        if (pool?.Entries == null || pool.Entries.Count == 0)
        {
            return false;
        }

        int totalWeight = 0;
        for (int i = 0; i < pool.Entries.Count; i++)
        {
            UpgradeCardPoolEntryConfig entry = pool.Entries[i];
            if (entry?.Card != null && entry.Card.Rarity >= minRarity)
            {
                totalWeight += entry.EffectiveWeight;
            }
        }

        if (totalWeight <= 0)
        {
            return false;
        }

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;
        for (int i = 0; i < pool.Entries.Count; i++)
        {
            UpgradeCardPoolEntryConfig entry = pool.Entries[i];
            // 过滤条件必须与上面求 totalWeight 时逐字一致，否则 roll 落在筛选后的区间、
            // cumulative 却按全量累加，会抽错卡甚至走到末尾返回 false。
            if (entry?.Card == null || entry.Card.Rarity < minRarity)
            {
                continue;
            }

            cumulative += entry.EffectiveWeight;
            if (roll < cumulative)
            {
                card = entry.Card;
                return true;
            }
        }

        return false;
    }

    /// <summary>将抽中的卡片解析为实际入库的配置 ID（通用卡随机展开）。</summary>
    /// <param name="card">抽中的升级卡。</param>
    /// <returns>实际入库的配置 ID。</returns>
    private string ResolveCardConfigId(UpgradeCardSO card)
    {
        if (card == null)
        {
            return string.Empty;
        }

        switch (card.Category)
        {
            case UpgradeCardCategory.GenericSkill:
                return ResolveGenericSkillCardId();

            case UpgradeCardCategory.GenericAttribute:
                return ResolveGenericAttributeCardId();

            default:
                return card.ConfigId;
        }
    }

    /// <summary>随机解析通用技能卡为具体技能升级卡 ID。</summary>
    /// <returns>技能升级卡配置 ID。</returns>
    private string ResolveGenericSkillCardId()
    {
        int index = Random.Range(0, UpgradeCardConstants.AllSkillConfigIds.Length);
        string skillId = UpgradeCardConstants.AllSkillConfigIds[index];
        return UpgradeCardConstants.GetSkillCardConfigId(skillId);
    }

    /// <summary>随机解析通用属性卡为具体属性升级卡 ID。</summary>
    /// <returns>属性升级卡配置 ID。</returns>
    private string ResolveGenericAttributeCardId()
    {
        int index = Random.Range(0, UpgradeCardConstants.CoreAttributeStats.Length);
        StatType stat = UpgradeCardConstants.CoreAttributeStats[index];
        return UpgradeCardConstants.GetAttributeConfigId(stat);
    }

    /// <summary>获取发放卡片的展示名称。</summary>
    /// <param name="resolvedId">解析后的配置 ID。</param>
    /// <param name="drawnCard">原始抽中的卡片。</param>
    /// <returns>展示名称。</returns>
    private string GetDisplayName(string resolvedId, UpgradeCardSO drawnCard)
    {
        if (TryResolveCard(resolvedId, out UpgradeCardSO resolved))
        {
            return resolved.DisplayName;
        }

        return drawnCard != null ? drawnCard.DisplayName : resolvedId;
    }

    /// <summary>累加奖池中各卡片（含通用卡展开）的有效权重。</summary>
    /// <param name="pool">奖池配置。</param>
    /// <param name="weightByCardId">卡片 ID 到权重的映射。</param>
    /// <remarks>
    /// 通用卡条目按 <b>通用卡自身</b>的 <see cref="UpgradeCardPoolEntryConfig.EffectiveWeight"/>
    /// 均分给具体卡，不再按目标卡的稀有度二次打折——抽取时也是先按条目权重抽中通用卡、再等概率展开，
    /// 乘两遍会让预览比真实爆率更低估通用卡。
    /// </remarks>
    private static void AccumulateExpandedPoolWeights(
        UpgradeCardRewardPoolSO pool,
        Dictionary<string, int> weightByCardId)
    {
        if (pool?.Entries == null)
        {
            return;
        }

        for (int i = 0; i < pool.Entries.Count; i++)
        {
            UpgradeCardPoolEntryConfig entry = pool.Entries[i];
            UpgradeCardSO card = entry?.Card;
            if (card == null || entry.EffectiveWeight <= 0)
            {
                continue;
            }

            switch (card.Category)
            {
                case UpgradeCardCategory.GenericSkill:
                    DistributeWeight(
                        weightByCardId,
                        BuildSkillCardIds(),
                        entry.EffectiveWeight);
                    break;

                case UpgradeCardCategory.GenericAttribute:
                    DistributeWeight(
                        weightByCardId,
                        BuildAttributeCardIds(),
                        entry.EffectiveWeight);
                    break;

                default:
                    AddWeight(weightByCardId, card.ConfigId, entry.EffectiveWeight);
                    break;
            }
        }
    }

    /// <summary>向权重映射中累加指定卡片的权重。</summary>
    /// <param name="weightByCardId">卡片 ID 到权重的映射。</param>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <param name="weight">累加权重。</param>
    private static void AddWeight(Dictionary<string, int> weightByCardId, string cardConfigId, int weight)
    {
        if (string.IsNullOrWhiteSpace(cardConfigId) || weight <= 0)
        {
            return;
        }

        weightByCardId.TryGetValue(cardConfigId, out int current);
        weightByCardId[cardConfigId] = current + weight;
    }

    /// <summary>将总权重均分到多个卡片 ID 并累加到映射中。</summary>
    /// <param name="weightByCardId">卡片 ID 到权重的映射。</param>
    /// <param name="cardConfigIds">目标卡片 ID 数组。</param>
    /// <param name="totalWeight">待分配的总权重。</param>
    private static void DistributeWeight(Dictionary<string, int> weightByCardId, string[] cardConfigIds, int totalWeight)
    {
        if (cardConfigIds == null || cardConfigIds.Length == 0 || totalWeight <= 0)
        {
            return;
        }

        int baseShare = totalWeight / cardConfigIds.Length;
        int remainder = totalWeight % cardConfigIds.Length;
        for (int i = 0; i < cardConfigIds.Length; i++)
        {
            int share = baseShare + (i < remainder ? 1 : 0);
            AddWeight(weightByCardId, cardConfigIds[i], share);
        }
    }

    /// <summary>构建所有技能升级卡配置 ID 数组。</summary>
    /// <returns>技能升级卡 ID 数组。</returns>
    private static string[] BuildSkillCardIds()
    {
        var ids = new string[UpgradeCardConstants.AllSkillConfigIds.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = UpgradeCardConstants.GetSkillCardConfigId(UpgradeCardConstants.AllSkillConfigIds[i]);
        }

        return ids;
    }

    /// <summary>构建所有属性升级卡配置 ID 数组。</summary>
    /// <returns>属性升级卡 ID 数组。</returns>
    private static string[] BuildAttributeCardIds()
    {
        var ids = new string[UpgradeCardConstants.CoreAttributeStats.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = UpgradeCardConstants.GetAttributeConfigId(UpgradeCardConstants.CoreAttributeStats[i]);
        }

        return ids;
    }
}
