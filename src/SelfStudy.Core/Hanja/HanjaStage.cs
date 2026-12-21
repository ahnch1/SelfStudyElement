using SelfStudy.Core.Classics;

namespace SelfStudy.Core.Hanja;

/// <summary>
/// 한자 공부 단계 하나: 시험 급수 (8급 · 7급Ⅱ …, 그 급수에서 새로 배우는 한자) 또는 천자문 묶음 (여덟 글자 열 줄 = 80자).
/// Code 는 마지막 단계 기억용: 급수 = 급수 코드 (0~82), 천자문 = 1000 + 묶음 번호
/// </summary>
public sealed record HanjaStage(string Name, int Code, IReadOnlyList<HanjaEntry> Entries)
{
    public const int CheonjamunBase = 1000;

    /// <summary>천자문 단계인지</summary>
    public bool IsCheonjamun => Code > CheonjamunBase;

    /// <summary>목록에 보일 이름 (글자 수 포함)</summary>
    public string ListName => $"{Name}  ({Entries.Count}자)";

    /// <summary>급수 단계 (한자가 있는 급수만, 쉬운 것부터) 다음에 천자문 묶음 단계</summary>
    public static List<HanjaStage> Build(HanjaDictionary dict, PhraseBook? cheonjamun)
    {
        var stages = new List<HanjaStage>();
        foreach (var exam in HanjaLevel.Exams)
        {
            var entries = dict.OfExam(exam);
            if (entries.Count > 0) stages.Add(new HanjaStage(exam.ExamName, exam.Code, entries));
        }
        if (cheonjamun is null) return stages;

        int number = 0, first = 1;
        foreach (var group in cheonjamun.Items.GroupBy(e => e.Group))
        {
            number++;
            var entries = group.SelectMany(e => e.Letters).Select(l => CheonjamunEntry(dict, l.Char, l.Sound)).ToList();
            int last = first + entries.Count - 1;
            stages.Add(new HanjaStage($"천자문 {number}묶음 ({first}~{last})", CheonjamunBase + number, entries));
            first = last + 1;
        }
        return stages;
    }

    /// <summary>천자문 글자의 사전 항목. 배정한자가 아닌 글자는 천자문 독음만 (급수 · 훈 없음 → 퀴즈에는 안 나옴)</summary>
    static HanjaEntry CheonjamunEntry(HanjaDictionary dict, string ch, string sound) =>
        dict.FindAny(ch) ?? new HanjaEntry { Char = ch, Sound = sound, Reading = sound };
}
