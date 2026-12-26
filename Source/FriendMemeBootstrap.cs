using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace FriendMemeTraits;

/// <summary>
/// 主程序集启动入口：给这里所有带 [HarmonyPatch] 的类打补丁。
/// 目前只有太阳能板夜间发电那个。Qing 专用的补丁放在 QingCompat 程序集。
/// </summary>
[StaticConstructorOnStartup]
internal static class FriendMemeBootstrap
{
    /// <summary>自己用的 Harmony id，别和别的模组撞了。</summary>
    public const string HarmonyId = "wawuren.friendmemetraits";

    static FriendMemeBootstrap()
    {
        try
        {
            new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
            FriendMemeLog.Message("loaded (v0.2.0).");
        }
        catch (Exception exception)
        {
            FriendMemeLog.Error("Bootstrap failed.", exception);
        }
    }
}
