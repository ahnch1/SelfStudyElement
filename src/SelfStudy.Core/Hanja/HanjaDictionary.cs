using System.Text;
using System.Text.Json;

namespace SelfStudy.Core.Hanja;

/// <summary>한자 사전 (hanja.json). 대표음 가나다 순, 같은 음은 쉬운 급수부터</summary>
public sealed class HanjaDictionary
{
    public const string FileName = "hanja.json";

    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    readonly Dictionary<string, HanjaEntry> byChar = [];
    readonly Dictionary<string, HanjaEntry> byNormalized = [];

    public IReadOnlyList<HanjaEntry> Entries { get; }

    public HanjaDictionary(IEnumerable<HanjaEntry> entries)
    {
        Entries = entries
            .OrderBy(e => e.Sound, StringComparer.Ordinal) // 한글 음절은 코드 순서 = 가나다 순
            .ThenBy(e => e.LevelInfo.Difficulty)
            .ToList();
        foreach (var e in Entries)
        {
            byChar.TryAdd(e.Char, e);
            byNormalized.TryAdd(e.Char.Normalize(NormalizationForm.FormKC), e);
        }
    }

    public static HanjaDictionary Empty { get; } = new([]);

    public static HanjaDictionary Load(string path)
    {
        if (!File.Exists(path)) throw new HanjaDictionaryException($"한자 사전 파일이 없어요: {path}");
        return Parse(File.ReadAllText(path));
    }

    /// <summary>JSON 배열을 읽음. 한자가 빈 항목은 건너뛰고 앞뒤 공백을 정리</summary>
    public static HanjaDictionary Parse(string json)
    {
        List<HanjaEntry?>? raw;
        try { raw = JsonSerializer.Deserialize<List<HanjaEntry?>>(json, Options); }
        catch (JsonException ex) { throw new HanjaDictionaryException($"한자 사전 파일 형식이 잘못됐어요 (줄 {ex.LineNumber + 1}): {ex.Message}", ex); }

        return new HanjaDictionary((raw ?? [])
            .Where(e => e is not null && !string.IsNullOrWhiteSpace(e.Char))
            .Select(e => e! with
            {
                Char = e.Char.Trim(),
                Sound = e.Sound?.Trim() ?? "",
                Level = e.Level?.Trim() ?? "",
                Reading = e.Reading?.Trim() ?? "",
                Radical = e.Radical?.Trim() ?? "",
                Long = e.Long?.Trim() ?? "",
            }));
    }

    /// <summary>그 급수에서 새로 배우는 한자만 (급수 단위, 2급은 인명 · 지명용 포함), 대표음 순서</summary>
    public IReadOnlyList<HanjaEntry> OfExam(HanjaLevel exam) => Entries.Where(e => e.LevelInfo.Exam == exam).ToList();

    public HanjaEntry? Find(string hanja) => byChar.GetValueOrDefault(hanja);

    /// <summary>
    /// 글자 하나를 찾되 호환 한자도 맞춤: 사전은 金(U+F90A) · 不(U+F967) 처럼 호환 한자로 둔 글자가 있고,
    /// 천자문 · 사자성어 글은 통합 한자(U+91D1 …) → 둘 다 NFKC 로 맞춰 찾음
    /// </summary>
    public HanjaEntry? FindAny(string hanja) =>
        Find(hanja) ?? byNormalized.GetValueOrDefault(hanja.Normalize(NormalizationForm.FormKC));

    /// <summary>한자가 쓰인 낱말 예 (hanja_words.json, 읽은 쪽에서 넣음). 없으면 빈 예시</summary>
    public HanjaExamples Examples { get; set; } = HanjaExamples.Empty;

    /// <summary>부수의 훈음 (부수 글자가 사전에 있으면, 예: 宀 → "집 면")</summary>
    public string? RadicalReading(HanjaEntry e) => Find(e.Radical)?.Reading;

    /// <summary>
    /// 한글(또는 한자)로 찾기. 순서: 한자 글자 → 대표음 같음 → 초성 같음 (ㄱ, ㄴ …)
    /// → 훈이 같음 (집 → 집 가) → 훈이 그 말로 시작 (집게 겸) → 훈음에 들어 있음 (시집갈 가).
    /// 같은 순위 안에서는 사전 순서 (대표음 → 쉬운 급수). 빈 검색어 = 모두
    /// </summary>
    public IReadOnlyList<HanjaEntry> Search(string? query, Func<HanjaEntry, bool>? filter = null)
    {
        var source = filter is null ? Entries : Entries.Where(filter);
        string q = new((query ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (q.Length == 0) return source.ToList();

        return source
            .Select(e => (Entry: e, Rank: Rank(e, q)))
            .Where(x => x.Rank >= 0)
            .OrderBy(x => x.Rank) // OrderBy 는 안정 정렬 → 같은 순위는 사전 순서 그대로
            .Select(x => x.Entry)
            .ToList();
    }

    static int Rank(HanjaEntry e, string q)
    {
        if (e.Char == q) return 0;
        if (e.Sound == q) return 1;
        if (q.Length == 1 && Initial(e.Sound) is { } ini && ini == q[0]) return 2;
        var words = e.Words;
        if (words.Contains(q)) return 3;
        if (words.Any(w => w.StartsWith(q, StringComparison.Ordinal))) return 4;
        if (e.Reading.Replace(" ", "").Contains(q, StringComparison.Ordinal)) return 5;
        return -1;
    }

    static readonly string Initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";

    /// <summary>한글 음절의 초성 (호환 자모). 음절이 아니면 null</summary>
    public static char? Initial(string sound)
    {
        if (sound.Length == 0 || sound[0] is < '가' or > '힣') return null;
        return Initials[(sound[0] - '가') / (21 * 28)];
    }
}

public sealed class HanjaDictionaryException(string message, Exception? inner = null) : Exception(message, inner);
