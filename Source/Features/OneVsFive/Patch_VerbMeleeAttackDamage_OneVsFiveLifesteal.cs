using HarmonyLib;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「嗜血」：大灭期间近战命中敌人后按实际伤害回血（原版近战）。
/// 挂在 Verb_MeleeAttackDamage.ApplyMeleeDamageToTarget 的前后（和青的吸血同一挂法），
/// 拿到的 DamageResult.totalDamageDealt 是扣完护甲、部位减伤之后真正打掉的血。
/// 敌意检查必须放在 Prefix：如果这一刀把敌人打死了，Postfix 里 victim 已经 Destroyed，
/// GenHostility.HostileTo 对 Destroyed 的目标恒为 false，会让击杀那一刀的回血失效。
/// Combat Extended 的近战不走这个类，另见 Patch_VerbMeleeAttackCE_OneVsFiveLifesteal。
/// </summary>
[HarmonyPatch(typeof(Verb_MeleeAttackDamage), "ApplyMeleeDamageToTarget")]
internal static class Patch_VerbMeleeAttackDamage_OneVsFiveLifesteal
{
    private static void Prefix(Verb_MeleeAttackDamage __instance, LocalTargetInfo target, out bool __state)
    {
        __state = OneVsFiveUtility.IsLifestealHit(__instance, target);
    }

    private static void Postfix(Verb_MeleeAttackDamage __instance, LocalTargetInfo target, DamageWorker.DamageResult __result, bool __state)
    {
        if (!__state)
        {
            return;
        }

        OneVsFiveUtility.ApplyLifestealIfHit(__instance.CasterPawn, __result, target.Pawn);
    }
}
