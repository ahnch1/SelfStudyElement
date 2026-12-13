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

    /// <summary>맞혔거나 넘어감 → 이 판에서 끝난 문제</summary>
    public bool IsDone => Solved || Skipped;

    /// <summary>한 번에 맞힘 (힌트를 봤어도 첫 답이 맞으면 맞힘)</summary>
    public bool FirstTry => Solved && WrongCount == 0;
}

/// <summary>
/// 수학 연습 한 판: 한 화면에 한 문제씩. 맞히면 아직 안 끝난 다음 문제로,
/// 이전 · 다음 문제로 자유롭게 옮겨 갈 수 있음. 모든 문제를 맞히거나 넘어가면 판이 끝남
/// </summary>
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
    public bool IsFinished => records.All(r => r.IsDone);
    public ProblemRecord Current => records[Index];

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

    /// <summary>아직 안 끝난 다음 문제로 (뒤로 찾고 없으면 앞에서부터). 모두 끝났으면 false</summary>
    public bool MoveNext()
    {
        for (int step = 1; step <= records.Count; step++)
        {
            int i = (Index + step) % records.Count;
            if (!records[i].IsDone) { Index = i; return true; }
        }
        return false;
    }

    public bool CanGoPrevious => Index > 0;
    public bool CanGoNext => Index < records.Count - 1;

    /// <summary>이전(-1) · 다음(+1) 문제로 옮김 (답하지 않아도 됨, 끝에서는 그대로)</summary>
    public void Go(int delta) => Index = Math.Clamp(Index + delta, 0, records.Count - 1);

    public int FirstTryCount => records.Count(r => r.FirstTry);
    public int HintCount => records.Count(r => r.HintUsed);

    /// <summary>한 번에 맞히지 못한 문제 (틀린 문제 다시 풀기)</summary>
    public IReadOnlyList<MathProblem> Missed => records.Where(r => !r.FirstTry).Select(r => r.Problem).ToList();
}
