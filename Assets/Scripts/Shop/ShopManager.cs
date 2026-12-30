using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Meta 商店管理器：负责局外商品购买、资源兑换、限购计数与免费奖励领取。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>是（MonoBehaviour）。由 <see cref="GameBootstrapper"/> 在 ResourceManager 之后初始化。</para>
/// <para><b>推荐挂载对象：</b><c>GameSystems</c>。</para>
/// <para><b>获取方式：</b><c>ServiceLocator.Get&lt;ShopManager&gt;()</c>。</para>
/// </remarks>
public class ShopManager : MonoBehaviour, IGameSystem
{
    [SerializeField] private ShopCatalogSO catalog;

    private SaveManager saveManager;
    private ResourceManager resourceManager;
    private ConfigManager configManager;
    private bool isInitialized;

    /// <summary>商店服务是否已完成初始化。</summary>
    public bool IsInitialized => isInitialized;

    /// <summary>当前绑定的商店目录配置。</summary>
    public ShopCatalogSO Catalog => catalog;

    /// <summary>
    /// 初始化商店服务，加载目录并解析依赖。
    /// </summary>
    public void Initialize()
    {
        if (isInitialized)
        {
            return;
        }

        if (catalog == null)
        {
            catalog = Resources.Load<ShopCatalogSO>(GameConstants.ResourcePaths.ShopCatalog);
        }

        ServiceLocator.TryGet(out saveManager);
        ServiceLocator.TryGet(out resourceManager);
        ServiceLocator.TryGet(out configManager);
        isInitialized = true;
    }

    /// <summary>
    /// 每帧更新（商店无逐帧逻辑）。
    /// </summary>
    /// <param name="deltaTime">距上一帧的秒数。</param>
    public void Tick(float deltaTime) { }

    /// <summary>
    /// 关闭商店服务并重置初始化状态。
    /// </summary>
    public void Shutdown()
    {
        isInitialized = false;
    }

    /// <summary>
    /// 获取目录中所有商品条目。
    /// </summary>
    /// <returns>商品列表；无目录时返回空数组。</returns>
    public IReadOnlyList<ShopItemSO> GetCatalogItems()
    {
        return catalog != null ? catalog.Items : Array.Empty<ShopItemSO>();
    }

    /// <summary>
    /// 获取指定商品在当前刷新周期内的有效购买次数。
    /// </summary>
    /// <param name="configId">商品配置 ID。</param>
    /// <param name="refreshPeriod">限购刷新周期。</param>
    /// <returns>有效购买次数；存档未就绪时返回 0。</returns>
    public int GetEffectivePurchaseCount(string configId, ShopRefreshPeriod refreshPeriod)
    {
        if (saveManager?.Current == null || string.IsNullOrWhiteSpace(configId))
        {
            return 0;
        }

        SaveData save = saveManager.Current;
        if (refreshPeriod == ShopRefreshPeriod.Daily)
        {
            long lastTicks = ConfigIdLongPairListUtility.GetValue(save.shopLastPurchaseUtcTicks, configId);
            if (lastTicks > 0)
            {
                DateTime lastUtc = new DateTime(lastTicks, DateTimeKind.Utc);
                if (lastUtc.Date < DateTime.UtcNow.Date)
                {
                    return 0;
                }
            }
        }

        return ConfigIdIntPairListUtility.GetValue(save.shopPurchaseCounts, configId);
    }

    /// <summary>
    /// 获取指定商品的剩余可购买次数。
    /// </summary>
    /// <param name="item">商品配置。</param>
    /// <returns>剩余次数；不限购时返回 <see cref="int.MaxValue"/>。</returns>
    public int GetRemainingPurchases(ShopItemSO item)
    {
        if (item == null || !item.HasPurchaseLimit)
        {
            return int.MaxValue;
        }

        int used = GetEffectivePurchaseCount(item.ConfigId, item.RefreshPeriod);
        return Mathf.Max(0, item.PurchaseLimit - used);
    }

    /// <summary>
    /// 校验指定商品是否可购买（不扣费、不发奖）。
    /// </summary>
    /// <param name="configId">商品配置 ID。</param>
    /// <param name="failureReason">不可购买时的失败说明文案。</param>
    /// <param name="reason">不可购买时的失败原因枚举。</param>
    /// <returns>可购买时返回 true。</returns>
    public bool CanPurchase(string configId, out string failureReason, out ShopPurchaseFailedReason reason)
    {
        failureReason = null;
        reason = ShopPurchaseFailedReason.None;

        if (!isInitialized || saveManager?.Current == null || resourceManager == null)
        {
            failureReason = "商店未就绪";
            reason = ShopPurchaseFailedReason.NotInitialized;
            return false;
        }

        if (!TryResolveItem(configId, out ShopItemSO item))
        {
            failureReason = $"未找到商品: {configId}";
            reason = ShopPurchaseFailedReason.ItemNotFound;
            return false;
        }

        // 广告免费补给位（含 shop.ad_crate_*）只能走 TryClaimAdFreeSupply 的「看广告领」链路：
        // 商品资产里的价格是 0，一旦允许按普通商品购买，奖励弹窗上的「再抽一次」就能绕过广告与每日上限白拿奖励。
        if (TryResolveAdFreeSupply(configId, out _))
        {
            failureReason = "广告补给位需看广告领取";
            reason = ShopPurchaseFailedReason.InvalidConfiguration;
            return false;
        }

        if (item.RewardAmount <= 0 && !GrantsUpgradeCard(item))
        {
            failureReason = "商品奖励配置无效";
            reason = ShopPurchaseFailedReason.InvalidConfiguration;
            return false;
        }

        // 该发卡的商品必须配了奖池引用才能放行：漏跑 Upgrade Card 菜单时 rewardConfigId 是空的，
        // 而 GrantReward 只认「有引用」才走发卡分支，放过去就会把 rewardAmount 那笔货币当奖励发出去
        // （宝箱上写的是 800 / 8000 金币，见 docs/TODO.md 缺陷 12）——扣钻拿到钱、拿不到卡，还不报错。
        if (ShouldGrantUpgradeCard(item) && !item.HasRewardConfig)
        {
            failureReason = "商品未配置升级卡奖池，请跑 Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools";
            reason = ShopPurchaseFailedReason.InvalidConfiguration;
            return false;
        }

        if (item.HasPurchaseLimit && GetRemainingPurchases(item) <= 0)
        {
            failureReason = "已达购买上限";
            reason = ShopPurchaseFailedReason.PurchaseLimitReached;
            return false;
        }

        if (item.PriceAmount > 0 && !resourceManager.CanAfford(item.PriceCurrency, item.PriceAmount))
        {
            failureReason = ResourceManager.FormatInsufficientFunds(
                item.PriceCurrency,
                item.PriceAmount,
                resourceManager.GetAmount(item.PriceCurrency));
            reason = ShopPurchaseFailedReason.InsufficientFunds;
            return false;
        }

        return true;
    }

