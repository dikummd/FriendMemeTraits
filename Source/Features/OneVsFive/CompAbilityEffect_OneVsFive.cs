using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 主动技能效果：把 8 格内的敌人全部嘲讽到自己身上，并给自己挂上 15 秒的「大灭」。
/// 没有敌人时按钮置灰，防止空放浪费冷却。
/// </summary>
public sealed class CompAbilityEffect_OneVsFive : CompAbilityEffect
{
    private Pawn Caster => parent?.pawn;

    /// <summary>没有可嘲讽的敌人就不能发技能。</summary>
    public override bool CanCast => OneVsFiveUtility.HasTauntableEnemy(Caster);

    /// <summary>给按钮一个中文的置灰原因。</summary>
    public override bool GizmoDisabled(out string reason)
    {
        if (!OneVsFiveUtility.HasTauntableEnemy(Caster))
        {
            reason = "8 格内没有可以嘲讽的敌人。";
            return true;
        }

        reason = null;
        return false;
    }

    /// <summary>目标永远是施放者自己；战斗中流着血也能用，不能被原版“目标有伤”规则挡住。</summary>
    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
    {
        return Caster != null && Caster.Spawned && target.Pawn == Caster;
    }

    /// <summary>不套用原版给其他目标准备的健康/婴儿校验，只认施放者自己。</summary>
    public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
    {
        return Caster != null && target.Pawn == Caster;
    }

    /// <summary>点击按钮后真正生效的地方。能力系统已经先扣好冷却，这里只管上状态。</summary>
    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        Pawn caster = Caster;
        if (caster == null || !caster.Spawned || !OneVsFiveUtility.HasTauntableEnemy(caster))
        {
            return;
        }

        base.Apply(target, dest);
        OneVsFiveUtility.StartPerformance(caster);
    }
}
