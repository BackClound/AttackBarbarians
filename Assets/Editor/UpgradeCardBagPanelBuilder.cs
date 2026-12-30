#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fix-6 场景接线：在 MainScene 里生成升级卡背包面板（筛选页签 + 卡格列表 + 使用按钮），
/// 并在左侧入口列补一个「卡包」按钮，绑定到 <see cref="MainSceneBattlePageView"/> 的 <c>upgradeCardBagPanel</c>。
/// </summary>
/// <remarks>
/// <para>
/// <b>为什么建在 MainScene：</b>库存与用卡逻辑都在 <c>UpgradeCardManager</c>（数据源
/// <c>SaveData.upgradeCardInventory</c>），但 <c>GetCardCount</c> / <c>GetAllUpgradeCards</c> 此前在 UI 层零消费者，
/// 主城也没有打开背包的入口。面板建在 <c>BattlePagePanelRoot</c> 下，与 Fix-5 的签到面板同层，
/// 由 <c>MainSceneBattlePageView.TryHandleAction(MainSceneAction.UpgradeCardBag)</c> 打开。
/// </para>
/// <para>
/// <b>不复用 TechBuffUnlockCardBagPanel：</b>那个面板类型硬绑 <c>BuffUnlockInventorySlot</c>，
/// 能复用的只有卡面组件 <see cref="UpgradeCardDisplayView"/>（本 builder 通过
/// <see cref="ShopCratePopupBuilder.BuildCardView"/> 生成它，不再抄第三份）。
/// </para>
/// <para>
/// <b>宿主/Root 分层：</b>沿用 <c>DailyRewardPanelBuilder</c> 的写法——组件挂在常驻激活的宿主节点上，
/// 显隐交给序列化的 <c>Root</c> 子节点，这样 <c>OnEnable</c> 的事件订阅在场景加载时即生效。
/// </para>
/// <para>
/// <b>入口按钮：</b>左侧列的 <c>GeneralCardPanel</c> 只在 <c>MainSceneCardPanel.Awake</c> 里从序列化的
/// <c>cards</c> 数组建缓存，所以新按钮必须写进那个数组；这里按 <c>Action</c> 去重后追加，不整表覆盖，
/// 避免抹掉用户手工加过的入口。
/// </para>
/// <para>正式 UI 资源未出图前全部用 <c>Image</c> + <c>TextMeshProUGUI</c> 纯色占位。</para>
/// </remarks>
public static class UpgradeCardBagPanelBuilder
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    /// <summary>背包面板宿主节点名，重复执行时按同名清理旧节点。</summary>
    public const string BagPanelNodeName = "UpgradeCardBagPanel";

    /// <summary>左侧入口列里「卡包」按钮的节点名。</summary>
    public const string BagEntryButtonName = "UpgradeCardBagButton";

    private const float PanelWidth = 980f;
    private const float PanelHeight = 1250f;
    private const float CellWidth = 430f;
    private const float CellHeight = 420f;
    private const float CardSize = 260f;

    private static readonly Color PanelBlue = Hex("#0C2A5A");
    private static readonly Color PanelDeep = Hex("#071632");
    private static readonly Color NeonBlue = Hex("#4DB7FF");
    private static readonly Color NeonGold = Hex("#FFD15A");
    private static readonly Color NeonGreen = Hex("#65FF9A");
    private static readonly Color TextWhite = Hex("#F5FAFF");
    private static readonly Color TextDim = Hex("#9EC8FF");
    private static readonly Color Scrim = new Color(0f, 0f, 0f, 0.66f);

    /// <summary>菜单项可用性：MainScene 资产存在。</summary>
    [MenuItem("Attack Barbarians/UI/Build Upgrade Card Bag Panel In MainScene", true)]
    private static bool ValidateBuildInMainScene() => System.IO.File.Exists(MainScenePath);

    /// <summary>菜单：在 MainScene 搭建升级卡背包面板、补卡包入口，并绑定 MainSceneBattlePageView。</summary>
    [MenuItem("Attack Barbarians/UI/Build Upgrade Card Bag Panel In MainScene")]
    public static void BuildInMainScene()
    {
        Scene scene = GetOrOpenMainScene();
        if (!scene.IsValid())
        {
            Debug.LogError($"[UpgradeCardBagPanelBuilder] 无法打开场景 {MainScenePath}。");
            return;
        }

        MainSceneBattlePageView battlePage = UnityEngine.Object.FindFirstObjectByType<MainSceneBattlePageView>();
        if (battlePage == null)
        {
            Debug.LogError("[UpgradeCardBagPanelBuilder] 未找到 MainSceneBattlePageView，" +
                           "请先执行 Create MainScene 或 Refactor MainScene Page Structure。");
            return;
        }

        // 宿主挂到常驻弹窗层（docs/TODO.md 缺陷 15）：解析不到时按老结构退回 BattlePagePanelRoot。
        UpgradeCardBagPanelUI panel = CreateUpgradeCardBagPanel(
            PopupLayerEditorUtility.ResolvePopupLayerOrDefault(battlePage.transform));
        EnsureBagEntryButton(battlePage);
        WireBattlePage(battlePage, panel);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[UpgradeCardBagPanelBuilder] UpgradeCardBagPanel 已搭建，" +
                  "已绑定 MainSceneBattlePageView.upgradeCardBagPanel 并在左侧入口列补上卡包按钮。");
    }

    /// <summary>
    /// 创建背包面板（三个筛选页签 + 汇总 + 卡格 ScrollRect + 状态 / 关闭），宿主常驻激活、内部 Root 默认隐藏。
    /// </summary>
    /// <param name="battlePageRoot">宿主父节点，约定为常驻弹窗层 <c>PopupLayerRoot</c>（见 PopupLayerEditorUtility；解析不到时退回 <c>BattlePagePanelRoot</c>）。</param>
    /// <returns>新建的 <see cref="UpgradeCardBagPanelUI"/>；<paramref name="battlePageRoot"/> 为空时返回 null。</returns>
    public static UpgradeCardBagPanelUI CreateUpgradeCardBagPanel(RectTransform battlePageRoot)
    {
        if (battlePageRoot == null)
        {
            return null;
        }

        RemoveExistingChild(battlePageRoot, BagPanelNodeName);

        RectTransform host = CreateStretchHost(battlePageRoot, BagPanelNodeName);
        RectTransform root = CreateStretchHost(host, "Root");
        CreatePlainImage(root, "Scrim", Vector2.zero, Vector2.zero, Scrim, stretch: true);

        RectTransform panel = CreatePlainImage(
            root,
            "Panel",
            new Vector2(0f, 40f),
            new Vector2(PanelWidth, PanelHeight),
            PanelBlue,
            stretch: false).rectTransform;
        AddOutline(panel.gameObject, NeonBlue, 0.45f);

        CreateText(panel, "TitleText", "升级卡背包", 40, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 570f), new Vector2(620f, 56f));
        CreateText(panel, "SubtitleText", "UPGRADE CARD BAG", 20, NeonBlue, TextAlignmentOptions.Center, new Vector2(0f, 515f), new Vector2(620f, 34f));

        Button allButton = CreateButton(panel, "AllFilterButton", new Vector2(-300f, 450f), new Vector2(240f, 76f), "全部", PanelDeep);
        Button skillButton = CreateButton(panel, "SkillFilterButton", new Vector2(0f, 450f), new Vector2(240f, 76f), "技能卡", PanelDeep);
        Button attributeButton = CreateButton(panel, "AttributeFilterButton", new Vector2(300f, 450f), new Vector2(240f, 76f), "属性卡", PanelDeep);

        TMP_Text summaryText = CreateText(panel, "SummaryText", "共持有 0 张", 24, NeonGreen, TextAlignmentOptions.Center, new Vector2(0f, 370f), new Vector2(860f, 40f));

        ScrollRect scroll = CreateCardScroll(panel, out RectTransform cardGrid, out UpgradeCardBagItemView itemPrefab);

        TMP_Text emptyHint = CreateText(panel, "EmptyHintText", "背包里还没有升级卡", 28, TextDim, TextAlignmentOptions.Center, new Vector2(0f, -40f), new Vector2(700f, 60f));
        TMP_Text statusText = CreateText(panel, "StatusText", string.Empty, 22, TextDim, TextAlignmentOptions.Center, new Vector2(0f, -420f), new Vector2(860f, 44f));
        Button closeButton = CreateButton(panel, "CloseButton", new Vector2(0f, -520f), new Vector2(320f, 96f), "关闭", PanelDeep);

        UpgradeCardBagPanelUI view = host.gameObject.AddComponent<UpgradeCardBagPanelUI>();
        SerializedObject serialized = new SerializedObject(view);
        SetStr(serialized, "panelId", GameConstants.UiPanelIds.UpgradeCardBag);
        SetRef(serialized, "root", root.gameObject);
        SetRef(serialized, "summaryText", summaryText);
        SetRef(serialized, "statusText", statusText);
        SetRef(serialized, "emptyHintText", emptyHint);
        SetRef(serialized, "closeButton", closeButton);
        SetRef(serialized, "allFilterButton", allButton);
        SetRef(serialized, "skillFilterButton", skillButton);
        SetRef(serialized, "attributeFilterButton", attributeButton);
        SetRef(serialized, "allFilterLabel", LabelOf(allButton));
        SetRef(serialized, "skillFilterLabel", LabelOf(skillButton));
        SetRef(serialized, "attributeFilterLabel", LabelOf(attributeButton));
        SetRef(serialized, "cardScrollRect", scroll);
        SetRef(serialized, "cardGridRoot", cardGrid);
        SetRef(serialized, "cardItemPrefab", itemPrefab);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // 缺陷 18：淡入淡出。必须在上面的 Apply 之后再调，否则会被这次 Apply 覆盖回 null。
        PopupTransitionEditorUtility.EnsureFadeTransition(view, root.gameObject, BagPanelNodeName);

        root.gameObject.SetActive(false);
        return view;
    }

    /// <summary>把面板写回 <see cref="MainSceneBattlePageView"/> 的序列化字段。</summary>
    /// <param name="battlePage">战斗页 Presenter。</param>
    /// <param name="bagPanel">背包面板，可为 null（只清引用）。</param>
    public static void WireBattlePage(MainSceneBattlePageView battlePage, UpgradeCardBagPanelUI bagPanel)
    {
        if (battlePage == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(battlePage);
        SetRef(serialized, "upgradeCardBagPanel", bagPanel);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// 在左侧入口列补一个「卡包」按钮并写进 <c>MainSceneCardPanel.cards</c>（按 Action 去重，可重复执行）。
    /// </summary>
    /// <param name="battlePage">战斗页 Presenter。</param>
    public static void EnsureBagEntryButton(MainSceneBattlePageView battlePage)
    {
        if (battlePage == null)
        {
            return;
        }

        SerializedObject battleSo = new SerializedObject(battlePage);
        SerializedProperty leftProp = battleSo.FindProperty("leftSideCardPanel");
        if (leftProp == null)
        {
            Debug.LogError("[UpgradeCardBagPanelBuilder] MainSceneBattlePageView 缺少 leftSideCardPanel 字段，卡包入口未创建。");
            return;
        }

        if (!(leftProp.objectReferenceValue is MainSceneCardPanel cardPanel))
        {
            Debug.LogError("[UpgradeCardBagPanelBuilder] MainSceneBattlePageView.leftSideCardPanel 未绑定，" +
                           "卡包入口未创建。请先执行 Attack Barbarians → UI → Refactor MainScene Page Structure。");
            return;
        }

        EnsureBagEntryButton(cardPanel);
    }

    /// <summary>在指定入口列末尾补「卡包」按钮，供 <c>MainSceneBuilder</c> 直接传入左列复用。</summary>
    /// <param name="cardPanel">入口列容器。</param>
    public static void EnsureBagEntryButton(MainSceneCardPanel cardPanel)
    {
        if (cardPanel == null)
        {
            return;
        }

        RectTransform parent = cardPanel.transform as RectTransform;
        RemoveExistingChild(parent, BagEntryButtonName);
        GeneralCardPanel entry = MainSceneBuilder.CreateIconButton(
            parent,
            BagEntryButtonName,
            new Vector2(-455f, -440f),
            new Vector2(130f, 130f),
            "升级卡\n背包",
            string.Empty,
            NeonGreen,
            MainSceneAction.UpgradeCardBag);

        AppendCard(cardPanel, entry);
    }

    /// <summary>
    /// 把入口追加进 <c>cards</c> 数组：先剔除失效引用与同类目的旧元素，内容没变时不回写，保证重跑不累积也不空脏场景。
    /// </summary>
    /// <remarks>剔除 null 是必需的：入口按钮由 <see cref="RemoveExistingChild"/> 先 <c>DestroyImmediate</c> 再重建，
    /// 上一次跑菜单留下的那格会变成失效引用。<c>MainSceneCardPanel.cs:97</c> 读取时逐格判 null，所以少一格不影响其它入口。</remarks>
    /// <param name="cardPanel">入口列容器。</param>
    /// <param name="entry">新建的入口卡片。</param>
    private static void AppendCard(MainSceneCardPanel cardPanel, GeneralCardPanel entry)
    {
        SerializedObject serialized = new SerializedObject(cardPanel);
        SerializedProperty array = serialized.FindProperty("cards");
        if (array == null)
        {
            Debug.LogError("[UpgradeCardBagPanelBuilder] MainSceneCardPanel 缺少 cards 字段，卡包入口不会响应点击。");
            return;
        }

        var kept = new System.Collections.Generic.List<UnityEngine.Object>(array.arraySize + 1);
        for (int i = 0; i < array.arraySize; i++)
        {
            var card = array.GetArrayElementAtIndex(i).objectReferenceValue as GeneralCardPanel;
            if (card == null || card == entry || card.Action == MainSceneAction.UpgradeCardBag)
            {
                continue;
            }

            kept.Add(card);
        }

        kept.Add(entry);

        bool unchanged = kept.Count == array.arraySize;
        if (unchanged)
        {
            for (int i = 0; i < kept.Count; i++)
            {
                if (!ReferenceEquals(array.GetArrayElementAtIndex(i).objectReferenceValue, kept[i]))
                {
                    unchanged = false;
                    break;
                }
            }
        }

        if (unchanged)
        {
            return;
        }

        array.arraySize = kept.Count;
        for (int i = 0; i < kept.Count; i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue = kept[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>创建卡格纵向滚动画布与隐藏的格子模板。</summary>
    /// <param name="panel">面板根节点。</param>
    /// <param name="cardGrid">输出格子根节点。</param>
    /// <param name="itemPrefab">输出的格子模板（默认隐藏，由面板实例化）。</param>
    /// <returns>配置好的 <see cref="ScrollRect"/>。</returns>
    private static ScrollRect CreateCardScroll(
        RectTransform panel,
        out RectTransform cardGrid,
        out UpgradeCardBagItemView itemPrefab)
    {
        RectTransform scrollHost = CreatePlainImage(panel, "CardScrollHost", new Vector2(0f, -40f), new Vector2(900f, 640f), new Color(0f, 0f, 0f, 0.15f), stretch: false).rectTransform;
        ScrollRect scroll = scrollHost.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = CreateStretchHost(scrollHost, "Viewport");
        Image viewportMask = viewport.gameObject.AddComponent<Image>();
        viewportMask.color = Color.white;
        Mask mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        scroll.viewport = viewport;

        cardGrid = CreateStretchHost(viewport, "CardGrid");
        cardGrid.anchorMin = new Vector2(0f, 1f);
        cardGrid.anchorMax = new Vector2(1f, 1f);
        cardGrid.pivot = new Vector2(0.5f, 1f);
        cardGrid.anchoredPosition = Vector2.zero;
        cardGrid.sizeDelta = Vector2.zero;

        GridLayoutGroup grid = cardGrid.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(CellWidth, CellHeight);
        grid.spacing = new Vector2(20f, 20f);
        grid.padding = new RectOffset(12, 12, 12, 12);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;

        ContentSizeFitter fitter = cardGrid.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = cardGrid;

        itemPrefab = CreateCardItem(cardGrid, "CardItemPrefab");
        itemPrefab.gameObject.SetActive(false);
        return scroll;
    }

    /// <summary>创建单个背包格子：卡面 + 库存张数 + 养成等级 + 使用按钮 + 无库存遮罩。</summary>
    /// <param name="parent">格子父节点。</param>
    /// <param name="name">节点名称。</param>
    private static UpgradeCardBagItemView CreateCardItem(RectTransform parent, string name)
    {
        Image background = CreatePanel(parent, name, Vector2.zero, new Vector2(CellWidth, CellHeight), PanelDeep);

        RectTransform cardHolder = CreatePlainImage(
            background.rectTransform,
            "CardHolder",
            new Vector2(0f, 55f),
            new Vector2(CardSize, CardSize),
            Color.white,
            stretch: false).rectTransform;
        UpgradeCardDisplayView cardDisplay = ShopCratePopupBuilder.BuildCardView(cardHolder, "Card");

        Image dim = CreatePlainImage(cardHolder, "DimImage", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f), stretch: true);
        dim.enabled = false;

        TMP_Text ownedText = CreateText(
            background.rectTransform, "OwnedText", "x0", 26, NeonGold, TextAlignmentOptions.Center,
            new Vector2(0f, -100f), new Vector2(CellWidth - 40f, 36f));
        TMP_Text levelText = CreateText(
            background.rectTransform, "LevelText", "Lv.0", 22, TextDim, TextAlignmentOptions.Center,
            new Vector2(0f, -138f), new Vector2(CellWidth - 40f, 30f));
        Button useButton = CreateButton(
            background.rectTransform, "UseButton", new Vector2(0f, -180f), new Vector2(220f, 56f), "使用", NeonBlue);

        UpgradeCardBagItemView item = background.gameObject.AddComponent<UpgradeCardBagItemView>();
        SerializedObject serialized = new SerializedObject(item);
        SetRef(serialized, "cardDisplay", cardDisplay);
        SetRef(serialized, "ownedText", ownedText);
        SetRef(serialized, "levelText", levelText);
        SetRef(serialized, "useButton", useButton);
        SetRef(serialized, "dimImage", dim);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }

    /// <summary>取按钮上唯一的文案组件（<see cref="CreateButton"/> 约定子节点名为 Label）。</summary>
    /// <param name="button">目标按钮。</param>
    private static TMP_Text LabelOf(Button button) => button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;

    /// <summary>写引用字段；字段名对不上时立刻报错，避免留下静默空转的 <c>{fileID: 0}</c>。</summary>
    /// <param name="serialized">目标序列化对象。</param>
    /// <param name="fieldName">字段名。</param>
    /// <param name="value">要写入的引用，可为 null。</param>
    private static void SetRef(SerializedObject serialized, string fieldName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError($"[UpgradeCardBagPanelBuilder] {serialized.targetObject.name} 上找不到序列化字段 {fieldName}，" +
                           "字段名与脚本已不一致，请核对后重跑。");
            return;
        }

        property.objectReferenceValue = value;
    }

    /// <summary>写字符串字段，字段名对不上时报错。</summary>
    /// <param name="serialized">目标序列化对象。</param>
    /// <param name="fieldName">字段名。</param>
    /// <param name="value">要写入的值。</param>
    private static void SetStr(SerializedObject serialized, string fieldName, string value)
    {
        SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError($"[UpgradeCardBagPanelBuilder] {serialized.targetObject.name} 上找不到序列化字段 {fieldName}，" +
                           "字段名与脚本已不一致，请核对后重跑。");
            return;
        }

        property.stringValue = value;
    }

    /// <summary>创建带 Label 的占位按钮。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="position">位置。</param>
    /// <param name="size">尺寸。</param>
    /// <param name="label">按钮文案。</param>
    /// <param name="accent">强调色。</param>
    private static Button CreateButton(
        RectTransform parent,
        string name,
        Vector2 position,
        Vector2 size,
        string label,
        Color accent)
    {
        Image background = CreatePlainImage(parent, name, position, size, accent * 0.8f + PanelBlue * 0.2f, stretch: false);
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        CreateText(background.rectTransform, "Label", label, 26, TextWhite, TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(12f, 12f));
        return button;
    }

    /// <summary>创建全拉伸的空 RectTransform 宿主。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    private static RectTransform CreateStretchHost(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        UiPageStructureEditorUtility.StretchFull(go.GetComponent<RectTransform>());
        return go.GetComponent<RectTransform>();
    }

    /// <summary>创建不带 Outline 的纯色 Image 节点。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="anchoredPosition">锚点坐标（<paramref name="stretch"/> 为 true 时忽略）。</param>
    /// <param name="size">尺寸（<paramref name="stretch"/> 为 true 时忽略）。</param>
    /// <param name="color">填充色。</param>
    /// <param name="stretch">是否四向拉伸铺满父节点。</param>
    private static Image CreatePlainImage(RectTransform parent, string name, Vector2 anchoredPosition, Vector2 size, Color color, bool stretch)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        if (stretch)
        {
            UiPageStructureEditorUtility.StretchFull(rect);
        }
        else
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        go.GetComponent<Image>().color = color;
        return go.GetComponent<Image>();
    }

    /// <summary>创建带描边的纯色 Image 面板。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="anchoredPosition">锚点坐标。</param>
    /// <param name="size">尺寸。</param>
    /// <param name="color">填充色。</param>
    private static Image CreatePanel(RectTransform parent, string name, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        Image image = CreatePlainImage(parent, name, anchoredPosition, size, color, stretch: false);
        AddOutline(image.gameObject, NeonBlue, 0.45f);
        return image;
    }

    /// <summary>为节点补一层霓虹描边（Outline）。</summary>
    /// <param name="target">目标 GameObject。</param>
    /// <param name="color">描边色。</param>
    /// <param name="alpha">描边透明度。</param>
    private static void AddOutline(GameObject target, Color color, float alpha)
    {
        Outline outline = target.AddComponent<Outline>();
        outline.effectColor = new Color(color.r, color.g, color.b, alpha);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    /// <summary>创建 TMP 文本节点（自动绑定中文字体）。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="text">初始文本。</param>
    /// <param name="fontSize">字号。</param>
    /// <param name="color">颜色。</param>
    /// <param name="alignment">对齐方式。</param>
    /// <param name="anchoredPosition">锚点坐标。</param>
    /// <param name="size">尺寸。</param>
    private static TMP_Text CreateText(
        RectTransform parent,
        string name,
        string text,
        int fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        label.text = text ?? string.Empty;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;

        TMP_FontAsset chineseFont = UiChineseTmpFontBuilder.CreateOrLoadChineseFontAsset();
        if (chineseFont != null)
        {
            label.font = chineseFont;
        }

        return label;
    }

    /// <summary>删除同名旧节点，保证重复执行 builder 幂等。</summary>
    /// <param name="parent">父节点。</param>
    /// <param name="name">节点名称。</param>
    private static void RemoveExistingChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing == null)
        {
            return;
        }

        UnityEngine.Object.DestroyImmediate(existing.gameObject);
    }

    /// <summary>MainScene 已打开时直接复用，避免丢弃未保存的手动改动。</summary>
    private static Scene GetOrOpenMainScene()
    {
        Scene active = EditorSceneManager.GetActiveScene();
        string activePath = active.path;
        if (!string.IsNullOrEmpty(activePath) &&
            string.Equals(activePath.Replace('\\', '/'), MainScenePath, StringComparison.OrdinalIgnoreCase))
        {
            return active;
        }

        return EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
    }

    /// <summary>解析 HTML 颜色字符串为 Color。</summary>
    /// <param name="html">十六进制颜色值。</param>
    private static Color Hex(string html)
    {
        return ColorUtility.TryParseHtmlString(html, out Color color) ? color : Color.white;
    }
}
#endif
