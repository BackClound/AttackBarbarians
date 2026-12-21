using System.Collections.Generic;

/// <summary>
/// 文件夹 → 程序集 → 最低迁移阶段的静态目录（供 Editor 工具生成 <c>.asmref</c>）。
/// </summary>
/// <remarks>
/// <para>程序集定义位于 <c>Assets/Scripts/_Assemblies/{Name}/{Name}.asmdef</c>。</para>
/// <para>详见 <c>docs/version_02/asmdef_migration.md</c>。</para>
/// </remarks>
public static class AssemblyMigrationCatalog
{
    /// <summary>运行时程序集定义根目录（相对 Assets）。</summary>
    public const string AssembliesRoot = "Assets/Scripts/_Assemblies";
    /// <summary>Editor 程序集定义根目录（相对 Assets）。</summary>
    public const string EditorAssembliesRoot = "Assets/Editor/_Assemblies";

    /// <summary>脚本目录与目标程序集、最低迁移阶段的绑定关系。</summary>
    public readonly struct FolderBinding
    {
        /// <summary>脚本目录路径（相对 Assets）。</summary>
        public readonly string Folder;
        /// <summary>目标程序集名称（如 AB.Core）。</summary>
        public readonly string AssemblyName;
        /// <summary>启用该绑定所需的最低迁移阶段。</summary>
        public readonly AssemblyMigrationPhase MinimumPhase;

        /// <summary>构造目录绑定项。</summary>
        /// <param name="folder">脚本目录。</param>
        /// <param name="assemblyName">程序集名。</param>
        /// <param name="minimumPhase">最低阶段。</param>
        public FolderBinding(string folder, string assemblyName, AssemblyMigrationPhase minimumPhase)
        {
            Folder = folder;
            AssemblyName = assemblyName;
            MinimumPhase = minimumPhase;
        }
    }

    /// <summary>阶段激活前需搬移的资源项（保持 GUID）。</summary>
    public readonly struct AssetMove
    {
        /// <summary>源路径（相对 Assets）。</summary>
        public readonly string Source;
        /// <summary>目标路径（相对 Assets）。</summary>
        public readonly string Destination;
        /// <summary>执行搬移所需的最低迁移阶段。</summary>
        public readonly AssemblyMigrationPhase RequiredPhase;

        /// <summary>构造资源搬移项。</summary>
        /// <param name="source">源路径。</param>
        /// <param name="destination">目标路径。</param>
        /// <param name="requiredPhase">所需阶段。</param>
        public AssetMove(string source, string destination, AssemblyMigrationPhase requiredPhase)
        {
            Source = source;
            Destination = destination;
            RequiredPhase = requiredPhase;
        }
    }

