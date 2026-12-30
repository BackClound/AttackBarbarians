#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 升级卡与奖池图标的像素绘制器（Fix-4）。
/// </summary>
/// <remarks>
/// <para>
/// 定位是**可替换的占位正式图标**：先出一套造型稳定、彼此可区分的图标进仓库，
/// Figma 真图（<c>docs/version_02/ui_icon_export_manifest.md</c>）按同名 PNG 覆盖
/// <c>Assets/UI/Sprites/Icons/card/</c> 即可，不需要改这里的代码，也不需要重绑资产。
/// </para>
/// <para>
/// 只做像素数学，输出 <see cref="Color32"/> 数组，不碰 <c>Texture2D</c> / 文件 / AssetDatabase，
/// 因此可以脱离 Unity 编译运行做视觉复核。落盘与导入设置在
/// <see cref="UpgradeCardIconAssetMenu"/> 里。
/// </para>
/// <para>
/// 色值取自 <c>UiTechWastelandPalette</c>（<c>Assets/Scripts/UI/Core/UiTechWastelandPalette.cs</c>）
/// 的十六进制原值。绘制器不引用运行时程序集，所以这里是手抄的副本 —— 改 token 需两边同步。
/// </para>
/// </remarks>
internal static class UpgradeCardIconPainter
{
    /// <summary>图标边长（像素），方形。规格见 ui_icon_export_manifest.md 的 L 段。</summary>
    public const int Size = 128;

    /// <summary>超采样倍数，用于边缘抗锯齿。</summary>
    private const int Supersample = 4;

    /// <summary>图标造型种类。</summary>
    public enum Glyph
    {
        /// <summary>子弹 + 曳光（射击卡）。</summary>
        Bullet,
        /// <summary>下落的三团火（火雨卡）。</summary>
        FireRain,
        /// <summary>六角冰晶（冰冻卡）。</summary>
        Ice,
        /// <summary>单道电芒（闪电卡）。</summary>
        Bolt,
        /// <summary>三层同心弧（雷鸣卡）。</summary>
        Shockwave,
        /// <summary>三条正弦波（水波卡）。</summary>
        Wave,
        /// <summary>十字（治疗卡）。</summary>
        Cross,
        /// <summary>八角星（通用技能卡）。</summary>
        Star,
        /// <summary>心形（生命卡）。</summary>
        Heart,
        /// <summary>剑（攻击卡）。</summary>
        Blade,
        /// <summary>三个右向箭头（移速卡）。</summary>
        Chevrons,
        /// <summary>双弧 + 箭头（攻速卡）。</summary>
        Spin,
        /// <summary>菱形 + 四点（通用属性卡）。</summary>
        Rhombus,
        /// <summary>奖池徽记：圆牌 + 按条目数排布的刻度点。</summary>
        PoolBadge,
        /// <summary>两枚硬币（金币类商品，缺陷 17 新增）。</summary>
        Coin,
        /// <summary>切面钻石（钻石商品）。</summary>
        Gem,
        /// <summary>带盖与竖箍的宝箱（补给箱商品）。</summary>
        Crate,
        /// <summary>竖屏框 + 播放三角（看广告可得的商品）。</summary>
        AdPlay,
        /// <summary>日历 + 七天刻度点，点亮前 N 个（七日签到，<c>pipCount</c> = 第几日）。</summary>
        Calendar,
        /// <summary>圆章 + 双绶带（成就）。</summary>
        Medal,
    }

    /// <summary>单张图标的绘制参数。</summary>
    public struct IconSpec
    {
        /// <summary>造型。</summary>
        public Glyph Glyph;
        /// <summary>主色（图形本体）。</summary>
        public string Accent;
        /// <summary>边框色；卡用稀有度色，奖池用主色。</summary>
        public string Border;

        /// <summary>构造图标参数。</summary>
        /// <param name="glyph">造型。</param>
        /// <param name="accent">主色十六进制。</param>
        /// <param name="border">边框色十六进制。</param>
        public IconSpec(Glyph glyph, string accent, string border)
        {
            Glyph = glyph;
            Accent = accent;
            Border = border;
        }
    }

    // UiTechWastelandPalette 的十六进制原值副本，见类注释。
    private const string VoidBlack = "#121416";
    private const string PanelSteel = "#1E2228";
    private const string PrimaryCyan = "#2EC4B6";
    private const string AccentAmber = "#FF9F1C";
    private const string DangerRed = "#E63946";
    private const string TextPrimary = "#E8EDF2";
    private const string TextTerminal = "#65FF9A";
    private const string HpFill = "#E63946";
    private const string HazardYellow = "#FFBE0B";
    private const string RarityCommon = "#5C6670";
    private const string RarityRare = "#4CC9F0";
    private const string RarityEpic = "#9B5DE5";
    private const string RarityLegendary = "#F4D35E";

