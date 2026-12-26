# 朋友梗特性合集 FriendMemeTraits

把朋友之间的梗做成 RimWorld 人物特性的合集模组。**工作名**为「朋友梗特性合集」，
当前版本 **0.2.0**：已有第一条正式特性「无限疯太阳能员工」和羁绊「滑稽特遣队」（羁绊效果暂未实装）。

架构是 **独立主模组 + 可选联动**：

- 没装「青的更多特性2」→ 作为普通特性模组加载，所有内容正常工作；
- 装了「青的更多特性2」→ `LoadFolders.xml` 的 `IfModActive` 自动追加 `1.7-QingCompat/`，
  额外获得 Qing 的稀有度染色、标签池、TraitWorker 回调和事件总线联动；
- 不需要单独订阅第二个「兼容补丁」Mod。

| 项 | 值 |
| --- | --- |
| 包名 | `wawuren.friendmemetraits` |
| 主程序集 | `1.7/Assemblies/FriendMemeTraits.dll`（net10.0，**不引用 QING_Traits**） |
| 联动程序集 | `1.7-QingCompat/Assemblies/FriendMemeTraits.QingCompat.dll`（只引用 QING_Traits，条件加载） |
| 主 C# 命名空间 | `FriendMemeTraits` |
| 联动命名空间 | `FriendMemeTraits.QingCompat` |
| Def 前缀 | `FRIENDMEME_` |
| Harmony id | 主：`wawuren.friendmemetraits`；联动：`wawuren.friendmemetraits.qingcompat` |
| 硬依赖 | 只有 Harmony。Qing **不是** `modDependencies`，只是 `loadAfter`（可选、无则忽略） |

## 当前内容（0.2.0）

### 无限疯太阳能员工 `FRIENDMEME_InfiniteSolarStaff`

- **定义**：`1.7/Defs/TraitDefs/FriendMeme_Traits_SolarEmployee.xml`，`commonality = 0.2`，可自然生成。
- **文案**：曾在「无限疯太阳能板公司」上过班；不知道为什么，有他在的地方太阳能板晚上也能发电。
- **能力**：只要地图上有带此特性的已生成、未死亡小人（**任意阵营**，扫描 `map.mapPawns.AllPawnsSpawned`），
  夜间把原版太阳能板的输出补到满功率（晴天正午水平）。
  - 只在夜间触发：条件为 `map.skyManager.CurSkyGlow <= SkyManager.NightMaxCelGlow`（0.1）；白天照常。
  - 仍然乘「无屋顶比例」：屋顶完全盖住的太阳能板照旧不发电。
  - 是否满足条件按地图缓存，30 tick（约半秒）重新扫描一次；特性消失后最多延迟半秒恢复。
- **实现**：`Source/Features/SolarEmployee/`（主工程，不依赖 Qing）
  - `SolarEmployeeUtility.cs`：检测地图上是否有带此特性的小人
  - `Patch_CompPowerPlantSolar_DesiredPowerOutput.cs`：Harmony Postfix `CompPowerPlantSolar.DesiredPowerOutput` getter
- **Qing 激活时**：R 档稀有度（默认 commonality 0.2、价格偏移 +0.3）＋「好友梗」标签。

### 滑稽特遣队 `FRIENDMEME_Bond_ClownTaskForce`

- **定义**：`1.7-QingCompat/Defs/HediffDefs/FriendMeme_QingCompat_Bonds.xml`（只在 Qing 激活时存在）。
- **挂载**：`FRIENDMEME_InfiniteSolarStaff` 的 Qing 补丁里挂了 `QING_Traits.TraitHediffExtension`，
  主模组会在获得该特性时给小人加上「滑稽特遣队」羁绊状态，移除特性时一并移除。
- **当前成员**：只有 `FRIENDMEME_InfiniteSolarStaff`；`MultiTrait` 模式，`minTraitCount = 1`，单个成员即可达到当前唯一阶段。
- **效果先不写**：只有一个无属性加成的阶段，`showMessage = false` 不弹提示；
  Hediff 描述里标了「效果：暂未实装」。以后加成员 / 等级 / 效果的方法写在那个 XML 文件顶部注释里。

## 现在有什么