    /// <summary>
    /// 尝试购买指定商品：校验、扣费、发奖并记录限购计数。
    /// </summary>
    /// <param name="configId">商品配置 ID。</param>
    /// <returns>购买成功时返回 true。</returns>
    public bool TryPurchase(string configId)
    {
        if (!CanPurchase(configId, out string failureReason, out ShopPurchaseFailedReason reason))
        {
            LogFailure(configId, failureReason, reason);
            GameEvents.RaiseShopPurchaseFailed(this, configId, reason, failureReason);
            return false;
        }

        ShopItemSO item = null;
        TryResolveItem(configId, out item);

        if (item.PriceAmount > 0 &&
            !resourceManager.TrySpend(
                item.PriceCurrency,
                item.PriceAmount,
                ResourceChangeReason.ShopPurchase,
                out failureReason))
        {
            LogFailure(configId, failureReason, ShopPurchaseFailedReason.InsufficientFunds);
            GameEvents.RaiseShopPurchaseFailed(this, configId, ShopPurchaseFailedReason.InsufficientFunds, failureReason);
            return false;
        }

        if (!GrantReward(item))
        {
            // 钱已经扣了才发奖失败：按广告券兑换那条路的同款做法原路退回，别让扣费悬空
            // （见 TryExchangeAdTickets 里券的退还）。不计购买次数，重试还能再买。
            if (item.PriceAmount > 0)
            {
                resourceManager.TryAdd(
                    item.PriceCurrency,
                    item.PriceAmount,
                    ResourceChangeReason.ShopRefund,
                    out _);
            }

            failureReason = "发放奖励失败";
            GameEvents.RaiseShopPurchaseFailed(
                this,
                configId,
                ShopPurchaseFailedReason.InvalidConfiguration,
                failureReason);
            return false;
        }

        RecordPurchase(item);

        GameEvents.RaiseShopPurchased(
            this,
            new ShopPurchaseEventArgs(
                item.ConfigId,
                item.RewardType,
                item.RewardAmount,
                item.PriceCurrency,
                item.PriceAmount));

        if (configManager != null && configManager.ShouldLog())
        {
            Debug.Log($"[ShopManager] 购买成功 item={item.ConfigId} reward={item.RewardType}x{item.RewardAmount}");
        }

        return true;
    }

    /// <summary>
    /// 校验当前是否可领取免费钻石。
    /// </summary>
    /// <param name="failureReason">不可领取时的失败说明文案。</param>
    /// <param name="cooldownRemaining">剩余冷却时长。</param>
    /// <returns>可领取时返回 true。</returns>
    public bool CanClaimFreeDiamond(out string failureReason, out TimeSpan cooldownRemaining)
    {
        failureReason = null;
        cooldownRemaining = TimeSpan.Zero;

        if (!isInitialized || saveManager?.Current == null || catalog == null)
        {
            failureReason = "商店未就绪";
            return false;
        }

        if (!TryGetFreeDiamondCooldownRemaining(out cooldownRemaining))
        {
            return true;
        }

        failureReason = $"免费钻石冷却中（剩余 {FormatCooldown(cooldownRemaining)}）";
        return false;
    }

    /// <summary>
    /// 尝试领取免费钻石并更新冷却时间。
    /// </summary>
    /// <returns>领取成功返回 true，否则 false。</returns>
    public bool TryClaimFreeDiamond()
    {
        if (!CanClaimFreeDiamond(out string failureReason, out _))
        {
            LogFailure("free_diamond", failureReason, ShopPurchaseFailedReason.PurchaseLimitReached);
            GameEvents.RaiseShopPurchaseFailed(
                this,
                GameConstants.ConfigIds.ShopFreeDiamond,
                ShopPurchaseFailedReason.PurchaseLimitReached,
                failureReason);
            return false;
        }

        if (!resourceManager.TryAdd(
                CurrencyType.Diamond,
                catalog.FreeDiamondGrantAmount,
                ResourceChangeReason.ShopFreeDiamond,
                out _))
        {
            return false;
        }

        saveManager.Current.lastFreeDiamondClaimUtcTicks = DateTime.UtcNow.Ticks;
        saveManager.MarkDirty();

        GameEvents.RaiseShopPurchased(
            this,
            new ShopPurchaseEventArgs(
                GameConstants.ConfigIds.ShopFreeDiamond,
                ShopRewardType.Diamond,
                catalog.FreeDiamondGrantAmount,
                CurrencyType.Diamond,
                0));

        return true;
    }

