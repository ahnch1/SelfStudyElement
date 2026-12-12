using SelfStudy.Core.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>수학 연습 설정 (기획서 4.1): 연산 · 자릿수 · 표시 방식 · 받아올림 · 문제 수. 마지막 설정을 기억</summary>
public sealed class MathSetupPage : StudyPage
{
    MathOptions options;

    public override string? PageTitle => "수학 연습";

    public MathSetupPage(AppServices services) : base(services)
    {
        options = (services.Records.Data.LastMathOptions ?? MathOptions.Default).Normalize();

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Anchor = AnchorStyles.None };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        AddRow(grid, "연산", [("덧셈", MathOperation.Add), ("뺄셈", MathOperation.Subtract), ("섞어서", MathOperation.Mixed)],
            options.Operation, v => options = options with { Operation = v });
        AddRow(grid, "자릿수", [("한 자리", DigitMode.One), ("두 자리", DigitMode.Two), ("섞어서", DigitMode.Mixed)],
            options.Digits, v => options = options with { Digits = v });
        AddRow(grid, "표시 방식", [("가로식", LayoutMode.Horizontal), ("세로식", LayoutMode.Vertical), ("번갈아", LayoutMode.Alternate)],
            options.Layout, v => options = options with { Layout = v });
        AddRow(grid, "받아올림·받아내림", [("없음", CarryMode.None), ("있음", CarryMode.With), ("섞어서", CarryMode.Mixed)],
            options.Carry, v => options = options with { Carry = v });
        AddRow(grid, "문제 수", MathOptions.CountChoices.Select(c => ($"{c}문제", c)).ToArray(),
            options.Count, v => options = options with { Count = v });

        var layout = Ui.Stack(0, 14, 70, 16);
        layout.Controls.Add(Ui.Button("◀ 처음으로", Theme.Gray, 13f, (_, _) => Navigator.GoHome()), 0, 0);
        layout.Controls.Add(Ui.Label("어떤 문제를 풀어 볼까요?", 24f, Theme.Text, bold: true), 0, 1);
        layout.Controls.Add(Ui.CenteredRow(grid), 0, 2);
        layout.Controls.Add(Ui.CenteredRow(Ui.Button("시작하기 ▶", Theme.Orange, 24f, (_, _) => Start())), 0, 3);
        Controls.Add(layout);
    }

    static void AddRow<T>(TableLayoutPanel grid, string title, (string Text, T Value)[] choices, T selected, Action<T> onPick)
    {
        int row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = Ui.Label(title, 17f, Theme.Text, bold: true, ContentAlignment.MiddleRight);
        label.AutoSize = true;
        label.Anchor = AnchorStyles.Right;
        label.Margin = new Padding(Ui.S(8), Ui.S(12), Ui.S(16), Ui.S(12));
        grid.Controls.Add(label, 0, row);

        var flow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Left };
        foreach (var (text, value) in choices)
        {
            var rb = new RadioButton
            {
                Text = text,
                Appearance = Appearance.Button,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.Font(16f, bold: true),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(Ui.S(14), Ui.S(6), Ui.S(14), Ui.S(6)),
                Margin = new Padding(Ui.S(6)),
                BackColor = Theme.Card,
                ForeColor = Theme.Text,
                Checked = EqualityComparer<T>.Default.Equals(value, selected),
                Cursor = Cursors.Hand,
            };
            rb.FlatAppearance.BorderColor = Theme.Line;
            rb.FlatAppearance.CheckedBackColor = Theme.Blue;
            rb.CheckedChanged += (_, _) =>
            {
                rb.ForeColor = rb.Checked ? Color.White : Theme.Text;
                if (rb.Checked) onPick(value);
            };
            rb.ForeColor = rb.Checked ? Color.White : Theme.Text;
            flow.Controls.Add(rb);
        }
        grid.Controls.Add(flow, 1, row);
    }

    void Start()
    {
        Services.Records.Data.LastMathOptions = options;
        Services.SaveRecords();
        var problems = new ProblemGenerator(Services.Rng).Generate(options);
        Navigator.Show(new MathPlayPage(Services, new MathSession(options, problems)));
    }
}
