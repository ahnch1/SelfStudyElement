using Android.Views;
using Android.Widget;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 수학 오답 노트 (Windows WrongNotePage): 오늘의 학습에서 계속 틀린 문제 (많이 틀린 것부터).
/// 오답 노트 문제 풀기도 오늘의 학습이 되고, 한 번에 맞힌 문제는 '익혔어요'로 바뀜
/// </summary>
public sealed class WrongNotePage(MainActivity host) : Page(host)
{
    /// <summary>오답 노트 풀기 한 번에 내는 최대 문제 수</summary>
    public const int MaxPractice = 20;

    TableView table = null!;
    CheckBox showMastered = null!;
    TextView count = null!;
    RoundButton practiceButton = null!;

    public override string? Title => "오답 노트";

    public override View CreateView()
    {
        practiceButton = Button("오답 노트 문제 풀기", AppTheme.StartButton, 18f, Practice);
        showMastered = new CheckBox(Ctx) { Text = "익힌 문제도 보기" };
        showMastered.SetTextSize(Android.Util.ComplexUnitType.Px, Ui.Pt(13f));
        showMastered.SetTextColor(AppTheme.Text);
        showMastered.CheckedChange += (_, _) => Fill();
        count = Text("", 15f, AppTheme.SubText, bold: true, GravityFlags.Right | GravityFlags.CenterVertical);

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(HomeButton(13f), Ui.Wrap(4));
        top.AddView(Text("수학 오답 노트", 22f, AppTheme.Text, bold: true), Ui.Wrap(4));
        top.AddView(showMastered, Ui.Wrap(4));
        top.AddView(count, Ui.Lp(0, -2, 1, 4));

        table = new TableView(Ctx, 14f, new("문제", 15), new("정답", 8), new("최근에 쓴 답", 18), new("틀린 판", 9), new("처음 틀린 날", 14), new("마지막 틀린 날", 14), new("상태", 13));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), Ui.S(8));
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(Text($"오늘의 학습에서 같은 문제를 {WrongNote.RepeatThreshold}판 이상 한 번에 맞히지 못하면 여기에 적혀요.", 12f, AppTheme.SubText), Ui.Lp(-1, -2));
        page.AddView(table, Ui.Lp(-1, 0, 1, 4));
        page.AddView(Ui.Row(Ctx, practiceButton, Button("오늘의 학습", AppTheme.BlueButton, 17f, () => Navigator.Show(new TodayPage(Host)))), Ui.Lp(-1, -2));
        Fill();
        return page;
    }

    void Fill()
    {
        var data = Data.Records.Data;
        var notes = data.WrongNotes
            .Where(n => showMastered.Checked || !n.IsMastered)
            .OrderBy(n => n.IsMastered)
            .ThenByDescending(n => n.Misses)
            .ThenByDescending(n => n.LastMissed);
        table.SetRows(notes.Select(n => new TableView.Row([
            n.Problem.Text, n.Problem.Answer.ToString(), string.Join(", ", n.LastInputs), $"{n.Misses}번",
            n.FirstMissed.ToString("yyyy-MM-dd"), n.LastMissed.ToString("yyyy-MM-dd"), n.IsMastered ? "★ 익혔어요" : "연습 중",
        ], n.IsMastered ? AppTheme.Green : AppTheme.Text)));
        int open = data.OpenNotes.Count;
        count.Text = $"연습할 문제 {open}개 · 전체 {data.WrongNotes.Count}개";
        practiceButton.Enabled = open > 0;
        practiceButton.Text = open > 0 ? $"오답 노트 문제 풀기 ({Math.Min(open, MaxPractice)})" : "연습할 문제가 없어요";
    }

    void Practice()
    {
        var data = Data.Records.Data;
        var problems = data.OpenNotes.Take(MaxPractice).Select(n => n.Problem).ToList();
        if (problems.Count == 0) return;
        var options = (data.LastMathOptions ?? MathOptions.Default) with { Count = problems.Count };
        var task = data.StartTask(StudyKind.WrongNote, options, problems, DateTime.Now);
        Data.SaveRecords();
        MathPlayPage.Continue(Host, task);
    }
}
