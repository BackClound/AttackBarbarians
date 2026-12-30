using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Meta 奖励服务：在线时长、离线巡逻、抽奖、通关奖励等升级卡发放。
/// </summary>
/// <remarks>
/// <para><b>挂载：</b><c>GameSystems</c>。</para>
/// </remarks>
public class MetaRewardService : MonoBehaviour, IGameSystem
{
    [Header("Timing (seconds)")]
    [SerializeField] private int onlineRewardIntervalSeconds = 900;
    [SerializeField] private int offlineRewardIntervalSeconds = 28800;
    [SerializeField] private int offlineRewardCapSeconds = 28800;
    [SerializeField] private int lotteryCooldownSeconds = 3600;
    [SerializeField] private int stageRewardIntervalSeconds = 86400;

    [Header("Pools")]
    [SerializeField] private string onlineRewardPoolId = UpgradeCardConstants.PoolIds.OnlineReward;
    [SerializeField] private string offlineRewardPoolId = UpgradeCardConstants.PoolIds.OfflineReward;
    [SerializeField] private string lotteryPoolId = UpgradeCardConstants.PoolIds.Lottery;
    [SerializeField] private string stageRewardPoolId = UpgradeCardConstants.PoolIds.StageReward;

    [Header("Lottery (多抽 / 保底)")]
    [Tooltip("一次免费抽奖发几张卡。填 10 即十连；改数不改代码。")]
    [SerializeField] private int lotteryDrawCount = 1;
    [Tooltip("保底阈值：累计多少抽没出达标稀有度就强制出。<=0 = 关闭保底，也不读写存档计数。")]
    [SerializeField] private int lotteryPityThreshold = 10;
    [Tooltip("保底必出的最低稀有度。当前抽奖池里达标的只有两张通用卡，详见 docs/TODO.md 的提醒。")]
    [SerializeField] private UpgradeRarity lotteryPityMinRarity = UpgradeRarity.Rare;

    private SaveManager saveManager;
    private UpgradeCardManager upgradeCardManager;
    private bool isInitialized;
    private float onlineTickAccumulator;

    /// <summary>是否已完成初始化。</summary>
    public bool IsInitialized => isInitialized;
    /// <summary>在线奖励所需累计游戏时长（秒）。</summary>
    public int OnlineRewardIntervalSeconds => Mathf.Max(60, onlineRewardIntervalSeconds);
    /// <summary>离线奖励累计时长上限（秒）。</summary>
    public int OfflineRewardCapSeconds => Mathf.Max(OnlineRewardIntervalSeconds, offlineRewardCapSeconds);

    /// <summary>初始化依赖并累计离线时长。</summary>
    public void Initialize()
    {
        if (isInitialized)
        {
            return;
        }

        ServiceLocator.TryGet(out saveManager);
        ServiceLocator.TryGet(out upgradeCardManager);
        GameEvents.SubscribeSaveLoaded(OnSaveLoaded);
        AccumulateOfflineTimeOnLoad();
        VerifyRewardPools();
        isInitialized = true;
    }

    /// <summary>
    /// 开机自检四个奖池 ID：这四个是 <c>GameSystems → MetaRewardService</c> 上的序列化字符串，
    /// 填错或奖池资产没生成时，症状只是「点领取没反应、卡也没到」，玩家与策划都看不出原因
    /// （<c>TryGrantFromPool</c> 只在真的领取时才 warn 一次）。所以在这里一次性报清楚是哪个字段。
    /// </summary>
    private void VerifyRewardPools()
    {
        if (upgradeCardManager == null)
        {
            // GrantPool 里已有同样的警告，这里只补一句「四个来源全废」的定性，不重复展开。
            Debug.LogWarning("[MetaRewardService] 未解析到 UpgradeCardManager，在线 / 离线 / 抽奖 / 通关四条发卡链路全不可用。");
            return;
        }

        VerifyRewardPool(onlineRewardPoolId, nameof(onlineRewardPoolId));
        VerifyRewardPool(offlineRewardPoolId, nameof(offlineRewardPoolId));
        VerifyRewardPool(lotteryPoolId, nameof(lotteryPoolId));
        VerifyRewardPool(stageRewardPoolId, nameof(stageRewardPoolId));
        VerifyLotteryPity();
    }

