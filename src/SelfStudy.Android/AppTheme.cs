using Android.Content;
using System.Text.Json;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>
/// '동물 친구들 튜터' 테마 색 (assets/ui/theme.json, Windows Gui 의 Theme 와 같은 파일).
/// "colors.home_screen.math_card.body" 처럼 점으로 이은 경로로 읽고, 없으면 기본값
/// </summary>
public static class AppTheme
{
    static JsonElement? root;

    public static void Load(Context context)
    {
        if (root is not null) return;
        try
        {
            using var stream = context.Assets!.Open("theme.json");
            using var doc = JsonDocument.Parse(stream);
            root = doc.RootElement.Clone();
        }
        catch (Exception ex) when (ex is IOException or Java.IO.IOException or JsonException) { root = default(JsonElement); }
    }

    public static Color C(string path, string fallback)
    {
        if (root is { } e)
        {
            foreach (var part in ("colors." + path).Split('.'))
            {
                if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(part, out e)) return Color.ParseColor(fallback);
            }
            if (e.ValueKind == JsonValueKind.String)
            {
                try { return Color.ParseColor(e.GetString()!); }
                catch (Java.Lang.IllegalArgumentException) { }
            }
        }
        return Color.ParseColor(fallback);
    }

    public static Color Background => C("background.main", "#FDF5E2");
    public static Color BottomBanner => C("background.bottom_banner", "#FFEDC9");
    public static Color Text => C("text.primary", "#5C4332");
    public static Color SubText => C("text.secondary", "#7A6252");
    public static Color BadgeBack => C("home_screen.status_badge.background", "#EDE2FA");
    public static Color BadgeText => C("home_screen.status_badge.text", "#6B4FA2");
    public static Color FooterText => C("math_intro_screen.btn_start.border", "#D97524");

    /// <summary>과목 카드 색 (header · body · border)</summary>
    public static (Color Header, Color Body, Color Border) Card(string name) => (
        C($"home_screen.{name}.header", "#FFFFFF"), C($"home_screen.{name}.body", "#CCCCCC"), C($"home_screen.{name}.border", "#999999"));
}
