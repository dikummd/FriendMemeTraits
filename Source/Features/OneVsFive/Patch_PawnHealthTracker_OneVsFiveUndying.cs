using HarmonyLib;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「不灭」：有 FRIENDMEME_Hediff_OneVsFiveUndying 的时候，所有伤害直接吸收（3 秒无敌）。
/// 挂在 Pawn_HealthTracker.PreApplyDamage 前缀：absorbed = true 后原版 TakeDamage 会直接返回。
/// </summary>
[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.PreApplyDamage))]
internal static class Patch_PawnHealthTracker_OneVsFiveUndying
{
    private static bool Prefix(Pawn_HealthTracker __instance, out bool absorbed)
    {
        absorbed = false;

        Pawn pawn = __instance?.hediffSet?.pawn;
        if (pawn?.health?.hediffSet == null)
        {
            return true;
        }

        HediffDef undyingDef = OneVsFiveUtility.UndyingHediffDef;
        if (undyingDef == null || pawn.health.hediffSet.GetFirstHediffOfDef(undyingDef) == null)
        {
            return true;
        }

        absorbed = true;
        return false;
    }
}
