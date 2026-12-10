# AK_Exusiai 协作开发指南

本文件适用于 AK_Exusiai 仓库内全部任务。它是独立项目，不使用父工作区中 DpxVanillaExpansion 的命名、卡表或依赖版本。新 agent 先读本页，再按任务查阅 `docs/PROGRESS.md`、设计 CSV 和相关源码；具体游戏 API 以开发者当前安装的 `sts2.dll` 为准。README 面向玩家和仓库访客；详细构建、测试与框架说明现归档在 `docs/archive/`。

## 1. 项目速览

- Mod ID、程序集名、PCK 名：`AK_Exusiai`。
- 角色：能天使 / Exusiai；初始最大生命 77，初始金币 99。
- 当前卡牌设计：`docs/AK_Exusiai-Card_V1.3.csv`；V1.3 更新说明见 `docs/workshop/CHANGELOG_V1.3.md`，V1.2 卡表与旧记录也位于 `docs/archive/`。
- 遗物与药水设计：`docs/AK_Exusiai-Relic_Potion_V1.2.csv`。
- 当前状态：Mod 已发布；同一份本地源码可分别编译游戏正式版 v0.111.1 与测试版 v0.114.0，仍需实机逐项回归并由维护者上传。正式卡图、六套外观、能量 UI、转场与卡牌音效已接入。内容统计、构建证据和待验项目只维护在进度页，不把源码实现写成已在线发布。
- 当前进度和待测项只维护在 `docs/PROGRESS.md`，不要在本页追加流水账。

设计 CSV 由双方在线定稿后导出。实现任务应只做必要的名称/稀有度一致性修正，不机械重排或覆盖设计内容。新卡英文名用于确定默认类名；已发布公开 ID、类名和存档字段必须保持稳定，改展示名不等于改 ID。确需破坏兼容的迁移先与维护者确认。

## 2. 工具链与构建

- 游戏基线：Slay the Spire 2 正式版 `v0.111.1` 与 public beta `v0.114.0`。
- Godot：4.5.1 Mono。
- .NET SDK：9.x；目标框架 `net9.0`。
- RitsuLib：正式版编译及清单依赖为 0.6.14，测试版为 0.6.18。`Directory.Build.props` 按 `GameApiTarget` 选择 beta 的 `STS2.RitsuLib` 或正式版的 `STS2.RitsuLib.Compat.0.111.0`；本机工坊运行时 0.6.18 同时包含两套兼容程序集。后续每次构建或发布前核对 NuGet 最新稳定版，升级编译版本与清单最低版本，并回归；保留明确版本号以便复现构建。
- 各自通过未跟踪的 `local.props` 配置游戏和 Godot 路径；模板见 `local.props.template`。共享文件不得包含绝对路径。

游戏、NuGet 编译包和工坊 RitsuLib 运行时必须在所用 API 上兼容；版本号相同也不能代替兼容性验证。以最新稳定版为开发基线；更新时先核对游戏 API、NuGet 包和工坊运行时，再编译并回归。历史审计记录见 `docs/archive/FRAMEWORK_AUDIT.md`。

游戏可能锁定 Mod DLL，完整构建前先退出游戏：

```powershell
dotnet build .\AK_Exusiai.csproj
```

默认命令以 0.114 API 开发和部署。正式发布的两套包分别执行 `tools/build-workshop-variant.ps1 -Branch public` 和 `-Branch public-beta`；当前游戏安装须与分支匹配，或用 `-GameDataDir` 提供对应 DLL 与 `release_info.json` 快照。脚本把 DLL、PCK、JSON 分别写到 `dist/workshop/public/` 与 `dist/workshop/public-beta-0.114.0/`，不改游戏 `mods/`。正式版清单的最低游戏版本为 0.111.1，测试版为 0.114.0。上传时使用同一工坊条目，并将每次内容上传的最早、最新支持分支均设为对应的 `public` 或 `public-beta`；两项都不要留作 `Any`。

