using System;
using Verse;

namespace FriendMemeTraits;

/// <summary>
/// 统一的日志出口。QingCompat 程序集也会调用这里（同一个 Mod 的两个 DLL）。
/// 详细日志默认关闭，在 Mod 设置页的「启用详细日志」打开。
/// </summary>
public static class FriendMemeLog
{
    private const string Prefix = "[FriendMemeTraits] ";

    public static void Debug(string message)
    {
        if (FriendMemeModSettings.VerboseLogging)
        {
            Log.Message(Prefix + message);
        }
    }

    public static void Message(string message)
    {
        Log.Message(Prefix + message);
    }

    public static void Warning(string message)
    {
        Log.Warning(Prefix + message);
    }

    public static void Error(string message, Exception exception = null)
    {
        Log.Error(Prefix + message + (exception == null ? string.Empty : "\n" + exception));
    }
}
