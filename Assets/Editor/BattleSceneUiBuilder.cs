#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 搭建 BattleScene 局内 UI：GameplayHUD 子 Panel、三选一弹窗及基础流程面板。
/// </summary>
public static class BattleSceneUiBuilder
{
    private const string BattleScenePath = "Assets/Scenes/BattleScene.unity";
    private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

    private static readonly Color PanelSteel = Hex("#1E2228");
    private static readonly Color PanelDeep = Hex("#121416");
    private static readonly Color PrimaryCyan = Hex("#2EC4B6");
    private static readonly Color AccentAmber = Hex("#FF9F1C");
    private static readonly Color TextWhite = Hex("#E8EDF2");
    private static readonly Color TextSecondary = Hex("#8B9AAB");
    private static readonly Color WallHpGreen = Hex("#2ECC71");
    private static readonly Color CardHeader = Hex("#6B4A2E");
    private static readonly Color Scrim = new Color(0f, 0f, 0f, 0.62f);

    /// <summary>菜单：打开 BattleScene 并重建局内 UI 层级。</summary>
    [MenuItem("Attack Barbarians/UI/Build BattleScene UI")]
    public static void BuildBattleSceneUi()
    {
        Scene scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[BattleSceneUiBuilder] 无法打开场景: {BattleScenePath}");
            return;
        }