    /// <summary>
    /// 获取免费钻石领取的剩余冷却时长。
    /// </summary>
    /// <param name="remaining">剩余冷却时长。</param>
    /// <returns>仍在冷却中返回 true，否则 false。</returns>
    public bool TryGetFreeDiamondCooldownRemaining(out TimeSpan remaining)
    {
        remaining = TimeSpan.Zero;
        if (catalog == null || saveManager?.Current == null)
        {
            return false;
        }

        long lastTicks = saveManager.Current.lastFreeDiamondClaimUtcTicks;
        if (lastTicks <= 0)
        {
            return false;
        }

        DateTime lastUtc = new DateTime(lastTicks, DateTimeKind.Utc);
        TimeSpan cooldown = TimeSpan.FromHours(catalog.FreeDiamondCooldownHours);
        DateTime readyAt = lastUtc + cooldown;
        if (DateTime.UtcNow >= readyAt)
        {
            return false;
        }

        remaining = readyAt - DateTime.UtcNow;
        return true;
    }

    /// <summary>
    /// 获取当前广告券数量。
    /// </summary>
    /// <returns>广告券数量。</returns>
    public int GetAdTicketCount()
    {
        return resourceManager != null
            ? resourceManager.GetAdTicketCount()
            : saveManager?.Current?.adTickets ?? 0;
    }

    /// <summary>
    /// 获取当前科技点数量。
    /// </summary>
    /// <returns>科技点数量。</returns>
    public long GetTechPoints()
    {
        return saveManager?.Current?.techPoints ?? 0;
    }

    /// <summary>
    /// 获取商品的价格与奖励展示文本。
    /// </summary>
    /// <param name="configId">商品配置 ID。</param>
    /// <param name="costText">价格展示文本。</param>
    /// <param name="rewardText">奖励展示文本。</param>
    /// <returns>找到商品返回 true，否则 false。</returns>
    public bool TryGetItemDisplay(string configId, out string costText, out string rewardText)
    {
        costText = string.Empty;
        rewardText = string.Empty;
        if (!TryResolveItem(configId, out ShopItemSO item))
        {
            return false;
        }

        costText = FormatPullCost(item);
        rewardText = $"{item.RewardAmount} {FormatRewardLabel(item.RewardType)}";
        return true;
    }

    /// <summary>
    /// 获取每个广告补给位每日可领取次数上限。
    /// </summary>
    /// <returns>每日上限；无目录时默认 5。</returns>
    public int GetAdFreeSupplyDailyLimit()
    {
        return catalog != null ? catalog.AdFreeSupplyDailyLimit : 5;
    }

    /// <summary>
    /// 获取广告补给位今日剩余可领取次数。
    /// </summary>
    /// <param name="configId">补给位配置 ID。</param>
    /// <returns>剩余次数；未找到配置时返回 0。</returns>
    public int GetRemainingAdFreeSupplyCount(string configId)
    {
        if (!TryResolveAdFreeSupply(configId, out AdFreeSupplyRule rule))
        {
            return 0;
        }

        int used = GetEffectivePurchaseCount(configId, ShopRefreshPeriod.Daily);
        return Math.Max(0, rule.DailyLimit - used);
    }

    /// <summary>
    /// 校验是否可领取广告补给（不发放奖励）。
    /// </summary>
    /// <param name="configId">补给位配置 ID。</param>
    /// <param name="failureReason">不可领取时的说明文本。</param>
    /// <returns>可领取返回 true，否则 false。</returns>
    public bool CanClaimAdFreeSupply(string configId, out string failureReason)
    {
        failureReason = null;
        if (!isInitialized || saveManager?.Current == null)
        {
            failureReason = "商店未就绪";
            return false;
        }

        if (!TryResolveAdFreeSupply(configId, out AdFreeSupplyRule rule))
        {
            failureReason = "未找到广告补给配置";
            return false;
        }

        int remaining = GetRemainingAdFreeSupplyCount(configId);
        if (remaining <= 0)
        {
            failureReason = $"今日次数已用完（{rule.DailyLimit}/{rule.DailyLimit}）";
            return false;
        }

        return true;
    }

    /// <summary>
    /// 尝试领取广告补给奖励并记录每日次数。
    /// </summary>
    /// <param name="configId">补给位配置 ID。</param>
    /// <returns>领取成功返回 true，否则 false。</returns>
    public bool TryClaimAdFreeSupply(string configId)
    {
        if (!CanClaimAdFreeSupply(configId, out string failureReason))
        {
            GameEvents.RaiseShopPurchaseFailed(
                this,
                configId,
                ShopPurchaseFailedReason.PurchaseLimitReached,
                failureReason);
            return false;
        }

        if (!TryResolveAdFreeSupply(configId, out AdFreeSupplyRule rule))
        {
            return false;
        }

        // 两类奖励分开判：老写法 granted |= GrantAdCrateCards(...) 会让「发卡失败」被「货币成功」盖掉，
        // 玩家看完广告只拿到钱、卡没拿到，还被记掉一次每日次数，连重试的机会都没有。
        // 顺序也是刻意的：先发可回退的货币，再发不可回退的卡；货币都没成就干脆不发卡，避免留下半成品。
        bool currencyGranted = GrantRewardType(rule.RewardType, rule.RewardAmount, configId);
        bool cardsGranted = currencyGranted && (!IsCrateItem(configId) || GrantAdCrateCards(configId));

        if (!currencyGranted || !cardsGranted)
        {
            if (currencyGranted)
            {
                // 钱到账了但卡没发出来：按 TryPurchase / TryExchangeAdTickets 的退款口径原路退回，
                // 本次领取不记次数，玩家补齐配置后可以直接重试而不会重复拿钱。
                RefundAdFreeSupplyReward(rule);
            }

            GameEvents.RaiseShopPurchaseFailed(
                this,
                configId,
                ShopPurchaseFailedReason.InvalidConfiguration,
                "发放奖励失败");
            return false;
        }

        RecordAdFreeClaim(configId);
        GameEvents.RaiseShopPurchased(
            this,
            new ShopPurchaseEventArgs(configId, rule.RewardType, rule.RewardAmount, CurrencyType.Diamond, 0));
        return true;
    }

