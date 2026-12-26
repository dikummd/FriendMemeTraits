using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace FriendMemeTraits.QingCompat;

/// <summary>
/// Qing 联动程序集的入口。以后 Qing 专用的 Harmony 补丁就放这里，
/// 用自己独立的 Harmony id，不去碰主模组和本模组主程序集的实例。
/// </summary>
[StaticConstructorOnStartup]
internal static class QingCompatBootstrap
{
    public const string HarmonyId = "wawuren.friendmemetraits.qingcompat";

    static QingCompatBootstrap()
    {
        try
        {
            new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
            FriendMemeLog.Message("Qing compat loaded (v0.2.0).");
        }
        catch (Exception exception)
        {
            FriendMemeLog.Error("Qing compatibility bootstrap failed.", exception);
        }
    }
}