        EnsureEventSystem();
        Transform existing = GameObject.Find("UICanvas")?.transform;
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        CreateUiCanvas();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[BattleSceneUiBuilder] BattleScene UI 已搭建完成。");
    }

    /// <summary>
    /// 菜单：<b>只</b>重建 BattleScene 的暂停面板并回绑 <see cref="UIManager"/>，跑完自动存盘。
    /// </summary>
    /// <remarks>
    /// 与 <see cref="BuildBattleSceneUi"/> 的区别：那条会 <c>DestroyImmediate</c> 整个
    /// <c>UICanvas</c>（HUD 与三选一弹窗一起重刷，场景里手改过的局内 UI 节点会丢），
    /// 且只 <c>MarkSceneDirty</c> 要人工 Ctrl+S。暂停面板单独接线时用这条增量入口。
    /// </remarks>
    [MenuItem("Attack Barbarians/UI/Build Pause Panel In BattleScene")]
    public static void BuildPausePanelInBattleScene()
    {
        Scene scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[BattleSceneUiBuilder] 无法打开场景: {BattleScenePath}");
            return;
        }

        // UICanvas 是 Canvas 根节点，常驻激活，GameObject.Find 找得到；
        // 找不到说明这条场景还没跑过全量搭建，此时不该由本菜单代建整套 UI。
        GameObject canvasObject = GameObject.Find("UICanvas");
        if (canvasObject == null)
        {
            Debug.LogError(
                "[BattleSceneUiBuilder] 场景里没有 UICanvas，请先跑 Attack Barbarians → UI → Build BattleScene UI。");
            return;
        }

        PausePanelUI panel = RebuildPausePanel(canvasObject.transform as RectTransform);
        if (panel == null)
        {
            return;
        }

        BindPausePanel(canvasObject, panel);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BattleSceneUiBuilder] 暂停面板已重建并绑定 UIManager.pausePanel，场景已保存。");
    }

    /// <summary>确保场景中存在 EventSystem。</summary>
    private static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
        Type inputModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (inputModuleType != null)
        {
            eventSystemObject.AddComponent(inputModuleType);
        }
        else
        {
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }
    }

    /// <summary>创建 UICanvas、UIManager 及全部局内面板。</summary>
    private static void CreateUiCanvas()
    {
        GameObject canvasObject = new GameObject(
            "UICanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(UiTmpChineseFontBootstrap),
            typeof(UIManager));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform canvasRoot = canvasObject.GetComponent<RectTransform>();
        StretchFull(canvasRoot);

        GameplayHudPresenter hud = CreateGameplayHud(canvasRoot);
        UpgradePanelUI upgradePanel = CreateUpgradePanel(canvasRoot);
        PausePanelUI pausePanel = CreatePausePanel(canvasRoot);
        GameOverPanelUI gameOverPanel = CreateGameOverPanel(canvasRoot);
        WaveTransitionPanelUI wavePanel = CreateWaveTransitionPanel(canvasRoot);

        UIManager uiManager = canvasObject.GetComponent<UIManager>();
        SerializedObject uiSo = new SerializedObject(uiManager);
        uiSo.FindProperty("gameplayHud").objectReferenceValue = hud;
        uiSo.FindProperty("upgradePanel").objectReferenceValue = upgradePanel;
        uiSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        uiSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        uiSo.FindProperty("waveTransitionPanel").objectReferenceValue = wavePanel;
        uiSo.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>创建 GameplayHUD 及 TopBar/SkillRail/WallStats 子面板。</summary>
    /// <param name="canvasRoot">Canvas 根节点。</param>
    private static GameplayHudPresenter CreateGameplayHud(RectTransform canvasRoot)
    {
        GameObject hudRoot = new GameObject("GameplayHUD", typeof(RectTransform), typeof(GameplayHudPresenter));
        hudRoot.transform.SetParent(canvasRoot, false);
        StretchFull(hudRoot.GetComponent<RectTransform>());

        GameObject safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(UiSafeAreaFitter));
        safeGo.transform.SetParent(hudRoot.transform, false);
        StretchFull(safeGo.GetComponent<RectTransform>());

        GameplayHudTopPanel topPanel = CreateTopPanel(safeGo.transform);
        GameplayHudSkillRailPanel skillPanel = CreateSkillRail(safeGo.transform);
        GameplayHudWallPanel wallPanel = CreateWallPanel(safeGo.transform);

        GameplayHudPresenter presenter = hudRoot.GetComponent<GameplayHudPresenter>();
        SerializedObject so = new SerializedObject(presenter);
        so.FindProperty("topPanel").objectReferenceValue = topPanel;
        so.FindProperty("skillRailPanel").objectReferenceValue = skillPanel;
        so.FindProperty("wallPanel").objectReferenceValue = wallPanel;
        so.ApplyModifiedPropertiesWithoutUndo();
        return presenter;
    }

    /// <summary>创建顶部 HUD：暂停、计时、经验与波次。</summary>
    /// <param name="parent">SafeArea 父节点。</param>
    private static GameplayHudTopPanel CreateTopPanel(Transform parent)
    {
        GameObject root = new GameObject("TopBar", typeof(RectTransform), typeof(UiRectLayout), typeof(GameplayHudTopPanel));
        root.transform.SetParent(parent, false);
        UiPageStructureEditorUtility.SetLayout(
            root.GetComponent<UiRectLayout>(),
            UiRectLayout.LayoutPreset.TopStretch,
            new RectOffset(24, 24, 24, 0),
            new Vector2(0f, 280f));

        RectTransform rect = root.GetComponent<RectTransform>();
        GameplayHudTopPanel panel = root.GetComponent<GameplayHudTopPanel>();

        Button pauseButton = CreateButton(rect, "PauseButton", new Vector2(-470f, -40f), new Vector2(72f, 72f), "||", PrimaryCyan);
        TMP_Text timerText = CreateText(rect, "TimerText", "00:00", 34, TextWhite, TextAlignmentOptions.MidlineLeft, new Vector2(-360f, -40f), new Vector2(180f, 56f));

        TMP_Text stageNameText = CreateText(rect, "StageNameText", "废墟车厂", 40, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, -20f), new Vector2(700f, 56f));
        Slider expSlider = CreateSlider(rect, "ExpSlider", new Vector2(0f, -78f), new Vector2(760f, 22f), PrimaryCyan);
        TMP_Text levelText = CreateText(rect, "LevelText", "1级", 28, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, -112f), new Vector2(200f, 40f));

        TMP_Text waveText = CreateText(rect, "WaveText", "波次: 1/20", 30, TextWhite, TextAlignmentOptions.MidlineRight, new Vector2(430f, -40f), new Vector2(260f, 56f));

        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("pauseButton").objectReferenceValue = pauseButton;
        so.FindProperty("timerText").objectReferenceValue = timerText;
        so.FindProperty("stageNameText").objectReferenceValue = stageNameText;
        so.FindProperty("expSlider").objectReferenceValue = expSlider;
        so.FindProperty("expFill").objectReferenceValue = expSlider.fillRect.GetComponent<Image>();
        so.FindProperty("levelText").objectReferenceValue = levelText;
        so.FindProperty("waveText").objectReferenceValue = waveText;
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    /// <summary>创建右侧技能栏与 4 个技能槽位。</summary>
    /// <param name="parent">SafeArea 父节点。</param>
    private static GameplayHudSkillRailPanel CreateSkillRail(Transform parent)
    {
        GameObject root = new GameObject("SkillRail", typeof(RectTransform), typeof(UiRectLayout), typeof(GameplayHudSkillRailPanel));
        root.transform.SetParent(parent, false);
        UiPageStructureEditorUtility.SetLayout(
            root.GetComponent<UiRectLayout>(),
            UiRectLayout.LayoutPreset.RightStretch,
            new RectOffset(0, 16, 320, 360),
            new Vector2(148f, 0f));

        RectTransform rect = root.GetComponent<RectTransform>();
        GameplayHudSkillRailPanel panel = root.GetComponent<GameplayHudSkillRailPanel>();
        var slots = new GameplaySkillSlotView[4];
        float startY = 220f;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = CreateSkillSlot(rect, $"SkillSlot_{i}", new Vector2(0f, startY - i * 150f));
        }

        SerializedObject so = new SerializedObject(panel);
        SerializedProperty array = so.FindProperty("skillSlots");
        array.arraySize = slots.Length;
        for (int i = 0; i < slots.Length; i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
        }

        so.FindProperty("maxVisibleSlots").intValue = 4;
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    /// <summary>创建单个技能槽视图。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="position">位置。</param>
    private static GameplaySkillSlotView CreateSkillSlot(RectTransform parent, string name, Vector2 position)
    {
        Image background = CreatePanel(parent, name, position, new Vector2(120f, 132f), PanelSteel);
        Image icon = CreatePanel(background.rectTransform, "IconImage", new Vector2(0f, 14f), new Vector2(72f, 72f), PrimaryCyan);
        TMP_Text levelText = CreateText(background.rectTransform, "LevelText", "1级", 22, TextWhite, TextAlignmentOptions.BottomLeft, new Vector2(-18f, -42f), new Vector2(80f, 30f));
        Image cooldownOverlay = CreatePanel(background.rectTransform, "CooldownOverlay", Vector2.zero, new Vector2(120f, 132f), new Color(0f, 0f, 0f, 0.55f));
        cooldownOverlay.type = Image.Type.Filled;
        cooldownOverlay.fillMethod = Image.FillMethod.Vertical;
        cooldownOverlay.fillOrigin = (int)Image.OriginVertical.Bottom;
        cooldownOverlay.fillAmount = 0f;
        cooldownOverlay.raycastTarget = false;
        TMP_Text cooldownText = CreateText(background.rectTransform, "CooldownText", "3", 24, TextWhite, TextAlignmentOptions.Center, Vector2.zero, new Vector2(80f, 40f));
        cooldownText.gameObject.SetActive(false);

        GameplaySkillSlotView view = background.gameObject.AddComponent<GameplaySkillSlotView>();
        SerializedObject so = new SerializedObject(view);
        so.FindProperty("backgroundImage").objectReferenceValue = background;
        so.FindProperty("iconImage").objectReferenceValue = icon;
        so.FindProperty("levelText").objectReferenceValue = levelText;
        so.FindProperty("cooldownOverlay").objectReferenceValue = cooldownOverlay;
        so.FindProperty("cooldownText").objectReferenceValue = cooldownText;
        so.ApplyModifiedPropertiesWithoutUndo();
        background.gameObject.SetActive(false);
        return view;
    }

    /// <summary>创建底部城墙/玩家属性面板。</summary>
    /// <param name="parent">SafeArea 父节点。</param>
    private static GameplayHudWallPanel CreateWallPanel(Transform parent)
    {
        GameObject root = new GameObject("WallStats", typeof(RectTransform), typeof(UiRectLayout), typeof(GameplayHudWallPanel));
        root.transform.SetParent(parent, false);
        UiPageStructureEditorUtility.SetLayout(
            root.GetComponent<UiRectLayout>(),
            UiRectLayout.LayoutPreset.BottomStretch,
            new RectOffset(20, 20, 0, 24),
            new Vector2(0f, 220f));

        RectTransform rect = root.GetComponent<RectTransform>();
        GameplayHudWallPanel panel = root.GetComponent<GameplayHudWallPanel>();

        Slider healthSlider = CreateSlider(rect, "HealthSlider", new Vector2(-80f, 48f), new Vector2(700f, 34f), WallHpGreen);
        TMP_Text healthValueText = CreateText(rect, "HealthValueText", "3800", 30, TextWhite, TextAlignmentOptions.MidlineLeft, new Vector2(300f, 48f), new Vector2(140f, 40f));
        TMP_Text armorValueText = CreateText(rect, "ArmorValueText", "0", 28, TextWhite, TextAlignmentOptions.MidlineLeft, new Vector2(430f, 78f), new Vector2(100f, 36f));
        TMP_Text attackValueText = CreateText(rect, "AttackValueText", "4", 28, AccentAmber, TextAlignmentOptions.MidlineLeft, new Vector2(430f, 36f), new Vector2(100f, 36f));
        TMP_Text playerNameText = CreateText(rect, "PlayerNameText", "守卫者", 26, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 4f), new Vector2(400f, 36f));

        CreateText(rect, "ArmorLabel", "护甲", 22, TextSecondary, TextAlignmentOptions.MidlineRight, new Vector2(360f, 78f), new Vector2(60f, 30f));
        CreateText(rect, "AttackLabel", "攻击", 22, TextSecondary, TextAlignmentOptions.MidlineRight, new Vector2(360f, 36f), new Vector2(60f, 30f));

        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("healthSlider").objectReferenceValue = healthSlider;
        so.FindProperty("healthFill").objectReferenceValue = healthSlider.fillRect.GetComponent<Image>();
        so.FindProperty("healthValueText").objectReferenceValue = healthValueText;
        so.FindProperty("armorValueText").objectReferenceValue = armorValueText;
        so.FindProperty("attackValueText").objectReferenceValue = attackValueText;
        so.FindProperty("playerNameText").objectReferenceValue = playerNameText;
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    /// <summary>创建三选一升级弹窗面板。</summary>
    /// <param name="canvasRoot">Canvas 根节点。</param>
    private static UpgradePanelUI CreateUpgradePanel(RectTransform canvasRoot)
    {
        GameObject panelRoot = new GameObject("UpgradePanel", typeof(RectTransform), typeof(UpgradePanelUI), typeof(UiPanelTransition));
        panelRoot.transform.SetParent(canvasRoot, false);
        StretchFull(panelRoot.GetComponent<RectTransform>());

        UpgradePanelUI panel = panelRoot.GetComponent<UpgradePanelUI>();
        Image scrim = CreatePanel(panelRoot.transform as RectTransform, "Scrim", Vector2.zero, ReferenceResolution, Scrim);
        StretchFull(scrim.rectTransform);
        scrim.raycastTarget = true;

        TMP_Text titleText = CreateText(panelRoot.transform as RectTransform, "TitleText", "选择技能", 44, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 620f), new Vector2(600f, 72f));
        Image titleBanner = CreatePanel(titleText.rectTransform.parent as RectTransform, "TitleBanner", new Vector2(0f, 620f), new Vector2(520f, 88f), AccentAmber);
        titleBanner.transform.SetSiblingIndex(titleText.transform.GetSiblingIndex());
        titleText.transform.SetParent(titleBanner.rectTransform, false);
        StretchFull(titleText.rectTransform);

        var cards = new UpgradeChoiceCardView[3];
        for (int i = 0; i < 3; i++)
        {
            cards[i] = CreateUpgradeChoiceCard(panelRoot.transform as RectTransform, $"ChoiceCard_{i}", new Vector2(-320f + i * 320f, 120f));
        }

        TMP_Text adQuotaHintText = CreateText(panelRoot.transform as RectTransform, "AdQuotaHint", "当局剩余观看次数 2/2", 24, TextSecondary, TextAlignmentOptions.Center, new Vector2(0f, -620f), new Vector2(520f, 40f));
        UiRewardedAdButton refreshButton = CreateRewardedAdButton(panelRoot.transform as RectTransform, "RefreshAdButton", new Vector2(-180f, -700f), new Vector2(300f, 88f), "刷新");
        UiRewardedAdButton selectAllButton = CreateRewardedAdButton(panelRoot.transform as RectTransform, "SelectAllAdButton", new Vector2(180f, -700f), new Vector2(300f, 88f), "全选");

        SerializedObject panelSo = new SerializedObject(panel);
        panelSo.FindProperty("panelId").stringValue = GameConstants.UiPanelIds.Upgrade;
        panelSo.FindProperty("root").objectReferenceValue = panelRoot;
        panelSo.FindProperty("transition").objectReferenceValue = panelRoot.GetComponent<UiPanelTransition>();
        panelSo.FindProperty("titleText").objectReferenceValue = titleText;
        panelSo.FindProperty("adQuotaHintText").objectReferenceValue = adQuotaHintText;
        panelSo.FindProperty("refreshAdButton").objectReferenceValue = refreshButton;
        panelSo.FindProperty("selectAllAdButton").objectReferenceValue = selectAllButton;
        SerializedProperty cardArray = panelSo.FindProperty("choiceCards");
        cardArray.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            cardArray.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        }

        panelSo.ApplyModifiedPropertiesWithoutUndo();
        panelRoot.SetActive(false);
        return panel;
    }

    /// <summary>创建单张升级选项卡片。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="position">位置。</param>
    private static UpgradeChoiceCardView CreateUpgradeChoiceCard(RectTransform parent, string name, Vector2 position)
    {
        Image background = CreatePanel(parent, name, position, new Vector2(280f, 520f), PanelSteel);
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        Image header = CreatePanel(background.rectTransform, "BuffNameBar", new Vector2(0f, 210f), new Vector2(280f, 64f), CardHeader);
        TMP_Text buffNameText = CreateText(header.rectTransform, "BuffNameText", "Buff名称", 30, TextWhite, TextAlignmentOptions.Center, Vector2.zero, new Vector2(260f, 52f));

        Image iconBg = CreatePanel(background.rectTransform, "BuffIconBg", new Vector2(0f, 50f), new Vector2(168f, 168f), PanelDeep);
        Image buffIconImage = CreatePanel(iconBg.rectTransform, "BuffIconImage", Vector2.zero, new Vector2(128f, 128f), PrimaryCyan);
        buffIconImage.preserveAspect = true;
        buffIconImage.type = Image.Type.Simple;

        TMP_Text buffDescriptionText = CreateText(
            background.rectTransform,
            "BuffDescriptionText",
            "Buff效果描述",
            24,
            TextSecondary,
            TextAlignmentOptions.Top,
            new Vector2(0f, -150f),
            new Vector2(248f, 140f));

        TMP_Text learnHintText = CreateText(background.rectTransform, "LearnHintText", "学习技能", 24, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, -60f), new Vector2(250f, 36f));
        learnHintText.gameObject.SetActive(false);

        GameObject newBadge = CreatePanel(background.rectTransform, "NewBadge", new Vector2(-100f, 220f), new Vector2(56f, 36f), WallHpGreen).gameObject;
        CreateText(newBadge.transform as RectTransform, "NewBadgeText", "新", 22, TextWhite, TextAlignmentOptions.Center, Vector2.zero, new Vector2(56f, 36f));

        Image border = CreatePanel(background.rectTransform, "RarityBorder", Vector2.zero, new Vector2(280f, 520f), Color.clear);
        border.raycastTarget = false;
        UiRarityVisual rarityVisual = border.gameObject.AddComponent<UiRarityVisual>();
        SerializedObject raritySo = new SerializedObject(rarityVisual);
        raritySo.FindProperty("borderImage").objectReferenceValue = border;
        raritySo.FindProperty("useOutlineBorder").boolValue = true;
        raritySo.ApplyModifiedPropertiesWithoutUndo();

        UpgradeChoiceCardView card = background.gameObject.AddComponent<UpgradeChoiceCardView>();
        SerializedObject cardSo = new SerializedObject(card);
        cardSo.FindProperty("selectButton").objectReferenceValue = button;
        cardSo.FindProperty("buffNameText").objectReferenceValue = buffNameText;
        cardSo.FindProperty("buffDescriptionText").objectReferenceValue = buffDescriptionText;
        cardSo.FindProperty("buffIconImage").objectReferenceValue = buffIconImage;
        cardSo.FindProperty("learnHintText").objectReferenceValue = learnHintText;
        cardSo.FindProperty("newBadgeRoot").objectReferenceValue = newBadge;
        cardSo.FindProperty("rarityVisual").objectReferenceValue = rarityVisual;
        cardSo.ApplyModifiedPropertiesWithoutUndo();
        background.gameObject.SetActive(false);
        return card;
    }

    /// <summary>创建带 AD 角标的激励广告按钮。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="position">位置。</param>
    /// <param name="size">尺寸。</param>
    /// <param name="label">按钮文本。</param>
    private static UiRewardedAdButton CreateRewardedAdButton(RectTransform parent, string name, Vector2 position, Vector2 size, string label)
    {
        Image background = CreatePanel(parent, name, position, size, PrimaryCyan);
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        TMP_Text labelText = CreateText(background.rectTransform, "LabelText", label, 32, TextWhite, TextAlignmentOptions.Center, new Vector2(-20f, 0f), new Vector2(size.x - 80f, size.y));
        Image adBadge = CreatePanel(background.rectTransform, "AdBadge", new Vector2(size.x * 0.32f, 0f), new Vector2(52f, 36f), AccentAmber);
        TMP_Text adBadgeText = CreateText(adBadge.rectTransform, "AdBadgeText", "AD", 18, TextWhite, TextAlignmentOptions.Center, Vector2.zero, new Vector2(52f, 36f));

        UiRewardedAdButton widget = background.gameObject.AddComponent<UiRewardedAdButton>();
        SerializedObject so = new SerializedObject(widget);
        so.FindProperty("button").objectReferenceValue = button;
        so.FindProperty("labelText").objectReferenceValue = labelText;
        so.FindProperty("adBadgeImage").objectReferenceValue = adBadge;
        so.FindProperty("adBadgeText").objectReferenceValue = adBadgeText;
        so.ApplyModifiedPropertiesWithoutUndo();
        return widget;
    }

    /// <summary>创建波次过渡提示面板。</summary>
    /// <param name="canvasRoot">Canvas 根节点。</param>
    private static WaveTransitionPanelUI CreateWaveTransitionPanel(RectTransform canvasRoot)
    {
        WaveTransitionPanelUI panel = CreateSimpleOverlayPanel<WaveTransitionPanelUI>(
            canvasRoot,
            "WaveTransitionPanel",
            GameConstants.UiPanelIds.WaveTransition,
            "WAVE INBOUND");
        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("bannerText").objectReferenceValue =
            panel.transform.Find("Content/BannerText")?.GetComponent<TMP_Text>();
        so.FindProperty("subtitleText").objectReferenceValue =
            panel.transform.Find("Content/SubtitleText")?.GetComponent<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    /// <summary>
    /// 创建战斗结算面板：时长 / 波次 / 击杀 / 金币 / 钻石 / 升级卡清单 + 再次部署与返回基地按钮。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 原先走 <see cref="CreateSimpleOverlayPanel{T}"/>，通用工厂只写 <c>headerText</c>，
    /// 其余 7 个序列化字段在 <c>BattleScene.unity</c> 里全落成 <c>{fileID: 0}</c>
    /// （docs/TODO.md 已知缺陷第 2 条）：结算面板只剩一行标题，
    /// 且 <c>redeployButton</c> / <c>baseButton</c> 未绑导致两个出口按钮都点不动。
    /// </para>
    /// <para>
    /// 这里逐个 <c>FindProperty</c> 写全，字段名与 <see cref="GameOverPanelUI"/> 的
    /// <c>[SerializeField]</c> 逐字一致。<c>root</c> 仍指向面板自身（与其他 overlay 面板同形），
    /// 由 <see cref="UIManager"/> 在 GameOver 状态下 <c>Show()</c> 时激活。
    /// </para>
    /// </remarks>
    /// <param name="canvasRoot">Canvas 根节点。</param>
    private static GameOverPanelUI CreateGameOverPanel(RectTransform canvasRoot)
    {
        GameObject panelRoot = new GameObject("GameOverPanel", typeof(RectTransform), typeof(GameOverPanelUI), typeof(UiPanelTransition));
        panelRoot.transform.SetParent(canvasRoot, false);
        StretchFull(panelRoot.GetComponent<RectTransform>());

        Image scrim = CreatePanel(panelRoot.transform as RectTransform, "Scrim", Vector2.zero, ReferenceResolution, Scrim);
        StretchFull(scrim.rectTransform);

        RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(panelRoot.transform, false);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(860f, 1020f);

        CreatePanel(content, "PanelBg", Vector2.zero, new Vector2(860f, 1020f), PanelSteel);
        TMP_Text headerText = CreateText(content, "HeaderText", "任务终止 // REPORT", 42, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 430f), new Vector2(720f, 64f));
        TMP_Text durationText = CreateText(content, "DurationText", "存活时长 00:00", 30, TextWhite, TextAlignmentOptions.MidlineLeft, new Vector2(-160f, 320f), new Vector2(460f, 48f));
        TMP_Text waveText = CreateText(content, "WaveText", "最高波次 WAVE-1", 30, TextWhite, TextAlignmentOptions.MidlineLeft, new Vector2(-160f, 252f), new Vector2(460f, 48f));
        TMP_Text killText = CreateText(content, "KillText", "击杀数 0", 28, TextSecondary, TextAlignmentOptions.MidlineLeft, new Vector2(-160f, 184f), new Vector2(460f, 48f));
        TMP_Text goldRewardText = CreateText(content, "GoldRewardText", "+0 废料金", 28, AccentAmber, TextAlignmentOptions.MidlineLeft, new Vector2(-160f, 112f), new Vector2(460f, 48f));
        TMP_Text diamondRewardText = CreateText(content, "DiamondRewardText", "+0 量子钻", 28, PrimaryCyan, TextAlignmentOptions.MidlineLeft, new Vector2(-160f, 44f), new Vector2(460f, 48f));

        CreatePanel(content, "CardDivider", new Vector2(0f, -10f), new Vector2(720f, 4f), PanelDeep);
        TMP_Text cardListText = CreateText(content, "CardListText", "本局未获得升级卡", 26, TextSecondary, TextAlignmentOptions.TopLeft, new Vector2(0f, -130f), new Vector2(720f, 240f));

        Button redeployButton = CreateButton(content, "RedeployButton", new Vector2(-185f, -420f), new Vector2(330f, 100f), "再次部署", PrimaryCyan);
        Button baseButton = CreateButton(content, "BaseButton", new Vector2(185f, -420f), new Vector2(330f, 100f), "返回基地", AccentAmber);

        GameOverPanelUI panel = panelRoot.GetComponent<GameOverPanelUI>();
        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("panelId").stringValue = GameConstants.UiPanelIds.GameOver;
        so.FindProperty("root").objectReferenceValue = panelRoot;
        so.FindProperty("transition").objectReferenceValue = panelRoot.GetComponent<UiPanelTransition>();
        so.FindProperty("headerText").objectReferenceValue = headerText;
        so.FindProperty("durationText").objectReferenceValue = durationText;
        so.FindProperty("waveText").objectReferenceValue = waveText;
        so.FindProperty("killText").objectReferenceValue = killText;
        so.FindProperty("goldRewardText").objectReferenceValue = goldRewardText;
        so.FindProperty("diamondRewardText").objectReferenceValue = diamondRewardText;
        so.FindProperty("cardListText").objectReferenceValue = cardListText;
        so.FindProperty("redeployButton").objectReferenceValue = redeployButton;
        so.FindProperty("baseButton").objectReferenceValue = baseButton;
        so.FindProperty("mainSceneName").stringValue = "MainScene";
        so.ApplyModifiedPropertiesWithoutUndo();
        panelRoot.SetActive(false);
        return panel;
    }

    /// <summary>
    /// 创建战术暂停面板：标题 + 继续战斗 / 重新开始 / 返回基地三个出口。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 原先走 <see cref="CreateSimpleOverlayPanel{T}"/>，那条通用工厂只写 <c>panelId</c> / <c>root</c> /
    /// <c>titleText</c>，子树里根本没有 Button 节点，于是 <c>BattleScene.unity</c> 的
    /// <c>resumeButton</c> / <c>restartButton</c> / <c>mainMenuButton</c> 全是 <c>{fileID: 0}</c>
    /// （docs/TODO.md 已知缺陷第 14 条）。<see cref="PausePanelUI.Awake"/> 的挂载逐个判空，
    /// 所以不报错，但 <c>GameManager.ResumeGame()</c> 的全仓唯一调用点永不触发 ——
    /// 战斗中点一次 HUD 顶栏暂停就永久卡在暂停屏。
    /// </para>
    /// <para>
    /// 写法与 <see cref="CreateGameOverPanel"/> 同形：<c>root</c> 指向面板自身、宿主末尾置为隐藏，
    /// 由 <see cref="UIManager"/> 在 Paused 状态下 <c>Show()</c> 时激活。
    /// <c>PausePanelUI.Awake</c> 不调 <c>Hide()</c>，所以宿主默认隐藏不会像缺陷 9 那样吞掉首次弹窗。
    /// 序列化字段与 <see cref="PausePanelUI"/> 的 <c>[SerializeField]</c> 逐字一致，逐个写全。
    /// </para>
    /// </remarks>
    /// <param name="canvasRoot">Canvas 根节点。</param>
    private static PausePanelUI CreatePausePanel(RectTransform canvasRoot)
    {
        GameObject panelRoot = new GameObject(
            "PausePanel", typeof(RectTransform), typeof(PausePanelUI), typeof(UiPanelTransition));
        panelRoot.transform.SetParent(canvasRoot, false);
        StretchFull(panelRoot.GetComponent<RectTransform>());

        Image scrim = CreatePanel(panelRoot.transform as RectTransform, "Scrim", Vector2.zero, ReferenceResolution, Scrim);
        StretchFull(scrim.rectTransform);

        RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(panelRoot.transform, false);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(800f, 640f);

        CreatePanel(content, "PanelBg", Vector2.zero, new Vector2(800f, 640f), PanelSteel);
        TMP_Text titleText = CreateText(content, "HeaderText", "战术暂停", 42, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 240f), new Vector2(700f, 64f));
        CreatePanel(content, "Divider", new Vector2(0f, 178f), new Vector2(700f, 4f), PanelDeep);

        Button resumeButton = CreateButton(content, "ResumeButton", new Vector2(0f, 60f), new Vector2(560f, 120f), "继续战斗", PrimaryCyan);
        Button restartButton = CreateButton(content, "RestartButton", new Vector2(-140f, -90f), new Vector2(260f, 100f), "重新开始", AccentAmber);
        Button mainMenuButton = CreateButton(content, "MainMenuButton", new Vector2(140f, -90f), new Vector2(260f, 100f), "返回基地", CardHeader);

        PausePanelUI panel = panelRoot.GetComponent<PausePanelUI>();
        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("panelId").stringValue = GameConstants.UiPanelIds.Pause;
        so.FindProperty("root").objectReferenceValue = panelRoot;
        so.FindProperty("transition").objectReferenceValue = panelRoot.GetComponent<UiPanelTransition>();
        so.FindProperty("titleText").objectReferenceValue = titleText;
        so.FindProperty("resumeButton").objectReferenceValue = resumeButton;
        so.FindProperty("restartButton").objectReferenceValue = restartButton;
        so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuButton;
        so.FindProperty("mainSceneName").stringValue = "MainScene";
        so.ApplyModifiedPropertiesWithoutUndo();
        panelRoot.SetActive(false);
        return panel;
    }

    /// <summary>
    /// 先按名字清掉旧的 <c>PausePanel</c> 节点再重建，保证增量菜单可重复跑（幂等）。
    /// </summary>
    /// <param name="canvasRoot">Canvas 根节点。</param>
    private static PausePanelUI RebuildPausePanel(RectTransform canvasRoot)
    {
        Transform existing = canvasRoot.Find("PausePanel");
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        return CreatePausePanel(canvasRoot);
    }

    /// <summary>把重建出的暂停面板写回 <see cref="UIManager"/> 的 <c>pausePanel</c> 字段。</summary>
    /// <param name="canvasObject">承载 UIManager 的 Canvas 节点。</param>
    /// <param name="panel">新的暂停面板。</param>
    private static void BindPausePanel(GameObject canvasObject, PausePanelUI panel)
    {
        UIManager uiManager = canvasObject.GetComponent<UIManager>();
        if (uiManager == null)
        {
            Debug.LogError("[BattleSceneUiBuilder] UICanvas 上没有 UIManager，暂停面板未绑定，请手工检查。");
            return;
        }

        SerializedObject so = new SerializedObject(uiManager);
        SerializedProperty property = so.FindProperty("pausePanel");
        if (property == null)
        {
            Debug.LogError("[BattleSceneUiBuilder] UIManager 上没有 pausePanel 序列化字段，请手工检查绑定。");
            return;
        }

        property.objectReferenceValue = panel;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T CreateSimpleOverlayPanel<T>(RectTransform canvasRoot, string name, string panelId, string title)
        where T : UiPanelBase
    {
        GameObject panelRoot = new GameObject(name, typeof(RectTransform), typeof(T), typeof(UiPanelTransition));
        panelRoot.transform.SetParent(canvasRoot, false);
        StretchFull(panelRoot.GetComponent<RectTransform>());

        Image scrim = CreatePanel(panelRoot.transform as RectTransform, "Scrim", Vector2.zero, ReferenceResolution, Scrim);
        StretchFull(scrim.rectTransform);

        RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(panelRoot.transform, false);
        content.sizeDelta = new Vector2(800f, 500f);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        content.anchoredPosition = Vector2.zero;

        Image panelBg = CreatePanel(content, "PanelBg", Vector2.zero, new Vector2(800f, 500f), PanelSteel);
        TMP_Text bannerText = CreateText(content, "BannerText", title, 40, TextWhite, TextAlignmentOptions.Center, new Vector2(0f, 80f), new Vector2(700f, 60f));
        TMP_Text subtitleText = CreateText(content, "SubtitleText", "...", 28, TextSecondary, TextAlignmentOptions.Center, new Vector2(0f, 0f), new Vector2(700f, 50f));

        T panel = panelRoot.GetComponent<T>();
        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("panelId").stringValue = panelId;
        so.FindProperty("root").objectReferenceValue = panelRoot;

        // 仅 PausePanelUI 需要标题接线；GameOverPanelUI 已改由 CreateGameOverPanel 逐字段生成。
        if (panel is PausePanelUI)
        {
            so.FindProperty("titleText").objectReferenceValue = bannerText;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        panelRoot.SetActive(false);
        return panel;
    }

    /// <summary>创建 Slider 控件。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="position">位置。</param>
    /// <param name="size">尺寸。</param>
    /// <param name="fillColor">填充色。</param>
    private static Slider CreateSlider(RectTransform parent, string name, Vector2 position, Vector2 size, Color fillColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image background = CreatePanel(rect, "Background", Vector2.zero, size, PanelDeep);
        StretchFull(background.rectTransform);
        Image fill = CreatePanel(rect, "Fill", Vector2.zero, size, fillColor);
        StretchFull(fill.rectTransform);

        Slider slider = go.GetComponent<Slider>();
        slider.targetGraphic = background;
        slider.fillRect = fill.rectTransform;
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }

    /// <summary>创建带标签的 Button。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="position">位置。</param>
    /// <param name="size">尺寸。</param>
    /// <param name="label">标签文本。</param>
    /// <param name="color">背景色。</param>
    private static Button CreateButton(RectTransform parent, string name, Vector2 position, Vector2 size, string label, Color color)
    {
        Image background = CreatePanel(parent, name, position, size, color);
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        CreateText(background.rectTransform, "Label", label, 28, TextWhite, TextAlignmentOptions.Center, Vector2.zero, size);
        return button;
    }

    /// <summary>创建 Image 面板。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="anchoredPosition">锚点坐标。</param>
    /// <param name="size">尺寸。</param>
    /// <param name="color">颜色。</param>
    private static Image CreatePanel(RectTransform parent, string name, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    /// <summary>创建 TMP 文本节点。</summary>
    /// <param name="parent">父级。</param>
    /// <param name="name">节点名称。</param>
    /// <param name="text">文本。</param>
    /// <param name="fontSize">字号。</param>
    /// <param name="color">颜色。</param>
    /// <param name="alignment">对齐。</param>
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
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = size.y > fontSize * 1.5f;
        return tmp;
    }

    /// <summary>将 RectTransform 四向拉伸铺满父节点。</summary>
    /// <param name="rect">目标 RectTransform。</param>
    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    /// <summary>解析 HTML 颜色字符串。</summary>
    /// <param name="html">十六进制颜色值。</param>
    private static Color Hex(string html) =>
        ColorUtility.TryParseHtmlString(html, out Color color) ? color : Color.white;
}
#endif
