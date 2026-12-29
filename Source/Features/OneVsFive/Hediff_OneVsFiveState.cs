using System.Collections.Generic;
using Verse;
using UnityEngine;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「大灭」状态。持续时间由 HediffDef 里的 HediffComp_Disappears 管（5000 tick = 2 游戏小时）。
/// Severity 用来表示「背水」层数：1 = 0 层，2 = 1 层……6 = 5 层，
/// 各层的属性倍率写在 HediffDef 的 6 个 stage 里。
/// 还负责：不死（致命伤规避）和背水的记账、乘胜追击的续时。
/// </summary>
public sealed class Hediff_OneVsFiveState : HediffWithComps
{
    private const float ZeroStackSeverity = 1f;

    private bool pendingSocialDeath;
    private bool cheatDeathUsed;
    private int stackRefreshCooldown;
    private List<int> creditedVictimIds = new List<int>();

    /// <summary>当前「背水」层数：0–5。</summary>
    public int BackWaterStacks =>
        Mathf.Clamp(Mathf.RoundToInt(Severity - ZeroStackSeverity), 0, OneVsFiveUtility.MaxBackWaterStacks);

    /// <summary>背水满 5 层且本次大灭还没用过「不死」。</summary>
    public bool CanCheatDeath => !cheatDeathUsed && BackWaterStacks >= OneVsFiveUtility.MaxBackWaterStacks;

    public bool CheatDeathUsed => cheatDeathUsed;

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

        if (pendingSocialDeath)
        {
            pendingSocialDeath = false;
            if (pawn != null && !pawn.Dead)
            {
                OneVsFiveUtility.MarkPendingSocialDeath(pawn);
            }

            // 不在 Notify_Downed 的遍历里直接删 Hediff：把严重度归零，HealthTick 结束后会自动移除。
            Severity = 0f;
            return;
        }

        if (pawn == null || pawn.Dead || pawn.Downed)
        {
            return;
        }

        if (--stackRefreshCooldown <= 0)
        {
            stackRefreshCooldown = OneVsFiveUtility.StackRefreshTicks;
            RefreshBackWater();
        }
    }

    /// <summary>按 8 格内活着的敌人数重算背水层数；不死触发过以后本次大灭不再获得背水。</summary>
    public void RefreshBackWater(bool showStackUp = true)
    {
        if (pawn == null || pawn.Dead || pawn.Map == null)
        {
            return;
        }

        int oldStacks = BackWaterStacks;
        int stacks = cheatDeathUsed ? 0 : OneVsFiveUtility.CountNearbyEnemies(pawn);
        float newSeverity = ZeroStackSeverity + stacks;
        if (!Mathf.Approximately(Severity, newSeverity))
        {
            Severity = newSeverity;
            if (showStackUp && stacks > oldStacks && pawn.Spawned)
            {
                OneVsFiveFx.PlayStackUp(pawn, stacks);
            }
        }

        if (stacks > 0 && pawn.Spawned)
        {
            OneVsFiveFx.PlayBackWaterAmbient(pawn, stacks);
        }
    }

    /// <summary>「不死」触发后：标记已用，背水归零（本次大灭后面也不会再叠回来）。</summary>
    public void MarkCheatDeathUsed()
    {
        cheatDeathUsed = true;
        if (Severity != ZeroStackSeverity)
        {
            Severity = ZeroStackSeverity;
        }
    }

    /// <summary>「乘胜追击」：剩余时间 +ticks，最多回满 2 小时。真的加上了返回 true。</summary>
    public bool ExtendDuration(int ticks)
    {
        HediffComp_Disappears disappears = this.TryGetComp<HediffComp_Disappears>();
        if (disappears == null)
        {
            return false;
        }

        int newRemaining = Mathf.Min(OneVsFiveUtility.MaxStateTicks, disappears.ticksToDisappear + ticks);
        if (newRemaining <= disappears.ticksToDisappear)
        {
            return false;
        }

        disappears.ticksToDisappear = newRemaining;
        if (disappears.disappearsAfterTicks < newRemaining)
        {
            disappears.disappearsAfterTicks = newRemaining;
        }

        return true;
    }

    /// <summary>同一场大灭里同一个敌人只算一次击倒奖励。</summary>
    public bool TryCreditVictim(Pawn victim)
    {
        if (victim == null)
        {
            return false;
        }

        int id = victim.thingIDNumber;
        if (creditedVictimIds == null)
        {
            creditedVictimIds = new List<int>();
        }

        if (creditedVictimIds.Contains(id))
        {
            return false;
        }

        creditedVictimIds.Add(id);
        return true;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref pendingSocialDeath, "pendingSocialDeath");
        Scribe_Values.Look(ref cheatDeathUsed, "cheatDeathUsed");
        Scribe_Values.Look(ref stackRefreshCooldown, "stackRefreshCooldown");
        Scribe_Collections.Look(ref creditedVictimIds, "creditedVictimIds", LookMode.Value);
        if (creditedVictimIds == null)
        {
            creditedVictimIds = new List<int>();
        }
    }
}
