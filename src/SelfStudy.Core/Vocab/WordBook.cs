using System.Text.Json;

namespace SelfStudy.Core.Vocab;

/// <summary>
/// 단어장 데이터 (kice_dict.json: KICE 읽기 검사지 부록 초등학교 기초 어휘, tools/build_kice.py 로 만듦).
/// 부모·교사가 파일을 직접 고쳐 단어를 더할 수 있다
/// </summary>
public sealed class WordBook
{
    public const string FileName = "kice_dict.json";

    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public IReadOnlyList<WordEntry> Words { get; }

    public WordBook(IEnumerable<WordEntry> words) => Words = words.ToList();

    public static WordBook Empty { get; } = new([]);

    public static WordBook Load(string path)
    {
        if (!File.Exists(path)) throw new WordBookException($"단어장 파일이 없어요: {path}");
        return Parse(File.ReadAllText(path));
    }

    /// <summary>JSON 배열을 읽음. 낱말이 빈 항목은 건너뛰고 앞뒤 공백을 정리</summary>
    public static WordBook Parse(string json)
    {
        List<WordEntry?>? raw;
        try { raw = JsonSerializer.Deserialize<List<WordEntry?>>(json, Options); }
        catch (JsonException ex) { throw new WordBookException($"단어장 파일 형식이 잘못됐어요 (줄 {ex.LineNumber + 1}): {ex.Message}", ex); }

        var words = (raw ?? [])
            .Where(w => w is not null && !string.IsNullOrWhiteSpace(w.Word))
            .Select(w => w! with
            {
                Word = w.Word.Trim(),
                Pos = string.IsNullOrWhiteSpace(w.Pos) ? null : w.Pos.Trim(),
                Senses = (w.Senses ?? []).Select(x => x?.Trim() ?? "").Where(x => x.Length > 0).ToArray(),
                Hanja = string.IsNullOrWhiteSpace(w.Hanja) ? null : w.Hanja.Trim(),
                Meaning = (string.IsNullOrWhiteSpace(w.Meaning) ? w.Senses?.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) : w.Meaning)?.Trim() ?? "",
                Example = w.Example?.Trim() ?? "",
                Pronunciation = string.IsNullOrWhiteSpace(w.Pronunciation) ? null : w.Pronunciation.Trim(),
                Source = string.IsNullOrWhiteSpace(w.Source) ? null : w.Source.Trim(),
                HunHanja = (w.HunHanja ?? []).Where(h => h is not null && !string.IsNullOrWhiteSpace(h.Char))
                    .Select(h => h with { Char = h.Char.Trim(), Reading = h.Reading?.Trim() ?? "" }).ToArray(),
            });
        return new WordBook(words);
    }

    public IEnumerable<int> Grades => Words.Select(w => w.Grade).Distinct().Order();

    /// <summary>교재 (처음 나온 순서)</summary>
    public IEnumerable<string> Sources => Words.Select(w => w.Source).OfType<string>().Distinct();
}

public sealed class WordBookException(string message, Exception? inner = null) : Exception(message, inner);
