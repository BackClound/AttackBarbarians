# AttackBarbarians · AI 协作规范

> 给在这个仓库上干活的 AI agent。
> 分工：架构 / 代码风格以 [.cursor/rules/](.cursor/rules/) 为准，本文件不重抄；这里只写**开工前的取材顺序、这台机器的硬约束、沟通与提交的口径**。两边都有道理时，环境类事实以本文件为准。

---

## 1. 沟通口径

- 中文，结论先行，答完就停。5 行能说清就别写 20 行，分点只在条目真并列时用。
- 明确区分三种话：**已验证**（跑过命令 / grep 到过）、**推断**（按代码读出来的）、**做不到的**（需 GUI 手操 / Play 模式，命令行给不出）。不要混在一句里。
- 带路径或行号的引用，写之前先自己 grep 复核。本仓出现过 AI 整份编造文件名与行号。
- 不确定就写「未确认 + 怎么才能确认」，别用流畅的句子盖住空白。

## 2. 开工前取材顺序

1. [docs/TODO.md](docs/TODO.md) — 执行层待办与「已知缺陷」，比 SDD 新。
2. 命中模块的 `docs/sdd/SDD-XX-*.md`（编号表见 [docs/sdd/README.md](docs/sdd/README.md)）。
3. `.cursor/rules/` 的 `project_rules.md`、`architecture_rules.md`、`csharp_standards.md`、`game_rules.md`；UI 脚本再按 `ui_prompt_preload.mdc` 读 `docs/version_02/` 那 4 份 prompt。
4. 涉及场景挂载：`core_framework_setup.md` + `docs/version_02/core_framework_scene_setup.md`。
5. 只动当前模块，不顺手重构别的模块。

注：`project_rules.md`、`architecture_rules.md`、`work_flow.md` 没有 frontmatter，编辑器不会自动注入，需要主动读。

## 3. 这台机器的硬约束（最容易踩）

- **装了 Unity 6000.3.6f1**：`E:/Tools/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe`，`Library/` 也在（`Library/EditorInstance.json` 记着 exe 路径与 pid）。
  - ⇒ **编译期结论现在能自己拿到**（§5 的 rsp 重放）；但**开场景、跑 Play、点菜单仍需人在 GUI 里操作**，所以场景接线的交付形态不变。
  - 编辑器很可能正开着这个项目。**别用 `-batchmode -executeMethod` 二次打开同一项目抢锁**，也别让任何命令往 `Library/Bee/artifacts/` 里写产物。
  - 报错路径指向 `Library/PackageCache/**` 时，先翻 `%LOCALAPPDATA%/Unity/Editor/Editor.log` 再动手：包解析赶上网络抖动（`upm.log` 里 `packages.unity.com` ECONNRESET，包会在会话中途补下载）时，第一轮增量编译会成片报 `CS0538` / `CS0246` / `CS0234`，其中 `CS0538` 只是 `CS0246` 的连带噪音；后面出现 `Tundra build success` 就说明是残留。2026-12-28 白追过一次。
- `Assets/Scenes/*.unity` 与 `Assets/Resources/Config/**` 是 `Assets/Editor/` 下 builder 生成后提交的（菜单前缀 `Attack Barbarians/`，按 UI / Scene / Config / Shop / Meta / Upgrade Card 等分类，条目散在 `Assets/Editor/` 各文件里）。
- ⇒ **严禁手改 `.unity` / `.prefab` 的 YAML**。场景接线类需求的交付形态是：builder 代码 + 菜单路径 + 验收步骤，由用户跑一次菜单后再提交场景资产。别承诺「场景已改好」。
- 危险菜单：
  - `UI → Create MainScene` 全量重建，会覆盖商城页 / 科技页的既有增量。
  - `Shop → Create Default Shop Assets` 会把宝箱 `rewardAmount` 无条件写成金币/钻石数额。Fix-3（2026-12-24）已把抽卡次数拆进 `ShopItemSO.drawCount`，重跑不再多发卡；但该菜单**不写** `rewardConfigId`，补奖池引用得跑 `Upgrade Card → Create All Upgrade Cards & Reward Pools`。
- builder 三条规约：
  - 组件挂在**常驻激活的宿主节点**，显隐交给序列化的 `root` 子节点（多个 Presenter 的 `Awake` 里调 `Hide()`，挂默认隐藏节点会导致首次不弹窗且 `OnEnable` 订阅永不发生）。
  - 同名节点先 `DestroyImmediate` 再建，保证重跑幂等。
  - 序列化字段逐个 `FindProperty` 写全 — 漏一个就是运行时 `{fileID: 0}`，调用点全走 `?.` 时**静默空转、不报错**。

