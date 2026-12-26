# 朋友梗特性合集

把朋友之间的梗做成环世界（RimWorld）特性，随缘更新。现在支持 1.7。

## 特性

### 无限疯太阳能员工

> 以前在「无限疯太阳能板公司」上过班。不知道为什么，只要有他在，太阳能板晚上也能发电。

只要地图上有带这个特性的人，夜里的太阳能板就不会歇着，照样按满功率发电。屋顶挡住的还是不行。

副作用：

- **昼伏夜出**：白天全局工作速度 -20%，研究速度 -15%，心情 -3。晚上没这个惩罚。
- **走火入魔的推销员**：社交效果 -20%，谈判能力 -15%，贸易价格改善 -8%。

不装《青的更多特性2》也能玩。

### 滑稽特遣队

《青的更多特性2》里的羁绊，目前成员只有「无限疯太阳能员工」。效果以后再说，先挖个坑。

## 安装

把整个 `FriendMemeTraits` 文件夹丢进 `RimWorld/Mods`，在模组列表里勾上「朋友梗特性合集」。

需要 [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)。

装了 [青的更多特性2](https://steamcommunity.com/sharedfiles/filedetails/?id=3660313939) 的话，会自动多加载 `1.7-QingCompat`，给这个特性套上稀有度、标签和「滑稽特遣队」羁绊；没装也不影响本体的特性效果。

加载顺序：Harmony → 青的更多特性2 → 朋友梗特性合集。

## 自己编译

需要 RimWorld 1.7 和 .NET SDK 10。

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Deploy
```

路径默认是 `A:\steam\steamapps\...`。游戏或创意工坊不在这个盘的话，加 `-RimWorldDir` 和 `-WorkshopRoot` 指过去。

## 想改点什么

- 特性数值、文案：`1.7/Defs/TraitDefs/FriendMeme_Traits_SolarEmployee.xml`
- 夜间发电的判定：`Source/Features/SolarEmployee/`
- 和青2联动的稀有度、标签、羁绊：`1.7-QingCompat/Patches/FriendMeme_QingCompat_Traits.xml`
- 羁绊本体：`1.7-QingCompat/Defs/HediffDefs/FriendMeme_QingCompat_Bonds.xml`

暂时定的数：特性自然生成权重 0.2；青2 里是 R 档；地图上任何阵营的活人都能触发；屋顶照旧挡光；昼伏夜出按当前天空亮度算，亮于 0.1 就算白天。

## 致谢

- [青的更多特性2](https://steamcommunity.com/sharedfiles/filedetails/?id=3660313939) 的青茗、trigger：羁绊、稀有度和标签这套东西是借他们的，没有这个模组就没有联动这部分。
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) 的 pardeike：这模组离不开它。
- RimWorld 和 Ludeon Studios，还有一起想梗的各位朋友。

## 其他

只支持 RimWorld 1.7。
