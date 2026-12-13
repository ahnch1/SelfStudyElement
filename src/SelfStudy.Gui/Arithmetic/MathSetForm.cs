using System.Globalization;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Today;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 달력에서 수학 세트 고르기: 왼쪽 달력에서 날짜를 누르면 오른쪽에 그날 한 세트 (설정 · 상태 · 점수).
/// 세트를 고르면 그 설정이 지금 세트가 됨 (이어 하기 · 같은 세트 다시 하기)
/// </summary>
public sealed class MathSetForm : Form
{
    static readonly CultureInfo Korean = new("ko-KR");

    readonly StudyRecord data;
    readonly StudyCalendarView calendar;
    readonly Label dayLabel = Ui.Label("", 17f, Theme.Text, bold: true);
    readonly ListView list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
        Font = Theme.Font(13f),
        BorderStyle = BorderStyle.FixedSingle,
    };
    readonly RoundButton ok;
    StudyTask? toSelect;

    /// <summary>고른 세트 (확인을 눌렀을 때)</summary>
    public StudyTask? SelectedSet => list.SelectedItems.Count > 0 ? list.SelectedItems[0].Tag as StudyTask : null;

    public MathSetForm(StudyRecord data, StudyTask? current)
    {
        this.data = data;
        AppBranding.Apply(this, "수학 세트 고르기");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
        Font = Theme.Body;
        ClientSize = new Size(Ui.S(1180), Ui.S(470));
        Padding = new Padding(Ui.S(16));

        calendar = new StudyCalendarView(data) { Dock = DockStyle.Fill, Margin = new Padding(0, 0, Ui.S(12), 0) };
        calendar.DayClicked += day => ShowDay(day, null);

        list.Columns.Add("시작", Ui.S(70), HorizontalAlignment.Center);
        list.Columns.Add("세트 (설정)", Ui.S(450));
        list.Columns.Add("상태", Ui.S(140), HorizontalAlignment.Center);
        list.Columns.Add("점수", Ui.S(60), HorizontalAlignment.Center);
        list.SelectedIndexChanged += (_, _) => ok!.Enabled = SelectedSet is not null;
        list.DoubleClick += (_, _) => { if (SelectedSet is not null) { DialogResult = DialogResult.OK; Close(); } };

        ok = Ui.Button("이 세트 고르기", Theme.StartButton, 16f);
        ok.DialogResult = DialogResult.OK;
        var cancel = Ui.Button("취소", Theme.BackButton, 16f);
        cancel.DialogResult = DialogResult.Cancel;
        CancelButton = cancel;
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false };
        buttons.Controls.AddRange([ok, cancel]);

        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        dayLabel.Dock = DockStyle.Fill;
        dayLabel.TextAlign = ContentAlignment.MiddleLeft;
        dayLabel.Height = Ui.S(40);
        right.Controls.Add(dayLabel, 0, 0);
        right.Controls.Add(list, 0, 1);
        right.Controls.Add(buttons, 0, 2);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(360)));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(calendar, 0, 0);
        layout.Controls.Add(right, 1, 0);
        Controls.Add(layout);

        ShowDay(current?.Started ?? DateTime.Today, current);
    }

    /// <summary>창이 만들어지기 전에 고른 줄은 사라질 수 있어 다시 고름</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        SelectItem();
        list.Focus();
    }

    void ShowDay(DateTime day, StudyTask? select)
    {
        calendar.Selected = day;
        var sets = data.MathSetsOn(day);
        dayLabel.Text = sets.Count == 0
            ? $"{day.ToString("M월 d일 (ddd)", Korean)}: 한 수학 세트가 없어요"
            : $"{day.ToString("M월 d일 (ddd)", Korean)} 수학 세트 {sets.Count}개";

        list.BeginUpdate();
        list.Items.Clear();
        foreach (var t in sets)
        {
            bool done = t.Status == StudyStatus.Done;
            var item = new ListViewItem([
                t.Started.ToString("HH:mm"), t.Options?.Describe() ?? t.Title,
                done ? "완료" : $"진행중 (남은 {t.Pending.Count})", t.Score is { } s ? $"{s}점" : "-",
            ]) { ForeColor = done ? Theme.Green : Theme.Orange, Tag = t };
            list.Items.Add(item);
        }
        list.EndUpdate();
        // 고를 세트: 지금 세트 (그날에 있으면) → 없으면 가장 늦게 한 세트
        toSelect = sets.Contains(select!) ? select : sets.LastOrDefault();
        SelectItem();
    }

    void SelectItem()
    {
        foreach (ListViewItem item in list.Items)
            if (item.Tag == toSelect) { item.Selected = item.Focused = true; item.EnsureVisible(); }
        ok.Enabled = SelectedSet is not null;
    }

    /// <summary>창을 띄워 세트를 고름 (취소 = null)</summary>
    public static StudyTask? Pick(IWin32Window? owner, StudyRecord data, StudyTask? current)
    {
        using var form = new MathSetForm(data, current);
        return form.ShowDialog(owner) == DialogResult.OK ? form.SelectedSet : null;
    }
}
