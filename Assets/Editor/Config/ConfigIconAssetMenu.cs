#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 给升级卡以外的三类配置资产补 <c>icon</c>：商城商品 13 个、七日签到 7 个、成就 4 个，共 24 处
/// （docs/TODO.md 缺陷 17）。做法照 Fix-4 的 <see cref="UpgradeCardIconAssetMenu"/>：
/// 像素由 <see cref="UpgradeCardIconPainter"/> 现画，落到 <see cref="IconFolder"/>，再把 Sprite 写进资产的
/// <c>ConfigDataBase.icon</c>。
/// </summary>
/// <remarks>
/// <para>
/// <b>为什么要补：</b>这三类资产的 <c>icon</c> 全是 <c>{fileID: 0}</c>（各文件第 17 行）。
/// 当前没有 UI 消费者读它们，所以不显空图 —— 但显示端一接上就是空白，属数据层欠账。
/// </para>
/// <para>
/// <b>与升级卡图标的分工：</b>造型与配色都在 <see cref="UpgradeCardIconPainter"/> 里，本菜单只管
/// 「configId → 文件名 → 资产路径」这张表和落盘，两条菜单共用同一套绘制器与导入设置。
/// </para>
/// <para>
/// <b>默认不覆盖已有 PNG</b>：Figma 真图按同名文件放进 <see cref="IconFolder"/> 后再跑一次本菜单即可换图。
/// 要退回程序化占位图才跑 Regenerate 那条。
/// </para>
/// <para>
/// <b>幂等：</b>重复跑只重写 <c>icon</c> 引用（同值不置脏）；PNG 用就地覆写而不是删了重建，
/// 避免 <c>.meta</c> 的 guid 每次变（同 Fix-4 的取舍）。
/// </para>
/// </remarks>
public static class ConfigIconAssetMenu
{
    /// <summary>图标目录，沿用清单的 <c>Icons/{category}/</c> 约定，与升级卡的 <c>Icons/card/</c> 分开。</summary>
    public const string IconFolder = "Assets/UI/Sprites/Icons/config";

    private const string ShopFolder = "Assets/Resources/Config/Shop";
    private const string DailyRewardFolder = "Assets/Resources/Config/DailyReward";
    private const string AchievementFolder = "Assets/Resources/Config/Achievement";

    /// <summary>一条图标登记：文件名（= 绘制器键）+ 刻度数 + 目标资产路径。</summary>
    private struct IconEntry
    {
        /// <summary>绘制器键，同时是 PNG 文件名（不含扩展名）。</summary>
        public string FileName;

        /// <summary>刻度数：仅日历造型用（第几日），其余传 0。</summary>
        public int PipCount;

        /// <summary>配置资产的资源路径。</summary>
        public string AssetPath;

        /// <summary>登记一条。</summary>
        /// <param name="fileName">绘制器键。</param>
        /// <param name="pipCount">刻度数。</param>
        /// <param name="assetPath">配置资产路径。</param>
        public IconEntry(string fileName, int pipCount, string assetPath)
        {
            FileName = fileName;
            PipCount = pipCount;
            AssetPath = assetPath;
        }
    }

    /// <summary>商城商品：文件名 = <c>ui_shop_*</c>，资产名 = <c>ShopItem_shop_*</c>。</summary>
    private static readonly List<IconEntry> ShopEntries = new List<IconEntry>
    {
        new IconEntry("ui_shop_crate_common_single", 0, ShopFolder + "/ShopItem_shop_crate_common_single.asset"),
        new IconEntry("ui_shop_crate_common_ten", 0, ShopFolder + "/ShopItem_shop_crate_common_ten.asset"),
        new IconEntry("ui_shop_crate_premium_single", 0, ShopFolder + "/ShopItem_shop_crate_premium_single.asset"),
        new IconEntry("ui_shop_crate_premium_ten", 0, ShopFolder + "/ShopItem_shop_crate_premium_ten.asset"),
        new IconEntry("ui_shop_ad_crate_common", 0, ShopFolder + "/ShopItem_shop_ad_crate_common.asset"),
        new IconEntry("ui_shop_ad_crate_premium", 0, ShopFolder + "/ShopItem_shop_ad_crate_premium.asset"),
        new IconEntry("ui_shop_gold_pack_small", 0, ShopFolder + "/ShopItem_shop_gold_pack_small.asset"),
        new IconEntry("ui_shop_gold_pack_large", 0, ShopFolder + "/ShopItem_shop_gold_pack_large.asset"),
        new IconEntry("ui_shop_gold_supply_low_single", 0, ShopFolder + "/ShopItem_shop_gold_supply_low_single.asset"),
        new IconEntry("ui_shop_gold_supply_low_ten", 0, ShopFolder + "/ShopItem_shop_gold_supply_low_ten.asset"),
        new IconEntry("ui_shop_gold_supply_std_single", 0, ShopFolder + "/ShopItem_shop_gold_supply_std_single.asset"),
        new IconEntry("ui_shop_gold_supply_std_ten", 0, ShopFolder + "/ShopItem_shop_gold_supply_std_ten.asset"),
        new IconEntry("ui_shop_diamond_pack", 0, ShopFolder + "/ShopItem_shop_diamond_pack.asset"),
    };

