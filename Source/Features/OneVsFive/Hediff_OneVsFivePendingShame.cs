using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 在「大灭」期间倒下后挂上的隐藏标记。等角色重新站起来（被救醒或自己恢复），
/// 才真正获得 -6 心情「社死」2 天，然后这个标记自动消失。
/// </summary>
public sealed class Hediff_OneVsFivePendingShame : HediffWithComps
{
    /// <summary>只是内部记账，不显示在健康面板里。</summary>
    public override bool Visible => false;

    public override void Tick()
    {
        base.Tick();

        if (pawn == null || pawn.Dead || pawn.Downed)
        {
            return;
        }

        OneVsFiveUtility.ApplySocialDeath(pawn);
        Severity = 0f;
    }
}
