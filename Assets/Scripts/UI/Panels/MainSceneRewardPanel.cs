using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// MainScene 奖励行：在线、通关、离线收益。
/// </summary>
public class MainSceneRewardPanel : MonoBehaviour
{
    [SerializeField] private GeneralRewardCardPanel onlineReward;
    [SerializeField] private GeneralRewardCardPanel stageReward;
    [SerializeField] private GeneralRewardCardPanel offlineReward;

    /// <summary>奖励行卡片被点击时触发。</summary>
    public event Action<MainSceneAction> RewardClicked;

    /// <summary>倒计时自刷新协程句柄，面板隐藏时为 null。</summary>
    private Coroutine countdownTicker;

    /// <summary>绑定各奖励 Widget 点击事件。</summary>
    private void Awake()
    {
        if (onlineReward != null)
        {
            onlineReward.Clicked += OnRewardClicked;
        }

        if (stageReward != null)
        {
            stageReward.Clicked += OnRewardClicked;
        }

        if (offlineReward != null)
        {
            offlineReward.Clicked += OnRewardClicked;
        }
    }

    /// <summary>解绑各奖励 Widget 点击事件。</summary>
    private void OnDestroy()
    {
        if (onlineReward != null)
        {
            onlineReward.Clicked -= OnRewardClicked;
        }

        if (stageReward != null)
        {
            stageReward.Clicked -= OnRewardClicked;
        }

        if (offlineReward != null)
        {
            offlineReward.Clicked -= OnRewardClicked;
        }
    }

    /// <summary>面板可见时启动倒计时自刷新（Fix-6：服务侧不广播，UI 自己按秒刷）。</summary>
    private void OnEnable()
    {
        if (countdownTicker == null)
        {
            countdownTicker = StartCoroutine(CountdownRoutine());
        }
    }

    /// <summary>面板隐藏时停掉倒计时协程，避免离屏空转。</summary>
    private void OnDisable()
    {
        if (countdownTicker != null)
        {
            StopCoroutine(countdownTicker);
            countdownTicker = null;
        }
    }

    /// <summary>每秒刷新一次三条奖励的倒计时与红点；用 Realtime 以匹配按 UTC 计算的奖励计时。</summary>
    private IEnumerator CountdownRoutine()
    {
        var wait = new WaitForSecondsRealtime(1f);
        while (true)
        {
            yield return wait;
            Refresh();
            ApplyRedDots();
        }
    }

    /// <summary>从 <see cref="MetaRewardService"/> 刷新在线/通关/离线奖励文案。</summary>
    public void Refresh()
    {
        if (!ServiceLocator.TryGet(out MetaRewardService meta))
        {
            onlineReward?.SetDisplay("在线奖励", "--:--:--", "未就绪");
            stageReward?.SetDisplay("通关奖励", "--:--:--", "未就绪");
            offlineReward?.SetDisplay("离线收益", "--:--:--", "未就绪");
            return;
        }

        bool canOnline = meta.CanClaimOnlineReward(out _);
        bool canOffline = meta.CanClaimOfflineReward(out _, out _);
        bool canStage = meta.CanClaimStageReward(out _);

        onlineReward?.SetDisplay("在线奖励", meta.GetOnlineTimerText(), canOnline ? "可领取" : "累计中");
        stageReward?.SetDisplay("通关奖励", meta.GetStageRewardTimerText(), canStage ? "可领取" : "冷却中");
        offlineReward?.SetDisplay("离线收益", meta.GetOfflineTimerText(), canOffline ? "可领取" : "累计中");
    }

    /// <summary>根据可领取状态刷新三条奖励的红点。</summary>
    public void ApplyRedDots()
    {
        if (!ServiceLocator.TryGet(out MetaRewardService meta))
        {
            return;
        }

        onlineReward?.SetRedDot(meta.CanClaimOnlineReward(out _));
        stageReward?.SetRedDot(meta.CanClaimStageReward(out _));
        offlineReward?.SetRedDot(meta.CanClaimOfflineReward(out _, out _));
    }

    /// <summary>将 Widget 点击转发为奖励动作事件。</summary>
    private void OnRewardClicked(MainSceneAction action)
    {
        RewardClicked?.Invoke(action);
    }
}
