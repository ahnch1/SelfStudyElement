using System.Text.Json.Serialization;

namespace SelfStudy.Core.Classics;

/// <summary>
/// 한문 글 한 항목: 천자문 한 줄 (天地玄黃 宇宙洪荒) · 명심보감 한 구절 · 사자성어 하나.
/// Hanja 와 Reading 은 띄어쓰기 자리가 같음 (天地玄黃 宇宙洪荒 / 천지현황 우주홍황) → 글자마다 소리를 맞출 수 있음
/// </summary>
public sealed record PhraseEntry
{
    /// <summary>묶음: 천자문 몇째 묶음 · 명심보감 편 이름 · 사자성어 주제</summary>
    [JsonPropertyName("group")] public string Group { get; init; } = "";

    [JsonPropertyName("hanja")] public string Hanja { get; init; } = "";

    /// <summary>독음 (한글 소리)</summary>
    [JsonPropertyName("reading")] public string Reading { get; init; } = "";

    /// <summary>뜻풀이</summary>
    [JsonPropertyName("meaning")] public string Meaning { get; init; } = "";

    /// <summary>덧붙임 (사자성어 글자 풀이 · 천자문 각주). 없으면 빈 문자열</summary>
    [JsonPropertyName("note")] public string Note { get; init; } = "";

    /// <summary>목록에 보일 제목: 사자성어는 낱말, 나머지는 독음 앞부분</summary>
    public string Title => Reading.Length > 0 ? Reading : Hanja;

    /// <summary>띄어쓰기로 나눈 한자 마디 (天地玄黃 · 宇宙洪荒)</summary>
    public IReadOnlyList<string> HanjaWords => Hanja.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>글자 하나하나와 그 소리. 독음 글자 수가 다르면 소리는 빈 문자열</summary>
    public IReadOnlyList<(string Char, string Sound)> Letters
    {
        get
        {
            var chars = Hanja.Where(c => !char.IsWhiteSpace(c)).Select(c => c.ToString()).ToList();
            var sounds = Reading.Where(c => !char.IsWhiteSpace(c)).Select(c => c.ToString()).ToList();
            bool aligned = sounds.Count == chars.Count;
            return chars.Select((c, i) => (c, aligned ? sounds[i] : "")).ToList();
        }
    }
}
