using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 升级卡背包筛选页签。
/// </summary>
/// <remarks>
/// 声明序从 0 连续，builder 里 <c>enumValueIndex = (int)value</c> 的写法成立。
/// </remarks>
public enum UpgradeCardBagFilter
{
    /// <summary>全部升级卡。</summary>
    All = 0,
    /// <summary>技能升级卡（含通用技能卡）。</summary>
    Skill = 1,
    /// <summary>属性升级卡（含通用属性卡）。</summary>
    Attribute = 2,
}

/// <summary>
/// 升级卡背包面板：按技能 / 属性筛选查看库存，逐张使用升级卡。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>是。PanelId = <see cref="GameConstants.UiPanelIds.UpgradeCardBag"/>。</para>
/// <para><b>场景接线：</b>由 <c>UpgradeCardBagPanelBuilder</c> 生成在 MainScene 的
/// <c>BattlePagePanelRoot</c> 下，由 <c>MainSceneBattlePageView</c> 的卡包入口 <c>Show()</c>，见 docs/TODO.md Fix-6。</para>
/// <para><b>职责边界：</b>库存读取走 <see cref="UpgradeCardManager.GetCardCount"/> 与
/// <see cref="UpgradeCardManager.GetAllUpgradeCards"/>，用卡走
/// <see cref="UpgradeCardManager.TryUseCard(string, out string)"/>；本面板不直接读写 <see cref="SaveData"/>。</para>
/// <para><b>通用卡</b>（<see cref="UpgradeCardCategory.GenericSkill"/> /
/// <see cref="UpgradeCardCategory.GenericAttribute"/>）在发放时已随机展开，库存里正常为 0，
/// 因此仍列出但不可使用，避免「卡去哪了」的疑问。</para>
/// </remarks>
public class UpgradeCardBagPanelUI : UiPanelBase
{
    [Header("Display")]
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text emptyHintText;
    [SerializeField] private Button closeButton;

    [Header("Filter")]
    [SerializeField] private Button allFilterButton;
    [SerializeField] private Button skillFilterButton;
    [SerializeField] private Button attributeFilterButton;
    [SerializeField] private TMP_Text allFilterLabel;
    [SerializeField] private TMP_Text skillFilterLabel;
    [SerializeField] private TMP_Text attributeFilterLabel;

    [Header("Grid")]
    [SerializeField] private ScrollRect cardScrollRect;
    [SerializeField] private RectTransform cardGridRoot;
    [SerializeField] private UpgradeCardBagItemView cardItemPrefab;

    /// <summary>当前已实例化的格子。</summary>
    private readonly List<UpgradeCardBagItemView> spawnedItems = new List<UpgradeCardBagItemView>(16);

    /// <summary>当前筛选页签。</summary>
    private UpgradeCardBagFilter filter = UpgradeCardBagFilter.All;

    /// <summary>格子模板未接线时只报一次错的标记。</summary>
    private bool gridWarningLogged;

    /// <summary>绑定关闭与筛选按钮。</summary>
    protected override void Awake()
    {
        base.Awake();

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        if (allFilterButton != null)
        {
            allFilterButton.onClick.AddListener(() => SetFilter(UpgradeCardBagFilter.All));
        }

        if (skillFilterButton != null)
        {
            skillFilterButton.onClick.AddListener(() => SetFilter(UpgradeCardBagFilter.Skill));
        }

        if (attributeFilterButton != null)
        {
            attributeFilterButton.onClick.AddListener(() => SetFilter(UpgradeCardBagFilter.Attribute));
        }
    }

    /// <summary>销毁动态生成的格子。</summary>
    private void OnDestroy()
    {
        ClearItems();
    }

    /// <summary>订阅发放与用卡事件；面板由整页激活回来时补一次刷新。</summary>
    private void OnEnable()
    {
        GameEvents.SubscribeUpgradeCardGranted(OnUpgradeCardsChanged);
        GameEvents.SubscribeUpgradeCardUsed(OnUpgradeCardsChanged);

        // root 还开着却刚被整页 SetActive(false)→true 过：期间的 Granted/Used 全丢了，这里补刷一次。
        if (IsRootActive)
        {
            RefreshAll();
        }
    }