    /// <summary>
    /// 发放广告免费宝箱的升级卡：奖池与抽数优先读商品资产（<c>rewardConfigId</c> / <c>drawCount</c>），
    /// 与付费宝箱同一条 <see cref="GrantReward"/> 语义。资产没建或没配奖池时退回按 configId 猜奖池 + 1 抽，
    /// 并把要跑的菜单报出来，别静默换成另一个池。
    /// </summary>
    /// <param name="configId">广告补给位配置 ID。</param>
    /// <returns>发卡成功返回 true。</returns>
    private bool GrantAdCrateCards(string configId)
    {
        if (TryResolveItem(configId, out ShopItemSO item) && item.HasRewardConfig)
        {
            return GrantUpgradeCardReward(item.RewardConfigId, ResolveDrawCount(item));
        }

        Debug.LogWarning(
            $"[ShopManager] 广告宝箱 {configId} 缺商品资产或未配 rewardConfigId，奖池按 configId 兜底、抽数按 1。" +
            "请跑 Attack Barbarians → Shop → Create Default Shop Assets 建资产，" +
            "再跑 Attack Barbarians → Upgrade Card → Create All Upgrade Cards & Reward Pools 写入奖池与抽数。");
        string fallbackPoolId = configId == GameConstants.ConfigIds.ShopAdCratePremium
            ? UpgradeCardConstants.PoolIds.ShopCratePremium
            : UpgradeCardConstants.PoolIds.ShopCrateCommon;
        return GrantUpgradeCardReward(fallbackPoolId, 1);
    }

    /// <summary>
    /// 校验是否可用广告券兑换指定商品。
    /// </summary>
    /// <param name="configId">兑换项配置 ID。</param>
    /// <param name="failureReason">失败时的说明文本。</param>
    /// <param name="reason">失败原因枚举。</param>
    /// <returns>可兑换返回 true，否则 false。</returns>
    public bool CanExchangeAdTickets(string configId, out string failureReason, out ShopPurchaseFailedReason reason)
    {
        failureReason = null;
        reason = ShopPurchaseFailedReason.None;

        if (!isInitialized || saveManager?.Current == null)
        {
            failureReason = "商店未就绪";
            reason = ShopPurchaseFailedReason.NotInitialized;
            return false;
        }

        if (!TryResolveExchange(configId, out ExchangeRule rule))
        {
            failureReason = "未找到兑换配置";
            reason = ShopPurchaseFailedReason.ItemNotFound;
            return false;
        }

        // ExchangeRule 只有 rewardType + rewardAmount，表达不了奖池 ID：
        // 配成 UpgradeCard 的兑换项本来就发不出卡，别先扣券再靠 GrantRewardType 报错（券虽会退回，但白闪一次失败）。
        if (rule.RewardType == ShopRewardType.UpgradeCard)
        {
            failureReason = "兑换项配置无效：升级卡奖励需带奖池 ID，券兑换规则表达不了";
            reason = ShopPurchaseFailedReason.InvalidConfiguration;
            return false;
        }

        if (GetAdTicketCount() < rule.TicketCost)
        {
            failureReason = $"广告券不足（需要 {rule.TicketCost}，当前 {GetAdTicketCount()}）";
            reason = ShopPurchaseFailedReason.InsufficientFunds;
            return false;
        }

        return true;
    }

    /// <summary>
    /// 尝试用广告券兑换奖励。
    /// </summary>
    /// <param name="configId">兑换项配置 ID。</param>
    /// <returns>兑换成功返回 true，否则 false。</returns>
    public bool TryExchangeAdTickets(string configId)
    {
        if (!CanExchangeAdTickets(configId, out string failureReason, out ShopPurchaseFailedReason reason))
        {
            GameEvents.RaiseShopPurchaseFailed(this, configId, reason, failureReason);
            return false;
        }

        if (!TryResolveExchange(configId, out ExchangeRule rule))
        {
            return false;
        }

        if (!resourceManager.TrySpend(CurrencyType.AdTicket, rule.TicketCost, ResourceChangeReason.ShopPurchase, out failureReason))
        {
            GameEvents.RaiseShopPurchaseFailed(this, configId, ShopPurchaseFailedReason.InsufficientFunds, failureReason);
            return false;
        }

        if (!GrantRewardType(rule.RewardType, rule.RewardAmount, configId))
        {
            resourceManager.TryAdd(CurrencyType.AdTicket, rule.TicketCost, ResourceChangeReason.ShopPurchase, out _);
            GameEvents.RaiseShopPurchaseFailed(
                this,
                configId,
                ShopPurchaseFailedReason.InvalidConfiguration,
                "兑换发奖失败");
            return false;
        }

        GameEvents.RaiseShopPurchased(
            this,
            new ShopPurchaseEventArgs(configId, rule.RewardType, rule.RewardAmount, CurrencyType.AdTicket, rule.TicketCost));
        return true;
    }

