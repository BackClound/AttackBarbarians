# SPIKE：微信/抖音小游戏导出可行性验证

> **这是一次性验证（spike），不是开发任务。** 产出只有一个答案：小游戏这条发行路径成不成立。
> 结论拿完就删或归档，**里面写的任何代码/改动都不要往主线合**。
> 日期：2026-12-22 ｜ 时间盒：**3.5 小时，硬停**。超时就带着"卡在哪一步"回来，那也是有价值的结论。

---

## 0. 这个 spike 要回答什么

现在项目是 **Unity 6000.3.6f1 国际版**（`ProjectSettings/ProjectVersion.txt`），而发行路径选的是**微信/抖音小游戏 + IAA**。
这两件事是否兼容，我在这台机器上验证不了（国内开发者站点全部连不通）。所以：

| 结果 | Plan 2.0 怎么写 |
|---|---|
| **能出包且能跑** | 前期阶段 = 玩法内容 + 广告闭环 + 小游戏端瘦身，按小游戏规则排 |
| **能出包但跑不起来** | 先做一轮 WebGL 适配专项，前期阶段加长，我按适配项重排 |
| **转换工具不支持 Unity 6 / 出不了包** | 只剩两条：回退团结引擎，或改走海外双端软启动。**必须先选一个，才谈得上排期** |

---

## 1. 我已经在代码里查过的事实（你不用重复查）

这些是本次 spike 的前提，均已核实：

| 事实 | 数值/位置 | 对小游戏的影响 |
|---|---|---|
| 工程总资源 | `Assets/` **238 MB** | 首包限制是 **4 MB**，量级差 ~60 倍 |
| `Assets/Vefects` | **82 MB**，143 个 GUID，被 `Scenes/` + `Resources/` 引用数 = **0** | 可整包删（第 4 步第一刀） |
| `Assets/Spine Examples` | **23 MB**，392 个 GUID，引用数 = **0** | 可整包删（第 4 步第一刀） |
| 中文字体 | `Assets/Resources/UI/Fonts/NotoSansSC-Regular.otf` **7.9 MB** | 单个字体就超首包额度，必须子集化 |
| 音频 | **12 个 `.wav`，14.4 MB**（未压缩） | 小游戏端要转压缩格式 |
| 存档 | `Assets/Scripts/Save/SaveFileIO.cs:15` → `Application.persistentDataPath` + `File.WriteAllText` | 小游戏端文件系统受限，需验证读写是否存活 |
| VFX Graph | **`.vfx` 文件 0 个**，代码里 `ComputeShader` / `ComputeBuffer` / `AsyncGPUReadback` **0 命中** | 最大的 WebGL 拦路虎不存在 ✅ |
| Shader | `Scripts/Graphics/Resources/Settings` 里 `#pragma target 4.5/5.0` **0 命中** | WebGL2 兼容风险低 ✅ |
| URP | `com.unity.render-pipelines.universal:17.3.0` + 2D Renderer（`Assets/Settings/Renderer2D.asset`） | 需人工确认 Renderer Features 列表 |
| 已装包 | `com.unity.ads:4.22.0` | **WebGL/小游戏不可用，第 2 步前先禁用**，否则 build 期可能直接报错 |

---

## 2. 步骤（按"最便宜的先做"排，任何一步失败就停）

### Step 0 ｜ 10 min ｜ 隔离，别动主工程

切 WebGL target 会触发**全量重导入**，且可能改动 `.meta`。这个项目的 `.meta` guid 有团结引擎兼容问题在前，**不要在主工程里做这个 spike**。

```bash
# 整份复制工程目录（含 Library，省一次重导入）
robocopy "E:\Yun\Project\AttackBarbarians\AttackBarbarians" "E:\Yun\Project\Spike_Minigame" /MIR /XD Logs Temp
```

后面所有操作都在 `Spike_Minigame` 里。

### Step 1 ｜ 20 min ｜ 纸面否决检查（**可能 20 分钟就结束了**）

这三条最便宜，而且任何一条都可能直接出结论。用浏览器做（这台机器的网络到不了国内站点）：

1. **Unity Hub → Installs → 6000.3.6f1 → Add modules**：`WebGL Support` 勾了没有？没勾要先下（几个 GB，**放到后台下，同时往下做**）。
   - 顺带告诉我：你的 Unity 装在哪个盘？我在 `C:\Program Files\Unity\Hub\Editor` 和 `C:\Program Files\Tuanjie\Hub\Editor` 都没找到编辑器。
2. **微信小游戏「Unity 引擎转换工具」文档**：查它**支持的 Unity 版本上限**。
   - 我记得它只覆盖到 2021/2022 LTS，Unity 6 大概率不在列表里 —— 但这是**我的记忆，不是证据**，你眼看到的版本号才算。
   - 顺手看两件事：首包/整包体积额度现在是多少（我按 4 MB / 20 MB 写的，可能已经改了）；个人/测试主体能不能上。
