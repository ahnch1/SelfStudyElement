namespace SelfStudy.Core;

/// <summary>긍정적인 말투의 피드백 문구 (기획서 1. 설계 원칙)</summary>
public static class Feedback
{
    static readonly string[] Praise =
    [
        "잘했어요! 정답이에요!", "와, 맞았어요!", "최고예요! 정답!", "멋져요! 딱 맞았어요!", "훌륭해요!",
    ];

    static readonly string[] Retry =
    [
        "다시 한 번 생각해 볼까요?", "거의 맞았어요! 다시 해볼까요?", "괜찮아요, 한 번 더 해 봐요!",
    ];

    public static string PraiseText(Random rng) => Praise[rng.Next(Praise.Length)];

    /// <summary>틀렸을 때: 두 번 이상 틀리면 힌트를 권함</summary>
    public static string RetryText(Random rng, int wrongCount) =>
        wrongCount >= Arithmetic.MathSession.HintFlashAfterWrong
            ? "힌트를 눌러서 구슬로 같이 세어 볼까요?"
            : Retry[rng.Next(Retry.Length)];
}