    /// <summary>全部目录绑定列表，供 Editor 工具生成 <c>.asmref</c>。</summary>
    public static IReadOnlyList<FolderBinding> FolderBindings { get; } = new[]
    {
        new FolderBinding("Assets/Scripts/Core/Singleton", "AB.Core", AssemblyMigrationPhase.CoreSingleton),
        new FolderBinding("Assets/Scripts/Contracts", "AB.Core", AssemblyMigrationPhase.CoreFoundation),
        new FolderBinding("Assets/Scripts/Core/L0", "AB.Core", AssemblyMigrationPhase.CoreFoundation),
        new FolderBinding("Assets/Scripts/Events", "AB.Config", AssemblyMigrationPhase.Config),
        new FolderBinding("Assets/Scripts/Pool", "AB.Core", AssemblyMigrationPhase.CoreFoundation),
        new FolderBinding("Assets/Scripts/Utils/DeviceInfo", "AB.Core", AssemblyMigrationPhase.CoreFoundation),

        new FolderBinding("Assets/Scripts/Config", "AB.Config", AssemblyMigrationPhase.Config),
        new FolderBinding("Assets/Scripts/Data", "AB.Config", AssemblyMigrationPhase.Config),
        new FolderBinding("Assets/Scripts/Stats", "AB.Config", AssemblyMigrationPhase.Config),

        new FolderBinding("Assets/Scripts/Player", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/Enemy", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/Damage", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/Projectile", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/Collision", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/AutoAttack", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/Common", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/Wall", "AB.Combat", AssemblyMigrationPhase.Combat),
        new FolderBinding("Assets/Scripts/Interface", "AB.Combat", AssemblyMigrationPhase.Combat),

        new FolderBinding("Assets/Scripts/SkillSystem", "AB.Skills", AssemblyMigrationPhase.Skills),

        new FolderBinding("Assets/Scripts/Wave", "AB.Gameplay", AssemblyMigrationPhase.Gameplay),
        new FolderBinding("Assets/Scripts/Boss", "AB.Gameplay", AssemblyMigrationPhase.Gameplay),
        new FolderBinding("Assets/Scripts/SpecialEnemy", "AB.Gameplay", AssemblyMigrationPhase.Gameplay),
        new FolderBinding("Assets/Scripts/Map", "AB.Gameplay", AssemblyMigrationPhase.Gameplay),
        new FolderBinding("Assets/Scripts/Upgrade", "AB.Gameplay", AssemblyMigrationPhase.Gameplay),
        new FolderBinding("Assets/Scripts/Elite", "AB.Gameplay", AssemblyMigrationPhase.Gameplay),
        new FolderBinding("Assets/Scripts/Content", "AB.Gameplay", AssemblyMigrationPhase.Gameplay),

        new FolderBinding("Assets/Scripts/Save", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/Talent", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/Equipment", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/Shop", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/Economy", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/Achievement", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/DailyReward", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        // 2026-12-21 补：这三处原先没有任何绑定，会永远留在 Assembly-CSharp 里被上层引用不到。
        new FolderBinding("Assets/Scripts/Ads", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/Meta", "AB.MetaGame", AssemblyMigrationPhase.Meta),
        new FolderBinding("Assets/Scripts/UpgradeCard", "AB.MetaGame", AssemblyMigrationPhase.Meta),

        new FolderBinding("Assets/Scripts/UI", "AB.Presentation", AssemblyMigrationPhase.Presentation),
        new FolderBinding("Assets/Scripts/Audio", "AB.Presentation", AssemblyMigrationPhase.Presentation),
        new FolderBinding("Assets/Scripts/Performance", "AB.Presentation", AssemblyMigrationPhase.Presentation),
        new FolderBinding("Assets/Scripts/ObjectVFX", "AB.Presentation", AssemblyMigrationPhase.Presentation),

        new FolderBinding("Assets/Scripts/Core/App", "AB.App", AssemblyMigrationPhase.App),
        // Core 根目录剩下的都是 bootstrap / playtest 胶水（L0 与 Singleton 由上面更深的绑定接管）。
        new FolderBinding("Assets/Scripts/Core", "AB.App", AssemblyMigrationPhase.App),
        new FolderBinding("Assets/Scripts/Managers", "AB.App", AssemblyMigrationPhase.App),
        new FolderBinding("Assets/Scripts/Utils", "AB.App", AssemblyMigrationPhase.App),

        new FolderBinding("Assets/Editor/Config", "AB.Editor", AssemblyMigrationPhase.Editor),
        // Editor/AssemblyMigration 与 Assets/Editor 根目录脚本刻意不绑定：迁移工具必须留在
        // Assembly-CSharp-Editor 里，否则它自己会成为被迁移程序集的依赖。
        new FolderBinding("Assets/Editor/Playtest", "AB.Editor", AssemblyMigrationPhase.Editor),
        new FolderBinding("Assets/Editor/Save", "AB.Editor", AssemblyMigrationPhase.Editor),
        new FolderBinding("Assets/Editor/Vfx", "AB.Editor", AssemblyMigrationPhase.Editor),
    };

    /// <summary>
    /// 阶段激活前由 Editor 搬移的资源（保持 GUID）。
    /// </summary>
    /// <remarks>
    /// 2026-12-21：原表中的 15 项搬移已全部直接落进仓库（连同 <c>.cs.meta</c> 一起 <c>git mv</c>，GUID 未变），
    /// 另外 104 个纯词汇文件（枚举 / 结构体 / <c>*EventArgs</c> / 配置 SO）也已下沉到
    /// <c>Contracts/</c>、<c>Events/</c>、<c>Config/Data/</c>。因此这里清空：
    /// Editor 工具现在只负责生成 / 撤销 <c>.asmref</c>，不再搬资源。
    /// 剩余的分层违规见 <c>docs/version_02/asmdef_migration.md</c> 的"实测状态"一节，那些需要改代码而不是搬文件。
    /// </remarks>
    public static IReadOnlyList<AssetMove> AssetMoves { get; } = new AssetMove[0];

    /// <summary>获取指定程序集的 <c>.asmdef</c> 文件路径。</summary>
    /// <param name="assemblyName">程序集名称。</param>
    /// <returns>相对项目根的路径。</returns>
    public static string GetAsmdefPath(string assemblyName)
    {
        if (assemblyName == "AB.Editor")
        {
            return $"{EditorAssembliesRoot}/{assemblyName}/{assemblyName}.asmdef";
        }

        return $"{AssembliesRoot}/{assemblyName}/{assemblyName}.asmdef";
    }

    /// <summary>枚举不超过指定阶段应激活的全部目录绑定。</summary>
    /// <param name="phase">目标迁移阶段。</param>
    /// <returns>符合条件的绑定项。</returns>
    public static IEnumerable<FolderBinding> GetBindingsUpTo(AssemblyMigrationPhase phase)
    {
        for (int i = 0; i < FolderBindings.Count; i++)
        {
            FolderBinding binding = FolderBindings[i];
            if (binding.MinimumPhase <= phase && binding.MinimumPhase > AssemblyMigrationPhase.None)
            {
                yield return binding;
            }
        }
    }

    /// <summary>枚举不超过指定阶段应执行的全部资源搬移。</summary>
    /// <param name="phase">目标迁移阶段。</param>
    /// <returns>符合条件的搬移项。</returns>
    public static IEnumerable<AssetMove> GetMovesUpTo(AssemblyMigrationPhase phase)
    {
        for (int i = 0; i < AssetMoves.Count; i++)
        {
            AssetMove move = AssetMoves[i];
            if (move.RequiredPhase <= phase)
            {
                yield return move;
            }
        }
    }
}
