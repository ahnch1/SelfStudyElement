using SelfStudy.Core.Arithmetic;

namespace SelfStudy.Core.Tests;

public class ProblemGeneratorTests
{
    static IReadOnlyList<MathProblem> Gen(MathOptions o, int seed = 1) => new ProblemGenerator(new Random(seed)).Generate(o);

    public static TheoryData<MathOperation, DigitMode, CarryMode> AllCombos()
    {
        var d = new TheoryData<MathOperation, DigitMode, CarryMode>();
        foreach (var op in Enum.GetValues<MathOperation>())
            foreach (var dg in Enum.GetValues<DigitMode>())
                foreach (var c in Enum.GetValues<CarryMode>())
                    d.Add(op, dg, c);
        return d;
    }

    [Theory]
    [MemberData(nameof(AllCombos))]
    public void FollowsRules(MathOperation op, DigitMode digits, CarryMode carry)
    {
        for (int seed = 0; seed < 20; seed++)
        foreach (var p in Gen(new MathOptions(op, digits, LayoutMode.Horizontal, carry, 20), seed))
        {
            Assert.True(p.Answer >= 0, p.Text);
            if (op == MathOperation.Add) Assert.Equal(MathOp.Add, p.Op);
            if (op == MathOperation.Subtract) Assert.Equal(MathOp.Subtract, p.Op);
            if (carry == CarryMode.None) Assert.False(p.HasCarry, p.Text);
            if (carry == CarryMode.With) Assert.True(p.HasCarry, p.Text);

            bool one = p.Op == MathOp.Add ? p.A < 10 && p.B < 10 : p.B < 10;
            if (digits == DigitMode.One) Assert.True(one, p.Text);
            if (digits == DigitMode.Two) Assert.True(p.A >= 10 && p.B >= 10, p.Text);
            if (p.Op == MathOp.Add && p.A >= 10) Assert.True(p.Answer <= ProblemGenerator.MaxSum, p.Text);
            if (p.Op == MathOp.Subtract && digits == DigitMode.One && p.HasCarry)
                Assert.InRange(p.A, 11, 18); // 십몇 − 몇
        }
    }

    [Fact]
    public void CountAndNoDuplicates()
    {
        var list = Gen(new MathOptions(MathOperation.Add, DigitMode.Two, Count: 20));
        Assert.Equal(20, list.Count);
        Assert.Equal(20, list.Select(p => (p.A, p.B)).Distinct().Count());
    }

    [Fact]
    public void AlternateLayout()
    {
        var list = Gen(new MathOptions(Layout: LayoutMode.Alternate, Count: 5));
        Assert.Equal([ProblemLayout.Horizontal, ProblemLayout.Vertical, ProblemLayout.Horizontal, ProblemLayout.Vertical, ProblemLayout.Horizontal],
            list.Select(p => p.Layout));
    }

    [Fact]
    public void OddCountIsNormalized() => Assert.Equal(10, new MathOptions(Count: 9).Normalize().Count);

    [Fact]
    public void ProblemText()
    {
        var p = new MathProblem(42, 17, MathOp.Subtract);
        Assert.Equal("42 − 17 = 25", p.Equation);
        Assert.True(p.HasCarry);
        Assert.Equal(2, p.Columns);
        Assert.Equal(3, new MathProblem(55, 45, MathOp.Add).Columns);
    }
}
