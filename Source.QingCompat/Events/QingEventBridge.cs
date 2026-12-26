using System;
using System.Runtime.CompilerServices;
using QING_Traits.EventBus;

namespace FriendMemeTraits.QingCompat.Events;

/// <summary>
/// 把本模组的事件处理器挂到主模组的 <see cref="Qing_EventManager"/> 上。
/// 主模组在 <c>FinalizeInit</c> 里注册自己的处理器；补丁在我们这边（见 <see cref="QingEventBridgePatch"/>），
/// 所以用 ConditionalWeakTable 防同一 manager 重复注册。
/// </summary>
internal static class QingEventBridge
{
    private static readonly ConditionalWeakTable<Qing_EventManager, object> AttachedManagers =
        new ConditionalWeakTable<Qing_EventManager, object>();

    internal static void Attach(Qing_EventManager manager)
    {
        if (manager == null)
        {
            return;
        }

        object marker;
        if (AttachedManagers.TryGetValue(manager, out marker))
        {
            return;
        }

        AttachedManagers.Add(manager, new object());

        try
        {
            manager.RegisterHandler<TraitAddedEvent>(new TemplateTraitEventHandler());
            FriendMemeLog.Debug("Registered Qing event-bus handler(s) on Qing_EventManager.");
        }
        catch (Exception exception)
        {
            FriendMemeLog.Error("Failed to register Qing event-bus handler(s).", exception);
        }
    }
}
