using System.Collections.Generic;
using RimWorld;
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

    private const string StateHediffDefName = "FRIENDMEME_Hediff_OneVsFiveState";
    private const string PendingShameHediffDefName = "FRIENDMEME_Hediff_OneVsFivePendingShame";
    private const string TauntedHediffDefName = "FRIENDMEME_Hediff_Taunted";
    private const string LaughThoughtDefName = "FRIENDMEME_AHAHAHAHA";
    private const string SocialDeathThoughtDefName = "FRIENDMEME_SocialDeath";

    private static HediffDef stateHediffDef;
    private static HediffDef pendingShameHediffDef;
    private static HediffDef tauntedHediffDef;
    private static ThoughtDef laughThoughtDef;
    private static ThoughtDef socialDeathThoughtDef;

    internal static HediffDef StateHediffDef =>
        stateHediffDef ?? (stateHediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(StateHediffDefName));

    private static HediffDef PendingShameHediffDef =>
        pendingShameHediffDef ?? (pendingShameHediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(PendingShameHediffDefName));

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

        caster.health.AddHediff(HediffMaker.MakeHediff(stateDef, caster));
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
