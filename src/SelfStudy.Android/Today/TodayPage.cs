using System.Globalization;
using Android.Views;
using Android.Widget;
using SelfStudy.Core.Records;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 오늘의 학습 (Windows TodayPage): 그날 한 공부 목록 (예: 수학 연습 10문제 완료 (80점)) 과 판마다 한 번에 맞힌 수.
/// ◀ ▶ 로 공부한 다른 날, 진행중인 학습은 골라서 이어 하기 (고른 줄을 한 번 더 눌러도 이어 하기)
/// </summary>
public sealed class TodayPage(MainActivity host, DateTime? day = null) : Page(host)
{
    static readonly CultureInfo Korean = new("ko-KR");

    List<DateTime> days = [];
    int dayIndex;
    TextView dayLabel = null!, summary = null!;
    TableView table = null!;
    RoundButton prevButton = null!, nextButton = null!, continueButton = null!;

    public override string? Title => "오늘의 학습";

    public override View CreateView()
    {
        var show = (day ?? DateTime.Today).Date;
        days = [.. Data.Records.Data.StudyDays.Append(DateTime.Today).Append(show).Distinct().Order()];
        dayIndex = days.IndexOf(show);

        dayLabel = Text("", 22f, AppTheme.Text, bold: true);
        summary = Text("", 15f, AppTheme.SubText, bold: true);
        prevButton = Button("◀", AppTheme.BlueButton, 16f, () => MoveDay(-1));
        nextButton = Button("▶", AppTheme.BlueButton, 16f, () => MoveDay(1));
        continueButton = Button("이어 하기", AppTheme.ContinueButton, 17f, ContinueSelected);

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(HomeButton(13f), Ui.Wrap(4));
        top.AddView(prevButton, Ui.Wrap(4));
        top.AddView(dayLabel, Ui.Lp(0, -2, 1));
        top.AddView(nextButton, Ui.Wrap(4));
        top.AddView(Button("오답 노트", AppTheme.PurpleButton, 14f, () => Navigator.Show(new WrongNotePage(Host))), Ui.Wrap(4));

        table = new TableView(Ctx, 14f, new("시작", 9), new("공부", 25), new("상태", 18), new("점수", 8), new("판마다 한 번에 맞힌 수", 30));
        table.RowClicked += _ => UpdateButtons();
        table.RowActivated += _ => ContinueSelected();

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), Ui.S(8));
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(summary, Ui.Lp(-1, -2));
        page.AddView(table, Ui.Lp(-1, 0, 1, 4));
        page.AddView(Ui.Row(Ctx, continueButton, Button("수학 연습 하러 가기", AppTheme.StartButton, 17f, () => Navigator.Show(new MathSetupPage(Host)))), Ui.Lp(-1, -2));
        ShowDay();
        return page;
    }

    DateTime Day => days[dayIndex];

    void MoveDay(int delta)
    {
        dayIndex = Math.Clamp(dayIndex + delta, 0, days.Count - 1);
        ShowDay();
    }

    void ShowDay()
    {
        var tasks = Data.Records.Data.TasksOn(Day);
        dayLabel.Text = $"{Day.ToString("M월 d일 (ddd)", Korean)} {(Day == DateTime.Today ? "오늘의 학습" : "그날의 학습")}";
        prevButton.Enabled = dayIndex > 0;
        nextButton.Enabled = dayIndex < days.Count - 1;
        int done = tasks.Count(t => t.Status == StudyStatus.Done);
        summary.Text = tasks.Count == 0 ? "아직 한 공부가 없어요. 수학 연습부터 시작해 볼까요?" : $"완료 {done}개 · 진행중 {tasks.Count - done}개";
        table.SetRows(tasks.Select(t => new TableView.Row([
            t.Started.ToString("HH:mm"), $"{t.Title} {t.Total}문제",
            t.Status == StudyStatus.Done ? "완료" : $"진행중 (남은 {t.Pending.Count}문제)",
            t.Score is { } s ? $"{s}점" : "-", t.Rounds.Count == 0 ? "아직 한 판도 끝내지 않았어요" : t.RoundsText,
        ], t.Status == StudyStatus.Done ? AppTheme.Green : AppTheme.Orange, t)));
        int firstOpen = tasks.ToList().FindIndex(t => t.Status == StudyStatus.InProgress);
        table.Select(firstOpen);
        UpdateButtons();
    }

    void UpdateButtons() => continueButton.Enabled = table.SelectedTag is StudyTask { Status: StudyStatus.InProgress, Pending.Count: > 0 };

    void ContinueSelected()
    {
        if (table.SelectedTag is StudyTask { Status: StudyStatus.InProgress } t) MathPlayPage.Continue(Host, t);
    }
}
