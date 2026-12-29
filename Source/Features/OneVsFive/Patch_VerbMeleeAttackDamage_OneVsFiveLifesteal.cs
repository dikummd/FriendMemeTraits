using HarmonyLib;
using RimWorld;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「嗜血」：大灭期间近战命中敌人后按实际伤害回血。
/// 挂在 Verb_MeleeAttackDamage.ApplyMeleeDamageToTarget 的后面（和青的吸血同一挂法），
/// 拿到的 DamageResult.totalDamageDealt 是扣完护甲、部位减伤之后真正打掉的血。
/// </summary>
[HarmonyPatch(typeof(Verb_MeleeAttackDamage), "ApplyMeleeDamageToTarget")]
internal static class Patch_VerbMeleeAttackDamage_OneVsFiveLifesteal
{
    private static void Postfix(Verb_MeleeAttackDamage __instance, LocalTargetInfo target, DamageWorker.DamageResult __result)
    {
        if (__result == null || __result.totalDamageDealt <= 0f)
        {
            return;
        }

        Pawn caster = __instance.CasterPawn;
        Pawn victim = target.Pawn;
        if (caster == null || victim == null || caster == victim || caster.Dead || !caster.Spawned)
        {
            return;
        }

        if (!victim.HostileTo(caster) || OneVsFiveUtility.GetState(caster) == null)
        {
            return;
        }

        OneVsFiveUtility.ApplyLifesteal(caster, __result.totalDamageDealt);
    }
}
