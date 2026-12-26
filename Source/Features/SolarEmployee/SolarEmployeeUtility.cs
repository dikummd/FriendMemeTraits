using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.SolarEmployee;

/// <summary>
/// 地图上有没有带「无限疯太阳能员工」的活人。
/// 太阳能板每 tick 都会读一次输出，不能每 tick 遍历全图，所以每张地图缓存 30 tick 再扫。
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

        TraitDef traitDef = GetTraitDef();
        bool found = false;
        if (traitDef != null)
        {
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn != null && !pawn.Dead && HasTrait(pawn))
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

    internal static TraitDef GetTraitDef()
    {
        TraitDef traitDef = solarEmployeeTrait;
        if (traitDef == null)
        {
            traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(TraitDefName);
            solarEmployeeTrait = traitDef;
        }
        return traitDef;
    }

    internal static bool HasTrait(Pawn pawn)
    {
        TraitDef traitDef = GetTraitDef();
        TraitSet traits = pawn?.story?.traits;
        return traitDef != null && traits != null && traits.GetTrait(traitDef) != null;
    }

    /// <summary>天没黑（不考虑雨雪之类的天气，只看当前天空亮度）。</summary>
    internal static bool IsDaytime(Pawn pawn)
    {
        Map map = pawn?.Map;
        SkyManager sky = map?.skyManager;
        return sky != null && sky.CurSkyGlow > SkyManager.NightMaxCelGlow;
    }

    internal static bool IsDaytimeDrowsy(Pawn pawn)
    {
        return pawn != null && HasTrait(pawn) && IsDaytime(pawn);
    }
}
