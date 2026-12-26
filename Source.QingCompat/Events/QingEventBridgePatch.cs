using HarmonyLib;
using QING_Traits.EventBus;

namespace FriendMemeTraits.QingCompat.Events;

[HarmonyPatch(typeof(Qing_EventManager), nameof(Qing_EventManager.FinalizeInit))]
internal static class QingEventBridgePatch
{
    private static void Postfix(Qing_EventManager __instance)
    {
        QingEventBridge.Attach(__instance);
    }
}
