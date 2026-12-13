namespace SelfStudy.Core.Hanja;

/// <summary>
/// 급수 두 자리 코드: 앞자리 = 급수 번호 (0 = 특급), 뒷자리 = 분별 번호 (2 = Ⅱ).
/// 예: 80 = 8급, 72 = 7급Ⅱ, 32 = 3급Ⅱ, 02 = 특급Ⅱ, 12 = 2급 신습 중 인명 · 지명용 (2급 읽기 범위).
/// 코드가 클수록 쉬운 급수 → 어떤 급수의 읽기 범위 = 80 부터 그 코드까지
/// </summary>
public readonly record struct HanjaLevel(int Code)
{
    public static HanjaLevel FromCode(string code) => new(int.TryParse(code, out int c) ? c : -1);

    public bool IsValid => Code is >= 0 and <= 82 && Code % 10 is 0 or 2;

    int Number => Code / 10;
    bool IsSecond => Code % 10 == 2;

    /// <summary>시험 급수 이름 (12 는 2급에 속함)</summary>
    public string ExamName => Code switch
    {
        12 => "2급",
        _ when !IsValid => "?",
        _ => (Number == 0 ? "특급" : $"{Number}급") + (IsSecond ? "Ⅱ" : ""),
    };

    /// <summary>화면에 쓰는 이름 (12 는 인명 · 지명용임을 덧붙임)</summary>
    public string Name => Code == 12 ? "2급 (인명·지명)" : ExamName;

    /// <summary>쉬운 급수부터 늘어놓을 때 쓰는 순서 (작을수록 쉬움)</summary>
    public int Difficulty => -Code;

    /// <summary>이 급수의 읽기 범위에 드는 한자인지 (자기 급수와 더 쉬운 급수)</summary>
    public bool Covers(HanjaLevel other) => other.Code >= Code;

    /// <summary>시험 급수 (12 는 2급과 같은 시험이라 빠짐), 쉬운 것부터</summary>
    public static IReadOnlyList<HanjaLevel> Exams { get; } =
        [new(80), new(72), new(70), new(62), new(60), new(52), new(50), new(42), new(40), new(32), new(30), new(20), new(10), new(02), new(00)];

    /// <summary>이 한자가 처음 나오는 시험 급수 (12 = 2급 인명 · 지명용 → 2급)</summary>
    public HanjaLevel Exam => Code == 12 ? new(20) : this;

    /// <summary>시험 급수의 읽기 범위 끝 (2급은 12 까지)</summary>
    public HanjaLevel ReadingLimit => Code == 20 ? new(12) : this;

    public override string ToString() => Name;
}
