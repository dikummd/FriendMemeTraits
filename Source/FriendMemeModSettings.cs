using Verse;

namespace FriendMemeTraits;

/// <summary>Mod 设置，目前就一个详细日志开关。</summary>
public sealed class FriendMemeModSettings : ModSettings
{
    public bool verboseLogging;

    public static bool VerboseLogging
    {
        get { return FriendMemeMod.Settings != null && FriendMemeMod.Settings.verboseLogging; }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref verboseLogging, "verboseLogging", false);
    }
}
