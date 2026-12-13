using Android.Views;
using Android.Widget;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>수학 한 판 결과 (Windows MathResultPage): 한 번에 맞힌 수 · 별, 오늘의 학습 상태, 문제별 표, 다음 할 일 버튼</summary>
public sealed class MathResultPage(MainActivity host, MathSession session, StudyTask task) : Page(host)
{
    public override string? Title => "수학 결과";

    public override View CreateView()
    {
        int total = session.Count, ok = session.FirstTryCount;
        bool done = task.Status == StudyStatus.Done;
        string cheer = done
            ? (task.Rounds.Count == 1 ? "모두 한 번에 맞혔어요! 정말 대단해요!" : $"{task.Rounds.Count}번 만에 모두 맞혔어요! 끝까지 해냈어요!")
            : ok * 10 >= total * 7 ? "아주 잘했어요! 남은 문제도 맞혀 볼까요?"
            : "조금씩 늘고 있어요! 틀린 문제를 다시 풀어 볼까요?";

        var table = new TableView(Ctx, 14f,
            new("번호", 8), new("문제", 18), new("정답", 10), new("내가 쓴 답", 24), new("결과", 20), new("힌트", 8));
        table.SetRows(session.Records.Select((r, i) => new TableView.Row([
            (i + 1).ToString(), r.Problem.Text, r.Problem.Answer.ToString(), string.Join(", ", r.Inputs),
            r.FirstTry ? "★ 한 번에" : r.Solved ? "☆ 다시 풀어 맞힘" : "△ 넘어감", r.HintUsed ? "○" : "",
        ], r.FirstTry ? AppTheme.Text : AppTheme.Orange)));

        var buttons = new List<View>
        {
            Button("처음으로", AppTheme.BackButton, 17f, Navigator.GoHome),
            Button("오늘의 학습", AppTheme.BlueButton, 17f, () => Navigator.Show(new TodayPage(Host))),
        };
        if (!done)
            buttons.Add(Button($"틀린 문제 다시 풀기 ({task.Pending.Count})", AppTheme.PurpleButton, 17f, () => MathPlayPage.Continue(Host, task)));
        else if (task.Kind == StudyKind.Math)
            buttons.Add(Button("새 문제로 다시 풀기", AppTheme.StartButton, 17f, () => MathStarter.Start(Host, session.Options, task)));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), Ui.S(8));
        page.AddView(Text($"{total}문제 중 {ok}문제를 한 번에 맞혔어요!", 26f, AppTheme.Text, bold: true), Ui.Lp(-1, -2));
        page.AddView(Text($"{new string('★', ok)}{new string('☆', total - ok)}\n{cheer}", 20f, AppTheme.Orange, bold: true), Ui.Lp(-1, -2));
        page.AddView(Text($"오늘의 학습: {task.Summary}  ·  {task.RoundsText}", 14f, done ? AppTheme.Green : AppTheme.SubText, bold: true), Ui.Lp(-1, -2));
        page.AddView(table, Ui.Lp(-1, 0, 1, 6));
        page.AddView(Ui.Row(Ctx, [.. buttons]), Ui.Lp(-1, -2));
        return page;
    }
}