需要无界面验证运行时加载时，先按本机 `local.props` 设置 `$sts2GameDir`，并将 `$smokeLogPath` 设为可写日志路径；再在游戏安装目录设置 Steam App ID 后启动。已在 2026-09-28 验证能正常初始化 Steamworks、Mod 注册和补丁。`SlayTheSpire2.exe` 是启动器，命令返回后游戏进程可能仍在运行，要等进程退出并检查指定日志，再进行下一次构建。

```powershell
$env:SteamAppId = '2868840'
$env:SteamGameId = '2868840'
Push-Location $sts2GameDir # 由本机 local.props 中的 Sts2Dir 指定
& .\SlayTheSpire2.exe --headless --quit-after 180 --log-file $smokeLogPath
Pop-Location
```

只检查 C#，不导出 PCK、不部署：

```powershell
dotnet build .\AK_Exusiai.csproj /p:RunPckExport=false /p:CopyModOnBuild=false
```

完整验证至少确认：0 个编译错误；PCK 中包含新增本地化和资源；本地输出与部署 DLL/PCK/JSON 一致；启动日志中 Mod 初始化、自动注册和 `ModelDbDefer` 全部成功。

构建只部署能天使自身的 DLL、PCK 和 JSON。RitsuLib 运行时由玩家和开发者订阅的 Steam 创意工坊条目提供，不要手动复制或打包进本 Mod。旧版 RitsuLib NuGet 包的 `buildTransitive/STS2.RitsuLib.targets` 会在 `local.props` 设置 `RitsuLibDeployDir` 时自动复制旧框架；项目固定 `RitsuLibAutoCopy=false` 以禁止此行为，包括本机配置仍保留该旧属性的情况。升级 NuGet 时复查其构建目标。纯文档修改检查链接、路径、事实和 `git diff --check` 即可，不必启动游戏或重复编译。编辑器所需 Spine 扩展需单独准备，见开发说明。

维护者已订阅工坊 RitsuLib：禁止在游戏本地 `mods/` 下创建或更新任何 RitsuLib 副本，也不要为了启动测试临时复制。编译依赖只留在 NuGet/构建缓存中，运行时使用工坊订阅；升级前后保持 `RitsuLibAutoCopy=false`。新测试工程同样必须关闭该属性；`Directory.Build.targets` 对仓库内所有项目统一禁用复制，强行通过命令行开启会报错。不要只检查主工程后就假设传递依赖的测试项目也安全。

## 3. 目录与注册约定

- `AK_ExusiaiCode/Cards/`：卡牌，一张主牌一个文件。
- `AK_ExusiaiCode/Powers/`：能力与持续状态。
- `AK_ExusiaiCode/Mechanics/`：弹药、快递、天使、目录和共享命令。
- `AK_ExusiaiCode/Patches/`：确无合适 Hook 时使用的窄范围 patch。
- `AK_ExusiaiCode/Relics/`、`Potions/`：遗物和药水。
- `AK_Exusiai/localization/{zhs,eng}/`：简中与英文。
- `AK_Exusiai/localization/statistics/{zhs,eng}.json`：统计授权和设置文案；使用 RitsuLib I18N 的“目录/语言.json”布局，修改时保持两份键一致。统计设置仅保留上传授权和网站入口。
- `AK_Exusiai/images/`、`audio/`：运行时最终资源。
- `references/{official,free}/`：可复现制作所需的源素材及来源记录。
- `stat/mod/`：游戏内统计采集代码，保留在 main 并参与 C# 编译。网站、统计工具和文档由 `stat-public` 分支维护；main 不追踪这些文件，也不运行网站发布工作流。使用独立 worktree 开发网站；不要把 stat-public 整体合并回 main，跨分支只同步明确需要的文件。

注册优先使用 RitsuLib：

- 角色卡：`[RegisterCard(typeof(ExusiaiCardPool))]`。
- 不进常规奖励/商店的衍生牌：`CardRarity.Token` + `TokenCardPool`。
- 诅咒使用 `CurseCardPool` 和原版诅咒外观，不加入角色卡池或套用能天使卡框材质。
- 角色遗物/药水：`ExusiaiRelicPool` / `ExusiaiPotionPool`。
- 能力：`[RegisterPower]`。
- 入口必须保留 Godot 脚本注册和 Mod 程序集类型发现。

