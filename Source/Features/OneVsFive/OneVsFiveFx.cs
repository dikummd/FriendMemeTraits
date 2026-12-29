using RimWorld;
using UnityEngine;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 一打五的视觉特效（方案 A：零新素材，全部用原版 Fleck / Effecter）。
/// 事件触发：开大 / 背水叠层 / 满层 / 不死 / 乘胜追击；
/// 背水层数 &gt; 0 时每 30 tick（0.5 秒）再丢一点小光点。
/// 只在 Spawned 的 Pawn 上调用，数量刻意压得很少。
/// </summary>
internal static class OneVsFiveFx
{
    private static readonly Color BackWaterText = new Color(1f, 0.62f, 0.25f);
    private static readonly Color UndyingText = new Color(1f, 0.86f, 0.35f);

    /// <summary>开大瞬间：橙色爆闪 + 火光 + 热浪 + 几团烟尘 + 轻震屏。</summary>
    internal static void PlayCast(Pawn caster)
    {
        if (caster == null || !caster.Spawned || caster.Map == null)
        {
            return;
        }

        Map map = caster.Map;
        Vector3 pos = caster.DrawPos;
        FleckMaker.Static(pos, map, FleckDefOf.ExplosionFlash, 1.6f);
        FleckMaker.ThrowFireGlow(pos, map, 1.4f);
        FleckMaker.ThrowHeatGlow(caster.Position, map, 1.2f);
        for (int i = 0; i < 4; i++)
        {
            FleckMaker.ThrowDustPuff(caster.Position, map, 1.3f);
        }

        DoShake(0.25f, 60);
    }

    /// <summary>背水多了一层：飘字「背水 ×N」+ 火光/火星；叠满 5 层再闪一下。</summary>
    internal static void PlayStackUp(Pawn pawn, int stacks)
    {
        if (pawn == null || !pawn.Spawned || pawn.Map == null)
        {
            return;
        }

        Map map = pawn.Map;
        Vector3 pos = pawn.DrawPos;
        MoteMaker.ThrowText(pos, map, "背水 ×" + stacks, BackWaterText, 1.6f);
        FleckMaker.ThrowFireGlow(pos, map, 0.5f + 0.1f * stacks);
        FleckMaker.ThrowMicroSparks(pos, map);

        if (stacks >= OneVsFiveUtility.MaxBackWaterStacks)
        {
            FleckMaker.Static(pos, map, FleckDefOf.ExplosionFlash, 1.2f);
            DoShake(0.12f, 30);
        }
    }

    /// <summary>背水还在时的持续光效：每 0.5 秒一点火光 + 小火花，满层再加热浪。</summary>
    internal static void PlayBackWaterAmbient(Pawn pawn, int stacks)
    {
        if (pawn == null || !pawn.Spawned || pawn.Map == null || stacks <= 0)
        {
            return;
        }

        Map map = pawn.Map;
        Vector3 pos = pawn.DrawPos;
        FleckMaker.ThrowFireGlow(pos, map, 0.3f + 0.06f * stacks);
        FleckMaker.ThrowMicroSparks(pos, map);

        if (stacks >= OneVsFiveUtility.MaxBackWaterStacks)
        {
            FleckMaker.ThrowHeatGlow(pawn.Position, map, 0.5f);
        }
    }

    /// <summary>「不死」触发：金色 DeathRefusalUse（有 Anomaly 才用）+ 爆闪 + 火光 + 震屏 + 金色「不死！」。</summary>
    internal static void PlayCheatDeath(Pawn pawn)
    {
        if (pawn == null || !pawn.Spawned || pawn.Map == null)
        {
            return;
        }

        Map map = pawn.Map;
        Vector3 pos = pawn.DrawPos;
        MoteMaker.ThrowText(pos, map, "不死！", UndyingText, 2.5f);
        FleckMaker.Static(pos, map, FleckDefOf.ExplosionFlash, 2f);
        FleckMaker.ThrowFireGlow(pos, map, 1.5f);
        FleckMaker.ThrowHeatGlow(pawn.Position, map, 1.3f);

        if (ModsConfig.AnomalyActive && EffecterDefOf.DeathRefusalUse != null)
        {
            Effecter effecter = EffecterDefOf.DeathRefusalUse.Spawn(pawn, map);
            map.effecterMaintainer.AddEffecterToMaintain(effecter, pawn, 120);
        }

        DoShake(0.45f, 90);
    }

    /// <summary>乘胜追击：目标位置一个橙色爆点 + 火光/火花。</summary>
    internal static void PlayPursuit(Pawn killer, Pawn victim)
    {
        if (killer == null || victim == null || !killer.Spawned || killer.Map == null)
        {
            return;
        }

        Map map = killer.Map;
        Vector3 pos = victim.Position.ToVector3Shifted();
        FleckMaker.Static(pos, map, FleckDefOf.ExplosionFlash, 0.75f);
        FleckMaker.ThrowFireGlow(pos, map, 0.8f);
        FleckMaker.ThrowMicroSparks(pos, map);
    }

    private static void DoShake(float magnitude, int duration)
    {
        if (Find.CameraDriver != null)
        {
            Find.CameraDriver.shaker.DoShake(magnitude, duration);
        }
    }
}
