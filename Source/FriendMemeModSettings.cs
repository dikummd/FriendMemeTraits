using Verse;

namespace FriendMemeTraits;

/// <summary>
/// 本模组的 Mod 设置。新增设置项时在字段上写默认值，
/// 并在 <see cref="ExposeData"/> 里用 Scribe_* 存取即可。
/// </summary>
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
