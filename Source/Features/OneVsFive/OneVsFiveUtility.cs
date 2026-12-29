using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「看我剑魔一打五」的公共工具：找敌人、挂状态、给敌人上「被嘲讽」，以及翻车后的笑声和社死。
/// 「大灭」状态和「被嘲讽」的 2 小时（5000 tick）持续时间交给 HediffDef 里的 HediffComp_Disappears。
/// </summary>
internal static class OneVsFiveUtility
{
    /// <summary>主动技能能嘲讽到的半径（格）。</summary>
    internal const float TauntRadius = 8f;

    /// <summary>翻车时，多远以内的队友会笑。</summary>
    internal const float LaughRadius = 10f;

    /// <summary>「背水」最多叠 5 层（8 格内每 1 个未倒下的敌人算 1 层）。</summary>
    internal const int MaxBackWaterStacks = 5;

    /// <summary>每 30 tick（0.5 秒）重数一次 8 格内的敌人。</summary>
    internal const int StackRefreshTicks = 30;

    /// <summary>「嗜血」每次近战命中的固定回血量。</summary>
    internal const float LifestealBase = 3f;

    /// <summary>「嗜血」按这一刀实际伤害的比例回血。</summary>
    internal const float LifestealDamagePercent = 0.20f;

    /// <summary>「嗜血」单次上限。</summary>
    internal const float LifestealMaxPerHit = 20f;

    /// <summary>「乘胜追击」每击倒一个敌人续的时间：250 tick = 6 游戏分钟。</summary>
    internal const int KillExtensionTicks = 250;

    /// <summary>大灭最长 2 游戏小时 = 5000 tick（续时间也不能超过它）。</summary>
    internal const int MaxStateTicks = 5000;

    /// <summary>「不死」触发后的无敌时间：3 秒 = 180 tick。</summary>
    internal const int CheatDeathInvulnerabilityTicks = 180;

    private const string StateHediffDefName = "FRIENDMEME_Hediff_OneVsFiveState";
    private const string PendingShameHediffDefName = "FRIENDMEME_Hediff_OneVsFivePendingShame";
    private const string UndyingHediffDefName = "FRIENDMEME_Hediff_OneVsFiveUndying";
    private const string TauntedHediffDefName = "FRIENDMEME_Hediff_Taunted";
    private const string LaughThoughtDefName = "FRIENDMEME_AHAHAHAHA";
    private const string SocialDeathThoughtDefName = "FRIENDMEME_SocialDeath";

    private static HediffDef stateHediffDef;
    private static HediffDef pendingShameHediffDef;
    private static HediffDef undyingHediffDef;
    private static HediffDef tauntedHediffDef;
    private static ThoughtDef laughThoughtDef;
    private static ThoughtDef socialDeathThoughtDef;

    internal static HediffDef StateHediffDef =>
        stateHediffDef ?? (stateHediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(StateHediffDefName));

    private static HediffDef PendingShameHediffDef =>
        pendingShameHediffDef ?? (pendingShameHediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(PendingShameHediffDefName));

    internal static HediffDef UndyingHediffDef =>
        undyingHediffDef ?? (undyingHediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(UndyingHediffDefName));

    internal static HediffDef TauntedHediffDef =>
        tauntedHediffDef ?? (tauntedHediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(TauntedHediffDefName));

    private static ThoughtDef LaughThoughtDef =>
        laughThoughtDef ?? (laughThoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(LaughThoughtDefName));

    private static ThoughtDef SocialDeathThoughtDef =>
        socialDeathThoughtDef ?? (socialDeathThoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(SocialDeathThoughtDefName));

    /// <summary>敌人必须是活的、没倒下的，并且和施放者在同一张地图上。</summary>
    private static bool IsTauntableEnemy(Pawn caster, Pawn other)
    {
        return other != null
            && other != caster
            && other.Spawned
            && !other.Dead
            && !other.Downed
            && other.Map == caster.Map
            && other.HostileTo(caster)
            && other.Position.InHorDistOf(caster.Position, TauntRadius);
    }

