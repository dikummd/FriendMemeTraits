# 朋友梗特性合集

> **这是一个附属模组**，专门给《青的更多特性2》做特性包。
> 单独装上没有意义——本模组的稀有度、标签、羁绊全部托管在《青的更多特性2》里，
> 必须先装并启用它（还有它的依赖 Harmony）才能正常游玩。

把朋友之间的梗做成环世界（RimWorld）特性，目前收录三个特性、一个主动技能、一个附属羁绊。
随缘更新，支持 1.7。

**必需依赖**：Harmony · 青的更多特性2

## 特性

| 特性 | 稀有度 | 一句话 | 代价 |
| --- | --- | --- | --- |
| 无限疯太阳能员工 | R | 夜里太阳能板满功率发电 | 白天犯困、社交变差 |
| 随叫随到 | B | 答应得飞快，就是不来 | 右键派活有 20% 概率鸽 |
| 看我剑魔一打五 | UR | 主动嘲讽 8 格敌人；越打越猛，能吸血、能不死 | 大灭期间被打倒会「社死」 |

### 无限疯太阳能员工

以前在「无限疯太阳能板公司」上班，公司口号是“太阳不下班，我们不下班”。他至今没搞懂晚上是怎么发出来的电，
但只要他在场，太阳能板到了夜里也照样满功率运转。

- **夜里满功率**：地图上有带此特性的人时，太阳能板夜里也能满功率发电；被屋顶盖住的部分照样不发电。
- **白天犯困**：天不黑时，工作速度 -20%、研究速度 -15%，并获得 -3 心情「白天犯困」。
- **嘴太碎**：社交影响力 -20%、谈判能力 -15%、贸易价格改善 -8%。

### 随叫随到

约他去做点什么，他总是回得特别爽快：「随叫随到，马上，8点来。」人确实也来了，只不过是下辈子那个8点。

- **放鸽子**：玩家手动右键派活时，有 20% 的概率只回一句「马上到」，然后不接这个活。
- **急事不鸽**：救援、治疗、救火之类的急事照常执行。

### 看我剑魔一打五

> “你能再表演一下那个吗？”
> “还要来吗？”
> “对，就那个，快点！”
> “看我剑魔一打五！”

喊完台词，他确实冲在最前面，也确实是最先被抬走的那个。

- **【主动】** 点技能「看我剑魔一打五」：嘲讽 8 格内所有敌人优先攻击自己，持续 2 小时（冷却 3 天；附近没有敌人也能用）。
- **【背水】** 大灭期间，8 格内每有 1 个未倒下的敌人，叠 1 层背水：近战伤害 +12%、受到的伤害 -4%，最多 5 层（叠满近战 ×2.24、受伤 ×0.56）。
- **【嗜血】** 大灭期间，近战命中回复 3 点生命值 + 本次伤害的 20%（单次最多 20）。
- **【不死】** 背水叠满时，第一次致命伤改为保留 1 点生命值并无敌 3 秒；随后清空背水，本次大灭不再获得背水。每次大灭仅触发一次。
- **【乘胜追击】** 大灭期间每亲手击倒 1 个敌人，剩余时间 +6 分钟（最多回满 2 小时）。
- **翻车收尾**：大灭期间被打倒，10 格内其他己方殖民者获得 +4 心情「AHAHAHAHA」，持续 1 天；
  自己被救醒后获得 -6 心情「社死」，持续 2 天。

## 附属内容：青的更多特性2

- **稀有度 / 标签**：三个特性分别由青的 UR / B / UR 档稀有度接管，都挂在「好友梗」标签池下。
- **滑稽特遣队**：青的附属羁绊，目前成员是上面三个特性。效果还在挖坑。

## 安装

1. 订阅 [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) 和
   [青的更多特性2](https://steamcommunity.com/sharedfiles/filedetails/?id=3660313939)。
2. 把本模组放进 `RimWorld/Mods/FriendMemeTraits`，或在工坊订阅。
3. 加载顺序：Harmony → 青的更多特性2 → 朋友梗特性合集。

## 从源码构建

需要 .NET SDK 10、RimWorld 本体、Harmony 和青2（工作坊）。

```powershell
# 只编译
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 编译并复制到 RimWorld/Mods
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Deploy
```

自定义路径：

```powershell
.\build.ps1 -RimWorldDir 'D:\SteamLibrary\steamapps\common\RimWorld' `
            -WorkshopRoot 'D:\SteamLibrary\steamapps\workshop\content\294100' -Deploy
```

产物：

- `1.7/Assemblies/FriendMemeTraits.dll` —— 主程序集（特性逻辑、补丁）
- `1.7-QingCompat/Assemblies/FriendMemeTraits.QingCompat.dll` —— 青2 附属程序集

## 目录结构

```
FriendMemeTraits/
├─ 1.7/                    本体：Defs（特性、状态、心情、技能）、装配件、纹理
├─ 1.7-QingCompat/         青2 附属内容：稀有度/标签/羁绊补丁、附属程序集
├─ About/                  Mod 元数据与图标
├─ Languages/English/      英文翻译（DefInjected）
├─ Source/                 主程序集源码（C#）
├─ Source.QingCompat/      附属程序集源码（C#）
├─ Textures/FriendMeme/    技能图标
├─ build.ps1               构建 / 部署脚本
└─ LoadFolders.xml         版本目录声明
```

## 致谢

- [青的更多特性2](https://steamcommunity.com/sharedfiles/filedetails/?id=3660313939) 的青茗、trigger：羁绊、稀有度、标签这套东西是借他们的，没有这个模组就没有本模组的附属内容。
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) 的 pardeike：这模组离不开它。
- RimWorld 和 Ludeon Studios，还有一起想梗的各位朋友。