3. **注册一个测试 AppID**（小游戏开发工具里可以用测试号，不需要企业主体）。没有 AppID 第 5 步做不了。

> **判定**：如果第 2 条明确写了"不支持 Unity 6"，**spike 到此结束**，跳到第 4 节填表回来。

### Step 2 ｜ 40 min ｜ 最小 WebGL 出包（只验证编译链）

新建一个空场景 `Assets/Scenes/Spike.unity`，只放一个 Button + Text，点一下数字 +1。**不要带游戏内容**——现在要隔离的变量是"IL2CPP/WebGL 编译链通不通"，不是"这游戏能不能跑"。

- `Packages` 里先**禁用 `com.unity.ads`**
- Build Settings → Platform = Web (WebGL)，`IL2CPP`，`Compression Format = Discompressed`（先不管体积，让转换工具自己压）
- Build 到 `Spike_Minigame/WebGL_Build/`

记录：**编译耗时**、`Build/WebGL/` 下三个数字（`.data` / `.wasmcode` 或 `.wasm.framework` / `.json`）。空工程 WebGL 正常在 2–5 MB。

> 出包失败 → 把第一条报错原文抄下来，这就是阻塞项，直接回来。

### Step 3 ｜ 40 min ｜ 真实场景出包（先不瘦身）

`Build Scenes` 只放 `MainScene` + `BattleScene`（把包里带的那些 demo scene 都剔掉：`Assets/Vefects/Zap VFX URP/_ Extra/Scenes/`、`Assets/Settings/Scenes/URP2DSceneTemplate.unity`、`Assets/Azure Will-o'-Wisp/`）。

记录同样三个数字。**这一步预期体积很大（几百 MB 级），那是正常的**，这一步只看两件事：

- 编译会不会报错（重点看 URP Renderer Feature、Spine 的 shader、`com.unity.localization` 的 string table bundle）
- `Assets/Settings/Renderer2D.asset` 上挂了哪些 **Renderer Features**——逐个截图/记名字，`Decal Renderer Feature`、`Screen Space Shadows` 这类在 WebGL 上不支持，是常见的静默变黑原因

### Step 4 ｜ 40 min ｜ 瘦身三刀（只为量出下限，不追求可玩）

按我上面查到的顺序砍，每砍一刀重出一遍包，记一个数：

1. 删 `Assets/Vefects`（82 MB）+ `Assets/Spine Examples`（23 MB）—— 已验证 0 引用
2. `NotoSansSC-Regular.otf` 7.9 MB → 子集化（只留界面实际用到的汉字，通常能到 200–400 KB）。赶时间就用 `fonttools` 直接子集化，或者直接换 TMP 动态字体先量数
3. 12 个 `.wav` 14.4 MB → 转 `.mp3` / `.ogg`

> **判定线**：瘦完之后 **首包能不能压到 4 MB 以内**（其余走 CDN 子包）。这个数字直接决定小游戏路线是否值得——压不进去就意味着整局资源架构要重做，那不是业余节奏做得完的事。

### Step 5 ｜ 45 min ｜ 真机跑一次

微信开发者工具导入 WebGL 产物 → **真机预览**，只跑一次战斗 60 秒，看四件事：

- 能不能进 `BattleScene` 并正常刷怪
- 帧率（中端机，别用模拟器）
- 有没有存档：进战斗、退出、重进——`save.json` 还在不在（`persistentDataPath` 在小游戏端能不能落盘，这是我最想验的一条）
- 首次加载耗时

跑不起来 → 抄第一条红色报错，回来。

---

## 3. 需要你回填的表（这是全部产出）

```
Step 1  WebGL模块: 装了/没装 | 转换工具支持的Unity版本上限: ______ | 首包/整包额度: ______ MB | 测试AppID: 有/无
Step 2  编译耗时: ____ min | data: __ MB | wasm: __ MB | framework: __ MB | 结果: 通/失败(报错: ____)
Step 3  data: __ MB | wasm: __ MB | 结果: 通/失败 | Renderer Features 列表: ________
Step 4  删包后: __ MB | 字体后: __ MB | 音频后: __ MB | 首包≤4MB: 是/否
Step 5  进战斗: 是/否 | 帧率: __ fps | 存档存活: 是/否 | 首屏加载: __ s
```

---

## 4. 我基于哪些假设写的这份步骤（错了要告诉我）

- 转换工具/引擎路线：**未验证**，我只有记忆，Step 1 第 2 条就是为它准备的
- 首包 4 MB / 整包 20 MB：**我记的数**，2026 年可能已经调整
- "Vefects 和 Spine Examples 可删"：我只验了 `Scenes/` + `Resources/` 零引用，`Assets/Graphics` 有 11 处引用所以我**没**把它列进瘦身项
- 现在这工程的 WebGL 编译状态：**未知**，从没出过 WebGL 包（如果是的话）
