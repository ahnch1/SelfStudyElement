namespace SelfStudy.Core.Arithmetic;

public enum MathOperation { Add, Subtract, Mixed }
public enum DigitMode { One, Two, Mixed }
public enum LayoutMode { Horizontal, Vertical, Alternate }
/// <summary>받아올림(덧셈) · 받아내림(뺄셈)</summary>
public enum CarryMode { None, With, Mixed }

/// <summary>수학 연습 설정 (기획서 4.1)</summary>
public sealed record MathOptions(
    MathOperation Operation = MathOperation.Add,
    DigitMode Digits = DigitMode.One,
    LayoutMode Layout = LayoutMode.Horizontal,
    CarryMode Carry = CarryMode.None,
    int Count = 10)
{
    public static readonly int[] CountChoices = [5, 10, 20];

    public static MathOptions Default { get; } = new();

    /// <summary>문제 수를 고를 수 있는 값으로 맞춤</summary>
    public MathOptions Normalize() =>
        CountChoices.Contains(Count) ? this : this with { Count = CountChoices.MinBy(c => Math.Abs(c - Count)) };

    public string Describe()
    {
        string op = Operation switch { MathOperation.Add => "덧셈", MathOperation.Subtract => "뺄셈", _ => "덧셈·뺄셈" };
        string dg = Digits switch { DigitMode.One => "한 자리", DigitMode.Two => "두 자리", _ => "한·두 자리" };
        string ly = Layout switch { LayoutMode.Horizontal => "가로식", LayoutMode.Vertical => "세로식", _ => "가로·세로" };
        string cr = Carry switch { CarryMode.None => "받아올림 없음", CarryMode.With => "받아올림 있음", _ => "받아올림 섞어서" };
        return $"{op} · {dg} · {ly} · {cr} · {Count}문제";
    }
}
