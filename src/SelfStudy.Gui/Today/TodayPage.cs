using System.Globalization;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Today;

/// <summary>
/// 오늘의 학습: 그날 한 공부 목록 (예: 수학 연습 10문제 완료 (80점)) 과 판마다 한 번에 맞힌 수.
/// ◀ ▶ 로 공부한 다른 날, 진행중인 학습은 이어 하기
/// </summary>
public sealed class TodayPage : StudyPage
{
    static readonly CultureInfo Korean = new("ko-KR");

    readonly List<DateTime> days;
    readonly Label dayLabel = Ui.Label("", 22f, Theme.Text, bold: true);
    readonly Label summary = Ui.Label("", 15f, Theme.SubText, bold: true);
    readonly ListView list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
        Font = Theme.Font(15f),
        BorderStyle = BorderStyle.None,
    };
    readonly Button prevButton, nextButton, continueButton;
    IReadOnlyList<StudyTask> tasks = [];
    int dayIndex;

    public override string? PageTitle => "오늘의 학습";

    /// <param name="day">처음 보여 줄 날 (null = 오늘)</param>
    public TodayPage(AppServices services, DateTime? day = null) : base(services)
    {
        var show = (day ?? DateTime.Today).Date;
        days = [.. services.Records.Data.StudyDays.Append(DateTime.Today).Append(show).Distinct().Order()];
        dayIndex = days.IndexOf(show);

        prevButton = Ui.Button("◀", Theme.Blue, 16f, (_, _) => MoveDay(-1));
        nextButton = Ui.Button("▶", Theme.Blue, 16f, (_, _) => MoveDay(1));
        continueButton = Ui.Button("이어 하기", Theme.Green, 17f, (_, _) => ContinueSelected());

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 5 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.Controls.Add(Ui.Button("◀ 처음으로", Theme.Gray, 13f, (_, _) => Navigator.GoHome()), 0, 0);
        top.Controls.Add(prevButton, 1, 0);
        top.Controls.Add(dayLabel, 2, 0);
        top.Controls.Add(nextButton, 3, 0);
        top.Controls.Add(Ui.Button("오답 노트", Theme.Purple, 14f, (_, _) => Navigator.Show(new WrongNotePage(Services))), 4, 0);

        list.Columns.Add("시작", Ui.S(90), HorizontalAlignment.Center);
        list.Columns.Add("공부", Ui.S(330));
        list.Columns.Add("상태", Ui.S(200), HorizontalAlignment.Center);
        list.Columns.Add("점수", Ui.S(90), HorizontalAlignment.Center);
        list.Columns.Add("판마다 한 번에 맞힌 수", Ui.S(330));
        list.SelectedIndexChanged += (_, _) => UpdateButtons();
        list.DoubleClick += (_, _) => ContinueSelected();

        var bottom = Ui.CenteredRow(
            continueButton,
            Ui.Button("수학 연습 하러 가기", Theme.Orange, 17f, (_, _) => Navigator.Show(new MathSetupPage(Services))));

        var layout = Ui.Stack(0, 0, 100, 0);
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(summary, 0, 1);
        layout.Controls.Add(list, 0, 2);
        layout.Controls.Add(bottom, 0, 3);
        Controls.Add(layout);
        ShowDay();
    }

    DateTime Day => days[dayIndex];

    void MoveDay(int delta)
    {
        dayIndex = Math.Clamp(dayIndex + delta, 0, days.Count - 1);
        ShowDay();
    }

    void ShowDay()
    {
        tasks = Services.Records.Data.TasksOn(Day);
        string name = Day.Date == DateTime.Today ? "오늘의 학습" : "그날의 학습";
        dayLabel.Text = $"{Day.ToString("M월 d일 (ddd)", Korean)} {name}";
        prevButton.Enabled = dayIndex > 0;
        nextButton.Enabled = dayIndex < days.Count - 1;

        int done = tasks.Count(t => t.Status == StudyStatus.Done);
        summary.Text = tasks.Count == 0 ? "아직 한 공부가 없어요. 수학 연습부터 시작해 볼까요?"
            : $"완료 {done}개 · 진행중 {tasks.Count - done}개";

        list.BeginUpdate();
        list.Items.Clear();
        foreach (var t in tasks)
        {
            bool isDone = t.Status == StudyStatus.Done;
            string status = isDone ? "완료" : $"진행중 (남은 {t.Pending.Count}문제)";
            string rounds = t.Rounds.Count == 0 ? "아직 한 판도 끝내지 않았어요" : t.RoundsText;
            list.Items.Add(new ListViewItem([
                t.Started.ToString("HH:mm"), $"{t.Title} {t.Total}문제", status,
                t.Score is { } s ? $"{s}점" : "-", rounds,
            ]) { ForeColor = isDone ? Theme.Green : Theme.Orange, Tag = t });
        }
        list.EndUpdate();
        SelectFirstOpen();
    }

    /// <summary>진행중인 첫 학습을 고름 (화면이 만들어지기 전에 고르면 사라질 수 있어 OnEntered 에서도 다시)</summary>
    void SelectFirstOpen()
    {
        var firstOpen = list.Items.Cast<ListViewItem>().FirstOrDefault(i => ((StudyTask)i.Tag!).Status == StudyStatus.InProgress);
        if (firstOpen is not null) { firstOpen.Selected = true; firstOpen.Focused = true; }
        UpdateButtons();
    }

    public override void OnEntered()
    {
        if (list.SelectedItems.Count == 0) SelectFirstOpen();
    }

    StudyTask? Selected => list.SelectedItems.Count > 0 ? list.SelectedItems[0].Tag as StudyTask : null;

    void UpdateButtons() => continueButton.Enabled = Selected is { Status: StudyStatus.InProgress, Pending.Count: > 0 };

    void ContinueSelected()
    {
        if (Selected is { Status: StudyStatus.InProgress } t) MathPlayPage.Continue(Navigator, Services, t);
    }
}
