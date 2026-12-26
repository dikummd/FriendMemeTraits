using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace FriendMemeTraits.Features.SolarEmployee;

/// <summary>
/// 「昼伏夜出」的状态管理：天没黑时给带特性的人挂上 Hediff，天黑、失去特性或离开地图时摘掉。
/// 属性惩罚本身写在这个 HediffDef 的 statOffsets 里（游戏会自己显示），这里只管进出状态。
/// RimWorld 的 Game.FillComponents 会自动发现 GameComponent 子类，不需要手动注册。
/// </summary>
public sealed class DaytimeDrowsinessManager : GameComponent
{
    private const int ScanIntervalTicks = 30;
    private const int WorldCleanupIntervalTicks = 600;
    private const string HediffDefName = "FRIENDMEME_Hediff_DaytimeDrowsiness";

    private int nextScanTick;
    private int nextWorldCleanupTick;
    private HediffDef drowsinessHediff;

    public DaytimeDrowsinessManager(Game game)
    {
    }

    public override void GameComponentTick()
    {
        base.GameComponentTick();
        TickManager tickManager = Find.TickManager;
        if (tickManager == null)
        {
            return;
        }

        int ticks = tickManager.TicksGame;
        if (ticks >= nextScanTick)
        {
            nextScanTick = ticks + ScanIntervalTicks;
            UpdateMaps();
        }

        if (ticks >= nextWorldCleanupTick)
        {
            nextWorldCleanupTick = ticks + WorldCleanupIntervalTicks;
            CleanupWorldPawns();
        }
    }

    private void UpdateMaps()
    {
        HediffDef hediffDef = GetHediffDef();
        if (hediffDef == null)
        {
            return;
        }

        List<Map> maps = Find.Maps;
        if (maps == null)
        {
            return;
        }

        for (int i = 0; i < maps.Count; i++)
        {
            Map map = maps[i];
            if (map?.mapPawns == null)
            {
                continue;
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int j = 0; j < pawns.Count; j++)
            {
                Pawn pawn = pawns[j];
                if (pawn?.health?.hediffSet == null)
                {
                    continue;
                }

                bool shouldHave = !pawn.Dead && SolarEmployeeUtility.IsDaytimeDrowsy(pawn);
                Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
                if (shouldHave && existing == null)
                {
                    pawn.health.AddHediff(HediffMaker.MakeHediff(hediffDef, pawn));
                }
                else if (!shouldHave && existing != null)
                {
                    pawn.health.RemoveHediff(existing);
                }
            }
        }
    }

    private void CleanupWorldPawns()
    {
        HediffDef hediffDef = GetHediffDef();
        WorldPawns worldPawns = Find.WorldPawns;
        if (hediffDef == null || worldPawns == null)
        {
            return;
        }

        List<Pawn> pawns = worldPawns.AllPawnsAlive;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn == null || pawn.Map != null || pawn.health?.hediffSet == null)
            {
                continue;
            }

            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
            if (existing != null)
            {
                pawn.health.RemoveHediff(existing);
            }
        }
    }

    private HediffDef GetHediffDef()
    {
        if (drowsinessHediff == null)
        {
            drowsinessHediff = DefDatabase<HediffDef>.GetNamedSilentFail(HediffDefName);
        }
        return drowsinessHediff;
    }
}
