using HarmonyLib;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.SolarEmployee;

/// <summary>
/// 昼伏夜出：天没黑的时候，带这个特性的人工作速度 -20%、研究速度 -15%。
/// 直接改 StatWorker 的中间结果，不用挂临时状态，换地图 / 进远行队也不会残留。
/// </summary>
[HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))]
internal static class Patch_StatWorker_GetValueUnfinalized
{
    private static void Postfix(StatDef ___stat, StatRequest req, ref float __result)
    {
        if (___stat != StatDefOf.WorkSpeedGlobal && ___stat != StatDefOf.ResearchSpeed)
        {
            return;
        }

        Pawn pawn = req.Thing as Pawn;
        if (pawn == null || !SolarEmployeeUtility.IsDaytimeDrowsy(pawn))
        {
            return;
        }

        __result *= ___stat == StatDefOf.WorkSpeedGlobal ? 0.8f : 0.85f;
    }
}