    /// <summary>
    /// 自检保底能不能兑现出「中档卡」：<c>TryDrawCard</c> 保底那抽只按 <c>Rarity >= lotteryPityMinRarity</c>
    /// 筛条目，而通用卡要到发放时才展开成具体卡，所以池里若只有通用卡达标，玩家抽满保底拿到的仍是一张随机卡，
    /// 稀有度形同虚设（docs/TODO.md 的 Fix-11 遗留）。补哪张卡属经济数值决策，这里只负责开机讲清现状，
    /// 别等玩家真抽满 N 抽才发现保底是空的。
    /// </summary>
    private void VerifyLotteryPity()
    {
        if (lotteryPityThreshold <= 0)
        {
            return;
        }

        if (!upgradeCardManager.TryResolvePool(lotteryPoolId, out UpgradeCardRewardPoolSO pool))
        {
            return;
        }

        bool hasQualifyingEntry = false;
        bool hasQualifyingSpecificCard = false;
        IReadOnlyList<UpgradeCardPoolEntryConfig> entries = pool.Entries;
        for (int i = 0; entries != null && i < entries.Count; i++)
        {
            UpgradeCardSO card = entries[i]?.Card;
            if (card == null || card.Rarity < lotteryPityMinRarity)
            {
                continue;
            }

            hasQualifyingEntry = true;
            if (card.Category != UpgradeCardCategory.GenericSkill &&
                card.Category != UpgradeCardCategory.GenericAttribute)
            {
                hasQualifyingSpecificCard = true;
            }
        }

        if (hasQualifyingSpecificCard)
        {
            return;
        }

        Debug.LogWarning(
            $"[MetaRewardService] 保底 {lotteryPityThreshold} 抽必出 {lotteryPityMinRarity} 及以上" +
            (hasQualifyingEntry
                ? $"：奖池 {lotteryPoolId} 里达标的条目全是通用卡，保底只会兑现成一张随机卡，抽不出中档卡的体感。"
                : $"：奖池 {lotteryPoolId} 里没有稀有度 >= {lotteryPityMinRarity} 的条目，保底那抽会退回普通抽取并每次领取报一条警告。") +
            "要给该池补 Uncommon / Rare 的具体卡（改卡或改稀有度后跑 Upgrade Card → Create All Upgrade Cards & Reward Pools），" +
            "属经济数值决策，详见 docs/TODO.md 的 Fix-11。");
    }

    /// <summary>自检单个奖池 ID 能否解析到奖池资产。</summary>
    /// <param name="poolId">Inspector 上配的奖池 ID。</param>
    /// <param name="fieldName">字段名，用于报错文案定位到具体格子。</param>
    private void VerifyRewardPool(string poolId, string fieldName)
    {
        if (upgradeCardManager.TryResolvePool(poolId, out _))
        {
            return;
        }

        Debug.LogWarning(
            $"[MetaRewardService] {fieldName}=\"{poolId}\" 解析不到升级卡奖池，该来源点领取不会发任何卡。" +
            "请在 GameSystems → MetaRewardService 的 Inspector 里核对，" +
            "或跑 Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools 生成奖池。");
    }

    /// <summary>累计在线游戏时长并写入存档。</summary>
    /// <param name="deltaTime">距上一帧的秒数。</param>
    public void Tick(float deltaTime)
    {
        if (!isInitialized || saveManager?.Current == null)
        {
            return;
        }

        onlineTickAccumulator += deltaTime;
        if (onlineTickAccumulator < 1f)
        {
            return;
        }

        int seconds = Mathf.FloorToInt(onlineTickAccumulator);
        onlineTickAccumulator -= seconds;
        saveManager.Current.onlinePlayTimeSeconds += seconds;
        saveManager.MarkDirty();
    }

