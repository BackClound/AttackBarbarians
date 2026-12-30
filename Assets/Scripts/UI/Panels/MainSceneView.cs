using System;
using UnityEngine;

/// <summary>
/// MainScene UI 根 Presenter：底栏导航、页面切换，委托各子页面处理业务。
/// </summary>
/// <remarks>
/// <para><b>层级：</b></para>
/// <code>
/// MainSceneUI [MainSceneView]
/// ├── BattlePagePanelRoot [MainSceneBattlePageView]
/// │   ├── SpaceCityBackground（全屏，可出血刘海区）
/// │   └── SafeAreaRoot [UiSafeAreaFitter + 底栏预留 inset]
/// ├── ShopPageRoot [ShopSceneView]
/// │   ├── ShopPageBackground
/// │   └── SafeAreaRoot
/// │       ├── ShopTopBar（固定）
/// │       ├── ShopScrollHost（仅此区域 ScrollView）
/// │       └── ShopStatusBar（固定）
/// ├── TechPageRoot [TechSceneView]
/// │   ├── PageBackground
/// │   └── SafeAreaRoot
/// │       ├── PathSection（60% 路径列表，纵滑）
/// │       ├── CardBagSection（40% 解锁卡背包，纵滑）
/// │       └── TechStatusBar
/// ├── BottomNav（BottomStretch，不随 ScrollView 滚动）
/// └── PopupLayerRoot（常驻弹窗层，排在 BottomNav 之后，见类注释下的「弹窗层」段）
/// </code>
/// <para><b>弹窗层（docs/TODO.md 缺陷 15）：</b>六个弹窗宿主过去挂在页面根下 ——
/// 主城四个在 <c>BattlePagePanelRoot</c> 下（切页连带把弹窗 <c>SetActive(false)</c>，但面板自己记的
/// 可见状态没清，于是「切走再切回来弹窗带着旧数据自己弹回来」「再点入口没反应」），
/// 商城两个在默认隐藏的 <c>ShopPageRoot</c> 下（首次进商城页之前 <c>Awake</c> 与订阅压根没发生）。
/// 现在两者都提到本节点下的 <c>PopupLayerRoot</c>：常驻激活、与 <c>BottomNav</c> 同级且排在它之后，
/// 显隐不再受页面切换影响，改由 <see cref="ShowPage"/> 遍历 <see cref="IPopupPanel"/> 统一收口。</para>
/// </remarks>
public class MainSceneView : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private Canvas canvas;

    [Header("Pages")]
    [SerializeField] private MainSceneBattlePageView battlePage;
    [SerializeField] private ShopSceneView shopPage;
    [SerializeField] private TechSceneView techPage;
    [SerializeField] private MainScenePage currentPage = MainScenePage.Home;

    [Header("Shared")]
    [SerializeField] private MainSceneCardPanel bottomNavCardPanel;

    /// <summary>
    /// 常驻弹窗层节点。为空表示还没跑 <c>Attack Barbarians → UI → Consolidate Popup Layer In MainScene</c>，
    /// 此时弹窗仍挂在页面根下、靠各自 <c>OnDisable</c> 自收口（Fix-10 的兜底），行为与改动前一致。
    /// </summary>
    [Header("Popup Layer")]
    [SerializeField] private GameObject popupLayer;

    /// <summary>页面内任意入口被点击时触发，供外部监听。</summary>
    public event Action<MainSceneAction> ActionClicked;

    private bool isSubscribed;

    /// <summary>弹窗层里的 <see cref="IPopupPanel"/> 缓存，首次收口时取一次（场景结构运行时不变）。</summary>
    private IPopupPanel[] popupPanels;

    /// <summary>绑定子页面与底栏事件，初始化默认页面显隐。</summary>
    private void Awake()
    {
        if (battlePage != null)
        {
            battlePage.ContentActionClicked += HandleAction;
        }

        if (bottomNavCardPanel != null)
        {
            bottomNavCardPanel.CardClicked += HandleAction;
        }

        if (shopPage != null)
        {
            shopPage.gameObject.SetActive(false);
        }

        if (techPage != null)
        {
            techPage.gameObject.SetActive(false);
        }

        if (battlePage != null)
        {
            battlePage.gameObject.SetActive(true);
        }

        ShowPage(currentPage, false);
    }

    /// <summary>解绑子页面与底栏事件。</summary>
    private void OnDestroy()
    {
        if (battlePage != null)
        {
            battlePage.ContentActionClicked -= HandleAction;
        }

        if (bottomNavCardPanel != null)
        {
            bottomNavCardPanel.CardClicked -= HandleAction;
        }
    }

    /// <summary>订阅游戏事件并全量刷新 UI。</summary>
    private void OnEnable()
    {
        TrySubscribeEvents();
        RefreshAll();
    }

    /// <summary>确保事件订阅并刷新展示。</summary>
    private void Start()
    {
        TrySubscribeEvents();
        RefreshAll();
    }

    /// <summary>取消所有 <see cref="GameEvents"/> 订阅。</summary>
    private void OnDisable()
    {
        if (!isSubscribed)
        {
            return;
        }

        GameEvents.UnsubscribeResourceChanged(OnGameEventRefresh);
        GameEvents.UnsubscribeDailyRewardClaimed(OnDailyRewardClaimed);
        GameEvents.UnsubscribeDailyRewardClaimFailed(OnDailyRewardClaimFailed);
        GameEvents.UnsubscribeDailyRewardStateChanged(OnGameEventRefresh);
        GameEvents.UnsubscribeAchievementProgressChanged(OnGameEventRefresh);
        GameEvents.UnsubscribeAchievementClaimed(OnGameEventRefresh);
        GameEvents.UnsubscribeShopPurchased(OnShopPurchased);
        GameEvents.UnsubscribeShopPurchaseFailed(OnShopPurchaseFailed);
        GameEvents.UnsubscribeAdRewardFailed(OnAdRewardFailed);
        GameEvents.UnsubscribeAdRewardCompleted(OnAdRewardCompleted);
        GameEvents.UnsubscribeUpgradeCardGranted(OnUpgradeCardGranted);
        GameEvents.UnsubscribeUpgradeCardUsed(OnUpgradeCardUsed);
        GameEvents.UnsubscribeBuffUnlockChanged(OnBuffUnlockChanged);
        isSubscribed = false;
    }

    /// <summary>刷新底栏选中态，并按当前页面刷新战斗页或商城页。</summary>
    public void RefreshAll()
    {
        bottomNavCardPanel?.SetNavTabSelected(MapPageToAction(currentPage));

        if (currentPage == MainScenePage.Shop)
        {
            shopPage?.RefreshAll();
            return;
        }

        if (currentPage == MainScenePage.Tech)
        {
            techPage?.RefreshAll();
            return;
        }

        battlePage?.RefreshAll();
    }

    /// <summary>切换底栏页面（战斗/商城等）并可选刷新。</summary>
    /// <param name="page">目标页面。</param>
    /// <param name="refresh">是否在切换后刷新数据。</param>
    public void ShowPage(MainScenePage page, bool refresh = true)
    {
        currentPage = page;
        bool isShop = page == MainScenePage.Shop;
        bool isTech = page == MainScenePage.Tech;
        bool isBattleHome = !isShop && !isTech;

        if (battlePage != null)
        {
            battlePage.gameObject.SetActive(isBattleHome);
        }

        if (shopPage != null)
        {
            shopPage.gameObject.SetActive(isShop);
        }

        if (techPage != null)
        {
            techPage.gameObject.SetActive(isTech);
        }

        // 弹窗宿主已提到常驻弹窗层，切页不再连带关掉它们，只能在这儿统一收口。
        CloseOpenPopups();

        bottomNavCardPanel?.SetNavTabSelected(MapPageToAction(page));

        if (!refresh)
        {
            return;
        }

        RefreshAll();

        if (isBattleHome)
        {
            battlePage?.SetStatus(string.Empty);
        }
    }

    /// <summary>
    /// 关掉弹窗层里所有还开着的弹窗（<c>docs/TODO.md</c> 缺陷 15 的根治半边）。
    /// </summary>
    /// <remarks>
    /// <para>只在 <c>popupLayer</c> 已接线时生效：没跑过 <c>UI → Consolidate Popup Layer In MainScene</c> 的
    /// 场景里弹窗还在页面根下，整页 <c>SetActive</c> 已经把它们关掉了，各面板的 <c>OnDisable</c> 自收口
    /// （Fix-10）会把状态清干净，这里不该也不能再多关一次。</para>
    /// <para>用 <c>GetComponentsInChildren&lt;IPopupPanel&gt;(true)</c> 现取现用一次后缓存：弹窗是场景里静态
    /// 摆好的，运行时不会增删；缓存也避开每次切页一遍遍历的开销。</para>
    /// </remarks>
    private void CloseOpenPopups()
    {
        if (popupLayer == null)
        {
            return;
        }

        if (popupPanels == null)
        {
            popupPanels = popupLayer.GetComponentsInChildren<IPopupPanel>(true);
        }

        for (int i = 0; i < popupPanels.Length; i++)
        {
            IPopupPanel panel = popupPanels[i];
            if (panel != null && panel.IsPopupOpen)
            {
                panel.ClosePopup();
            }
        }
    }

    /// <summary>统一处理底栏与内容区点击，分发页面切换或子页逻辑。</summary>
    private void HandleAction(MainSceneAction action)
    {
        ActionClicked?.Invoke(action);

        switch (action)
        {
            case MainSceneAction.Shop:
                PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
                ShowPage(MainScenePage.Shop);
                return;

            case MainSceneAction.Tech:
                PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
                ShowPage(MainScenePage.Tech);
                return;

            case MainSceneAction.Battle:
                PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
                ShowPage(MainScenePage.Home);
                return;

            case MainSceneAction.Characters:
            case MainSceneAction.Base:
                PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
                ShowPage(MainScenePage.Home);
                bottomNavCardPanel?.SetNavTabSelected(action);
                battlePage?.SetStatus(GetPendingNavMessage(action));
                Debug.Log($"[MainSceneView] {action} clicked.");
                return;
        }

        if (battlePage != null && battlePage.TryHandleAction(action))
        {
            return;
        }

        PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
        battlePage?.SetStatus(GetPendingNavMessage(action));
        Debug.Log($"[MainSceneView] {action} clicked.");
    }

    /// <summary>延迟订阅 GameEvents，避免 ServiceLocator 未就绪。</summary>
    private void TrySubscribeEvents()
    {
        if (isSubscribed || !ServiceLocator.TryGet(out EventBus _))
        {
            return;
        }

        GameEvents.SubscribeResourceChanged(OnGameEventRefresh);
        GameEvents.SubscribeDailyRewardClaimed(OnDailyRewardClaimed);
        GameEvents.SubscribeDailyRewardClaimFailed(OnDailyRewardClaimFailed);
        GameEvents.SubscribeDailyRewardStateChanged(OnGameEventRefresh);
        GameEvents.SubscribeAchievementProgressChanged(OnGameEventRefresh);
        GameEvents.SubscribeAchievementClaimed(OnGameEventRefresh);
        GameEvents.SubscribeShopPurchased(OnShopPurchased);
        GameEvents.SubscribeShopPurchaseFailed(OnShopPurchaseFailed);
        GameEvents.SubscribeAdRewardFailed(OnAdRewardFailed);
        GameEvents.SubscribeAdRewardCompleted(OnAdRewardCompleted);
        GameEvents.SubscribeUpgradeCardGranted(OnUpgradeCardGranted);
        GameEvents.SubscribeUpgradeCardUsed(OnUpgradeCardUsed);
        GameEvents.SubscribeBuffUnlockChanged(OnBuffUnlockChanged);
        isSubscribed = true;
    }

    /// <summary>资源/成就等事件触发时刷新当前可见页面。</summary>
    private void OnGameEventRefresh(GameEventContext ctx)
    {
        battlePage?.OnResourceChanged();
        if (currentPage == MainScenePage.Shop)
        {
            shopPage?.RefreshAll();
        }
        else if (currentPage == MainScenePage.Tech)
        {
            techPage?.RefreshAll();
        }
    }

    /// <summary>转发签到成功事件到战斗页。</summary>
    private void OnDailyRewardClaimed(GameEventContext ctx)
    {
        if (ctx.Payload is DailyRewardClaimedEventArgs args)
        {
            battlePage?.OnDailyRewardClaimed(args);
        }
    }

    /// <summary>转发签到失败消息到战斗页。</summary>
    private void OnDailyRewardClaimFailed(GameEventContext ctx)
    {
        if (ctx.Payload is DailyRewardClaimFailedEventArgs args)
        {
            battlePage?.OnDailyRewardClaimFailed(args.Message);
        }
    }

    /// <summary>按当前页面刷新商城或战斗页并显示购买结果。</summary>
    private void OnShopPurchased(GameEventContext ctx)
    {
        if (ctx.Payload is ShopPurchaseEventArgs args)
        {
            if (currentPage == MainScenePage.Shop)
            {
                shopPage?.RefreshAll();
            }
            else
            {
                battlePage?.OnShopPurchased(args);
            }
        }
    }

    /// <summary>按当前页面显示购买失败信息。</summary>
    private void OnShopPurchaseFailed(GameEventContext ctx)
    {
        if (ctx.Payload is ShopPurchaseFailedEventArgs args)
        {
            if (currentPage == MainScenePage.Shop)
            {
                shopPage?.RefreshAll();
            }
            else
            {
                battlePage?.OnShopPurchaseFailed(args.Message);
            }
        }
    }

    /// <summary>处理广告奖励失败并更新状态栏。</summary>
    private void OnAdRewardFailed(GameEventContext ctx)
    {
        if (ctx.Payload is not AdRewardFailedEventArgs args)
        {
            return;
        }

        if (currentPage == MainScenePage.Shop && args.Source == AdRewardSource.Shop)
        {
            return;
        }

        if (currentPage == MainScenePage.Shop && args.Source == AdRewardSource.AdTicket)
        {
            shopPage?.RefreshAll();
            return;
        }

        battlePage?.SetStatus(args.Message);
        battlePage?.OnResourceChanged();
    }

    /// <summary>升级卡发放后刷新战斗页并提示。</summary>
    private void OnUpgradeCardGranted(GameEventContext ctx)
    {
        if (ctx.Payload is not UpgradeCardGrantedEventArgs args)
        {
            return;
        }

        battlePage?.RefreshAll();
        if (args.Grants != null && args.Grants.Count > 0)
        {
            battlePage?.SetStatus($"获得升级卡：{args.Grants[0].DisplayName}");
        }
    }

    /// <summary>升级卡使用后刷新战斗页，让背包入口红点跟着库存走。</summary>
    private void OnUpgradeCardUsed(GameEventContext ctx)
    {
        if (ctx.Payload is not UpgradeCardUsedEventArgs args)
        {
            return;
        }

        battlePage?.RefreshAll();
        if (!string.IsNullOrWhiteSpace(args.EffectDescription))
        {
            battlePage?.SetStatus(args.EffectDescription);
        }
    }

    /// <summary>非商城页广告奖励完成后更新状态栏。</summary>
    private void OnAdRewardCompleted(GameEventContext ctx)
    {
        if (ctx.Payload is not AdRewardCompletedEventArgs args)
        {
            return;
        }

        if (currentPage == MainScenePage.Shop)
        {
            return;
        }

        string message = args.Source switch
        {
            AdRewardSource.AdTicket => "获得广告券",
            _ => "广告奖励已发放",
        };
        battlePage?.SetStatus(message);
        battlePage?.OnResourceChanged();
    }

    /// <summary>将页面枚举映射为底栏动作。</summary>
    private static MainSceneAction MapPageToAction(MainScenePage page) =>
        page switch
        {
            MainScenePage.Shop => MainSceneAction.Shop,
            MainScenePage.Characters => MainSceneAction.Characters,
            MainScenePage.Tech => MainSceneAction.Tech,
            MainScenePage.Base => MainSceneAction.Base,
            _ => MainSceneAction.Battle,
        };

    /// <summary>播放 UI 点击音效。</summary>
    private static void PlayUiSfx(string sfxId)
    {
        if (!string.IsNullOrWhiteSpace(sfxId))
        {
            GameEvents.RaiseAudioPlaySfx(null, sfxId);
        }
    }

    /// <summary>Buff 解锁变更后刷新科技页。</summary>
    private void OnBuffUnlockChanged(GameEventContext ctx)
    {
        if (currentPage == MainScenePage.Tech)
        {
            techPage?.RefreshAll();
        }
    }

    /// <summary>返回尚未接入功能的占位提示文案。</summary>
    private static string GetPendingNavMessage(MainSceneAction action) =>
        action switch
        {
            MainSceneAction.Characters => "角色入口已接入，待绑定角色养成面板",
            MainSceneAction.Base => "基地入口已接入，待绑定基地系统",
            _ => "功能入口已点击",
        };
}
