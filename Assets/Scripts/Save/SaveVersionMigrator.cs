using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 存档版本迁移：将旧版 <see cref="SaveData"/> 升级到 <see cref="SaveConstants.CurrentVersion"/>。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>否。由 <see cref="SaveManager"/> 在加载后调用。</para>
/// </remarks>
public static class SaveVersionMigrator
{
    /// <summary>
    /// 将存档数据迁移到当前版本，补齐缺失字段与集合。
    /// </summary>
    /// <param name="data">待迁移的存档数据；为 null 时返回默认存档。</param>
    /// <returns>版本号已升级且集合已补齐的存档数据。</returns>
    public static SaveData Migrate(SaveData data)
    {
        if (data == null)
        {
            return SaveData.CreateDefault();
        }

        int version = data.version;
        if (version <= 0)
        {
            version = 0;
        }

        if (version > SaveConstants.CurrentVersion)
        {
            ReportNewerSaveVersion(version);
        }

        while (version < SaveConstants.CurrentVersion)
        {
            switch (version)
            {
                case 0:
                    MigrateV0ToV1(data);
                    version = 1;
                    break;
                case 1:
                    MigrateV1ToV2(data);
                    version = 2;
                    break;
                case 2:
                    MigrateV2ToV3(data);
                    version = 3;
                    break;
                case 3:
                    MigrateV3ToV4(data);
                    version = 4;
                    break;
                case 4:
                    MigrateV4ToV5(data);
                    version = 5;
                    break;
                default:
                    // 走到这里意味着有人把 SaveConstants.CurrentVersion 上调了，却没有挂上对应的 case ——
                    // 而「把常量 +1」正是开始下一版存档工作的正常第一步。
                    // 此时绝不能重置存档：那会让所有老玩家打开游戏的第一个动作就是清空自己的进度，
                    // 且唯一提示是一行真机上没人会看的日志。保留原样数据、跳出循环、硬报错。
                    ReportMissingStep(version);
                    EnsureCollections(data);
                    return data;
            }

            data.version = version;
        }

        EnsureCollections(data);
        return data;
    }

    /// <summary>
    /// 迁移链是否存在缺口（<c>CurrentVersion</c> 已上调但缺少对应 <c>case</c>）。
    /// </summary>
    /// <remarks>
    /// 置位后本次进程内的存档一律按原样保留、不做迁移。供启动自检与打包闸门读取，
    /// 目的不是优雅降级而是让「忘了挂 case」在第一次运行时就以 <c>LogError</c> 暴露。
    /// </remarks>
    public static bool IsMigrationChainBroken { get; private set; }

    /// <summary>最近一次检出缺口时存档所处的版本号。</summary>
    public static int BrokenChainAtVersion { get; private set; }

    /// <summary>清除缺口标记（仅在补齐迁移步骤后由测试或热重载流程调用）。</summary>
    public static void ClearMigrationChainBreak()
    {
        IsMigrationChainBroken = false;
        BrokenChainAtVersion = 0;
        HasReadNewerSave = false;
    }

    /// <summary>本次进程是否读到过版本号高于 <see cref="SaveConstants.CurrentVersion"/> 的存档（版本回滚事故）。</summary>
    public static bool HasReadNewerSave { get; private set; }

    /// <summary>上报「存档比本构建更新」：只警告一次。存档按原样保留、不降级回写。</summary>
    /// <param name="version">存档自带的版本号。</param>
    private static void ReportNewerSaveVersion(int version)
    {
        if (HasReadNewerSave)
        {
            return;
        }

        HasReadNewerSave = true;
        Debug.LogWarning(
            $"[SaveVersionMigrator] 存档版本 v{version} 高于本构建的 v{SaveConstants.CurrentVersion}（构建回滚或跨分支读写）。" +
            "存档按原样读取，不会降级回写；本构建新增的字段将保持默认值。");
    }

    /// <summary>上报迁移链缺口：只 <c>LogError</c> 一次，避免每次存档加载都刷屏。</summary>
    /// <param name="version">缺处理器的那个版本号。</param>
    private static void ReportMissingStep(int version)
    {
        BrokenChainAtVersion = version;
        if (IsMigrationChainBroken)
        {
            return;
        }

        IsMigrationChainBroken = true;
        Debug.LogError(
            $"[SaveVersionMigrator] 迁移链缺少 v{version} → v{version + 1} 的处理：" +
            $"SaveConstants.CurrentVersion={SaveConstants.CurrentVersion}，但 switch 里没有 case {version}。" +
            $"存档已按 v{version} 原样保留（未迁移、未重置）。请补上 MigrateV{version}ToV{version + 1} 并挂进 switch 后再发布。");
    }

