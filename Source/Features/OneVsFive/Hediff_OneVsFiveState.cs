using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「大灭」状态。持续时间由 HediffDef 里的 HediffComp_Disappears 管；
/// 这里只多接一个游戏自带的 Notify_Downed 回调，用来处理「一打五失败」的收尾。
/// </summary>
public sealed class Hediff_OneVsFiveState : HediffWithComps
{
    public override void Notify_Downed()
    {
        base.Notify_Downed();

        // 只有「大灭」还挂着的倒地才算一发五翻车，发糖、挂社死、清掉敌人身上的嘲讽。
        OneVsFiveUtility.HandleDowned(pawn);

        // 不能在这里直接把 Hediff 从列表删掉（外面正在遍历它），把严重度归零，下一 tick 会自动移除。
        Severity = 0f;
    }
}