| 部分 | 位置 | 说明 |
| --- | --- | --- |
| Mod 元数据 | `About/About.xml` | 作者哇呜人；只硬依赖 Harmony；`loadAfter` Qing（可选） |
| 版本与条件目录 | `LoadFolders.xml` | `/`、`1.7` 总加载；`1.7-QingCompat` 仅 `Qing.More.Traits2` 激活时加载 |
| 正式特性 | `1.7/Defs/TraitDefs/FriendMeme_Traits_SolarEmployee.xml` | `FRIENDMEME_InfiniteSolarStaff`「无限疯太阳能员工」：无限疯太阳能板公司员工，让全图太阳能板夜间满功率发电 |
| 日间发电补丁 | `Source/Features/SolarEmployee/...` | 原版 `CompPowerPlantSolar.DesiredPowerOutput` 的 Harmony Postfix，不依赖 Qing |
| 模板特性 | `1.7/Defs/TraitDefs/FriendMeme_Traits_Template.xml` | `FRIENDMEME_Template`「框架模板」：纯原版 TraitDef，`commonality=0` 不自然生成，+2% 全局工作速度 |
| 主程序集 | `Source/` | Mod 设置页、详细日志开关、Harmony 启动入口、太阳能员工补丁 |
| Qing 补丁 | `1.7-QingCompat/Patches/FriendMeme_QingCompat_Traits.xml` | 模板特性：N 档染色 + 标签；无限疯太阳能员工：R 档稀有度 + 标签 + 滑稽特遣队羁绊 |
| Qing 标签/池 | `1.7-QingCompat/Defs/TraitPool/FriendMeme_QingCompat_TraitPool.xml` | `FRIENDMEME_TraitTag_Meme`、前缀池 `FRIENDMEME_Pool_Meme` |
| Qing 羁绊 | `1.7-QingCompat/Defs/HediffDefs/FriendMeme_QingCompat_Bonds.xml` | `FRIENDMEME_Bond_ClownTaskForce`「滑稽特遣队」：`HediffCompProperties_QING_TraitBond`，占位无效果 |
| Qing Worker 示例 | `Source.QingCompat/Templates/TraitWorker_Template.cs` | `[TraitWorkerFor("FRIENDMEME_Template")]` + `[TraitWorkerTick(TickGroup.TickRare)]` |
| Qing 事件示例 | `Source.QingCompat/Events/...` | Harmony Postfix `Qing_EventManager.FinalizeInit` 后订阅 `TraitAddedEvent` |
| 英文本地化 | `Languages/English/DefInjected/TraitDef/...` | 基础 Defs 中文；英文走 DefInjected |
| 构建脚本 | `build.ps1` | 先编译主工程，再编译 QingCompat，可 `-Deploy` |
| 扩展点速查 | `Docs/integration-points.md` | 由 Qing 2.7 / 1.7 DLL 反编译整理的可用 API、XML 约定、未接入的回调 |

模板特性、标签、池、示例处理器都是**占位演示**，正式开发时可改名、替换或删掉。
删 `TraitWorker_Template.cs` 时记得同时删/改 `FRIENDMEME_Template` 的 XML 与补丁，否则
Qing 的 `TraitWorkerRegistry` 会记一条「找不到 TraitDef，已跳过」的日志（不会崩）。

## 目录结构

```
FriendMemeTraits/
├─ About/About.xml、ModIcon.png（占位图标）
├─ LoadFolders.xml
├─ 1.7/                                          ← 永远加载：独立主模组
│  ├─ Assemblies/FriendMemeTraits.dll
│  └─ Defs/TraitDefs/
│     ├─ FriendMeme_Traits_SolarEmployee.xml     ← 无限疯太阳能员工
│     └─ FriendMeme_Traits_Template.xml          ← 占位模板
├─ 1.7-QingCompat/                               ← 仅 Qing.More.Traits2 激活时加载
│  ├─ Assemblies/FriendMemeTraits.QingCompat.dll
│  ├─ Defs/HediffDefs/FriendMeme_QingCompat_Bonds.xml   ← 滑稽特遣队羁绊
│  ├─ Defs/TraitPool/FriendMeme_QingCompat_TraitPool.xml
│  └─ Patches/FriendMeme_QingCompat_Traits.xml
├─ Languages/English/DefInjected/TraitDef/
│  ├─ FriendMeme_Traits_SolarEmployee.xml
│  └─ FriendMeme_Traits_Template.xml
├─ Source/                                        ← 主工程（不引用 QING_Traits）
│  ├─ FriendMemeTraits.csproj
│  ├─ FriendMemeBootstrap.cs / FriendMemeMod.cs / FriendMemeModSettings.cs / FriendMemeLog.cs
│  └─ Features/SolarEmployee/
│     ├─ SolarEmployeeUtility.cs
│     └─ Patch_CompPowerPlantSolar_DesiredPowerOutput.cs
├─ Source.QingCompat/                             ← 联动工程（引用 QING_Traits + 主工程）
│  ├─ FriendMemeTraits.QingCompat.csproj
│  ├─ QingCompatBootstrap.cs
│  ├─ Templates/TraitWorker_Template.cs
│  └─ Events/{QingEventBridge,QingEventBridgePatch,TemplateTraitEventHandler}.cs
├─ Docs/integration-points.md
├─ build.ps1
└─ README.md
```

