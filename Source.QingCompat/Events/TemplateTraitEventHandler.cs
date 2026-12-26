using FriendMemeTraits;
using QING_Traits.EventBus;
using RimWorld;
using Verse;

namespace FriendMemeTraits.QingCompat.Events;

/// <summary>
/// 主模组事件总线的订阅示例：只关心模板特性的「获得特性」事件。
/// 正式使用时可以按需要改成 TraitRemovedEvent / PawnKilledEvent / PawnResurrectedEvent 等。
/// </summary>
internal sealed class TemplateTraitEventHandler : IEventHandler
{
    public void HandleEvent(IGameEvent gameEvent)
    {
        TraitAddedEvent traitAddedEvent = gameEvent as TraitAddedEvent;
        if (traitAddedEvent == null)
        {
            return;
        }

        Trait trait = traitAddedEvent.Trait;
        if (trait == null || trait.def == null || trait.def.defName != "FRIENDMEME_Template")
        {
            return;
        }

        Pawn pawn = traitAddedEvent.Pawn;
        FriendMemeLog.Debug("TraitAddedEvent received for FRIENDMEME_Template on " + (pawn == null ? "<null>" : pawn.ThingID));
    }
}
