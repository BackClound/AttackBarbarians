#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor 侧把枚举成员写进 <see cref="SerializedProperty"/> 的共用工具。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>否（static 工具类，仅供 <c>Assets/Editor/</c> 下的 builder / bootstrap 菜单调用）。</para>
/// <para><b>为什么需要它：</b><c>SerializedProperty.enumValueIndex</c> 取的是<b>声明序号</b>，不是底层数值。
/// 于是 <c>property.enumValueIndex = (int)SomeEnum.Member</c> 这种写法只在「枚举从 0 连续」时成立；
/// <see cref="StatType"/> 这类带显式数值的枚举会写成<b>另一个成员</b>
/// （<c>(int)StatType.Damage = 10</c> 落在声明序号 10 的 <c>LightningDamage</c> 上），
/// 且<b>不报错、Inspector 看着也像对的</b>——docs/TODO.md 缺陷 11 / 16 记的就是这一类静默错值。</para>
/// <para><b>定位顺序：</b>① 与 <c>enumDisplayNames</c> 精确同名；② 托管声明序号 + 去空格同名校验；
/// ③ 都不成立就 <c>LogError</c> 并返回 false，由调用方决定硬失败，<b>绝不回落到 <c>(int)value</c></b>。</para>
/// <para><b>现例出处：</b>算法照 <c>Assets/Editor/Config/UpgradeCardConfigBootstrapMenu.cs</c> 的
/// <c>SetEnumByName</c>（缺陷 16 的修法，2026-12-29 第七轮定性：按人性化名字 <c>IndexOf</c> 会成批漏掉多词成员，
/// 如 <c>MaxHp</c> → <c>"Max Hp"</c>）。那份是 private、只服务升级卡 bootstrap，
/// 本类是它的通用版本；把旧那一份收敛过来属独立一笔，见 docs/TODO.md 缺陷 11。</para>
/// </remarks>
public static class SerializedEnumPropertyWriter
{
    /// <summary>
    /// 按成员身份把枚举写进序列化字段。
    /// </summary>
    /// <param name="property">目标枚举序列化字段（数组元素里的枚举字段同样适用）。</param>
    /// <param name="value">期望写入的枚举成员。</param>
    /// <param name="context">日志上下文，一般是「资产名 + 字段名」，失败时要能一眼定位到是哪个资产。</param>
    /// <returns>写入成功返回 <c>true</c>；定位不到成员返回 <c>false</c> 且已 <c>LogError</c>，字段保持原值。</returns>
    public static bool Set(SerializedProperty property, Enum value, string context)
    {
        if (property == null || value == null)
        {
            Debug.LogError($"[EnumPropertyWriter] {context ?? property?.ToString() ?? "<null>"}：属性或枚举值为空，未写入。");
            return false;
        }

        string[] displayNames = property.enumDisplayNames;
        string[] managedNames = Enum.GetNames(value.GetType());
        string memberName = value.ToString();

        int index = Array.IndexOf(displayNames, memberName);
        if (index < 0)
        {
            int managedIndex = Array.IndexOf(managedNames, memberName);
            if (managedIndex >= 0 && managedIndex < displayNames.Length &&
                string.Equals(Normalize(displayNames[managedIndex]), Normalize(memberName), StringComparison.OrdinalIgnoreCase))
            {
                index = managedIndex;
            }
        }

        if (index < 0 || index >= displayNames.Length)
        {
            Debug.LogError(
                $"[EnumPropertyWriter] {context}：在序列化清单里定位不到枚举成员 {value.GetType().Name}.{memberName}，" +
                $"字段未写入（不回落到 (int)value，否则会把别的成员写进去）。" +
                $"原生 [{string.Join(", ", displayNames)}] / 托管 [{string.Join(", ", managedNames)}]");
            return false;
        }

        property.enumValueIndex = index;

        // 回读一次：enumValueIndex 的 setter 遇到越界或名字对不上时可能悄悄落在别的成员上，
        // 只信 setter 的返回（它没有返回）等于把静默错值留给运行时。
        if (property.enumValueIndex != index)
        {
            Debug.LogError(
                $"[EnumPropertyWriter] {context}：写入 {value} 后回读序号为 {property.enumValueIndex}，期望 {index}。" +
                "该资产需人工修正，或重启编辑器后重跑本菜单。");
            return false;
        }

        return true;
    }

    /// <summary>
    /// <see cref="Set"/> 的硬失败版本：定位不到时抛异常，供「写错就是半成品、不该继续跑」的 bootstrap 使用。
    /// </summary>
    /// <param name="property">目标枚举序列化字段。</param>
    /// <param name="value">期望写入的枚举成员。</param>
    /// <param name="context">日志上下文。</param>
    public static void SetOrThrow(SerializedProperty property, Enum value, string context)
    {
        if (!Set(property, value, context))
        {
            throw new InvalidOperationException($"[EnumPropertyWriter] {context}：枚举字段写入失败，流程中止。");
        }
    }

    /// <summary>去掉空格，便于把 Inspector 的人性化名字（<c>"Max Hp"</c>）与成员名（<c>"MaxHp"</c>）对起来。</summary>
    /// <param name="name">原始名字。</param>
    /// <returns>去掉所有空格后的名字。</returns>
    private static string Normalize(string name) => name == null ? string.Empty : name.Replace(" ", string.Empty);
}
#endif
