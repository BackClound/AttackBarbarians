#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 把 MainScene 的六个弹窗宿主提到与 <c>BottomNav</c> 同级的常驻 <c>PopupLayerRoot</c> 下，
/// 修掉「弹窗不随页面切换收口」的结构成因（docs/TODO.md 缺陷 15 的根治半边）。
/// </summary>
/// <remarks>
/// <para><b>结构：</b><c>MainSceneUI / PopupLayerRoot</c> —— 全屏拉伸、常驻激活、排在 <c>BottomNav</c> 之后，
/// 并且自带一层 <c>Canvas</c>(<c>overrideSorting</c>, <c>sortingOrder = 100</c>) + <c>GraphicRaycaster</c>。
/// 排序值与 <see cref="MainScenePopupInputBlockerBuilder.PopupSortingOrder"/> 同值，所以点穿底栏这件事
/// 由这一层统一保证，不再依赖每个弹窗 <c>Root</c> 上各挂一个子 Canvas（那条菜单仍幂等可跑，两者并存无害）。</para>
/// <para><b>为什么宿主必须常驻激活：</b>CLAUDE.md §3 的 builder 规约 —— 组件挂常驻激活的宿主、显隐交给序列化的
/// <c>root</c> 子节点。把整层 <c>SetActive(false)</c> 会让弹窗 Presenter 的 <c>Awake</c> 与 <c>OnEnable</c> 订阅
/// 推迟到首次进页面才发生，正是缺陷 9 那类「首次不弹窗」的成因，所以收口只能靠 <c>MainSceneView.CloseOpenPopups()</c>
/// 逐个 <c>Hide()</c>，不能整层关。</para>
/// <para><b>幂等：</b>层已存在就只校排序与兄弟次序；宿主已在层内就跳过。重复执行本菜单不会叠节点。</para>
/// <para><b>不跑本菜单会怎样：</b>代码侧完全兼容 —— <c>MainSceneView.popupLayer</c> 为空时
/// <c>CloseOpenPopups()</c> 直接返回，弹窗仍在页面根下、靠各面板 <c>OnDisable</c> 自收口（Fix-10 的兜底），
/// 行为与本轮之前一致。</para>
/// </remarks>
public static class PopupLayerEditorUtility
{
    /// <summary>常驻弹窗层节点名，与 <c>MainSceneView</c> 的层级注释一致。</summary>
    public const string PopupLayerNodeName = "PopupLayerRoot";

    /// <summary>弹窗层排序值：与 <see cref="MainScenePopupInputBlockerBuilder.PopupSortingOrder"/> 同一档，高于底栏。</summary>
    public const int PopupSortingOrder = MainScenePopupInputBlockerBuilder.PopupSortingOrder;

    /// <summary>场景里应有六个弹窗面板，少一个就说明有面板被删了却没同步本菜单。</summary>
    private const int PopupPanelExpectCount = 6;

    /// <summary>菜单项可用性：MainScene 资产存在。</summary>
    [MenuItem("Attack Barbarians/UI/Consolidate Popup Layer In MainScene", true)]
    private static bool ValidateMenu()
    {
        return File.Exists(MainScenePath);
    }

