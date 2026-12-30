using UnityEngine;

/// <summary>
/// Meta 单条成就配置：定义目标条件、完成阈值与奖励内容。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>否（ScriptableObject 资产）。</para>
/// <para><b>路径：</b><c>Assets/Resources/Config/Achievement/</c></para>
/// </remarks>
[CreateAssetMenu(fileName = "Achievement", menuName = "Attack Barbarians/Achievement/Achievement Data")]
public class AchievementDataSO : ConfigDataBase
{
    [Header("Presentation")]
    [SerializeField] private string description;

    [Header("Target")]
    [SerializeField] private AchievementTargetType targetType = AchievementTargetType.TotalEnemyKills;
    [SerializeField] private int targetValue = 10;

    [Header("Reward")]
    [SerializeField] private ShopRewardType rewardType = ShopRewardType.Gold;
    [SerializeField] private long rewardAmount = 100;
    [SerializeField] private string upgradeCardPoolConfigId;
    [SerializeField] private int upgradeCardDrawCount = 1;

    /// <summary>成就描述文本。</summary>
    public string Description => description;
    /// <summary>成就目标类型。</summary>
    public AchievementTargetType TargetType => targetType;
    /// <summary>达成目标所需的进度值。</summary>
    public int TargetValue => Mathf.Max(1, targetValue);
    /// <summary>完成成就后发放的奖励类型。</summary>
    public ShopRewardType RewardType => rewardType;
    /// <summary>完成成就后发放的奖励数量。</summary>
    public long RewardAmount => (long)Mathf.Max(0, rewardAmount);
    /// <summary>升级卡奖池配置 ID（可选），字段语义与 <see cref="DailyRewardEntrySO.UpgradeCardPoolConfigId"/> 一致。</summary>
    public string UpgradeCardPoolConfigId => upgradeCardPoolConfigId;
    /// <summary>升级卡抽取次数。</summary>
    public int UpgradeCardDrawCount => Mathf.Max(0, upgradeCardDrawCount);
    /// <summary>是否包含升级卡奖励。</summary>
    public bool HasUpgradeCardReward => !string.IsNullOrWhiteSpace(upgradeCardPoolConfigId) && upgradeCardDrawCount > 0;

    /// <summary>
    /// 收集成就配置校验错误。
    /// </summary>
    /// <param name="result">校验结果收集器。</param>
    public override void CollectValidationErrors(ConfigValidationResult result)
    {
        base.CollectValidationErrors(result);
        if (targetValue <= 0)
        {
            result.AddError(name, "targetValue 必须大于 0。");
        }

        if (!HasUpgradeCardReward && rewardAmount <= 0)
        {
            result.AddError(name, "rewardAmount 必须大于 0，或配置 upgradeCardPoolConfigId。");
        }

        // rewardType 写成 UpgradeCard 却没配池：发货币分支会被跳过（避免把卡发成金币），发卡分支又进不去
        // ⇒ 玩家点了领取什么都拿不到。原先这条会静默发成金币，见 docs/TODO 已知缺陷第 4 条。
        if (rewardType == ShopRewardType.UpgradeCard && !HasUpgradeCardReward)
        {
            result.AddError(name, "rewardType 为 UpgradeCard 时必须配置 upgradeCardPoolConfigId 与 upgradeCardDrawCount。");
        }
    }
}
