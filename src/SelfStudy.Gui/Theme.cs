using System.Drawing.Text;
using SelfStudy.Core.Hint;

namespace SelfStudy.Gui;

/// <summary>공용 색 · 글꼴. 글자와 버튼은 크게, 화면은 단순하게 (기획서 1. 설계 원칙)</summary>
public static class Theme
{
    public static readonly Color Background = Color.FromArgb(255, 249, 238);
    public static readonly Color Card = Color.White;
    public static readonly Color Text = Color.FromArgb(51, 51, 51);
    public static readonly Color SubText = Color.FromArgb(120, 112, 100);
    public static readonly Color Line = Color.FromArgb(230, 220, 200);

    public static readonly Color Blue = Color.FromArgb(30, 136, 229);
    public static readonly Color Orange = Color.FromArgb(245, 124, 0);
    public static readonly Color Green = Color.FromArgb(67, 160, 71);
    public static readonly Color Purple = Color.FromArgb(142, 84, 190);
    public static readonly Color Gray = Color.FromArgb(150, 150, 150);
    public static readonly Color Highlight = Color.FromArgb(255, 241, 168);
    public static readonly Color HanjaColor = Color.FromArgb(150, 60, 40);

    /// <summary>구슬 색: 첫 번째 수=파랑, 두 번째 수=주황, 새로 생긴 묶음=초록</summary>
    public static Color BeadColor(BeadRole role) => role switch
    {
        BeadRole.First => Blue,
        BeadRole.Second => Orange,
        _ => Green,
    };

    public const string UiFontName = "Malgun Gothic";

    static string? hanjaFontName;

    /// <summary>한자 글꼴: Noto Serif KR → 바탕 → 기본 글꼴 (설치된 것 중 첫 번째)</summary>
    public static string HanjaFontName => hanjaFontName ??= PickInstalled("Noto Serif KR", "Noto Serif CJK KR", "Batang", "바탕") ?? UiFontName;

    static string? PickInstalled(params string[] names)
    {
        using var fonts = new InstalledFontCollection();
        var installed = fonts.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return names.FirstOrDefault(installed.Contains);
    }

    static readonly Dictionary<(float, bool), Font> Cache = [];

    /// <summary>화면 글꼴 (포인트 단위, 같은 크기는 공유하므로 Dispose 하지 말 것)</summary>
    public static Font Font(float size, bool bold = false)
    {
        if (!Cache.TryGetValue((size, bold), out var f))
            Cache[(size, bold)] = f = new Font(UiFontName, size, bold ? FontStyle.Bold : FontStyle.Regular);
        return f;
    }

    public static Font Body => Font(13f);

    /// <summary>그림 그리기용 픽셀 단위 글꼴 (호출한 쪽에서 Dispose)</summary>
    public static Font PixelFont(float px, bool bold = false, string? family = null) =>
        new(family ?? UiFontName, Math.Max(1f, px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

    public static Color Lighten(Color c, float amount) => Color.FromArgb(c.A,
        (int)(c.R + (255 - c.R) * amount), (int)(c.G + (255 - c.G) * amount), (int)(c.B + (255 - c.B) * amount));
}
