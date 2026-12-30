#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 给 MainScene 的六个弹窗 <c>Root</c> 补 <c>Canvas</c>(overrideSorting) + <c>GraphicRaycaster</c>，
/// 修掉「弹窗遮罩盖不住底栏、底栏可点穿」（docs/TODO.md 缺陷 10）。
/// </summary>
/// <remarks>
/// <para><b>为什么会点穿（已核到场景与 builder）：</b><c>MainSceneUI</c> 上只有一个 <c>Canvas</c>
/// （<c>m_SortingOrder: 0</c>、<c>m_OverrideSorting: 0</c>）和一个 <c>GraphicRaycaster</c>，
/// 同一 Canvas 内的渲染与点击优先级都由层级顺序决定。
/// <see cref="UiPageStructureEditorUtility.PinBottomNavToCanvas"/> 刻意把 <c>BottomNav</c>
/// <c>SetAsLastSibling()</c>（要它盖住页面内容），于是排在所有页面之后的 <c>BottomNav</c>
/// 优先级高于 <c>BattlePagePanelRoot</c> / <c>ShopPageRoot</c> 里的弹窗遮罩。
/// 六个弹窗的 <c>Scrim</c> 本身是全屏拉伸且 <c>m_RaycastTarget: 1</c>（逐个在 <c>Assets/Scenes/MainScene.unity</c> 里复核过），
/// 缺的只是排序优先级 —— 所以 EventSystem 先命中 <c>BottomNav</c>，弹窗开着时底栏照样能点、遮罩也盖不住它。</para>
/// <para><b>修法：</b>给弹窗 <c>Root</c> 加一个 <c>overrideSorting = true</c> + <c>sortingOrder = 100</c> 的子 Canvas
/// 并配一个 <c>GraphicRaycaster</c>。子 Canvas 的排序高于 Canvas 根的 0：遮罩既盖得住底栏，
/// 点击也先由子 Canvas 的 raycaster 判定（它判不中才会回落到根 raycaster），底栏因此被硬阻断。
/// 层级结构与 <c>PinBottomNavToCanvas</c> 的设计都不动 —— 页面级的 <c>TopResourceBar</c> / <c>TechPageRoot</c>
/// 一类不加，否则会把整页抬到底栏之上，反而破坏分页。</para>
/// <para><b>为什么加在 <c>Root</c> 而不是宿主上：</b>宿主按 builder 规约常驻激活（Presenter 的 <c>Awake</c> 要跑、
/// <c>OnEnable</c> 订阅要生效），而 <c>Root</c> 只在弹窗打开时激活。挂在 <c>Root</c> 上，弹窗关着时
/// 这层 Canvas 与它的 <c>GraphicRaycaster</c> 一起停用，不会留下隐形的全屏拦截层。</para>
/// <para><b>幂等：</b>组件已存在时只校排序值；重复执行本菜单不会叠组件。跑完 <c>UI → Create MainScene</c>
/// 全量重建后需要重跑一次本菜单（重建会清掉这几个子 Canvas）。</para>
/// <para><b>不管什么：</b>只动 MainScene。BattleScene 的弹窗不在本轮范围 —— 那个场景没有 <c>BottomNav</c>
/// （<c>grep -c "m_Name: BottomNav" Assets/Scenes/BattleScene.unity</c> = 0），点穿底栏的症状在那里不存在。</para>
/// <para><b>与缺陷 15 的弹窗层关系：</b><see cref="PopupLayerEditorUtility"/> 已把同一档排序
/// （<see cref="PopupSortingOrder"/>）上提到 <c>PopupLayerRoot</c> 一层，六个弹窗因此自动继承，
/// 不再必靠本菜单。本菜单仍然幂等可跑，Root 上多出的子 Canvas 与层上的并存无害；
/// 只跑本菜单（不跑 <c>Consolidate Popup Layer</c>）时，点穿已修但切页收口仍是旧的 <c>OnDisable</c> 兜底。</para>
/// </remarks>
public static class MainScenePopupInputBlockerBuilder
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    /// <summary>
    /// 弹窗排序层：高于 Canvas 根的 0（含 <c>BottomNav</c>），给以后的系统级提示层留出余量。
    /// 两个弹窗同时打开时排序值相同，仍按层级顺序压叠，与今天的相对关系一致。
    /// </summary>
    public const int PopupSortingOrder = 100;

    /// <summary>菜单项可用性：MainScene 资产存在。</summary>
    [MenuItem("Attack Barbarians/UI/Block Popup Click-Through In MainScene", true)]
    private static bool ValidateMenu()
    {
        return File.Exists(MainScenePath);
    }

    /// <summary>菜单：给 MainScene 六个弹窗 Root 补子 Canvas 与 GraphicRaycaster。</summary>
    [MenuItem("Attack Barbarians/UI/Block Popup Click-Through In MainScene")]
    public static void BlockPopupClickThroughInMainScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[PopupInputBlocker] 无法打开场景 {MainScenePath}。");
            return;
        }

        int changed = 0;
        int checkedCount = 0;
        CountAndCollect(
            UnityEngine.Object.FindObjectsByType<MetaRewardPagePanel>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            "MetaRewardPagePanel",
            ref changed,
            ref checkedCount);
        CountAndCollect(
            UnityEngine.Object.FindObjectsByType<UpgradeCardRewardPopupPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            "UpgradeCardRewardPopup",
            ref changed,
            ref checkedCount);
        CountAndCollect(
            UnityEngine.Object.FindObjectsByType<DailyRewardPanelUI>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            "DailyRewardPanel",
            ref changed,
            ref checkedCount);
        CountAndCollect(
            UnityEngine.Object.FindObjectsByType<UpgradeCardBagPanelUI>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            "UpgradeCardBagPanel",
            ref changed,
            ref checkedCount);
        CountAndCollect(
            UnityEngine.Object.FindObjectsByType<ShopCrateRewardPopupPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            "ShopCrateRewardPopup",
            ref changed,
            ref checkedCount);
        CountAndCollect(
            UnityEngine.Object.FindObjectsByType<ShopCratePoolPreviewPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            "ShopCratePoolPreview",
            ref changed,
            ref checkedCount);

        if (checkedCount == 0)
        {
            Debug.LogError("[PopupInputBlocker] 六个弹窗面板一个都没找到，场景结构可能已变，先跑对应的 Build 菜单再来。");
            return;
        }

        if (checkedCount < PopupPanelExpectCount)
        {
            Debug.LogWarning(
                $"[PopupInputBlocker] 预期 {PopupPanelExpectCount} 个弹窗面板，实际找到 {checkedCount} 个，" +
                "少掉的那些没被处理，请对照 docs/TODO.md 缺陷 10 的清单确认是否已被删除或改名。");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(
            $"[PopupInputBlocker] 已校 {checkedCount} 个弹窗 Root，本次改动 {changed} 个" +
            $"（Canvas.overrideSorting = true，Canvas.sortingOrder = {PopupSortingOrder}，并配 GraphicRaycaster）。" +
            "验收：打开任一弹窗，底栏应既被遮罩盖住又点不动。");
    }

    /// <summary>清单里应有的弹窗面板数，用于发现「某个弹窗被删了却没同步本菜单」。</summary>
    private const int PopupPanelExpectCount = 6;

    /// <summary>逐面板执行 <see cref="EnsurePopupRootBlocking"/> 并累计计数。</summary>
    /// <typeparam name="T">弹窗面板组件类型。</typeparam>
    /// <param name="panels">场景里找到的面板（含未激活对象）。</param>
    /// <param name="hostName">宿主节点名，仅用于日志定位。</param>
    /// <param name="changed">被改动的节点数（累加）。</param>
    /// <param name="checkedCount">找到的面板数（累加）。</param>
    private static void CountAndCollect<T>(T[] panels, string hostName, ref int changed, ref int checkedCount)
        where T : Component
    {
        if (panels == null)
        {
            return;
        }

        for (int i = 0; i < panels.Length; i++)
        {
            T panel = panels[i];
            if (panel == null)
            {
                continue;
            }

            checkedCount++;
            if (EnsurePopupRootBlocking(panel, $"{hostName}（{typeof(T).Name}）"))
            {
                changed++;
            }
        }
    }

    /// <summary>
    /// 给单个弹窗的序列化 <c>root</c> 节点补齐子 Canvas 与 GraphicRaycaster，并校 <c>Scrim</c> 是否吃点击。
    /// </summary>
    /// <param name="panel">弹窗面板组件（须带 <c>[SerializeField] GameObject root</c>）。</param>
    /// <param name="context">日志上下文，一般是「宿主节点名（组件类型）」。</param>
    /// <returns>本次真的动了组件或属性才返回 <c>true</c>；已经是目标状态返回 <c>false</c>。</returns>
    public static bool EnsurePopupRootBlocking(Component panel, string context)
    {
        if (panel == null)
        {
            Debug.LogError($"[PopupInputBlocker] {context}：面板引用为空，未处理。");
            return false;
        }

        GameObject rootGo = ResolvePopupRoot(panel, context);
        bool changed = false;

        Canvas canvas = rootGo.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = rootGo.AddComponent<Canvas>();
            changed = true;
        }

        SerializedObject serialized = new SerializedObject(canvas);
        SerializedProperty overrideSorting = serialized.FindProperty("m_OverrideSorting");
        SerializedProperty sortingOrder = serialized.FindProperty("m_SortingOrder");
        if (overrideSorting == null || sortingOrder == null)
        {
            // 属性名对不上说明 Canvas 的内部序列化字段变了，此时宁可不写，也别默默留着一个盖不住底栏的弹窗。
            Debug.LogError(
                $"[PopupInputBlocker] {context}：Canvas 上找不到 m_OverrideSorting / m_SortingOrder 字段，" +
                "引擎版本可能已改内部字段名，请对照 Assets/Scenes/MainScene.unity 里的 Canvas 块修正本菜单。");
            return changed;
        }

        if (!overrideSorting.boolValue || sortingOrder.intValue != PopupSortingOrder)
        {
            overrideSorting.boolValue = true;
            sortingOrder.intValue = PopupSortingOrder;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }

        if (rootGo.GetComponent<GraphicRaycaster>() == null)
        {
            rootGo.AddComponent<GraphicRaycaster>();
            changed = true;
        }

        WarnIfScrimNotBlocking(rootGo, context);
        return changed;
    }

    /// <summary>取面板序列化的 <c>root</c> 节点；为空时退回面板自身节点并提示补引用。</summary>
    /// <param name="panel">弹窗面板组件。</param>
    /// <param name="context">日志上下文。</param>
    /// <returns>该挂子 Canvas 的节点。</returns>
    private static GameObject ResolvePopupRoot(Component panel, string context)
    {
        SerializedObject serialized = new SerializedObject(panel);
        SerializedProperty rootProperty = serialized.FindProperty("root");
        GameObject rootGo = rootProperty != null ? rootProperty.objectReferenceValue as GameObject : null;
        if (rootGo != null)
        {
            return rootGo;
        }

        Debug.LogWarning(
            $"[PopupInputBlocker] {context}：序列化 root 为空，子 Canvas 只能挂在面板自身节点上。" +
            "这样弹窗关闭时这层拦截不会停用（UiPanelBase.Awake 里 root 为空才走这条路），请在 Inspector 里补上 root 引用。");
        return panel.gameObject;
    }

    /// <summary>
    /// 校 <c>Root/Scrim</c> 是否真的吃点击：遮罩 <c>raycastTarget</c> 关了的话，补再多 Canvas 也会点穿，
    /// 而 builder 里的 <c>CreatePlainImage</c> 从不写这个字段，全靠 <c>Graphic</c> 的默认值 1，所以这里只报不改。
    /// </summary>
    /// <param name="rootGo">弹窗 Root 节点。</param>
    /// <param name="context">日志上下文。</param>
    private static void WarnIfScrimNotBlocking(GameObject rootGo, string context)
    {
        Transform scrim = rootGo.transform.Find("Scrim");
        if (scrim == null)
        {
            Debug.LogWarning($"{context}：Root 下没有名为 Scrim 的子节点，遮罩不存在，弹窗打开时底栏仍会点穿。");
            return;
        }

        Image scrimImage = scrim.GetComponent<Image>();
        if (scrimImage == null)
        {
            Debug.LogWarning($"{context}：Scrim 上没有 Image，吃不到点击，请在 Inspector 里补一个全屏 Image。");
            return;
        }

        if (!scrimImage.raycastTarget)
        {
            Debug.LogWarning($"{context}：Scrim 的 raycastTarget 为 false，遮罩挡不住点击，请在 Inspector 里勾上。");
        }
    }
}
#endif
