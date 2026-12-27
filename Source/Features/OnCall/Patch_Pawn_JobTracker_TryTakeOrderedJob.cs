using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace FriendMemeTraits.Features.OnCall;

/// <summary>
/// 「约好的活放鸽子」。
/// 玩家通过右键菜单手动安排工作（或排队）时，20% 概率不接这个活，只嘴上说马上到。
/// 已经征召时（战斗中的移动、攻击等）、以及救援治疗救火之类的急事不触发。
/// </summary>
[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
internal static class Patch_Pawn_JobTracker_TryTakeOrderedJob
{
    private static readonly HashSet<JobDef> ExcludedJobDefs = new HashSet<JobDef>
    {
        JobDefOf.Rescue,
        JobDefOf.TendPatient,
        JobDefOf.TendEntity,
        JobDefOf.FeedPatient,
        JobDefOf.TakeToBedToOperate,
        JobDefOf.BringBabyToSafety,
        JobDefOf.BringBabyToSafetyUnforced,
        JobDefOf.Arrest,
        JobDefOf.Capture,
        JobDefOf.BeatFire,
        JobDefOf.ExtinguishSelf,
        JobDefOf.ExtinguishFiresNearby,
        JobDefOf.CarryDownedPawnDrafted,
        JobDefOf.CarryToCryptosleepCasketDrafted,
        JobDefOf.CarryToPrisonerBedDrafted,
    };

    private static bool Prefix(Pawn ___pawn, Job job)
    {
        Pawn pawn = ___pawn;
        if (pawn == null || job?.def == null || pawn.Drafted || !OnCallUtility.HasTrait(pawn))
        {
            return true;
        }

        // 只拦玩家右键菜单里点出来的命令（包括按住 Shift 排队的）。
        WindowStack windows = Find.WindowStack;
        if (windows == null || windows.FloatMenu == null)
        {
            return true;
        }

        if (ExcludedJobDefs.Contains(job.def))
        {
            return true;
        }

        if (!Rand.Chance(OnCallUtility.FlakeChance))
        {
            return true;
        }

        if (pawn.Spawned)
        {
            MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, "马上到！", 3f);
            Messages.Message(pawn.LabelShort + "：「马上到，马上到……」然后没有来。", MessageTypeDefOf.NeutralEvent, false);
        }

        return false;
    }
}
