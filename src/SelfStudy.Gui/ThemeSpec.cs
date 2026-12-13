using System.Reflection;
using System.Text.Json;

namespace SelfStudy.Gui;

/// <summary>
/// 디자인 테마 파일 (assets/ui/theme.json = doc/UI/theme_animal_tutor_v2.json, tools/build_assets.ps1 로 복사, 임베디드).
/// 색은 "colors.math_solve_screen.keypad.number_bg" 처럼 점으로 이은 경로로 읽음. 없거나 틀리면 기본값
/// </summary>
internal static class ThemeSpec
{
    static readonly JsonElement? Root = Load();

    static JsonElement? Load()
    {
        try
        {
            using var s = Assets.Open("theme.json");
            if (s is null) return null;
            using var doc = JsonDocument.Parse(s);
            return doc.RootElement.Clone();
        }
        catch (JsonException) { return null; }
    }

    static JsonElement? Find(string path)
    {
        if (Root is not { } e) return null;
        foreach (var part in path.Split('.'))
        {
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(part, out e)) return null;
        }
        return e;
    }

    /// <summary>"#RRGGBB" 색. 없으면 fallback</summary>
    public static Color Color(string path, Color fallback)
    {
        if (Find(path) is not { ValueKind: JsonValueKind.String } e) return fallback;
        try { return ColorTranslator.FromHtml(e.GetString()!); }
        catch (Exception ex) when (ex is ArgumentException or FormatException) { return fallback; }
    }

    /// <summary>추천 글꼴 이름들 ("Jua (배달의민족 주아체)" → "Jua")</summary>
    public static IEnumerable<string> RecommendedFonts()
    {
        if (Find("typography.recommended_fonts") is not { ValueKind: JsonValueKind.Array } e) yield break;
        foreach (var f in e.EnumerateArray())
            if (f.GetString() is { } name) yield return name.Split('(')[0].Trim();
    }
}

/// <summary>임베디드 그림 (솔루션 루트 assets/ui/*.png, tools/build_assets.ps1 로 doc/UI 원본을 줄여 만듦)</summary>
public static class Assets
{
    public const string MascotPuppy = "mascot_puppy";
    public const string MascotRabbit = "mascot_rabbit";
    public const string MascotRabbitCheer = "mascot_rabbit_cheer";
    public const string MascotOwl = "mascot_owl";
    public const string MascotDictionary = "mascot_dic";
    public const string Star = "icon_star";
    public const string Paw = "icon_paw";
    public const string Marble = "icon_marble";
    public const string WrongNote = "icon_wrong_note";
    public const string Settings = "icon_settings";

    static readonly Dictionary<string, Image?> Cache = [];

    internal static Stream? Open(string file) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream($"SelfStudy.Gui.Assets.{file}");

    /// <summary>그림 하나 (없으면 null). 함께 쓰므로 Dispose 하지 말 것</summary>
    public static Image? Get(string name)
    {
        if (Cache.TryGetValue(name, out var img)) return img;
        using var s = Open(name + ".png");
        Cache[name] = img = s is null ? null : new Bitmap(s);
        return img;
    }
}
