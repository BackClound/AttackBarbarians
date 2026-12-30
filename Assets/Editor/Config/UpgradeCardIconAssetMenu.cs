#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 升级卡与奖池图标的落盘、导入设置与资产绑定（Fix-4）。
/// </summary>
/// <remarks>
/// <para>
/// 像素由 <see cref="UpgradeCardIconPainter"/> 现画，产出到 <c>Assets/UI/Sprites/Icons/card/</c>，
/// 再把 sprite 写进 13 张卡与 8 个奖池的 <c>icon</c> 字段（<c>ConfigDataBase.icon</c>）。
/// </para>
/// <para>
/// <b>默认不覆盖已有 PNG</b>：Figma 真图按同名文件放进目录后再跑一次本菜单即可换图，
/// 不需要改代码，也不会被这里重画掉。要退回程序化占位图才用 Regenerate 那条菜单。
/// </para>
/// <para>规格见 <c>docs/version_02/ui_icon_export_manifest.md</c> 的 L 段。</para>
/// </remarks>
public static class UpgradeCardIconAssetMenu
{
    /// <summary>图标目录，与 ui_icon_export_manifest.md 的 <c>Icons/{category}/</c> 约定一致。</summary>
    public const string IconFolder = "Assets/UI/Sprites/Icons/card";

    private const string CardFolder = "Assets/Resources/Config/UpgradeCard";
    private const string PoolFolder = CardFolder + "/Pools";

    /// <summary>configId → 图标文件名（不含扩展名）。</summary>
    private static readonly Dictionary<string, string> CardIconFiles = new Dictionary<string, string>
    {
        { UpgradeCardConstants.CardIds.SkillShoot, "ui_card_skill_shoot" },
        { UpgradeCardConstants.CardIds.SkillFireRain, "ui_card_skill_fire_rain" },
        { UpgradeCardConstants.CardIds.SkillIce, "ui_card_skill_ice" },
        { UpgradeCardConstants.CardIds.SkillLightning, "ui_card_skill_lightning" },
        { UpgradeCardConstants.CardIds.SkillThunder, "ui_card_skill_thunder" },
        { UpgradeCardConstants.CardIds.SkillWaterWave, "ui_card_skill_water_wave" },
        { UpgradeCardConstants.CardIds.SkillHeal, "ui_card_skill_heal" },
        { UpgradeCardConstants.CardIds.SkillGeneric, "ui_card_skill_generic" },
        { UpgradeCardConstants.CardIds.AttrMaxHp, "ui_card_attr_max_hp" },
        { UpgradeCardConstants.CardIds.AttrDamage, "ui_card_attr_damage" },
        { UpgradeCardConstants.CardIds.AttrMoveSpeed, "ui_card_attr_move_speed" },
        { UpgradeCardConstants.CardIds.AttrAttackSpeed, "ui_card_attr_attack_speed" },
        { UpgradeCardConstants.CardIds.AttrGeneric, "ui_card_attr_generic" },
    };

    /// <summary>奖池 configId → 图标文件名；刻度点数运行时取奖池条目数。</summary>
    private static readonly Dictionary<string, string> PoolIconFiles = new Dictionary<string, string>
    {
        { UpgradeCardConstants.PoolIds.ShopCrateCommon, "ui_card_pool_shop_crate_common" },
        { UpgradeCardConstants.PoolIds.ShopCratePremium, "ui_card_pool_shop_crate_premium" },
        { UpgradeCardConstants.PoolIds.OfflineReward, "ui_card_pool_offline_reward" },
        { UpgradeCardConstants.PoolIds.OnlineReward, "ui_card_pool_online_reward" },
        { UpgradeCardConstants.PoolIds.Lottery, "ui_card_pool_lottery" },
        { UpgradeCardConstants.PoolIds.DailyReward, "ui_card_pool_daily_reward" },
        { UpgradeCardConstants.PoolIds.RunSettlement, "ui_card_pool_run_settlement" },
        { UpgradeCardConstants.PoolIds.StageReward, "ui_card_pool_stage_reward" },
        { UpgradeCardConstants.PoolIds.Achievement, "ui_card_pool_achievement" },
    };

    /// <summary>菜单：生成缺失的占位图标并绑定到卡与奖池（已有 PNG 不覆盖）。</summary>
    [MenuItem("Attack Barbarians/Upgrade Card/Generate & Bind Upgrade Card Icons")]
    public static void GenerateAndBind()
    {
        BindIcons(false);
    }

