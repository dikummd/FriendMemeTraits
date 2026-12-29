using HarmonyLib;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「乘胜追击」：大灭期间被施放者亲手打到大灭里的敌人，每击倒/击杀一个给大灭续 6 分钟。
/// 击倒挂在 Pawn_HealthTracker.MakeDowned 的后面（dinfo.Instigator 是凶手）；
/// 击杀挂在 Pawn.Kill 的前面：Pawn.Kill 会先 base.Kill → Destroy，等它跑完 victim.Destroyed
/// 就是 true，GenHostility.HostileTo 对 Destroyed 的目标恒为 false，所以必须在 Kill 之前判定。
/// 两处都会经过 OneVsFiveUtility.NotifyEnemyDefeated，同一个敌人同一场大灭只算一次。
/// </summary>
[HarmonyPatch]
internal static class Patch_OneVsFiveKillReward
{
    [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeDowned")]
    [HarmonyPostfix]
    private static void MakeDownedPostfix(Pawn_HealthTracker __instance, DamageInfo? dinfo)
    {
        Pawn victim = __instance?.hediffSet?.pawn;
        Pawn killer = dinfo?.Instigator as Pawn;
        if (killer != null)
        {
            OneVsFiveUtility.NotifyEnemyDefeated(killer, victim);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    [HarmonyPrefix]
    private static void KillPrefix(Pawn __instance, DamageInfo? dinfo)
    {
        Pawn killer = dinfo?.Instigator as Pawn;
        if (killer != null)
        {
            OneVsFiveUtility.NotifyEnemyDefeated(killer, __instance);
        }
    }
}
