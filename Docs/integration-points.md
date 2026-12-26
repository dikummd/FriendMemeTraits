# 青的更多特性2 可扩展点速查（基于 2.7 / 1.7 DLL 反编译）

调研对象：`A:\steam\steamapps\workshop\content\294100\3660313939\1.7\Assemblies\QING_Traits.dll`
（程序集 `QING_Traits, Version=1.0.0.0`，`net10.0`，命名空间根 `QING_Traits`）。
以下是 2026-12 时点该 DLL 的接口面与行为；主模组更新后请以新 DLL 为准。

> 标 **public** 的可以直接写 C# 引用；标 **internal** 的不要直接调用（只能反射，易碎）。
>
> **怎么读这份文档**：这里的 Qing 类型只能在 `1.7-QingCompat/` 条件分支里用（该目录只在
> `Qing.More.Traits2` 激活时加载）。主目录 `1.7/`、`Source/` 必须保持完全不引用 `QING_Traits`，
> 否则没装 Qing 的玩家会加载失败。

---

## 1. TraitWorker：官方风格的特性逻辑入口

### public 基类 `QING_Traits.TraitWorkerBase`

可被重写的方法（签名照抄 `TraitWorkerBase.cs`）：

```csharp
public virtual void OnAddTrait(Pawn pawn, Trait trait)
public virtual void OnRemoveTrait(Pawn pawn, Trait trait)
public virtual void OnKill(Pawn pawn, Trait trait, Nullable dinfo)
public virtual void OnResurrected(Pawn pawn, Trait trait)
public virtual void Tick(Pawn pawn, Trait trait)
public virtual void TickRare(Pawn pawn, Trait trait)
public virtual void TickLong(Pawn pawn, Trait trait)
public virtual void OnMoodOffsetCalculated(Pawn pawn, Trait trait, Thought thought, ref float offset)
```

`TraitWorkerBase` 里还声明了这些虚方法，但 **2.7 的 `TraitWorkerDispatch` 并没有任何调用方**：

```
OnSpawn, OnDealDamage, OnTakeDamage, OnGainHediff, OnRemoveHediff, OnSkillInterval,
OnIncidentExecuted, OnQuestEnd, OnIngest, OnInteraction, OnCastPsycast,
OnRecruited, OnRelationshipChanged
```

其中前 8 个在 `TraitWorkerDispatch` 上标了 `[Obsolete("尚未接入补丁")]`（反编译结果）。
也就是说，重写它们目前不会收到回调——需要自己在 QingCompat 里 Harmony 挂点后再转调，或者等主模组接入。

### public 特性

```csharp
[TraitWorkerFor("FRIENDMEME_MyTrait")]              // public class TraitWorkerForAttribute(string traitDefName)
[TraitWorkerTick(TickGroup.TickRare)]               // public class TraitWorkerTickAttribute(TickGroup group)
public enum TickGroup { None, Tick, TickRare, TickLong }
```

### 自动注册机制（internal `TraitWorkerRegistry`，[StaticConstructorOnStartup]）

- 启动后扫描 `GenTypes.AllSubclassesNonAbstract(typeof(TraitWorkerBase))`（所有已加载程序集）；
- 只要 Worker 类带 `[TraitWorkerFor(posixDefName)]` 且 TraitDef 存在，就自动登记；**不需要写注册代码**；
- Worker 类必须 `public`、非 `abstract`、有公共无参构造（`Activator.CreateInstance`）；
- 同一个 TraitDef 注册第二个 Worker 会告警并覆盖旧注册；
- TraitDef 不存在（例如带 `MayRequire` 的 DLC 未加载）会记一条「已跳过注册」；
- 带 `[TraitWorkerTick(...)]` 的 Worker 会把对应的 TraitDef 放进 Tick / TickRare / TickLong 三张调度表，
  `GameComponent_TraitWorkerTicker` 负责按组调度；TickRare 约 250 tick（约 4 秒），TickLong 约 2000 tick。