    /// <summary>
    /// 按条目名取图标参数。键名与落盘文件名（不含扩展名）逐字一致，
    /// 由 <see cref="UpgradeCardIconAssetMenu"/> 的 configId → 文件名表引用。
    /// </summary>
    private static readonly Dictionary<string, IconSpec> Specs = new Dictionary<string, IconSpec>
    {
        // 技能卡：主色按元素分族，稀有度 Common 灰边。
        { "ui_card_skill_shoot", new IconSpec(Glyph.Bullet, TextPrimary, RarityCommon) },
        { "ui_card_skill_fire_rain", new IconSpec(Glyph.FireRain, AccentAmber, RarityCommon) },
        { "ui_card_skill_ice", new IconSpec(Glyph.Ice, RarityRare, RarityCommon) },
        { "ui_card_skill_lightning", new IconSpec(Glyph.Bolt, HazardYellow, RarityCommon) },
        { "ui_card_skill_thunder", new IconSpec(Glyph.Shockwave, RarityEpic, RarityCommon) },
        { "ui_card_skill_water_wave", new IconSpec(Glyph.Wave, PrimaryCyan, RarityCommon) },
        { "ui_card_skill_heal", new IconSpec(Glyph.Cross, TextTerminal, RarityCommon) },
        { "ui_card_skill_generic", new IconSpec(Glyph.Star, RarityRare, RarityRare) },

        // 属性卡。
        { "ui_card_attr_max_hp", new IconSpec(Glyph.Heart, HpFill, RarityCommon) },
        { "ui_card_attr_damage", new IconSpec(Glyph.Blade, TextPrimary, RarityCommon) },
        { "ui_card_attr_move_speed", new IconSpec(Glyph.Chevrons, RarityRare, RarityCommon) },
        { "ui_card_attr_attack_speed", new IconSpec(Glyph.Spin, HazardYellow, RarityCommon) },
        { "ui_card_attr_generic", new IconSpec(Glyph.Rhombus, RarityEpic, RarityRare) },

        // 奖池：主色区分奖励来源，边框同色。
        { "ui_card_pool_shop_crate_common", new IconSpec(Glyph.PoolBadge, "#1A8A80", "#1A8A80") },
        { "ui_card_pool_shop_crate_premium", new IconSpec(Glyph.PoolBadge, RarityLegendary, RarityLegendary) },
        { "ui_card_pool_offline_reward", new IconSpec(Glyph.PoolBadge, "#8B9AAB", "#8B9AAB") },
        { "ui_card_pool_online_reward", new IconSpec(Glyph.PoolBadge, PrimaryCyan, PrimaryCyan) },
        { "ui_card_pool_lottery", new IconSpec(Glyph.PoolBadge, RarityEpic, RarityEpic) },
        { "ui_card_pool_daily_reward", new IconSpec(Glyph.PoolBadge, AccentAmber, AccentAmber) },
        { "ui_card_pool_run_settlement", new IconSpec(Glyph.PoolBadge, DangerRed, DangerRed) },
        { "ui_card_pool_stage_reward", new IconSpec(Glyph.PoolBadge, HazardYellow, HazardYellow) },
        { "ui_card_pool_achievement", new IconSpec(Glyph.PoolBadge, HpFill, HpFill) },

        // 商城商品（缺陷 17）：文件名 = ui_ + configId 点号换下划线，与 ConfigIconAssetMenu 的表逐字一致。
        // 付费宝箱与广告宝箱共用 Crate / AdPlay 造型，只靠主色分档。
        { "ui_shop_crate_common_single", new IconSpec(Glyph.Crate, PrimaryCyan, PrimaryCyan) },
        { "ui_shop_crate_common_ten", new IconSpec(Glyph.Crate, RarityRare, RarityRare) },
        { "ui_shop_crate_premium_single", new IconSpec(Glyph.Crate, RarityLegendary, RarityLegendary) },
        { "ui_shop_crate_premium_ten", new IconSpec(Glyph.Crate, AccentAmber, AccentAmber) },
        { "ui_shop_ad_crate_common", new IconSpec(Glyph.AdPlay, PrimaryCyan, PrimaryCyan) },
        { "ui_shop_ad_crate_premium", new IconSpec(Glyph.AdPlay, RarityEpic, RarityEpic) },
        { "ui_shop_gold_pack_small", new IconSpec(Glyph.Coin, HazardYellow, HazardYellow) },
        { "ui_shop_gold_pack_large", new IconSpec(Glyph.Coin, RarityLegendary, RarityLegendary) },
        { "ui_shop_gold_supply_low_single", new IconSpec(Glyph.Coin, RarityCommon, TextPrimary) },
        { "ui_shop_gold_supply_low_ten", new IconSpec(Glyph.Coin, PrimaryCyan, PrimaryCyan) },
        { "ui_shop_gold_supply_std_single", new IconSpec(Glyph.Coin, AccentAmber, AccentAmber) },
        { "ui_shop_gold_supply_std_ten", new IconSpec(Glyph.Coin, RarityLegendary, AccentAmber) },
        { "ui_shop_diamond_pack", new IconSpec(Glyph.Gem, RarityRare, RarityRare) },

        // 七日签到：Calendar 的刻度点点亮数 = 第几日，所以同一造型彼此可区分。
        { "ui_daily_reward_day_1", new IconSpec(Glyph.Calendar, PrimaryCyan, PrimaryCyan) },
        { "ui_daily_reward_day_2", new IconSpec(Glyph.Calendar, PrimaryCyan, PrimaryCyan) },
        { "ui_daily_reward_day_3", new IconSpec(Glyph.Calendar, PrimaryCyan, PrimaryCyan) },
        { "ui_daily_reward_day_4", new IconSpec(Glyph.Calendar, AccentAmber, AccentAmber) },
        { "ui_daily_reward_day_5", new IconSpec(Glyph.Calendar, AccentAmber, AccentAmber) },
        { "ui_daily_reward_day_6", new IconSpec(Glyph.Calendar, AccentAmber, AccentAmber) },
        { "ui_daily_reward_day_7", new IconSpec(Glyph.Calendar, RarityLegendary, RarityLegendary) },

        // 成就：主色按成就性质分（杀Boss / 首杀 / 囤金 / 通关波次）。
        { "ui_achievement_boss_slayer", new IconSpec(Glyph.Medal, DangerRed, DangerRed) },
        { "ui_achievement_first_blood", new IconSpec(Glyph.Medal, HpFill, HpFill) },
        { "ui_achievement_gold_collector", new IconSpec(Glyph.Medal, HazardYellow, HazardYellow) },
        { "ui_achievement_wave_5", new IconSpec(Glyph.Medal, PrimaryCyan, PrimaryCyan) },
    };