    /// <summary>取消事件订阅并重置初始化状态。</summary>
    public void Shutdown()
    {
        GameEvents.UnsubscribeSaveLoaded(OnSaveLoaded);
        isInitialized = false;
    }

    /// <summary>判断在线奖励是否可领取。</summary>
    /// <param name="remaining">剩余等待时间。</param>
    /// <returns>可领取返回 <c>true</c>。</returns>
    public bool CanClaimOnlineReward(out TimeSpan remaining)
    {
        remaining = GetOnlineRewardRemaining();
        return remaining <= TimeSpan.Zero;
    }

    /// <summary>判断离线奖励是否可领取。</summary>
    /// <param name="remaining">剩余等待时间。</param>
    /// <param name="timerText">当前离线累计时长文本。</param>
    /// <returns>可领取返回 <c>true</c>。</returns>
    public bool CanClaimOfflineReward(out TimeSpan remaining, out string timerText)
    {
        remaining = GetOfflineRewardRemaining();
        timerText = FormatDuration(GetAccumulatedOfflineSeconds());
        return remaining <= TimeSpan.Zero && GetAccumulatedOfflineSeconds() >= offlineRewardIntervalSeconds;
    }

    /// <summary>判断抽奖是否可免费进行。</summary>
    /// <param name="remaining">剩余冷却时间。</param>
    /// <returns>可抽奖返回 <c>true</c>。</returns>
    public bool CanClaimLottery(out TimeSpan remaining)
    {
        remaining = GetLotteryRemaining();
        return remaining <= TimeSpan.Zero;
    }

    /// <summary>判断关卡/阶段奖励是否可领取。</summary>
    /// <param name="remaining">剩余冷却时间。</param>
    /// <returns>可领取返回 <c>true</c>。</returns>
    public bool CanClaimStageReward(out TimeSpan remaining)
    {
        remaining = GetStageRewardRemaining();
        return remaining <= TimeSpan.Zero;
    }

    /// <summary>获取在线奖励倒计时展示文本。</summary>
    /// <returns>倒计时文本（可领取时为 "00:00:00"）。</returns>
    public string GetOnlineTimerText()
    {
        TimeSpan remaining = GetOnlineRewardRemaining();
        return remaining <= TimeSpan.Zero ? "00:00:00" : FormatDuration((int)remaining.TotalSeconds);
    }

    /// <summary>获取离线累计时长展示文本。</summary>
    /// <returns>时长文本（HH:MM:SS）。</returns>
    public string GetOfflineTimerText()
    {
        return FormatDuration(GetAccumulatedOfflineSeconds());
    }

    /// <summary>获取抽奖冷却倒计时展示文本。</summary>
    /// <returns>倒计时文本；可免费时返回 "免费"。</returns>
    public string GetLotteryTimerText()
    {
        TimeSpan remaining = GetLotteryRemaining();
        return remaining <= TimeSpan.Zero ? "免费" : FormatDuration((int)remaining.TotalSeconds);
    }

    /// <summary>一次免费抽奖发放的卡数（取 <c>lotteryDrawCount</c>，至少 1）。</summary>
    public int LotteryDrawCount => Mathf.Max(1, lotteryDrawCount);

    /// <summary>保底阈值；&lt;= 0 表示保底关闭，此时既不强制也不读写存档计数。</summary>
    public int LotteryPityThreshold => lotteryPityThreshold;

    /// <summary>保底必出的最低稀有度。</summary>
    public UpgradeRarity LotteryPityMinRarity => lotteryPityMinRarity;

    /// <summary>当前保底计数：累计多少抽没出达标稀有度的卡。</summary>
    public int LotteryPityCount => upgradeCardManager != null ? upgradeCardManager.GachaPityCounter : 0;

