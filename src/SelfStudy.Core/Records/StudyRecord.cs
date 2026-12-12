using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Records;

/// <summary>문제 하나의 풀이 기록 (문제, 입력값, 정답 여부, 힌트 사용 여부)</summary>
public sealed record ProblemLog(string Problem, int Answer, List<int> Inputs, bool FirstTry, bool Solved, bool HintUsed)
{
    public static ProblemLog From(ProblemRecord r) =>
        new(r.Problem.Text, r.Problem.Answer, [.. r.Inputs], r.FirstTry, r.Solved, r.HintUsed);
}

/// <summary>수학 연습 한 판의 기록</summary>
public sealed record MathSessionLog(DateTime When, string Options, int Total, int FirstTry, int Hints, List<ProblemLog> Problems)
{
    public static MathSessionLog From(MathSession s, DateTime when) =>
        new(when, s.Options.Describe(), s.Count, s.FirstTryCount, s.HintCount, s.Records.Select(ProblemLog.From).ToList());
}

/// <summary>단어 퀴즈 한 판의 기록</summary>
public sealed record QuizLog(DateTime When, int Total, int FirstTry);

/// <summary>학습 기록 전체 (exe 옆 records\study.json)</summary>
public sealed class StudyRecord
{
    /// <summary>오래된 기록부터 지워 이 개수만 남김</summary>
    public const int MaxLogs = 300;

    public Dictionary<string, WordMark> WordMarks { get; set; } = [];
    public List<MathSessionLog> MathLogs { get; set; } = [];
    public List<QuizLog> QuizLogs { get; set; } = [];
    public MathOptions? LastMathOptions { get; set; }

    public WordMark MarkOf(string word) => WordMarks.GetValueOrDefault(word);

    public void SetMark(string word, WordMark mark)
    {
        if (mark == WordMark.None) WordMarks.Remove(word);
        else WordMarks[word] = mark;
    }

    public void Add(MathSessionLog log) => AddCapped(MathLogs, log);

    public void Add(QuizLog log) => AddCapped(QuizLogs, log);

    static void AddCapped<T>(List<T> list, T item)
    {
        list.Add(item);
        if (list.Count > MaxLogs) list.RemoveRange(0, list.Count - MaxLogs);
    }

    /// <summary>그날 한 번에 맞힌 수학 문제 수 (시작 화면의 별)</summary>
    public int StarsOn(DateTime day) => MathLogs.Where(l => l.When.Date == day.Date).Sum(l => l.FirstTry);
}
