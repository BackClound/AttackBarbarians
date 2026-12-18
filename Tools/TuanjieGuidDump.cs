// 用途:在 **团结引擎(Tuanjie)里** 运行一次,导出 "资产路径 -> Unity 32 位十六进制 GUID" 对照表,
//      供 Unity 侧的 Tools/fix_tuanjie_meta.py 修复 .meta 使用。
//
// 放置位置:迁移前(HEAD~1 或更早)那份 Tuanjie 工程的 Assets/Editor/ 下,例如
//     git worktree add ../AB-tuanjie HEAD~1
// 用 Tuanjie Hub 打开 ../AB-tuanjie,等导入完成,菜单 Tools -> Export GUID Table (Tuanjie)
// 输出文件:<工程根目录>/GuidDump.tsv,把它拷回 Unity 工程根目录即可。
//
// 注意:只读操作,不会改任何资产;但 Tuanjie 打开工程时会重写这些 worktree 里的 .meta,
//      这是正常的,不要提交那份 worktree。

using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class TuanjieGuidDump
{
    // 用于自检的已知值:这些十六进制 GUID 出现在 ProjectSettings/EditorBuildSettings.asset
    // 与 Assets/Resources/Config/Pool/PoolConfig.asset 的引用里,所以必然正确。
    static readonly (string Path, string Expected)[] Known =
    {
        ("Assets/Scenes/MainScene.unity", "3b3cf06d0d32d4b56bf2e67fa3142d70"),
        ("Assets/Prefabs/Enemies/WillOWisp/EnemyBoss_WillOWisp.prefab", "58977a879399a426ca687143653e53e2"),
    };

    [MenuItem("Tools/Export GUID Table (Tuanjie)")]
    static void Export()
    {
        var root = Directory.GetParent(Application.dataPath).FullName;
        var outPath = Path.Combine(root, "GuidDump.tsv");
        var sb = new StringBuilder();
        int count = 0, invalid = 0;

        foreach (var assetPath in AssetDatabase.GetAllAssetPaths())
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.StartsWith("Assets/")) continue;

            var guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid) || !IsHex32(guid))
            {
                invalid++;
                Debug.LogWarning("[GuidDump] guid 不是 32 位十六进制: " + path + " -> " + guid);
                continue;
            }
            sb.Append(path).Append('\t').Append(guid).Append('\n');
            count++;
        }

        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));

        foreach (var k in Known)
        {
            var actual = AssetDatabase.AssetPathToGUID(k.Path);
            Debug.Log(string.Equals(actual, k.Expected, System.StringComparison.OrdinalIgnoreCase)
                ? "[GuidDump] PASS " + k.Path + " = " + actual
                : "[GuidDump] FAIL " + k.Path + " = " + actual + " (期望 " + k.Expected + ") -> 这份工程可能已经被改过,别用它!");
        }
        Debug.Log(string.Format("[GuidDump] 已导出 {0} 条到 {1} (异常 {2} 条)", count, outPath, invalid));
    }

    static bool IsHex32(string s)
    {
        if (s == null || s.Length != 32) return false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
            if (!ok) return false;
        }
        return true;
    }
}
