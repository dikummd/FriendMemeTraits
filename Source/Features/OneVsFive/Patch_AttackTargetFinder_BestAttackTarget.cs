using System;
using HarmonyLib;
using Verse.AI;
using Verse.AI.Group;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 让被嘲讽的敌人在选攻击目标时优先选嘲讽者。
/// AttackTargetFinder.BestAttackTarget 是大多数敌人 AI 找目标都会走的方法；
/// 原版没有「嘲讽」这个机制，所以在这里打后置补丁，在结果出来之后把它换掉。
/// 只在敌人身上有有效的「被嘲讽」Hediff 且施放者还活着、没倒地时才覆盖；
/// 嘲讽者必须同样满足这次寻敌的距离、过滤器、视线、威胁等条件，
/// 否则会破坏只找射击范围内目标、或带专用 validator 的原版行为。
/// </summary>
[HarmonyPatch(typeof(AttackTargetFinder), nameof(AttackTargetFinder.BestAttackTarget))]
internal static class Patch_AttackTargetFinder_BestAttackTarget
{
    private static void Postfix(
        IAttackTargetSearcher searcher,
        TargetScanFlags flags,
        Predicate<Thing> validator,
        float minDist,
        float maxDist,
        IntVec3 locus,
        float maxTravelRadiusFromLocus,
        bool canBashDoors,
        bool canTakeTargetsCloserThanEffectiveMinRange,
        bool canBashFences,
        ref IAttackTarget __result)
    {
        // 原版这次调用没有找到任何合法目标时，不要凭空塞一个目标进去。
        // 比如 BestShootTargetFromCurrentPosition 找不到射程内目标时，硬塞远处的嘲讽者会让敌人不射别人。
        if (__result == null)
        {
            return;
        }

        if (!(searcher?.Thing is Pawn enemy) || enemy.Dead || enemy.Downed || !enemy.Spawned)
        {
            return;
        }

        // 没有攻击手段就不强行给目标，免得后续 job 出错。
        Verb verb = enemy.CurrentEffectiveVerb;
        if (verb == null)
        {
            return;
        }

        Pawn taunter = OneVsFiveUtility.GetTaunter(enemy);
        if (taunter == null)
        {
            return;
        }

        if (__result.Thing == taunter)
        {
            return;
        }

        if (!IsValidTaunterForThisSearch(
                enemy, taunter, verb, flags, validator, minDist, maxDist, locus,
                maxTravelRadiusFromLocus, canBashDoors, canTakeTargetsCloserThanEffectiveMinRange, canBashFences))
        {
            return;
        }

        __result = taunter;
    }

    /// <summary>
    /// 按原版 BestAttackTarget 内层过滤器的规则检查嘲讽者，避免把不合法目标硬换成嘲讽者。
    /// 只检查嘲讽者这一人；原结果本身已经通过原版检查。
    /// </summary>
    private static bool IsValidTaunterForThisSearch(
        Pawn enemy,
        Pawn taunter,
        Verb verb,
        TargetScanFlags flags,
        Predicate<Thing> validator,
        float minDist,
        float maxDist,
        IntVec3 locus,
        float maxTravelRadiusFromLocus,
        bool canBashDoors,
        bool canTakeTargetsCloserThanEffectiveMinRange,
        bool canBashFences)
    {
        Map map = enemy.Map;
        if (map == null || taunter.Map != map)
        {
            return false;
        }

        // 原版只找机械体的 EMP 攻击不会被人类嘲讽者吸引。
        if (verb.IsEMP() && taunter.RaceProps.IsFlesh)
        {
            return false;
        }

        // 尊重调用方自己的过滤器（例如某些行为只允许特定目标）。
        if (validator != null && !validator(taunter))
        {
            return false;
        }

        float distanceSquared = (float)(taunter.Position - enemy.Position).LengthHorizontalSquared;
        if (minDist > 0f && distanceSquared < minDist * minDist)
        {
            return false;
        }

        if (distanceSquared > maxDist * maxDist)
        {
            return false;
        }

        if (maxTravelRadiusFromLocus < 9999f)
        {
            float maxDistanceFromLocus = maxTravelRadiusFromLocus + verb.EffectiveRange;
            if ((float)(taunter.Position - locus).LengthHorizontalSquared > maxDistanceFromLocus * maxDistanceFromLocus)
            {
                return false;
            }
        }

        if (!canTakeTargetsCloserThanEffectiveMinRange)
        {
            float effectiveMinRange = verb.verbProps.EffectiveMinRange(taunter, enemy);
            if (effectiveMinRange > 0f && distanceSquared < effectiveMinRange * effectiveMinRange)
            {
                return false;
            }
        }

        if ((flags & TargetScanFlags.NeedLOSToAll) != 0)
        {
            if ((flags & TargetScanFlags.LOSBlockableByGas) != 0
                && (enemy.Position.AnyGas(map, GasType.BlindSmoke) || taunter.Position.AnyGas(map, GasType.BlindSmoke)))
            {
                return false;
            }

            // 嘲讽者是 Pawn，只有这次寻敌要求对 Pawn 有视线时才受视线限制。
            if ((flags & TargetScanFlags.NeedLOSToPawns) != 0 && !enemy.CanSee(taunter))
            {
                return false;
            }
        }

        if ((flags & TargetScanFlags.NeedNotUnderThickRoof) != 0)
        {
            RoofDef roof = taunter.Position.GetRoof(map);
            if (roof != null && roof.isThickRoof)
            {
                return false;
            }
        }

        if (((flags & TargetScanFlags.NeedThreat) != 0 || (flags & TargetScanFlags.NeedAutoTargetable) != 0)
            && taunter.ThreatDisabled(enemy))
        {
            return false;
        }

        if ((flags & TargetScanFlags.NeedAutoTargetable) != 0 && !AttackTargetFinder.IsAutoTargetable(taunter))
        {
            return false;
        }

        if ((flags & TargetScanFlags.NeedActiveThreat) != 0 && !GenHostility.IsActiveThreatTo(taunter, enemy.Faction))
        {
            return false;
        }

        if ((flags & TargetScanFlags.NeedNonBurning) != 0 && taunter.IsBurning())
        {
            return false;
        }

        // 原版对高智力搜寻者还会跳过已经点着引信的爆炸物。
        if (enemy.def.race != null && (int)enemy.def.race.intelligence >= 2)
        {
            CompExplosive explosive = taunter.TryGetComp<CompExplosive>();
            if (explosive != null && explosive.wickStarted)
            {
                return false;
            }
        }

        // 原版 ShouldIgnoreNoncombatant：非战斗员要么被忽略，要么只接受看得见的。
        if (!taunter.IsCombatant()
            && (((flags & TargetScanFlags.IgnoreNonCombatants) != 0)
                || !GenSight.LineOfSightToThing(enemy.Position, taunter, map)))
        {
            return false;
        }

        Lord lord = enemy.GetLord();
        if (lord != null && !lord.LordJob.ValidateAttackTarget(enemy, taunter))
        {
            return false;
        }

        // 嘲讽者现在打不到的话，至少要能走过去；不能穿墙强塞一个够不着的目标导致原地卡住。
        if (!verb.CanHitTargetFrom(enemy.Position, taunter)
            && !enemy.CanReach(taunter, PathEndMode.Touch, Danger.Some, canBashDoors, canBashFences))
        {
            return false;
        }

        return true;
    }
}
