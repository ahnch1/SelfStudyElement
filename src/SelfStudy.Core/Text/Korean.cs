namespace SelfStudy.Core.Text;

/// <summary>숫자를 읽는 말: 조사(은/는), 우리말 수 세기(하나, 둘 …), 초성</summary>
public static class Korean
{
    static readonly string[] Native =
    [
        "영", "하나", "둘", "셋", "넷", "다섯", "여섯", "일곱", "여덟", "아홉", "열",
        "열하나", "열둘", "열셋", "열넷", "열다섯", "열여섯", "열일곱", "열여덟", "열아홉", "스물",
    ];

    /// <summary>숫자 뒤의 조사: 27은, 15는 (한자어로 읽은 마지막 소리의 받침으로 판단)</summary>
    public static string EunNeun(int n) => HasFinalConsonant(n) ? "은" : "는";

    /// <summary>우리말로 센 수 (1~20, 그 밖은 숫자 그대로)</summary>
    public static string NativeCount(int n) => n >= 0 && n < Native.Length ? Native[n] : n.ToString();

    /// <summary>하나씩 세는 말: "하나, 둘, 셋 … 일곱!" (3 이하는 모두)</summary>
    public static string CountingText(int n)
    {
        if (n <= 0) return "";
        if (n <= 3) return string.Join(", ", Enumerable.Range(1, n).Select(NativeCount)) + "!";
        return $"{NativeCount(1)}, {NativeCount(2)}, {NativeCount(3)} … {NativeCount(n)}!";
    }

    // 일·삼·육·칠·팔·십·백·영 은 받침 있음, 이·사·오·구·천 은 없음
    static bool HasFinalConsonant(int n)
    {
        n = Math.Abs(n);
        if (n == 0) return true;
        int last = n % 10;
        if (last != 0) return last is 1 or 3 or 6 or 7 or 8;
        if (n % 100 != 0) return true;   // 십
        if (n % 1000 != 0) return true;  // 백
        return false;                    // 천
    }

    static readonly string InitialJamo = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";

    public static bool IsSyllable(char c) => c is >= '가' and <= '힣';

    /// <summary>초성만 (예: 학교 → ㅎㄱ). 한글 음절이 아닌 글자(띄어쓰기 등)는 그대로</summary>
    public static string Initials(string text) =>
        new(text.Select(c => IsSyllable(c) ? InitialJamo[(c - '가') / (21 * 28)] : c).ToArray());
}
