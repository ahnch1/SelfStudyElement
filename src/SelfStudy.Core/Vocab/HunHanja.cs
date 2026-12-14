namespace SelfStudy.Core.Vocab;

/// <summary>
/// 낱말과 뜻이 같은 한자 하나 (kice_dict.json 의 hunHanja, tools/build_word_hanja.py 로 만듦):
/// 훈이 그 낱말인 배정한자 (나무 → 木 "나무 목", 가다 → 去 "갈 거"). Reading = 맞은 훈음 (음표 뺌)
/// </summary>
public sealed record HunHanja
{
    public string Char { get; init; } = "";
    public string Reading { get; init; } = "";

    /// <summary>음 (훈음의 끝 낱말, 예: "나무 목" → 목)</summary>
    public string Sound => Split().Sound;

    /// <summary>뜻 = 훈 (훈음에서 음을 뺀 앞부분, 예: "틈/겨를 가" → "틈/겨를")</summary>
    public string Hun => Split().Hun;

    (string Hun, string Sound) Split()
    {
        string r = Reading.Trim();
        int cut = r.LastIndexOf(' ');
        return cut < 0 ? ("", r) : (r[..cut].Trim(), r[(cut + 1)..]);
    }
}
