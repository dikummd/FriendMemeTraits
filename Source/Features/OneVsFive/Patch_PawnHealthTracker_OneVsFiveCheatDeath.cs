using HarmonyLib;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「不死」：背水满 5 层时，第一次本该倒地或死亡的结算被拦下来，改成留 1 点生命 + 3 秒无敌。
/// 拦在 Pawn_HealthTracker.CheckForStateChange 的前缀：原版就是在这里根据伤势决定 Downed / Kill 的；
/// 在它动手之前把伤治到不满足条件，就算没倒（不会触发社死、笑声，也不会掉东西）。
/// </summary>
[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.CheckForStateChange))]
internal static class Patch_PawnHealthTracker_OneVsFiveCheatDeath
{
    /// <summary>触发不死时 Heal 会回调 Notify_HediffChanged → CheckForStateChange，嵌套的都要跳过。</summary>
    private static bool resolving;

    private static bool Prefix(Pawn_HealthTracker __instance, DamageInfo? dinfo, Hediff hediff)
    {
        if (resolving)
        {
            return false;
        }

        Pawn pawn = __instance?.hediffSet?.pawn;
        if (pawn == null || pawn.Dead)
        {
            return true;
        }

        Hediff_OneVsFiveState state = OneVsFiveUtility.GetState(pawn);
        if (state == null)
        {
            return true;
        }

        bool canCheatDeath = state.CanCheatDeath;
        bool undying = OneVsFiveUtility.HasUndying(pawn);
        if (!canCheatDeath && !undying)
        {
            return true;
        }

        bool wouldDie = __instance.ShouldBeDead();
        bool wouldBeDowned = !__instance.Downed && __instance.ShouldBeDowned();
        if (!wouldDie && !wouldBeDowned)
        {
            return true;
        }

        resolving = true;
        try
        {
            if (canCheatDeath)
            {
                OneVsFiveUtility.TriggerCheatDeath(pawn, state, hediff as Hediff_Injury);
            }
            else
            {
                // 不死刚触发、3 秒无敌还没过：同一次伤害剩下的部位伤也不让把人打倒。
                OneVsFiveUtility.HealWhileUndying(pawn);
            }
        }
        finally
        {
            resolving = false;
        }

        // 伤已经治到不会倒/死的程度了，最后再按正常流程结算一次状态（这次会走原版方法）。
        __instance.CheckForStateChange(null, null);
        return false;
    }
}
