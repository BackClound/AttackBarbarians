using UnityEngine;

/// <summary>
/// 升级卡使用成功事件负载：一次消耗对应的卡片、实际生效的等级增量与结果文案。
/// </summary>
/// <remarks>
/// 由 <c>UpgradeCardManager.TryUseCard</c> 在扣卡并写入养成等级后发布，
/// 供背包 / 养成 UI 刷新库存与提示（TODO Fix-6 的升级卡背包）。
/// </remarks>
public readonly struct UpgradeCardUsedEventArgs
{
    /// <summary>消耗的卡片配置 ID。</summary>
    public string CardConfigId { get; }
    /// <summary>卡片展示名称。</summary>
    public string DisplayName { get; }
    /// <summary>消耗的卡片张数。</summary>
    public int Count { get; }
    /// <summary>实际生效的等级增量（技能卡受技能 maxLevel 上限截断后可能小于预期）。</summary>
    public int AppliedLevels { get; }
    /// <summary>结果描述文案，例：<c>射击技能 Lv.3 → Lv.4</c>。</summary>
    public string EffectDescription { get; }

    /// <summary>创建升级卡使用事件负载。</summary>
    /// <param name="cardConfigId">卡片配置 ID。</param>
    /// <param name="displayName">展示名称。</param>
    /// <param name="count">消耗张数。</param>
    /// <param name="appliedLevels">实际生效的等级增量。</param>
    /// <param name="effectDescription">结果描述文案。</param>
    public UpgradeCardUsedEventArgs(
        string cardConfigId,
        string displayName,
        int count,
        int appliedLevels,
        string effectDescription)
    {
        CardConfigId = cardConfigId ?? string.Empty;
        DisplayName = displayName ?? string.Empty;
        Count = Mathf.Max(0, count);
        AppliedLevels = Mathf.Max(0, appliedLevels);
        EffectDescription = effectDescription ?? string.Empty;
    }
}
