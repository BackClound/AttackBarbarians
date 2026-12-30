#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 生成默认商店商品与目录，并写入 ConfigDatabase。
/// </summary>
public static class ShopConfigBootstrapMenu
{
    private const string ShopFolder = "Assets/Resources/Config/Shop";
    private const string CatalogPath = ShopFolder + "/ShopCatalog_Default.asset";
    private const string DatabasePath = "Assets/Resources/Config/ConfigDatabase.asset";
    /// <summary>菜单：创建默认商店商品与目录。</summary>

    [MenuItem("Attack Barbarians/Shop/Create Default Shop Assets")]
    public static void CreateDefaultShopAssets()
    {
        Directory.CreateDirectory(ShopFolder);

        ShopItemSO goldSmall = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopGoldPackSmall,
            "废料金补给·小",
            CurrencyType.Diamond,
            10,
            ShopRewardType.Gold,
            500,
            purchaseLimit: 3,
            ShopRefreshPeriod.Daily);

        ShopItemSO goldLarge = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopGoldPackLarge,
            "废料金补给·大",
            CurrencyType.Diamond,
            45,
            ShopRewardType.Gold,
            3000,
            purchaseLimit: 1,
            ShopRefreshPeriod.Daily);

        ShopItemSO diamondPack = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopDiamondPack,
            "量子钻兑换",
            CurrencyType.Gold,
            800,
            ShopRewardType.Diamond,
            5,
            purchaseLimit: 5,
            ShopRefreshPeriod.None);

        // 付费补给箱只发升级卡，不附带货币（2026-12-30 决策，docs/TODO.md 缺陷 12）：
        // rewardType 显式写 UpgradeCard、rewardAmount 写 0，发卡次数在 ShopItemSO.drawCount，
        // 由 Upgrade Card → Create All Upgrade Cards & Reward Pools 写入。
        // 这里曾无条件写 800 / 8000 金币与 10 / 100 水晶，那笔钱读得到却永不到账，改它也不改变任何行为。
        ShopItemSO crateCommonSingle = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopCrateCommonSingle,
            "普通补给箱·单抽",
            CurrencyType.Diamond,
            100,
            ShopRewardType.UpgradeCard,
            0,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO crateCommonTen = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopCrateCommonTen,
            "普通补给箱·十连",
            CurrencyType.Diamond,
            900,
            ShopRewardType.UpgradeCard,
            0,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO cratePremiumSingle = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopCratePremiumSingle,
            "高级补给箱·单抽",
            CurrencyType.Diamond,
            300,
            ShopRewardType.UpgradeCard,
            0,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO cratePremiumTen = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopCratePremiumTen,
            "高级补给箱·十连",
            CurrencyType.Diamond,
            2700,
            ShopRewardType.UpgradeCard,
            0,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO goldLowSingle = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopGoldSupplyLowSingle,
            "低级金币补给·单抽",
            CurrencyType.Gold,
            10000,
            ShopRewardType.Gold,
            5000,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO goldLowTen = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopGoldSupplyLowTen,
            "低级金币补给·十连",
            CurrencyType.Gold,
            90000,
            ShopRewardType.Gold,
            50000,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO goldStdSingle = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopGoldSupplyStdSingle,
            "标准金币补给·单抽",
            CurrencyType.Gold,
            50000,
            ShopRewardType.Gold,
            25000,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO goldStdTen = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopGoldSupplyStdTen,
            "标准金币补给·十连",
            CurrencyType.Gold,
            450000,
            ShopRewardType.Gold,
            250000,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        // 广告免费宝箱：只走「看广告免费领取」链路，rewardConfigId 与 drawCount 由 Upgrade Card 菜单补写。
        // 下面的 rewardType / rewardAmount 就是到账数额本身（缺陷 12 之后 ShopManager 优先读资产，
        // ShopManager.TryResolveAdFreeSupplyFallback 的内置表只在资产缺失或未配数额时兜底），改这里就改到行为。
        ShopItemSO adCrateCommon = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopAdCrateCommon,
            "广告·普通补给箱",
            CurrencyType.Diamond,
            0,
            ShopRewardType.Gold,
            500,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopItemSO adCratePremium = CreateOrUpdateItem(
            GameConstants.ConfigIds.ShopAdCratePremium,
            "广告·高级补给箱",
            CurrencyType.Diamond,
            0,
            ShopRewardType.Diamond,
            5,
            purchaseLimit: 0,
            ShopRefreshPeriod.None);

        ShopCatalogSO catalog = CreateOrLoadCatalog();
        SerializedObject catalogSo = new SerializedObject(catalog);
        SerializedProperty itemsProp = catalogSo.FindProperty("items");
        itemsProp.ClearArray();
        AddItemRef(itemsProp, goldSmall);
        AddItemRef(itemsProp, goldLarge);
        AddItemRef(itemsProp, diamondPack);
        AddItemRef(itemsProp, crateCommonSingle);
        AddItemRef(itemsProp, crateCommonTen);
        AddItemRef(itemsProp, cratePremiumSingle);
        AddItemRef(itemsProp, cratePremiumTen);
        AddItemRef(itemsProp, goldLowSingle);
        AddItemRef(itemsProp, goldLowTen);
        AddItemRef(itemsProp, goldStdSingle);
        AddItemRef(itemsProp, goldStdTen);
        catalogSo.FindProperty("freeDiamondCooldownHours").floatValue = 12f;
        catalogSo.FindProperty("freeDiamondGrantAmount").longValue = 5;
        catalogSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);

        // 两个广告宝箱只注册进 ConfigDatabase，不进 catalog.items：它们是 0 价的广告补给位，
        // 走 TryClaimAdFreeSupply，不该出现在将来的可购买列表里。ShopManager 解析商品时会回落
        // 到 ConfigManager.TryGetShopItem，照样能取到 rewardConfigId 与 drawCount。
        RegisterInDatabase(
            goldSmall,
            goldLarge,
            diamondPack,
            crateCommonSingle,
            crateCommonTen,
            cratePremiumSingle,
            cratePremiumTen,
            goldLowSingle,
            goldLowTen,
            goldStdSingle,
            goldStdTen,
            adCrateCommon,
            adCratePremium);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 缺陷 17：新建的商品资产 icon 默认为空，这里顺手补占位图标（已有 PNG 不覆盖，Figma 真图放同名文件即可）。
        // 只想重画时才跑 Config → Regenerate Config Icons (Overwrite)。
        ConfigIconAssetMenu.BindIcons(false);

        WarnMissingCrateRewardPools(
            crateCommonSingle,
            crateCommonTen,
            cratePremiumSingle,
            cratePremiumTen,
            adCrateCommon,
            adCratePremium);
        Debug.Log("[ShopConfigBootstrap] 默认商店配置已创建。请将 ShopPanel 绑定到 UIManager，并配置 itemBindings。");
    }

    /// <summary>
    /// 列出本次跑完仍然没有 <c>rewardConfigId</c> 的宝箱商品，点名要补跑的菜单。
    /// 本菜单一行都不碰 <c>rewardConfigId</c> / <c>drawCount</c>（那两个字段归 Upgrade Card 菜单，
    /// 见 <c>UpgradeCardConfigBootstrapMenu.UpdateShopItem</c>），所以删库重跑后只跑这一条会留下
    /// 「宝箱抽不出卡」的半成品状态 —— 运行时 <c>ShopManager.CanPurchase</c> 已改成直接拒绝购买（不扣钱），
    /// 但那是玩家侧的行为，跑菜单的人得在 Console 里就看出来。
    /// </summary>
    /// <param name="crates">本次创建/更新的宝箱商品。</param>
    private static void WarnMissingCrateRewardPools(params ShopItemSO[] crates)
    {
        var missing = new List<string>(8);
        for (int i = 0; i < crates.Length; i++)
        {
            ShopItemSO crate = crates[i];
            if (crate == null || crate.HasRewardConfig)
            {
                continue;
            }

            missing.Add(crate.ConfigId);
        }

        if (missing.Count == 0)
        {
            return;
        }

        Debug.LogWarning(
            $"[ShopConfigBootstrap] {missing.Count} 个宝箱商品没有 rewardConfigId（本菜单不写该字段）：{string.Join("、", missing)}。" +
            "这些商品现在买了会被 CanPurchase 直接拒绝，十连的 drawCount 也还是资产默认值 1。" +
            "请接着跑 Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools 补奖池引用与抽数；" +
            "两个菜单的先后顺序不影响最终结果（各写各的字段）。");
    }

    /// <summary>创建或更新单个 ShopItemSO。</summary>
    /// <param name="configId">商品 ID。</param>
    /// <param name="displayName">显示名。</param>
    /// <param name="priceCurrency">价格货币。</param>
    /// <param name="priceAmount">价格数量。</param>
    /// <param name="rewardType">奖励类型。</param>
    /// <param name="rewardAmount">货币奖励数量；宝箱类商品的升级卡抽取次数不在这里写，
    /// 由 <c>Upgrade Card → Create All Upgrade Cards &amp; Reward Pools</c> 写入 <c>drawCount</c>。</param>
    /// <param name="purchaseLimit">购买上限。</param>
    /// <param name="refreshPeriod">刷新周期。</param>
    private static ShopItemSO CreateOrUpdateItem(
        string configId,
        string displayName,
        CurrencyType priceCurrency,
        long priceAmount,
        ShopRewardType rewardType,
        long rewardAmount,
        int purchaseLimit,
        ShopRefreshPeriod refreshPeriod)
    {
        string safeName = configId.Replace('.', '_');
        string path = $"{ShopFolder}/ShopItem_{safeName}.asset";

        ShopItemSO item = AssetDatabase.LoadAssetAtPath<ShopItemSO>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ShopItemSO>();
            AssetDatabase.CreateAsset(item, path);
        }

        SerializedObject so = new SerializedObject(item);
        so.FindProperty("configId").stringValue = configId;
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("priceCurrency").enumValueIndex = (int)priceCurrency;
        so.FindProperty("priceAmount").longValue = priceAmount;
        so.FindProperty("purchaseLimit").intValue = purchaseLimit;
        so.FindProperty("refreshPeriod").enumValueIndex = (int)refreshPeriod;
        // rewardType 现在会写 UpgradeCard（宝箱不附带货币），改用按成员身份写入的工具，
        // 不再依赖「ShopRewardType 从 0 连续」这个前提（docs/TODO.md 缺陷 11）。
        SerializedEnumPropertyWriter.Set(so.FindProperty("rewardType"), rewardType, $"{configId}.rewardType");
        so.FindProperty("rewardAmount").longValue = rewardAmount;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);
        return item;
    }

    /// <summary>创建或加载 ShopCatalog 资产。</summary>
    private static ShopCatalogSO CreateOrLoadCatalog()
    {
        ShopCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ShopCatalogSO>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<ShopCatalogSO>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        SerializedObject catalogSo = new SerializedObject(catalog);
        catalogSo.FindProperty("adFreeSupplyDailyLimit").intValue = 5;
        catalogSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);

        return catalog;
    }

    /// <summary>向目录 items 列表追加商品引用。</summary>
    /// <param name="listProp">items 属性。</param>
    /// <param name="item">商品资产。</param>
    private static void AddItemRef(SerializedProperty listProp, ShopItemSO item)
    {
        int index = listProp.arraySize;
        listProp.InsertArrayElementAtIndex(index);
        listProp.GetArrayElementAtIndex(index).objectReferenceValue = item;
    }

    /// <summary>将商店商品去重注册到 ConfigDatabase。</summary>
    /// <param name="items">商品数组。</param>
    private static void RegisterInDatabase(params ShopItemSO[] items)
    {
        ConfigDatabaseSO database = AssetDatabase.LoadAssetAtPath<ConfigDatabaseSO>(DatabasePath);
        if (database == null)
        {
            Debug.LogWarning("[ShopConfigBootstrap] 未找到 ConfigDatabase，跳过注册。");
            return;
        }

        SerializedObject dbSo = new SerializedObject(database);
        SerializedProperty shopProp = dbSo.FindProperty("shopItems");
        if (shopProp == null)
        {
            Debug.LogWarning("[ShopConfigBootstrap] ConfigDatabase 缺少 shopItems 字段。");
            return;
        }

        var existing = new HashSet<ShopItemSO>();
        for (int i = 0; i < shopProp.arraySize; i++)
        {
            ShopItemSO entry = shopProp.GetArrayElementAtIndex(i).objectReferenceValue as ShopItemSO;
            if (entry != null)
            {
                existing.Add(entry);
            }
        }

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null && !existing.Contains(items[i]))
            {
                int index = shopProp.arraySize;
                shopProp.InsertArrayElementAtIndex(index);
                shopProp.GetArrayElementAtIndex(index).objectReferenceValue = items[i];
            }
        }

        dbSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(database);
    }
}
#endif
