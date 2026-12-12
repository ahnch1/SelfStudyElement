namespace SelfStudy.Core.Arithmetic;

/// <summary>
/// 랜덤 계산 문제 (기획서 4.2)
///   덧셈 한 자리: a, b ∈ [1, 9]  (받아올림 있음 = 합이 10 이상)
///   덧셈 두 자리: a, b ∈ [10, 99], 합 ≤ 100, 받아올림 = 일의 자리 합 ≥ 10
///   뺄셈: 항상 a ≥ b (음수 없음). 한 자리 받아내림 있음 = 십몇 − 몇 (예: 13 − 5)
///   두 자리 받아내림 = a의 일의 자리 &lt; b의 일의 자리
/// 한 세트 안에서는 같은 문제를 되도록 내지 않음
/// </summary>
public sealed class ProblemGenerator(Random rng)
{
    public const int MaxSum = 100;

    public IReadOnlyList<MathProblem> Generate(MathOptions options)
    {
        options = options.Normalize();
        var list = new List<MathProblem>();
        var seen = new HashSet<(int, int, MathOp)>();
        for (int i = 0; i < options.Count; i++)
        {
            MathProblem p;
            int tries = 0;
            do p = Make(options, i);
            while (!seen.Add((p.A, p.B, p.Op)) && ++tries < 50);
            list.Add(p);
        }
        return list;
    }

    /// <summary>설정에 맞는 i번째 문제 (번갈아 표시는 짝수 가로 · 홀수 세로)</summary>
    public MathProblem Make(MathOptions o, int index)
    {
        var op = o.Operation switch
        {
            MathOperation.Add => MathOp.Add,
            MathOperation.Subtract => MathOp.Subtract,
            _ => rng.Coin() ? MathOp.Add : MathOp.Subtract,
        };
        int digits = o.Digits switch { DigitMode.One => 1, DigitMode.Two => 2, _ => rng.Coin() ? 1 : 2 };
        bool carry = o.Carry switch { CarryMode.None => false, CarryMode.With => true, _ => rng.Coin() };
        var layout = o.Layout switch
        {
            LayoutMode.Horizontal => ProblemLayout.Horizontal,
            LayoutMode.Vertical => ProblemLayout.Vertical,
            _ => index % 2 == 0 ? ProblemLayout.Horizontal : ProblemLayout.Vertical,
        };
        var (a, b) = op == MathOp.Add ? MakeAdd(digits, carry) : MakeSubtract(digits, carry);
        return new MathProblem(a, b, op, layout);
    }

    (int, int) MakeAdd(int digits, bool carry)
    {
        int a, b;
        if (digits == 1)
        {
            do { a = rng.Between(1, 9); b = rng.Between(1, 9); }
            while (a + b >= 10 != carry);
            return (a, b);
        }
        do { a = rng.Between(10, 99); b = rng.Between(10, 99); }
        while (a + b > MaxSum || a % 10 + b % 10 >= 10 != carry);
        return (a, b);
    }

    (int, int) MakeSubtract(int digits, bool borrow)
    {
        int a, b;
        if (digits == 1)
        {
            if (!borrow)
            {
                a = rng.Between(1, 9); b = rng.Between(1, 9);
                return a >= b ? (a, b) : (b, a);
            }
            do { a = rng.Between(11, 18); b = rng.Between(2, 9); }
            while (a % 10 >= b);
            return (a, b);
        }
        do
        {
            a = rng.Between(10, 99); b = rng.Between(10, 99);
            if (a < b) (a, b) = (b, a);
        }
        while (a % 10 < b % 10 != borrow);
        return (a, b);
    }
}