    /// <summary>菜单：在 MainScene 建出常驻弹窗层并把六个宿主移进去。</summary>
    [MenuItem("Attack Barbarians/UI/Consolidate Popup Layer In MainScene")]
    public static void ConsolidatePopupLayerInMainScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[PopupLayer] 无法打开场景 {MainScenePath}。");
            return;
        }

        if (!TryResolveCanvasRoot(out RectTransform canvasRoot, out MainSceneView view))
        {
            return;
        }

        RectTransform layer = EnsurePopupLayer(canvasRoot);
        int moved = MovePopupHostsToLayer(layer, out int found);
        bool bound = BindPopupLayer(view, layer);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(
            $"[PopupLayer] 弹窗层已就位：{found}/{PopupPanelExpectCount} 个弹窗面板，本次移动 {moved} 个宿主，" +
            $"MainSceneView.popupLayer {(bound ? "已绑定" : "未绑定（见上面的报错）")}。" +
            "验收：打开任一主城弹窗后切到底栏其它页，回来应当看不到该弹窗、再点入口还能重新打开。");
    }

    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    /// <summary>
    /// 找到或创建常驻弹窗层：全屏拉伸、常驻激活、排在 <c>BottomNav</c> 之后，并配一层排序 Canvas 与 raycaster。
    /// 供全量重建路径（<c>MainSceneBuilder</c> / 各面板 builder）与增量菜单共用，两条路径产物一致。
    /// </summary>
    /// <param name="canvasRoot">MainScene 的 Canvas 根节点。</param>
    /// <returns>弹窗层的 <see cref="RectTransform"/>；<paramref name="canvasRoot"/> 为空时返回 null。</returns>
    public static RectTransform EnsurePopupLayer(RectTransform canvasRoot)
    {
        if (canvasRoot == null)
        {
            Debug.LogError("[PopupLayer] canvasRoot 为空，无法创建 PopupLayerRoot。");
            return null;
        }

        Transform existing = FindChildRecursive(canvasRoot, PopupLayerNodeName);
        GameObject layerObject;
        if (existing != null)
        {
            layerObject = existing.gameObject;
        }
        else
        {
            layerObject = new GameObject(PopupLayerNodeName, typeof(RectTransform));
            layerObject.transform.SetParent(canvasRoot, false);
        }

        RectTransform layer = layerObject.GetComponent<RectTransform>();
        UiPageStructureEditorUtility.StretchFull(layer);
        layerObject.SetActive(true);

        EnsureSortingCanvas(layerObject);

        // 层级顺序也要在底栏之后：万一引擎的排序行为与预期不符，这一条是第二道保险。
        layer.SetAsLastSibling();
        return layer;
    }

    /// <summary>
    /// 把六个弹窗宿主移进弹窗层。判据是<b>面板组件</b>而不是节点名：按 builder 规约组件一定挂在宿主上，
    /// 于是宿主改名也不会漏。
    /// </summary>
    /// <param name="layer">目标弹窗层。</param>
    /// <param name="found">场景里找到的弹窗面板总数。</param>
    /// <returns>真的换了父节点的宿主数。</returns>
    public static int MovePopupHostsToLayer(RectTransform layer, out int found)
    {
        found = 0;
        if (layer == null)
        {
            return 0;
        }

        int moved = 0;
        moved += MoveHosts(UnityEngine.Object.FindObjectsByType<MetaRewardPagePanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "MetaRewardPagePanel", layer, ref found);
        moved += MoveHosts(UnityEngine.Object.FindObjectsByType<UpgradeCardRewardPopupPanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "UpgradeCardRewardPopup", layer, ref found);
        moved += MoveHosts(UnityEngine.Object.FindObjectsByType<DailyRewardPanelUI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "DailyRewardPanel", layer, ref found);
        moved += MoveHosts(UnityEngine.Object.FindObjectsByType<UpgradeCardBagPanelUI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "UpgradeCardBagPanel", layer, ref found);
        moved += MoveHosts(UnityEngine.Object.FindObjectsByType<ShopCrateRewardPopupPanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "ShopCrateRewardPopup", layer, ref found);
        moved += MoveHosts(UnityEngine.Object.FindObjectsByType<ShopCratePoolPreviewPanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "ShopCratePoolPreview", layer, ref found);

        if (found == 0)
        {
            Debug.LogError("[PopupLayer] 六个弹窗面板一个都没找到，先跑对应的 Build 菜单再来。");
        }
        else if (found < PopupPanelExpectCount)
        {
            Debug.LogWarning(
                $"[PopupLayer] 预期 {PopupPanelExpectCount} 个弹窗面板，实际找到 {found} 个，" +
                "少掉的那些没被移动，请对照 docs/TODO.md 缺陷 10 / 15 的清单确认是否已被删除或改名。");
        }

        return moved;
    }

    /// <summary>
    /// 把 <c>MainSceneView.popupLayer</c> 指到弹窗层。字段为空时运行时的统一收口不会生效，所以这里必须硬报。
    /// </summary>
    /// <param name="view">场景里的 <c>MainSceneView</c>，可为 null。</param>
    /// <param name="layer">弹窗层。</param>
    /// <returns>绑定成功返回 true。</returns>
    public static bool BindPopupLayer(MainSceneView view, RectTransform layer)
    {
        if (view == null)
        {
            Debug.LogError(
                "[PopupLayer] 场景里没有 MainSceneView，弹窗层的收口入口接不上。" +
                "请先跑 Attack Barbarians → UI → Create MainScene（或 Build Shop Page）建出 Canvas 根。");
            return false;
        }

        if (layer == null)
        {
            return false;
        }

        SerializedObject serialized = new SerializedObject(view);
        SerializedProperty property = serialized.FindProperty("popupLayer");
        if (property == null)
        {
            Debug.LogError("[PopupLayer] MainSceneView 上没有 popupLayer 序列化字段，代码与场景不同步（脚本改动没编译？）。");
            return false;
        }

        if (property.objectReferenceValue != layer.gameObject)
        {
            property.objectReferenceValue = layer.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);
        }

        return true;
    }

    /// <summary>
    /// 从场景里定位 Canvas 根（<c>MainSceneView</c> 所在节点）。“主城默认只激活战斗页”，
    /// 所以查找一律带 <see cref="FindObjectsInactive.Include"/>。
    /// </summary>
    /// <param name="canvasRoot">Canvas 根的 <see cref="RectTransform"/>。</param>
    /// <param name="view">场景里的 <c>MainSceneView</c>，找不到时为 null。</param>
    /// <returns>定位成功返回 true。</returns>
    public static bool TryResolveCanvasRoot(out RectTransform canvasRoot, out MainSceneView view)
    {
        view = UnityEngine.Object.FindFirstObjectByType<MainSceneView>(FindObjectsInactive.Include);
        canvasRoot = view != null ? view.transform as RectTransform : null;
        if (canvasRoot == null)
        {
            Debug.LogError(
                "[PopupLayer] 未找到 MainSceneView 所在的 Canvas 根，无法建弹窗层。" +
                "请确认 Assets/Scenes/MainScene.unity 已跑过 Attack Barbarians → UI → Create MainScene。");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 面板 builder 用的一站式入口：解析 Canvas 根 → 建/取弹窗层 → 把场景里已有的弹窗宿主先收进层里 →
    /// 返回可直接当父节点用的 <see cref="RectTransform"/>。解析不到时退回 <paramref name="fallback"/>，
    /// 让 builder 继续按老结构建宿主，不至于把整条 Build 菜单做挂。
    /// </summary>
    /// <remarks>
    /// <b>为什么要顺带搬已有宿主：</b>各 Build 菜单只 <c>DestroyImmediate</c> 自己父节点下的同名旧宿主。
    /// 若弹窗层刚由别的菜单建出来、而本菜单的宿主还留在页面根下，直接在新父节点下建一份就会留下
    /// <b>两份</b> <c>UpgradeCardRewardPopupPanel</c> 这类 <c>OnEnable</c> 订阅事件的组件 —— 症状是点一次发卡弹两次。
    /// 先搬再建，任何菜单以任何顺序跑都幂等。
    /// </remarks>
    /// <param name="fallback">解析失败时的兜底父节点（一般是原来的页面根）。</param>
    /// <returns>弹窗层或 <paramref name="fallback"/>。</returns>
    public static RectTransform ResolvePopupLayerOrDefault(Transform fallback)
    {
        if (TryResolveCanvasRoot(out RectTransform canvasRoot, out _))
        {
            RectTransform layer = EnsurePopupLayer(canvasRoot);
            if (layer != null)
            {
                if (MovePopupHostsToLayer(layer, out _) > 0)
                {
                    Debug.Log("[PopupLayer] 已把留在页面根下的弹窗宿主搬进 PopupLayerRoot，本菜单随后只重建自己那一个。");
                }

                return layer;
            }
        }
        else if (fallback == null)
        {
            return null;
        }

        if (fallback == null)
        {
            Debug.LogError("[PopupLayer] 既没有 MainSceneView 也没有可用的兜底父节点，弹窗无处可挂。");
            return null;
        }

        Debug.LogWarning(
            "[PopupLayer] 没能建出 PopupLayerRoot，弹窗按老结构挂在页面根下（切页收口退回各面板 OnDisable 兜底）。");
        return fallback as RectTransform;
    }

    /// <summary>给弹窗层补齐排序 Canvas 与 GraphicRaycaster，已存在时只校属性。</summary>
    /// <param name="layerObject">弹窗层节点。</param>
    private static void EnsureSortingCanvas(GameObject layerObject)
    {
        Canvas canvas = layerObject.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = layerObject.AddComponent<Canvas>();
        }

        SerializedObject serialized = new SerializedObject(canvas);
        SerializedProperty overrideSorting = serialized.FindProperty("m_OverrideSorting");
        SerializedProperty sortingOrder = serialized.FindProperty("m_SortingOrder");
        if (overrideSorting == null || sortingOrder == null)
        {
            Debug.LogError(
                "[PopupLayer] Canvas 上找不到 m_OverrideSorting / m_SortingOrder 字段，引擎内部字段名可能已变，" +
                "请对照 Assets/Scenes/MainScene.unity 里的 Canvas 块修正本菜单。");
            return;
        }

        if (!overrideSorting.boolValue || sortingOrder.intValue != PopupSortingOrder)
        {
            overrideSorting.boolValue = true;
            sortingOrder.intValue = PopupSortingOrder;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        if (layerObject.GetComponent<GraphicRaycaster>() == null)
        {
            layerObject.AddComponent<GraphicRaycaster>();
        }
    }

    /// <summary>把某一类弹窗面板的宿主移进弹窗层。</summary>
    /// <typeparam name="T">弹窗面板组件类型。</typeparam>
    /// <param name="panels">场景里找到的面板（含未激活对象）。</param>
    /// <param name="hostName">宿主节点名，仅用于日志定位。</param>
    /// <param name="layer">弹窗层。</param>
    /// <param name="found">面板总数（累加）。</param>
    /// <returns>真的换了父节点的宿主数。</returns>
    private static int MoveHosts<T>(T[] panels, string hostName, RectTransform layer, ref int found)
        where T : Component
    {
        if (panels == null)
        {
            return 0;
        }

        int moved = 0;
        for (int i = 0; i < panels.Length; i++)
        {
            T panel = panels[i];
            if (panel == null)
            {
                continue;
            }

            found++;
            Transform host = panel.transform;
            if (host.parent == layer)
            {
                continue;
            }

            // worldPositionStays = false：全屏拉伸的宿主换父后 local 值原样保留，几何不受影响。
            host.SetParent(layer, false);
            host.SetAsLastSibling();
            moved++;
            Debug.Log($"[PopupLayer] {hostName} 已从 {GetPath(host.parent)} 移到 {GetPath(layer)}。");
        }

        return moved;
    }

    /// <summary>递归按名字找子节点（场景里的层级可能已被其它增量菜单改过，不能只找直接子节点）。</summary>
    /// <param name="root">起始节点。</param>
    /// <param name="name">目标节点名。</param>
    /// <returns>找到的变换，没有则 null。</returns>
    private static Transform FindChildRecursive(Transform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == name)
            {
                return child;
            }

            Transform nested = FindChildRecursive(child, name);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    /// <summary>拼出到根的相对路径，只用于日志。</summary>
    /// <param name="transform">目标节点，可为 null。</param>
    /// <returns>形如 <c>MainSceneUI/PopupLayerRoot</c> 的路径。</returns>
    private static string GetPath(Transform transform)
    {
        if (transform == null)
        {
            return "<null>";
        }

        string path = transform.name;
        Transform parent = transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }

        return path;
    }
}
#endif
