using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 升级卡奖励池：按权重随机抽取升级卡。
/// </summary>
/// <remarks>
/// <para><b>路径：</b><c>Assets/Resources/Config/UpgradeCard/Pools/</c></para>
/// </remarks>
[CreateAssetMenu(fileName = "UpgradeCardRewardPool", menuName = "Attack Barbarians/Config/Upgrade Card Reward Pool")]
public class UpgradeCardRewardPoolSO : ConfigDataBase
{
    [Header("Pool")]
    [SerializeField] private int drawCount = 1;
    [SerializeField] private List<UpgradeCardPoolEntryConfig> entries = new List<UpgradeCardPoolEntryConfig>(16);

    /// <summary>每次抽取的卡片数量。</summary>
    public int DrawCount => Mathf.Max(1, drawCount);
    /// <summary>奖池条目列表。</summary>
    public IReadOnlyList<UpgradeCardPoolEntryConfig> Entries => entries;

    /// <summary>收集升级卡奖励池配置校验错误。</summary>
    /// <param name="result">校验结果收集器。</param>
    public override void CollectValidationErrors(ConfigValidationResult result)
    {
        base.CollectValidationErrors(result);

        if (entries == null || entries.Count == 0)
        {
            result.AddError(name, "entries 不能为空。");
            return;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            UpgradeCardPoolEntryConfig entry = entries[i];
            if (entry == null || entry.Card == null)
            {
                result.AddError(name, $"entries[{i}] 或 Card 为空。");
            }
        }
    }
}

/// <summary>
/// 升级卡池单条：卡片引用、基础权重与条目级权重覆写。
/// </summary>
/// <remarks>
/// 抽卡与爆率预览都只读 <see cref="EffectiveWeight"/>，改任一条口径都会让「预览显示的百分比」
/// 与「真实爆率」分叉，所以不要在调用点各自乘一遍。
/// </remarks>
[System.Serializable]
public class UpgradeCardPoolEntryConfig
{
    [SerializeField] private UpgradeCardSO card;
    [SerializeField] private int weight = 100;
    [Tooltip("条目级权重覆写，在稀有度乘数之外再乘一次。1 = 不覆写；0.5 = 这一格单独减半。填 <=0 会被钳成 1。")]
    [SerializeField] private float weightMultiplier = 1f;

    /// <summary>关联的升级卡。</summary>
    public UpgradeCardSO Card => card;
    /// <summary>基础权重（非法值会被钳到 1，校验请用 <see cref="RawWeight"/>）。</summary>
    public int Weight => Mathf.Max(1, weight);
    /// <summary>基础权重原值，供 <c>ConfigValidator</c> 抓「填了 0 却被静默钳成 1」。</summary>
    public int RawWeight => weight;
    /// <summary>条目级权重覆写；非正值按 1（不覆写）处理，校验请用 <see cref="RawWeightMultiplier"/>。</summary>
    public float WeightMultiplier => weightMultiplier > 0f ? weightMultiplier : 1f;
    /// <summary>条目级覆写原值，供 <c>ConfigValidator</c> 抓「填了 0 却被静默钳成 1」。</summary>
    public float RawWeightMultiplier => weightMultiplier;
    /// <summary>
    /// 抽取实际使用的整数权重 = 基础权重 × 条目覆写 × 稀有度乘数，下限 1。
    /// 稀有度乘数见 <see cref="UpgradeCardConstants.GetRarityWeightMultiplier"/>；
    /// 卡片引用为空时返回 0，调用点据此跳过该条目。
    /// </summary>
    public int EffectiveWeight
    {
        get
        {
            if (card == null)
            {
                return 0;
            }

            float multiplier = WeightMultiplier * UpgradeCardConstants.GetRarityWeightMultiplier(card.Rarity);
            return Mathf.Max(1, Mathf.RoundToInt(Weight * multiplier));
        }
    }
}
