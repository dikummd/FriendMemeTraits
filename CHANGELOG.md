# 更新日志

## 未发布

### 重点

- **看我剑魔一打五** 升到 **UR** 档（稀有度、描述、翻译同步）：
  - **【背水】** 大灭期间，8 格内每有 1 个未倒下的敌人：近战伤害 +12%、受到的伤害 -4%，最多叠 5 层（满层近战 ×2.24、受伤 ×0.56）。
  - **【嗜血】** 大灭期间近战命中回复 3 点生命 + 本次实际伤害的 20%，单次最多 20（只治自己能愈合的伤）。
  - **【不死】** 背水满 5 层时，第一次会倒地/死亡的伤害改为保留 1 点生命 + 3 秒无敌（新状态「不灭」），清空背水且本次大灭不再叠背水；每次大灭只触发一次。
  - **【乘胜追击】** 大灭期间每亲手击倒一个敌人，大灭剩余时间 +6 分钟，最多回满 2 小时。
- 180 tick（3 秒）的无敌期间所有伤害被吸收；「不死」没被触发就照旧倒地 →「AHAHAHAHA」/「社死」照常生效。
- 【嗜血】实际回上血时会在头顶飘一行绿色「嗜血 +N」，N 是这一刀真正回上的生命值。

### 画面特效（方案 A：零新素材，全用原版 Fleck / Effecter）

- 新增 `OneVsFiveFx.cs`：
  - 开大瞬间：橙色 `ExplosionFlash` 爆闪 + `ThrowFireGlow` 火光 + `ThrowHeatGlow` 热浪 + 4 团 `ThrowDustPuff` 烟尘 + 震屏 `DoShake(0.25, 60)`。
  - 背水叠层：飘字「背水 ×N」+ 火光 + `MicroSparks`；叠满 5 层再爆闪一下 + 轻震屏。
  - 背水期间每 0.5 秒（30 tick）一点 `FireGlow` + `MicroSparks`，5 层时额外 `HeatGlow`。
  - 「不死」：金色「不死！」+ 大爆闪 + 火光/热浪 + `DoShake(0.45, 90)`；有 Anomaly 时附 `EffecterDefOf.DeathRefusalUse`（维持 120 tick）。
  - 「乘胜追击」：目标位置橙色爆点 + 火光/火花。

### 自制特效接入（`Textures/FriendMeme/Fx/` + `1.7/Defs/Flecks/FriendMeme_OneVsFive_Fx.xml`）

- 新增 3 个 FleckDef（`ParentName="FleckBase"`，`Graphic_Fleck` + `MoteGlow`）：`FRIENDMEME_Fx_Slash`、`FRIENDMEME_Fx_Ring`、`FRIENDMEME_Fx_Crack`；贴图 512×512 RGBA，颜色已烘进 PNG。
- **Slash**（选定的「一字切」）：【嗜血】命中时在目标位置放，方向取「攻击方向 + 90°」横切，再随机 ±22°、随机缩放 0.92–1.15。
- **Ring**：开大时放（scale 1），背水叠满 5 层时再放一个小的（scale 0.8）；FleckDef 带 `growthRate 0.9` 向外扩散。
- **Crack**：触发「不死」时脚下放（scale 1.2），「乘胜追击」时目标位置放（scale 0.8，随机旋转）。
- 原版 Fleck/震屏那一层保留，只是叠上新贴图。

### 修复

- 「乘胜追击」的击杀路径：原先挂在 `Pawn.Kill` 之后，跑完时目标已 `Destroyed`，`HostileTo` 恒为 false，直接打死敌人拿不到续时。改为在 `Pawn.Kill` 前缀里判定并记功（击倒仍走 `MakeDowned` 后缀）。
- 「嗜血」的击杀回血：原先在 `ApplyMeleeDamageToTarget` 的 Postfix 里才检查 `victim.HostileTo(caster)`，一刀打死敌人时 victim 已 `Destroyed`，同样恒为 false，击杀那一刀不回血。敌意/状态检查挪到 Prefix（`__state`），Postfix 只按 `totalDamageDealt` 回血。
- 「嗜血」在 Combat Extended 下不触发：CE 自带 `CombatExtended.Verb_MeleeAttackCE`（继承 `Verb_MeleeAttack` 而非 `Verb_MeleeAttackDamage`）并重写了 `ApplyMeleeDamageToTarget`，原来挂在原版类上的补丁永远不被调用。新增 `Patch_VerbMeleeAttackCE_OneVsFiveLifesteal.cs`，用 `[HarmonyPatch]` + `TargetMethod()` 反射找 CE 的类型/方法（没装 CE 时 `Prepare()` 返回 false 自动跳过，主程序集不引用 CE），回血计算与原版共用 `IsLifestealHit` / `ApplyLifestealIfHit`。

## 0.2.0

### 新增

- **看我剑魔一打五**（R）：主动技能「大灭」，嘲讽 8 格内敌人 2 小时；期间近战伤害 ×1.4、受到伤害 ×0.7。
  被打倒时周围殖民者 +4 心情「AHAHAHAHA」，自己被救醒后 -6 心情「社死」。
- 技能图标（红色渐变横剑 + 怒吼脸）与英文翻译。

### 变更

- 特性描述按青的写法重写：小故事 + 绿色【效果】块。
  - 无限疯太阳能员工补上了白天犯困与社交负面效果说明。
  - 随叫随到写明是右键派活才会鸽。
  - 看我剑魔一打五的【主动】并入效果块，写明点技能按钮、冷却 3 天、没敌人也能用。
- README、About、工坊描述同步。

### 修复

- 「社死」改为被救醒后才获得（原来倒地瞬间就加，和描述不符）。
- 「AHAHAHAHA」只给 10 格内的己方殖民者（原来同阵营的人类生物也会笑）。
- 嘲讽后敌人不会隔墙、超射程或无视自身过滤条件地强行锁定施法者。

## 0.1.x

- **无限疯太阳能员工**（R）：夜里太阳能板满功率发电；白天犯困、社交变差。
- **随叫随到**（B）：右键派活 20% 概率鸽；救援、治疗、救火等急事不鸽。
- 滑稽特遣队羁绊（成员：无限疯太阳能员工、随叫随到、看我剑魔一打五）。
- 青的更多特性2 附属内容：R / B 稀有度、好友梗标签、羁绊状态。
