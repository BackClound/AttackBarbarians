#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 生成全部升级卡、奖励池，并写入 ConfigDatabase；同时更新商店宝箱与七日签到奖励引用、绑定图标（Fix-4）。
/// </summary>
public static class UpgradeCardConfigBootstrapMenu
{
    private const string CardFolder = "Assets/Resources/Config/UpgradeCard";
    private const string PoolFolder = CardFolder + "/Pools";
    private const string DatabasePath = "Assets/Resources/Config/ConfigDatabase.asset";
    private const string ShopFolder = "Assets/Resources/Config/Shop";
    private const string DailyFolder = "Assets/Resources/Config/DailyReward";
    /// <summary>属性卡累计等级上限的默认值，与 <c>SkillDataSO.maxLevel</c> / <c>TalentDataSO.maxLevel</c> 同量级。</summary>
    private const int DefaultAttributeCardMaxLevel = 10;

    /// <summary>菜单：创建全部升级卡、奖池并更新商店/签到引用。</summary>
    [MenuItem("Attack Barbarians/Upgrade Card/Create All Upgrade Cards & Reward Pools")]
    public static void CreateAllUpgradeCardAssets()
    {
        Directory.CreateDirectory(CardFolder);
        Directory.CreateDirectory(PoolFolder);

        var cards = CreateAllCards();
        var pools = CreateAllPools(cards);

        RegisterInDatabase(cards, pools);
        UpdateShopCrates();
        UpdateDailyRewards();

        // Fix-4：补/绑 13 张卡与 8 个奖池的 icon。已有 PNG 不覆盖，Figma 真图同名覆盖后
        // 单独跑 Generate & Bind 菜单即可，这里只补缺失的。
        UpgradeCardIconAssetMenu.BindIcons(false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log(
            "[UpgradeCardConfigBootstrap] 已创建 13 张升级卡与 9 个奖励池。" +
            "请在 GameSystems 确认 UpgradeCardManager、MetaRewardService 已挂载。");
    }

    private static Dictionary<string, UpgradeCardSO> CreateAllCards()
    {
        var cards = new Dictionary<string, UpgradeCardSO>();

        cards[UpgradeCardConstants.CardIds.SkillShoot] = CreateSkillCard(
            UpgradeCardConstants.CardIds.SkillShoot, "射击技能卡", GameConstants.ConfigIds.SkillShoot);
        cards[UpgradeCardConstants.CardIds.SkillFireRain] = CreateSkillCard(
            UpgradeCardConstants.CardIds.SkillFireRain, "火雨技能卡", GameConstants.ConfigIds.SkillFireRain);
        cards[UpgradeCardConstants.CardIds.SkillIce] = CreateSkillCard(
            UpgradeCardConstants.CardIds.SkillIce, "冰冻技能卡", GameConstants.ConfigIds.SkillIce);
        cards[UpgradeCardConstants.CardIds.SkillLightning] = CreateSkillCard(
            UpgradeCardConstants.CardIds.SkillLightning, "闪电技能卡", GameConstants.ConfigIds.SkillLightning);
        cards[UpgradeCardConstants.CardIds.SkillThunder] = CreateSkillCard(
            UpgradeCardConstants.CardIds.SkillThunder, "雷鸣技能卡", GameConstants.ConfigIds.SkillThunder);
        cards[UpgradeCardConstants.CardIds.SkillWaterWave] = CreateSkillCard(
            UpgradeCardConstants.CardIds.SkillWaterWave, "水波技能卡", GameConstants.ConfigIds.SkillWaterWave);
        cards[UpgradeCardConstants.CardIds.SkillHeal] = CreateSkillCard(
            UpgradeCardConstants.CardIds.SkillHeal, "治疗技能卡", GameConstants.ConfigIds.SkillHeal);
        cards[UpgradeCardConstants.CardIds.SkillGeneric] = CreateGenericSkillCard();

        cards[UpgradeCardConstants.CardIds.AttrMaxHp] = CreateAttributeCard(
            UpgradeCardConstants.CardIds.AttrMaxHp, "生命属性卡", StatType.MaxHp);
        cards[UpgradeCardConstants.CardIds.AttrDamage] = CreateAttributeCard(
            UpgradeCardConstants.CardIds.AttrDamage, "攻击属性卡", StatType.Damage);
        cards[UpgradeCardConstants.CardIds.AttrMoveSpeed] = CreateAttributeCard(
            UpgradeCardConstants.CardIds.AttrMoveSpeed, "移速属性卡", StatType.MoveSpeed);
        cards[UpgradeCardConstants.CardIds.AttrAttackSpeed] = CreateAttributeCard(
            UpgradeCardConstants.CardIds.AttrAttackSpeed, "攻速属性卡", StatType.AttackSpeed);
        cards[UpgradeCardConstants.CardIds.AttrGeneric] = CreateGenericAttributeCard();

        return cards;
    }

    private static Dictionary<string, UpgradeCardRewardPoolSO> CreateAllPools(Dictionary<string, UpgradeCardSO> cards)
    {
        var pools = new Dictionary<string, UpgradeCardRewardPoolSO>();

        pools[UpgradeCardConstants.PoolIds.ShopCrateCommon] = CreatePool(
            UpgradeCardConstants.PoolIds.ShopCrateCommon,
            "普通补给箱奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.AttrMaxHp], 150),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 150),
                (cards[UpgradeCardConstants.CardIds.AttrMoveSpeed], 120),
                (cards[UpgradeCardConstants.CardIds.AttrAttackSpeed], 120),
                (cards[UpgradeCardConstants.CardIds.SkillShoot], 90),
                (cards[UpgradeCardConstants.CardIds.SkillLightning], 70),
                (cards[UpgradeCardConstants.CardIds.AttrGeneric], 50),
                (cards[UpgradeCardConstants.CardIds.SkillGeneric], 50)));

        pools[UpgradeCardConstants.PoolIds.ShopCratePremium] = CreatePool(
            UpgradeCardConstants.PoolIds.ShopCratePremium,
            "高级补给箱奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.SkillFireRain], 110),
                (cards[UpgradeCardConstants.CardIds.SkillIce], 105),
                (cards[UpgradeCardConstants.CardIds.SkillThunder], 100),
                (cards[UpgradeCardConstants.CardIds.SkillWaterWave], 95),
                (cards[UpgradeCardConstants.CardIds.SkillHeal], 90),
                (cards[UpgradeCardConstants.CardIds.SkillLightning], 75),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 55),
                (cards[UpgradeCardConstants.CardIds.AttrMaxHp], 50),
                (cards[UpgradeCardConstants.CardIds.SkillGeneric], 45),
                (cards[UpgradeCardConstants.CardIds.AttrGeneric], 40)));

        pools[UpgradeCardConstants.PoolIds.OfflineReward] = CreatePool(
            UpgradeCardConstants.PoolIds.OfflineReward,
            "离线收益奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.AttrMaxHp], 100),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 100),
                (cards[UpgradeCardConstants.CardIds.AttrMoveSpeed], 80),
                (cards[UpgradeCardConstants.CardIds.AttrAttackSpeed], 80),
                (cards[UpgradeCardConstants.CardIds.AttrGeneric], 50)));

        pools[UpgradeCardConstants.PoolIds.OnlineReward] = CreatePool(
            UpgradeCardConstants.PoolIds.OnlineReward,
            "在线奖励奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.SkillShoot], 80),
                (cards[UpgradeCardConstants.CardIds.SkillLightning], 70),
                (cards[UpgradeCardConstants.CardIds.SkillHeal], 60),
                (cards[UpgradeCardConstants.CardIds.SkillGeneric], 50),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 90)));

        pools[UpgradeCardConstants.PoolIds.Lottery] = CreatePool(
            UpgradeCardConstants.PoolIds.Lottery,
            "幸运抽奖奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.SkillFireRain], 50),
                (cards[UpgradeCardConstants.CardIds.SkillIce], 50),
                (cards[UpgradeCardConstants.CardIds.SkillThunder], 50),
                (cards[UpgradeCardConstants.CardIds.SkillWaterWave], 50),
                (cards[UpgradeCardConstants.CardIds.SkillGeneric], 80),
                (cards[UpgradeCardConstants.CardIds.AttrGeneric], 80),
                (cards[UpgradeCardConstants.CardIds.AttrMaxHp], 70),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 70)));

        pools[UpgradeCardConstants.PoolIds.DailyReward] = CreatePool(
            UpgradeCardConstants.PoolIds.DailyReward,
            "七日签到奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.AttrMaxHp], 100),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 100),
                (cards[UpgradeCardConstants.CardIds.SkillShoot], 80),
                (cards[UpgradeCardConstants.CardIds.SkillLightning], 70),
                (cards[UpgradeCardConstants.CardIds.SkillGeneric], 40)));

        pools[UpgradeCardConstants.PoolIds.RunSettlement] = CreatePool(
            UpgradeCardConstants.PoolIds.RunSettlement,
            "战斗结算奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.AttrMaxHp], 90),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 90),
                (cards[UpgradeCardConstants.CardIds.AttrMoveSpeed], 70),
                (cards[UpgradeCardConstants.CardIds.AttrAttackSpeed], 70),
                (cards[UpgradeCardConstants.CardIds.SkillShoot], 60),
                (cards[UpgradeCardConstants.CardIds.SkillLightning], 50)));

        pools[UpgradeCardConstants.PoolIds.StageReward] = CreatePool(
            UpgradeCardConstants.PoolIds.StageReward,
            "通关奖励奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.SkillFireRain], 60),
                (cards[UpgradeCardConstants.CardIds.SkillIce], 60),
                (cards[UpgradeCardConstants.CardIds.SkillThunder], 60),
                (cards[UpgradeCardConstants.CardIds.SkillHeal], 60),
                (cards[UpgradeCardConstants.CardIds.SkillGeneric], 70),
                (cards[UpgradeCardConstants.CardIds.AttrGeneric], 70)));

        pools[UpgradeCardConstants.PoolIds.Achievement] = CreatePool(
            UpgradeCardConstants.PoolIds.Achievement,
            "成就奖励奖池",
            1,
            Weighted(
                (cards[UpgradeCardConstants.CardIds.AttrMaxHp], 60),
                (cards[UpgradeCardConstants.CardIds.AttrDamage], 60),
                (cards[UpgradeCardConstants.CardIds.SkillShoot], 50),
                (cards[UpgradeCardConstants.CardIds.SkillLightning], 40),
                (cards[UpgradeCardConstants.CardIds.SkillGeneric], 30)));

        return pools;
    }

    /// <summary>创建指定技能的升级卡。</summary>
    /// <param name="configId">卡片 ID。</param>
    /// <param name="displayName">显示名。</param>
    /// <param name="skillConfigId">技能 ID。</param>
    private static UpgradeCardSO CreateSkillCard(string configId, string displayName, string skillConfigId)
    {
        return CreateCard(configId, displayName, UpgradeCardCategory.Skill, UpgradeRarity.Common, skillConfigId, StatType.None);
    }
    /// <summary>创建指定属性的升级卡。</summary>
    /// <param name="configId">卡片 ID。</param>
    /// <param name="displayName">显示名。</param>
    /// <param name="statType">属性类型。</param>

    private static UpgradeCardSO CreateAttributeCard(string configId, string displayName, StatType statType)
    {
        UpgradeCardSO card = CreateCard(
            configId, displayName, UpgradeCardCategory.Attribute, UpgradeRarity.Common, null, statType);
        WriteAttributeModifiersPerLevel(card, statType);
        return card;
    }

    /// <summary>
    /// 写入属性卡的每级属性修正（PercentAdd），运行时按 <see cref="SaveData.attributeBaseLevels"/>
    /// 的累计等级放大；数值与 <c>Assets/Resources/Config/Talent/</c> 的天赋每级加成同量级，仍待策划平衡。
    /// </summary>
    /// <param name="card">属性升级卡资产。</param>
    /// <param name="statType">目标属性类型。</param>
    private static void WriteAttributeModifiersPerLevel(UpgradeCardSO card, StatType statType)
    {
        SerializedObject so = new SerializedObject(card);
        SerializedProperty list = so.FindProperty("attributeModifiersPerLevel");
        if (list == null)
        {
            Debug.LogError("[UpgradeCardConfigBootstrap] UpgradeCardSO 缺少 attributeModifiersPerLevel 字段。");
            return;
        }

        list.ClearArray();
        float perLevelValue = GetAttributeBonusPerLevel(statType);
        bool statTypeBySerialized = true;
        bool modifierTypeBySerialized = true;
        if (perLevelValue > 0f)
        {
            list.InsertArrayElementAtIndex(0);
            SerializedProperty modifier = list.GetArrayElementAtIndex(0);
            statTypeBySerialized = SetEnumByName(modifier.FindPropertyRelative("statType"), statType);
            modifierTypeBySerialized = SetEnumByName(modifier.FindPropertyRelative("modifierType"), ConfigModifierType.PercentAdd);
            modifier.FindPropertyRelative("value").floatValue = perLevelValue;
            modifier.FindPropertyRelative("order").intValue = 0;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        if (perLevelValue <= 0f)
        {
            EditorUtility.SetDirty(card);
            return;
        }

        // 数组元素要在 apply 之后再取：apply 可能重建这些可序列化对象的实例，apply 前拿到的引用会变悬空。
        IReadOnlyList<StatModifierConfig> modifiers = card.AttributeModifiersPerLevel;
        if (modifiers == null || modifiers.Count == 0 || modifiers[0] == null)
        {
            Debug.LogError($"[UpgradeCardConfigBootstrap] {card.ConfigId} 的 attributeModifiersPerLevel 未写入元素，属性卡加成会静默为 0。");
            return;
        }

        StatModifierConfig modifierInstance = modifiers[0];
        if (!statTypeBySerialized)
        {
            SetEnumFieldDirect(modifierInstance, "statType", statType);
        }

        if (!modifierTypeBySerialized)
        {
            SetEnumFieldDirect(modifierInstance, "modifierType", ConfigModifierType.PercentAdd);
        }

        VerifyEnumField(modifierInstance, "statType", statType, card.ConfigId);
        VerifyEnumField(modifierInstance, "modifierType", ConfigModifierType.PercentAdd, card.ConfigId);
        EditorUtility.SetDirty(card);
    }

    /// <summary>属性卡每 1 级的百分比加成（0.02 = +2% 基础值）。</summary>
    /// <param name="statType">目标属性类型。</param>
    private static float GetAttributeBonusPerLevel(StatType statType)
    {
        switch (statType)
        {
            case StatType.MaxHp: return 0.03f;
            case StatType.Damage: return 0.02f;
            case StatType.MoveSpeed: return 0.01f;
            case StatType.AttackSpeed: return 0.01f;
            default: return 0f;
        }
    }

    /// <summary>
    /// 按枚举成员名写入枚举字段。
    /// <c>SerializedProperty.enumValueIndex</c> 取的是声明序号，<see cref="StatType"/> 这类带显式数值
    /// （<c>Damage = 10</c>，但声明序号是 5）的枚举用 <c>(int)value</c> 会写成别的成员，故统一按名字定位。
    /// </summary>
    /// <param name="property">目标枚举序列化字段。</param>
    /// <param name="value">期望写入的枚举成员。</param>
    /// <returns>已写入返回 <c>true</c>；名字对不上返回 <c>false</c>，调用方需改走 <see cref="SetEnumFieldDirect"/>。</returns>
    /// <remarks>
    /// <b>坑（2026-12-29 同日第七轮定性）</b>：<c>enumDisplayNames</c> 给的是 Inspector 下拉用的
    /// <b>人性化名字</b>，不是成员名：Unity 6 会把 PascalCase 拆词 —— <c>MaxHp</c> 显示成 <c>"Max Hp"</c>、
    /// <c>PercentAdd</c> 显示成 <c>"Percent Add"</c>。所以单词成员（<c>None</c> / <c>Damage</c> / <c>Flat</c>）
    /// 直接 <c>IndexOf(成员名)</c> 能蒙对，多词成员必定失配，且会成批地只漏掉多词那几个。
    /// 清单顺序与托管声明顺序逐位一致（本轮日志两侧对齐可证），故按托管序号定位，
    /// 再要求该序号上的名字去空格后与成员名同名，对不上才交给调用方走 <see cref="SetEnumFieldDirect"/>。
    /// 全仓 <c>enumDisplayNames</c> 只此一处在用，无同类待修。
    /// </remarks>
    private static bool SetEnumByName(SerializedProperty property, System.Enum value)
    {
        if (property == null || value == null)
        {
            return false;
        }

        string[] displayNames = property.enumDisplayNames;
        string[] managedNames = System.Enum.GetNames(value.GetType());
        string memberName = value.ToString();
        int index = System.Array.IndexOf(displayNames, memberName);
        if (index < 0)
        {
            int managedIndex = System.Array.IndexOf(managedNames, memberName);
            if (managedIndex >= 0 && managedIndex < displayNames.Length &&
                string.Equals(NormalizeEnumName(displayNames[managedIndex]), NormalizeEnumName(memberName),
                    System.StringComparison.OrdinalIgnoreCase))
            {
                index = managedIndex;
            }
        }

        if (index < 0 || index >= displayNames.Length)
        {
            Debug.LogError(
                $"[UpgradeCardConfigBootstrap] 序列化清单里定位不到枚举成员 {value.GetType().Name}.{memberName}，" +
                $"字段 {property.name} 未走 SerializedObject 写入，改按底层数值回写。" +
                $"（原生 [{string.Join(", ", displayNames)}] / 托管 [{string.Join(", ", managedNames)}]）");
            return false;
        }

        property.enumValueIndex = index;
        return true;
    }

    /// <summary>去掉空格以便把人性化名字（<c>"Max Hp"</c>）与成员名（<c>"MaxHp"</c>）对起来。</summary>
    /// <param name="name">原始名字。</param>
    /// <returns>去掉所有空格后的名字。</returns>
    private static string NormalizeEnumName(string name) => name == null ? string.Empty : name.Replace(" ", string.Empty);

    /// <summary>
    /// 用反射把枚举成员写进实例字段：绕开 <c>enumValueIndex</c> 的序号语义，落的是底层数值。
    /// </summary>
    /// <param name="target">持有该字段的对象（ScriptableObject 或其可序列化子对象）。</param>
    /// <param name="fieldName">序列化字段名，需与 <c>[SerializeField]</c> 逐字一致。</param>
    /// <param name="value">期望写入的枚举成员。</param>
    /// <returns>写入成功返回 <c>true</c>。</returns>
    /// <remarks>
    /// <b>必须在 <c>so.ApplyModifiedProperties*</c> 之后调用</b>：pending 的 SerializedObject 里存的是旧值，
    /// 先反射后 apply 会被 apply 覆盖回去。调用点都遵循这个顺序。
    /// </remarks>
    private static bool SetEnumFieldDirect(object target, string fieldName, System.Enum value)
    {
        if (target == null || string.IsNullOrEmpty(fieldName) || value == null)
        {
            return false;
        }

        System.Reflection.FieldInfo field = target.GetType().GetField(
            fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
                       System.Reflection.BindingFlags.Public);
        if (field == null || !field.FieldType.IsEnum)
        {
            Debug.LogError($"[UpgradeCardConfigBootstrap] {target.GetType().Name} 上找不到枚举字段 {fieldName}，值 {value} 未写入。");
            return false;
        }

        field.SetValue(target, value);
        return true;
    }

    /// <summary>回读校验枚举字段是否真落地，不符就点名资产与期望值（不靠日志级别之外的线索）。</summary>
    /// <param name="target">持有该字段的对象。</param>
    /// <param name="fieldName">字段名。</param>
    /// <param name="expected">期望值。</param>
    /// <param name="assetLabel">资产标识，用于定位。</param>
    private static void VerifyEnumField(object target, string fieldName, System.Enum expected, string assetLabel)
    {
        if (target == null || expected == null)
        {
            return;
        }

        System.Reflection.FieldInfo field = target.GetType().GetField(
            fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
                       System.Reflection.BindingFlags.Public);
        if (field == null)
        {
            Debug.LogError($"[UpgradeCardConfigBootstrap] {assetLabel} 缺少字段 {fieldName}，无法回读校验。");
            return;
        }

        object actual = field.GetValue(target);
        if (!Equals(actual, expected))
        {
            Debug.LogError(
                $"[UpgradeCardConfigBootstrap] {assetLabel} 的 {fieldName} 回读为 {actual}，期望 {expected}。" +
                $"该资产需人工修正，或重启编辑器后重跑本菜单（原生枚举元数据疑似过期）。");
        }
    }

    /// <summary>创建通用技能升级卡。</summary>
    private static UpgradeCardSO CreateGenericSkillCard()
    {
        return CreateCard(
            UpgradeCardConstants.CardIds.SkillGeneric,
            "通用技能升级卡",
            UpgradeCardCategory.GenericSkill,
            UpgradeRarity.Rare,
            null,
            StatType.None,
            "随机获得一张技能升级卡");
    }

    /// <summary>创建通用属性升级卡。</summary>
    private static UpgradeCardSO CreateGenericAttributeCard()
    {
        return CreateCard(
            UpgradeCardConstants.CardIds.AttrGeneric,
            "通用属性升级卡",
            UpgradeCardCategory.GenericAttribute,
            UpgradeRarity.Rare,
            null,
            StatType.None,
            "随机获得一张属性升级卡");
    }

    /// <summary>创建或更新 UpgradeCardSO。</summary>
    /// <param name="configId">卡片 ID。</param>
    /// <param name="displayName">显示名。</param>
    /// <param name="category">卡片类别。</param>
    /// <param name="rarity">稀有度。</param>
    /// <param name="skillConfigId">技能 ID。</param>
    /// <param name="statType">属性类型。</param>
    /// <param name="description">描述。</param>
    private static UpgradeCardSO CreateCard(
        string configId,
        string displayName,
        UpgradeCardCategory category,
        UpgradeRarity rarity,
        string skillConfigId,
        StatType statType,
        string description = null)
    {
        string safeName = configId.Replace('.', '_');
        string path = $"{CardFolder}/UpgradeCard_{safeName}.asset";

        UpgradeCardSO card = AssetDatabase.LoadAssetAtPath<UpgradeCardSO>(path);
        if (card == null)
        {
            card = ScriptableObject.CreateInstance<UpgradeCardSO>();
            AssetDatabase.CreateAsset(card, path);
        }

        SerializedObject so = new SerializedObject(card);
        so.FindProperty("configId").stringValue = configId;
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("category").enumValueIndex = (int)category;
        so.FindProperty("rarity").enumValueIndex = (int)rarity;
        so.FindProperty("levelsPerCard").intValue = 1;

        // maxLevel 是属性卡累计等级上限（技能卡走 SkillDataSO.MaxLevel，本字段对它无意义）。
        // 已有资产上策划手调过的值必须保住：只有没写过（读回来是字段初始值或 0）才落默认值，
        // 否则重跑本菜单会把 Inspector 上调过的上限抹回 10 —— 同 Fix-7 里 weightMultiplier 的坑。
        SerializedProperty maxLevel = so.FindProperty("maxLevel");
        if (maxLevel == null)
        {
            Debug.LogError("[UpgradeCardConfigBootstrap] UpgradeCardSO 缺少 maxLevel 字段，属性卡等级将无上限。");
        }
        else
        {
            maxLevel.intValue = maxLevel.intValue > 0 ? maxLevel.intValue : DefaultAttributeCardMaxLevel;
        }

        so.FindProperty("skillConfigId").stringValue = skillConfigId ?? string.Empty;
        bool targetStatBySerialized = SetEnumByName(so.FindProperty("targetStat"), statType);
        so.FindProperty("description").stringValue = description ?? $"{displayName}：提升对应成长 1 级";
        so.ApplyModifiedPropertiesWithoutUndo();
        if (!targetStatBySerialized)
        {
            SetEnumFieldDirect(card, "targetStat", statType);
        }

        VerifyEnumField(card, "targetStat", statType, configId);
        EditorUtility.SetDirty(card);
        return card;
    }

    /// <summary>创建或更新 UpgradeCardRewardPoolSO。</summary>
    /// <param name="configId">奖池 ID。</param>
    /// <param name="displayName">显示名。</param>
    /// <param name="drawCount">抽取数量。</param>
    /// <param name="entries">加权条目。</param>
    private static UpgradeCardRewardPoolSO CreatePool(
        string configId,
        string displayName,
        int drawCount,
        List<(UpgradeCardSO card, int weight)> entries)
    {
        string safeName = configId.Replace('.', '_');
        string path = $"{PoolFolder}/UpgradeCardPool_{safeName}.asset";

        UpgradeCardRewardPoolSO pool = AssetDatabase.LoadAssetAtPath<UpgradeCardRewardPoolSO>(path);
        if (pool == null)
        {
            pool = ScriptableObject.CreateInstance<UpgradeCardRewardPoolSO>();
            AssetDatabase.CreateAsset(pool, path);
        }

        SerializedObject so = new SerializedObject(pool);
        so.FindProperty("configId").stringValue = configId;
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("drawCount").intValue = drawCount;

        // weightMultiplier 是策划在奖池资产上手调的条目级覆写：ClearArray 会连它一起抹掉，
        // 而 InsertArrayElementAtIndex 追加到末尾时 Unity 会复制上一个元素，于是第 0 格的覆写会被
        // 粘到后面每一格。先按卡 ConfigId 存一份，重建时逐格回填，没配过的格写 1（不覆写）。
        Dictionary<string, float> keptMultipliers = CollectEntryMultipliers(pool);

        SerializedProperty entriesProp = so.FindProperty("entries");
        entriesProp.ClearArray();
        for (int i = 0; i < entries.Count; i++)
        {
            entriesProp.InsertArrayElementAtIndex(i);
            SerializedProperty entryProp = entriesProp.GetArrayElementAtIndex(i);
            SerializedProperty cardProp = entryProp.FindPropertyRelative("card");
            SerializedProperty weightProp = entryProp.FindPropertyRelative("weight");
            SerializedProperty multiplierProp = entryProp.FindPropertyRelative("weightMultiplier");
            if (cardProp == null || weightProp == null || multiplierProp == null)
            {
                Debug.LogError($"[UpgradeCardConfigBootstrap] {configId} 的 entries 缺少 card / weight / weightMultiplier " +
                               "字段，条目重建中断，请核对 UpgradeCardPoolEntryConfig。");
                break;
            }

            cardProp.objectReferenceValue = entries[i].card;
            weightProp.intValue = entries[i].weight;
            multiplierProp.floatValue = keptMultipliers.TryGetValue(GetCardKey(entries[i].card), out float kept)
                ? kept
                : 1f;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pool);
        return pool;
    }

    /// <summary>收集奖池现有条目的 <c>weightMultiplier</c>，供重建时保留手调覆写。</summary>
    /// <param name="pool">奖池资产（可能为刚创建的空资产）。</param>
    /// <returns>卡片键到覆写值的映射。</returns>
    private static Dictionary<string, float> CollectEntryMultipliers(UpgradeCardRewardPoolSO pool)
    {
        var multipliers = new Dictionary<string, float>(16);
        IReadOnlyList<UpgradeCardPoolEntryConfig> entries = pool?.Entries;
        for (int i = 0; entries != null && i < entries.Count; i++)
        {
            UpgradeCardPoolEntryConfig entry = entries[i];
            string key = GetCardKey(entry?.Card);
            if (entry == null || string.IsNullOrEmpty(key))
            {
                continue;
            }

            multipliers[key] = entry.RawWeightMultiplier;
        }

        return multipliers;
    }

    /// <summary>条目覆写的键：优先 configId，缺失时退回资产路径。</summary>
    /// <param name="card">升级卡资产，可为 null。</param>
    /// <returns>稳定的键；取不到时返回空字符串。</returns>
    private static string GetCardKey(UpgradeCardSO card)
    {
        if (card == null)
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(card.ConfigId) ? AssetDatabase.GetAssetPath(card) : card.ConfigId;
    }

    private static List<(UpgradeCardSO card, int weight)> Weighted(params (UpgradeCardSO card, int weight)[] entries)
    {
        return new List<(UpgradeCardSO, int)>(entries);
    }

    /// <summary>将全部卡片与奖池写入 ConfigDatabase。</summary>
    /// <param name="cards">卡片字典。</param>
    /// <param name="pools">奖池字典。</param>
    private static void RegisterInDatabase(
        Dictionary<string, UpgradeCardSO> cards,
        Dictionary<string, UpgradeCardRewardPoolSO> pools)
    {
        ConfigDatabaseSO database = AssetDatabase.LoadAssetAtPath<ConfigDatabaseSO>(DatabasePath);
        if (database == null)
        {
            Debug.LogWarning("[UpgradeCardConfigBootstrap] 未找到 ConfigDatabase，跳过注册。");
            return;
        }

        SerializedObject dbSo = new SerializedObject(database);
        ReplaceList(dbSo.FindProperty("upgradeCards"), cards.Values);
        ReplaceList(dbSo.FindProperty("upgradeCardRewardPools"), pools.Values);
        dbSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(database);
    }

    private static void ReplaceList<T>(SerializedProperty listProp, IEnumerable<T> values) where T : Object
    {
        if (listProp == null || values == null)
        {
            return;
        }

        listProp.ClearArray();
        int index = 0;
        foreach (T value in values)
        {
            if (value == null)
            {
                continue;
            }

            listProp.InsertArrayElementAtIndex(index);
            listProp.GetArrayElementAtIndex(index).objectReferenceValue = value;
            index++;
        }
    }

    /// <summary>更新商店补给箱商品的奖池与抽取次数引用。</summary>
    private static void UpdateShopCrates()
    {
        UpdateShopItem(
            GameConstants.ConfigIds.ShopCrateCommonSingle,
            UpgradeCardConstants.PoolIds.ShopCrateCommon,
            1);
        UpdateShopItem(
            GameConstants.ConfigIds.ShopCrateCommonTen,
            UpgradeCardConstants.PoolIds.ShopCrateCommon,
            10);
        UpdateShopItem(
            GameConstants.ConfigIds.ShopCratePremiumSingle,
            UpgradeCardConstants.PoolIds.ShopCratePremium,
            1);
        UpdateShopItem(
            GameConstants.ConfigIds.ShopCratePremiumTen,
            UpgradeCardConstants.PoolIds.ShopCratePremium,
            10);
        UpdateShopItem(
            GameConstants.ConfigIds.ShopAdCrateCommon,
            UpgradeCardConstants.PoolIds.ShopCrateCommon,
            1);
        UpdateShopItem(
            GameConstants.ConfigIds.ShopAdCratePremium,
            UpgradeCardConstants.PoolIds.ShopCratePremium,
            1);
    }

    /// <summary>
    /// 更新单个商店商品的奖池引用（<c>rewardConfigId</c>）与抽取次数（<c>drawCount</c>）。
    /// 只写这两个字段：<c>rewardAmount</c> 是货币数额，归 <c>Shop → Create Default Shop Assets</c> 管，
    /// 在这里写回去就又回到「把 800 金币当成 800 次抽取」的双语义。
    /// </summary>
    /// <param name="configId">商品 ID。</param>
    /// <param name="poolConfigId">奖池 ID。</param>
    /// <param name="drawCount">抽取次数。</param>
    private static void UpdateShopItem(string configId, string poolConfigId, int drawCount)
    {
        string safeName = configId.Replace('.', '_');
        string path = $"{ShopFolder}/ShopItem_{safeName}.asset";
        ShopItemSO item = AssetDatabase.LoadAssetAtPath<ShopItemSO>(path);
        if (item == null)
        {
            Debug.LogWarning($"[UpgradeCardConfigBootstrap] 未找到商品资产 {path}，奖池 {poolConfigId} 未写入。" +
                             "宝箱会因缺 rewardConfigId 而被 ShopManager.CanPurchase 拒绝购买，" +
                             "请先跑 Attack Barbarians → Shop → Create Default Shop Assets 建商品资产再重跑本菜单。");
            return;
        }

        SerializedObject so = new SerializedObject(item);
        SerializedProperty poolProp = so.FindProperty("rewardConfigId");
        SerializedProperty drawProp = so.FindProperty("drawCount");
        if (poolProp == null || drawProp == null)
        {
            Debug.LogError($"[UpgradeCardConfigBootstrap] {path} 缺少 rewardConfigId / drawCount 字段，未更新。");
            return;
        }

        poolProp.stringValue = poolConfigId;
        drawProp.intValue = drawCount;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);
    }

    /// <summary>更新七日签到条目的升级卡奖池引用。</summary>
    private static void UpdateDailyRewards()
    {
        for (int day = 1; day <= 7; day++)
        {
            string path = $"{DailyFolder}/DailyReward_day_{day}.asset";
            DailyRewardEntrySO entry = AssetDatabase.LoadAssetAtPath<DailyRewardEntrySO>(path);
            if (entry == null)
            {
                continue;
            }

            SerializedObject so = new SerializedObject(entry);
            so.FindProperty("upgradeCardPoolConfigId").stringValue = UpgradeCardConstants.PoolIds.DailyReward;
            so.FindProperty("upgradeCardDrawCount").intValue = day == 7 ? 2 : 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(entry);
        }
    }
}
#endif