    /// <summary>
    /// 获取广告券兑换项的展示文本。
    /// </summary>
    /// <param name="configId">兑换项配置 ID。</param>
    /// <param name="ticketCostText">所需广告券展示文本。</param>
    /// <param name="rewardPreviewText">奖励预览文本。</param>
    /// <returns>找到兑换项返回 true，否则 false。</returns>
    public bool TryGetExchangeDisplay(string configId, out string ticketCostText, out string rewardPreviewText)
    {
        ticketCostText = string.Empty;
        rewardPreviewText = string.Empty;
        if (!TryResolveExchange(configId, out ExchangeRule rule))
        {
            return false;
        }

        ticketCostText = $"{rule.TicketCost} 券";
        rewardPreviewText = FormatExchangeReward(rule.RewardType, rule.RewardAmount);
        return true;
    }

    /// <summary>
    /// 按商品配置发放奖励。
    /// </summary>
    /// <param name="item">商品配置。</param>
    /// <returns>发奖成功返回 true，否则 false。</returns>
    private bool GrantReward(ShopItemSO item)
    {
        if (ShouldGrantUpgradeCard(item))
        {
            if (!item.HasRewardConfig)
            {
                // CanPurchase 已经在扣费前挡掉，走到这里说明有绕过购买入口的调用点：
                // 绝不能退回发货币分支，否则又是「扣钱拿到一笔没人要的金币、还不报错」。
                Debug.LogError($"[ShopManager] {item.ConfigId} 未配 rewardConfigId，跳过了 CanPurchase 直调发奖，" +
                               "本次不发货币也不发卡。请跑 Attack Barbarians → Upgrade Card → " +
                               "Create All Upgrade Cards & Reward Pools 补奖池引用。");
                return false;
            }

            return GrantUpgradeCardReward(item.RewardConfigId, ResolveDrawCount(item));
        }

        return GrantRewardType(item.RewardType, item.RewardAmount, item.ConfigId);
    }

    /// <summary>
    /// 判断商品的奖励本该是升级卡：<b>不看有没有配奖池引用</b>，只看商品身份
    /// （奖励类型显式为升级卡，或宝箱类商品）。用于「缺配置时必须报错、不许退回发货币」这类判断；
    /// 决定要不要读 <c>rewardConfigId</c> 用 <see cref="GrantsUpgradeCard"/>。
    /// </summary>
    /// <param name="item">商品配置。</param>
    /// <returns>该商品以升级卡作为奖励时返回 true。</returns>
    private static bool ShouldGrantUpgradeCard(ShopItemSO item) =>
        item.RewardType == ShopRewardType.UpgradeCard || IsCrateItem(item.ConfigId);

    /// <summary>
    /// 判断商品是否以升级卡作为奖励：奖励类型显式为升级卡，或宝箱类商品配了奖池引用。
    /// 与 <see cref="ShouldGrantUpgradeCard"/> 的差别只在「有没有配引用」——那条问的是商品身份，缺配置也要报错。
    /// </summary>
    /// <param name="item">商品配置。</param>
    /// <returns>发放升级卡时返回 true。</returns>
    private static bool GrantsUpgradeCard(ShopItemSO item) =>
        item.RewardType == ShopRewardType.UpgradeCard ||
        (item.HasRewardConfig && IsCrateItem(item.ConfigId));

    /// <summary>
    /// 读取商品的升级卡抽取次数。只取 <see cref="ShopItemSO.DrawCount"/>，
    /// 绝不回落到 <c>RewardAmount</c>（那是货币数额，历史缺陷即把 800 金币当成 800 次抽取）。
    /// 未配置时按 1 次兜底并报错，避免静默发 0 张让已扣费的购买空转。
    /// </summary>
    /// <param name="item">商品配置。</param>
    /// <returns>抽取次数，至少为 1。</returns>
    private static int ResolveDrawCount(ShopItemSO item)
    {
        int drawCount = item.DrawCount;
        if (drawCount <= 0)
        {
            Debug.LogError($"[ShopManager] {item.ConfigId} 未配置 drawCount，按 1 次抽取兜底，请在商品资产里补齐。");
            drawCount = 1;
        }

        return drawCount;
    }

    /// <summary>
    /// 按奖励类型发放对应资源。<b>只覆盖不依赖奖池引用的奖励</b>：
    /// <see cref="ShopRewardType.UpgradeCard"/> 在这里给不出奖池 ID，会 <c>LogError</c> 后返回 false，
    /// 不再静默吞掉（发卡请走 <see cref="GrantReward(ShopItemSO)"/> 或 <see cref="GrantAdCrateCards"/>）。
    /// </summary>
    /// <param name="rewardType">奖励类型。</param>
    /// <param name="amount">奖励数量。</param>
    /// <param name="contextId">日志用的配置 ID，指明是哪条链路走到这里的。</param>
    /// <returns>发奖成功返回 true，否则 false。</returns>
    private bool GrantRewardType(ShopRewardType rewardType, long amount, string contextId)
    {
        switch (rewardType)
        {
            case ShopRewardType.AdTicket:
                return TryAddAdTickets((int)amount);
            case ShopRewardType.TechPoint:
                return TryAddTechPoints(amount);
            case ShopRewardType.UpgradeCard:
                Debug.LogError(
                    $"[ShopManager] {contextId} 的 rewardType 是 UpgradeCard，但这条发奖路径拿不到奖池 ID，本次不发奖。" +
                    "升级卡必须由带 rewardConfigId 的商品发放（GrantReward(ShopItemSO) / GrantAdCrateCards）；" +
                    "若这是券兑换或广告补给规则配成了 UpgradeCard，请在配置里改成可表达的奖励类型，或给商品补 rewardConfigId。");
                return false;
            default:
                CurrencyType currency = MapRewardToCurrency(rewardType);
                return resourceManager.TryAdd(currency, amount, ResourceChangeReason.ShopPurchase, out _);
        }
    }

