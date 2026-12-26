using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace FriendMemeTraits.QingCompat;

/// <summary>
/// 装了 Qing.More.Traits2 才会加载到这个程序集。以后 Qing 专用的 Harmony 补丁就放这里，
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
