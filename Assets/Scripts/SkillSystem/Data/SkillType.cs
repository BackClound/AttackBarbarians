using System;
using System.Collections.Generic;

/// <summary>
/// 技能类型枚举，与 <see cref="SkillDataSO"/>、<see cref="SkillBuffProfile"/> 目标技能对应。
/// 保留 0=Shoot 以兼容既有 <c>SkillData_Shoot.asset</c> 序列化。
/// </summary>
/// <remarks>
/// 新增成员后，所有「遍历全部技能」的循环会自动覆盖到 —— 前提是它们使用
/// <see cref="SkillTypes.All"/> 而不是硬编码枚举末值。存量硬编码已于本轮全部替换。
/// </remarks>
public enum SkillType
{
    /// <summary>射击：直线投射物，单/多弹道。</summary>
    Shoot = 0,
    /// <summary>火雨：随机区域多 Tick 伤害。</summary>
    FireRain = 1,
    /// <summary>冰霜：扇形投射物，穿透并冰冻。</summary>
    Ice = 2,
    /// <summary>闪电：链式命中，可选麻痹与末端爆炸。</summary>
    Lightning = 3,
    /// <summary>落雷：随机落点 AoE，可选持续区域。</summary>
    Thunder = 4,
    /// <summary>水浪：方向波，减速敌人。</summary>
    WaterWave = 5,
    /// <summary>恢复：被动回血与定时治疗 Buff。</summary>
    Heal = 6,
    /// <summary>无效/占位类型。不得出现在 <see cref="SkillTypes.All"/> 中。</summary>
    None = 99,
}

/// <summary>
/// <see cref="SkillType"/> 的集中注册表：全项目遍历「全部可用技能」的唯一权威来源。
/// </summary>
/// <remarks>
/// 存在的理由是一条具体的静默缺口：原先 <c>SkillManager.RegisterEffectTypes</c>、
/// <c>MetaSkillBuffProgressResolver.CountMetaUnlockedSkills</c>、<c>UpgradeRunPoolRules</c>
/// 三处各写了一份 <c>for (t = 0; t &lt;= (int)SkillType.Heal; t++)</c>。
/// 新增技能时漏改其中任意一处，后果是：这个技能存在、有配置、已解锁、能施放，
/// 但在那个系统的池子里永远不出现 —— 无报错、无日志。
/// 列表由枚举反射推导而非手抄，因此「忘记注册」在机制上不可能发生。
/// </remarks>
public static class SkillTypes
{
    private static readonly SkillType[] AllCache = BuildAll();

    /// <summary>全部可用技能类型（排除 <see cref="SkillType.None"/>），按枚举底层数值升序。</summary>
    public static SkillType[] All => AllCache;

    /// <summary>可用技能数量。</summary>
    public static int Count => AllCache.Length;

    /// <summary>由枚举成员推导技能列表，按枚举值升序，排除占位成员。</summary>
    private static SkillType[] BuildAll()
    {
        SkillType[] values = (SkillType[])Enum.GetValues(typeof(SkillType));
        Array.Sort(values);

        List<SkillType> usable = new List<SkillType>(values.Length);
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] != SkillType.None && !Contains(usable, values[i]))
            {
                usable.Add(values[i]);
            }
        }

        return usable.ToArray();
    }

    /// <summary>去重：枚举允许别名成员（同值不同名），需避免重复计入。</summary>
    private static bool Contains(List<SkillType> list, SkillType value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == value)
            {
                return true;
            }
        }

        return false;
    }
}
