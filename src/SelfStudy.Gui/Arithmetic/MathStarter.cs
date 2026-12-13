using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 수학 세트를 새 문제로 시작 (수학 연습 시작 · 결과 화면 "새 문제로 다시 풀기"):
/// 같은 세트 기록이 있으면 덮어쓸지 물음. 덮어쓰기 = 그 기록을 새 문제로 처음부터, 새 기록으로 = 따로 하나 더
/// </summary>
public static class MathStarter
{
    /// <param name="existing">같은 세트 기록 (null = 묻지 않고 새 기록)</param>
    public static void Start(IWin32Window? owner, AppServices services, INavigator navigator, MathOptions options, StudyTask? existing)
    {
        var data = services.Records.Data;
        bool overwrite = false;
        if (existing is not null)
        {
            int choice = ChoiceForm.Ask(owner, "같은 세트 다시 하기",
                $"같은 세트를 한 기록이 있어요.\n{Describe(existing)}\n\n새 문제로 다시 하면서 이전 기록을 덮어쓸까요?\n" +
                "(덮어쓰면 이 세트의 판 기록이 새로 시작돼요. 오답 노트는 그대로 남아요.)",
                ("덮어쓰기", Theme.StartButton), ("새 기록으로", Theme.ContinueButton), ("취소", Theme.BackButton));
            if (choice is < 0 or 2) return;
            overwrite = choice == 0;
        }

        var problems = new ProblemGenerator(services.Rng).Generate(options);
        var task = overwrite
            ? data.OverwriteTask(existing!, problems, DateTime.Now)
            : data.StartTask(StudyKind.Math, options, problems, DateTime.Now);
        services.SaveRecords();
        MathPlayPage.Continue(navigator, services, task);
    }

    /// <summary>예: "이 세트 기록: 오늘 10:20 · 진행중 (남은 3문제) · 80점"</summary>
    public static string Describe(StudyTask? t)
    {
        if (t is null) return "이 세트는 오늘 처음이에요";
        string day = t.Started.Date == DateTime.Today ? "오늘" : t.Started.ToString("M월 d일");
        string status = t.Status == StudyStatus.Done ? "완료" : $"진행중 (남은 {t.Pending.Count}문제)";
        string score = t.Score is { } s ? $" · {s}점" : "";
        return $"이 세트 기록: {day} {t.Started:HH:mm} · {status}{score}";
    }
}