## 4. 代码约定（要点，细节看 rules）

- 分层单向依赖 L0→L5。程序集定义 `Assets/Scripts/_Assemblies/AB.*/`（8 个）+ `Assets/Editor/_Assemblies/AB.Editor/`、以及 48 个同级 `AttackBarbarians.asmref`：**文件都在，但当前全部没生效** — asmref 的 `"reference"` 填的是 32 位 guid，Unity 6 要的是程序集名（对照 `Library/PackageCache/com.unity.burst@*/Runtime/Editor/Unity.Burst.ForEditor.asmref` 的 `"reference": "Unity.Burst"`），于是编辑器打 `Assembly reference ... has no target assembly definition`，8 个 `AB.*` 全部 `will not be compiled, because it has no scripts associated with it`。代码实际落在 `Assembly-CSharp` / `Assembly-CSharp-Editor`（2026-12-28 验证：`Library/ScriptAssemblies/` 下无 `AB.*.dll`；`Assembly-CSharp.rsp` 列了 410 个源文件）。
  - 所以当前**别指望程序集边界帮你抓反向依赖**，L0→L5 的单向靠 grep 自查。guid 是不是当年团结引擎留下的：未确认。真要修是独立一笔：asmref 一旦生效，各 `AB.*` 得自己声明 TMP / URP / spine 等引用，会一次性冒出一批 `CS0246`。
- UI 是 Presenter：只刷显示 + 红点 + 按钮回调；业务逻辑在服务 / Manager；跨模块走 `GameEvents`（[Assets/Scripts/Events/GameEvents.cs](Assets/Scripts/Events/GameEvents.cs)），禁止反向引用高层 Manager。
- 平衡数值进 ScriptableObject，不进逻辑代码；高频生成的对象走 `PoolManager`。
- 新增 `.cs` 不手造 `.meta`。
- 中文文本用 `UiChineseTmpFontBuilder.CreateOrLoadChineseFontAsset()`，不要裸 new 字体。

## 5. 交付前自证

- 首选：全量语义校验 — 用编辑器自带的 csc + Bee 生成的 rsp 重放一次 Unity 自己的编译（Git Bash，在仓库根目录跑；`<dag>` 用 `ls Library/Bee/artifacts` 取，当前是 `1900b0aE.dag`）：

  ```
  P=$(cygpath -m "$TEMP")/ab_check && mkdir -p "$P"
  sed -e 's#-out:"Library/Bee/artifacts/<dag>/Assembly-CSharp.dll"#-out:"'"$P"'/Assembly-CSharp.dll"#' \
      -e 's#-refout:"Library/Bee/artifacts/<dag>/Assembly-CSharp.ref.dll"#-refout:"'"$P"'/Assembly-CSharp.ref.dll"#' \
      "Library/Bee/artifacts/<dag>/Assembly-CSharp.rsp" > "$P/ac.rsp"
  "E:/Tools/Unity/Hub/Editor/6000.3.6f1/Editor/Data/NetCoreRuntime/dotnet.exe" exec \
    "E:/Tools/Unity/Hub/Editor/6000.3.6f1/Editor/Data/DotNetSdkRoslyn/csc.dll" "@$P/ac.rsp"
  ```

  - 判据：输出里没有 `error CS` 行。builder / editor 代码换 `Assembly-CSharp-Editor.rsp`，其余 asmdef 程序集同理换同名 rsp。
  - `-out` / `-refout` 必须重定向到 temp，否则覆盖正在跑的编辑器的产物。
  - rsp 里的源文件清单是**上次编译的快照**：新增或删除 `.cs` 后，先在编辑器里触发一次编译（改存任意脚本），或手工往 `$P/ac.rsp` 里补那一行文件路径。手工补有两个坑，2026-12-31 因为这两个坑**假通过过一次**（文件压根没进编译，输出却是 0 error）：
    - Bee 生成的 rsp **末行没有换行符**，`echo '...' >>` 会把新行粘到最后一行 `-additionalfile:"…UnityAdditionalFile.txt"` 后面变成一个畸形参数。补行一律用 `printf '\n"%s"\n' <path> >>`。
    - 编辑器只要编译过一次 —— **哪怕失败** —— 就已经把新文件写进 rsp 了，再补会得 `warning CS2002: Source file ... specified multiple times`。先 `grep -q` 确认不在，缺了才补。
  - **判据必须加阳性对照**：先 `rm -f "$P/Assembly-CSharp.dll"`，编完 `grep -ac '<新类型名>' "$P/Assembly-CSharp.dll"` 要 ≥1。单看 `error CS` 计数为 0 不能证明你要验的那个文件真被编进去了。
  - 只想确认某个枚举成员叫什么（`LightRenderMode` 那类）时，可以不走全量：拿同一份 rsp 剥掉源文件行（`grep -v -e '\.cs"$' -e '^-additionalfile'`）+ 只挂一个把候选名逐个赋值的 Probe.cs，一次编译把所有 `CS0117` 打出来。2026-12-31 用它确认 Unity 6 的 `LightRenderMode` 只有 `Auto` 可引用，`Realtime` / `Mixed` / `Baked` / `ForceRealtime` 全是 `CS0117`。
  - **改了运行时 API 之后再去验 Editor 代码**：`Assembly-CSharp-Editor.rsp` 里的 `-r:"Library/Bee/artifacts/<dag>/Assembly-CSharp.ref.dll"` 同样是编辑器上次编译的快照，新加的成员会被判成 `CS1061` 假错。先按上面把运行时程序集编到 `$P`，再 sed 把那条 `-r:` 换成 `$P/Assembly-CSharp.ref.dll` 重跑 Editor 侧。（2026-12-29 实测踩过一次。）
  - 能抓到：引擎 / TMP / URP 的枚举成员名、方法签名、重载歧义 —— 就是旧法漏掉的 `TextAlignmentOptions.MiddleLeft` 那类 `CS0117`（正确名 `MidlineLeft`，2026-12-23 被 Unity 打出来过）。2026-12-28 实测：Assembly-CSharp（410 源）与 Assembly-CSharp-Editor 各编一次，0 error。
  - 抓不到：`FindProperty("...")` 里的字段名字符串、`enumValueIndex = (int)value` 的连续性、以及任何运行时行为 —— 仍走下面几条 + 交给人跑 Play 模式。
