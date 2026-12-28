using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 七日签到单日格子的领取状态。
/// </summary>
public enum DailyRewardCellState
{
    /// <summary>还没轮到的天数。</summary>
    Upcoming = 0,

    /// <summary>今日可领取。</summary>
    Claimable = 1,

    /// <summary>本轮已领取。</summary>
    Claimed = 2,
}

/// <summary>
/// 七日签到格子：天数、货币奖励、升级卡包数量与领取状态，点击只回发天数。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>是。由 <c>DailyRewardPanelBuilder</c> 在 MainScene 里生成 7 个，
/// 写进 <see cref="DailyRewardPanelUI"/> 的 <c>dayCells</c> 数组。</para>
/// <para><b>状态口径：</b><see cref="DailyRewardManager"/> 只存连续天数与上次领取时间，
/// 无法区分「已领」与「已错过」，所以格子只有上面三态，补签（<c>TryMakeupClaim</c>）暂不接 UI。</para>
/// </remarks>
public class DailyRewardDayCellView : MonoBehaviour
{
    /// <summary>签到周期总天数，与 <c>DailyRewardEntrySO.DayIndex</c> 的 1～7 取值范围一致。</summary>
    public const int DaysPerCycle = 7;

    [SerializeField] private int dayIndex = 1;

    [Header("References")]
    [SerializeField] private Button claimButton;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text currencyRewardText;
    [SerializeField] private TMP_Text cardRewardText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private UI_RedDot redDot;

    /// <summary>本格子对应的签到天数（1～<see cref="DaysPerCycle"/>）。</summary>
    public int DayIndex => Mathf.Clamp(dayIndex, 1, DaysPerCycle);

    /// <summary>格子被点击时回发天数。</summary>
    public event Action<int> Clicked;

    /// <summary>绑定领取按钮点击。</summary>
    private void Awake()
    {
        if (claimButton != null)
        {
            claimButton.onClick.AddListener(OnClaimButtonClicked);
        }
    }

    /// <summary>解绑领取按钮点击。</summary>
    private void OnDestroy()
    {
        if (claimButton != null)
        {
            claimButton.onClick.RemoveListener(OnClaimButtonClicked);
        }
    }

    /// <summary>刷新单日的奖励文案与领取状态。</summary>
    /// <param name="entry">当日奖励配置；未配置时传 <c>null</c>。</param>
    /// <param name="state">当日领取状态。</param>
    public void SetData(DailyRewardEntrySO entry, DailyRewardCellState state)
    {
        if (dayText != null)
        {
            dayText.text = $"第 {DayIndex} 日";
        }

        SetCurrency(entry);
        SetCardReward(entry);

        if (statusText != null)
        {
            statusText.text = FormatStatus(state);
        }

        if (claimButton != null)
        {
            claimButton.interactable = state == DailyRewardCellState.Claimable;
        }

        if (redDot != null)
        {
            redDot.SetVisible(state == DailyRewardCellState.Claimable);
        }
    }

    /// <summary>写入货币奖励文案；当日没有货币奖励时隐藏该行。</summary>
    /// <param name="entry">当日奖励配置。</param>
    private void SetCurrency(DailyRewardEntrySO entry)
    {
        if (currencyRewardText == null)
        {
            return;
        }

        bool hasCurrency = entry != null &&
                           entry.RewardType != ShopRewardType.UpgradeCard &&
                           entry.RewardAmount > 0;
        currencyRewardText.gameObject.SetActive(hasCurrency);
        if (hasCurrency)
        {
            currencyRewardText.text = $"+{entry.RewardAmount} {FormatRewardType(entry.RewardType)}";
        }
    }

    /// <summary>写入升级卡包文案；当日没有卡包时隐藏该行。</summary>
    /// <param name="entry">当日奖励配置。</param>
    private void SetCardReward(DailyRewardEntrySO entry)
    {
        if (cardRewardText == null)
        {
            return;
        }

        bool hasCard = entry != null && entry.HasUpgradeCardReward;
        cardRewardText.gameObject.SetActive(hasCard);
        if (hasCard)
        {
            cardRewardText.text = $"升级卡 x{entry.UpgradeCardDrawCount}";
        }
    }

    /// <summary>格式化状态文案。</summary>
    /// <param name="state">当日领取状态。</param>
    private static string FormatStatus(DailyRewardCellState state) =>
        state switch
        {
            DailyRewardCellState.Claimable => "可领取",
            DailyRewardCellState.Claimed => "已领取",
            _ => "未解锁",
        };

    /// <summary>格式化奖励类型为中文名称（与 <c>ShopPanelUI.FormatReward</c> 同口径，供 <see cref="DailyRewardPanelUI"/> 复用）。</summary>
    /// <param name="reward">奖励类型。</param>
    public static string FormatRewardType(ShopRewardType reward) =>
        reward switch
        {
            ShopRewardType.Gold => "废料金",
            ShopRewardType.Diamond => "量子钻",
            ShopRewardType.Energy => "体力",
            ShopRewardType.AdTicket => "广告券",
            ShopRewardType.TechPoint => "科技点",
            _ => reward.ToString(),
        };

    /// <summary>按钮点击回调，向上层回发天数。</summary>
    private void OnClaimButtonClicked()
    {
        Clicked?.Invoke(DayIndex);
    }
}
