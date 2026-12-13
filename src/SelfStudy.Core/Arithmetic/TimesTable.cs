namespace SelfStudy.Core.Arithmetic;

/// <summary>구구단 한 줄: 예) 3 × 4 = 12, 3 + 3 + 3 + 3</summary>
public readonly record struct TimesRow(int Dan, int Times)
{
    public int Product => Dan * Times;
    public string Text => $"{Dan} × {Times} = {Product}";
    /// <summary>같은 수를 여러 번 더하기 (곱셈의 뜻)</summary>
    public string Addition => string.Join(" + ", Enumerable.Repeat(Dan.ToString(), Times));
}

/// <summary>구구단 (1~9단)</summary>
public static class TimesTable
{
    public const int First = 1, Last = 9;

    public static IReadOnlyList<int> Dans { get; } = [.. Enumerable.Range(2, 8)];

    public static IReadOnlyList<TimesRow> Rows(int dan) =>
        [.. Enumerable.Range(First, Last).Select(n => new TimesRow(dan, n))];
}