    /// <summary>七日签到：刻度点数 = 第几日，所以 7 张图彼此可区分（<c>Calendar</c> 上排 4 + 下排 3）。</summary>
    private static readonly List<IconEntry> DailyRewardEntries = new List<IconEntry>
    {
        new IconEntry("ui_daily_reward_day_1", 1, DailyRewardFolder + "/DailyReward_day_1.asset"),
        new IconEntry("ui_daily_reward_day_2", 2, DailyRewardFolder + "/DailyReward_day_2.asset"),
        new IconEntry("ui_daily_reward_day_3", 3, DailyRewardFolder + "/DailyReward_day_3.asset"),
        new IconEntry("ui_daily_reward_day_4", 4, DailyRewardFolder + "/DailyReward_day_4.asset"),
        new IconEntry("ui_daily_reward_day_5", 5, DailyRewardFolder + "/DailyReward_day_5.asset"),
        new IconEntry("ui_daily_reward_day_6", 6, DailyRewardFolder + "/DailyReward_day_6.asset"),
        new IconEntry("ui_daily_reward_day_7", 7, DailyRewardFolder + "/DailyReward_day_7.asset"),
    };

    /// <summary>成就：四条各一种主色，造型统一为圆章 + 绶带。</summary>
    private static readonly List<IconEntry> AchievementEntries = new List<IconEntry>
    {
        new IconEntry("ui_achievement_boss_slayer", 0, AchievementFolder + "/Achievement_achievement_boss_slayer.asset"),
        new IconEntry("ui_achievement_first_blood", 0, AchievementFolder + "/Achievement_achievement_first_blood.asset"),
        new IconEntry("ui_achievement_gold_collector", 0, AchievementFolder + "/Achievement_achievement_gold_collector.asset"),
        new IconEntry("ui_achievement_wave_5", 0, AchievementFolder + "/Achievement_achievement_wave_5.asset"),
    };

    /// <summary>菜单：生成缺失的占位图标并绑定到 24 个配置资产（已有 PNG 不覆盖）。</summary>
    [MenuItem("Attack Barbarians/Config/Generate Config Icons And Bind")]
    public static void GenerateAndBind()
    {
        BindIcons(false);
    }

    /// <summary>菜单：无视现有 PNG，重画全部 24 张占位图标并重新绑定。</summary>
    [MenuItem("Attack Barbarians/Config/Regenerate Config Icons (Overwrite)")]
    public static void RegenerateAndBind()
    {
        if (!EditorUtility.DisplayDialog(
            "重画配置图标",
            "会用程序化占位图覆盖 " + IconFolder + " 下的 24 张 PNG。\n"
            + "如果这些文件已经是 Figma 出的正式图，请改跑 Generate Config Icons And Bind。",
            "覆盖重画",
            "取消"))
        {
            return;
        }

        BindIcons(true);
    }

    /// <summary>
    /// 生成（或跳过已有）图标并把 Sprite 写进 24 个配置资产的 <c>icon</c> 字段。
    /// </summary>
    /// <param name="overwrite">true 时重画已存在的 PNG；false 时只补缺失的。</param>
    public static void BindIcons(bool overwrite)
    {
        UpgradeCardIconAssetMenu.EnsureFolder(IconFolder);

        int generated = 0;
        int skipped = 0;
        int bound = 0;
        List<string> failures = new List<string>();

        BindGroup(ShopEntries, "商城商品", overwrite, ref generated, ref skipped, ref bound, failures);
        BindGroup(DailyRewardEntries, "七日签到", overwrite, ref generated, ref skipped, ref bound, failures);
        BindGroup(AchievementEntries, "成就", overwrite, ref generated, ref skipped, ref bound, failures);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int total = ShopEntries.Count + DailyRewardEntries.Count + AchievementEntries.Count;
        Debug.Log(
            $"[ConfigIconAsset] 绑定 {bound}/{total} 个 icon 字段；新画 {generated} 张，沿用已有 {skipped} 张。"
            + $" 图标目录 {IconFolder}。验收：Project 窗口搜 t:Sprite 在 {IconFolder} 下应有 {total} 张，"
            + "任选一个 ShopItem 资产看 Inspector 的 icon 不再为空。");

        if (failures.Count > 0)
        {
            Debug.LogWarning("[ConfigIconAsset] 以下条目没绑上：\n - " + string.Join("\n - ", failures));
        }
    }

    /// <summary>绑定一组条目。</summary>
    /// <param name="entries">条目表。</param>
    /// <param name="label">日志用分组名。</param>
    /// <param name="overwrite">是否重画已有 PNG。</param>
    /// <param name="generated">新增绘制计数（按引用累加）。</param>
    /// <param name="skipped">沿用已有计数（按引用累加）。</param>
    /// <param name="bound">成功绑定计数（按引用累加）。</param>
    /// <param name="failures">失败清单（按引用累加）。</param>
    private static void BindGroup(
        List<IconEntry> entries,
        string label,
        bool overwrite,
        ref int generated,
        ref int skipped,
        ref int bound,
        List<string> failures)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            IconEntry entry = entries[i];
            string pngPath = IconFolder + "/" + entry.FileName + ".png";
            Sprite sprite = UpgradeCardIconAssetMenu.Materialize(
                pngPath, entry.FileName, entry.PipCount, overwrite, ref generated, ref skipped);
            if (sprite == null)
            {
                failures.Add($"{label}：{pngPath}");
                continue;
            }

            ConfigDataBase config = AssetDatabase.LoadAssetAtPath<ConfigDataBase>(entry.AssetPath);
            if (config == null)
            {
                failures.Add($"{label}：{entry.AssetPath}（缺配置资产，图标已就位）");
                continue;
            }

            if (UpgradeCardIconAssetMenu.BindIcon(config, sprite, entry.FileName))
            {
                bound++;
            }
            else
            {
                failures.Add($"{label}：{entry.AssetPath}（类型上没有 icon 字段）");
            }
        }
    }
}
#endif
