using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Meta 奖励页 Presenter：在线、离线、抽奖、通关奖励领取入口。
/// </summary>
public class MetaRewardPagePanel : MonoBehaviour, IPopupPanel
{
    [SerializeField] private GameObject root;

    /// <summary>
    /// 进出场过渡（docs/TODO.md 缺陷 18）。为空 = 场景还没跑过
    /// <c>Attack Barbarians → UI → Add Popup Transitions In MainScene</c>，此时显隐退回直接 <c>SetActive</c>。
    /// </summary>
    [SerializeField] private UiPanelTransition transition;

    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button closeButton;

    [Header("Reward Rows")]
    [SerializeField] private GeneralRewardCardPanel onlineReward;
    [SerializeField] private GeneralRewardCardPanel offlineReward;
    [SerializeField] private GeneralRewardCardPanel lotteryReward;
    [SerializeField] private GeneralRewardCardPanel stageReward;

    /// <summary>弹层关闭时触发。</summary>
    public event Action Closed;

    /// <summary>倒计时自刷新协程句柄，弹层关闭时为 null。</summary>
    private Coroutine countdownTicker;

    /// <summary>绑定关闭按钮与各奖励行点击，默认隐藏。</summary>
    private void Awake()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Hide);
        }

        BindRow(onlineReward, MainSceneAction.OnlineReward);
        BindRow(offlineReward, MainSceneAction.OfflineReward);
        BindRow(lotteryReward, MainSceneAction.LuckyDraw);
        BindRow(stageReward, MainSceneAction.StageReward);
        Hide();
    }

    /// <summary>解绑关闭按钮与奖励行事件。</summary>
    private void OnDestroy()
    {
        UnbindRow(onlineReward);
        UnbindRow(offlineReward);
        UnbindRow(lotteryReward);
        UnbindRow(stageReward);

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Hide);
        }
    }

    /// <summary>整页被重新激活回来时补刷一次：协程与倒计时在页面关闭期间是停着的。</summary>
    private void OnEnable()
    {
        if (root != null && root.activeSelf)
        {
            Refresh();
            StartCountdownTicker();
        }
    }

    /// <summary>
    /// 整页被关掉时顺手收口：切页面只把战斗页整体 SetActive(false)（MainSceneView.cs:153 ShowPage），
    /// root.activeSelf 仍是 true。不收口的话回主城它会带着关掉的倒计时自己弹回来，
    /// 而 <see cref="Show"/> 里没有「已经开着就跳过」的判断，倒计时协程会被叠第二遍。
    /// </summary>
    private void OnDisable()
    {
        if (root != null && root.activeSelf)
        {
            Hide();
        }
    }

    /// <summary>显示 Meta 奖励页并刷新四条奖励状态。</summary>
    public void Show()
    {
        if (root != null)
        {
            root.SetActive(true);
        }

        Refresh();
        StartCountdownTicker();
        transition?.PlayShow();
    }

    /// <summary>弹窗是否开着（<see cref="IPopupPanel"/>）：以 root 的激活态为准，供切页统一收口判定。</summary>
    public bool IsPopupOpen => root != null && root.activeSelf;

    /// <summary>关闭弹窗（<see cref="IPopupPanel"/>）：等价于 <see cref="Hide"/>。</summary>
    public void ClosePopup() => Hide();

    /// <summary>隐藏 Meta 奖励页并触发 <see cref="Closed"/>：状态与事件立即处理，只有 root 的停用交给退场动画。</summary>
    public void Hide()
    {
        if (root != null)
        {
            if (transition != null && root.activeSelf)
            {
                transition.PlayHide(DeactivateRoot);
            }
            else
            {
                transition?.SnapHidden();
                root.SetActive(false);
            }
        }

        StopCountdownTicker();
        Closed?.Invoke();
    }

    /// <summary>退场动画播完后停用 root（root 是常驻宿主下的显隐子节点，不能整层关宿主，见 builder 规约）。</summary>
    private void DeactivateRoot()
    {
        if (root != null)
        {
            root.SetActive(false);
        }
    }

    /// <summary>启动倒计时自刷新协程（Fix-6：服务侧不广播，弹层开着时由 UI 按秒刷）。</summary>
    private void StartCountdownTicker()
    {
        if (countdownTicker == null)
        {
            countdownTicker = StartCoroutine(CountdownRoutine());
        }
    }

    /// <summary>停掉倒计时自刷新协程。</summary>
    private void StopCountdownTicker()
    {
        if (countdownTicker != null)
        {
            StopCoroutine(countdownTicker);
            countdownTicker = null;
        }
    }

    /// <summary>每秒刷新四条奖励的倒计时与红点；用 Realtime 以匹配按 UTC 计算的奖励计时。</summary>
    private IEnumerator CountdownRoutine()
    {
        var wait = new WaitForSecondsRealtime(1f);
        while (root != null && root.activeInHierarchy)
        {
            yield return wait;
            Refresh();
        }

        countdownTicker = null;
    }

    /// <summary>刷新在线/离线/抽奖/通关奖励文案与红点。</summary>
    public void Refresh()
    {
        if (!ServiceLocator.TryGet(out MetaRewardService meta))
        {
            return;
        }

        bool canOnline = meta.CanClaimOnlineReward(out _);
        bool canOffline = meta.CanClaimOfflineReward(out _, out _);
        bool canLottery = meta.CanClaimLottery(out _);
        bool canStage = meta.CanClaimStageReward(out _);

        onlineReward?.SetDisplay("在线奖励", meta.GetOnlineTimerText(), canOnline ? "可领取" : "累计中");
        offlineReward?.SetDisplay("离线收益", meta.GetOfflineTimerText(), canOffline ? "可领取" : "累计中");
        lotteryReward?.SetDisplay("幸运抽奖", meta.GetLotteryTimerText(), BuildLotteryStatus(meta, canLottery));
        stageReward?.SetDisplay("通关奖励", meta.GetStageRewardTimerText(), canStage ? "可领取" : "冷却中");

        onlineReward?.SetRedDot(canOnline);
        offlineReward?.SetRedDot(canOffline);
        lotteryReward?.SetRedDot(canLottery);
        stageReward?.SetRedDot(canStage);
    }

    /// <summary>拼抽奖行状态文案：免费/冷却 + 多抽次数 + 保底进度。</summary>
    /// <param name="meta">Meta 奖励服务。</param>
    /// <param name="canLottery">本次是否可免费抽。</param>
    /// <returns>状态文案。</returns>
    /// <remarks>保底差几抽是玩家决定要不要继续攒的唯一依据，藏在别处不会有人去点。</remarks>
    private static string BuildLotteryStatus(MetaRewardService meta, bool canLottery)
    {
        string status = canLottery ? "免费" : "冷却中";
        if (meta.LotteryDrawCount > 1)
        {
            status = $"{meta.LotteryDrawCount}连抽·{status}";
        }

        string pityText = meta.GetLotteryPityText();
        if (!string.IsNullOrEmpty(pityText))
        {
            status = $"{status}·{pityText}";
        }

        return status;
    }

    /// <summary>尝试领取指定 Meta 奖励并更新状态栏提示。</summary>
    /// <param name="action">奖励动作标识。</param>
    /// <returns>已处理返回 <c>true</c>，未识别动作返回 <c>false</c>。</returns>
    public bool TryHandleAction(MainSceneAction action)
    {
        if (!ServiceLocator.TryGet(out MetaRewardService meta))
        {
            SetStatus("奖励系统未就绪");
            return false;
        }

        bool success = action switch
        {
            MainSceneAction.OnlineReward => meta.TryClaimOnlineReward(),
            MainSceneAction.OfflineReward => meta.TryClaimOfflineReward(),
            MainSceneAction.LuckyDraw => meta.TryClaimLottery(),
            MainSceneAction.StageReward => meta.TryClaimStageReward(),
            _ => false,
        };

        if (!success)
        {
            SetStatus(action switch
            {
                MainSceneAction.OnlineReward => "在线时长不足，继续游玩后可领取",
                MainSceneAction.OfflineReward => "离线收益尚未达到领取条件",
                MainSceneAction.LuckyDraw => "抽奖冷却中",
                MainSceneAction.StageReward => "通关奖励冷却中",
                _ => "暂不可领取",
            });
            return true;
        }

        SetStatus("升级卡奖励已发放");
        Refresh();
        return true;
    }

    /// <summary>更新页内状态提示文案。</summary>
    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message ?? string.Empty;
        }
    }

    /// <summary>绑定奖励行点击事件。</summary>
    private void BindRow(GeneralRewardCardPanel row, MainSceneAction action)
    {
        if (row == null)
        {
            return;
        }

        row.Clicked += OnRowClicked;
    }

    /// <summary>解绑奖励行点击事件。</summary>
    private void UnbindRow(GeneralRewardCardPanel row)
    {
        if (row != null)
        {
            row.Clicked -= OnRowClicked;
        }
    }

    /// <summary>奖励行点击后尝试领取。</summary>
    private void OnRowClicked(MainSceneAction action)
    {
        TryHandleAction(action);
    }
}
