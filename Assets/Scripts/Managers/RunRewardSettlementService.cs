using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 局末奖励结算：根据单局时长档位与难度发放金币/钻石（敌人死亡不掉落资源）。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>是。挂在 <c>GameSystems</c> 上。</para>
/// </remarks>
public class RunRewardSettlementService : MonoBehaviour, IGameSystem
{
    [SerializeField] private RunRewardSettlementSO settlementConfig;

    private RunSessionTracker sessionTracker;
    private SaveManager saveManager;
    private bool isInitialized;

    /// <summary>管理器是否已完成初始化。</summary>
    public bool IsInitialized => isInitialized;

    /// <summary>加载结算配置并订阅 GameOver 事件。</summary>
    public void Initialize()
    {
        if (settlementConfig == null)
        {
            settlementConfig = Resources.Load<RunRewardSettlementSO>(GameConstants.ResourcePaths.RunRewardSettlement);
        }

        ServiceLocator.TryGet(out sessionTracker);
        if (sessionTracker == null)
        {
            sessionTracker = FindFirstObjectByType<RunSessionTracker>();
        }

        ServiceLocator.TryGet(out saveManager);
        GameEvents.SubscribeGameOver(OnGameOver);
        isInitialized = true;
    }

    /// <summary>每帧更新（当前无逻辑）。</summary>
    /// <param name="deltaTime">帧间隔时间（秒）。</param>
    public void Tick(float deltaTime) { }

    /// <summary>取消订阅并重置初始化状态。</summary>
    public void Shutdown()
    {
        GameEvents.UnsubscribeGameOver(OnGameOver);
        isInitialized = false;
    }

    /// <summary>
    /// 立即按当前时长与难度计算奖励（不写入存档）。
    /// </summary>
    /// <param name="difficultyLevel">难度等级。</param>
    /// <returns>计算结果。</returns>
    public RunRewardResult SettleNow(int difficultyLevel)
    {
        if (settlementConfig == null)
        {
            Debug.LogError("[RunRewardSettlementService] 缺少 RunRewardSettlementSO 配置。");
            return new RunRewardResult(0, 0, 0);
        }

        float duration = sessionTracker != null ? sessionTracker.SessionDurationSeconds : 0f;
        return settlementConfig.Calculate(duration, difficultyLevel);
    }

    /// <summary>GameOver 时执行完整结算、发放资源并保存。</summary>
    /// <param name="ctx">事件上下文。</param>
    private void OnGameOver(GameEventContext ctx)
    {
        if (settlementConfig == null || saveManager == null || saveManager.Current == null)
        {
            return;
        }

        int difficulty = ResolveDifficulty(saveManager.Current);
        float duration = sessionTracker != null ? sessionTracker.SessionDurationSeconds : 0f;
        RunRewardResult result = settlementConfig.Calculate(duration, difficulty);
        float rewardMultiplier = MapRuntimeContext.RewardMultiplier;
        long goldGranted = (long)Mathf.Max(0, Mathf.Round(result.Gold * rewardMultiplier));
        long diamondsGranted = (long)Mathf.Max(0, Mathf.Round(result.Diamonds * rewardMultiplier));

        if (ServiceLocator.TryGet(out ResourceManager resourceManager))
        {
            if (goldGranted > 0)
            {
                resourceManager.TryAdd(CurrencyType.Gold, goldGranted, ResourceChangeReason.RunSettlement, out _);
            }

            if (diamondsGranted > 0)
            {
                resourceManager.TryAdd(CurrencyType.Diamond, diamondsGranted, ResourceChangeReason.RunSettlement, out _);
            }
        }
        else
        {
            saveManager.Current.gold += goldGranted;
            saveManager.Current.diamonds += diamondsGranted;
        }

        if (saveManager.Current.statistics != null)
        {
            saveManager.Current.statistics.totalRuns++;
            saveManager.Current.statistics.totalPlayTimeSeconds += Mathf.RoundToInt(duration);
        }

        int cardDrawCount = settlementConfig.UpgradeCardDrawCount;
        List<UpgradeCardGrantEntry> cardGrants = null;
        if (cardDrawCount > 0)
        {
            string poolId = settlementConfig.UpgradeCardPoolConfigId;
            if (string.IsNullOrWhiteSpace(poolId))
            {
                poolId = UpgradeCardConstants.PoolIds.RunSettlement;
            }

            List<UpgradeCardGrantEntry> grants = null;
            bool cardsGranted = ServiceLocator.TryGet(out UpgradeCardManager upgradeCardManager) &&
                                upgradeCardManager.TryGrantFromPool(
                                    poolId,
                                    cardDrawCount,
                                    UpgradeCardRewardSource.RunSettlement,
                                    out grants);
            if (cardsGranted)
            {
                cardGrants = grants;
            }
            else
            {
                Debug.LogWarning(
                    $"[RunRewardSettlement] 配置了 {cardDrawCount} 张升级卡（pool={poolId}），" +
                    "但发放未成功，本局无卡奖励。");
            }
        }

        GameEvents.RaiseRunRewardSettled(this, new RunRewardSettledEventArgs(
            duration,
            result.Tier,
            difficulty,
            goldGranted,
            diamondsGranted,
            cardGrants));

        if (ServiceLocator.TryGet(out MetaRewardService metaRewardService))
        {
            metaRewardService.RecordSessionEnd();
        }

        saveManager.MarkDirty();
        saveManager.SaveImmediate();

        if (ServiceLocator.TryGet(out SkillUnlockService skillUnlockService))
        {
            skillUnlockService.RefreshMetaUnlocks();
        }

        if (ServiceLocator.TryGet(out ConfigManager config) && config.ShouldLog())
        {
            Debug.Log(
                $"[RunRewardSettlement] tier={result.Tier} duration={duration:F1}s " +
                $"difficulty={difficulty} eventRewardMult={rewardMultiplier:F2} " +
                $"gold+={goldGranted} diamonds+={diamondsGranted} " +
                $"cards+={cardGrants?.Count ?? 0}");
        }
    }

    /// <summary>从存档读取难度等级。</summary>
    /// <param name="save">存档数据。</param>
    /// <returns>难度等级（0~2）。</returns>
    private static int ResolveDifficulty(SaveData save)
    {
        if (save?.settings == null)
        {
            return 1;
        }

        return Mathf.Clamp(save.settings.gameDifficulty, 0, 2);
    }
}
