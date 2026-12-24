# AttackBarbarians · AI 协作规范

> 给在这个仓库上干活的 AI agent。
> 分工：架构 / 代码风格以 [.cursor/rules/](.cursor/rules/) 为准，本文件不重抄；这里只写**开工前的取材顺序、这台机器的硬约束、沟通与提交的口径**。两边都有道理时，环境类事实以本文件为准。

---

## 1. 沟通口径

- 中文，结论先行，答完就停。5 行能说清就别写 20 行，分点只在条目真并列时用。
- 明确区分三种话：**已验证**（跑过命令 / grep 到过）、**推断**（按代码读出来的）、**做不到的**（本机无引擎所以未运行）。不要混在一句里。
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

- **本机没装 Unity / 团结引擎，也没有 `Library/`** → 不能开场景、不能编译验证、不能跑 Play 模式。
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

- 分层单向依赖 L0→L5；程序集定义在 `Assets/Scripts/_Assemblies/AB.*/`（8 个）+ `Assets/Editor/_Assemblies/AB.Editor/`，各代码目录靠同级 `AttackBarbarians.asmref` 挂进去（共 48 个）。代码已不在 `Assembly-CSharp` 里，改完记得确认新文件落在哪套程序集的引用范围内。
- UI 是 Presenter：只刷显示 + 红点 + 按钮回调；业务逻辑在服务 / Manager；跨模块走 `GameEvents`（[Assets/Scripts/Events/GameEvents.cs](Assets/Scripts/Events/GameEvents.cs)），禁止反向引用高层 Manager。
- 平衡数值进 ScriptableObject，不进逻辑代码；高频生成的对象走 `PoolManager`。
- 新增 `.cs` 不手造 `.meta`。
- 中文文本用 `UiChineseTmpFontBuilder.CreateOrLoadChineseFontAsset()`，不要裸 new 字体。

## 5. 交付前自证

- 唯一能跑的校验（Roslyn 纯语法，无 Unity 时）：

  ```
  dotnet "C:/Program Files/dotnet/sdk/10.0.405/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -target:library -define:UNITY_EDITOR <files>
  ```

  只剩 `CS0246` / `CS0518`（引用缺失，预期）算通过；出现任何 `CS1xxx` 是语法错。
  **注意这条只保证语法**：因为不引 TMP / UnityEngine.dll，`SomeEnum.Member` 的成员名对不对它一律查不出（2026-12-23 就在 `TextAlignmentOptions.MiddleLeft` 上被 Unity 打出 `CS0117`，正确名是 `MidlineLeft`）。
- 所以：**所有 Unity / TMP 枚举值、方法签名必须先 grep 仓库现例照抄**，不要凭记忆写。可 sweep：把新文件里的 `X.Y` 成员引用逐个 grep 全仓，凡是全仓独一份的就是可疑点。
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
