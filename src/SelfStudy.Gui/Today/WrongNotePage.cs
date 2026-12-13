using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Today;

/// <summary>
/// 수학 오답 노트: 오늘의 학습에서 계속 틀린 문제 (많이 틀린 것부터).
/// 오답 노트 문제 풀기도 오늘의 학습이 되고, 한 번에 맞힌 문제는 '익혔어요'로 바뀜
/// </summary>
public sealed class WrongNotePage : StudyPage
{
    /// <summary>오답 노트 풀기 한 번에 내는 최대 문제 수</summary>
    public const int MaxPractice = 20;

    readonly ListView list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
        Font = Theme.Font(15f),
        BorderStyle = BorderStyle.None,
    };
    readonly CheckBox showMastered = new() { Text = "익힌 문제도 보기", Font = Theme.Font(13f), AutoSize = true, Anchor = AnchorStyles.Left };
    readonly Label count = Ui.Label("", 15f, Theme.SubText, bold: true, ContentAlignment.MiddleRight);
    readonly Button practiceButton;

    public override string? PageTitle => "오답 노트";

    public WrongNotePage(AppServices services) : base(services)
    {
        practiceButton = Ui.Button("오답 노트 문제 풀기", Theme.Orange, 18f, (_, _) => Practice());

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.Controls.Add(Ui.Button("◀ 처음으로", Theme.Gray, 13f, (_, _) => Navigator.GoHome()), 0, 0);
        var title = Ui.Label("수학 오답 노트", 22f, Theme.Text, bold: true);
        title.AutoSize = true;
        title.Dock = DockStyle.None;
        title.Anchor = AnchorStyles.Left;
        top.Controls.Add(title, 1, 0);
        top.Controls.Add(showMastered, 2, 0);
        top.Controls.Add(count, 3, 0);

        list.Columns.Add("문제", Ui.S(170), HorizontalAlignment.Center);
        list.Columns.Add("정답", Ui.S(90), HorizontalAlignment.Center);
        list.Columns.Add("최근에 쓴 답", Ui.S(220), HorizontalAlignment.Center);
        list.Columns.Add("틀린 판", Ui.S(100), HorizontalAlignment.Center);
        list.Columns.Add("처음 틀린 날", Ui.S(150), HorizontalAlignment.Center);
        list.Columns.Add("마지막 틀린 날", Ui.S(150), HorizontalAlignment.Center);
        list.Columns.Add("상태", Ui.S(150), HorizontalAlignment.Center);

        var hint = Ui.Label($"오늘의 학습에서 같은 문제를 {WrongNote.RepeatThreshold}판 이상 한 번에 맞히지 못하면 여기에 적혀요.", 12f, Theme.SubText);
        var bottom = Ui.CenteredRow(
            practiceButton,
            Ui.Button("오늘의 학습", Theme.Blue, 17f, (_, _) => Navigator.Show(new TodayPage(Services))));

        var layout = Ui.Stack(0, 0, 100, 0);
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(hint, 0, 1);
        layout.Controls.Add(list, 0, 2);
        layout.Controls.Add(bottom, 0, 3);
        Controls.Add(layout);

        showMastered.CheckedChanged += (_, _) => Fill();
        Fill();
    }

    void Fill()
    {
        var data = Services.Records.Data;
        var notes = data.WrongNotes
            .Where(n => showMastered.Checked || !n.IsMastered)
            .OrderBy(n => n.IsMastered)
            .ThenByDescending(n => n.Misses)
            .ThenByDescending(n => n.LastMissed);

        list.BeginUpdate();
        list.Items.Clear();
        foreach (var n in notes)
        {
            list.Items.Add(new ListViewItem([
                n.Problem.Text, n.Problem.Answer.ToString(), string.Join(", ", n.LastInputs), $"{n.Misses}번",
                n.FirstMissed.ToString("yyyy-MM-dd"), n.LastMissed.ToString("yyyy-MM-dd"),
                n.IsMastered ? "★ 익혔어요" : "연습 중",
            ]) { ForeColor = n.IsMastered ? Theme.Green : Theme.Text });
        }
        list.EndUpdate();

        int open = data.OpenNotes.Count;
        count.Text = $"연습할 문제 {open}개 · 전체 {data.WrongNotes.Count}개";
        practiceButton.Enabled = open > 0;
        practiceButton.Text = open > 0 ? $"오답 노트 문제 풀기 ({Math.Min(open, MaxPractice)})" : "연습할 문제가 없어요";
    }

    void Practice()
    {
        var data = Services.Records.Data;
        var problems = data.OpenNotes.Take(MaxPractice).Select(n => n.Problem).ToList();
        if (problems.Count == 0) return;
        var options = (data.LastMathOptions ?? MathOptions.Default) with { Count = problems.Count };
        var task = data.StartTask(StudyKind.WrongNote, options, problems, DateTime.Now);
        Services.SaveRecords();
        MathPlayPage.Continue(Navigator, Services, task);
    }
}
