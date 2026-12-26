using HarmonyLib;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.OnCall;

/// <summary>
/// 「随叫随到」：被征召时先愣 4 秒才开始听指挥；每次征召有 5% 概率直接鸽掉。
/// </summary>
[HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted), MethodType.Setter)]
internal static class Patch_Pawn_DraftController_Drafted
{
    private static bool Prefix(Pawn_DraftController __instance, bool value, out bool __state)
    {
        __state = __instance.Drafted;
        if (!value || __state)
        {
            return true;
        }

        Pawn pawn = __instance.pawn;
        if (pawn == null || !OnCallUtility.HasTrait(pawn))
        {
            return true;
        }

        if (!Rand.Chance(OnCallUtility.DraftCancelChance))
        {
            return true;
        }

        Messages.Message(
            pawn.LabelShort + "：「随叫随到，马上，8点来。」（然后没有来）",
            MessageTypeDefOf.NeutralEvent,
            false);
        return false;
    }

    private static void Postfix(Pawn_DraftController __instance, bool value, bool __state)
    {
        if (!value || __state)
        {
            return;
        }

        Pawn pawn = __instance.pawn;
        if (pawn == null || !pawn.Spawned || !OnCallUtility.HasTrait(pawn))
        {
            return;
        }

        StunHandler stunner = pawn.stances?.stunner;
        if (stunner == null)
        {
            return;
        }

        stunner.StunFor(OnCallUtility.DraftDelayTicks, null, false, true);
    }
}
