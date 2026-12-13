using System.Globalization;
using Android.Views;
using Android.Widget;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>설정 › 수학 연습 설정 (Windows MathSettingsForm): 고른 값은 마지막 수학 설정으로 저장 → 다음 시작부터</summary>
public static class MathSettingsDialog
{
    public static void Edit(MainActivity host, Action? saved = null)
    {
        var data = AppData.Get(host);
        var grid = new MathOptionsGrid(host, data.Records.Data.LastMathOptions ?? MathOptions.Default);
        var column = new LinearLayout(host) { Orientation = Orientation.Vertical };
        column.AddView(Ui.Text(host, "어떤 문제를 풀어 볼까요?", 20f, AppTheme.Text, bold: true), Ui.Lp(-1, -2));
        var scroll = new ScrollView(host);
        scroll.AddView(grid);
        column.AddView(scroll, Ui.Lp(-1, -2));
        Android.App.Dialog? d = null;
        column.AddView(Ui.Row(host,
            Ui.Button(host, "저장", AppTheme.StartButton, 17f, () =>
            {
                data.Records.Data.LastMathOptions = grid.Options;
                data.SaveRecords();
                d?.Dismiss();
                saved?.Invoke();
            }),
            Ui.Button(host, "취소", AppTheme.BackButton, 17f, () => d?.Dismiss())), Ui.Lp(-1, -2));
        d = Dialogs.Show(host, column);
    }
}

/// <summary>
/// 수학 세트를 새 문제로 시작 (Windows MathStarter): 같은 세트 기록이 있으면 덮어쓸지 물음.
/// 덮어쓰기 = 그 기록을 새 문제로 처음부터, 새 기록으로 = 따로 하나 더
/// </summary>
public static class MathStarter
{
    public static void Start(MainActivity host, MathOptions options, StudyTask? existing)
    {
        var data = AppData.Get(host);
        void Run(bool overwrite)
        {
            var problems = new ProblemGenerator(data.Rng).Generate(options);
            var task = overwrite
                ? data.Records.Data.OverwriteTask(existing!, problems, DateTime.Now)
                : data.Records.Data.StartTask(StudyKind.Math, options, problems, DateTime.Now);
            data.SaveRecords();
            MathPlayPage.Continue(host, task);
        }
        if (existing is null) { Run(false); return; }
        Dialogs.Ask(host, "같은 세트 다시 하기",
            $"같은 세트를 한 기록이 있어요.\n{Describe(existing)}\n\n새 문제로 다시 하면서 이전 기록을 덮어쓸까요?\n(덮어쓰면 이 세트의 판 기록이 새로 시작돼요. 오답 노트는 그대로 남아요.)",
            choice => { if (choice is 0 or 1) Run(choice == 0); },
            ("덮어쓰기", AppTheme.StartButton), ("새 기록으로", AppTheme.ContinueButton), ("취소", AppTheme.BackButton));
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

/// <summary>
/// 달력에서 수학 세트 고르기 (Windows MathSetForm): 왼쪽 달력에서 날짜를 누르면 오른쪽에 그날 한 세트.
/// 세트를 고르면 그 설정이 지금 세트가 됨
/// </summary>
public static class MathSetDialog
{
    static readonly CultureInfo Korean = new("ko-KR");

    public static void Pick(MainActivity host, StudyTask? current, Action<StudyTask> picked)
    {
        var data = AppData.Get(host).Records.Data;
        var calendar = new StudyCalendarView(host, data);
        var dayLabel = Ui.Text(host, "", 17f, AppTheme.Text, bold: true, GravityFlags.Left | GravityFlags.CenterVertical);
        var table = new TableView(host, 13f, new("시작", 10), new("세트 (설정)", 52), new("상태", 22), new("점수", 10));
        RoundButton ok = null!;
        Android.App.Dialog? d = null;

        void ShowDay(DateTime day, StudyTask? select)
        {
            calendar.SelectedDay = day;
            var sets = data.MathSetsOn(day);
            string date = day.ToString("M월 d일 (ddd)", Korean);
            dayLabel.Text = sets.Count == 0 ? $"{date}: 한 수학 세트가 없어요" : $"{date} 수학 세트 {sets.Count}개";
            table.SetRows(sets.Select(t => new TableView.Row([
                t.Started.ToString("HH:mm"), t.Options?.Describe() ?? t.Title,
                t.Status == StudyStatus.Done ? "완료" : $"진행중 (남은 {t.Pending.Count})", t.Score is { } s ? $"{s}점" : "-",
            ], t.Status == StudyStatus.Done ? AppTheme.Green : AppTheme.Orange, t)));
            var target = select is not null && sets.Contains(select) ? select : sets.LastOrDefault();
            table.Select(target is null ? -1 : sets.ToList().IndexOf(target));
            ok.Enabled = table.SelectedTag is StudyTask;
        }

        void Choose()
        {
            if (table.SelectedTag is not StudyTask t) return;
            d?.Dismiss();
            picked(t);
        }

        ok = Ui.Button(host, "이 세트 고르기", AppTheme.StartButton, 16f, Choose);
        calendar.DayClicked += day => ShowDay(day, null);
        table.RowClicked += _ => ok.Enabled = table.SelectedTag is StudyTask;
        table.RowActivated += _ => Choose();

        var right = new LinearLayout(host) { Orientation = Orientation.Vertical };
        right.AddView(dayLabel, Ui.Lp(-1, -2));
        right.AddView(table, Ui.Lp(-1, 0, 1));
        right.AddView(Ui.Row(host, ok, Ui.Button(host, "취소", AppTheme.BackButton, 16f, () => d?.Dismiss())).Also(r => r.SetGravity(GravityFlags.Right)), Ui.Lp(-1, -2));
        var body = new LinearLayout(host) { Orientation = Orientation.Horizontal };
        body.AddView(calendar, Ui.Lp(340, -1, 0, 4));
        body.AddView(right, Ui.Lp(0, -1, 1));
        body.LayoutParameters = new ViewGroup.LayoutParams(-1, Ui.S(440));
        ShowDay(current?.Started ?? DateTime.Today, current);
        d = Dialogs.Show(host, body, widthPx: Ui.S(1150));
    }
}
