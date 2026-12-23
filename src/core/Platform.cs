using System.Linq;
using Godot;

namespace BloodyShooter.Core;

public static class Platform
{
    private static readonly string[] MobileFeatureTags = { "mobile", "web_android", "web_ios" };

    public static bool IsMobile => MobileFeatureTags.Any(OS.HasFeature);
}
