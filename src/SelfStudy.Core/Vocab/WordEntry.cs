namespace SelfStudy.Core.Vocab;

/// <summary>
/// 단어장의 낱말 하나 (kice_dict.json 의 한 항목: 낱말 · 품사 pos · 학년 · 학년 안 번호 no · 뜻풀이 senses).
/// Meaning 은 첫 뜻 (senses 가 있으면 읽을 때 채움). 아래 한자 · 훈음 · 발음 · 예문 · 교재는 파일에 있을 때만
/// (hanja 가 없으면 한자 영역을 숨김, reading 은 한자 한 글자마다 훈과 음, pronunciation 은 소리 나는 대로)
/// </summary>
public sealed record WordEntry
{
    public string Word { get; init; } = "";
    /// <summary>품사 (여럿이면 "명사 · 부사")</summary>
    public string? Pos { get; init; }
    /// <summary>뜻풀이 (사전 순서)</summary>
    public string[] Senses { get; init; } = [];
    /// <summary>학년 안 번호 (KICE 목록 차례)</summary>
    public int No { get; init; }
    public string? Hanja { get; init; }
    public string[]? Reading { get; init; }
    public string Meaning { get; init; } = "";
    public string Example { get; init; } = "";
    public int Grade { get; init; } = 1;
    public string? Pronunciation { get; init; }
    public string? Source { get; init; }
    /// <summary>뜻이 같은 한자 (훈이 이 낱말인 배정한자, 쉬운 급수부터). 없으면 빈 배열</summary>
    public HunHanja[] HunHanja { get; init; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasHanja => !string.IsNullOrWhiteSpace(Hanja);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasMeaning => !string.IsNullOrWhiteSpace(Meaning);

    /// <summary>
    /// 퀴즈에 보여 줄 뜻: 낱말이 그대로 들어 있지 않은 첫 뜻의 첫 문장 (예: 공부하다 = '공부를 하다' 는 답이 보이므로 건너뜀). 없으면 null
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? QuizMeaning
    {
        get
        {
            string stem = Stem(Word);
            var all = Senses.Length > 0 ? Senses : HasMeaning ? [Meaning] : [];
            string? pick = all.FirstOrDefault(s => stem.Length < 2 || !s.Replace(" ", "").Contains(stem, StringComparison.Ordinal));
            if (pick is null) return null;
            int cut = pick.IndexOf(". ", StringComparison.Ordinal); // 뜻풀이 뒤의 설명 문장은 빼고 첫 문장만
            return cut > 0 ? pick[..(cut + 1)] : pick;
        }
    }

    /// <summary>퀴즈로 낼 수 있음 (답이 드러나지 않는 뜻이나 한자가 있어야 문제를 만들 수 있음)</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Quizzable => QuizMeaning is not null || HasHanja;

    /// <summary>낱말의 줄기: 띄어쓰기 빼고 끝의 '하다' · '다' 를 뗌 (공부하다 → 공부, 가깝다 → 가깝)</summary>
    static string Stem(string word)
    {
        string w = word.Replace(" ", "");
        if (w.EndsWith("하다", StringComparison.Ordinal)) return w[..^2];
        return w.EndsWith('다') ? w[..^1] : w;
    }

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
