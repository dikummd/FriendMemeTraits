using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace FriendMemeTraits.QingCompat;

/// <summary>
/// Qing 联动程序集的启动入口：只给本程序集里的 [HarmonyPatch] 类打补丁。
/// 用独立的 Harmony 实例，不碰主模组的 "Q.M.Patch" 也不碰主程序集的 "wawuren.friendmemetraits"。
/// 因为本程序集位于 1.7-QingCompat 条件目录，只有 Qing.More.Traits2 激活时才会被加载并运行。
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
            FriendMemeLog.Message("Qing compatibility layer loaded (v0.2.0).");
        }
        catch (Exception exception)
        {
            FriendMemeLog.Error("Qing compatibility bootstrap failed.", exception);
        }
    }
}
