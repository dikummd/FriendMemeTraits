using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「大灭」状态。持续时间由 HediffDef 里的 HediffComp_Disappears 管；
/// 这里只多接一个游戏自带的 Notify_Downed 回调，用来处理「一打五失败」的收尾。
/// </summary>
public sealed class Hediff_OneVsFiveState : HediffWithComps
{
    private bool pendingSocialDeath;

    public override void Notify_Downed()
    {
        base.Notify_Downed();

        // 只有「大灭」还挂着的倒地才算一发五翻车，发糖、挂社死、清掉敌人身上的嘲讽。
        OneVsFiveUtility.HandleDowned(pawn);

        // 这里正在 Pawn_HealthTracker 的 Hediff 遍历里，不能立刻增删 Hediff。
        // 先记下，等下一 tick 换成隐藏的「社死待结算」Hediff，再把大灭退场。
        pendingSocialDeath = true;
    }

    public override void Tick()
    {
        base.Tick();

        if (!pendingSocialDeath)
        {
            return;
        }

        pendingSocialDeath = false;
        if (pawn != null && !pawn.Dead)
        {
            OneVsFiveUtility.MarkPendingSocialDeath(pawn);
        }

        // 不在 Notify_Downed 的遍历里直接删 Hediff：把严重度归零，HealthTick 结束后会自动移除。
        Severity = 0f;
    }
}
