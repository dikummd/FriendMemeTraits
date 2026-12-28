using RimWorld;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>「看我剑魔一打五」主动技能的配置。属性都是固定的，所以先不预留可调字段。</summary>
public sealed class CompProperties_AbilityOneVsFive : CompProperties_AbilityEffect
{
    public CompProperties_AbilityOneVsFive()
    {
        compClass = typeof(CompAbilityEffect_OneVsFive);
    }
}
