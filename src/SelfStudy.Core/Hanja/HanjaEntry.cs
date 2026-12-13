using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SelfStudy.Core.Hanja;

/// <summary>
/// 배정한자 한 글자 (hanja.json 의 한 항목, tools/build_hanja.ps1 로 만듦).
/// sound = 대표음, level = 급수 두 자리 (HanjaLevel), reading = 대표훈음 (예: "옳을 가:", 여러 개면 " | " 로 구분),
/// strokes = 부수를 뺀 획수, totalStrokes = 총 획수, long = 음표 (":" 긴소리, "(:)" 길게 · 짧게 모두)
/// </summary>
public sealed record HanjaEntry
{
    public string Char { get; init; } = "";
    public string Sound { get; init; } = "";
    public string Level { get; init; } = "";
    public string Reading { get; init; } = "";
    public string Radical { get; init; } = "";
    public int Strokes { get; init; }
    public int TotalStrokes { get; init; }
    public string Long { get; init; } = "";

    [JsonIgnore]
    public HanjaLevel LevelInfo => HanjaLevel.FromCode(Level);

    /// <summary>훈음 여러 개 (" | " 로 나눔)</summary>
    [JsonIgnore]
    public IReadOnlyList<string> Readings => Reading.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>훈음을 이루는 낱말들 (괄호 · 음표 뺌, 예: "대쪽/간략할 간(:)" → 대쪽, 간략할, 간). 검색용</summary>
    [JsonIgnore]
    public IReadOnlyList<string> Words => NotWord.Replace(Reading, "").Split([' ', '/', '|', ','], StringSplitOptions.RemoveEmptyEntries);

    static readonly Regex NotWord = new(@"\([^)]*\)|\[[^\]]*\]|:", RegexOptions.Compiled);

    /// <summary>음표 설명</summary>
    [JsonIgnore]
    public string LongText => Long switch
    {
        ":" => "긴소리 (:)",
        "(:)" => "길게도 짧게도 소리 나요 (:)",
        _ => "짧은 소리",
    };
}