    /// <summary>
    /// 回退一次已发放的广告补给奖励，只用于「两类奖励只成了一半」的半成品场景，
    /// 让玩家能安全重试（不记每日次数）。升级卡不可回退，遇到时只报 error。
    /// </summary>
    /// <param name="rule">广告补给规则。</param>
    private void RefundAdFreeSupplyReward(AdFreeSupplyRule rule)
    {
        switch (rule.RewardType)
        {
            case ShopRewardType.TechPoint:
                if (saveManager?.Current != null)
                {
                    saveManager.Current.techPoints -= rule.RewardAmount;
                    saveManager.MarkDirty();
                }

                break;
            case ShopRewardType.AdTicket:
            case ShopRewardType.Energy:
                TryAddAdTickets((int)rule.RewardAmount);
                break;
            case ShopRewardType.UpgradeCard:
                // 卡已进库存就退不掉（抽的是随机卡），上面的 GrantRewardType 已经报过 error。
                break;
            default:
                resourceManager?.TryAdd(
                    MapRewardToCurrency(rule.RewardType),
                    rule.RewardAmount,
                    ResourceChangeReason.ShopRefund,
                    out _);
                break;
        }
    }

    /// <summary>
    /// 从升级卡卡池发放奖励。
    /// </summary>
    /// <param name="poolConfigId">卡池配置 ID。</param>
    /// <param name="drawCount">抽取次数。</param>
    /// <returns>发放成功时返回 true。</returns>
    private bool GrantUpgradeCardReward(string poolConfigId, int drawCount)
    {
        if (!ServiceLocator.TryGet(out UpgradeCardManager upgradeCardManager))
        {
            return false;
        }

        return upgradeCardManager.TryGrantFromPool(
            poolConfigId,
            drawCount,
            UpgradeCardRewardSource.ShopCrate,
            out _);
    }

    /// <summary>
    /// 读取宝箱商品实际发放用的奖池 ID，供预览与发放同源（同一个 <c>rewardConfigId</c>）。
    /// </summary>
    /// <param name="configId">商品配置 ID。</param>
    /// <param name="poolConfigId">奖池配置 ID；解析不到时为空串。</param>
    /// <returns>取到奖池返回 true，否则 false（由调用方决定兜底，别在 UI 里再猜一次 premium）。</returns>
    public bool TryGetCrateRewardPoolConfigId(string configId, out string poolConfigId)
    {
        poolConfigId = string.Empty;
        if (!IsCrateItem(configId) || !TryResolveItem(configId, out ShopItemSO item) || !item.HasRewardConfig)
        {
            return false;
        }

        poolConfigId = item.RewardConfigId;
        return true;
    }

    /// <summary>
    /// 判断商品配置 ID 是否属于宝箱类商品。
    /// </summary>
    /// <param name="configId">商品配置 ID。</param>
    /// <returns>是宝箱类商品时返回 true。</returns>
    private static bool IsCrateItem(string configId) =>
        configId != null && (
            configId.Contains("crate") ||
            configId.Contains("ad_crate"));

    /// <summary>
    /// 增加广告券数量。
    /// </summary>
    /// <param name="amount">增加数量。</param>
    /// <returns>增加成功时返回 true。</returns>
    private bool TryAddAdTickets(int amount)
    {
        if (resourceManager == null || amount <= 0)
        {
            return false;
        }

        return resourceManager.TryGrantAdTicketReward(amount, ResourceChangeReason.ShopPurchase, out _);
    }

    /// <summary>
    /// 增加科技点数量并写入存档。
    /// </summary>
    /// <param name="amount">增加数量。</param>
    /// <returns>增加成功时返回 true。</returns>
    private bool TryAddTechPoints(long amount)
    {
        if (saveManager?.Current == null || amount <= 0)
        {
            return false;
        }

        saveManager.Current.techPoints += amount;
        saveManager.MarkDirty();
        return true;
    }

    /// <summary>
    /// 记录广告补给领取次数与 UTC 时间戳。
    /// </summary>
    /// <param name="configId">补给位配置 ID。</param>
    private void RecordAdFreeClaim(string configId)
    {
        SaveData save = saveManager.Current;
        int count = GetEffectivePurchaseCount(configId, ShopRefreshPeriod.Daily) + 1;
        ConfigIdIntPairListUtility.SetValue(save.shopPurchaseCounts, configId, count);
        ConfigIdLongPairListUtility.SetValue(save.shopLastPurchaseUtcTicks, configId, DateTime.UtcNow.Ticks);
        saveManager.MarkDirty();
    }

    /// <summary>
    /// 记录商品购买次数与 UTC 时间戳。
    /// </summary>
    /// <param name="item">已购买的商品配置。</param>
    private void RecordPurchase(ShopItemSO item)
    {
        SaveData save = saveManager.Current;
        int count = GetEffectivePurchaseCount(item.ConfigId, item.RefreshPeriod) + 1;
        ConfigIdIntPairListUtility.SetValue(save.shopPurchaseCounts, item.ConfigId, count);
        ConfigIdLongPairListUtility.SetValue(
            save.shopLastPurchaseUtcTicks,
            item.ConfigId,
            DateTime.UtcNow.Ticks);
        saveManager.MarkDirty();
    }

