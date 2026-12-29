using System.Reflection;
using HarmonyLib;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「嗜血」的 Combat Extended 版本。
/// CE 装了自己的 Verb_MeleeAttackCE（继承自 Verb_MeleeAttack，而不是 Verb_MeleeAttackDamage），
/// 重写了 ApplyMeleeDamageToTarget，所以原版那个 Harmony 补丁在装 CE 的存档里永远收不到调用。
/// 主程序集不能引用 CombatExtended.dll（没装 CE 的玩家会加载失败），所以用反射找类型和方法，
/// 找不到（没装 CE）就 Prepare 返回 false，整个补丁跳过。
/// </summary>
[HarmonyPatch]
internal static class Patch_VerbMeleeAttackCE_OneVsFiveLifesteal
{
    private const string CeVerbTypeName = "CombatExtended.Verb_MeleeAttackCE";
    private const string TargetMethodName = "ApplyMeleeDamageToTarget";

    private static MethodBase FindTargetMethod()
    {
        System.Type verbType = AccessTools.TypeByName(CeVerbTypeName);
        return verbType == null ? null : AccessTools.Method(verbType, TargetMethodName);
    }

    private static bool Prepare()
    {
        return FindTargetMethod() != null;
    }

    private static MethodBase TargetMethod()
    {
        return FindTargetMethod();
    }

    private static void Prefix(Verb __instance, LocalTargetInfo target, out bool __state)
    {
        __state = OneVsFiveUtility.IsLifestealHit(__instance, target);
    }

    private static void Postfix(Verb __instance, LocalTargetInfo target, DamageWorker.DamageResult __result, bool __state)
    {
        if (!__state)
        {
            return;
        }

        OneVsFiveUtility.ApplyLifestealIfHit(__instance.CasterPawn, __result, target.Pawn);
    }
}
