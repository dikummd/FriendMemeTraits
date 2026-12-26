using UnityEngine;
using Verse;

namespace FriendMemeTraits;

/// <summary>模组本体。RimWorld 会反射找继承 Mod 的类，所以得是 public，构造函数也不能删。</summary>
public sealed class FriendMemeMod : Mod
{
    public const string DisplayName = "朋友梗特性合集";

    public static FriendMemeMod Instance { get; private set; }

    public static FriendMemeModSettings Settings { get; private set; }

    public FriendMemeMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<FriendMemeModSettings>();
    }

    public override string SettingsCategory()
    {
        return DisplayName;
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        FriendMemeModSettings settings = Settings;
        if (settings == null)
        {
            return;
        }

        Listing_Standard listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.Label(DisplayName);
        listing.GapLine();
        listing.CheckboxLabeled(
            "启用详细日志",
            ref settings.verboseLogging,
            "调试用：在游戏日志（Player.log）中输出本模组与 Qing 联动的详细运行信息。");
        listing.End();
    }
}