### 两种运行状态

| 内容 | 没有 Qing | 有 Qing |
| --- | --- | --- |
| 无限疯太阳能员工本体 + 夜间满功率发电 | ✅ | ✅ |
| 模板特性本体（+2% 工作速度、commonality 0） | ✅ | ✅ |
| Mod 设置页「朋友梗特性合集」+ 详细日志 | ✅ | ✅ |
| 稀有度染色（模板 N / 太阳能员工 R）、Rarity 池、`好友梗` 标签、`朋友梗特性` 池 | ❌ 不加载 | ✅ 自动生效 |
| `滑稽特遣队` 羁绊 Hediff（当前无效果） | ❌ 不加载 | ✅ 随特性自动挂上/移除 |
| TraitWorker 回调（OnAddTrait 等） | ❌ | ✅ |
| `TraitAddedEvent` 订阅 | ❌ | ✅ |

**没有 Qing 时不会报缺类型/缺程序集**：主目录 `1.7/` 与主程序集 `Source/` 中没有任何
`QING_Traits` 引用（可搜索 `FriendMemeTraits.dll` 验证，出现次数为 0）。

## 构建

环境要求：

- RimWorld **1.7**（程序集为 `net10.0`）
- .NET **SDK 10**（只有 Runtime 不够；本机已装在 `%LOCALAPPDATA%\dsh-dotnet`，脚本会自动找到）
- Harmony 1.7：`...\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll`
- Qing 1.7：`...\workshop\content\294100\3660313939\1.7\Assemblies\QING_Traits.dll`（编译联动分支用）

在模组根目录运行（PowerShell 5.1 需要 `-ExecutionPolicy Bypass`）：

```powershell
# 编译两个工程；输出分别到 1.7\Assemblies 与 1.7-QingCompat\Assemblies
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 编译并部署到 <RimWorldDir>\Mods\FriendMemeTraits
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Deploy
```

可选参数：`-Configuration Release|Debug`、`-RimWorldDir`、`-WorkshopRoot`、`-DotnetPath`。
默认路径是 `A:\steam\steamapps\common\RimWorld` 与 `A:\steam\steamapps\workshop\content\294100`。

脚本流程：

1. `dotnet build Source\FriendMemeTraits.csproj` → `1.7\Assemblies\FriendMemeTraits.dll`
2. `dotnet build Source.QingCompat\FriendMemeTraits.QingCompat.csproj` → `1.7-QingCompat\Assemblies\FriendMemeTraits.QingCompat.dll`
   （通过 ProjectReference 引用主工程，但 `<Private>false</Private>` 不把主 DLL 复制到联动目录）
3. `-Deploy` 时只复制运行期文件（About、1.7、1.7-QingCompat、Languages、README、LoadFolders），不复制 Source。

所有外部 DLL 都是 `<Private>false</Private>`，两个 Assemblies 目录各自只有自己的那一个 DLL。

## 安装与启用

