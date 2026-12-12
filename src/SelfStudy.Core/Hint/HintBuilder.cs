using SelfStudy.Core.Arithmetic;
using static SelfStudy.Core.Text.Korean;

namespace SelfStudy.Core.Hint;

/// <summary>
/// 구슬 힌트 단계 만들기 (기획서 5장). 정답을 바로 주지 않고 과정을 보여 줌
///   구슬 한 개 = 1, 10개 묶음 = 10, 두 자리 수는 묶음 + 낱개
/// </summary>
public static class HintBuilder
{
    public static IReadOnlyList<HintStep> Build(MathProblem p) =>
        p.Op == MathOp.Add ? BuildAdd(p) : BuildSubtract(p);

    static string Describe(int n)
    {
        int t = n / 10, o = n % 10;
        string head = $"{n}{EunNeun(n)}";
        if (t == 0) return $"{head} 낱개 {o}개예요.";
        if (o == 0) return $"{head} 10개 묶음 {t}개예요.";
        return $"{head} 10개 묶음 {t}개와 낱개 {o}개예요.";
    }

    static string Result(int n) =>
        n < 10 ? $"낱개 {n}개 → {n}" : $"10개 묶음 {n / 10}개, 낱개 {n % 10}개 → {n}";

    static IReadOnlyList<HintStep> BuildAdd(MathProblem p)
    {
        int a = p.A, b = p.B, sum = p.Answer;
        var s = new SceneBuilder();
        if (a < 10 && b < 10)
        {
            s.AddNumber("a", a, BeadRole.First, BeadZone.Left);
            s.Snapshot($"먼저 구슬 {a}개가 있어요.");
            s.AddNumber("b", b, BeadRole.Second, BeadZone.Right);
            s.Snapshot($"구슬 {b}개를 더 가져와요.");
            s.MoveAll(BeadZone.Center);
            s.Snapshot("두 묶음을 하나로 합쳐요.");
            s.LabelOnes(BeadZone.Center);
            s.Snapshot($"{CountingText(sum)} 모두 {sum}개예요.");
            if (sum >= 10)
            {
                s.GroupTen(BeadZone.Center);
                s.Snapshot("낱개 10개가 모이면 10개 묶음 1개로 바꿔요.", PlaceHighlight.Ones);
                s.Snapshot(Result(sum), PlaceHighlight.None, p.Equation);
            }
            else s.Snapshot(p.Equation, PlaceHighlight.None, p.Equation);
            return s.Steps;
        }

        int at = a / 10, ao = a % 10, bt = b / 10, bo = b % 10;
        s.AddNumber("a", a, BeadRole.First, BeadZone.Left);
        s.Snapshot(Describe(a));
        s.AddNumber("b", b, BeadRole.Second, BeadZone.Right);
        s.Snapshot(Describe(b));
        s.Move(BeadKind.One, BeadZone.Center);
        s.Snapshot(ao + bo == 0 ? "일의 자리부터! 낱개는 하나도 없어요." : $"일의 자리부터! 낱개 {ao}개와 {bo}개를 합쳐요.", PlaceHighlight.Ones);
        bool carry = ao + bo >= 10;
        if (carry)
        {
            s.GroupTen(BeadZone.Center);
            s.Snapshot("낱개 10개가 모이면 10개 묶음 1개로 바꿔요.", PlaceHighlight.Ones);
        }
        s.Move(BeadKind.Ten, BeadZone.Center);
        int tens = at + bt + (carry ? 1 : 0);
        s.Snapshot(carry
            ? $"10개 묶음은 {at}개 + {bt}개 + 새로 생긴 1개 = {tens}개예요."
            : $"10개 묶음은 {at}개 + {bt}개 = {tens}개예요.", PlaceHighlight.Tens);
        s.Snapshot(Result(sum), PlaceHighlight.None, p.Equation);
        return s.Steps;
    }

    static IReadOnlyList<HintStep> BuildSubtract(MathProblem p)
    {
        int a = p.A, b = p.B, r = p.Answer;
        var s = new SceneBuilder();
        const BeadZone c = BeadZone.Center;
        if (a < 10)
        {
            s.AddNumber("a", a, BeadRole.First, c);
            s.Snapshot($"구슬 {a}개가 있어요.");
            s.RemoveLast(c, BeadKind.One, b);
            s.Snapshot($"그중 {b}개를 빼요.");
            s.LabelOnes(c);
            s.Snapshot(r > 0 ? $"{CountingText(r)} 남은 구슬은 {r}개예요." : "남은 구슬은 하나도 없어요. 0개예요.");
            s.Snapshot(p.Equation, PlaceHighlight.None, p.Equation);
            return s.Steps;
        }

        int at = a / 10, ao = a % 10, bt = b / 10, bo = b % 10;
        s.AddNumber("a", a, BeadRole.First, c);
        s.Snapshot(Describe(a));
        int tensLeft = at;
        if (ao < bo)
        {
            s.Flash(c, BeadKind.One);
            s.Snapshot(ao == 0 ? $"낱개가 없어서 {bo}개를 뺄 수 없어요." : $"낱개 {ao}개에서 {bo}개를 뺄 수 없어요.", PlaceHighlight.Ones);
            s.UnpackTen(c);
            s.Snapshot("10개 묶음 하나를 풀어서 낱개 10개로 바꿔요.", PlaceHighlight.Ones);
            s.RemoveLast(c, BeadKind.One, bo);
            s.Snapshot($"낱개 {ao + 10}개에서 {bo}개를 빼면 {ao + 10 - bo}개예요.", PlaceHighlight.Ones);
            tensLeft--;
        }
        else
        {
            s.RemoveLast(c, BeadKind.One, bo);
            s.Snapshot(bo > 0
                ? $"일의 자리부터! 낱개 {ao}개에서 {bo}개를 빼면 {ao - bo}개예요."
                : $"일의 자리는 뺄 낱개가 없어요. 낱개 {ao}개 그대로예요.", PlaceHighlight.Ones);
        }
        if (bt > 0)
        {
            s.RemoveLast(c, BeadKind.Ten, bt);
            s.Snapshot($"10개 묶음 {tensLeft}개에서 {bt}개를 빼면 {tensLeft - bt}개예요.", PlaceHighlight.Tens);
        }
        else if (tensLeft > 0)
            s.Snapshot($"10개 묶음은 {tensLeft}개 그대로예요.", PlaceHighlight.Tens);
        s.Snapshot(Result(r), PlaceHighlight.None, p.Equation);
        return s.Steps;
    }
}
