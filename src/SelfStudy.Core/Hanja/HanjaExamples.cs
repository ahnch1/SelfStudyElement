using System.Text.Json;

namespace SelfStudy.Core.Hanja;

/// <summary>한자가 쓰인 낱말 하나 (교실 · 敎室). Text = "교실(敎室)"</summary>
public sealed record HanjaExample(string Word, string Hanja)
{
    public string Text => $"{Word}({Hanja})";
}

/// <summary>
/// 한자마다 그 한자가 쓰인 낱말 예시 (hanja_words.json: {"敎": [["교실", "敎室"], …]}).
/// tools/build_hanja_words.py 가 국립국어원 한국어기초사전 (CC BY-SA 2.0 KR) 에서 만듦: 쉬운 어휘 등급 · 두 글자 먼저
/// </summary>
public sealed class HanjaExamples
{
    public const string FileName = "hanja_words.json";

    /// <summary>앱 정보에 쓰는 출처 (라이선스 조건: 저작자 표시)</summary>
    public const string Credit = "낱말 예: 국립국어원 한국어기초사전 (CC BY-SA 2.0 KR)";

    readonly Dictionary<string, HanjaExample[]> byChar;

    public HanjaExamples(Dictionary<string, HanjaExample[]> examples) => byChar = examples;

    public static HanjaExamples Empty { get; } = new([]);

    public int Count => byChar.Count;

    /// <summary>그 한자의 낱말 예 (없으면 빈 목록)</summary>
    public IReadOnlyList<HanjaExample> Of(string hanja) => byChar.GetValueOrDefault(hanja) ?? [];

    /// <summary>파일이 없거나 못 읽으면 빈 예시 (예시는 덤이라 앱은 그대로)</summary>
    public static HanjaExamples LoadOrEmpty(string path)
    {
        try { return File.Exists(path) ? Parse(File.ReadAllText(path)) : Empty; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Empty; }
    }

    /// <summary>JSON 을 읽음. 형식이 틀리면 빈 예시, [낱말, 한자] 가 아닌 항목은 건너뜀</summary>
    public static HanjaExamples Parse(string json)
    {
        Dictionary<string, string[][]>? raw;
        try { raw = JsonSerializer.Deserialize<Dictionary<string, string[][]>>(json); }
        catch (JsonException) { return Empty; }
        var map = new Dictionary<string, HanjaExample[]>();
        foreach (var (hanja, list) in raw ?? [])
        {
            var items = (list ?? []).Where(p => p is { Length: 2 } && !string.IsNullOrWhiteSpace(p[0]) && !string.IsNullOrWhiteSpace(p[1]))
                .Select(p => new HanjaExample(p[0].Trim(), p[1].Trim())).ToArray();
            if (items.Length > 0) map[hanja.Trim()] = items;
        }
        return new HanjaExamples(map);
    }
}
