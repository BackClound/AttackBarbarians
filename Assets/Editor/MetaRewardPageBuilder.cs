#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fix-1 场景接线：在 MainScene 里生成 <see cref="MetaRewardPagePanel"/> 与
/// <see cref="UpgradeCardRewardPopupPanel"/> 两个已写好但从未进入场景的面板，其中前者绑定到
/// <see cref="MainSceneBattlePageView"/> 的 <c>metaRewardPage</c> 字段；弹窗不进任何字段，
/// 靠自身 <c>OnEnable</c> 订阅 <c>UpgradeCard.Granted</c> 起来（原 <c>upgradeCardPopup</c> 字段 0 读取点，已删）。
/// </summary>
/// <remarks>
/// <para>
/// 正式 UI 资源未出图前全部用 <c>Image</c> + <c>TextMeshProUGUI</c> 纯色占位，
/// 色板与节点风格沿用 <c>MainSceneBuilder</c> / <c>ShopCratePopupBuilder</c>。
/// </para>
/// <para>
/// <b>宿主/Root 分层：</b>组件挂在常驻激活的宿主节点上，显隐交给序列化的 <c>root</c> 子节点。
/// 两个 Presenter 的 <c>Awake</c> 都会调用 <c>Hide()</c>，若把组件直接挂在默认隐藏的节点上
/// （<c>ShopCratePopupBuilder</c> 的写法），<c>Awake</c> 会推迟到第一次 <c>Show()</c> 时才执行并立刻
/// 把自己关掉，导致首次发放不弹窗、且 <c>UpgradeCardRewardPopupPanel</c> 的 <c>OnEnable</c> 订阅永远不发生。
/// </para>
/// <para>
/// <b>挂载位置：</b>两个宿主放在 <see cref="PopupLayerEditorUtility"/> 建出的常驻 <c>PopupLayerRoot</c> 下
/// （与 <c>BottomNav</c> 同级、排在它之后，自带 <c>Canvas</c>(<c>overrideSorting</c>) + <c>GraphicRaycaster</c>），
/// 解析不到弹窗层时才退回 <c>BattlePagePanelRoot</c> 下、与 <c>SafeAreaRoot</c> 同级。
/// 提到弹窗层是因为弹窗过去跟着页面根一起被 <c>SetActive</c>，切页再切回来会带着旧数据自己弹回来
/// （docs/TODO.md 缺陷 15）。补给箱抽卡结果仍只由 <c>ShopCrateRewardPopupPanel</c> 弹出，两条弹窗不会同时出现。
/// </para>
/// </remarks>
public static class MetaRewardPageBuilder
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    /// <summary>Meta 奖励页宿主节点名，重复执行时按同名清理旧节点。</summary>
    public const string MetaRewardPageNodeName = "MetaRewardPagePanel";

    /// <summary>升级卡发放弹窗宿主节点名，重复执行时按同名清理旧节点。</summary>
    public const string UpgradeCardPopupNodeName = "UpgradeCardRewardPopup";

    private const float RewardPagePanelWidth = 980f;
    private const float RewardPagePanelHeight = 1150f;
    private const float RewardRowWidth = 880f;
    private const float RewardRowHeight = 125f;
    private const float RewardRowPitch = 145f;
    private const float RewardPopupPanelWidth = 780f;
    private const float RewardPopupPanelHeight = 900f;

    private static readonly Color PanelBlue = Hex("#0C2A5A");
    private static readonly Color PanelDeep = Hex("#071632");
    private static readonly Color NeonBlue = Hex("#4DB7FF");
    private static readonly Color NeonOrange = Hex("#FF7A24");
    private static readonly Color NeonGold = Hex("#FFD15A");
    private static readonly Color NeonPurple = Hex("#A95CFF");
    private static readonly Color NeonGreen = Hex("#65FF9A");
    private static readonly Color TextWhite = Hex("#F5FAFF");
    private static readonly Color TextDim = Hex("#9EC8FF");
    private static readonly Color Scrim = new Color(0f, 0f, 0f, 0.66f);

    /// <summary>菜单项可用性：MainScene 资产存在。</summary>
    [MenuItem("Attack Barbarians/UI/Build Meta Reward Page And Card Popup In MainScene", true)]
    private static bool ValidateBuildInMainScene() => System.IO.File.Exists(MainScenePath);

    /// <summary>菜单：在 MainScene 搭建 Meta 奖励页与升级卡弹窗，并绑定 MainSceneBattlePageView。</summary>
    [MenuItem("Attack Barbarians/UI/Build Meta Reward Page And Card Popup In MainScene")]
    public static void BuildInMainScene()
    {
        Scene scene = GetOrOpenMainScene();
        if (!scene.IsValid())
        {
            Debug.LogError($"[MetaRewardPageBuilder] 无法打开场景 {MainScenePath}。");
            return;
        }

        MainSceneBattlePageView battlePage = UnityEngine.Object.FindFirstObjectByType<MainSceneBattlePageView>();
        if (battlePage == null)
        {
            Debug.LogError("[MetaRewardPageBuilder] 未找到 MainSceneBattlePageView，请先执行 Create MainScene 或 Refactor MainScene Page Structure。");
            return;
        }

        // 宿主挂到常驻弹窗层（docs/TODO.md 缺陷 15）：解析不到时按老结构退回 BattlePagePanelRoot。
        RectTransform popupLayer = PopupLayerEditorUtility.ResolvePopupLayerOrDefault(battlePage.transform);
        MetaRewardPagePanel metaRewardPage = CreateMetaRewardPage(popupLayer, FindBattlePageStatusText(battlePage));
        CreateUpgradeCardPopup(popupLayer);
        WireBattlePage(battlePage, metaRewardPage);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[MetaRewardPageBuilder] MetaRewardPagePanel / UpgradeCardRewardPopupPanel 已搭建并绑定到 MainSceneBattlePageView。");
    }

    /// <summary>
    /// 创建 Meta 奖励页（在线 / 离线 / 抽奖 / 通关四条奖励行 + 关闭按钮），宿主常驻激活、内部 Root 默认隐藏。
    /// </summary>
    /// <param name="battlePageRoot">宿主父节点，约定为常驻弹窗层 <c>PopupLayerRoot</c>（见 PopupLayerEditorUtility；解析不到时退回 <c>BattlePagePanelRoot</c>）。</param>
    /// <param name="statusText">状态提示文案；传 null 时在面板内新建占位文本。</param>
    /// <returns>新建的 <see cref="MetaRewardPagePanel"/>；<paramref name="battlePageRoot"/> 为空时返回 null。</returns>
    public static MetaRewardPagePanel CreateMetaRewardPage(RectTransform battlePageRoot, TMP_Text statusText = null)
    {
        if (battlePageRoot == null)
        {
            return null;
        }

        RemoveExistingChild(battlePageRoot, MetaRewardPageNodeName);

        RectTransform host = CreateStretchHost(battlePageRoot, MetaRewardPageNodeName);
        RectTransform root = CreateStretchHost(host, "Root");
        CreatePlainImage(root, "Scrim", Vector2.zero, Vector2.zero, Scrim, stretch: true);

        RectTransform panel = CreatePlainImage(root, "Panel", new Vector2(0f, 60f),
            new Vector2(RewardPagePanelWidth, RewardPagePanelHeight), PanelBlue, stretch: false).rectTransform;
        AddOutline(panel.gameObject, NeonBlue, 0.45f);

        CreateText(panel, "TitleText", "福利领取", 40, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 470f), new Vector2(600f, 56f));
        CreateText(panel, "SubtitleText", "META REWARD", 20, NeonBlue, TextAlignmentOptions.Center, new Vector2(0f, 415f), new Vector2(600f, 34f));

        GeneralRewardCardPanel online = CreateRewardRow(panel, "OnlineRewardRow", 275f, "在线奖励", MainSceneAction.OnlineReward, NeonBlue);
        GeneralRewardCardPanel offline = CreateRewardRow(panel, "OfflineRewardRow", 130f, "离线收益", MainSceneAction.OfflineReward, NeonGold);
        GeneralRewardCardPanel lottery = CreateRewardRow(panel, "LotteryRewardRow", -15f, "幸运抽奖", MainSceneAction.LuckyDraw, NeonPurple);
        GeneralRewardCardPanel stage = CreateRewardRow(panel, "StageRewardRow", -160f, "通关奖励", MainSceneAction.StageReward, NeonOrange);

        TMP_Text pageStatus = statusText != null
            ? statusText
            : CreateText(panel, "StatusText", string.Empty, 22, TextDim, TextAlignmentOptions.Center, new Vector2(0f, -330f), new Vector2(800f, 44f));

        Button closeButton = CreateButton(panel, "CloseButton", new Vector2(0f, -440f), new Vector2(300f, 88f), "关闭", NeonBlue);

        MetaRewardPagePanel page = host.gameObject.AddComponent<MetaRewardPagePanel>();
        SerializedObject serialized = new SerializedObject(page);
        serialized.FindProperty("root").objectReferenceValue = root.gameObject;
        serialized.FindProperty("statusText").objectReferenceValue = pageStatus;
        serialized.FindProperty("closeButton").objectReferenceValue = closeButton;
        serialized.FindProperty("onlineReward").objectReferenceValue = online;
        serialized.FindProperty("offlineReward").objectReferenceValue = offline;
        serialized.FindProperty("lotteryReward").objectReferenceValue = lottery;
        serialized.FindProperty("stageReward").objectReferenceValue = stage;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // 缺陷 18：淡入淡出。必须在上面的 Apply 之后再调 —— EnsureFadeTransition 会在面板上另开一个
        // SerializedObject，反过来会被这次之前的未 Apply 状态覆盖成 null。
        PopupTransitionEditorUtility.EnsureFadeTransition(page, root.gameObject, MetaRewardPageNodeName);

        root.gameObject.SetActive(false);
        return page;
    }

    /// <summary>
    /// 创建升级卡发放弹窗（来源标题 + 卡片清单文本 + 确认按钮），宿主常驻激活、内部 Root 默认隐藏。
    /// </summary>
    /// <remarks>
    /// 组件在 <c>OnEnable</c> 订阅 <c>UpgradeCard.Granted</c>，因此宿主必须保持激活，
    /// 主城页上的在线 / 离线 / 通关 / 签到发卡都会自动弹窗；
    /// 战斗结算发卡发生在 BattleScene，展示归 <c>GameOverPanelUI</c>（TODO Fix-5），不在本 builder 范围。
    /// </remarks>
    /// <param name="battlePageRoot">宿主父节点，约定为常驻弹窗层 <c>PopupLayerRoot</c>（见 PopupLayerEditorUtility；解析不到时退回 <c>BattlePagePanelRoot</c>）。</param>
    /// <returns>新建的 <see cref="UpgradeCardRewardPopupPanel"/>；<paramref name="battlePageRoot"/> 为空时返回 null。</returns>
    public static UpgradeCardRewardPopupPanel CreateUpgradeCardPopup(RectTransform battlePageRoot)
    {
        if (battlePageRoot == null)
        {
            return null;
        }

        RemoveExistingChild(battlePageRoot, UpgradeCardPopupNodeName);

        RectTransform host = CreateStretchHost(battlePageRoot, UpgradeCardPopupNodeName);
        RectTransform root = CreateStretchHost(host, "Root");
        CreatePlainImage(root, "Scrim", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.78f), stretch: true);

        RectTransform panel = CreatePanel(root, "Panel", Vector2.zero,
            new Vector2(RewardPopupPanelWidth, RewardPopupPanelHeight), PanelDeep).rectTransform;

        TMP_Text title = CreateText(panel, "TitleText", "升级卡奖励", 38, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 360f), new Vector2(560f, 60f));
        CreatePlainImage(panel, "Divider", new Vector2(0f, 310f), new Vector2(620f, 4f), new Color(NeonBlue.r, NeonBlue.g, NeonBlue.b, 0.45f), stretch: false);
        TMP_Text cardList = CreateText(panel, "CardListText", "• 升级卡", 26, TextWhite, TextAlignmentOptions.TopLeft, new Vector2(0f, -30f), new Vector2(640f, 560f));
        Button confirmButton = CreateButton(panel, "ConfirmButton", new Vector2(0f, -380f), new Vector2(320f, 88f), "确认", NeonBlue);

        UpgradeCardRewardPopupPanel popup = host.gameObject.AddComponent<UpgradeCardRewardPopupPanel>();
        SerializedObject serialized = new SerializedObject(popup);
        serialized.FindProperty("root").objectReferenceValue = root.gameObject;
        serialized.FindProperty("titleText").objectReferenceValue = title;
        serialized.FindProperty("cardListText").objectReferenceValue = cardList;
        serialized.FindProperty("confirmButton").objectReferenceValue = confirmButton;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // 缺陷 18：淡入淡出，调用时机同上（必须在本次 Apply 之后）。
        PopupTransitionEditorUtility.EnsureFadeTransition(popup, root.gameObject, UpgradeCardPopupNodeName);

        root.gameObject.SetActive(false);
        return popup;
    }

    /// <summary>把 Meta 奖励页写回 <see cref="MainSceneBattlePageView"/> 的序列化字段。</summary>
    /// <param name="battlePage">战斗页 Presenter。</param>
    /// <param name="metaRewardPage">Meta 奖励页，可为 null（只清引用）。</param>
    public static void WireBattlePage(
        MainSceneBattlePageView battlePage,
        MetaRewardPagePanel metaRewardPage)
    {
        if (battlePage == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(battlePage);
        serialized.FindProperty("metaRewardPage").objectReferenceValue = metaRewardPage;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>读取战斗页已绑定的底部状态栏文本，供 Meta 奖励页复用同一块提示区。</summary>
    /// <param name="battlePage">战斗页 Presenter。</param>
    private static TMP_Text FindBattlePageStatusText(MainSceneBattlePageView battlePage)
    {
        SerializedObject serialized = new SerializedObject(battlePage);
        SerializedProperty status = serialized.FindProperty("statusText");
        return status != null ? status.objectReferenceValue as TMP_Text : null;
    }

    /// <summary>创建 Meta 奖励页里的一条奖励行（<see cref="GeneralRewardCardPanel"/> 占位布局）。</summary>
    /// <param name="panel">面板根节点。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="anchoredY">纵向锚点坐标。</param>
    /// <param name="title">占位标题，运行时由 Presenter 覆写。</param>
    /// <param name="action">点击后回发的动作，必须与 Presenter 期望一致。</param>
    /// <param name="accent">强调色。</param>
    private static GeneralRewardCardPanel CreateRewardRow(
        RectTransform panel,
        string name,
        float anchoredY,
        string title,
        MainSceneAction action,
        Color accent)
    {
        Vector2 size = new Vector2(RewardRowWidth, RewardRowHeight);
        Image background = CreatePanel(panel, name, new Vector2(0f, anchoredY), size, PanelDeep);
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        Image icon = CreatePlainImage(background.rectTransform, "IconImage", new Vector2(-360f, 8f), new Vector2(78f, 78f), accent, stretch: false);
        TMP_Text titleText = CreateText(background.rectTransform, "TitleText", title, 26, TextWhite, TextAlignmentOptions.MidlineLeft, new Vector2(-150f, 28f), new Vector2(320f, 40f));
        TMP_Text timerText = CreateText(background.rectTransform, "TimerText", "--:--:--", 22, NeonGreen, TextAlignmentOptions.MidlineLeft, new Vector2(-150f, -22f), new Vector2(320f, 34f));
        TMP_Text statusText = CreateText(background.rectTransform, "StatusText", "累计中", 24, NeonGold, TextAlignmentOptions.MidlineRight, new Vector2(300f, 0f), new Vector2(240f, 44f));
        UI_RedDot redDot = CreateRedDot(background.rectTransform, new Vector2(420f, 50f));

        GeneralRewardCardPanel row = background.gameObject.AddComponent<GeneralRewardCardPanel>();
        SerializedObject serialized = new SerializedObject(row);
        serialized.FindProperty("action").enumValueIndex = (int)action;
        serialized.FindProperty("button").objectReferenceValue = button;
        serialized.FindProperty("backgroundImage").objectReferenceValue = background;
        serialized.FindProperty("iconImage").objectReferenceValue = icon;
        serialized.FindProperty("titleText").objectReferenceValue = titleText;
        serialized.FindProperty("timerText").objectReferenceValue = timerText;
        serialized.FindProperty("statusText").objectReferenceValue = statusText;
        serialized.FindProperty("redDot").objectReferenceValue = redDot;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return row;
    }

    /// <summary>创建 <see cref="UI_RedDot"/> 红点占位。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="position">位置。</param>
    private static UI_RedDot CreateRedDot(RectTransform parent, Vector2 position)
    {
        Image dot = CreatePlainImage(parent, "RedDot", position, new Vector2(22f, 22f), Hex("#FF2238"), stretch: false);
        UI_RedDot redDot = dot.gameObject.AddComponent<UI_RedDot>();
        SerializedObject serialized = new SerializedObject(redDot);
        serialized.FindProperty("dotRoot").objectReferenceValue = dot.gameObject;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return redDot;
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
        Image background = CreatePanel(parent, name, position, size, accent * 0.8f + PanelBlue * 0.2f);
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
    private static void RemoveExistingChild(RectTransform parent, string name)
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
        if (string.Equals(active.path.Replace('\\', '/'), MainScenePath, StringComparison.OrdinalIgnoreCase))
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