当卡牌与角色同名时，注册特性中的角色类型写完整限定名，避免短类型名解析成卡牌。运行时资源只能从本 Mod 的 `res://AK_Exusiai/...` 加载。

## 4. 核心机制合同

### 弹药与过载

- 弹药上限 30，战斗结束清空。达到 30 发时进入过载；过载期间不能获得弹药，也不实际扣除弹药，低于 30 不会提前退出。按消耗量计算加成的特殊牌仍按其可消耗上限结算：开火成瘾症使用 5 发加成，消耗全部弹药的牌使用 30 发加成。
- 每个实际执行的攻击段消耗 1 发；弹药不足时，只有前若干段获得弹药增伤。AOE 的同一攻击段只消耗 1 发并将增伤应用给全部目标。
- 一张攻击牌在开始结算时建立弹药伤害快照：`max(2, floor(消耗前弹药/5)) + 火力`。同一张多段攻击跨过弹药档位时不降低后续有弹药段的快照。
- 激光炮与勿忘我将每一发的快照增伤累加；开火成瘾症预付至多 5 发，并把预付总增伤提供给随后所有自动攻击牌的全部攻击段。
- 双发套件、帕格尼尼等位于同一加算弹药倍率区；火力电台和卡牌专用倍率各为独立乘区。小数在完整计算后交给游戏标准伤害流程统一取整。
- 过载基础攻击最终倍率为 150%；易燃易爆与其加算。普通回合结束清空弹药并退出过载；过载模式可保留本回合剩余弹药，但仍退出过载。
- 弹药 UI 保留数量，并在右上角显示当前每发弹药的通用实际增伤；不混入只能由具体卡牌决定的专用倍率。
- Replay、多人回滚、多段、AOE、随机目标、击杀中断、延时伤害和卡面预览必须分别核对。

### 快递与中转

- 快递附着在遗物上。获得快递 X 的非初始、当前有效遗物立即失效，包含本场在内经过 X 场战斗后重新生效；已结算的开战效果不回滚，提前恢复也不重放。
- 商店、先古、事件、共享和角色遗物均可被快递；只排除初始遗物与当前已经失效的遗物。
- 中转会创建不影响原版遗物生成袋的临时遗物副本。随机池为角色宝箱可出的共享＋能天使普通/罕见/稀有遗物；允许与永久持有的同名遗物并存，但排除当前中转中或曾中转后失效的临时实例。
- 中转层数包含当前战斗。降到 0 后遗物保留在遗物栏并保持失效，可由增加中转层数的效果重新点亮；增加层数是在现有值上相加。
- 具名中转遇到同名 0 层中转实例时复用并增加层数，不创建新的临时副本。
- 被快递的中转遗物获得中转时，先抵扣快递层数；快递减到 0 后，剩余数值继续增加中转。相关固定快递卡需提供“快递与中转”悬浮说明。
- 使命必达！可从快递或中转遗物中选一件；若所选遗物同时具备两种状态，按用户确认的中转99处理，并沿用上述抵扣规则。
- 快递与中转必须共享统一的“遗物是否有效”判断；任一失效原因存在时都不得接收战斗 Hook。`RelicStatus.Disabled` 仅负责视觉，不能单独作为 Hook 过滤依据。
- 两种层数、历史标记、临时身份和有效状态都必须可保存、可多人同步，并在遗物图标上清晰显示。

### 天使

- 天使牌获得保留；非 X 费牌被给予天使后第一次打出强制免费且不受其他费用效果影响。免费资格消耗后天使身份仍保留，再次给予天使会刷新资格；X 费牌仍按原版 X 费流程结算。
- 诅咒在战斗牌堆中获得天使后立即消耗，并正常触发告解等响应；状态牌获得天使不再立即消耗。
- 共感形态在回合开始时选择1（升级后2）张不同手牌给予天使；不再因打出天使牌抽牌，基础版和升级版均保留虚无。能力叠加时选择数按层数累计，手牌不足时选择现有全部手牌。不要恢复旧版自动赋予/递归重放逻辑。
- 身份、首次免费资格和重复给予状态必须保存并保持多人确定性；费用查询、描述刷新和悬停预览不得写模型状态。

