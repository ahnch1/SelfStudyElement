namespace SelfStudy.Core.Arithmetic;

/// <summary>문제 하나의 풀이 기록: 넣은 답들, 힌트 사용, 맞힘 · 넘어감</summary>
public sealed class ProblemRecord(MathProblem problem)
{
    public MathProblem Problem { get; } = problem;
    public List<int> Inputs { get; } = [];
    public bool HintUsed { get; set; }
    public bool Solved { get; set; }
    public bool Skipped { get; set; }

    public int WrongCount => Inputs.Count(i => i != Problem.Answer);

    /// <summary>한 번에 맞힘 (힌트를 봤어도 첫 답이 맞으면 맞힘)</summary>
    public bool FirstTry => Solved && WrongCount == 0;
}

/// <summary>수학 연습 한 판: 한 화면에 한 문제씩, 맞히면 다음 문제</summary>
public sealed class MathSession
{
    /// <summary>이만큼 틀리면 힌트 버튼을 반짝임</summary>
    public const int HintFlashAfterWrong = 2;
    /// <summary>이만큼 틀리면 넘어가기를 보여 줌</summary>
    public const int SkipAfterWrong = 3;

    readonly List<ProblemRecord> records;

    public MathSession(MathOptions options, IReadOnlyList<MathProblem> problems)
    {
        if (problems.Count == 0) throw new ArgumentException("문제가 없어요.", nameof(problems));
        Options = options;
        records = problems.Select(p => new ProblemRecord(p)).ToList();
    }

    public MathOptions Options { get; }
    public IReadOnlyList<ProblemRecord> Records => records;
    public int Index { get; private set; }
    public int Count => records.Count;
    public bool IsFinished => Index >= records.Count;
    public ProblemRecord Current => records[Math.Min(Index, records.Count - 1)];

    /// <summary>답을 채점하고 기록. 맞으면 true</summary>
    public bool Submit(int answer)
    {
        var r = Current;
        if (r.Solved) return true;
        r.Inputs.Add(answer);
        if (answer == r.Problem.Answer) r.Solved = true;
        return r.Solved;
    }

    public void UseHint() => Current.HintUsed = true;

    public bool CanSkip => !Current.Solved && Current.WrongCount >= SkipAfterWrong;

    public void Skip() => Current.Skipped = true;

    /// <summary>다음 문제로. 끝났으면 false</summary>
    public bool MoveNext()
    {
        if (!IsFinished) Index++;
        return !IsFinished;
    }

    public int FirstTryCount => records.Count(r => r.FirstTry);
    public int HintCount => records.Count(r => r.HintUsed);

    /// <summary>한 번에 맞히지 못한 문제 (틀린 문제 다시 풀기)</summary>
    public IReadOnlyList<MathProblem> Missed => records.Where(r => !r.FirstTry).Select(r => r.Problem).ToList();
}
