using HarmonyLib;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 「乘胜追击」：大灭期间被施放者亲手打到大灭里的敌人，每击倒/击杀一个给大灭续 6 分钟。
/// 击倒挂在 Pawn_HealthTracker.MakeDowned（dinfo.Instigator 是凶手），
/// 直接打死挂在 Pawn.Kill 的后面；两处都会经过 OneVsFiveUtility.NotifyEnemyDefeated，
/// 同一个敌人同一场大灭只算一次。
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
    [HarmonyPostfix]
    private static void KillPostfix(Pawn __instance, DamageInfo? dinfo)
    {
        Pawn killer = dinfo?.Instigator as Pawn;
        if (killer != null)
        {
            OneVsFiveUtility.NotifyEnemyDefeated(killer, __instance);
        }
    }
}
