using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.OnCall;

internal static class OnCallUtility
{
    internal const string TraitDefName = "FRIENDMEME_OnCall";
    internal const int DraftDelayTicks = 240;
    internal const float DraftCancelChance = 0.05f;

    private static TraitDef traitDef;

    internal static bool HasTrait(Pawn pawn)
    {
        if (pawn == null)
        {
            return false;
        }

        if (traitDef == null)
        {
            traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(TraitDefName);
        }

        TraitSet traits = pawn.story?.traits;
        return traitDef != null && traits != null && traits.GetTrait(traitDef) != null;
    }
}
