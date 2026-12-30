#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 给 MainScene 的六个弹窗补 <see cref="UiPanelTransition"/>（淡入淡出），
/// 修掉「弹窗瞬间出现 / 瞬间消失、没有进出场」（docs/TODO.md 缺陷 18）。
/// </summary>
/// <remarks>
/// <para><b>为什么过去没有动效：</b><see cref="UiPanelBase"/> 的三个派生面板会在 <c>Show</c>/<c>Hide</c> 里
/// 调 <c>PlayShow</c> / <c>PlayHide</c>，但 MainScene 的六个弹窗宿主都是 builder 现建的，
/// <c>transition</c> 序列化字段从没被写过，于是恒为 null —— 两条分支都退化成直接 <c>SetActive</c>。
/// 另外四个直接继承 <c>MonoBehaviour</c> 的弹窗（<c>MetaRewardPagePanel</c> /
/// <c>UpgradeCardRewardPopupPanel</c> / <c>ShopCrateRewardPopupPanel</c> / <c>ShopCratePoolPreviewPanel</c>）
/// 连调用的地方都没有，本轮在各自 <c>Show</c>/<c>Hide</c> 里补上了同样语义的分支。</para>
/// <para><b>挂在 <c>Root</c> 上，而不是宿主上：</b>宿主按 builder 规约常驻激活，CanvasGroup 挂宿主等于给一个
/// 永久存在的节点改 alpha；挂 <c>Root</c> 才与「<c>Root</c> 才是显隐单位」一致，也和
/// <see cref="MainScenePopupInputBlockerBuilder"/> 把子 Canvas 挂 <c>Root</c> 的取舍同一条线。</para>
/// <para><b>位移为什么关掉：</b><c>UiPanelTransition</c> 默认带 16px 上移。这六个弹窗的 <c>Root</c> 是全屏拉伸
/// （锚点 0→1），位移会让整张遮罩跟着下移，淡入的零点几秒里屏幕顶边会露出一条没压暗的缝。
/// 所以本工具把 <c>slidePixels</c> 统一写成 0，只留 alpha 淡入淡出（BattleScene 那几个定尺寸面板不受影响，照旧带位移）。</para>
/// <para><b>幂等：</b>组件已存在时只校 <c>slidePixels</c> / <c>durationSeconds</c> 与序列化引用，重复跑不叠组件。</para>
/// <para><b>与 <see cref="PopupLayerEditorUtility"/> 的分工：</b>那条菜单管「弹窗挂在哪、切页怎么收口」，本条管「进出场动效」，
/// 互不依赖，谁先跑都行 —— 两边都是按面板组件找宿主，不靠节点名。</para>
/// </remarks>
public static class PopupTransitionEditorUtility
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    /// <summary>全屏拉伸的 Root 上做位移会露顶边缝，统一只淡入淡出。</summary>
    private const float FadeSlidePixels = 0f;

    /// <summary>进出场时长，与 <c>UiPanelTransition</c> 的序列化默认值同值，写死以免以后默认值改了场景跟着变。</summary>
    private const float FadeDurationSeconds = 0.18f;

    /// <summary>菜单项可用性：MainScene 资产存在。</summary>
    [MenuItem("Attack Barbarians/UI/Add Popup Transitions In MainScene", true)]
    private static bool ValidateMenu()
    {
        return File.Exists(MainScenePath);
    }

    /// <summary>菜单：给 MainScene 六个弹窗补淡入淡出并绑定 transition 引用。</summary>
    [MenuItem("Attack Barbarians/UI/Add Popup Transitions In MainScene")]
    public static void AddPopupTransitionsInMainScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[PopupTransition] 无法打开场景 {MainScenePath}。");
            return;
        }

        int changed = 0;
        int found = 0;
        changed += BindAll(UnityEngine.Object.FindObjectsByType<MetaRewardPagePanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "MetaRewardPagePanel", ref found);
        changed += BindAll(UnityEngine.Object.FindObjectsByType<UpgradeCardRewardPopupPanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "UpgradeCardRewardPopup", ref found);
        changed += BindAll(UnityEngine.Object.FindObjectsByType<DailyRewardPanelUI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "DailyRewardPanel", ref found);
        changed += BindAll(UnityEngine.Object.FindObjectsByType<UpgradeCardBagPanelUI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "UpgradeCardBagPanel", ref found);
        changed += BindAll(UnityEngine.Object.FindObjectsByType<ShopCrateRewardPopupPanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "ShopCrateRewardPopup", ref found);
        changed += BindAll(UnityEngine.Object.FindObjectsByType<ShopCratePoolPreviewPanel>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), "ShopCratePoolPreview", ref found);

        if (found == 0)
        {
            Debug.LogError("[PopupTransition] 六个弹窗面板一个都没找到，先跑对应的 Build 菜单再来。");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(
            $"[PopupTransition] 已处理 {found} 个弹窗面板，本次改动 {changed} 个。" +
            "验收：打开任一弹窗应当看到约 0.18s 淡入，关闭时淡出后再消失；连续「再抽一次」不应出现弹窗淡出后自己消失。");
    }

    /// <summary>
    /// 给单个弹窗面板补 CanvasGroup + UiPanelTransition 并写回 <c>transition</c> 序列化字段，
    /// 供各 Build 菜单在<b>自己的 SerializedObject 已 Apply 之后</b>调用。
    /// </summary>
    /// <remarks>
    /// 调用顺序有坑：本方法会在面板上另开一个 <c>SerializedObject</c> 并 Apply，
    /// 若调用方手上还握着未 Apply 的同一个对象的 <c>SerializedObject</c>，随后那次 Apply 会把
    /// <c>transition</c> 又写回 null。所以必须在 Build 菜单 <c>ApplyModifiedPropertiesWithoutUndo()</c> 之后再调，
    /// 并且显式把 <c>root</c> 传进来（别处未 Apply 的 <c>root</c> 引用在这里读出来是空的）。
    /// </remarks>
    /// <param name="panel">弹窗面板组件（派生自 <see cref="UiPanelBase"/> 或直接实现 <see cref="IPopupPanel"/>）。</param>
    /// <param name="rootGo">该弹窗的显隐单位节点，一般是宿主下名为 <c>Root</c> 的子节点；传 null 时退回面板自身节点。</param>
    /// <param name="context">日志上下文，一般写面板名。</param>
    /// <returns>真的改动了场景对象返回 true。</returns>
    public static bool EnsureFadeTransition(Component panel, GameObject rootGo, string context)
    {
        if (panel == null)
        {
            Debug.LogError($"[PopupTransition] {context}：面板为空，跳过。");
            return false;
        }

        bool changed = false;
        if (rootGo == null)
        {
            Debug.LogWarning(
                $"[PopupTransition] {context}：root 为空，CanvasGroup 只能挂在面板自身节点上（弹窗关闭时这层 alpha 不会停用）。");
            rootGo = panel.gameObject;
        }

        CanvasGroup canvasGroup = rootGo.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = rootGo.AddComponent<CanvasGroup>();
            changed = true;
        }

        UiPanelTransition transition = rootGo.GetComponent<UiPanelTransition>();
        if (transition == null)
        {
            transition = rootGo.AddComponent<UiPanelTransition>();
            changed = true;
        }

        SerializedObject transitionSo = new SerializedObject(transition);
        changed |= WriteFloat(transitionSo, "slidePixels", FadeSlidePixels, context);
        changed |= WriteFloat(transitionSo, "durationSeconds", FadeDurationSeconds, context);

        SerializedObject panelSo = new SerializedObject(panel);
        SerializedProperty transitionProperty = panelSo.FindProperty("transition");
        if (transitionProperty == null)
        {
            Debug.LogError(
                $"[PopupTransition] {context}：面板上没有 transition 序列化字段，动效组件白挂（调用点会静默走 SetActive 分支）。" +
                "请确认脚本改动已在 Unity 里编译通过。");
            return changed;
        }

        if (transitionProperty.objectReferenceValue != transition)
        {
            transitionProperty.objectReferenceValue = transition;
            changed = true;
        }

        if (changed)
        {
            panelSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(panel);
            EditorUtility.SetDirty(transition);
        }
        else
        {
            panelSo.ApplyModifiedPropertiesWithoutUndo();
        }

        return changed;
    }

    /// <summary>写一个序列化 float，字段名对不上时硬报（规约：漏一个字段就是运行时静默不生效）。</summary>
    /// <param name="serialized">目标 SerializedObject。</param>
    /// <param name="propertyName">字段名。</param>
    /// <param name="value">期望值。</param>
    /// <param name="context">日志上下文。</param>
    /// <returns>值真的变了返回 true。</returns>
    private static bool WriteFloat(SerializedObject serialized, string propertyName, float value, string context)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"[PopupTransition] {context}：找不到序列化字段 {propertyName}，脚本字段名可能已改。");
            return false;
        }

        if (!Mathf.Approximately(property.floatValue, value))
        {
            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        return false;
    }

    /// <summary>对某一类弹窗面板逐个补动效。</summary>
    /// <typeparam name="T">弹窗面板组件类型。</typeparam>
    /// <param name="panels">场景里找到的面板（含未激活对象）。</param>
    /// <param name="context">日志上下文前缀。</param>
    /// <param name="found">面板总数（累加）。</param>
    /// <returns>真的改动的面板数。</returns>
    private static int BindAll<T>(T[] panels, string context, ref int found) where T : Component
    {
        if (panels == null)
        {
            return 0;
        }

        int changed = 0;
        for (int i = 0; i < panels.Length; i++)
        {
            T panel = panels[i];
            if (panel == null)
            {
                continue;
            }

            found++;
            string panelContext = $"{context}#{i}";
            if (EnsureFadeTransition(panel, ResolveSerializedRoot(panel, panelContext), panelContext))
            {
                changed++;
            }
        }

        return changed;
    }

    /// <summary>读面板序列化的 <c>root</c> 引用；为空时退回面板自身节点并提示。</summary>
    /// <param name="panel">弹窗面板组件。</param>
    /// <param name="context">日志上下文。</param>
    /// <returns>该挂 CanvasGroup 的节点。</returns>
    private static GameObject ResolveSerializedRoot(Component panel, string context)
    {
        SerializedObject serialized = new SerializedObject(panel);
        SerializedProperty rootProperty = serialized.FindProperty("root");
        GameObject rootGo = rootProperty != null ? rootProperty.objectReferenceValue as GameObject : null;
        if (rootGo != null)
        {
            return rootGo;
        }

        Debug.LogWarning(
            $"[PopupTransition] {context}：序列化 root 为空，CanvasGroup 只能挂在面板自身节点上，" +
            "请在 Inspector 里补上 root 引用（builder 漏写或场景被手改过）。");
        return panel.gameObject;
    }
}
#endif
