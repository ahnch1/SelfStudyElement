using System.Text.Json.Serialization;
using SelfStudy.Core.Arithmetic;

namespace SelfStudy.Core.Records;

/// <summary>
/// 오답 노트의 문제 하나. 오늘의 학습에서 같은 문제를 여러 판 계속 틀리면 들어옴.
/// Misses = 노트에 오른 뒤까지 합쳐 한 번에 맞히지 못한 판 수, Mastered = 오답 노트 풀기에서 한 번에 맞힌 때
/// </summary>
public sealed class WrongNoteItem
{
    public MathProblem Problem { get; set; } = new(0, 0, MathOp.Add);
    public int Misses { get; set; }
    public DateTime FirstMissed { get; set; }
    public DateTime LastMissed { get; set; }
    public List<int> LastInputs { get; set; } = [];
    public DateTime? Mastered { get; set; }

    [JsonIgnore] public bool IsMastered => Mastered is not null;
}

/// <summary>오답 노트 규칙</summary>
public static class WrongNote
{
    /// <summary>한 학습 안에서 이만큼의 판을 한 번에 맞히지 못하면 "계속 틀리는 문제"</summary>
    public const int RepeatThreshold = 2;
}