    /// <summary>菜单：无视现有 PNG，重画全部 21 张占位图标并重新绑定。</summary>
    [MenuItem("Attack Barbarians/Upgrade Card/Regenerate Upgrade Card Icons (Overwrite)")]
    public static void RegenerateAndBind()
    {
        if (!EditorUtility.DisplayDialog(
            "重画升级卡图标",
            "会用程序化占位图覆盖 " + IconFolder + " 下的 21 张 PNG。\n"
            + "如果这些文件已经是 Figma 出的正式图，请改跑 Generate & Bind Upgrade Card Icons。",
            "覆盖重画",
            "取消"))
        {
            return;
        }

        BindIcons(true);
    }

    /// <summary>
    /// 生成（或跳过已有）图标并把 sprite 写进 13 张卡与 8 个奖池。
    /// 供 <c>UpgradeCardConfigBootstrapMenu</c> 在建卡流程末尾复用。
    /// </summary>
    /// <param name="overwrite">true 时重画已存在的 PNG；false 时只补缺失的。</param>
    public static void BindIcons(bool overwrite)
    {
        EnsureIconFolder();

        int generated = 0;
        int skipped = 0;
        int bound = 0;
        List<string> failures = new List<string>();

        foreach (KeyValuePair<string, string> pair in CardIconFiles)
        {
            string path = AssetPathFor(pair.Value);
            Sprite sprite = Materialize(path, pair.Value, 0, overwrite, ref generated, ref skipped);
            if (sprite == null)
            {
                failures.Add(path);
                continue;
            }

            UpgradeCardSO card = AssetDatabase.LoadAssetAtPath<UpgradeCardSO>(CardAssetPath(pair.Key));
            if (card == null)
            {
                failures.Add(CardAssetPath(pair.Key) + "（缺卡资产，图标已就位）");
                continue;
            }

            if (BindIcon(card, sprite, pair.Key))
            {
                bound++;
            }
        }

        foreach (KeyValuePair<string, string> pair in PoolIconFiles)
        {
            string path = AssetPathFor(pair.Value);
            UpgradeCardRewardPoolSO pool = AssetDatabase.LoadAssetAtPath<UpgradeCardRewardPoolSO>(PoolAssetPath(pair.Key));

            // 刻度点数与奖池条目数对齐；条目增减后跑 Regenerate 菜单重画才会跟着变。
            int pipCount = pool != null ? pool.Entries.Count : 0;
            Sprite sprite = Materialize(path, pair.Value, pipCount, overwrite, ref generated, ref skipped);
            if (sprite == null)
            {
                failures.Add(path);
                continue;
            }

            if (pool == null)
            {
                failures.Add(PoolAssetPath(pair.Key) + "（缺奖池资产，图标已就位）");
                continue;
            }

            if (BindIcon(pool, sprite, pair.Key))
            {
                bound++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[UpgradeCardIconAsset] 绑定 {bound}/21 个 icon 字段；新画 {generated} 张，沿用已有 {skipped} 张。"
            + $" 图标目录 {IconFolder}。");

        if (failures.Count > 0)
        {
            Debug.LogWarning("[UpgradeCardIconAsset] 以下条目没绑上：\n - " + string.Join("\n - ", failures));
        }
    }

    /// <summary>把 sprite 写进资产的 <c>icon</c> 字段（字段在 <see cref="ConfigDataBase"/> 上）。</summary>
    /// <param name="config">目标配置资产。</param>
    /// <param name="sprite">已导入的图标 Sprite。</param>
    /// <param name="configId">仅用于日志。</param>
    internal static bool BindIcon(ConfigDataBase config, Sprite sprite, string configId)
    {
        SerializedObject so = new SerializedObject(config);
        SerializedProperty icon = so.FindProperty("icon");
        if (icon == null)
        {
            Debug.LogError($"[UpgradeCardIconAsset] {configId} 所在类型缺少序列化字段 icon，未绑定。");
            return false;
        }

        // 同值不置脏：重跑菜单不该每次都留下一份资产 diff。
        if (icon.objectReferenceValue == sprite)
        {
            return true;
        }

        icon.objectReferenceValue = sprite;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(config);
        return true;
    }

    /// <summary>
    /// 确保 PNG 存在并配置成 Sprite。
    /// </summary>
    /// <param name="assetPath">PNG 资源路径。</param>
    /// <param name="fileName">绘制器键（不含扩展名）。</param>
    /// <param name="pipCount">奖池刻度点数。</param>
    /// <param name="overwrite">是否重画已存在的文件。</param>
    /// <param name="generated">新增绘制计数（按引用累加）。</param>
    /// <param name="skipped">沿用已有计数（按引用累加）。</param>
    /// <returns>可用的 Sprite；失败返回 null。</returns>
    internal static Sprite Materialize(
        string assetPath,
        string fileName,
        int pipCount,
        bool overwrite,
        ref int generated,
        ref int skipped)
    {
        bool exists = File.Exists(assetPath);
        if (!exists || overwrite)
        {
            // 就地覆写文件内容而不是 DeleteAsset + 重建：删了会让 Unity 重新生成 .meta，
            // 图标 guid 每次重跑都变，白白产生资产 diff。
            WritePng(assetPath, fileName, pipCount);
            generated++;
        }
        else
        {
            skipped++;
        }

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        // 沿用已有 PNG（可能是 Figma 真图）时也要校一遍导入设置，否则 texture type 不是
        // Sprite 时 LoadAssetAtPath<Sprite> 拿到的是空。
        ConfigureImporter(assetPath);

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            Debug.LogError($"[UpgradeCardIconAsset] {assetPath} 无法按 Sprite 载入。");
        }

        return sprite;
    }

