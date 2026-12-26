using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace FriendMemeTraits;

/// <summary>
/// 独立主模组的启动入口：给主程序集里所有 [HarmonyPatch] 类打补丁。
/// 目前主程序集还没有补丁类（纯 XML 特性不需要补丁）；
/// 需要改动原版行为时，在 Source/ 下新增 class 并标 [HarmonyPatch] 即可被这里发现。
/// Qing 专属的补丁在 1.7-QingCompat 的程序集里，由 QingCompatBootstrap 负责。
/// </summary>
[StaticConstructorOnStartup]
internal static class FriendMemeBootstrap
{
    /// <summary>主模组的 Harmony 实例 id，全游戏唯一；不要和 QingCompat 的 id 混用。</summary>
    public const string HarmonyId = "wawuren.friendmemetraits";

    static FriendMemeBootstrap()
    {
        try
        {
            new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
            FriendMemeLog.Message("framework loaded (v0.2.0).");
        }
        catch (Exception exception)
        {
            FriendMemeLog.Error("Bootstrap failed.", exception);
        }
    }
}
