using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;

namespace SelfStudy.Core.Tests;

public class HintBuilderTests
{
    static IEnumerable<MathProblem> AllProblems()
    {
        for (int a = 1; a <= 9; a++) for (int b = 1; b <= 9; b++) yield return new(a, b, MathOp.Add);
        for (int a = 10; a <= 99; a++) for (int b = 10; a + b <= 100; b++) yield return new(a, b, MathOp.Add);
        for (int a = 1; a <= 99; a++) for (int b = 1; b <= Math.Min(a, a < 10 ? 9 : 99); b++) yield return new(a, b, MathOp.Subtract);
    }

    [Fact]
    public void FinalStepShowsAnswer_ForEveryProblem()
    {
        foreach (var p in AllProblems())
        {
            var steps = HintBuilder.Build(p);
            var last = steps[^1];
            Assert.Equal(p.Answer, last.RemainingValue());
            Assert.Equal(p.Equation, last.Equation);
            Assert.All(steps, s => Assert.Equal(s.Items.Count, s.Items.Select(i => i.Id).Distinct().Count()));
            Assert.All(steps, s => Assert.All(s.Items.Where(i => i.MergeTo is not null),
                i => Assert.Contains(s.Items, t => t.Id == i.MergeTo)));
        }
    }

    [Fact]
    public void FirstStepsShowOperands()
    {
        var steps = HintBuilder.Build(new MathProblem(27, 15, MathOp.Add));
        Assert.Equal(27, steps[0].RemainingValue(BeadZone.Left));
        Assert.Equal(15, steps[1].RemainingValue(BeadZone.Right));
    }

    [Fact]
    public void Add_OneDigit_FiveSteps()
    {
        var steps = HintBuilder.Build(new MathProblem(3, 4, MathOp.Add));
        Assert.Equal(5, steps.Count);
        Assert.Equal("먼저 구슬 3개가 있어요.", steps[0].Text);
        Assert.Equal("하나, 둘, 셋 … 일곱! 모두 7개예요.", steps[3].Text);
        Assert.Equal(7, steps[3].LabelCount);
        Assert.Equal("3 + 4 = 7", steps[4].Text);
    }

    [Fact]
    public void Add_TwoDigitWithCarry_SixSteps()
    {
        var steps = HintBuilder.Build(new MathProblem(27, 15, MathOp.Add));
        Assert.Equal(6, steps.Count);
        Assert.Equal("27은 10개 묶음 2개와 낱개 7개예요.", steps[0].Text);
        Assert.Equal("15는 10개 묶음 1개와 낱개 5개예요.", steps[1].Text);
        Assert.Equal(PlaceHighlight.Ones, steps[2].Highlight);
        Assert.Equal(10, steps[3].Items.Count(i => i.MergeTo is not null));
        Assert.Contains(steps[3].Items, i => i.Role == BeadRole.NewTen && i.State == BeadState.Flash);
        Assert.Equal("10개 묶음은 2개 + 1개 + 새로 생긴 1개 = 4개예요.", steps[4].Text);
        Assert.Equal("10개 묶음 4개, 낱개 2개 → 42", steps[5].Text);
    }

    [Fact]
    public void Subtract_OneDigit_FourSteps()
    {
        var steps = HintBuilder.Build(new MathProblem(7, 3, MathOp.Subtract));
        Assert.Equal(4, steps.Count);
        Assert.Equal(3, steps[1].Items.Count(i => i.State == BeadState.Removed));
        Assert.Equal("하나, 둘, 셋 … 넷! 남은 구슬은 4개예요.", steps[2].Text);
        Assert.Equal("7 − 3 = 4", steps[3].Text);
    }

    [Fact]
    public void Subtract_TwoDigitWithBorrow_SixSteps()
    {
        var steps = HintBuilder.Build(new MathProblem(42, 17, MathOp.Subtract));
        Assert.Equal(6, steps.Count);
        Assert.Equal("낱개 2개에서 7개를 뺄 수 없어요.", steps[1].Text);
        Assert.Equal(10, steps[2].Items.Count(i => i.From is not null));
        Assert.Equal(12, steps[2].Items.Count(i => i.Kind == BeadKind.One));
        Assert.Equal("낱개 12개에서 7개를 빼면 5개예요.", steps[3].Text);
        Assert.Equal("10개 묶음 3개에서 1개를 빼면 2개예요.", steps[4].Text);
        Assert.Equal("10개 묶음 2개, 낱개 5개 → 25", steps[5].Text);
    }

    [Fact]
    public void Subtract_TeenMinusOne()
    {
        var steps = HintBuilder.Build(new MathProblem(13, 5, MathOp.Subtract));
        Assert.Equal("낱개 8개 → 8", steps[^1].Text);
    }
}