    /// <summary>
    /// 从目录或 ConfigManager 解析商品配置。
    /// </summary>
    /// <param name="configId">商品配置 ID。</param>
    /// <param name="item">找到的商品配置。</param>
    /// <returns>找到返回 true，否则 false。</returns>
    private bool TryResolveItem(string configId, out ShopItemSO item)
    {
        item = null;
        if (catalog != null && catalog.TryGetItem(configId, out item))
        {
            return true;
        }

        if (configManager != null && configManager.TryGetShopItem(configId, out item))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// 将商店奖励类型映射为货币类型。
    /// </summary>
    /// <param name="rewardType">奖励类型。</param>
    /// <returns>对应的货币类型。</returns>
    private static CurrencyType MapRewardToCurrency(ShopRewardType rewardType) =>
        rewardType switch
        {
            ShopRewardType.Gold => CurrencyType.Gold,
            ShopRewardType.Diamond => CurrencyType.Diamond,
            ShopRewardType.Energy => CurrencyType.AdTicket,
            ShopRewardType.AdTicket => CurrencyType.AdTicket,
            _ => CurrencyType.Gold,
        };

    /// <summary>
    /// 格式化商品购买价格展示文本。
    /// </summary>
    /// <param name="item">商品配置。</param>
    /// <returns>价格展示文本。</returns>
    private static string FormatPullCost(ShopItemSO item)
    {
        string currencyLabel = item.PriceCurrency switch
        {
            CurrencyType.Gold => "金币",
            CurrencyType.Diamond => "水晶",
            _ => item.PriceCurrency.ToString(),
        };

        return item.PriceAmount >= 10000
            ? $"{item.PriceAmount / 1000}k {currencyLabel}"
            : $"{item.PriceAmount} {currencyLabel}";
    }

    /// <summary>
    /// 格式化奖励类型的中文标签。
    /// </summary>
    /// <param name="rewardType">奖励类型。</param>
    /// <returns>中文标签文本。</returns>
    private static string FormatRewardLabel(ShopRewardType rewardType) =>
        rewardType switch
        {
            ShopRewardType.Gold => "金币",
            ShopRewardType.Diamond => "水晶",
            ShopRewardType.Energy => "广告券",
            ShopRewardType.AdTicket => "广告券",
            ShopRewardType.TechPoint => "科技点",
            // 宝箱类商品的 rewardType 现在就写 UpgradeCard（不附带货币，见 docs/TODO.md 缺陷 12），
            // 少了这一行将来谁把 rewardText 接上显示，屏幕上会出现枚举原名。
            ShopRewardType.UpgradeCard => "升级卡",
            _ => rewardType.ToString(),
        };

    /// <summary>
    /// 格式化广告券兑换奖励预览文本。
    /// </summary>
    /// <param name="rewardType">奖励类型。</param>
    /// <param name="amount">奖励数量。</param>
    /// <returns>奖励预览文本。</returns>
    private static string FormatExchangeReward(ShopRewardType rewardType, long amount) =>
        rewardType switch
        {
            ShopRewardType.Gold => amount >= 1000 ? $"{amount / 1000}k 金币" : $"{amount} 金币",
            ShopRewardType.Diamond => $"{amount} 水晶",
            _ => $"{amount} {FormatRewardLabel(rewardType)}",
        };

    /// <summary>
    /// 格式化冷却剩余时间为可读文本。
    /// </summary>
    /// <param name="span">剩余时长。</param>
    /// <returns>可读冷却文本。</returns>
    private static string FormatCooldown(TimeSpan span)
    {
        if (span.TotalHours >= 1d)
        {
            return $"{Mathf.CeilToInt((float)span.TotalHours)} 小时";
        }

        return $"{Mathf.CeilToInt((float)span.TotalMinutes)} 分钟";
    }

    /// <summary>
    /// 解析广告补给位规则：到账的货币数额<b>优先读商品资产</b>的 <c>rewardType</c> / <c>rewardAmount</c>，
    /// 资产没建或数额没配才回落到下面的内置表（<c>shop.ad_gold_supply</c> 至今没有商品资产，靠这条兜底）。
    /// 补给位身份仍以内置表为准 —— 表里没有的 configId 不是广告位，不能凭资产把它当免费入口。
    /// </summary>
    /// <remarks>
    /// 改资产之前数额只活在这里，与 <c>ShopItem_shop_ad_crate_*.asset</c> 里恰好相同的
    /// <c>rewardAmount</c> 只是巧合：策划改资产不会改变到账（docs/TODO.md 缺陷 12）。
    /// 这里<b>不打日志</b>：本方法被 <c>CanPurchase</c> / <c>CanClaimAdFreeSupply</c> 等查询入口反复调用，
    /// 商城页每次刷新都会走一遍，配置问题统一在 <c>ConfigValidator</c> 里报一次。
    /// </remarks>
    /// <param name="configId">补给位配置 ID。</param>
    /// <param name="rule">解析到的补给规则。</param>
    /// <returns>找到规则返回 true，否则 false。</returns>
    private bool TryResolveAdFreeSupply(string configId, out AdFreeSupplyRule rule)
    {
        rule = default;
        if (!TryResolveAdFreeSupplyFallback(configId, GetAdFreeSupplyDailyLimit(), out AdFreeSupplyRule fallbackRule))
        {
            return false;
        }

        rule = fallbackRule;
        if (TryResolveItem(configId, out ShopItemSO item) && item.RewardAmount > 0)
        {
            rule = new AdFreeSupplyRule(item.RewardType, item.RewardAmount, fallbackRule.DailyLimit);
        }

        return true;
    }

    /// <summary>
    /// 广告补给位的内置兜底表，同时充当「这个 configId 是不是广告免费入口」的唯一判据。
    /// </summary>
    /// <param name="configId">补给位配置 ID。</param>
    /// <param name="dailyLimit">每日领取上限。</param>
    /// <param name="rule">解析到的兜底规则。</param>
    /// <returns>找到规则返回 true，否则 false。</returns>
    private static bool TryResolveAdFreeSupplyFallback(
        string configId,
        int dailyLimit,
        out AdFreeSupplyRule rule)
    {
        rule = default;
        switch (configId)
        {
            case GameConstants.ConfigIds.ShopAdCrateCommon:
                rule = new AdFreeSupplyRule(ShopRewardType.Gold, 500, dailyLimit);
                return true;
            case GameConstants.ConfigIds.ShopAdCratePremium:
                rule = new AdFreeSupplyRule(ShopRewardType.Diamond, 5, dailyLimit);
                return true;
            case GameConstants.ConfigIds.ShopAdGoldSupply:
                rule = new AdFreeSupplyRule(ShopRewardType.Gold, 2000, dailyLimit);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// 解析广告券兑换项内置规则。
    /// </summary>
    /// <param name="configId">兑换项配置 ID。</param>
    /// <param name="rule">解析到的兑换规则。</param>
    /// <returns>找到规则返回 true，否则 false。</returns>
    private static bool TryResolveExchange(string configId, out ExchangeRule rule)
    {
        rule = default;
        switch (configId)
        {
            case GameConstants.ConfigIds.ShopExchangeDiamond1:
                rule = new ExchangeRule(1, ShopRewardType.Diamond, 10);
                return true;
            case GameConstants.ConfigIds.ShopExchangeDiamond2:
                rule = new ExchangeRule(2, ShopRewardType.Diamond, 30);
                return true;
            case GameConstants.ConfigIds.ShopExchangeDiamond3:
                rule = new ExchangeRule(3, ShopRewardType.Diamond, 80);
                return true;
            case GameConstants.ConfigIds.ShopExchangeDiamond4:
                rule = new ExchangeRule(4, ShopRewardType.Diamond, 150);
                return true;
            case GameConstants.ConfigIds.ShopExchangeGold1:
                rule = new ExchangeRule(1, ShopRewardType.Gold, 10000);
                return true;
            case GameConstants.ConfigIds.ShopExchangeGold2:
                rule = new ExchangeRule(2, ShopRewardType.Gold, 30000);
                return true;
            case GameConstants.ConfigIds.ShopExchangeGold3:
                rule = new ExchangeRule(3, ShopRewardType.Gold, 80000);
                return true;
            case GameConstants.ConfigIds.ShopExchangeGold4:
                rule = new ExchangeRule(4, ShopRewardType.Gold, 150000);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// 记录购买失败日志（受 ConfigManager 日志开关控制）。
    /// </summary>
    /// <param name="configId">商品或上下文配置 ID。</param>
    /// <param name="message">失败说明。</param>
    /// <param name="reason">失败原因。</param>
    private void LogFailure(string configId, string message, ShopPurchaseFailedReason reason)
    {
        if (configManager != null && configManager.ShouldLog() && !string.IsNullOrEmpty(message))
        {
            Debug.LogWarning($"[ShopManager] {configId} 失败 ({reason}): {message}");
        }
    }

    /// <summary>
    /// 调试：发放测试钻石。
    /// </summary>
    [ContextMenu("Debug/Grant Test Diamonds")]
    private void DebugGrantDiamonds()
    {
        if (resourceManager != null)
        {
            resourceManager.TryAdd(CurrencyType.Diamond, 100, ResourceChangeReason.Debug, out _);
        }
    }

    /// <summary>
    /// 调试：发放测试金币。
    /// </summary>
    [ContextMenu("Debug/Grant Test Gold")]
    private void DebugGrantGold()
    {
        if (resourceManager != null)
        {
            resourceManager.TryAdd(CurrencyType.Gold, 5000, ResourceChangeReason.Debug, out _);
        }
    }

    /// <summary>
    /// 调试：发放测试广告券。
    /// </summary>
    [ContextMenu("Debug/Grant Test Ad Tickets")]
    private void DebugGrantAdTickets()
    {
        TryAddAdTickets(12);
    }

    /// <summary>
    /// 广告补给位规则：数额优先取自商品资产，资产缺失或未配时来自 <see cref="TryResolveAdFreeSupplyFallback"/> 的内置表。
    /// </summary>
    private readonly struct AdFreeSupplyRule
    {
        /// <summary>奖励类型。</summary>
        public ShopRewardType RewardType { get; }

        /// <summary>奖励数量。</summary>
        public long RewardAmount { get; }

        /// <summary>每日领取上限。</summary>
        public int DailyLimit { get; }

        /// <summary>
        /// 创建广告补给规则。
        /// </summary>
        /// <param name="rewardType">奖励类型。</param>
        /// <param name="rewardAmount">奖励数量。</param>
        /// <param name="dailyLimit">每日上限。</param>
        public AdFreeSupplyRule(ShopRewardType rewardType, long rewardAmount, int dailyLimit)
        {
            RewardType = rewardType;
            RewardAmount = rewardAmount;
            DailyLimit = dailyLimit;
        }
    }

    /// <summary>
    /// 广告券兑换项内置规则。
    /// </summary>
    private readonly struct ExchangeRule
    {
        /// <summary>所需广告券数量。</summary>
        public int TicketCost { get; }

        /// <summary>兑换奖励类型。</summary>
        public ShopRewardType RewardType { get; }

        /// <summary>兑换奖励数量。</summary>
        public long RewardAmount { get; }

        /// <summary>
        /// 创建兑换规则。
        /// </summary>
        /// <param name="ticketCost">所需广告券数量。</param>
        /// <param name="rewardType">奖励类型。</param>
        /// <param name="rewardAmount">奖励数量。</param>
        public ExchangeRule(int ticketCost, ShopRewardType rewardType, long rewardAmount)
        {
            TicketCost = ticketCost;
            RewardType = rewardType;
            RewardAmount = rewardAmount;
        }
    }
}