1. `build.ps1 -Deploy`，或手动把整个 `FriendMemeTraits` 文件夹放进 `<RimWorld>\Mods\`。
2. 模组列表启用 **「朋友梗特性合集」**。**不需要单独启用 Qing 兼容项**：
   Qing 的兼容分支由 `LoadFolders.xml` 的 `IfModActive="Qing.More.Traits2"` 自动决定。
3. 推荐顺序：**Harmony → 青的更多特性2（如果装了）→ 朋友梗特性合集**。
   已声明 `loadAfter` Harmony 与 Qing；`ModsConfig.xml` 没有替你改，需在游戏里勾选。

快速自检：

- 加载后日志应出现 `[FriendMemeTraits] framework loaded (v0.2.0).`
- 若 Qing 激活，还应出现 `[FriendMemeTraits] Qing compatibility layer loaded (v0.2.0).`
- 设置页应出现「朋友梗特性合集」页，里面只有「启用详细日志」开关（默认关）。
- 给小人添加特性「无限疯太阳能员工」并把游戏时间调到夜晚：太阳能板应仍显示/产出满功率
  （原版太阳能板 1700 W）；白天下照常，完全被屋顶盖住则不发电。
- 开发者模式下给小人手动加特性「框架模板」，打开详细日志后应看到
  `OnAddTrait fired for FRIENDMEME_Template ...` 和 `TraitAddedEvent received for FRIENDMEME_Template ...`
  （仅 Qing 激活时才有这两条）。
- 不装 Qing 时：上面的 Compat 日志与两条回调日志都不会出现，其余正常。

## 加新内容

### 1) 纯原版特性（主分支）

在 `1.7/Defs/TraitDefs/` 新建 `FriendMeme_Traits_XXX.xml`，照模板写 `<TraitDef>`，改 `defName`
（建议保持 `FRIENDMEME_` 前缀）、文案与数值。只用原版字段（`statOffsets`、`statFactors`、`skillGains`、
`forcedPassions`、`conflictingTraits`、`requiredWorkTags`、`disabledWorkTags`、原版 `modExtensions`…）。
**主分支里不要出现任何 `QING_Traits.*` 的 `Class=`。**

### 2) 让新特性接入 Qing（条件分支）

在 `1.7-QingCompat/Patches/FriendMeme_QingCompat_Traits.xml` 里复制一段 Operation，
改 `xpath` 的 defName 与标签：

```xml
<Operation Class="PatchOperationAddModExtension">
  <xpath>Defs/TraitDef[defName="FRIENDMEME_MyTrait"]</xpath>
  <value>
    <li Class="QING_Traits.TraitRaritySystem.TraitRarityExtension">
      <rarity>SR</rarity>
      <!-- 想保留自己写的 commonality / 价格偏移就设 false -->
      <applyCommonality>false</applyCommonality>
      <applyMarketValue>false</applyMarketValue>
    </li>
    <li Class="QING_Traits.TraitPool.TraitPoolTagsExtension">
      <tags><li>FRIENDMEME_TraitTag_Meme</li></tags>
    </li>
  </value>
