using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.SolarEmployee;

/// <summary>白天的「白天犯困」心情（见 1.7/Defs/ThoughtDefs/FriendMeme_Thoughts.xml）。</summary>
public sealed class ThoughtWorker_DaytimeDrowsiness : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        return SolarEmployeeUtility.IsDaytimeDrowsy(p) ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
    }
}