    /// <summary>获取保底进度展示文本，供抽奖行副标题使用。</summary>
    /// <returns>形如 <c>保底 7/10</c>，下一次即触发时追加 <c>·下次必出</c>；保底关闭时返回空串。</returns>
    public string GetLotteryPityText()
    {
        int threshold = LotteryPityThreshold;
        if (threshold <= 0)
        {
            return string.Empty;
        }

        int current = Mathf.Clamp(LotteryPityCount, 0, threshold);
        return current + 1 >= threshold
            ? $"保底 {current}/{threshold}·下次必出"
            : $"保底 {current}/{threshold}";
    }

    /// <summary>获取关卡/阶段奖励冷却展示文本。</summary>
    /// <returns>倒计时文本；可领取时返回 "可领取"。</returns>
    public string GetStageRewardTimerText()
    {
        TimeSpan remaining = GetStageRewardRemaining();
        return remaining <= TimeSpan.Zero ? "可领取" : FormatDuration((int)remaining.TotalSeconds);
    }

    /// <summary>领取在线时长奖励。</summary>
    /// <returns>领取成功返回 <c>true</c>。</returns>
    public bool TryClaimOnlineReward()
    {
        if (!CanClaimOnlineReward(out _))
        {
            return false;
        }

        if (!GrantPool(onlineRewardPoolId, 1, UpgradeCardRewardSource.OnlineReward))
        {
            return false;
        }

        SaveData save = saveManager.Current;
        save.onlinePlayTimeSeconds = 0;
        save.lastOnlineRewardClaimUtcTicks = DateTime.UtcNow.Ticks;
        saveManager.MarkDirty();
        return true;
    }

    /// <summary>领取离线巡逻奖励。</summary>
    /// <returns>领取成功返回 <c>true</c>。</returns>
    public bool TryClaimOfflineReward()
    {
        if (!CanClaimOfflineReward(out _, out _))
        {
            return false;
        }

        if (!GrantPool(offlineRewardPoolId, 1, UpgradeCardRewardSource.OfflineReward))
        {
            return false;
        }

        SaveData save = saveManager.Current;
        save.lastOfflineRewardClaimUtcTicks = DateTime.UtcNow.Ticks;
        save.lastSessionEndUtcTicks = DateTime.UtcNow.Ticks;
        saveManager.MarkDirty();
        return true;
    }

    /// <summary>执行免费抽奖并发放奖励。</summary>
    /// <returns>抽奖成功返回 <c>true</c>。</returns>
    public bool TryClaimLottery()
    {
        if (!CanClaimLottery(out _))
        {
            return false;
        }

        if (!GrantPool(
                lotteryPoolId,
                LotteryDrawCount,
                UpgradeCardRewardSource.Lottery,
                LotteryPityThreshold,
                LotteryPityMinRarity))
        {
            return false;
        }

        saveManager.Current.lastLotteryUtcTicks = DateTime.UtcNow.Ticks;
        saveManager.MarkDirty();
        return true;
    }

    /// <summary>领取关卡/阶段奖励。</summary>
    /// <returns>领取成功返回 <c>true</c>。</returns>
    public bool TryClaimStageReward()
    {
        if (!CanClaimStageReward(out _))
        {
            return false;
        }

        if (!GrantPool(stageRewardPoolId, 1, UpgradeCardRewardSource.StageReward))
        {
            return false;
        }

        saveManager.Current.lastStageRewardClaimUtcTicks = DateTime.UtcNow.Ticks;
        saveManager.MarkDirty();
        return true;
    }

    /// <summary>记录会话结束时间（用于离线时长计算）。</summary>
    public void RecordSessionEnd()
    {
        if (saveManager?.Current == null)
        {
            return;
        }

        saveManager.Current.lastSessionEndUtcTicks = DateTime.UtcNow.Ticks;
        saveManager.MarkDirty();
    }

    /// <summary>存档加载后重新累计离线时长。</summary>
    /// <param name="ctx">游戏事件上下文。</param>
    private void OnSaveLoaded(GameEventContext ctx) => AccumulateOfflineTimeOnLoad();