    /// <summary>用绘制器出像素并编码成 PNG 落盘。</summary>
    /// <param name="assetPath">PNG 资源路径。</param>
    /// <param name="fileName">绘制器键。</param>
    /// <param name="pipCount">奖池刻度点数。</param>
    private static void WritePng(string assetPath, string fileName, int pipCount)
    {
        if (!UpgradeCardIconPainter.Has(fileName))
        {
            Debug.LogError($"[UpgradeCardIconAsset] {fileName} 未在 UpgradeCardIconPainter 登记。");
            return;
        }

        Texture2D texture = new Texture2D(UpgradeCardIconPainter.Size, UpgradeCardIconPainter.Size, TextureFormat.RGBA32, false);
        try
        {
            texture.SetPixels32(UpgradeCardIconPainter.Paint(fileName, pipCount));
            texture.Apply();

            byte[] png = texture.EncodeToPNG();
            if (png == null || png.Length == 0)
            {
                Debug.LogError($"[UpgradeCardIconAsset] {assetPath} 的 PNG 编码失败。");
                return;
            }

            string folder = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllBytes(assetPath, png);
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }

    /// <summary>
    /// 把 PNG 的导入设置对齐清单：Sprite (2D and UI) / Single / 透明通道 / 双线性过滤。
    /// </summary>
    /// <remarks>
    /// 只改全仓有现例的成员（alphaSource / spriteImportMode / textureType / filterMode /
    /// alphaIsTransparency 见 <c>Assets/Spine/Editor/.../AssetUtility.cs</c>、
    /// <c>SkeletonGraphicInspector.cs</c>）。PPU 用 Unity 默认 100（与清单「Unity PPU=100」一致）；
    /// meshType / wrapMode 全仓无现例、且对 UI Image 显示无影响，故意不写——别凭记忆补回来。
    /// </remarks>
    /// <param name="assetPath">PNG 资源路径。</param>
    private static void ConfigureImporter(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[UpgradeCardIconAsset] {assetPath} 取不到 TextureImporter。");
            return;
        }

        bool dirty = false;

        // 只在值确实不同时才赋值，避免每次重跑都把 .meta 标脏产生无谓 diff。
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            dirty = true;
        }

        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            dirty = true;
        }

        if (importer.alphaSource != TextureImporterAlphaSource.FromInput)
        {
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            dirty = true;
        }

        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            dirty = true;
        }

        if (importer.filterMode != FilterMode.Bilinear)
        {
            importer.filterMode = FilterMode.Bilinear;
            dirty = true;
        }

        if (dirty)
        {
            // 落盘方式照 Spine 的 AssetUtility.SetDefaultTextureSettings：SetDirty + ImportAsset，
            // 不用 SaveAndReimport（全仓无现例）。
            EditorUtility.SetDirty(importer);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }
    }

    /// <summary>逐级确保图标目录存在（Unity 侧目录，不直接 mkdir，避免缺 .meta）。</summary>
    private static void EnsureIconFolder()
    {
        EnsureFolder(IconFolder);
    }

    /// <summary>逐级确保任意 Resources 外的资产目录存在（同 <see cref="EnsureIconFolder"/>，目录名参数化）。</summary>
    /// <param name="folderPath">形如 <c>Assets/UI/Sprites/Icons/config</c> 的完整路径。</param>
    internal static void EnsureFolder(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string child = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(child) &&
                AssetDatabase.CreateFolder(current, parts[i]) == string.Empty)
            {
                Debug.LogError($"[UpgradeCardIconAsset] 无法创建目录 {child}。");
                return;
            }

            current = child;
        }
    }

    private static string AssetPathFor(string fileName)
    {
        return IconFolder + "/" + fileName + ".png";
    }

    private static string CardAssetPath(string configId)
    {
        return $"{CardFolder}/UpgradeCard_{configId.Replace('.', '_')}.asset";
    }

    private static string PoolAssetPath(string configId)
    {
        return $"{PoolFolder}/UpgradeCardPool_{configId.Replace('.', '_')}.asset";
    }
}
#endif