- 已接入的派发点只有：`TraitAddedEvent` / `TraitRemovedEvent` 处理器 → OnAddTrait / OnRemoveTrait；
  死亡/复活 → OnKill / OnResurrected；`GameComponent_TraitWorkerTicker` → Tick / TickRare / TickLong；
  `PatchManager_Event` 的心情计算 → OnMoodOffsetCalculated。

因此主模组自己添加特性（数据包、提取剂、事件三选一……）都会走到 Worker；
用原版 `pawn.story.traits.GainTrait(...)` 添加时，主模组对 TraitSet 的 Harmony 补丁同样会发出事件（它自己的途径也全用 GainTrait）。

---

## 2. 稀有度系统

### public XML 扩展 `QING_Traits.TraitRaritySystem.TraitRarityExtension : DefModExtension`

```csharp
public RarityType rarity = RarityType.N;
public bool applyCommonality = true;
public bool applyMarketValue = true;
```

```csharp
public enum RarityType { Unset, B, N, R, SR, SSR, UR }
```

XML 写法（`Class` 必须写全名）：

```xml
<modExtensions>
  <li Class="QING_Traits.TraitRaritySystem.TraitRarityExtension">
    <rarity>SR</rarity>
    <applyCommonality>false</applyCommonality>
    <applyMarketValue>false</applyMarketValue>
  </li>
</modExtensions>
```

行为（`TraitColorLoader.ApplyRaritySettings`）：

- 稀有度决定特性 label 的颜色（`TraitRarityDef` 的 `colorHex`）、所属稀有度池（数据包/磁盘等按档位抽取）。
- `applyCommonality = true`（默认）：把你的特性的 commonality 改成档位默认值——
  B 0.15 / N 0.6 / R 0.2 / SR 0.1 / SSR 0.03 / UR 0.001。
- `applyMarketValue = true`（默认）：把价格偏移改成档位默认值——B -0.3 / N 0 / R +0.3 / SR +0.6 / SSR +1.0 / UR +1.5。
- 不想被覆盖就两个都写 `false`，自己写 `<commonality>` 和 `marketValueFactorOffset`。
- 只有显式挂了 `TraitRarityExtension` 的特性、或出现在 `TraitRarityListDef.traitDefNames` 的特性才会被染色/改档；
  2.7 的 XML 里没有 `TraitRarityDefaultDef`，**没标注的其他 Mod 特性 = Unset，不染色、commonality 不动**。
- 还有一种批量声明：`QING_Traits.TraitRaritySystem.TraitRarityListDef`（`rarity`、`traitDefNames`、两个 apply 开关）。
- 注意主模组设置页的「特性列表」里会重新读取/改写这些 commonality；玩家在设置里单独调过的值优先。

模板 `FRIENDMEME_Template` 的写法（见 `1.7-QingCompat/Patches/FriendMeme_QingCompat_Traits.xml`）：
`rarity=N` + 两个 apply 都 `false` + `commonality=0` → 染成 N 档颜色但不会自然生成。
`PatchOperationAddModExtension` 会把这两个扩展补到 `1.7/Defs/TraitDefs/FriendMeme_Traits_Template.xml` 的 TraitDef 上。

---

## 3. 标签与特性池

### public XML 扩展 `QING_Traits.TraitPool.TraitPoolTagsExtension : DefModExtension`

```xml
<modExtensions>
  <li Class="QING_Traits.TraitPool.TraitPoolTagsExtension">
    <tags>
      <li>FRIENDMEME_TraitTag_Meme</li>   <!-- 值必须是标签 defName -->
    </tags>
  </li>
</modExtensions>
```

### public Def 类

- `QING_Traits.TraitPool.QING_TraitTagDef : Def`
  - 字段：`colorHex`（如 `#5FB3A1`）、`iconPath`、`traitDefNames`（也支持 `"defName:degree"`）、`displayPriority`
  - 每个标签自动生成虚拟池 key：`QING_Pool_Tag:<标签 defName>`
