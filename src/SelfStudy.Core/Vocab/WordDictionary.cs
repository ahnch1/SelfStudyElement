namespace SelfStudy.Core.Vocab;

/// <summary>
/// 국어 사전: 단어장 낱말을 가나다 순으로 (한글로 시작하지 않는 낱말은 뒤에). 찾기 순서: 낱말이 같음 → 그 말로 시작 → 낱말에 들어 있음
/// → 한자에 들어 있음 → 뜻(어느 뜻풀이든)에 들어 있음. 띄어쓰기는 무시, 같은 순위는 가나다 순, 빈 검색어 = 모두.
/// 같은 낱말이 여러 학년에 있으면 (KICE 목록) 낮은 학년 하나만
/// </summary>
public sealed class WordDictionary
{
    public IReadOnlyList<WordEntry> Entries { get; }

    public WordDictionary(IEnumerable<WordEntry> words) =>
        Entries = words
            .OrderBy(w => w.Word.Length > 0 && w.Word[0] is >= '가' and <= '힣' ? 0 : 1)
            .ThenBy(w => Key(w.Word), StringComparer.Ordinal)
            .ThenBy(w => w.Grade)
            .DistinctBy(w => (Key(w.Word), w.Pos))
            .ToList();

    static string Key(string s) => new(s.Where(c => !char.IsWhiteSpace(c)).ToArray());

    public IReadOnlyList<WordEntry> Search(string? query)
    {
        string q = Key(query ?? "");
        if (q.Length == 0) return Entries;
        return Entries
            .Select(w => (Word: w, Rank: Rank(w, q)))
            .Where(x => x.Rank >= 0)
            .OrderBy(x => x.Rank)
            .Select(x => x.Word)
            .ToList();
    }

    static int Rank(WordEntry w, string q)
    {
        string word = Key(w.Word);
        if (word == q) return 0;
        if (word.StartsWith(q, StringComparison.Ordinal)) return 1;
        if (word.Contains(q, StringComparison.Ordinal)) return 2;
        if (w.Hanja is { } h && h.Contains(q, StringComparison.Ordinal)) return 3;
        if (Key(w.Meaning).Contains(q, StringComparison.Ordinal) || w.Senses.Any(s => Key(s).Contains(q, StringComparison.Ordinal))) return 4;
        return -1;
    }
}