### 干扰与沉默

- 干扰在战斗内保留，每层使受影响者的攻击伤害降低 5%，最多降低 50%；不会跨战斗保留。
- 敌人干扰层数每达到 `5n+1`（1、6、11、16……）就获得 1 层沉默；一次增加跨过多个阈值时逐层给予对应数量的沉默。
- 沉默复用旧干扰图标与“屏蔽敌人正面特殊能力 Hook”的效果，不再额外降低伤害；每个敌方回合结束减少 1 层。

### 翱翔

- `TemporarySoarPower` 不可堆叠，受到的攻击伤害乘以 0.5；当前代码只作用于 `IsPoweredAttack()`，不要在开发文档中泛称所有生命损失均减半。
- 持续覆盖敌方行动，在持有者下一次所在侧回合开始时移除；多人和额外回合需要单独回归。

### 物流与衍生牌

- 物流卡使用专用目录和权重，不等同于普通角色卡池。
- 德克萨斯、圣城净化等衍生牌使用无色外观，但属于 Token，不进入商店或无色奖励。
- 随机生成要明确是否允许重复、是否升级、手牌满时去向和随机源。
- 物流卡悬浮只保留总览标签，卡牌预览列出完整 8 张；不恢复逐张文字弹窗或前三张截断。没有稳定接口时不强行补丁实现固定 4×2 布局。
- 手牌上限使用 `RitsuLibFramework.GetMaxHandSize(player)` 等当前接口，不硬编码为 10。

## 5. 分类开发经验

### API、Hook 与模型状态

- 优先复用原版命令、Hook 和模型；RitsuLib 已覆盖的注册/资源能力优先于自写 patch。
- 只有没有合适 Hook 时使用 Harmony。异步 patch 必须窄范围并校验目标调用点数量，避免游戏更新后静默误补丁。
- `ModelDb` 构造阶段得到规范模型。构造函数和默认能力附加阶段不得调用要求可变模型的 `AddKeyword`、`RemoveKeyword` 等 API；固定关键词放入 `CanonicalKeywords`，动态修改前检查 `card.IsMutable`。
- 加载失败先查依赖版本、Mod ID、本地化键、资源路径、规范模型异常和 patch 报告。
- 战斗开始时向手牌生成卡牌应参考原版 `BigHat`，在玩家首个 `AfterSideTurnStart` 结算；`BeforeCombatStart` 更适合资源和能力初始化，不保证手牌已可安全写入。
- v0.113.0：原版 `SingletonModel` 已移除；全局战斗 Hook 模型改用 RitsuLib `HookedSingletonModel(HookType.Combat)`，由 RunModel 注册并从当前 `RunState.RunModels` 获取。`CreatureCmd.Damage` 的核心异步重载使用 `IEnumerable<DamageTargetData>` 和 `ModifyDamageHookType`；`ActModel.GenerateRooms` 的先古抽选位于 `Rng, UnlockState, bool, bool` 重载。v0.111 构建仍使用同一 Hook 模型，但从 `ModelDb.Singleton` 获取实例，攻击命令和先古抽选分别使用旧签名。异步补丁必须校验目标调用点；原版 `SmithRestSiteOption` 在 v0.113 已封闭，当前通过 `TryModifyRestSiteOptions` 换用自己的选项。

### 数值、费用与本地化