    /// <summary>该文件名是否有已登记的图标参数。</summary>
    /// <param name="fileName">不含扩展名的文件名。</param>
    public static bool Has(string fileName)
    {
        return !string.IsNullOrEmpty(fileName) && Specs.ContainsKey(fileName);
    }

    /// <summary>
    /// 绘制一张图标。
    /// </summary>
    /// <param name="fileName">不含扩展名的文件名，须为 <see cref="Specs"/> 的键。</param>
    /// <param name="pipCount">奖池刻度点数（对应奖池条目数）；卡图标忽略该值，传 0 即可。</param>
    /// <returns>Size × Size 的 RGBA 像素；文件名未登记时返回全透明。</returns>
    public static Color32[] Paint(string fileName, int pipCount)
    {
        Canvas canvas = new Canvas();
        IconSpec spec;
        if (!Specs.TryGetValue(fileName ?? string.Empty, out spec))
        {
            Debug.LogError($"[UpgradeCardIconPainter] 未登记的图标文件名 {fileName}，输出全透明。");
            return canvas.ToColor32();
        }

        Rgba accent = Rgba.FromHex(spec.Accent);
        Rgba border = Rgba.FromHex(spec.Border);

        if (spec.Glyph == Glyph.PoolBadge)
        {
            PaintBadge(canvas, accent, border, pipCount);
        }
        else
        {
            PaintCardPlate(canvas, accent, border);
            PaintGlyph(canvas, spec.Glyph, accent, pipCount);
        }

        return canvas.ToColor32();
    }

    // ---------------------------------------------------------------- 底板

    /// <summary>画卡片底板：圆角深色渐变面 + 稀有度描边 + 四角科技刻度。</summary>
    /// <param name="canvas">画布。</param>
    /// <param name="accent">主色。</param>
    /// <param name="border">边框色。</param>
    private static void PaintCardPlate(Canvas canvas, Rgba accent, Rgba border)
    {
        canvas.FillRoundedRect(3f, 3f, 125f, 125f, 20f, Rgba.FromHex(PanelSteel), Rgba.FromHex(VoidBlack));
        canvas.StrokeRoundedRect(3f, 3f, 125f, 125f, 20f, 3f, border);

        // 上半层高光，让底板有一点厚度。
        canvas.FillRoundedRect(6f, 6f, 122f, 58f, 16f, WithAlpha(ColorOf(Color.white), 0.06f), Transparent());
        canvas.PaintBars(new[]
        {
            new[] { 11f, 11f, 24f, 14f },
            new[] { 104f, 11f, 117f, 14f },
            new[] { 11f, 114f, 24f, 117f },
            new[] { 104f, 114f, 117f, 117f },
        }, WithAlpha(accent, 0.5f));

        // 图形底下的一层弱光，避免细线条贴在深色底上看不清。
        canvas.FillCircle(64f, 64f, 39f, WithAlpha(accent, 0.10f));
    }

    // ---------------------------------------------------------------- 图形

