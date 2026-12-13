using System.Text.Json.Serialization;
using SelfStudy.Core.Arithmetic;

namespace SelfStudy.Core.Records;

public enum StudyKind { Math, WrongNote }

public enum StudyStatus { InProgress, Done }

/// <summary>
/// 오늘의 학습 하나 (우선 수학): 처음 문제를 다 푼 뒤, 한 번에 맞히지 못한 문제를 모두 맞힐 때까지 다시 풂.
/// 판(Round)마다 결과를 기록. 남은 문제(Pending)가 없으면 완료.
/// 점수 = 첫 판에서 한 번에 맞힌 비율 (100점 만점)
/// </summary>
public sealed class StudyTask
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public StudyKind Kind { get; set; } = StudyKind.Math;
    public DateTime Started { get; set; }
    public DateTime? Finished { get; set; }
    public MathOptions? Options { get; set; }
    public int Total { get; set; }

    /// <summary>다음 판에 풀 문제 (처음엔 전부, 판이 끝나면 한 번에 맞히지 못한 문제)</summary>
    public List<MathProblem> Pending { get; set; } = [];

    public List<MathSessionLog> Rounds { get; set; } = [];

    public static StudyTask Start(StudyKind kind, MathOptions options, IReadOnlyList<MathProblem> problems, DateTime when)
    {
        if (problems.Count == 0) throw new ArgumentException("문제가 없어요.", nameof(problems));
        return new() { Kind = kind, Started = when, Options = options, Total = problems.Count, Pending = [.. problems] };
    }

    /// <summary>같은 세트 = 같은 종류 · 같은 설정 (문제는 달라도 됨)</summary>
    public bool IsSameSet(StudyKind kind, MathOptions options) =>
        Kind == kind && Options is { } o && o.Normalize() == options.Normalize();

    /// <summary>덮어쓰기: 새 문제로 처음부터 (이전 판 기록은 지움, 시작 시각 = 지금)</summary>
    public void Restart(IReadOnlyList<MathProblem> problems, DateTime when)
    {
        if (problems.Count == 0) throw new ArgumentException("문제가 없어요.", nameof(problems));
        Started = when;
        Finished = null;
        Total = problems.Count;
        Pending = [.. problems];
        Rounds = [];
    }

    [JsonIgnore] public StudyStatus Status => Finished is null ? StudyStatus.InProgress : StudyStatus.Done;

    [JsonIgnore] public string Title => Kind == StudyKind.WrongNote ? "오답 노트" : "수학 연습";

    /// <summary>첫 판 점수 (아직 한 판도 끝내지 않았으면 null)</summary>
    [JsonIgnore] public int? Score => Rounds.Count == 0 || Rounds[0].Total == 0 ? null : Rounds[0].FirstTry * 100 / Rounds[0].Total;

    /// <summary>예: "수학 연습 10문제 완료 (80점)", "수학 연습 10문제 진행중 (80점)"</summary>
    [JsonIgnore]
    public string Summary
    {
        get
        {
            string status = Status == StudyStatus.Done ? "완료" : "진행중";
            string score = Score is { } s ? $" ({s}점)" : "";
            return $"{Title} {Total}문제 {status}{score}";
        }
    }

    /// <summary>판마다 한 번에 맞힌 수, 예: "8/10 → 1/2 → 1/1"</summary>
    [JsonIgnore] public string RoundsText => string.Join(" → ", Rounds.Select(r => $"{r.FirstTry}/{r.Total}"));

    /// <summary>이 학습에서 문제를 한 번에 맞히지 못한 판 수 (문제 글자 "27 + 15" 로 비교)</summary>
    public int MissCount(string problemText) =>
        Rounds.Count(r => r.Problems.Any(p => p.Problem == problemText && !p.FirstTry));

    /// <summary>한 판의 결과를 더함. 남은 문제를 바꾸고, 다 맞혔으면 완료</summary>
    public MathSessionLog AddRound(MathSession session, DateTime when)
    {
        if (Status == StudyStatus.Done) throw new InvalidOperationException("이미 끝난 학습이에요.");
        var log = MathSessionLog.From(session, when);
        Rounds.Add(log);
        Pending = [.. session.Missed];
        if (Pending.Count == 0) Finished = when;
        return log;
    }
}
