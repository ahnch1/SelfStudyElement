using System.Text.Json.Serialization;

namespace SelfStudy.Core.Arithmetic;

public enum MathOp { Add, Subtract }
public enum ProblemLayout { Horizontal, Vertical }

/// <summary>계산 문제 하나 (뺄셈은 항상 A ≥ B)</summary>
public sealed record MathProblem(int A, int B, MathOp Op, ProblemLayout Layout = ProblemLayout.Horizontal)
{
    [JsonIgnore] public int Answer => Op == MathOp.Add ? A + B : A - B;

    /// <summary>덧셈: 일의 자리 합이 10 이상(받아올림), 뺄셈: 일의 자리를 뺄 수 없음(받아내림)</summary>
    [JsonIgnore] public bool HasCarry => Op == MathOp.Add ? A % 10 + B % 10 >= 10 : A % 10 < B % 10;

    [JsonIgnore] public string Symbol => Op == MathOp.Add ? "+" : "−";

    /// <summary>예: "27 + 15"</summary>
    [JsonIgnore] public string Text => $"{A} {Symbol} {B}";

    /// <summary>예: "27 + 15 = 42"</summary>
    [JsonIgnore] public string Equation => $"{Text} = {Answer}";

    /// <summary>세로식 자리 수 (가장 긴 수에 맞춤)</summary>
    [JsonIgnore] public int Columns => new[] { A, B, Answer }.Max(n => n.ToString().Length);
}
