using System;
using Verse;

namespace FriendMemeTraits;

/// <summary>日志都从这里走，QingCompat 那边也用。Debug 输出默认关着，在设置页里开。</summary>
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