    /// <summary>
    /// 版本 0 → 1：补齐 settings、statistics、runProgress 等基础嵌套对象。
    /// </summary>
    /// <param name="data">待迁移的存档数据。</param>
    private static void MigrateV0ToV1(SaveData data)
    {
        data.settings ??= SettingsData.CreateDefault();
        data.statistics ??= SaveStatisticsData.CreateDefault();
        data.runProgress ??= RunProgressData.CreateDefault();
        EnsureCollections(data);
    }

    /// <summary>
    /// 版本 1 → 2：规范化广告券、体力上限与自然恢复时间戳。
    /// </summary>
    /// <param name="data">待迁移的存档数据。</param>
    private static void MigrateV1ToV2(SaveData data)
    {
        if (data.adTickets < 0)
        {
            data.adTickets = 0;
        }

        if (data.maxEnergy <= 0)
        {
            data.maxEnergy = StaminaConstants.DefaultMaxStamina;
        }

        if (data.energy <= 0)
        {
            data.energy = data.maxEnergy;
        }

        if (data.lastEnergyRecoverUtcTicks <= 0)
        {
            data.lastEnergyRecoverUtcTicks = DateTime.UtcNow.Ticks;
        }

        EnsureCollections(data);
    }

    /// <summary>
    /// 版本 2 → 3：补齐升级卡库存、属性基础等级与会话结束时间戳。
    /// </summary>
    /// <param name="data">待迁移的存档数据。</param>
    private static void MigrateV2ToV3(SaveData data)
    {
        data.upgradeCardInventory ??= new List<ConfigIdIntPair>(4);
        data.attributeBaseLevels ??= new List<ConfigIdIntPair>(4);

        if (data.lastSessionEndUtcTicks <= 0)
        {
            data.lastSessionEndUtcTicks = DateTime.UtcNow.Ticks;
        }

        EnsureCollections(data);
    }

    /// <summary>
    /// 版本 3 → 4：补齐 Buff 解锁卡库存与技能 Buff 解锁路径进度。
    /// </summary>
    private static void MigrateV3ToV4(SaveData data)
    {
        data.buffUnlockCardInventory ??= new List<ConfigIdIntPair>(4);
        data.skillBuffUnlockProgress ??= new List<ConfigIdIntPair>(4);
        EnsureCollections(data);
    }

    /// <summary>
    /// 版本 4 → 5：补齐幸运抽奖保底计数。
    /// </summary>
    /// <remarks>
    /// JSON 里缺该字段时 <c>JsonUtility</c> 会留默认值 0，正好等于「还没攒保底」，无需回填；
    /// 这里只挡脏数据（负数会让 <c>pity + 1 >= threshold</c> 永远不成立，保底静默失效）。
    /// </remarks>
    /// <param name="data">待迁移的存档数据。</param>
    private static void MigrateV4ToV5(SaveData data)
    {
        if (data.gachaPityCounter < 0)
        {
            data.gachaPityCounter = 0;
        }

        EnsureCollections(data);
    }

    /// <summary>
    /// 确保所有 List 型字段与嵌套对象非 null，并修正默认音量。
    /// </summary>
    /// <param name="data">待补齐的存档数据。</param>
    private static void EnsureCollections(SaveData data)
    {
        data.settings ??= SettingsData.CreateDefault();
        data.statistics ??= SaveStatisticsData.CreateDefault();
        data.runProgress ??= RunProgressData.CreateDefault();
        data.permanentUpgrades ??= new List<ConfigIdIntPair>(4);
        data.talentLevels ??= new List<ConfigIdIntPair>(4);
        data.equipmentLevels ??= new List<ConfigIdIntPair>(4);
        data.equippedItems ??= new List<EquipmentSlotSaveEntry>(4);
        data.skillLevels ??= new List<ConfigIdIntPair>(4);
        data.upgradeCardInventory ??= new List<ConfigIdIntPair>(4);
        data.buffUnlockCardInventory ??= new List<ConfigIdIntPair>(4);
        data.skillBuffUnlockProgress ??= new List<ConfigIdIntPair>(4);
        data.attributeBaseLevels ??= new List<ConfigIdIntPair>(4);
        data.runProgress.activeBuffs ??= new List<ConfigIdIntPair>(4);
        data.shopPurchaseCounts ??= new List<ConfigIdIntPair>(4);
        data.shopLastPurchaseUtcTicks ??= new List<ConfigIdLongPair>(4);
        data.achievementProgress ??= new List<ConfigIdIntPair>(4);
        data.achievementClaimed ??= new List<ConfigIdIntPair>(4);

        if (data.settings != null && data.settings.uiVolume <= 0f)
        {
            data.settings.uiVolume = Mathf.Clamp01(data.settings.sfxVolume > 0f ? data.settings.sfxVolume : 1f);
        }
    }
}
