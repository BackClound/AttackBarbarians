using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Meta 升级卡配置资产：定义技能卡、属性卡及通用卡的种类、稀有度与目标。
/// </summary>
/// <remarks>
/// <para><b>路径：</b><c>Assets/Resources/Config/UpgradeCard/</c></para>
/// <para>
/// 属性卡的战力加成来自 <see cref="AttributeModifiersPerLevel"/>：
/// 用卡时按 <see cref="LevelsPerCard"/> 累加到 <c>SaveData.attributeBaseLevels</c>，
/// 战斗内由 <c>PlayerRuntimeStats</c> 按「每级修正 × 累计等级」折算成属性修正。
/// </para>
/// </remarks>
[CreateAssetMenu(fileName = "UpgradeCard", menuName = "Attack Barbarians/Config/Upgrade Card")]
public class UpgradeCardSO : ConfigDataBase
{
    [Header("Card")]
    [SerializeField] private UpgradeCardCategory category = UpgradeCardCategory.Skill;
    [SerializeField] [TextArea] private string description;
    [SerializeField] private UpgradeRarity rarity = UpgradeRarity.Common;
    [SerializeField] private int levelsPerCard = 1;

    [Header("Target — Skill")]
    [SerializeField] private string skillConfigId;

    [Header("Target — Attribute")]
    [SerializeField] private StatType targetStat = StatType.None;

    [Header("Attribute Growth")]
    [SerializeField] private List<StatModifierConfig> attributeModifiersPerLevel = new List<StatModifierConfig>(1);
    /// <summary>
    /// 属性卡累计等级上限（对应 <c>SaveData.attributeBaseLevels</c> 里该维度的顶）。
    /// 技能卡不用这个字段，技能等级上限在 <see cref="SkillDataSO.MaxLevel"/> 上。
    /// </summary>
    [SerializeField] private int maxLevel = 10;

    /// <summary>卡片种类。</summary>
    public UpgradeCardCategory Category => category;
    /// <summary>卡片描述文本。</summary>
    public string Description => description;
    /// <summary>稀有度。</summary>
    public UpgradeRarity Rarity => rarity;
    /// <summary>每张卡提供的升级等级数。</summary>
    public int LevelsPerCard => Mathf.Max(1, levelsPerCard);
    /// <summary>目标技能配置 ID（技能卡专用）。</summary>
    public string SkillConfigId => skillConfigId;
    /// <summary>目标属性类型（属性卡专用）。</summary>
    public StatType TargetStat => targetStat;
    /// <summary>
    /// 属性卡每 1 级对应的属性修正列表（属性卡专用），语义与
    /// <see cref="TalentDataSO.ModifiersPerLevel"/> 一致：运行时按累计等级线性放大。
    /// </summary>
    public IReadOnlyList<StatModifierConfig> AttributeModifiersPerLevel => attributeModifiersPerLevel;
    /// <summary>
    /// 属性卡累计等级上限，语义与 <see cref="TalentDataSO.MaxLevel"/> 一致（下限夹到 1）。
    /// 用卡端（<c>UpgradeCardManager.TryApplyAttributeCard</c>）与折算端
    /// （<c>PlayerRuntimeStats.ApplyAttributeBaseLevelsFromSave</c>）都以它为准。
    /// </summary>
    public int MaxLevel => Mathf.Max(1, maxLevel);

    /// <summary>收集升级卡配置校验错误。</summary>
    /// <param name="result">校验结果收集器。</param>
    public override void CollectValidationErrors(ConfigValidationResult result)
    {
        base.CollectValidationErrors(result);

        switch (category)
        {
            case UpgradeCardCategory.Skill:
                if (string.IsNullOrWhiteSpace(skillConfigId))
                {
                    result.AddError(name, "技能升级卡需配置 skillConfigId。");
                }

                break;

            case UpgradeCardCategory.Attribute:
                if (targetStat == StatType.None)
                {
                    result.AddError(name, "属性升级卡需配置 targetStat。");
                }

                // MaxLevel 会把 <=0 静默夹成 1，策划以为「填 0 等于关掉上限」其实变成「只许 1 级」。
                if (maxLevel < 1)
                {
                    result.AddError(name, "属性卡 maxLevel 不能小于 1（无上限请填一个大数，本字段没有「不限」语义）。");
                }

                if (attributeModifiersPerLevel == null || attributeModifiersPerLevel.Count == 0)
                {
                    result.AddWarning(name, "未配置 attributeModifiersPerLevel，用卡后无属性加成。");
                }
                else
                {
                    CollectAttributeModifierErrors(name, result);
                }

                break;
        }
    }

    /// <summary>
    /// 校验每级修正的落盘值：只查 <c>targetStat</c> 是不够的 —— 真正加属性的是修正条目里的
    /// <c>statType</c> / <c>modifierType</c>（<c>PlayerRuntimeStats.AppendAttributeCardModifiers</c> 原样搬这两个字段），
    /// 条目写成 <c>None</c> 时快照按属性名取值永远匹配不上，加成静默为 0 而卡片照样能用。
    /// </summary>
    private void CollectAttributeModifierErrors(string assetName, ConfigValidationResult result)
    {
        for (int i = 0; i < attributeModifiersPerLevel.Count; i++)
        {
            StatModifierConfig modifier = attributeModifiersPerLevel[i];
            if (modifier == null)
            {
                result.AddError(assetName, $"attributeModifiersPerLevel[{i}] 为空。");
                continue;
            }

            if (modifier.StatType == StatType.None || modifier.StatType != targetStat)
            {
                result.AddError(
                    assetName,
                    $"attributeModifiersPerLevel[{i}].statType 为 {modifier.StatType}，与 targetStat {targetStat} 不一致，用卡后该条加成不会作用到任何属性。");
            }

            // 四维属性卡的每级加成按百分比配（|value| < 1），写成 Flat 就变成 +0.03 点固定值，等于没加。
            if (modifier.ModifierType == ConfigModifierType.Flat && Mathf.Abs(modifier.Value) < 1f && modifier.Value != 0f)
            {
                result.AddWarning(
                    assetName,
                    $"attributeModifiersPerLevel[{i}] 是 Flat {modifier.Value}，绝对值小于 1 的固定值多半是百分比被写成了 Flat。");
            }
        }
    }
}