- 升级数值使用 `DynamicVar`、`DamageVar`、`BlockVar`、`PowerVar<T>`、`EnergyVar` 等，不把升级值硬编码进描述。
- 会受战斗修正的伤害/格挡使用 `{Damage:diff()}`、`{Block:diff()}`；`PowerVar<T>` 默认键是完整类型名，如 `WeakPower`。
- 能量使用 `{Energy:energyIcons()}` 且变量必须是 `EnergyVar`。1–3 点自动显示多个图标，4 点以上显示“数字+图标”。
- 任一错误变量键或格式器都可能令整段 SmartFormat 原样显示；简中和英文必须一起检查。
- 卡牌正文数字不主动标蓝，保留 `diff()` 自带的实际伤害/升级颜色；侧边说明的数字与 X 才标蓝。中文数字前后不留空格，不同效果尽量在句号后换行。保留游戏支持的字面 `\n`，不要机械改写转义。
- 不在正文重复写原版自动附加的“消耗”“保留”“不能被打出”等关键词。生成升级衍生牌直接显示“圣城指引+”等名称，且卡牌预览必须同步升级状态。
- 能力栏说明中的实际数值使用 `[blue]...[/blue]`。确需展示具体层数的悬浮说明使用 `HoverTipFactory.FromPower<T>(amount)`，不能让规范模型的 0 泄漏到说明中；只解释机制时使用无数值通用文本。卡牌通用“火力”说明复用 `FirepowerPower.CreateGenericHoverTip()`，写“火力会使弹药额外增加伤害”，不因卡牌正文含有数值就强制改成具体层数说明。临时火力来源仍解释“火力”，不改用“临时火力”标签。
- 规则关键词在描述中用 `[gold]...[/gold]`。额外悬浮说明按描述显式启用，不能因所有攻击都可能消耗弹药就给每张攻击牌附加弹药说明。

### 伤害、时序与预览

- 延时伤害若复制打出时伤害，应在原 `CardPlay` 有效时保存最终攻击方修正值；下回合直接使用快照，不再次套用弹药或新的攻击方修正。
- 向其他敌人传递主目标实际伤害时，参考原版“万向斩”：先记录主目标 `DamageResult`，再以 `TotalDamage + OverkillDamage` 和 `Unpowered | Move` 造成等量伤害，避免二次计算力量、火力等攻击修正。
- 回合结束因虚无消耗而触发的抽牌必须参考原版“黑暗之拥”：在 `AfterCardExhausted(..., causedByEthereal: true)` 只累计次数，等 `AfterSideTurnEnd` 再抽牌，避免新牌被当前回合的弃牌清理移入弃牌堆。
- 卡面预览读取当前临时能力；若牌自身会先创建增伤，再用牌专用预览接口补上即将获得的层数。
- 复用临时力量等原版逻辑但要显示自制来源时，设置 `OriginModel`；自定义图标使用资源覆盖接口。
- 需要逐次消耗人工制品的多层减益必须逐次 `PowerCmd.Apply`，不能先合并总数。
- 必选一张牌并在选择后立即返回时，使用原版“全息影像”式 `CardSelectorPrefs(prompt, 1)`；`(0, 1)` 表示“至多一张”，会额外等待确认。

### 资源与 Godot

- Godot 将 PNG 导入并写入 PCK，不等于卡牌会自动使用它；所有卡牌必须通过 `CardAssetProfile.PortraitPath` 绑定 `res://AK_Exusiai/images/cards/<ClassName>.png`，缺图时才回退到 RitsuLib 占位图。
- `PowerAssetProfile` 当前加载静态 `Texture2D`；GIF 不会自动成为逐帧能力图标。动态效果需要 Godot 场景和专用 UI。
- 能量视觉分为描述小图标、卡牌费用图标和战斗能量计数器场景；旋转/获得能量动画来自场景和 `NEnergyCounter`，不是 GIF。
- 当前原版资源尺寸：遗物小图/轮廓 85×85，大图 256×256；药水小图/轮廓 80×80，原版大图 256×256。均使用透明方形画布；本项目药水资源配置覆盖小图和轮廓，大图支持需另行核对当前框架。
- 能力图标必须使用独立的 64×64 与 256×256 运行时纹理；更新源图后运行 `tools/generate_power_icons.py`。SVG 也要检查实际导入尺寸，避免触发 Flash 时覆盖角色。
- 原版角色 `IconTexture` 为 85×85，且历史记录和顶部面板会直接使用该纹理尺寸；高分辨率源图保留在 `references/`，运行时角色头像由资源脚本缩放到 85×85。
- 本项目遗物使用一张 256×256 主图兼作小图和大图，药水使用一张 80×80 主图；两者各有同尺寸白色轮廓图。替换源图后运行 `& $GodotExe --headless --path . --script .\tools\generate_item_assets.gd`，映射与详细说明见 `tools/README.md`。
- `*.import` 是可再生元数据且被忽略。协作时提交源 PNG/JPG/SVG，并以完整构建中的 `reimport`、`savepack` 记录确认进入 PCK。