    /// <summary>按造型分发到具体图形绘制。</summary>
    /// <param name="canvas">画布。</param>
    /// <param name="glyph">造型。</param>
    /// <param name="accent">主色。</param>
    /// <param name="pipCount">刻度数：仅 <see cref="Glyph.Calendar"/> 用（点亮前 N 个刻度点），其余造型忽略。</param>
    private static void PaintGlyph(Canvas canvas, Glyph glyph, Rgba accent, int pipCount)
    {
        switch (glyph)
        {
            case Glyph.Bullet:
                canvas.StrokeSegment(64f, 96f, 64f, 58f, 11f, accent);
                canvas.FillPolygon(new[] { P(64f, 28f), P(52f, 60f), P(76f, 60f) }, accent);
                canvas.StrokeSegment(50f, 88f, 50f, 102f, 5f, WithAlpha(accent, 0.6f));
                canvas.StrokeSegment(78f, 88f, 78f, 102f, 5f, WithAlpha(accent, 0.6f));
                break;

            case Glyph.FireRain:
                canvas.FillPolygon(new[] { P(34f, 40f), P(54f, 40f), P(44f, 62f) }, accent);
                canvas.FillPolygon(new[] { P(54f, 30f), P(74f, 30f), P(64f, 52f) }, accent);
                canvas.FillPolygon(new[] { P(74f, 40f), P(94f, 40f), P(84f, 62f) }, accent);
                canvas.FillCircle(44f, 80f, 6f, WithAlpha(accent, 0.75f));
                canvas.FillCircle(64f, 72f, 6f, WithAlpha(accent, 0.75f));
                canvas.FillCircle(84f, 80f, 6f, WithAlpha(accent, 0.75f));
                break;

            case Glyph.Ice:
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f * Deg2Rad;
                    float x = 64f + 34f * Cos(angle);
                    float y = 64f + 34f * Sin(angle);
                    canvas.StrokeSegment(64f, 64f, x, y, 5f, accent);
                    float tangent = angle + 90f * Deg2Rad;
                    canvas.StrokeSegment(
                        x - 7f * Cos(tangent), y - 7f * Sin(tangent),
                        x + 7f * Cos(tangent), y + 7f * Sin(tangent),
                        4f, WithAlpha(accent, 0.8f));
                }

                canvas.FillCircle(64f, 64f, 8f, accent);
                break;

            case Glyph.Bolt:
                canvas.FillPolygon(new[]
                {
                    P(74f, 22f), P(42f, 70f), P(60f, 70f), P(54f, 106f), P(88f, 56f), P(66f, 56f),
                }, accent);
                break;

            case Glyph.Shockwave:
                for (int i = 0; i < 3; i++)
                {
                    float radius = 17f + i * 11f;
                    canvas.FillArc(64f, 84f, radius, radius + 6f, 195f, 345f, WithAlpha(accent, 1f - i * 0.24f));
                }

                canvas.FillCircle(64f, 86f, 8f, accent);
                break;

            case Glyph.Wave:
                canvas.FillWave(50f, 7f, 46f, 0f, 7f, accent);
                canvas.FillWave(68f, 7f, 46f, 2.1f, 7f, WithAlpha(accent, 0.85f));
                canvas.FillWave(86f, 7f, 46f, 4.2f, 7f, WithAlpha(accent, 0.65f));
                break;

            case Glyph.Cross:
                canvas.FillRoundedRect(57f, 32f, 71f, 96f, 4f, accent);
                canvas.FillRoundedRect(32f, 57f, 96f, 71f, 4f, accent);
                break;

            case Glyph.Star:
                canvas.FillStar(64f, 64f, 40f, 15f, 8, accent);
                canvas.FillCircle(64f, 64f, 9f, WithAlpha(ColorOf(Color.white), 0.85f));
                break;

            case Glyph.Heart:
                canvas.FillCircle(51f, 54f, 16f, accent);
                canvas.FillCircle(77f, 54f, 16f, accent);
                canvas.FillPolygon(new[] { P(35f, 61f), P(93f, 61f), P(64f, 101f) }, accent);
                break;

            case Glyph.Blade:
                canvas.FillPolygon(new[]
                {
                    P(64f, 22f), P(74f, 44f), P(74f, 72f), P(54f, 72f), P(54f, 44f),
                }, accent);
                canvas.FillRoundedRect(40f, 72f, 88f, 81f, 3f, accent);
                canvas.StrokeSegment(64f, 81f, 64f, 98f, 10f, WithAlpha(accent, 0.75f));
                canvas.FillCircle(64f, 102f, 7f, accent);
                break;

            case Glyph.Chevrons:
                for (int i = 0; i < 3; i++)
                {
                    float x = 38f + i * 16f;
                    Rgba tone = WithAlpha(accent, 0.45f + i * 0.28f);
                    canvas.StrokeSegment(x, 42f, x + 18f, 64f, 8f, tone);
                    canvas.StrokeSegment(x + 18f, 64f, x, 86f, 8f, tone);
                }

                break;

            case Glyph.Spin:
                canvas.FillArc(64f, 64f, 26f, 34f, 120f, 340f, accent);
                canvas.FillArc(64f, 64f, 12f, 18f, 300f, 160f, WithAlpha(accent, 0.7f));
                canvas.FillPolygon(new[] { P(38f, 44f), P(56f, 48f), P(40f, 62f) }, accent);
                canvas.FillCircle(64f, 64f, 6f, accent);
                break;

            case Glyph.Rhombus:
                canvas.StrokePolygon(
                    new[] { P(64f, 26f), P(102f, 64f), P(64f, 102f), P(26f, 64f) }, 4f, WithAlpha(accent, 0.75f), true);
                canvas.FillCircle(64f, 44f, 7f, accent);
                canvas.FillCircle(84f, 64f, 7f, accent);
                canvas.FillCircle(64f, 84f, 7f, accent);
                canvas.FillCircle(44f, 64f, 7f, accent);
                break;

            case Glyph.Coin:
                canvas.FillCircle(50f, 80f, 24f, WithAlpha(accent, 0.5f));
                canvas.StrokeCircle(50f, 80f, 24f, 4f, accent);
                canvas.FillCircle(80f, 54f, 26f, accent);
                canvas.StrokeSegment(80f, 40f, 80f, 68f, 6f, WithAlpha(ColorOf(Color.white), 0.7f));
                canvas.StrokeSegment(66f, 54f, 94f, 54f, 6f, WithAlpha(ColorOf(Color.white), 0.7f));
                break;

            case Glyph.Gem:
                canvas.FillPolygon(
                    new[] { P(44f, 34f), P(84f, 34f), P(102f, 60f), P(64f, 104f), P(26f, 60f) }, accent);
                canvas.StrokePolygon(
                    new[] { P(44f, 34f), P(84f, 34f), P(102f, 60f), P(64f, 104f), P(26f, 60f) },
                    3f, WithAlpha(ColorOf(Color.white), 0.65f), true);
                canvas.StrokeSegment(44f, 34f, 52f, 60f, 3f, WithAlpha(ColorOf(Color.white), 0.5f));
                canvas.StrokeSegment(84f, 34f, 76f, 60f, 3f, WithAlpha(ColorOf(Color.white), 0.5f));
                canvas.StrokeSegment(26f, 60f, 102f, 60f, 3f, WithAlpha(ColorOf(Color.white), 0.5f));
                break;

            case Glyph.Crate:
                canvas.FillRoundedRect(26f, 56f, 102f, 102f, 8f, WithAlpha(accent, 0.5f));
                canvas.StrokeRoundedRect(26f, 56f, 102f, 102f, 8f, 4f, accent);
                canvas.FillRoundedRect(20f, 36f, 108f, 58f, 6f, accent);
                canvas.StrokeSegment(64f, 58f, 64f, 102f, 7f, WithAlpha(ColorOf(Color.white), 0.55f));
                canvas.FillCircle(64f, 62f, 9f, WithAlpha(ColorOf(Color.white), 0.85f));
                break;

            case Glyph.AdPlay:
                canvas.StrokeRoundedRect(34f, 20f, 94f, 108f, 10f, 4f, accent);
                canvas.FillPolygon(new[] { P(54f, 50f), P(54f, 78f), P(80f, 64f) }, accent);
                canvas.StrokeSegment(52f, 98f, 76f, 98f, 4f, WithAlpha(accent, 0.6f));
                break;

            case Glyph.Calendar:
                canvas.FillRoundedRect(22f, 36f, 106f, 104f, 8f, WithAlpha(accent, 0.3f));
                canvas.StrokeRoundedRect(22f, 36f, 106f, 104f, 8f, 4f, accent);
                canvas.FillRoundedRect(22f, 36f, 106f, 56f, 8f, accent);
                canvas.StrokeSegment(42f, 24f, 42f, 44f, 6f, accent);
                canvas.StrokeSegment(86f, 24f, 86f, 44f, 6f, accent);
                PaintCalendarPips(canvas, accent, pipCount);
                break;

            case Glyph.Medal:
                canvas.FillPolygon(new[] { P(44f, 84f), P(58f, 84f), P(52f, 112f) }, WithAlpha(accent, 0.55f));
                canvas.FillPolygon(new[] { P(70f, 84f), P(84f, 84f), P(76f, 112f) }, WithAlpha(accent, 0.4f));
                canvas.FillCircle(64f, 54f, 30f, WithAlpha(accent, 0.55f));
                canvas.StrokeCircle(64f, 54f, 30f, 4f, accent);
                canvas.FillStar(64f, 54f, 18f, 7f, 5, WithAlpha(ColorOf(Color.white), 0.85f));
                break;

            default:
                Debug.LogError($"[UpgradeCardIconPainter] 造型 {glyph} 未实现绘制。");
                break;
        }
    }

    /// <summary>画奖池徽记：圆牌 + 稀有度同色描边 + 按条目数排布的刻度点。</summary>
    /// <param name="canvas">画布。</param>
    /// <param name="accent">主色。</param>
    /// <param name="border">边框色。</param>
    /// <param name="pipCount">刻度点数（= 奖池条目数）；小于 1 时只画中心环。</param>
    private static void PaintBadge(Canvas canvas, Rgba accent, Rgba border, int pipCount)
    {
        canvas.FillCircle(64f, 64f, 59f, Rgba.FromHex(PanelSteel), Rgba.FromHex(VoidBlack));
        canvas.StrokeCircle(64f, 64f, 57f, 3f, border);
        canvas.FillCircle(64f, 64f, 30f, WithAlpha(accent, 0.10f));
        canvas.StrokeCircle(64f, 64f, 17f, 4f, accent);

        int count = Mathf.Max(0, pipCount);
        for (int i = 0; i < count; i++)
        {
            float angle = (-90f + i * 360f / Mathf.Max(1, count)) * Deg2Rad;
            canvas.FillCircle(
                64f + 38f * Cos(angle),
                64f + 38f * Sin(angle),
                count > 8 ? 4f : 5.5f,
                i % 2 == 0 ? accent : WithAlpha(accent, 0.55f));
        }
    }

    /// <summary>日历里的一周刻度点：固定 7 个位（上排 4 下排 3），点亮前 <paramref name="pipCount"/> 个。</summary>
    /// <param name="canvas">画布。</param>
    /// <param name="accent">主色。</param>
    /// <param name="pipCount">第几日（1~7）；越界按 0~7 钳位，0 时整排留暗点。</param>
    private static void PaintCalendarPips(Canvas canvas, Rgba accent, int pipCount)
    {
        int lit = Mathf.Clamp(pipCount, 0, 7);
        Rgba dim = WithAlpha(ColorOf(Color.white), 0.22f);
        Rgba bright = WithAlpha(ColorOf(Color.white), 0.9f);
        for (int i = 0; i < 7; i++)
        {
            float x = 36f + (i % 4) * 18f;
            float y = (i < 4) ? 74f : 92f;
            canvas.FillCircle(x, y, 5f, i < lit ? bright : dim);
        }
    }

    // ---------------------------------------------------------------- 工具

    private const float Deg2Rad = (float)Math.PI / 180f;

    private static float Cos(float a)
    {
        return (float)Math.Cos(a);
    }

    private static float Sin(float a)
    {
        return (float)Math.Sin(a);
    }

    private static Pt P(float x, float y)
    {
        return new Pt(x, y);
    }

    private static Rgba Transparent()
    {
        return new Rgba(0f, 0f, 0f, 0f);
    }

    private static Rgba ColorOf(Color color)
    {
        return new Rgba(color.r, color.g, color.b, color.a);
    }

    private static Rgba WithAlpha(Rgba color, float alpha)
    {
        Rgba copy = color;
        copy.A = Mathf.Clamp01(alpha);
        return copy;
    }

    private struct Pt
    {
        public float X;
        public float Y;

        public Pt(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    private struct Rgba
    {
        public float R;
        public float G;
        public float B;
        public float A;

        public Rgba(float r, float g, float b, float a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static Rgba FromHex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                Debug.LogError($"[UpgradeCardIconPainter] 色值 {hex} 解析失败，按白色处理。");
                return new Rgba(1f, 1f, 1f, 1f);
            }

            return new Rgba(color.r, color.g, color.b, color.a);
        }
    }

    /// <summary>
    /// 浮点 RGBA 画布，逐像素超采样后合成，只暴露绘制原语。
    /// </summary>
    private sealed class Canvas
    {
        private readonly float[] _rgba = new float[Size * Size * 4];
        private readonly float[] _coverage = new float[Size];

        /// <summary>
        /// 导出像素，行序与 <c>Texture2D.SetPixels32</c> 一致（<b>首行为图片底部</b>），
        /// 调用方可以直接喂给 <c>SetPixels32</c>，不要再翻转。
        /// </summary>
        public Color32[] ToColor32()
        {
            Color32[] pixels = new Color32[Size * Size];
            for (int py = 0; py < Size; py++)
            {
                int srcRow = (Size - 1 - py) * Size;   // 缓冲按屏幕坐标（y 向下）绘制，纹理行序相反
                int dstRow = py * Size;
                for (int px = 0; px < Size; px++)
                {
                    int src = (srcRow + px) * 4;
                    float a = _rgba[src + 3];
                    pixels[dstRow + px] = new Color32(
                        ToByte(_rgba[src], a),
                        ToByte(_rgba[src + 1], a),
                        ToByte(_rgba[src + 2], a),
                        ToByte(a, 1f));
                }
            }

            return pixels;
        }

        private static byte ToByte(float value, float alpha)
        {
            if (alpha <= 0f)
            {
                return 0;
            }

            // 缓冲存的是非预乘 alpha，直接钳位取整即可。
            float clamped = value < 0f ? 0f : (value > 1f ? 1f : value);
            return (byte)Mathf.Clamp(Mathf.RoundToInt(clamped * 255f), 0, 255);
        }

        /// <summary>逐像素超采样合成。</summary>
        /// <param name="inside">逻辑坐标下的包含测试。</param>
        /// <param name="top">区域顶色。</param>
        /// <param name="bottom">区域底色；与顶色相同即纯色。</param>
        /// <param name="x0">包围盒左。</param>
        /// <param name="y0">包围盒上。</param>
        /// <param name="x1">包围盒右。</param>
        /// <param name="y1">包围盒下。</param>
        private void Paint(Func<float, float, bool> inside, Rgba top, Rgba bottom, float x0, float y0, float x1, float y1)
        {
            int pxStart = Mathf.Max(0, Mathf.FloorToInt(x0));
            int pxEnd = Mathf.Min(Size - 1, Mathf.CeilToInt(x1));
            int pyStart = Mathf.Max(0, Mathf.FloorToInt(y0));
            int pyEnd = Mathf.Min(Size - 1, Mathf.CeilToInt(y1));
            float height = Mathf.Max(1f, y1 - y0);

            int samples = Supersample * Supersample;
            for (int py = pyStart; py <= pyEnd; py++)
            {
                for (int px = pxStart; px <= pxEnd; px++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < Supersample; sy++)
                    {
                        float cy = py + (sy + 0.5f) / Supersample;
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            if (inside(px + (sx + 0.5f) / Supersample, cy))
                            {
                                hits++;
                            }
                        }
                    }

                    if (hits == 0)
                    {
                        continue;
                    }

                    float t = Mathf.Clamp01((py + 0.5f - y0) / height);
                    Rgba src = Lerp(top, bottom, t);
                    Blend(px, py, src.R, src.G, src.B, src.A * hits / samples);
                }
            }
        }

        private static Rgba Lerp(Rgba a, Rgba b, float t)
        {
            return new Rgba(
                a.R + (b.R - a.R) * t,
                a.G + (b.G - a.G) * t,
                a.B + (b.B - a.B) * t,
                a.A + (b.A - a.A) * t);
        }

        private void Blend(int px, int py, float r, float g, float b, float a)
        {
            if (a <= 0f)
            {
                return;
            }

            int dst = (py * Size + px) * 4;
            float dstA = _rgba[dst + 3];
            float outA = a + dstA * (1f - a);
            float inv = 1f - a;
            _rgba[dst] = outA <= 0f ? 0f : (r * a + _rgba[dst] * dstA * inv) / outA;
            _rgba[dst + 1] = outA <= 0f ? 0f : (g * a + _rgba[dst + 1] * dstA * inv) / outA;
            _rgba[dst + 2] = outA <= 0f ? 0f : (b * a + _rgba[dst + 2] * dstA * inv) / outA;
            _rgba[dst + 3] = outA;
        }

        public void FillRoundedRect(float x0, float y0, float x1, float y1, float radius, Rgba color)
        {
            FillRoundedRect(x0, y0, x1, y1, radius, color, color);
        }

        public void FillRoundedRect(float x0, float y0, float x1, float y1, float radius, Rgba top, Rgba bottom)
        {
            Paint(
                (x, y) => InsideRoundedRect(x, y, x0, y0, x1, y1, radius),
                top,
                bottom,
                x0,
                y0,
                x1,
                y1);
        }

        public void StrokeRoundedRect(float x0, float y0, float x1, float y1, float radius, float width, Rgba color)
        {
            Paint(
                (x, y) => InsideRoundedRect(x, y, x0, y0, x1, y1, radius)
                    && !InsideRoundedRect(x, y, x0 + width, y0 + width, x1 - width, y1 - width, Mathf.Max(0f, radius - width)),
                color,
                color,
                x0,
                y0,
                x1,
                y1);
        }

        public void FillCircle(float cx, float cy, float radius, Rgba color)
        {
            Paint(
                (x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius,
                color,
                color,
                cx - radius,
                cy - radius,
                cx + radius,
                cy + radius);
        }

        /// <summary>带纵向渐变的圆盘。</summary>
        public void FillCircle(float cx, float cy, float radius, Rgba top, Rgba bottom)
        {
            Paint(
                (x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius,
                top,
                bottom,
                cx - radius,
                cy - radius,
                cx + radius,
                cy + radius);
        }

        public void StrokeCircle(float cx, float cy, float radius, float width, Rgba color)
        {
            float outer = radius + width * 0.5f;
            float inner = Mathf.Max(0f, radius - width * 0.5f);
            Paint(
                (x, y) =>
                {
                    float d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    return d2 <= outer * outer && d2 > inner * inner;
                },
                color,
                color,
                cx - outer,
                cy - outer,
                cx + outer,
                cy + outer);
        }

        /// <summary>圆环扇区，角度单位为度、0° 指向 +x、顺时针（屏幕 y 向下）。</summary>
        public void FillArc(float cx, float cy, float radiusIn, float radiusOut, float angleFrom, float angleTo, Rgba color)
        {
            Paint(
                (x, y) =>
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float d2 = dx * dx + dy * dy;
                    if (d2 > radiusOut * radiusOut || d2 < radiusIn * radiusIn)
                    {
                        return false;
                    }

                    float angle = (float)(Math.Atan2(dy, dx) / Math.PI * 180.0);
                    if (angle < 0f)
                    {
                        angle += 360f;
                    }

                    return angle >= angleFrom && angle <= angleTo;
                },
                color,
                color,
                cx - radiusOut,
                cy - radiusOut,
                cx + radiusOut,
                cy + radiusOut);
        }

        public void StrokeSegment(float x0, float y0, float x1, float y1, float width, Rgba color)
        {
            float half = width * 0.5f;
            Paint(
                (x, y) => DistanceToSegment(x, y, x0, y0, x1, y1) <= half,
                color,
                color,
                Mathf.Min(x0, x1) - half,
                Mathf.Min(y0, y1) - half,
                Mathf.Max(x0, x1) + half,
                Mathf.Max(y0, y1) + half);
        }

        public void FillPolygon(Pt[] points, Rgba color)
        {
            FillPolygons(new[] { points }, color);
        }

        public void StrokePolygon(Pt[] points, float width, Rgba color, bool close)
        {
            for (int i = 0; i < points.Length - 1; i++)
            {
                StrokeSegment(points[i].X, points[i].Y, points[i + 1].X, points[i + 1].Y, width, color);
            }

            if (close && points.Length > 2)
            {
                Pt last = points[points.Length - 1];
                StrokeSegment(last.X, last.Y, points[0].X, points[0].Y, width, color);
            }
        }

        /// <summary>N 角星，内外半径交替。</summary>
        public void FillStar(float cx, float cy, float radiusOut, float radiusIn, int points, Rgba color)
        {
            Pt[] poly = new Pt[points * 2];
            for (int i = 0; i < points * 2; i++)
            {
                float angle = (-90f + i * 180f / points) * Deg2Rad;
                float radius = (i % 2) == 0 ? radiusOut : radiusIn;
                poly[i] = new Pt(cx + radius * Cos(angle), cy + radius * Sin(angle));
            }

            FillPolygon(poly, color);
        }

        /// <summary>横向正弦条带。</summary>
        public void FillWave(float centerY, float amplitude, float period, float phase, float thickness, Rgba color)
        {
            Paint(
                (x, y) =>
                {
                    float wave = centerY + amplitude * Sin((x / period) * 2f * (float)Math.PI + phase);
                    return Mathf.Abs(y - wave) <= thickness * 0.5f;
                },
                color,
                color,
                18f,
                centerY - amplitude - thickness,
                110f,
                centerY + amplitude + thickness);
        }

        /// <summary>成组的小矩形，用于科技感刻度。</summary>
        public void PaintBars(float[][] rects, Rgba color)
        {
            for (int i = 0; i < rects.Length; i++)
            {
                float[] r = rects[i];
                Paint((x, y) => x >= r[0] && x <= r[2] && y >= r[1] && y <= r[3], color, color, r[0], r[1], r[2], r[3]);
            }
        }

        /// <summary>多轮廓奇偶填充；内轮廓自动成为镂空。纵向同样按 <see cref="Supersample"/> 采样。</summary>
        private void FillPolygons(Pt[][] contours, Rgba color)
        {
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            foreach (Pt[] contour in contours)
            {
                foreach (Pt point in contour)
                {
                    minY = Mathf.Min(minY, point.Y);
                    maxY = Mathf.Max(maxY, point.Y);
                }
            }

            int pyStart = Mathf.Max(0, Mathf.FloorToInt(minY));
            int pyEnd = Mathf.Min(Size - 1, Mathf.CeilToInt(maxY));
            List<float> crossings = new List<float>(16);
            float rowWeight = 1f / Supersample;

            for (int py = pyStart; py <= pyEnd; py++)
            {
                for (int i = 0; i < Size; i++)
                {
                    _coverage[i] = 0f;
                }

                for (int sy = 0; sy < Supersample; sy++)
                {
                    float cy = py + (sy + 0.5f) / Supersample;
                    crossings.Clear();
                    foreach (Pt[] contour in contours)
                    {
                        for (int i = 0; i < contour.Length; i++)
                        {
                            Pt a = contour[i];
                            Pt b = contour[(i + 1) % contour.Length];
                            if ((a.Y > cy) == (b.Y > cy))
                            {
                                continue;
                            }

                            crossings.Add(a.X + (cy - a.Y) * (b.X - a.X) / (b.Y - a.Y));
                        }
                    }

                    crossings.Sort();
                    for (int i = 0; i + 1 < crossings.Count; i += 2)
                    {
                        AddSpan(crossings[i], crossings[i + 1], rowWeight);
                    }
                }

                for (int px = 0; px < Size; px++)
                {
                    if (_coverage[px] <= 0f)
                    {
                        continue;
                    }

                    Blend(px, py, color.R, color.G, color.B, color.A * Mathf.Clamp01(_coverage[px]));
                }
            }
        }

        private void AddSpan(float from, float to, float weight)
        {
            int start = Mathf.Max(0, Mathf.FloorToInt(from));
            int end = Mathf.Min(Size - 1, Mathf.CeilToInt(to));
            for (int px = start; px <= end; px++)
            {
                float overlap = Mathf.Min(px + 1f, to) - Mathf.Max(px, from);
                if (overlap > 0f)
                {
                    _coverage[px] += overlap * weight;
                }
            }
        }

        private static bool InsideRoundedRect(float x, float y, float x0, float y0, float x1, float y1, float radius)
        {
            if (x < x0 || x > x1 || y < y0 || y > y1)
            {
                return false;
            }

            float cx = Mathf.Clamp(x, x0 + radius, x1 - radius);
            float cy = Mathf.Clamp(y, y0 + radius, y1 - radius);
            float dx = x - cx;
            float dy = y - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        private static float DistanceToSegment(float px, float py, float x0, float y0, float x1, float y1)
        {
            float vx = x1 - x0;
            float vy = y1 - y0;
            float len2 = vx * vx + vy * vy;
            float t = len2 <= 0f ? 0f : Mathf.Clamp01(((px - x0) * vx + (py - y0) * vy) / len2);
            float dx = px - (x0 + vx * t);
            float dy = py - (y0 + vy * t);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
#endif