- `QING_Traits.TraitPool.QING_PoolDef : Def`
  - `allOf`（AND）、`anyOf`（OR；空表示不限制）、`noneOf`（全部不满足）
  - `tags`、`allowDegreeSplit = true`、`userToggleable = true`、`showInTraitFilter = true`
- 池过滤器（`allOf`/`anyOf`/`noneOf` 的 `<li Class="...">`）：
  `TraitPoolFilter_Prefix`（`prefixes`）、`TraitPoolFilter_DefName`、`TraitPoolFilter_DefClass`、
  `TraitPoolFilter_Tag`、`TraitPoolFilter_Rarity`、`TraitPoolFilter_RarityDeclared`、
  `TraitPoolFilter_Commonality`（`min`）、`TraitPoolFilter_Not`（`inner`）、`TraitPoolFilter_PoolRef`。

### 内置池的关键事实（`1.7/Defs/TraitPool/Qing_TraitPoolDefs.xml`）

| 池 key | 内容 |
| --- | --- |
| `QING_Pool_All` | 全游戏所有 TraitDef |
| `QING_Pool_QING` | **defName 以 `QING_` 开头**的特性（不含 `FRIENDMEME_`！） |
| `QING_Pool_QINGEnabled` | 上面的子集，commonality > 0 |
| `QING_Pool_Vanilla` | 排除 `QING_` 前缀的其余特性 |
| `QING_Pool_Rarity_B` … `_UR` | 按 `TraitRarityExtension` / RarityList 标注的稀有度筛选（见 `Qing_TraitRarityPools.xml`） |

所以本模组使用 `FRIENDMEME_` 前缀时：

- 会被「全游戏特性池」、按稀有度的池、以及自己的标签池/前缀池覆盖到；
- 不会被主模组的「仅 QING 特性」池当作亲儿子。若要被那些只认 `QING_` 的池收入，
  要么 defName 改成 `QING_` 前缀（有撞名风险），要么在别的池/过滤器上做整合。

---

## 4. 事件总线（public，但注册时机需要 Harmony）

命名空间 `QING_Traits.EventBus`。`Qing_EventManager : GameComponent`：

```csharp
public static Qing_EventManager Instance { get; private set; }
public void RegisterHandler<T>(IEventHandler handler) where T : IGameEvent
public void TriggerEvent<T>(T gameEvent) where T : IGameEvent
public void TriggerEventImmediately<T>(T gameEvent) where T : IGameEvent
```

```csharp
public interface IEventHandler { void HandleEvent(IGameEvent gameEvent); }
public interface IGameEvent { EventKey GetDeduplicationKey(); }
```

公开事件类（均在 `QING_Traits.EventBus`）：

| 事件 | 公开成员 |
| --- | --- |
| `TraitAddedEvent` | `Pawn Pawn`、`Trait Trait` |
| `TraitRemovedEvent` | `Pawn Pawn`、`Trait Trait` |
| `PawnKilledEvent` | `Pawn Pawn`、`Nullable DamageInfo`、`Pawn Killer` |
| `PawnResurrectedEvent` | `Pawn Pawn` |
| `PawnSpawnedEvent` | `Pawn Pawn`、`Map Map`、`bool RespawningAfterLoad` |
| `PawnCounterEvent` | `Pawn Pawn`、`CounterType CounterType`、`float Delta`、`Pawn Victim` |

`TriggerEvent` 是入批处理队列，随后由 `Qing_EventManager` / `GameComponent` 的 tick 批次派发；
`TriggerEventImmediately` 直接同步调用已注册处理器（主模组内部用）。

**注册时机**：主模组自己的处理器是在 `Qing_EventManager.FinalizeInit()` 里注册的（还有 `StartedNewGame`/`LoadedGame` 里补 Instance）。
本模组的 QingCompat 分支在 `Source.QingCompat/Events/QingEventBridgePatch.cs` 用 Harmony Postfix `FinalizeInit` 后注册，
并用 `ConditionalWeakTable<Qing_EventManager, object>` 防止同一 manager 重复登记。
这是一个官方没提供公开 register 入口、但可用 Harmony 稳稳接入的扩展点。

