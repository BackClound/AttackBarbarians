# 团结引擎(Tuanjie)→ Unity 6 迁移:元数据修复

> 最后更新:2026-12-18
> 范围:`.meta` 的 GUID、YAML 资产头、ProjectSettings,不含业务代码
> 工具:`Tools/TuanjieGuidDump.cs` + `Tools/fix_tuanjie_meta.py`

---

## 1. 报错与根因对照

| 控制台报错 | 根因 |
| --- | --- |
| `The .meta file ... does not have a valid GUID`(17 个文件) | 团结引擎(2022.3.62t8)把 `.meta` 里的 `guid` 写成 56 字符 base64(41 字节加密块),Unity 6 只认 32 位小写十六进制 |
| 场景/预制体上大量 `The referenced script ... is missing`、贴图丢引用 | 上一次转换(`f99ece3`)把这些 `.meta` 的 guid **随手换成了随机 hex**,而 `.unity`/`.prefab`/`.asset` 里的引用仍是原来的真实 guid,两边对不上 |
| `YAML Parsing error 'Parser Failure at line 1: Expected non empty YAML buffer'` | `Assets/_Recovery/0.unity` 被提交进了仓库。它是 Tuanjie 崩溃时的**二进制**自动存档(文件里能看到 `2022.3.62t8`),Unity 6 按 YAML 解析直接失败 |
| `Invalid .meta file at .../Assets/Scripts/_Assemblies/AB.meta` + `its asset 'Assets/Scripts/_Assemblies/AB' can't be found` | **是目录 `AB.Meta` 的名字本身在作祟**,不是有个叫 `AB.meta` 的文件:meta 扫描判断后缀时不分大小写,于是把这个**目录**当成 meta 文件去读,再把后缀剥掉得到资产名 `AB`,两头都对不上(已核实:git 全部历史里从来没有过名为 `AB.meta` 的文件,只有名为 `AB.Meta` 的 tree)。叠加的另一半事故是 `f99ece3` 把目录 meta `AB.Meta.meta` 误删了(同类的大小写不敏感),这条已经由脚本补回。**唯一有效的修法是把目录改名**,例如 `AB.MetaGame` |
| `%TAG !u! tag:yousandi.cn,2023:`(Assets 里 431 个 + ProjectSettings 里 9 个) | Tuanjie 的 YAML 命名空间。Unity 6 用 `tag:unity3d.com,2011:` 判定对象头,留着它属于不确定的兼容风险,应当改写 |
| `ArgumentException: 'Default' is not a valid subtarget for the Standalone build target` | 与元数据无关:脚本编译被以 `BuildTarget.Standalone` + 子目标 `Default(0)` 调用(常见于 `-batchmode -compileScripts` / `-buildTarget Standalone` 这类命令行,或 Tuanjie 留下的 `Library` 里记录了旧子目标)。Unity 6 已删除 32 位 Windows,x86_64 子目标必须是 1 |

### 关键事实:真实的十六进制 GUID 只存在于团结引擎里

已核实:

- 迁移前有 **745** 个 `.meta` 是 base64 形式(401 个 `.cs`、183 个 `.asset`、27 个 `.anim`、11 个 `.prefab`、9 个 `.controller`、9 个 `.asmdef`、8 个 `.psb` 等);
- 这 745 个文件在 **git 全部 100 个提交里都没有十六进制祖先**——它们是纯在 Tuanjie 里创建的;
- 两边不是随机对应:`ProjectSettings/EditorBuildSettings.asset` 记着 `Assets/Scenes/MainScene.unity` = `3b3cf06d0d32d4b56bf2e67fa3142d70`,`PoolConfig.asset` 里 `key: Enemy.Boss.WillOWisp` 指向 `58977a879399a426ca687143653e53e2`,而这两个 `.meta` 当时都是 base64。说明 Tuanjie 在**引用**里写真实 hex,只在 `.meta` 里写加密串。
- 用 4 组已知配对暴力验证过 base64 → hex 的所有常见可逆变换(16 字节窗口、字节序翻转、GUID 混端序、md5/sha1/sha256、逐字节/加法固定密钥、折叠)均不匹配,**离线无法反推**。

