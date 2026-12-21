using System.Text.Json;
using System.Text.Json.Serialization;
using SelfStudy.Core.Text;

namespace SelfStudy.Core.Classics;

/// <summary>사전 모드의 한문 책: 천자문 · 명심보감 · 사자성어</summary>
public enum PhraseBookKind { Cheonjamun, Myeongsim, Idioms }

/// <summary>
/// 한문 책 하나 (reference/cheonjamun.json · myeongsimbogam.json · sajaseongeo.json).
/// {"title", "source", "noteLabel", "items": [{"group", "hanja", "reading", "meaning", "note"}]}
/// </summary>
public sealed class PhraseBook
{
    public static string FileName(PhraseBookKind kind) => kind switch
    {
        PhraseBookKind.Cheonjamun => "cheonjamun.json",
        PhraseBookKind.Myeongsim => "myeongsimbogam.json",
        _ => "sajaseongeo.json",
    };

    public static string DefaultTitle(PhraseBookKind kind) => kind switch
    {
        PhraseBookKind.Cheonjamun => "천자문",
        PhraseBookKind.Myeongsim => "명심보감",
        _ => "사자성어",
    };

    /// <summary>앱 정보에 쓰는 출처</summary>
    public const string Credit = "천자문 원문 · 번역: 위키문헌 (퍼블릭 도메인)";

    public string Title { get; }
    public string Source { get; }

    /// <summary>Note 앞에 붙일 이름 (사자성어 = 글자 풀이, 천자문 = 도움말)</summary>
    public string NoteLabel { get; }

    public IReadOnlyList<PhraseEntry> Items { get; }

    public PhraseBook(string title, string source, string noteLabel, IEnumerable<PhraseEntry> items)
    {
        Title = title;
        Source = source;
        NoteLabel = noteLabel;
        Items = items.ToList();
    }

    public static PhraseBook Empty(PhraseBookKind kind) => new(DefaultTitle(kind), "", "도움말", []);

    sealed class Raw
    {
        [JsonPropertyName("title")] public string? Title { get; set; }
        [JsonPropertyName("source")] public string? Source { get; set; }
        [JsonPropertyName("noteLabel")] public string? NoteLabel { get; set; }
        [JsonPropertyName("items")] public List<PhraseEntry?>? Items { get; set; }
    }

    public static PhraseBook Load(PhraseBookKind kind, string path)
    {
        if (!File.Exists(path)) throw new PhraseBookException($"{DefaultTitle(kind)} 파일이 없어요: {path}");
        return Parse(kind, File.ReadAllText(path));
    }

    /// <summary>JSON 을 읽음. 한자가 빈 항목은 건너뛰고 앞뒤 공백 정리</summary>
    public static PhraseBook Parse(PhraseBookKind kind, string json)
    {
        Raw? raw;
        try { raw = JsonSerializer.Deserialize<Raw>(json, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException ex) { throw new PhraseBookException($"{DefaultTitle(kind)} 파일 형식이 잘못됐어요: {ex.Message}", ex); }
        var items = (raw?.Items ?? [])
            .Where(e => e is not null && !string.IsNullOrWhiteSpace(e.Hanja))
            .Select(e => e! with
            {
                Group = e.Group?.Trim() ?? "",
                Hanja = e.Hanja.Trim(),
                Reading = e.Reading?.Trim() ?? "",
                Meaning = e.Meaning?.Trim() ?? "",
                Note = e.Note?.Trim() ?? "",
            });
        return new PhraseBook(
            string.IsNullOrWhiteSpace(raw?.Title) ? DefaultTitle(kind) : raw.Title.Trim(),
            raw?.Source?.Trim() ?? "",
            string.IsNullOrWhiteSpace(raw?.NoteLabel) ? "도움말" : raw.NoteLabel.Trim(),
            items);
    }

    /// <summary>
    /// 찾기 (띄어쓰기 무시). 순서: 독음이 그 말로 시작 → 한자에 들어 있음 → 독음에 들어 있음
    /// → 초성 (ㅇㅅㅇㅈ → 일석이조) → 뜻풀이 · 글자 풀이 · 묶음에 들어 있음. 같은 순위는 책 순서. 빈 검색어 = 모두
    /// </summary>
    public IReadOnlyList<PhraseEntry> Search(string? query)
    {
        string q = Compact(query ?? "");
        if (q.Length == 0) return Items;
        return Items
            .Select(e => (Entry: e, Rank: Rank(e, q)))
            .Where(x => x.Rank >= 0)
            .OrderBy(x => x.Rank) // 안정 정렬 → 같은 순위는 책 순서
            .Select(x => x.Entry)
            .ToList();
    }

    static int Rank(PhraseEntry e, string q)
    {
        string reading = Compact(e.Reading);
        if (reading.StartsWith(q, StringComparison.Ordinal)) return 0;
        if (Compact(e.Hanja).Contains(q, StringComparison.Ordinal)) return 1;
        if (reading.Contains(q, StringComparison.Ordinal)) return 2;
        if (q.All(IsJamo) && Korean.Initials(reading).Contains(q, StringComparison.Ordinal)) return 3;
        if (Compact(e.Meaning).Contains(q, StringComparison.Ordinal) || Compact(e.Note).Contains(q, StringComparison.Ordinal)
            || Compact(e.Group).Contains(q, StringComparison.Ordinal)) return 4;
        return -1;
    }

    static bool IsJamo(char c) => c is >= 'ㄱ' and <= 'ㅎ';

    static string Compact(string s) => new(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
}

public sealed class PhraseBookException(string message, Exception? inner = null) : Exception(message, inner);