    /// <summary>根据上次会话结束时间计算并写入离线累计时长。</summary>
    private void AccumulateOfflineTimeOnLoad()
    {
        if (saveManager?.Current == null)
        {
            return;
        }

        SaveData save = saveManager.Current;
        if (save.lastSessionEndUtcTicks <= 0)
        {
            save.lastSessionEndUtcTicks = DateTime.UtcNow.Ticks;
            saveManager.MarkDirty();
            return;
        }

        DateTime lastEnd = new DateTime(save.lastSessionEndUtcTicks, DateTimeKind.Utc);
        int offlineSeconds = Mathf.Clamp(
            (int)(DateTime.UtcNow - lastEnd).TotalSeconds,
            0,
            OfflineRewardCapSeconds);
        save.accumulatedOfflineSeconds = offlineSeconds;

        // 与本文件其他所有存档写入保持一致，配一次 MarkDirty（SaveManager 只在 isDirty 时才落盘，
        // 见 SaveManager.cs:409 OnApplicationPause / :418 OnApplicationQuit）。
        // 少了这一句，这次写入要等下一次在线心跳（Tick 每 1 秒 MarkDirty 一次）才顺带落盘：
        // 开机后立刻退出、或心跳没跑起来的场合就会把这段离线时长丢掉，下次开机再算一遍。
        saveManager.MarkDirty();
    }

    /// <summary>获取当前累计离线时长（秒）。</summary>
    /// <returns>离线秒数。</returns>
    private int GetAccumulatedOfflineSeconds()
    {
        if (saveManager?.Current == null)
        {
            return 0;
        }

        return Mathf.Clamp(saveManager.Current.accumulatedOfflineSeconds, 0, OfflineRewardCapSeconds);
    }

    /// <summary>计算在线奖励剩余等待时间。</summary>
    /// <returns>剩余时间；可领取时返回 <see cref="TimeSpan.Zero"/>。</returns>
    private TimeSpan GetOnlineRewardRemaining()
    {
        if (saveManager?.Current == null)
        {
            return TimeSpan.FromSeconds(OnlineRewardIntervalSeconds);
        }

        int elapsed = saveManager.Current.onlinePlayTimeSeconds;
        int remaining = OnlineRewardIntervalSeconds - elapsed;
        return remaining > 0 ? TimeSpan.FromSeconds(remaining) : TimeSpan.Zero;
    }

    /// <summary>计算离线奖励剩余等待时间。</summary>
    /// <returns>剩余时间；可领取时返回 <see cref="TimeSpan.Zero"/>。</returns>
    private TimeSpan GetOfflineRewardRemaining()
    {
        if (saveManager?.Current == null)
        {
            return TimeSpan.FromSeconds(offlineRewardIntervalSeconds);
        }

        SaveData save = saveManager.Current;
        if (save.lastOfflineRewardClaimUtcTicks <= 0)
        {
            int offline = GetAccumulatedOfflineSeconds();
            int remaining = offlineRewardIntervalSeconds - offline;
            return remaining > 0 ? TimeSpan.FromSeconds(remaining) : TimeSpan.Zero;
        }

        DateTime lastClaim = new DateTime(save.lastOfflineRewardClaimUtcTicks, DateTimeKind.Utc);
        DateTime readyAt = lastClaim.AddSeconds(offlineRewardIntervalSeconds);
        if (DateTime.UtcNow >= readyAt)
        {
            return TimeSpan.Zero;
        }

        return readyAt - DateTime.UtcNow;
    }

    /// <summary>计算抽奖剩余冷却时间。</summary>
    /// <returns>剩余时间；可抽奖时返回 <see cref="TimeSpan.Zero"/>。</returns>
    private TimeSpan GetLotteryRemaining()
    {
        if (saveManager?.Current == null || saveManager.Current.lastLotteryUtcTicks <= 0)
        {
            return TimeSpan.Zero;
        }

        DateTime last = new DateTime(saveManager.Current.lastLotteryUtcTicks, DateTimeKind.Utc);
        DateTime readyAt = last.AddSeconds(lotteryCooldownSeconds);
        return DateTime.UtcNow >= readyAt ? TimeSpan.Zero : readyAt - DateTime.UtcNow;
    }

