using HarmonyLib;
using Verse.AI;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 让被嘲讽的敌人在选攻击目标时优先选嘲讽者。
/// AttackTargetFinder.BestAttackTarget 是大多数敌人 AI 找目标都会走的方法；
/// 原版没有「嘲讽」这个机制，所以在这里打后置补丁，在结果出来之后把它换掉。
/// 只在敌人身上有有效的「被嘲讽」Hediff 且施放者还活着、没倒地时才覆盖。
/// </summary>
[HarmonyPatch(typeof(AttackTargetFinder), nameof(AttackTargetFinder.BestAttackTarget))]
internal static class Patch_AttackTargetFinder_BestAttackTarget
{
    private static void Postfix(IAttackTargetSearcher searcher, ref IAttackTarget __result)
    {
        if (!(searcher?.Thing is Pawn enemy) || enemy.Dead || enemy.Downed || !enemy.Spawned)
        {
            return;
        }

        // 没有攻击手段就不强行给目标，免得后续 job 出错。
        if (enemy.CurrentEffectiveVerb == null)
        {
            return;
        }

        Pawn taunter = OneVsFiveUtility.GetTaunter(enemy);
        if (taunter != null)
        {
            __result = taunter;
        }
    }
}