结论:想保住引用,**必须在 Tuanjie 里向 AssetDatabase 要一次对照表**;其余全部可以自动完成。

---

## 2. 操作步骤

> 2026-12-18 已在 `UnityBranch` 上执行完毕,实际数字见文末「本次执行结果」。

### A. 在 Tuanjie 侧导出对照表(一次性)

```bash
# 在 Unity 工程目录里,拉出一份"转换前"的代码
git worktree add ../AB-tuanjie f99ece3^
```

1. 用 **Tuanjie Hub** 打开 `../AB-tuanjie`,等导入完成(不要提交这份 worktree);
2. 把 `Tools/TuanjieGuidDump.cs` 拷到 `../AB-tuanjie/Assets/Editor/`;
3. 菜单 `Tools → Export GUID Table (Tuanjie)`;
4. 控制台必须出现两行 **`[GuidDump] PASS`**(MainScene、EnemyBoss_WillOWisp)。若出现 `FAIL`,说明这份工程已被改过,换一个更早的提交重来;
5. 把生成的 `../AB-tuanjie/GuidDump.tsv` 拷到 Unity 工程根目录(与 `Assets/` 同级)。

> 对照表里查不到 `Assets/Scripts/_Assemblies/AB.Meta` 这一项:**名字以 `.Meta` 结尾的目录,团结引擎的 AssetDatabase 同样会把它当成 meta 文件跳过**,所以导出不到。脚本只能给它新生成一个 guid——已确认全工程没有任何 YAML 引用目录资产的 guid,这么做是安全的。这也再次印证:这个目录名必须改。

### B. 在 Unity 工程里修复

```bash
python Tools/fix_tuanjie_meta.py --base f99ece3^            # 先看试运行报告
python Tools/fix_tuanjie_meta.py --base f99ece3^ --apply    # 确认后写入
rm -rf ../AB-tuanjie   # 或 git worktree remove ../AB-tuanjie
```

脚本依次做六件事(细节见 `python Tools/fix_tuanjie_meta.py --help`):

1. 从 `f99ece3^` 恢复被截断的 443 个 `.meta` 正文(上次转换只留下 `fileFormatVersion` + `guid` 两行,幸好都是 `.cs`,导入器是默认值,不影响表现);
2. 用 `GuidDump.tsv` 把 guid 写回真实值;`.meta` 已是合法 hex 但和对照表不一致时默认不动,只打警告(需要强推加 `--trust-dump`);
3. 把 YAML 里可能残留的 base64 引用一并登记;
4. 全量替换引用:`.unity` / `.prefab` / `.asset` / `.mat` / `.controller` / `.anim` 等,保证 `.meta` 与引用两边同步;
5. 补齐缺失的目录 meta(含 `Assets/Scripts/_Assemblies/AB.Meta.meta`),并把 `%TAG !u! tag:yousandi.cn,2023:` 改写为 `tag:unity3d.com,2011:`;
6. 输出复核结果:非法 guid、重复 guid、解析不到的引用数、仍带 yousandi 标签的文件数。

手工收尾:**目录改名**(两台工作区都要一致,直接在仓库里改一次、另一端 pull 即可)

```bash
# 先确认没有真的名为 AB.meta 的文件(macOS/Windows 的盘都不分大小写,查出来通常只有目录)
find Assets/Scripts/_Assemblies -maxdepth 1 -iname "AB.meta" -type f     # 有输出才删:rm <它>
```

这条命令是根治上面那条报错的唯一办法。凡是名字以 `.meta` 结尾的目录,都会被按后缀判断的工具(包括 Unity 自己的 meta 扫描)误认成 meta 文件,这次的两条报错就是这么来的。改名只动**目录名**,`AB.Meta.asmdef` 文件名和它里面的 `"name": "AB.Meta"` 都不动——`AB.App`、`AB.Editor` 以及 `AssemblyMigrationCatalog.cs` 里的 `FolderBinding(..., "AB.Meta", ...)` 引用的都是**程序集名**,不是目录路径,所以一行代码都不用改;配套 meta 一起改名,目录 guid 保持不变。

建议在一次提交里完成:

```bash
cd Assets/Scripts/_Assemblies
git mv AB.Meta AB.MetaGame
git mv AB.Meta.meta AB.MetaGame.meta
```

