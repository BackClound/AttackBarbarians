using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 七日签到面板：7 日格子 + 今日签到与状态展示，仅调用 <see cref="DailyRewardManager"/>。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>是。PanelId = <see cref="GameConstants.UiPanelIds.SignIn"/>。</para>
/// <para><b>场景接线：</b>由 <c>DailyRewardPanelBuilder</c> 生成在 MainScene 的
/// <c>BattlePagePanelRoot</c> 下，由 <c>MainSceneBattlePageView</c> 的签到入口 <c>Show()</c>；
/// <c>UIManager</c> 只在 BattleScene 存在，其 <c>dailyRewardPanel</c> 字段仍留空（该链路无入口，见 docs/TODO.md Fix-5）。</para>
/// </remarks>
public class DailyRewardPanelUI : UiPanelBase
{
    [Header("Display")]
    [SerializeField] private TMP_Text streakText;
    [SerializeField] private TMP_Text nextDayText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button claimButton;
    [SerializeField] private Button closeButton;

    [Header("Day Cells")]
    [SerializeField] private DailyRewardDayCellView[] dayCells;

    /// <summary>dayCells 未接线时只报一次错的标记。</summary>
    private bool dayCellsWarningLogged;

    /// <summary>绑定签到与关闭按钮。</summary>
    protected override void Awake()
    {
        base.Awake();

        if (claimButton != null)
        {
            claimButton.onClick.AddListener(OnClaimClicked);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        BindDayCells();
    }

    /// <summary>解绑格子点击回调。</summary>
    private void OnDestroy()
    {
        if (dayCells == null)
        {
            return;
        }

        for (int i = 0; i < dayCells.Length; i++)
        {
            if (dayCells[i] != null)
            {
                dayCells[i].Clicked -= OnDayCellClicked;
            }
        }
    }

    /// <summary>订阅格子的点击事件。</summary>
    private void BindDayCells()
    {
        if (dayCells == null)
        {
            return;
        }

        for (int i = 0; i < dayCells.Length; i++)
        {
            if (dayCells[i] != null)
            {
                dayCells[i].Clicked += OnDayCellClicked;
            }
        }
    }

    /// <summary>订阅签到与资源变化事件；面板由整页激活回来时补一次刷新。</summary>
    private void OnEnable()
    {
        GameEvents.SubscribeDailyRewardClaimed(OnDailyRewardClaimed);
        GameEvents.SubscribeDailyRewardClaimFailed(OnDailyRewardClaimFailed);
        GameEvents.SubscribeDailyRewardStateChanged(OnDailyRewardStateChanged);
        GameEvents.SubscribeResourceChanged(OnResourceChanged);

        // root 还开着却刚被整页 SetActive(false)→true 过：期间的签到事件全丢了，这里补刷一次。
        if (IsRootActive)
        {
            RefreshAll();
        }
    }

    /// <summary>取消签到事件订阅；整页被关掉时顺手收口面板，否则回主城它会自己弹回来。</summary>
    private void OnDisable()
    {
        GameEvents.UnsubscribeDailyRewardClaimed(OnDailyRewardClaimed);
        GameEvents.UnsubscribeDailyRewardClaimFailed(OnDailyRewardClaimFailed);
        GameEvents.UnsubscribeDailyRewardStateChanged(OnDailyRewardStateChanged);
        GameEvents.UnsubscribeResourceChanged(OnResourceChanged);

        // 宿主在战斗页根之下，切页面只把整页 SetActive(false)（MainSceneView.cs:153 ShowPage），
        // root.activeSelf 仍是 true。不收口的话：回主城面板自动弹回，且 Show() 因
        // IsVisible && IsRootActive 直接 return（UiPanelBase.cs:58），点入口再没反应。
        if (IsRootActive)
        {
            ForceHideImmediate();
        }
    }

    /// <summary>显示时刷新连续签到与今日奖励状态。</summary>
    protected override void OnShow()
    {
        RefreshAll();
    }

    /// <summary>刷新连续签到天数、今日奖励与领取按钮状态。</summary>
    private void RefreshAll()
    {
        if (!ServiceLocator.TryGet(out DailyRewardManager manager))
        {
            SetStatus("签到系统未就绪");
            if (claimButton != null)
            {
                claimButton.interactable = false;
            }

            return;
        }

        int streak = manager.GetStreakDay();
        int nextDay = manager.ResolveNextClaimDay();
        bool canClaim = manager.CanClaimToday();

        if (streakText != null)
        {
            streakText.text = manager.HasClaimedToday()
                ? $"今日已签到 · 第 {streak} 天"
                : $"连续签到 · 待领第 {nextDay} 天";
        }

        if (nextDayText != null)
        {
            nextDayText.text = FormatNextDayReward(manager, nextDay);
        }

        if (claimButton != null)
        {
            claimButton.interactable = canClaim;
        }

        RefreshDayCells(manager, nextDay, canClaim);
        SetStatus(canClaim ? string.Empty : manager.HasClaimedToday() ? "今日已签到" : string.Empty);
    }

    /// <summary>刷新 7 个签到格子；<c>dayCells</c> 未接线时打一次错误日志（不静默空转）。</summary>
    /// <param name="manager">签到管理器。</param>
    /// <param name="nextDay">下一可领天数。</param>
    /// <param name="canClaim">今日是否可领。</param>
    private void RefreshDayCells(DailyRewardManager manager, int nextDay, bool canClaim)
    {
        if (dayCells == null || dayCells.Length == 0)
        {
            LogMissingDayCellsOnce();
            return;
        }

        for (int i = 0; i < dayCells.Length; i++)
        {
            DailyRewardDayCellView cell = dayCells[i];
            if (cell == null)
            {
                continue;
            }

            int dayIndex = cell.DayIndex;
            manager.TryGetEntry(dayIndex, out DailyRewardEntrySO entry);
            cell.SetData(entry, ResolveCellState(dayIndex, nextDay, canClaim));
        }
    }

    /// <summary>按「下一可领日 + 今日是否已领」推导单日状态。</summary>
    /// <remarks>
    /// 存档只记录连续天数与上次领取时间，断签时无法区分「已领」与「已错过」，
    /// 所以早于下一可领日的格子统一显示为已领取，补签入口留给后续实现。
    /// </remarks>
    /// <param name="dayIndex">格子天数。</param>
    /// <param name="nextDay">下一可领天数。</param>
    /// <param name="canClaim">今日是否可领。</param>
    private static DailyRewardCellState ResolveCellState(int dayIndex, int nextDay, bool canClaim)
    {
        if (dayIndex == nextDay)
        {
            return canClaim ? DailyRewardCellState.Claimable : DailyRewardCellState.Claimed;
        }

        return dayIndex < nextDay ? DailyRewardCellState.Claimed : DailyRewardCellState.Upcoming;
    }

    /// <summary>dayCells 未接线时只报一次错，避免每帧刷日志。</summary>
    private void LogMissingDayCellsOnce()
    {
        if (dayCellsWarningLogged)
        {
            return;
        }

        dayCellsWarningLogged = true;
        Debug.LogError("[DailyRewardPanelUI] dayCells 未绑定，七日格子不会显示。" +
                       "请执行 Attack Barbarians → UI → Build Daily Reward Panel In MainScene。");
    }

    /// <summary>拼接下一可领日的奖励文案。</summary>
    /// <param name="manager">签到管理器。</param>
    /// <param name="nextDay">下一可领天数。</param>
    private static string FormatNextDayReward(DailyRewardManager manager, int nextDay)
    {
        if (!manager.TryGetEntry(nextDay, out DailyRewardEntrySO entry) || entry == null)
        {
            return $"第 {nextDay} 日奖励未配置";
        }

        var builder = new StringBuilder(48);
        builder.Append("第 ").Append(nextDay).Append(" 日：");

        bool hasCurrency = entry.RewardType != ShopRewardType.UpgradeCard && entry.RewardAmount > 0;
        if (hasCurrency)
        {
            builder.Append('+').Append(entry.RewardAmount).Append(' ')
                .Append(DailyRewardDayCellView.FormatRewardType(entry.RewardType));
        }

        if (entry.HasUpgradeCardReward)
        {
            if (hasCurrency)
            {
                builder.Append(" · ");
            }

            builder.Append("升级卡 x").Append(entry.UpgradeCardDrawCount);
        }

        return builder.ToString();
    }

    /// <summary>点击单个签到格子：只允许领取下一可领日，其余情况给出提示。</summary>
    /// <param name="dayIndex">被点击的天数。</param>
    private void OnDayCellClicked(int dayIndex)
    {
        PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
        if (!ServiceLocator.TryGet(out DailyRewardManager manager))
        {
            SetStatus("签到系统未就绪");
            return;
        }

        int nextDay = manager.ResolveNextClaimDay();
        if (dayIndex != nextDay)
        {
            SetStatus(dayIndex < nextDay ? $"第 {dayIndex} 日已领取" : $"第 {dayIndex} 日还没到，先领第 {nextDay} 日");
            return;
        }

        if (!manager.TryClaimToday())
        {
            SetStatus(manager.HasClaimedToday() ? "今日已签到" : "第 " + dayIndex + " 日奖励暂不可领取");
        }

        RefreshAll();
    }

    /// <summary>今日签到领取按钮回调。</summary>
    private void OnClaimClicked()
    {
        PlayUiSfx(GameConstants.AudioIds.SfxUiConfirm);
        if (ServiceLocator.TryGet(out DailyRewardManager manager))
        {
            manager.TryClaimToday();
        }
    }

    /// <summary>关闭签到面板。</summary>
    private void OnCloseClicked()
    {
        PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
        Hide();
        GameEvents.RaiseUiPanelClosed(this, GameConstants.UiPanelIds.SignIn);
    }

    /// <summary>签到成功后更新状态并刷新。</summary>
    private void OnDailyRewardClaimed(GameEventContext ctx)
    {
        if (ctx.Payload is DailyRewardClaimedEventArgs args)
        {
            SetStatus($"签到成功：第 {args.DayIndex} 天 +{args.RewardAmount} " +
                      $"{DailyRewardDayCellView.FormatRewardType(args.RewardType)}");
        }

        RefreshAll();
    }

    /// <summary>签到失败后显示错误信息。</summary>
    private void OnDailyRewardClaimFailed(GameEventContext ctx)
    {
        if (ctx.Payload is DailyRewardClaimFailedEventArgs args)
        {
            SetStatus(args.Message);
        }
    }

    /// <summary>签到状态变化时全量刷新。</summary>
    private void OnDailyRewardStateChanged(GameEventContext ctx) => RefreshAll();

    /// <summary>资源变化时刷新面板。</summary>
    private void OnResourceChanged(GameEventContext ctx) => RefreshAll();

    /// <summary>更新状态提示文案。</summary>
    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message ?? string.Empty;
        }
    }
}
