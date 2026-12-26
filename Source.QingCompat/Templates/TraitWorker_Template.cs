using FriendMemeTraits;
using QING_Traits;
using RimWorld;
using Verse;

namespace FriendMemeTraits.QingCompat.Templates;

/// <summary>
/// 主模组 <c>TraitWorkerBase</c> 的接入示例（只在 Qing 激活时才会被编译/加载）。
/// <list type="bullet">
/// <item><description><see cref="TraitWorkerForAttribute"/> 的字符串必须是已存在的 TraitDef 的 defName；</description></item>
/// <item><description><see cref="TraitWorkerTickAttribute"/> 决定 Tick / TickRare / TickLong 哪一组会被调度；</description></item>
/// <item><description>这个类必须是 public、非 abstract、无参可构造 —— 主模组启动时会反射扫描所有已加载程序集并自动注册。</description></item>
/// </list>
/// </summary>
[TraitWorkerFor("FRIENDMEME_Template")]
[TraitWorkerTick(TickGroup.TickRare)]
public sealed class TraitWorker_Template : TraitWorkerBase
{
    public override void OnAddTrait(Pawn pawn, Trait trait)
    {
        FriendMemeLog.Debug("OnAddTrait fired for FRIENDMEME_Template on " + (pawn == null ? "<null>" : pawn.ThingID));
    }

    public override void OnRemoveTrait(Pawn pawn, Trait trait)
    {
        FriendMemeLog.Debug("OnRemoveTrait fired for FRIENDMEME_Template on " + (pawn == null ? "<null>" : pawn.ThingID));
    }

    public override void TickRare(Pawn pawn, Trait trait)
    {
        // 每 250 tick（约 4 秒游戏时间）调度一次。
        // 正式特性在这里写周期逻辑；模板只保留回调示范，不做任何事。
    }
}
