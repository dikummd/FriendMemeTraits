using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.SolarEmployee;

/// <summary>
/// 「无限疯太阳能员工」的公共判断逻辑。
/// 太阳能板的 DesiredPowerOutput 每 tick 都会被读取；如果每 tick 都遍历全图小人会很浪费，
/// 所以按 Map 缓存结果，30 tick（半秒）重新扫描一次。
/// 「有带此特性的人」= 地图上已生成（spawned）、未死亡、带该特性的任意阵营小人。
/// </summary>
internal static class SolarEmployeeUtility
{
    internal const string TraitDefName = "FRIENDMEME_InfiniteSolarStaff";

    private const int RefreshIntervalTicks = 30;

    private sealed class MapCache
    {
        internal int NextRefreshTick;
        internal bool HasSolarEmployee;
    }

    private static readonly ConditionalWeakTable<Map, MapCache> MapCaches =
        new ConditionalWeakTable<Map, MapCache>();

    private static TraitDef solarEmployeeTrait;

    internal static bool MapHasSolarEmployee(Map map)
    {
        if (map == null)
        {
            return false;
        }

        TickManager tickManager = Find.TickManager;
        if (tickManager == null)
        {
            return false;
        }

        int ticksGame = tickManager.TicksGame;
        MapCache cache = MapCaches.GetValue(map, _ => new MapCache());
        if (ticksGame < cache.NextRefreshTick)
        {
            return cache.HasSolarEmployee;
        }

        TraitDef traitDef = solarEmployeeTrait;
        if (traitDef == null)
        {
            traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(TraitDefName);
            solarEmployeeTrait = traitDef;
        }

        bool found = false;
        if (traitDef != null)
        {
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn == null || pawn.Dead)
                {
                    continue;
                }

                TraitSet traits = pawn.story?.traits;
                if (traits != null && traits.GetTrait(traitDef) != null)
                {
                    found = true;
                    break;
                }
            }
        }

        cache.HasSolarEmployee = found;
        cache.NextRefreshTick = ticksGame + RefreshIntervalTicks;
        return found;
    }
}
