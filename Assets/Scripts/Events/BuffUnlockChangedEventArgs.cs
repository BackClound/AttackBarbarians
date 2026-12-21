/// <summary>
/// Buff 解锁变更事件参数。
/// </summary>
/// <remarks>
/// 纯数据结构，无需挂载。由 <c>BuffUnlockService</c> 通过 <see cref="GameEvents.RaiseBuffUnlockChanged"/> 发布，
/// 订阅方为 Buff 解锁相关的 UI 面板。类型定义放在 <c>Events/</c> 下，是为了让事件门面（AB.Core）
/// 不必反向引用 <c>Meta/BuffUnlock</c>（AB.MetaGame）。
/// </remarks>
public sealed class BuffUnlockChangedEventArgs
{
    /// <summary>构造 <see cref="BuffUnlockChangedEventArgs"/>。</summary>
    /// <param name="skillType">目标技能；全局 Buff 时为 <see cref="SkillType.None"/>。</param>
    /// <param name="kind">Buff 类型。</param>
    /// <param name="tier">解锁后的层级。</param>
    public BuffUnlockChangedEventArgs(SkillType skillType, SkillBuffKind kind, int tier)
    {
        SkillType = skillType;
        Kind = kind;
        Tier = tier;
    }

    /// <summary>目标技能。</summary>
    public SkillType SkillType { get; }

    /// <summary>Buff 类型。</summary>
    public SkillBuffKind Kind { get; }

    /// <summary>解锁后的层级。</summary>
    public int Tier { get; }
}