- 兜底（没有 `Library/Bee`，或编辑器版本 / dag 对不上时）：纯语法校验，Roslyn 单编文件。只剩 `CS0246` / `CS0518`（引用缺失，预期）算通过；出现任何 `CS1xxx` 是语法错。**它只保证语法**，`SomeEnum.Member` 对不对一概查不出。

  ```
  dotnet "C:/Program Files/dotnet/sdk/10.0.405/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -target:library -define:UNITY_EDITOR <files>
  ```

- 所以：**所有 Unity / TMP 枚举值、方法签名必须先 grep 仓库现例照抄**，不要凭记忆写（首选校验能兜住一部分，但 rsp 过期时它会一起漏）。可 sweep：把新文件里的 `X.Y` 成员引用逐个 grep 全仓，凡是全仓独一份的就是可疑点。
- 同理确认序列化字段名与目标组件的 `[SerializeField]` 字段逐字一致、枚举是否从 0 连续（`enumValueIndex = (int)value` 只在连续时成立）。
- 运行时结论给不出就写「需 Play 模式验证」，并把验证步骤写成可点清单（进哪个页面、点哪个按钮、期望哪条状态文案）。

## 6. Git 口径

- 不主动 `add` / `commit` / `push`，等他明确点名。
- commit message：**一行中文主题 + 最多两三行正文**（动机、还要跑哪个菜单、有无遗留）。例：

  ```
  升级卡 Fix-1 场景接线：新增 MetaRewardPageBuilder 生成并绑定两个面板

  面板类已存在但未进场景，调用点走 ?. 静默空转。
  需在 Unity 跑 Attack Barbarians → UI → Build Meta Reward Page And Card Popup In MainScene。
  ```

  设计权衡、挖到的旁支缺陷写进 `docs/`，不写进 commit。
- 一次提交对应一个可独立回滚的改动；代码 + `docs/` 混提没问题。

## 7. 文档落笔

- 结论进文档，不留在对话里：执行层待办 → `docs/TODO.md`；模块实现状态 → `docs/sdd/`；方案 / 调研 → `docs/`（`work_plan_2.0.md`、`竞品分析_*.md`、`spike_*.md`、`docs/superpowers/specs/YYYY-MM-DD-*-design.md`）。
- 改 `docs/TODO.md` 要更新「最后更新」日期；区分**代码已落地**与**资产待跑菜单**两种状态；已做完但没勾的项补勾，别重复列。
- 事实描述要么带可 grep 的路径（必要时行号），要么标「未确认」。

## 8. 交付模板

每次改动收尾时按这四行报：

1. **改了什么** — 文件清单，一句话动机。
2. **你要做什么** — 需要跑的菜单 / 需要看的场景，没有就写「无」。
3. **怎么算通过** — 可验证的判据。
4. **没做的** — 本轮故意留下的。
5. **commit message** - 针对于该笔改动的提交信息