## 6. 标准实现与测试流程

1. 对照 CSV 确认基础/升级费用、类型、稀有度、目标、关键词、触发时序和边界；有两种合理解释时先询问。
2. 在当前 `sts2.dll` 找最接近的原版卡、遗物、药水、能力、命令和 Hook。
3. 先做最小机制原型，再扩展同组内容；避免多个任务同时修改共享入口和本地化文件。
4. 添加中英文文本、最终资源和必要来源记录。
5. 先做 C# 构建，再完整导出/部署，最后进游戏测试基础版、升级版和边界情况。
6. 更新 `docs/PROGRESS.md`：结果、验证、下一步和阻塞。

卡牌回归至少覆盖：0/1/大量弹药；单段、多段、AOE、随机目标与击杀中断；快递增减/归零/自动打出；天使费用升降、消耗和重放；抽牌堆、弃牌堆、消耗堆、满手牌；能力叠加、人工制品、战斗结束和存档恢复。

`exusiai save` 的跨命名空间进度操作必须继续使用 RitsuLib 的 `RawProgressBridge.TargetedInstance`，只允许在主菜单并要求显式确认。不得退回直接文件复制，也不得在没有共同历史信息的情况下对累计统计做求和式“双向合并”。原版 → Modded 导入只处理 `progress.save`，保留目标 `unique_id`，不触碰设置、当前局和历史记录。

## 7. Git 与素材协作

- `main` 保持可构建、可加载；新机制使用 `card/`、`mechanic/`、`relic/`、`potion/`、`art/`、`fix/`、`docs/` 分支。
- 开工前检查工作区和 `docs/PROGRESS.md`；共享文件由当期集成负责人统一修改。按维护者当前授权提交、推送或合并；进度页只记现状与证据，历史流水账归档。
- 保留用户和协作者已有改动；不提交 `bin/`、`obj/`、`.godot/`、日志、部署产物、游戏 DLL/PCK、凭据和本机路径。
- 实现所需的官方/授权源素材及最终资源都要进入 Git，不能只存在某台电脑。来源和用途记入对应 `SOURCES.md`。
- 不提交整套游戏资源、无关批量提取结果或其他 Mod 的自制素材。大文件需要 Git LFS 时先单独启用并验证。
- 公共仓库介绍只介绍 Mod，不自行填写维护者与合作者的分工。素材来源集中于 `docs/archive/CREDITS.md` 及各 `SOURCES.md`；`free` 目录名不代表已确认任意用途的许可，不擅自为全部素材或共同代码选择许可证。
- 能天使工坊正式版（`public`）默认用 `tools/upload-workshop.ps1` 上传，无须切换本机游戏分支。测试版（`public-beta`）由维护者手动上传。见 [Steam 工坊上传流程](docs/workshop/STEAM_UPLOAD.md)。
- 工坊介绍源稿位于 `docs/workshop/description.zh-CN.md` 和 `docs/workshop/description.en.md`；更新说明也在该目录。上传包仅使用本 Mod 的 DLL/PCK/JSON；工坊依赖 ID、Mod ID、Git tag 是不同字段。正式发布时统一清单版本和更新记录，保留现有标签与工坊条目 ID。

## 8. 参考资料优先级

1. 本仓库已在当前版本构建并测试成功的代码。
2. 当前游戏安装中的 `sts2.dll` 与附带 XML。
3. 锁定版本 RitsuLib 的 README、XML 和 DLL。
4. RitsuLib 官方文档与仓库。
5. 持续更新的社区教程；只能用于定位思路，必须与当前 DLL 交叉验证。