建议：处理器里不要抛异常、不要做重活；事件可能按批在 tick 中处理。`TraitAddedEvent` 同时也会触发 Worker 的 `OnAddTrait`，
两者二选一即可（Worker 更简单，还能拿到 Tick）。

---

## 5. 其他可用 / 只读的 public 接口

- `public static Qing_ModSettings Qing_Mod.Settings`（在 `QING_Traits.Qing_Mod`）
  - 可以读主模组的设置（例如 `ShowDebugLog`、开关、概率等），但**不要随意改**；`ApplySettings()` 等是 public 可调用但会影响全局。
- `public static int Qing_Mod.GetRandomDegree(TraitDef def, Pawn pawn = null)`
  - 主模组按权重抽该特性的 degree 的随机数工具。
- `public class Qing_Mod : Mod` —— 主模组设置页本体；不要 new。
- `public class QING_EventDef` 等自定义 Def 在 `QING_Traits.EventSystem`，都是 public 可被 XML 使用。
- public 的 TraitPool / Rarity 类见上；其余大量类型是 internal，见下。

---

## 6. internal —— 能用反射但不要依赖

`TraitWorkerRegistry`、`TraitWorkerDispatch`、`TraitPoolRegistry`、`TraitColorLoader`、`TraitRarityDefCache`、
`PatchRegistry`、`PatchAssembler`、`Qing_TraitManager`、`Qing_TraitCache`、`Qing_EventCacheManager`、
`GameComponent_TraitWorkerTicker` 等均是 internal（部分还是私有嵌套类）。

确实需要时可以 `AccessTools.TypeByName("QING_Traits.Xxx")` 或反射 `Assembly.GetType`，但：

- 主模组每个版本都会重排/收紧访问级别（2.7 更新日志明确提到「大量内部实现类型由 public 收紧为 internal」）；
- 不要写 `using QING_Traits; internalType...` 直接引用——编译不过；
- 不要抢注主模组的 Harmony id `Q.M.Patch`；本模组主程序集用 `wawuren.friendmemetraits`，
  QingCompat 用 `wawuren.friendmemetraits.qingcompat`（两个独立 Harmony 实例）。

---

## 7. 启动顺序 / 生命周期备忘

1. RimWorld 计算每个 Mod 的加载目录：主模组是 `/`、`1.7`，并在 `Qing.More.Traits2` 激活时追加 `1.7-QingCompat`
   （`LoadFolders.xml` 的 `IfModActive`；不会加载未激活的条件目录）→ 加载所有 Def 与补丁 → `DefDatabase` 解析；
   `TraitRarityExtension` 等按 `Class=` 实例化。
2. `[StaticConstructorOnStartup]` 类型依次跑静态构造：
   - Qing 的 `TraitWorkerRegistry` 在此时扫描并注册所有 Worker（包括 QingCompat 程序集里的，因为它已被加载）；
   - 主模组 `PatchRegistry` 打自己的补丁（Harmony id `Q.M.Patch`）；
   - 本模组 `FriendMemeBootstrap` 给主程序集（`wawuren.friendmemetraits`）打补丁（目前没有补丁类）；
   - 只有在 Qing 激活时，`QingCompatBootstrap` 才会加载并给 QingCompat 程序集打补丁
     （`wawuren.friendmemetraits.qingcompat`，找到 `QingEventBridgePatch`）。
3. 进入游戏并 `FinalizeInit`：
   - `Qing_EventManager.FinalizeInit` 注册主模组自己的六个事件处理器 + 预热 TraitEventRoutes；
   - 我们的 Postfix 紧跟其后注册 `TemplateTraitEventHandler`，只处理 `TraitAddedEvent`。