</Operation>
```

`PatchOperationAddModExtension` 是 RimWorld 原生补丁类：目标没有 `modExtensions` 会自动创建，再把
`<value>` 里的 `<li>` 追加进去。于是补丁只会在 Qing 激活、`1.7-QingCompat` 被加载时生效；
没有 Qing 时该 TraitDef 仍是干净的原版特性。

`1.7-QingCompat/Defs/TraitPool/...` 里已有可复用的标签 `FRIENDMEME_TraitTag_Meme`（「好友梗」）
与前缀池 `FRIENDMEME_Pool_Meme`。加标签后会自动有虚拟池 `QING_Pool_Tag:FRIENDMEME_TraitTag_Meme`。

### 3) 需要 C# 特性逻辑（只写在 QingCompat 工程）

在 `Source.QingCompat/` 下新建 `public sealed` 类，继承 `QING_Traits.TraitWorkerBase`，用
`[TraitWorkerFor("FRIENDMEME_MyTrait")]` 绑定，需要周期回调再加
`[TraitWorkerTick(TickGroup.TickRare)]`。可复制的骨架见 `Source.QingCompat/Templates/TraitWorker_Template.cs`。
主模组的 `TraitWorkerRegistry` 启动时会自动扫描所有已加载程序集，不需要手写注册。

需要原版层面的补丁（不涉及 Qing）时，写在 `Source/` 下并用 `[HarmonyPatch]` 标注，
`FriendMemeBootstrap` 会用 id `wawuren.friendmemetraits` 自动 PatchAll。
**`Source/` 工程绝对不能引用 QING_Traits.dll 或写 `using QING_Traits`。**

### 4) 文案

- 基础 Defs（`1.7/Defs`、`1.7-QingCompat/Defs`）用中文；
- 原版类型的 DefInjected 放 `Languages/English/DefInjected/<类型名>/...`，
  注意 `TraitDef` 的显示文案在 `degreeDatas` 列表里，键是全路径
  `FRIENDMEME_InfiniteSolarStaff.degreeDatas.0.label` / `.degreeDatas.0.description`；
- Qing 专属类型 `QING_TraitTagDef` / `QING_PoolDef`、以及只存在于条件目录里的 `HediffDef` 等，
  文案直接写在 Def 的 `label` / `description` 里（中文），
  **不要**给它们加英文 DefInjected：RimWorld 每种语言每个模组只读一个 `Languages/<语言>` 目录
  （`foldersToLoadDescendingOrder` 中先遇到的生效），把 `Languages` 拆到条件目录会让另一边的翻译整体失效；
  需要英文时直接把 label 写成双语即可。

### 5) 设置项

在 `FriendMemeModSettings` 加字段（带默认值），在 `ExposeData` 里 `Scribe_*`；
在 `FriendMemeMod.DoSettingsWindowContents` 里画控件。存档会自动带上。

更完整的可扩展点、限制与「哪些回调真的会被调用」，见
[Docs/integration-points.md](Docs/integration-points.md)。

## 命名约定

| 项 | 约定 | 例子 |
| --- | --- | --- |
| Def 前缀 | `FRIENDMEME_` | `FRIENDMEME_InfiniteSolarStaff` |
| XML 文件名 | `FriendMeme_*.xml` | `FriendMeme_Traits_SolarEmployee.xml` |
| 主 C# 命名空间 | `FriendMemeTraits` | `FriendMemeTraits.FriendMemeLog` |
| 联动 C# 命名空间 | `FriendMemeTraits.QingCompat` | `FriendMemeTraits.QingCompat.Templates` |
| 标签 / 池 | `FRIENDMEME_TraitTag_*` / `FRIENDMEME_Pool_*` | `FRIENDMEME_Pool_Meme` |
| 日志前缀 | `[FriendMemeTraits] ` | — |

「朋友梗特性合集 / FriendMemeTraits / wawuren.friendmemetraits / `FRIENDMEME_`」都是工作名，
定好正式名称后可以统一替换；包名要保证全游戏唯一，不要和已有 Mod 重复。

## 注意

- 只做 **1.7**。主模组 Qing 的 1.6 分支是冻结的旧存档兼容分支；要上 1.6 需要另配工程。
- Qing 内部大量类型是 `internal`（`TraitWorkerRegistry`、`TraitWorkerDispatch`、`TraitPoolRegistry`、
  `TraitColorLoader`、`PatchRegistry` 等）；本骨架只用 public 的 `TraitWorkerBase` / 扩展类 /
  `Qing_EventManager`。走 internal 要反射，升级易碎。
- 主模组 Qing 的 Harmony id 是 `Q.M.Patch`；我们有自己两个独立 id，互不干扰。
- Qing 内置的「仅 QING 特性」池只认 `QING_` 前缀，不会自动收进 `FRIENDMEME_` 特性；
  本模组用 `FRIENDMEME_Pool_Meme` 与前缀/标签池筛选。按稀有度的池与全游戏池可覆盖到（补丁挂上扩展之后）。
- 无限疯太阳能员工当前的设计取值（都可改）：
  - 自然生成权重 `commonality = 0.2`；Qing 稀有度 `R`（默认 commonality 0.2、价格偏移 +0.3）
  - 检测对象：地图上已生成、未死亡的任意阵营小人（`AllPawnsSpawned`）
  - 夜间判定：`map.skyManager.CurSkyGlow <= 0.1`；效果：夜间输出 = 原版满功率 × 无屋顶比例
  - 相关数值在 `FriendMeme_Traits_SolarEmployee.xml` 与 `Patch_CompPowerPlantSolar_DesiredPowerOutput.cs`；
    若只想殖民者生效，把 `SolarEmployeeUtility` 的遍历改成 `map.mapPawns.FreeColonistsSpawned` 即可
- 滑稽特遣队暂定：`MultiTrait` 模式，成员 `FRIENDMEME_InfiniteSolarStaff`，1 个成员达到唯一阶段，无效果、无提示。
- 本骨架已通过 `dotnet build` 编译（两个工程各 0 警告 0 错误）与 XML 良构校验，
  并检查主程序集不含 `QING_Traits` 引用；**尚未启动游戏实机加载验证**。
- 之前的旧「青的更多特性2附属包」骨架已被本结构取代并清理。

## 致谢

《青的更多特性2》作者：青茗、trigger。Qing 联动接入点的调研记录在
[Docs/integration-points.md](Docs/integration-points.md)。
