using UnityEngine;
using Verse;

namespace FriendMemeTraits;

/// <summary>
/// RimWorld 通过反射找到程序集里继承 <see cref="Mod"/> 的类并调用它的构造函数，
/// 因此这个类必须 public、非 abstract，并保留 (ModContentPack) 构造函数。
/// 类名 / 文件名换掉也可以，但不要改成和兼容程序集里的类重名。
/// </summary>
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
