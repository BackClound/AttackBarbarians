using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 给场景补一盏 Directional Light。
///
/// 起因：MainScene / BattleScene 里灯对象数为 0（两份场景 YAML 里 <c>--- !u!108</c> 一条都搜不到，
/// 已 grep 复核），所以任何受光材质（内置 Standard / URP Lit）的 3D 网格一进场景就是全黑。
///
/// 语义是 Ensure，不是 Rebuild：场景里已经有任何一盏灯就只报告不动手，改过的灯不会被覆盖，重跑幂等。
/// </summary>
public static class SceneDirectionalLightBuilder
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";
    private const string BattleScenePath = "Assets/Scenes/BattleScene.unity";
    private const string LightObjectName = "Directional Light";

    /// <summary>与 Unity 新建 Directional Light 的默认角度一致，明暗方向看着正常。</summary>
    private static readonly Vector3 DefaultEulerAngles = new Vector3(50f, -30f, 0f);

    private const float DefaultIntensity = 1f;

    /// <summary>
    /// 微信 / 抖音小游戏侧实时阴影代价高，且工程里没有任何会投影的网格，默认关掉。
    /// 要投影就改成 <see cref="LightShadows.Hard"/> 再跑一次菜单（已有灯的分支不会替你改）。
    /// </summary>
    private const LightShadows ShadowMode = LightShadows.None;

    /// <summary>菜单：给当前激活场景加灯，只标脏不保存（自己 Ctrl+S）。</summary>
    [MenuItem("Attack Barbarians/Scene/Ensure Directional Light (Current Scene)")]
    public static void EnsureCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool changed = Apply(scene, out string message);
        if (message == null)
        {
            return;
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }

        Debug.Log($"[SceneDirectionalLightBuilder] 当前场景 {scene.name}：{message}" +
                  (changed ? " 记得 Ctrl+S 保存。" : string.Empty));
    }

    /// <summary>菜单：打开 MainScene 加灯并保存。</summary>
    [MenuItem("Attack Barbarians/Scene/Ensure Directional Light (MainScene)")]
    public static void EnsureMainScene()
    {
        EnsureScene(MainScenePath);
    }

    /// <summary>菜单：打开 BattleScene 加灯并保存（战斗场景是要看 3D 网格的那个）。</summary>
    [MenuItem("Attack Barbarians/Scene/Ensure Directional Light (BattleScene)")]
    public static void EnsureBattleScene()
    {
        EnsureScene(BattleScenePath);
    }

    /// <summary>菜单：两个场景各过一遍。</summary>
    [MenuItem("Attack Barbarians/Scene/Ensure Directional Light (All Scenes)")]
    public static void EnsureAllScenes()
    {
        EnsureScene(BattleScenePath);
        EnsureScene(MainScenePath);
        Debug.Log("[SceneDirectionalLightBuilder] MainScene 与 BattleScene 均已检查。");
    }

    /// <summary>打开场景 → 加灯 → 存盘；报告里带上到底加没加。</summary>
    private static void EnsureScene(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[SceneDirectionalLightBuilder] 打开 {scenePath} 失败。");
            return;
        }

        bool changed = Apply(scene, out string message);
        if (message == null)
        {
            return;
        }

        if (changed)
        {
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log($"[SceneDirectionalLightBuilder] {scenePath}：{message}" + (changed ? " 已保存。" : string.Empty));
    }

    /// <summary>
    /// 场景里已有任意灯（含关闭状态的）就原样报告并返回 false；否则建一盏方向光返回 true。
    /// </summary>
    /// <param name="scene">目标场景。</param>
    /// <param name="message">给人看的中文结论；返回前已自行 LogError 的失败分支会置 null，调用方别再重复输出。</param>
    /// <returns>本次是否真的改动了场景。</returns>
    private static bool Apply(Scene scene, out string message)
    {
        if (scene.GetRootGameObjects().Length == 0)
        {
            Debug.LogError($"[SceneDirectionalLightBuilder] 场景 {scene.name} 是空的，不加灯。");
            message = null;
            return false;
        }

        Light existing = null;
        GameObject sameNameHost = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (existing == null)
            {
                Light[] lights = root.GetComponentsInChildren<Light>(true);
                if (lights.Length > 0)
                {
                    existing = lights[0];
                }
            }

            if (sameNameHost == null && root.name == LightObjectName)
            {
                sameNameHost = root;
            }

            if (existing != null && sameNameHost != null)
            {
                break;
            }
        }

        if (existing != null)
        {
            message = $"已有灯 {Describe(existing.gameObject)}：{existing.type} / 强度 {existing.intensity:0.##} / " +
                      $"阴影 {existing.shadows} / {(existing.enabled ? "启用" : "已禁用")}，未改动。";
            return false;
        }

        GameObject host = sameNameHost;
        if (host == null)
        {
            host = new GameObject(LightObjectName);
            Undo.RegisterCreatedObjectUndo(host, "Create Directional Light");
        }

        Light light = host.GetComponent<Light>();
        if (light == null)
        {
            light = host.AddComponent<Light>();
        }

        // 先定类型再设阴影属性：新加的 Light 组件默认是 Spot。
        light.type = LightType.Directional;
        light.color = Color.white;
        light.intensity = DefaultIntensity;
        light.shadows = ShadowMode;
        // renderMode 不显式设置：新建的 Light 组件默认就是 LightRenderMode.Auto，工程不烘焙 lightmap。
        // （Unity 6 这版 LightRenderMode 只探测到 Auto 可引用，Realtime / Mixed / Baked / ForceRealtime
        //  全部 CS0117，所以这里不猜名字。以后开混合烘焙要改这盏灯，先按 CLAUDE.md §5 点名探测枚举成员。）
        light.cullingMask = ~0;

        host.transform.position = Vector3.zero;
        host.transform.rotation = Quaternion.Euler(DefaultEulerAngles);
        EditorUtility.SetDirty(host);

        message = $"已新建 {LightObjectName}（{(sameNameHost != null ? "复用了同名根节点" : "场景根级")}，" +
                  $"角度 {DefaultEulerAngles}，强度 {DefaultIntensity:0.##}，阴影 {ShadowMode}，层剔除为 Everything)。";
        return true;
    }

    /// <summary>给报告用的最短层级路径，只到根。</summary>
    private static string Describe(GameObject target)
    {
        Transform current = target.transform;
        string path = current.name;
        while (current.parent != null)
        {
            current = current.parent;
            path = current.name + "/" + path;
        }

        return path;
    }
}
