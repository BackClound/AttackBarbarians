using UnityEngine;

/// <summary>
/// 商店商品配置：价格、限购、奖励内容。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>否（ScriptableObject 资产）。</para>
/// <para><b>路径：</b><c>Assets/Resources/Config/Shop/</c></para>
/// <para><b>两种奖励数量已分字段：</b><c>rewardAmount</c> 只表示货币数额，<c>drawCount</c> 只表示升级卡抽取次数，
/// 两者不再互相顶替（历史上宝箱把 rewardAmount 当抽卡次数消费，跑一次商店 bootstrap 就会放大发卡数）。</para>
/// </remarks>
[CreateAssetMenu(fileName = "ShopItem", menuName = "Attack Barbarians/Shop/Shop Item")]
public class ShopItemSO : ConfigDataBase
{
    [Header("Price")]
    [SerializeField] private CurrencyType priceCurrency = CurrencyType.Gold;
    [SerializeField] private long priceAmount = 100;

    [Header("Limit")]
    [SerializeField] private int purchaseLimit;
    [SerializeField] private ShopRefreshPeriod refreshPeriod = ShopRefreshPeriod.None;

    [Header("Reward")]
    [SerializeField] private ShopRewardType rewardType = ShopRewardType.Gold;
    [SerializeField] private long rewardAmount = 500;
    [SerializeField] private int drawCount = 1;
    [SerializeField] private string rewardConfigId;

    /// <summary>购买所需货币类型。</summary>
    public CurrencyType PriceCurrency => priceCurrency;

    /// <summary>购买价格（不小于 0）。</summary>
    public long PriceAmount => (long)Mathf.Max(0, priceAmount);

    /// <summary>限购次数（0 表示不限购）。</summary>
    public int PurchaseLimit => Mathf.Max(0, purchaseLimit);

    /// <summary>限购计数刷新周期。</summary>
    public ShopRefreshPeriod RefreshPeriod => refreshPeriod;

    /// <summary>购买后发放的奖励类型。</summary>
    public ShopRewardType RewardType => rewardType;

    /// <summary>
    /// 货币类奖励数量（不小于 0）。奖励为升级卡时本字段不参与发放，抽取次数见 <see cref="DrawCount"/>。
    /// </summary>
    public long RewardAmount => (long)Mathf.Max(0, rewardAmount);

    /// <summary>
    /// 升级卡抽取次数，仅对以升级卡作为奖励的商品生效，与 <see cref="RewardAmount"/>（货币数额）互不相干。
    /// 由 <c>Attack Barbarians → Upgrade Card → Create All Upgrade Cards &amp; Reward Pools</c> 写入。
    /// </summary>
    public int DrawCount => Mathf.Max(0, drawCount);

    /// <summary>奖励附加配置 ID（如升级卡卡池）。</summary>
    public string RewardConfigId => rewardConfigId;

    /// <summary>是否填写了奖励附加配置（商品是否真的发升级卡由发奖端再判断）。</summary>
    public bool HasRewardConfig => !string.IsNullOrWhiteSpace(rewardConfigId);

    /// <summary>是否启用限购。</summary>
    public bool HasPurchaseLimit => purchaseLimit > 0;

    /// <summary>
    /// 收集配置校验错误。
    /// </summary>
    /// <param name="result">校验结果收集器。</param>
    public override void CollectValidationErrors(ConfigValidationResult result)
    {
        base.CollectValidationErrors(result);

        // 纯升级卡商品的奖励数量在 drawCount 上，rewardAmount 允许为 0。
        if (rewardAmount <= 0 && rewardType != ShopRewardType.UpgradeCard && !HasRewardConfig)
        {
            result.AddError(name, "rewardAmount 必须大于 0。");
        }

        if (drawCount <= 0 && (rewardType == ShopRewardType.UpgradeCard || HasRewardConfig))
        {
            result.AddError(name, "带升级卡奖励的商品需配置 drawCount > 0（rewardAmount 只表示货币数额，不再兼任抽取次数）。");
        }
    }
}
