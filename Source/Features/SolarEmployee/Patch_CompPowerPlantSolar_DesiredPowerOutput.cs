using HarmonyLib;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.SolarEmployee;

/// <summary>
/// 原版太阳能板的输出 = 按天空亮度插值 × 没被屋顶盖住的比例。
/// 天黑了（天空亮度 ≤ 0.1）且地图上有带特性的人时，改成满功率 × 同样的屋顶比例。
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

    /// <summary>原版那个 private 的 RoofedPowerOutputFactor 是同样的算法。</summary>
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