    /// <summary>取消订阅；整页被关掉时顺手收口面板，否则回主城它会带着旧数据自己弹回来。</summary>
    private void OnDisable()
    {
        GameEvents.UnsubscribeUpgradeCardGranted(OnUpgradeCardsChanged);
        GameEvents.UnsubscribeUpgradeCardUsed(OnUpgradeCardsChanged);

        // 宿主在 BattlePagePanelRoot 之下，切页面只把整页 SetActive(false)（MainSceneView.cs:163），
        // root.activeSelf 仍是 true。不收口的话：回主城面板自动弹回，且 Show() 因
        // IsVisible && IsRootActive 直接 return（UiPanelBase.cs:58），点入口再没反应。
        if (IsRootActive)
        {
            ForceHideImmediate();
        }
    }

    /// <summary>显示时按当前筛选刷新格子。</summary>
    protected override void OnShow()
    {
        RefreshAll();
    }

    /// <summary>切换筛选页签并刷新。</summary>
    /// <param name="next">目标页签。</param>
    public void SetFilter(UpgradeCardBagFilter next)
    {
        if (filter == next)
        {
            return;
        }

        filter = next;
        PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
        RefreshAll();
    }

    /// <summary>刷新汇总文案、页签选中态与格子列表。</summary>
    private void RefreshAll()
    {
        RefreshFilterLabels();

        if (!ServiceLocator.TryGet(out UpgradeCardManager manager) || manager == null)
        {
            SetSummary("升级卡系统未就绪");
            ClearItems();
            SetEmptyHint("背包暂不可用");
            return;
        }

        List<UpgradeCardSO> cards = CollectCards(manager);
        SetSummary(BuildSummary(manager));
        PopulateItems(manager, cards);
    }

    /// <summary>按当前筛选取出待展示的卡片，有库存的排前、同组内按配置 ID 稳定排序。</summary>
    /// <param name="manager">升级卡管理器。</param>
    private List<UpgradeCardSO> CollectCards(UpgradeCardManager manager)
    {
        IReadOnlyList<UpgradeCardSO> all = manager.GetAllUpgradeCards();
        var cards = new List<UpgradeCardSO>(all?.Count ?? 0);
        if (all == null)
        {
            return cards;
        }

        for (int i = 0; i < all.Count; i++)
        {
            UpgradeCardSO card = all[i];
            if (card == null || !MatchFilter(card))
            {
                continue;
            }

            cards.Add(card);
        }

        cards.Sort((a, b) =>
        {
            int countCompare = manager.GetCardCount(b.ConfigId).CompareTo(manager.GetCardCount(a.ConfigId));
            return countCompare != 0
                ? countCompare
                : string.Compare(a.ConfigId, b.ConfigId, StringComparison.Ordinal);
        });

        return cards;
    }

    /// <summary>判断卡片是否属于当前筛选页签（通用卡跟随其具体类别）。</summary>
    /// <param name="card">升级卡配置。</param>
    private bool MatchFilter(UpgradeCardSO card)
    {
        switch (filter)
        {
            case UpgradeCardBagFilter.Skill:
                return card.Category == UpgradeCardCategory.Skill || card.Category == UpgradeCardCategory.GenericSkill;

            case UpgradeCardBagFilter.Attribute:
                return card.Category == UpgradeCardCategory.Attribute ||
                       card.Category == UpgradeCardCategory.GenericAttribute;

            default:
                return true;
        }
    }

    /// <summary>实例化并填充格子；模板未接线时报一次错并退回空提示（不静默空转）。</summary>
    /// <param name="manager">升级卡管理器。</param>
    /// <param name="cards">待展示的卡片列表。</param>
    private void PopulateItems(UpgradeCardManager manager, List<UpgradeCardSO> cards)
    {
        ClearItems();

        if (cardItemPrefab == null || cardGridRoot == null)
        {
            LogMissingGridOnce();
            SetEmptyHint("背包格子未接线");
            return;
        }

        int ownedKinds = 0;
        for (int i = 0; i < cards.Count; i++)
        {
            UpgradeCardSO card = cards[i];
            int owned = manager.GetCardCount(card.ConfigId);
            if (owned > 0)
            {
                ownedKinds++;
            }

            UpgradeCardBagItemView item = Instantiate(cardItemPrefab, cardGridRoot);
            item.gameObject.SetActive(true);
            item.SetData(card, owned, ResolveLevelDescription(manager, card), owned > 0 && !UpgradeCardManager.IsGenericCategory(card.Category));
            item.UseClicked += OnUseCardClicked;
            spawnedItems.Add(item);
        }

        cardItemPrefab.gameObject.SetActive(false);
        LayoutRebuilder.ForceRebuildLayoutImmediate(cardGridRoot);
        ResetScrollPosition();
        SetEmptyHint(ownedKinds > 0 ? string.Empty : "背包里还没有升级卡");
    }