> 目录 guid 全工程没有任何 YAML 引用,所以就算改名后 Unity 重新生成一个也无所谓;但按上面这样连 meta 一起改,连这一步都省了。

顺带处理仓库垃圾文件(**已随本次修复一并完成**):

```bash
git rm -r --cached "Assets/_Recovery" "Assets/_Recovery.meta" && rm -rf "Assets/_Recovery" "Assets/_Recovery.meta"
git rm --cached $(git ls-files | grep DS_Store) && find . -name .DS_Store -not -path "./.git/*" -delete
```

`.gitignore` 里已补:`.DS_Store` / `.DS_Store.meta`、`/[Aa]ssets/[Rr]ecovery/`、`/GuidDump.tsv`。

### C. 清缓存后用 Unity 6 打开

在 macOS 上删掉工程根的 `Library/`、`Temp/`、`Logs/`、`Obj/`(以及 `*.csproj`、`*.sln`)再打开工程——**subtarget 报错就靠这一步解决**:旧的 `Library` 是 Tuanjie 生成的,里面记录的 Standalone 子目标是已被 Unity 6 删除的 `Default`。若你习惯用命令行编译,把 `-buildTarget Standalone` 改成 `-buildTarget StandaloneWindows64`(或对应 `StandaloneOSX`),不要让它落在子目标 0 上。

打开后依次确认:

- Console 里没有 `does not have a valid GUID` / `Invalid .meta file` / `YAML Parsing error`;
- `python Tools/fix_tuanjie_meta.py --base f99ece3^` 试运行报告里「非法 guid 的 meta:0」「guid 重复:0 组」;
- MainScene / BattleScene 里没有 `The referenced script (Unknown) on this Behaviour is missing!`,Boss 预制体能正常实例化。

### D. 提交

一个提交只放迁移元数据,方便和代码改动分开回滚:

```bash
git add -A && git commit -m "migrate meta files and yaml tags from tuanjie to unity 6"
```

---

## 3. 如果拿不到 Tuanjie(退路)

跳过步骤 A 直接 `--apply`:脚本会给 17 个非法 guid 生成稳定新值、恢复正文、补目录 meta、改 TAG,但**引用仍然对不上**。按当前统计,项目里约有 1900+ 处 `m_Script` 引用指向已丢失的 guid,对应「缺脚本」的组件需要在 Inspector 里逐个重新挂;这条路只适合先救通编译,不适合交付。

**注意:不要删除 `.meta` 让 Unity 重建**——重建等于换一个随机 guid,所有引用会永久丢失,这正是上一次转换踩过的坑。

---

## 4. 回滚

改动全在一个提交里,`git revert <sha>` 或 `git checkout f99ece3 -- Assets ProjectSettings` 即可回到修复前;之后仍需重删 `Library/` 再打开。

---

## 5. 本次执行结果(2026-12-18,`python Tools/fix_tuanjie_meta.py --base 67d88b8 --apply`)

| 项目 | 数字 |
| --- | --- |
| 对照表条目 | 2754 条,与工程内 `.meta` 数量一一对应,两条自检 PASS |
| 恢复被截断的 meta 正文 | 443 个 |
| 改写 meta 的 guid | 744 个(0 个是新生成的,全部来自对照表) |
| 补齐目录 meta | 1 个:`Assets/Scripts/_Assemblies/AB.Meta.meta`(新 guid) |
| YAML 头改写 | Assets 431 个 + ProjectSettings 9 个 |
| 复核:非法 guid | **0** |
| 复核:guid 重复 | **0 组** |
| 复核:残留 yousandi 标签 | **0** |
| 复核:解析不到的十六进制引用 | 211 个 / 2470 处,与对照表交集为 **0**——全部是 UPM 包内的脚本与内置资源(`com.unity.ugui`、TextMeshPro、InputSystem、Spine、URP、Cinemachine 以及 `0000…e000…` 这类 Unity 合成 guid),要等 `Library` 建好后才会被解析,不属于工程资产断链 |

改动规模:1226 个文件被修改(绝大多数只动 1 行)、173 个文件删除(`_Recovery` 二进制存档 + 170 个 `.DS_Store`)、1 个新目录 meta。