4. 主模组 `Qing_Mod` 构造函数里 `LongEventHandler.ExecuteWhenFinished`：
   `Qing_ModSettings.EnsureInitialized()`（记录原始 commonality/label）→ `TraitColorLoader.ApplyRaritySettings()`（染色/改档）→ `Settings.ApplySettings()`。
   若你在**游戏运行中最开始**就改了 Def 的 commonality，需注意这三步会重算。
5. 读档：`GameComponent_*`、`Qing_EventManager` 的 `LoadedGame` 重新设 Instance；Worker 的 ConditionalWeakTable 内存状态不跨存档保留（这是主模组设计）。

若要写自己的 `GameComponent` / `MapComponent`，没有公开注册 API，需要 Harmony 挂原版 `Game.FillComponents` 等方式——
本骨架暂未引入这种组件（以免空转开销），需要时再加。

### 没装 Qing 时到底少了什么

| 内容 | 没有 Qing | 有 Qing（QingCompat 条件加载） |
| --- | --- | --- |
| `FRIENDMEME_Template` 特性本体（work speed +2%，commonality 0） | ✅ 有 | ✅ 有 |
| 原版外观 / 原版 trait 面板 | ✅ 正常显示 | ✅ 正常显示 |
| 稀有度档位/颜色、Rarity 池 | ❌ 不参与（Unset，不染色） | ✅ N 档（由补丁挂 `TraitRarityExtension`） |
| `FRIENDMEME_TraitTag_Meme` 标签与 `FRIENDMEME_Pool_Meme` 池 | ❌ 无 | ✅ 有 |
| TraitWorker 回调、`TraitAddedEvent` 订阅 | ❌ 无（DLL 不加载） | ✅ 有 |
| Mod 设置页 / 详细日志 | ✅ 有 | — |

这就是「独立主模组 + 可选联动」的边界：**没有任何 Qing 类型出现在 `1.7/` 与 `Source/`**。
检查方法：反编译/字符串搜索 `FriendMemeTraits.dll`，不应出现 `QING_Traits`、`Qing_EventManager`。

---

## 8. 反编译来源

为调研临时解压/反编译到工作区的 `_analysis/QING_Traits_1.7/`（不在交付的 Mod 内，可删）。
关键文件：

- `QING_Traits/TraitWorkerBase.cs`、`TraitWorkerRegistry.cs`、`TraitWorkerDispatch.cs`、`TraitWorkerForAttribute.cs`、`TraitWorkerTickAttribute.cs`、`TickGroup.cs`
- `QING_Traits.TraitRaritySystem/TraitColorLoader.cs`、`TraitRarityExtension.cs`、`RarityType.cs`、`TraitRarityDef.cs`
- `QING_Traits.TraitPool/TraitPoolRegistry.cs`、`QING_PoolDef.cs`、`QING_TraitTagDef.cs`、`TraitPoolTagsExtension.cs`、`TraitPoolFilter_*.cs`
- `QING_Traits.EventBus/Qing_EventManager.cs`、`TraitAddedEventHandler.cs`、`TraitAddedEvent.cs`、`IEventHandler.cs`
- `QING_Traits/Qing_Mod.cs`、`Qing_ModSettings.cs`

---

## 9. 羁绊（TraitBond）接入：本模组的实际用法

「滑稽特遣队」用的是 Qing 的通用羁绊组件，不需要改 Qing 的源码，也不需要注册到任何全局列表。

### 1) 特性 → Hediff：`QING_Traits.TraitHediffExtension`（public）

```csharp
public class TraitHediffExtension : DefModExtension
{
    public List<HediffApplicationConfig> hediffApplications; // 字段默认 new List<...>()
}

public class HediffApplicationConfig
{
    public HediffDef hediffDef;
    public bool applyImmediately = true;   // 默认立刻赋予
    public bool applyOnce;                 // 默认每次获得特性都同步
    public bool affectSelf = true;         // 默认给自己
    // 还有 durationTicks=-1、removeAfterDeath=true 等，见 HediffApplicationConfig.cs
}
```

XML（`1.7-QingCompat/Patches/FriendMeme_QingCompat_Traits.xml` 里对 `FRIENDMEME_InfiniteSolarStaff` 的那段）：

