#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fix-5 场景接线：在 MainScene 里生成七日签到面板（7 个单日格子 + 今日奖励摘要 + 签到 / 关闭按钮），
/// 并绑定到 <see cref="MainSceneBattlePageView"/> 的 <c>dailyRewardPanel</c> 字段。
/// </summary>
/// <remarks>
/// <para>
/// <b>为什么挂在 MainScene 而不是 BattleScene：</b><c>DailyRewardPanelUI</c> 原先在两个场景里都是 0 命中
/// （按脚本 GUID grep <c>Assets/Scenes/*.unity</c> 与 prefab），唯一的打开调用点是
/// <c>MainMenuPanelUI</c> 的 <c>UIManager.ShowPanel("ui.sign_in")</c>，而 <c>MainMenuPanelUI</c> 同样不在任何场景里、
/// <c>UIManager</c> 也只存在于 BattleScene。活着的签到入口是 MainScene 的
/// <c>SignInBannerButton</c> / <c>DailySignInButton</c>（<c>MainSceneBuilder.cs:254</c>、<c>:288</c>），
/// 所以面板建在 MainScene 的 <c>BattlePagePanelRoot</c> 下，由这两个按钮打开。
/// </para>
/// <para>
/// <b>宿主/Root 分层：</b>沿用 <c>MetaRewardPageBuilder</c> 的写法——组件挂在常驻激活的宿主节点上，
/// 显隐交给序列化的 <c>root</c> 子节点，这样 <c>OnEnable</c> 的事件订阅在场景加载时即生效。
/// </para>
/// <para>
/// 正式 UI 资源未出图前全部用 <c>Image</c> + <c>TextMeshProUGUI</c> 纯色占位，色板沿用 MainScene 霓虹色板。
/// </para>
/// </remarks>
public static class DailyRewardPanelBuilder
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    /// <summary>签到面板宿主节点名，重复执行时按同名清理旧节点。</summary>
    public const string DailyRewardPanelNodeName = "DailyRewardPanel";

    private const int DayCount = DailyRewardDayCellView.DaysPerCycle;
    private const float PanelWidth = 980f;
    private const float PanelHeight = 1250f;
    private const float CellWidth = 210f;
    private const float CellHeight = 300f;
    private const float CellPitch = 235f;

    private static readonly Color PanelBlue = Hex("#0C2A5A");
    private static readonly Color PanelDeep = Hex("#071632");
    private static readonly Color NeonBlue = Hex("#4DB7FF");
    private static readonly Color NeonGold = Hex("#FFD15A");
    private static readonly Color NeonGreen = Hex("#65FF9A");
    private static readonly Color NeonPurple = Hex("#A95CFF");
    private static readonly Color TextWhite = Hex("#F5FAFF");
    private static readonly Color TextDim = Hex("#9EC8FF");
    private static readonly Color Scrim = new Color(0f, 0f, 0f, 0.66f);

    /// <summary>菜单项可用性：MainScene 资产存在。</summary>
    [MenuItem("Attack Barbarians/UI/Build Daily Reward Panel In MainScene", true)]
    private static bool ValidateBuildInMainScene() => System.IO.File.Exists(MainScenePath);

    /// <summary>菜单：在 MainScene 搭建七日签到面板，并绑定 MainSceneBattlePageView。</summary>
    [MenuItem("Attack Barbarians/UI/Build Daily Reward Panel In MainScene")]
    public static void BuildInMainScene()
    {
        Scene scene = GetOrOpenMainScene();
        if (!scene.IsValid())
        {
            Debug.LogError($"[DailyRewardPanelBuilder] 无法打开场景 {MainScenePath}。");
            return;
        }

        MainSceneBattlePageView battlePage = UnityEngine.Object.FindFirstObjectByType<MainSceneBattlePageView>();
        if (battlePage == null)
        {
            Debug.LogError("[DailyRewardPanelBuilder] 未找到 MainSceneBattlePageView，请先执行 Create MainScene 或 Refactor MainScene Page Structure。");
            return;
        }

        // 宿主挂到常驻弹窗层（docs/TODO.md 缺陷 15）：解析不到时按老结构退回 BattlePagePanelRoot。
        DailyRewardPanelUI panel = CreateDailyRewardPanel(
            PopupLayerEditorUtility.ResolvePopupLayerOrDefault(battlePage.transform));
        WireBattlePage(battlePage, panel);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[DailyRewardPanelBuilder] DailyRewardPanel 已搭建并绑定到 MainSceneBattlePageView.dailyRewardPanel。");
    }

    /// <summary>
    /// 创建七日签到面板（7 个格子 + 摘要 + 签到 / 关闭 / 状态文案），宿主常驻激活、内部 Root 默认隐藏。
    /// </summary>
    /// <param name="battlePageRoot">宿主父节点，约定为常驻弹窗层 <c>PopupLayerRoot</c>（见 PopupLayerEditorUtility；解析不到时退回 <c>BattlePagePanelRoot</c>）。</param>
    /// <returns>新建的 <see cref="DailyRewardPanelUI"/>；<paramref name="battlePageRoot"/> 为空时返回 null。</returns>
    public static DailyRewardPanelUI CreateDailyRewardPanel(RectTransform battlePageRoot)
    {
        if (battlePageRoot == null)
        {
            return null;
        }

        RemoveExistingChild(battlePageRoot, DailyRewardPanelNodeName);

        RectTransform host = CreateStretchHost(battlePageRoot, DailyRewardPanelNodeName);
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

        CreateText(panel, "TitleText", "七日签到", 40, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 540f), new Vector2(600f, 56f));
        CreateText(panel, "SubtitleText", "DAILY CHECK-IN", 20, NeonBlue, TextAlignmentOptions.Center, new Vector2(0f, 485f), new Vector2(600f, 34f));

        DailyRewardDayCellView[] cells = CreateDayCells(panel);

        TMP_Text streakText = CreateText(panel, "StreakText", "连续签到 · 待领第 1 天", 26, NeonGreen, TextAlignmentOptions.Center, new Vector2(0f, -270f), new Vector2(760f, 44f));
        TMP_Text nextDayText = CreateText(panel, "NextDayText", "第 1 日：+100 废料金 · 升级卡 x1", 24, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, -330f), new Vector2(820f, 44f));
        TMP_Text statusText = CreateText(panel, "StatusText", string.Empty, 22, TextDim, TextAlignmentOptions.Center, new Vector2(0f, -395f), new Vector2(820f, 44f));

        Button claimButton = CreateButton(panel, "ClaimButton", new Vector2(-180f, -490f), new Vector2(320f, 96f), "今日签到", NeonBlue);
        Button closeButton = CreateButton(panel, "CloseButton", new Vector2(180f, -490f), new Vector2(320f, 96f), "关闭", PanelDeep);

        DailyRewardPanelUI view = host.gameObject.AddComponent<DailyRewardPanelUI>();
        SerializedObject serialized = new SerializedObject(view);
        serialized.FindProperty("panelId").stringValue = GameConstants.UiPanelIds.SignIn;
        serialized.FindProperty("root").objectReferenceValue = root.gameObject;
        serialized.FindProperty("streakText").objectReferenceValue = streakText;
        serialized.FindProperty("nextDayText").objectReferenceValue = nextDayText;
        serialized.FindProperty("statusText").objectReferenceValue = statusText;
        serialized.FindProperty("claimButton").objectReferenceValue = claimButton;
        serialized.FindProperty("closeButton").objectReferenceValue = closeButton;

        SerializedProperty cellArray = serialized.FindProperty("dayCells");
        cellArray.arraySize = cells.Length;
        for (int i = 0; i < cells.Length; i++)
        {
            cellArray.GetArrayElementAtIndex(i).objectReferenceValue = cells[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();

        // 缺陷 18：淡入淡出。必须在上面的 Apply 之后再调，否则会被这次 Apply 覆盖回 null。
        PopupTransitionEditorUtility.EnsureFadeTransition(view, root.gameObject, DailyRewardPanelNodeName);

        root.gameObject.SetActive(false);
        return view;
    }

    /// <summary>把面板写回 <see cref="MainSceneBattlePageView"/> 的序列化字段。</summary>
    /// <param name="battlePage">战斗页 Presenter。</param>
    /// <param name="dailyRewardPanel">签到面板，可为 null（只清引用）。</param>
    public static void WireBattlePage(
        MainSceneBattlePageView battlePage,
        DailyRewardPanelUI dailyRewardPanel)
    {
        if (battlePage == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(battlePage);
        serialized.FindProperty("dailyRewardPanel").objectReferenceValue = dailyRewardPanel;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>生成 7 个单日格子：上排第 1～4 日，下排第 5～7 日，第 7 日用金色强调。</summary>
    /// <param name="panel">面板根节点。</param>
    private static DailyRewardDayCellView[] CreateDayCells(RectTransform panel)
    {
        var cells = new DailyRewardDayCellView[DayCount];
        float firstRowY = 210f;
        float secondRowY = -60f;

        for (int dayIndex = 1; dayIndex <= DayCount; dayIndex++)
        {
            bool lastDay = dayIndex == DayCount;
            Vector2 position = ResolveCellPosition(dayIndex, firstRowY, secondRowY);
            cells[dayIndex - 1] = CreateDayCell(
                panel,
                dayIndex,
                position,
                lastDay ? NeonGold : NeonPurple);
        }

        return cells;
    }

    /// <summary>按天数解析格子的锚点坐标（上排 4 个、下排 3 个且水平居中）。</summary>
    /// <param name="dayIndex">签到天数（1～7）。</param>
    /// <param name="firstRowY">上排纵坐标。</param>
    /// <param name="secondRowY">下排纵坐标。</param>
    private static Vector2 ResolveCellPosition(int dayIndex, float firstRowY, float secondRowY)
    {
        if (dayIndex <= 4)
        {
            float offset = (dayIndex - 1) - 1.5f;
            return new Vector2(offset * CellPitch, firstRowY);
        }

        float secondRowOffset = (dayIndex - 5) - 1f;
        return new Vector2(secondRowOffset * CellPitch, secondRowY);
    }

    /// <summary>创建单个签到格子（背景 + 按钮 + 天数 / 货币 / 卡包 / 状态文案 + 红点）。</summary>
    /// <param name="panel">面板根节点。</param>
    /// <param name="dayIndex">签到天数（1～7）。</param>
    /// <param name="anchoredPosition">格子锚点坐标。</param>
    /// <param name="accent">强调色（第 7 日用金色）。</param>
    private static DailyRewardDayCellView CreateDayCell(
        RectTransform panel,
        int dayIndex,
        Vector2 anchoredPosition,
        Color accent)
    {
        Image background = CreatePanel(panel, $"DayCell_{dayIndex}", anchoredPosition, new Vector2(CellWidth, CellHeight), PanelDeep);
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        CreatePlainImage(background.rectTransform, "HeaderBar", new Vector2(0f, 125f), new Vector2(CellWidth - 20f, 44f), accent * 0.55f + PanelDeep * 0.45f, stretch: false);
        TMP_Text dayText = CreateText(background.rectTransform, "DayText", $"第 {dayIndex} 日", 24, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 125f), new Vector2(CellWidth - 24f, 44f));
        TMP_Text currencyRewardText = CreateText(background.rectTransform, "CurrencyRewardText", "+0 废料金", 20, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 40f), new Vector2(CellWidth - 16f, 44f));
        TMP_Text cardRewardText = CreateText(background.rectTransform, "CardRewardText", "升级卡 x1", 22, accent, TextAlignmentOptions.Center, new Vector2(0f, -25f), new Vector2(CellWidth - 16f, 44f));
        TMP_Text statusText = CreateText(background.rectTransform, "CellStatusText", "可领取", 20, NeonGreen, TextAlignmentOptions.Center, new Vector2(0f, -105f), new Vector2(CellWidth - 16f, 40f));
        UI_RedDot redDot = CreateRedDot(background.rectTransform, new Vector2(84f, 128f));

        DailyRewardDayCellView cell = background.gameObject.AddComponent<DailyRewardDayCellView>();
        SerializedObject serialized = new SerializedObject(cell);
        serialized.FindProperty("dayIndex").intValue = dayIndex;
        serialized.FindProperty("claimButton").objectReferenceValue = button;
        serialized.FindProperty("dayText").objectReferenceValue = dayText;
        serialized.FindProperty("currencyRewardText").objectReferenceValue = currencyRewardText;
        serialized.FindProperty("cardRewardText").objectReferenceValue = cardRewardText;
        serialized.FindProperty("statusText").objectReferenceValue = statusText;
        serialized.FindProperty("redDot").objectReferenceValue = redDot;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return cell;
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
