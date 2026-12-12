namespace SelfStudy.Core.Vocab;

/// <summary>
/// 단어장의 낱말 하나 (words.json 의 한 항목).
/// hanja 가 없으면 순우리말 → 한자 영역을 숨김. reading 은 한자 한 글자마다 훈과 음 (예: "배울 학")
/// pronunciation: 소리 나는 대로 (예: 색연필 → "생년필"), source: 낱말을 뽑은 교재. 뜻 · 예문은 없을 수 있음
/// </summary>
public sealed record WordEntry
{
    public string Word { get; init; } = "";
    public string? Hanja { get; init; }
    public string[]? Reading { get; init; }
    public string Meaning { get; init; } = "";
    public string Example { get; init; } = "";
    public int Grade { get; init; } = 1;
    public string? Pronunciation { get; init; }
    public string? Source { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasHanja => !string.IsNullOrWhiteSpace(Hanja);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasMeaning => !string.IsNullOrWhiteSpace(Meaning);

    /// <summary>퀴즈로 낼 수 있음 (뜻 또는 한자가 있어야 문제를 만들 수 있음)</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Quizzable => HasMeaning || HasHanja;

    /// <summary>한자 한 글자와 그 훈·음 (훈·음이 모자라면 null)</summary>
    public IReadOnlyList<(string Char, string? Reading)> HanjaChars()
    {
        if (!HasHanja) return [];
        var chars = System.Globalization.StringInfo.GetTextElementEnumerator(Hanja!.Trim());
        var list = new List<(string, string?)>();
        int i = 0;
        while (chars.MoveNext())
        {
            string c = chars.GetTextElement();
            if (string.IsNullOrWhiteSpace(c)) continue;
            string? r = Reading is { } rs && i < rs.Length ? rs[i] : null;
            list.Add((c, r));
            i++;
        }
        return list;
    }
}

/// <summary>외웠어요 / 모르겠어요 표시</summary>
public enum WordMark { None, Known, Unknown }