    /// <summary>计算关卡/阶段奖励剩余冷却时间。</summary>
    /// <returns>剩余时间；可领取时返回 <see cref="TimeSpan.Zero"/>。</returns>
    private TimeSpan GetStageRewardRemaining()
    {
        if (saveManager?.Current == null || saveManager.Current.lastStageRewardClaimUtcTicks <= 0)
        {
            return TimeSpan.Zero;
        }

        DateTime last = new DateTime(saveManager.Current.lastStageRewardClaimUtcTicks, DateTimeKind.Utc);
        DateTime readyAt = last.AddSeconds(stageRewardIntervalSeconds);
        return DateTime.UtcNow >= readyAt ? TimeSpan.Zero : readyAt - DateTime.UtcNow;
    }

    /// <summary>从指定奖池发放升级卡奖励。</summary>
    /// <param name="poolId">奖池配置 ID。</param>
    /// <param name="drawCount">抽取次数。</param>
    /// <param name="source">奖励来源。</param>
    /// <returns>发放成功返回 <c>true</c>。</returns>
    private bool GrantPool(string poolId, int drawCount, UpgradeCardRewardSource source)
    {
        if (upgradeCardManager == null)
        {
            Debug.LogWarning("[MetaRewardService] UpgradeCardManager 未就绪");
            return false;
        }

        return upgradeCardManager.TryGrantFromPool(poolId, drawCount, source, out _);
    }

    /// <summary>从指定奖池发放升级卡奖励，带「累计 N 抽必出某稀有度」保底。</summary>
    /// <param name="poolId">奖池配置 ID。</param>
    /// <param name="drawCount">抽取次数。</param>
    /// <param name="source">奖励来源。</param>
    /// <param name="pityThreshold">保底阈值；&lt;= 0 关闭保底。</param>
    /// <param name="pityMinRarity">保底必出的最低稀有度。</param>
    /// <returns>发放成功返回 <c>true</c>。</returns>
    private bool GrantPool(
        string poolId,
        int drawCount,
        UpgradeCardRewardSource source,
        int pityThreshold,
        UpgradeRarity pityMinRarity)
    {
        if (upgradeCardManager == null)
        {
            Debug.LogWarning("[MetaRewardService] UpgradeCardManager 未就绪");
            return false;
        }

        return upgradeCardManager.TryGrantFromPool(poolId, drawCount, source, pityThreshold, pityMinRarity, out _);
    }

    /// <summary>
    /// 调试用：忽略冷却连抽 10 次，用来验保底触发与计数归零（免费抽奖按小时冷却，靠点入口等不到）。
    /// 不写 <c>lastLotteryUtcTicks</c>，所以跑完冷却照旧。
    /// </summary>
    [ContextMenu("Debug/Draw Lottery 10 Times Ignore Cooldown")]
    private void DebugDrawLotteryTenTimes()
    {
        for (int i = 0; i < 10; i++)
        {
            GrantPool(
                lotteryPoolId,
                LotteryDrawCount,
                UpgradeCardRewardSource.Lottery,
                LotteryPityThreshold,
                LotteryPityMinRarity);
        }

        Debug.Log($"[MetaRewardService] 保底连抽结束：计数 {LotteryPityCount}/{LotteryPityThreshold}，" +
                  $"阈值 {LotteryPityThreshold}，达标稀有度 {LotteryPityMinRarity}，每次 {LotteryDrawCount} 张。");
    }

    /// <summary>将秒数格式化为 HH:MM:SS 文本。</summary>
    /// <param name="totalSeconds">总秒数。</param>
    /// <returns>格式化后的时长文本。</returns>
    private static string FormatDuration(int totalSeconds)
    {
        totalSeconds = Mathf.Max(0, totalSeconds);
        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;
        return $"{hours:00}:{minutes:00}:{seconds:00}";
    }
}