```xml
<li Class="QING_Traits.TraitHediffExtension">
  <hediffApplications>
    <li>
      <hediffDef>FRIENDMEME_Bond_ClownTaskForce</hediffDef>
    </li>
  </hediffApplications>
</li>
```

主模组对「特性获得/移除」的 Harmony 钩子 → `TraitHediffUtility.SyncTraitAdded/OnTraitRemoved` →
按 `TraitHediffExtension.hediffApplications` 增删由 `HediffComp_TraitSource` 标记来源的 Hediff。实测请以游戏内为准。

### 2) 羁绊 Hediff：`QING_Traits.HediffCompProperties_QING_TraitBond`（public）

```csharp
public class HediffCompProperties_QING_TraitBond : HediffCompProperties
{
    public TraitBondMode mode;                 // MultiTrait / SingleTrait
    public List<string> bondTraits;            // MultiTrait：成员特性 defName 列表
    public string singleTraitDefName;          // SingleTrait：唯一成员 defName
    public int checkIntervalTicks = 5000;      // 检查间隔
    public List<BondStageConfig> stages;       // 等级门槛与对应 severity
    public bool showMessage = true;
    public string highlightColor = "0,255,0";
}

public class BondStageConfig
{
    public int minTraitCount;
    public float severity;                     // 必须对应 HediffDef/stages 里某阶段的 minSeverity
    public string messageKey / message;        // message 优先
    public MessageTypeDef messageType;         // 空则 PositiveEvent
    public string descriptionKey / description;// description 优先
}
```

实际计数（`GlobalBondScanCache` / `HediffComp_QING_TraitBond`）：

- 只统计地图上的 `map.mapPawns.FreeColonists`（自由殖民者，奴隶/囚犯/访客不算），跳过被压制的特性（`Trait.Suppressed`）；
- **MultiTrait 模式数的是「出现了多少种不同的成员特性」**，不是人数；同一种特性带多个也只得 1。
  实现上是给每个成员特性尝试匹配一个持有者（二分图匹配），所以 `bondTraits` 里重复写也没用；
- 非殖民者持有该羁绊 Hediff 时，count 直接记 1；
- `count == 0` 时会被抬到 1，所以「有 Hediff 但没成员」也会落到最低阶段；
- 选 `stages` 中满足 `minTraitCount <= count` 的最高一项的 `severity`，强制 `≥0.01`；
  再让 Hediff 自身的 `<stages><li><minSeverity>…` 显示对应 label 与属性/效果。
- `CompPostPostAdd` 只设 severity；首次 `CompPostTick` 才 `CheckStageChanges`，
  且 `showMessage=true` 时最高阶段编号大于当前 `-1` 会尝试发阶段消息（阶段没写 message 就不发）。

### 3) 本模组当前实例

| 项 | 值 |
| --- | --- |
| 羁绊 HediffDef | `FRIENDMEME_Bond_ClownTaskForce`「滑稽特遣队」 |
| 文件 | `1.7-QingCompat/Defs/HediffDefs/FriendMeme_QingCompat_Bonds.xml` |
| 模式 | `MultiTrait` |
| 成员 `bondTraits` | `FRIENDMEME_InfiniteSolarStaff`（后续直接往列表追加） |
| 阶段 | 1 个：`minTraitCount=1`，`severity=0`；HediffDef 1 个 `minSeverity=0` 阶段，无 statOffsets 等效果 |
| 消息 | `showMessage=false`，阶段没写 message，不弹提示 |
| 当前效果 | 无（故意留空，等后续设计） |

要加效果：在 `HediffDef/stages` 对应阶段写 `statOffsets` / `statFactors` / `capMods` 等；
要加等级：同时加 `comps → stages` 的 `minTraitCount` + `severity` 和 HediffDef `stages` 的 `minSeverity`；
要做机制型效果：再在 `Source.QingCompat` 里写 Harmony 补丁或读取 `BondStageState`（internal，需反射）。
