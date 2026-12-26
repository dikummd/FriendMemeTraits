using HarmonyLib;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.SolarEmployee;

/// <summary>
/// 原版太阳能板：
///   DesiredPowerOutput = Lerp(0, 满功率, map.skyManager.CurSkyGlow) * 无屋顶比例
/// 当且仅当发生以下情况时，把输出抬到满功率 * 无屋顶比例：
///   · 地图「天空亮度」≤ SkyManager.NightMaxCelGlow（0.1，即夜间最暗的一段）
///   · 地图上存在带 FRIENDMEME_InfiniteSolarStaff 的已生成小人
/// 屋顶遮挡比例照常生效，所以全屋顶的太阳能板仍然不发电。
/// </summary>
[HarmonyPatch(typeof(CompPowerPlantSolar), "DesiredPowerOutput", MethodType.Getter)]
internal static class Patch_CompPowerPlantSolar_DesiredPowerOutput
{
    private static void Postfix(CompPowerPlantSolar __instance, ref float __result)
    {
        ThingWithComps parent = __instance.parent;
        if (parent == null)
        {
            return;
        }

        Map map = parent.Map;
        if (map == null)
        {
            return;
        }

        SkyManager sky = map.skyManager;
        if (sky == null || sky.CurSkyGlow > SkyManager.NightMaxCelGlow)
        {
            return;
        }

        if (!SolarEmployeeUtility.MapHasSolarEmployee(map))
        {
            return;
        }

        float fullPower = 0f - __instance.Props.PowerConsumption;
        if (fullPower <= 0f)
        {
            return;
        }

        float powered = fullPower * RoofedPowerOutputFactor(parent, map);
        if (powered > __result)
        {
            __result = powered;
        }
    }

    /// <summary>与 CompPowerPlantSolar.RoofedPowerOutputFactor 相同的算法（它是 private）。</summary>
    private static float RoofedPowerOutputFactor(ThingWithComps parent, Map map)
    {
        int total = 0;
        int roofed = 0;
        foreach (IntVec3 cell in parent.OccupiedRect())
        {
            total++;
            if (map.roofGrid.Roofed(cell))
            {
                roofed++;
            }
        }

        if (total == 0)
        {
            return 0f;
        }

        return (float)(total - roofed) / total;
    }
}