    /// <summary>拼接汇总文案（按全量卡表统计，不随筛选变化）。</summary>
    /// <param name="manager">升级卡管理器。</param>
    private static string BuildSummary(UpgradeCardManager manager)
    {
        IReadOnlyList<UpgradeCardSO> all = manager.GetAllUpgradeCards();
        int total = 0;
        int skillKinds = 0;
        int attributeKinds = 0;
        if (all == null)
        {
            return "共持有 0 张";
        }

        for (int i = 0; i < all.Count; i++)
        {
            UpgradeCardSO card = all[i];
            if (card == null)
            {
                continue;
            }

            int count = manager.GetCardCount(card.ConfigId);
            if (count <= 0)
            {
                continue;
            }

            total += count;
            if (card.Category == UpgradeCardCategory.Attribute || card.Category == UpgradeCardCategory.GenericAttribute)
            {
                attributeKinds++;
            }
            else
            {
                skillKinds++;
            }
        }

        return $"共持有 {total} 张 · 技能 {skillKinds} 种 · 属性 {attributeKinds} 种";
    }

    /// <summary>解析格子上的养成等级文案。</summary>
    /// <param name="manager">升级卡管理器。</param>
    /// <param name="card">升级卡配置。</param>
    private static string ResolveLevelDescription(UpgradeCardManager manager, UpgradeCardSO card)
    {
        switch (card.Category)
        {
            case UpgradeCardCategory.Skill:
                return ResolveSkillLevelText(manager, card);

            case UpgradeCardCategory.Attribute:
                return ResolveAttributeLevelText(manager, card);

            default:
                return "发放时自动展开";
        }
    }

    /// <summary>技能卡的等级文案；取不到技能配置时退回裸等级。</summary>
    /// <param name="manager">升级卡管理器。</param>
    /// <param name="card">升级卡配置。</param>
    private static string ResolveSkillLevelText(UpgradeCardManager manager, UpgradeCardSO card)
    {
        int level = manager.GetSkillLevel(card.SkillConfigId);
        if (string.IsNullOrWhiteSpace(card.SkillConfigId) ||
            !ServiceLocator.TryGet(out ConfigManager config) ||
            !config.TryGetSkill(card.SkillConfigId, out SkillDataSO skill) ||
            skill == null)
        {
            return $"Lv.{level}";
        }

        return $"Lv.{level}/{skill.MaxLevel}";
    }

    /// <summary>
    /// 属性卡的累计等级文案。带上 <see cref="UpgradeCardSO.MaxLevel"/> 是为了让「到顶」
    /// 在 UI 上看得见 —— 用卡到顶时卡会原路退回，不显示上限的话玩家只会觉得点了没反应。
    /// </summary>
    /// <param name="manager">升级卡管理器。</param>
    /// <param name="card">升级卡配置。</param>
    private static string ResolveAttributeLevelText(UpgradeCardManager manager, UpgradeCardSO card)
    {
        int level = manager.GetAttributeBaseLevel(card.TargetStat);
        int maxLevel = card.MaxLevel;
        return level >= maxLevel
            ? $"累计 {level}/{maxLevel} 级 · 已满"
            : $"累计 {level}/{maxLevel} 级";
    }

    /// <summary>使用一张升级卡并把结果写进状态文案。</summary>
    /// <param name="cardConfigId">被使用的卡片配置 ID。</param>
    private void OnUseCardClicked(string cardConfigId)
    {
        PlayUiSfx(GameConstants.AudioIds.SfxUiConfirm);
        if (!ServiceLocator.TryGet(out UpgradeCardManager manager) || manager == null)
        {
            SetStatus("升级卡系统未就绪");
            return;
        }

        bool success = manager.TryUseCard(cardConfigId, out string message);
        SetStatus(string.IsNullOrEmpty(message)
            ? (success ? "升级卡已使用" : "使用升级卡失败")
            : message);

        // 不再调 RefreshAll：成功时 UpgradeCardManager 会同步广播 UpgradeCardUsed（UpgradeCardManager.cs:189），
        // 本面板的 OnUpgradeCardsChanged 已刷新一轮；再刷就是整表重建两遍。失败时库存没变，无需刷新。
    }