    /// <summary>主动技能生效：先给施放者挂上「大灭」，再把 8 格内的敌人挨个点名。</summary>
    internal static void StartPerformance(Pawn caster)
    {
        if (caster == null || !caster.Spawned)
        {
            return;
        }

        HediffDef stateDef = StateHediffDef;
        if (stateDef == null)
        {
            return;
        }

        // 正常有 3 天冷却，不会叠；这里防御一下极端情况下重复使用。
        Hediff existing = caster.health.hediffSet.GetFirstHediffOfDef(stateDef);
        if (existing != null)
        {
            caster.health.RemoveHediff(existing);
        }

        Hediff newState = HediffMaker.MakeHediff(stateDef, caster);
        caster.health.AddHediff(newState);
        (newState as Hediff_OneVsFiveState)?.RefreshBackWater(false);
        OneVsFiveFx.PlayCast(caster);
        ApplyTaunt(caster);
        MoteMaker.ThrowText(caster.DrawPos, caster.Map, "看我剑魔一打五！", 3f);
    }

    /// <summary>
    /// 给范围内的每个敌人挂一个「被嘲讽」Hediff。
    /// 它的 target 字段存着施放者，攻击目标选择补丁会读这个字段，让敌人先来砍施放者。
    /// </summary>
    private static void ApplyTaunt(Pawn caster)
    {
        HediffDef tauntDef = TauntedHediffDef;
        if (tauntDef == null)
        {
            return;
        }

        IReadOnlyList<Pawn> pawns = caster.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn enemy = pawns[i];
            if (!IsTauntableEnemy(caster, enemy))
            {
                continue;
            }

            // 如果本来就被别人嘲讽着，就直接换成新的嘲讽者。
            Hediff oldTaunt = enemy.health.hediffSet.GetFirstHediffOfDef(tauntDef);
            if (oldTaunt != null)
            {
                enemy.health.RemoveHediff(oldTaunt);
            }

            HediffWithTarget taunt = (HediffWithTarget)HediffMaker.MakeHediff(tauntDef, enemy);
            taunt.target = caster;
            enemy.health.AddHediff(taunt);

            // 已经盯上别人的敌人不会马上重新找目标；催它重新想一次，尽快转过头来砍施放者。
            enemy.jobs?.CheckForJobOverride();
        }
    }

    /// <summary>敌人是不是正被某个还有效的「大灭」施放者嘲讽。攻击目标补丁用这个挑目标。</summary>
    internal static Pawn GetTaunter(Pawn enemy)
    {
        if (enemy?.health?.hediffSet == null)
        {
            return null;
        }

        HediffDef tauntDef = TauntedHediffDef;
        if (tauntDef == null)
        {
            return null;
        }

        HediffWithTarget taunt = enemy.health.hediffSet.GetFirstHediffOfDef(tauntDef) as HediffWithTarget;
        if (taunt == null || !(taunt.target is Pawn caster))
        {
            return null;
        }

        // 施放者死了、倒了或者不在同一张地图上，就当作没嘲讽，让 AI 回到原来的目标选择。
        if (caster.Dead || caster.Downed || !caster.Spawned || caster.Map != enemy.Map)
        {
            return null;
        }

        if (!enemy.HostileTo(caster) || !HasState(caster))
        {
            return null;
        }

        return caster;
    }

    /// <summary>身上有没有还生效的「大灭」。</summary>
    internal static bool HasState(Pawn pawn)
    {
        HediffDef stateDef = StateHediffDef;
        return pawn?.health?.hediffSet != null
            && stateDef != null
            && pawn.health.hediffSet.GetFirstHediffOfDef(stateDef) != null;
    }

    /// <summary>拿到这个人身上的「大灭」状态（不是我们模组的状态类就返回 null）。</summary>
    internal static Hediff_OneVsFiveState GetState(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null)
        {
            return null;
        }

        HediffDef stateDef = StateHediffDef;
        if (stateDef == null)
        {
            return null;
        }

        return pawn.health.hediffSet.GetFirstHediffOfDef(stateDef) as Hediff_OneVsFiveState;
    }

    /// <summary>身上有没有「不灭」（不死触发后的 3 秒无敌）。</summary>
    internal static bool HasUndying(Pawn pawn)
    {
        HediffDef undyingDef = UndyingHediffDef;
        return undyingDef != null
            && pawn?.health?.hediffSet != null
            && pawn.health.hediffSet.GetFirstHediffOfDef(undyingDef) != null;
    }

    /// <summary>
    /// 「背水」：数一数施放者 8 格内有几个活着的敌人（最多数到 5 个就停）。
    /// 只看同一张地图、没死、没倒下、和施放者敌对的 Pawn。
    /// </summary>
    internal static int CountNearbyEnemies(Pawn caster)
    {
        if (caster?.Map == null || !caster.Spawned)
        {
            return 0;
        }

        IReadOnlyList<Pawn> pawns = caster.Map.mapPawns.AllPawnsSpawned;
        int count = 0;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn enemy = pawns[i];
            if (enemy == null || enemy == caster || enemy.Dead || enemy.Downed || enemy.Map != caster.Map)
            {
                continue;
            }

            if (!enemy.HostileTo(caster) || !enemy.Position.InHorDistOf(caster.Position, TauntRadius))
            {
                continue;
            }

            count++;
            if (count >= MaxBackWaterStacks)
            {
                break;
            }
        }

        return count;
    }

    /// <summary>
    /// 「嗜血」的前置判定（原版 Verb_MeleeAttackDamage 与 Combat Extended 的 Verb_MeleeAttackCE 共用）：
    /// 施放者必须活着、在场上、带大灭，目标是另一个活着的敌人。
    /// 必须在伤害之前判断——一刀打死后 victim 已 Destroyed，HostileTo 恒 false。
    /// </summary>
    internal static bool IsLifestealHit(Verb verb, LocalTargetInfo target)
    {
        Pawn caster = verb?.CasterPawn;
        Pawn victim = target.Pawn;
        return caster != null
            && victim != null
            && victim != caster
            && !caster.Dead
            && caster.Spawned
            && victim.HostileTo(caster)
            && GetState(caster) != null;
    }

    /// <summary>「嗜血」的 Postfix 入口（原版与 CE 共用）：有实际伤害、人还站着就按伤害回血。</summary>
    internal static void ApplyLifestealIfHit(Pawn caster, DamageWorker.DamageResult result, Pawn victim = null)
    {
        if (result == null || result.totalDamageDealt <= 0f)
        {
            return;
        }

        if (caster == null || caster.Dead || !caster.Spawned)
        {
            return;
        }

        ApplyLifesteal(caster, result.totalDamageDealt);

        if (victim != null)
        {
            OneVsFiveFx.PlaySlash(caster, victim);
        }
    }

    /// <summary>
    /// 「嗜血」：一次近战命中之后，按这一刀实际打掉的伤害（totalDamageDealt）给施放者自己回血。
    /// 回血量 = min(20, 3 + 0.2 × 伤害)，只治自己能愈合的伤（照青的 TryLifeSteal 写法：
    /// 先随机挑一条伤，剩下的量再按顺序分给其它伤）。
    /// </summary>
    internal static void ApplyLifesteal(Pawn caster, float damageDealt)
    {
        if (caster?.health?.hediffSet == null || damageDealt <= 0f)
        {
            return;
        }

        float healBudget = Mathf.Min(LifestealMaxPerHit, LifestealBase + damageDealt * LifestealDamagePercent);
        if (healBudget <= 0f)
        {
            return;
        }
        float remaining = healBudget;

        List<Hediff_Injury> injuries = new List<Hediff_Injury>();
        caster.health.hediffSet.GetHediffs<Hediff_Injury>(
            ref injuries,
            x => HediffUtility.CanHealNaturally(x) || HediffUtility.CanHealFromTending(x));
        if (injuries.Count == 0)
        {
            return;
        }

        Hediff_Injury first = injuries.RandomElement();
        float before = first.Severity;
        first.Heal(remaining);
        remaining -= before - first.Severity;

        if (remaining > 0.01f && injuries.Count > 1)
        {
            for (int i = 0; i < injuries.Count && remaining > 0.01f; i++)
            {
                Hediff_Injury injury = injuries[i];
                if (injury == first || injury.Severity <= 0f)
                {
                    continue;
                }

                float injuryBefore = injury.Severity;
                injury.Heal(remaining);
                float healed = injuryBefore - injury.Severity;
                if (healed > 0f)
                {
                    remaining -= healed;
                }
            }
        }

        float totalHealed = healBudget - remaining;
        if (totalHealed > 0.01f && caster.Spawned)
        {
            MoteMaker.ThrowText(caster.DrawPos, caster.Map, "嗜血 +" + Mathf.RoundToInt(totalHealed), new Color(0.45f, 1f, 0.55f), 2f);
            FleckMaker.ThrowMetaIcon(caster.Position, caster.Map, FleckDefOf.HealingCross, 0.42f);
        }
    }

    /// <summary>
    /// 「乘胜追击」：施放者在大灭期间亲手击倒（或击杀）一个敌人，剩余时间 +6 分钟（封顶 2 小时）。
    /// 同一场大灭里同一个敌人只算一次。
    /// </summary>
    internal static void NotifyEnemyDefeated(Pawn killer, Pawn victim)
    {
        if (killer == null || victim == null || killer == victim || killer.Dead)
        {
            return;
        }

        Hediff_OneVsFiveState state = GetState(killer);
        if (state == null || !victim.HostileTo(killer))
        {
            return;
        }

        if (!state.TryCreditVictim(victim))
        {
            return;
        }

        if (state.ExtendDuration(KillExtensionTicks) && killer.Spawned)
        {
            MoteMaker.ThrowText(killer.DrawPos, killer.Map, "乘胜追击 +6 分钟", 3f);
            OneVsFiveFx.PlayPursuit(killer, victim);
        }
    }

    /// <summary>
    /// 「不死」：背水 5 层时挨了会倒地/致死的伤。不回倒也不死：
    /// 把伤治到只剩 1 点生命（留一口气）、清空背水并标记本次大灭已用过、
    /// 挂上 3 秒无敌的「不灭」Hediff。由 CheckForStateChange 的前缀补丁调用。
    /// </summary>
    internal static void TriggerCheatDeath(Pawn pawn, Hediff_OneVsFiveState state, Hediff_Injury lethalInjury)
    {
        if (pawn?.health == null || state == null)
        {
            return;
        }

        state.MarkCheatDeathUsed();
        Pawn_HealthTracker health = pawn.health;

        HealInjuriesToSafe(pawn, lethalInjury);

        HediffDef undyingDef = UndyingHediffDef;
        if (undyingDef != null && health.hediffSet.GetFirstHediffOfDef(undyingDef) == null)
        {
            health.AddHediff(HediffMaker.MakeHediff(undyingDef, pawn));
        }

        if (pawn.Spawned)
        {
            OneVsFiveFx.PlayCheatDeath(pawn);
        }
    }

    /// <summary>
    /// 不死/不灭期间的回血：其它伤全治好，只给 keepOne 留 1 点 Severity（= 留 1 点生命）；
    /// 留 1 点仍会被判定倒地或死亡的话，就把伤全治好。keepOne 传 null 就是全治。
    /// 调用方必须自己在 CheckForStateChange 前缀的 resolving 保护里调用。
    /// </summary>
    internal static void HealInjuriesToSafe(Pawn pawn, Hediff_Injury keepOne)
    {
        Pawn_HealthTracker health = pawn?.health;
        if (health?.hediffSet == null)
        {
            return;
        }

        List<Hediff_Injury> injuries = new List<Hediff_Injury>();
        health.hediffSet.GetHediffs<Hediff_Injury>(ref injuries, x => x.Severity > 0f);

        for (int i = 0; i < injuries.Count; i++)
        {
            Hediff_Injury injury = injuries[i];
            float healAmount = injury == keepOne ? injury.Severity - 1f : injury.Severity;
            if (healAmount > 0f)
            {
                injury.Heal(healAmount);
            }
        }

        if (health.ShouldBeDead() || health.ShouldBeDowned())
        {
            for (int i = 0; i < injuries.Count; i++)
            {
                Hediff_Injury injury = injuries[i];
                if (injury.Severity > 0f)
                {
                    injury.Heal(injury.Severity);
                }
            }
        }
    }

    /// <summary>
    /// 不死触发后的 3 秒无敌里（「不灭」还在），同一次伤害剩下的部位伤也不能把人打倒。
    /// 由 CheckForStateChange 前缀在「会倒/会死」时调用。
    /// </summary>
    internal static void HealWhileUndying(Pawn pawn)
    {
        HealInjuriesToSafe(pawn, null);
    }

    /// <summary>
    /// 「大灭」期间被打倒：周围队友看乐子 + 自己社死，并且把还没到期的「被嘲讽」收掉。
    /// 自己的 -6 心情要等重新站起来才发；真正的发放由隐藏的待结算 Hediff 负责。
    /// </summary>
    internal static void HandleDowned(Pawn pawn)
    {
        if (pawn == null)
        {
            return;
        }

        RemoveTauntsTargeting(pawn);

        if (pawn.Spawned && pawn.Faction != null)
        {
            ThoughtDef laughDef = LaughThoughtDef;
            if (laughDef != null)
            {
                Map map = pawn.Map;
                IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn other = pawns[i];
                    if (other == null || other == pawn || other.Dead
                        || other.Faction != pawn.Faction || !other.IsColonist)
                    {
                        continue;
                    }
                    if (!other.Position.InHorDistOf(pawn.Position, LaughRadius))
                    {
                        continue;
                    }

                    other.needs?.mood?.thoughts?.memories.TryGainMemory(laughDef, pawn);
                }
            }

            MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, "AHAHAHAHA", 3f);
            if (pawn.Faction == Faction.OfPlayer)
            {
                Messages.Message(
                    pawn.LabelShort + "：「看我剑魔一打五！」……然后倒下了。",
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }
        }

    }

    /// <summary>
    /// 给翻车的施放者挂一个隐藏标记，等他不再倒地时再发「社死」。
    /// 由 Hediff_OneVsFiveState.Tick 调用，避开倒地回调里正在遍历 Hediff 列表的时机。
    /// </summary>
    internal static void MarkPendingSocialDeath(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null)
        {
            return;
        }

        HediffDef pendingDef = PendingShameHediffDef;
        if (pendingDef == null)
        {
            // Def 缺失时至少别把负心情也弄丢。
            ApplySocialDeath(pawn);
            return;
        }

        if (pawn.health.hediffSet.GetFirstHediffOfDef(pendingDef) == null)
        {
            pawn.health.AddHediff(HediffMaker.MakeHediff(pendingDef, pawn));
        }
    }

    /// <summary>被救醒（或自己恢复站立）后真正挂上 -6 心情「社死」2 天。</summary>
    internal static void ApplySocialDeath(Pawn pawn)
    {
        ThoughtDef shameDef = SocialDeathThoughtDef;
        if (shameDef != null)
        {
            pawn?.needs?.mood?.thoughts?.memories?.TryGainMemory(shameDef);
        }
    }

    /// <summary>施放者一倒，被点名的敌人就不必再盯着他了，顺手把嘲讽 Hediff 都摘掉。</summary>
    private static void RemoveTauntsTargeting(Pawn caster)
    {
        HediffDef tauntDef = TauntedHediffDef;
        if (caster?.Map == null || tauntDef == null)
        {
            return;
        }

        IReadOnlyList<Pawn> pawns = caster.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn enemy = pawns[i];
            if (enemy?.health?.hediffSet == null)
            {
                continue;
            }

            HediffWithTarget taunt = enemy.health.hediffSet.GetFirstHediffOfDef(tauntDef) as HediffWithTarget;
            if (taunt != null && taunt.target == caster)
            {
                enemy.health.RemoveHediff(taunt);
            }
        }
    }
}