    /// <summary>关闭背包面板。</summary>
    private void OnCloseClicked()
    {
        PlayUiSfx(GameConstants.AudioIds.SfxUiClick);
        Hide();
        GameEvents.RaiseUiPanelClosed(this, GameConstants.UiPanelIds.UpgradeCardBag);
    }

    /// <summary>库存或等级变化时刷新格子；面板没开着就什么都不做（订阅在常驻激活的宿主上，离屏时不白重建）。</summary>
    /// <remarks>用 <see cref="UiPanelBase.IsRootActive"/>（读 <c>root.activeSelf</c>，见
    /// <c>UiPanelBase.cs:53</c>）而不是 <c>IsVisible</c>：后者是 <c>Show()</c> / <c>Hide()</c> 维护的独立标记
    /// （<c>UiPanelBase.cs:64</c>），与宿主实际显隐可能不同步，而 builder 的显隐本来就落在序列化的 <c>root</c> 子节点上。</remarks>
    /// <param name="ctx">游戏事件上下文。</param>
    private void OnUpgradeCardsChanged(GameEventContext ctx)
    {
        if (IsRootActive)
        {
            RefreshAll();
        }
    }

    /// <summary>刷新三个页签的选中态配色。</summary>
    private void RefreshFilterLabels()
    {
        ApplyFilterLabel(allFilterLabel, filter == UpgradeCardBagFilter.All);
        ApplyFilterLabel(skillFilterLabel, filter == UpgradeCardBagFilter.Skill);
        ApplyFilterLabel(attributeFilterLabel, filter == UpgradeCardBagFilter.Attribute);
    }

    /// <summary>按选中态给页签文案上色。</summary>
    /// <param name="label">页签文案。</param>
    /// <param name="selected">是否选中。</param>
    private static void ApplyFilterLabel(TMP_Text label, bool selected)
    {
        if (label != null)
        {
            label.color = selected ? UiTechWastelandPalette.TextPrimary : UiTechWastelandPalette.TextSecondary;
        }
    }

    /// <summary>销毁已实例化的格子并解除回发。</summary>
    /// <remarks>先 <c>SetActive(false)</c> 再 <c>Destroy</c>：<c>Destroy</c> 要等帧末才生效，
    /// 而 <see cref="PopulateItems"/> 紧接着就 <c>ForceRebuildLayoutImmediate</c>，不停用的话
    /// GridLayout 会按「旧格 + 新格」算高度，新列表先被顶下一屏再回正。</remarks>
    private void ClearItems()
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            UpgradeCardBagItemView item = spawnedItems[i];
            if (item == null)
            {
                continue;
            }

            item.UseClicked -= OnUseCardClicked;
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
        }

        spawnedItems.Clear();
    }

    /// <summary>把滚动视图复位到顶部。</summary>
    private void ResetScrollPosition()
    {
        if (cardScrollRect == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();
        cardScrollRect.verticalNormalizedPosition = 1f;
    }

    /// <summary>设置空提示文案并按需显隐。</summary>
    /// <param name="message">提示文案，空串时隐藏。</param>
    private void SetEmptyHint(string message)
    {
        if (emptyHintText == null)
        {
            return;
        }

        emptyHintText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        emptyHintText.text = message ?? string.Empty;
    }

    /// <summary>更新汇总文案。</summary>
    /// <param name="message">汇总文本。</param>
    private void SetSummary(string message)
    {
        if (summaryText != null)
        {
            summaryText.text = message ?? string.Empty;
        }
    }

    /// <summary>更新状态提示文案。</summary>
    /// <param name="message">提示文本。</param>
    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message ?? string.Empty;
        }
    }

    /// <summary>格子模板未接线时只报一次错，避免每次刷新刷日志。</summary>
    private void LogMissingGridOnce()
    {
        if (gridWarningLogged)
        {
            return;
        }

        gridWarningLogged = true;
        Debug.LogError("[UpgradeCardBagPanelUI] 背包格子模板未绑定，卡列表不会显示。" +
                       "请执行 Attack Barbarians → UI → Build Upgrade Card Bag Panel In MainScene。");
    }
}
