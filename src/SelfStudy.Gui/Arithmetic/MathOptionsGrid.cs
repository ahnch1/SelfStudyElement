using SelfStudy.Core.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 수학 연습 설정 표 (기획서 4.1): 연산 · 자릿수 · 표시 방식 · 받아올림 · 문제 수.
/// 줄 이름 칸 + 선택 버튼 칸. 버튼은 모두 같은 크기, 같은 칸 위치에 맞춰 정렬
/// </summary>
public sealed class MathOptionsGrid : TableLayoutPanel
{
    readonly List<RadioButton> buttons = [];
    int choiceColumns;

    public MathOptions Options { get; private set; }

    public MathOptionsGrid(MathOptions options)
    {
        Options = options.Normalize();
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Anchor = AnchorStyles.None;
        ColumnCount = 1 + 3; // 줄 이름 + 선택 (줄마다 3개)

        AddRow("연산", [("덧셈", MathOperation.Add), ("뺄셈", MathOperation.Subtract), ("섞어서", MathOperation.Mixed)],
            Options.Operation, v => Options = Options with { Operation = v });
        AddRow("자릿수", [("한 자리", DigitMode.One), ("두 자리", DigitMode.Two), ("섞어서", DigitMode.Mixed)],
            Options.Digits, v => Options = Options with { Digits = v });
        AddRow("표시 방식", [("가로식", LayoutMode.Horizontal), ("세로식", LayoutMode.Vertical), ("번갈아", LayoutMode.Alternate)],
            Options.Layout, v => Options = Options with { Layout = v });
        AddRow("받아올림·받아내림", [("없음", CarryMode.None), ("있음", CarryMode.With), ("섞어서", CarryMode.Mixed)],
            Options.Carry, v => Options = Options with { Carry = v });
        AddRow("문제 수", MathOptions.CountChoices.Select(c => ($"{c}문제", c)).ToArray(),
            Options.Count, v => Options = Options with { Count = v });
        EqualizeButtons();
    }

    void AddRow<T>(string title, (string Text, T Value)[] choices, T selected, Action<T> onPick)
    {
        int row = RowCount++;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = Ui.Label(title, 17f, Theme.Text, bold: true, ContentAlignment.MiddleRight);
        label.AutoSize = true;
        label.Dock = DockStyle.None;
        label.Anchor = AnchorStyles.Right;
        label.Margin = new Padding(Ui.S(8), Ui.S(10), Ui.S(16), Ui.S(10));
        Controls.Add(label, 0, row);

        choiceColumns = Math.Max(choiceColumns, choices.Length);
        if (choiceColumns + 1 > ColumnCount) ColumnCount = choiceColumns + 1;
        var group = new List<RadioButton>(); // 한 줄 = 한 묶음 (같은 부모가 아니라 직접 묶음)
        for (int i = 0; i < choices.Length; i++)
        {
            var (text, value) = choices[i];
            var rb = ChoiceButton(text, EqualityComparer<T>.Default.Equals(value, selected));
            rb.Click += (_, _) =>
            {
                foreach (var other in group) other.Checked = ReferenceEquals(other, rb);
                onPick(value);
            };
            group.Add(rb);
            buttons.Add(rb);
            Controls.Add(rb, i + 1, row);
        }

    }

    static RadioButton ChoiceButton(string text, bool isChecked)
    {
        var rb = new RadioButton
        {
            Text = text,
            Appearance = Appearance.Button,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.Font(16f, bold: true),
            AutoSize = false,
            AutoCheck = false, // 칸마다 부모가 같아 자동 묶음이 표 전체로 퍼지므로 직접 처리
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(Ui.S(6)),
            BackColor = Theme.Card,
            Checked = isChecked,
            Cursor = Cursors.Hand,
        };
        rb.FlatAppearance.BorderColor = Theme.Line;
        rb.FlatAppearance.CheckedBackColor = Theme.Blue;
        rb.CheckedChanged += (_, _) => rb.ForeColor = rb.Checked ? Color.White : Theme.Text;
        rb.ForeColor = isChecked ? Color.White : Theme.Text;
        return rb;
    }

    /// <summary>가장 긴 글자에 맞춘 한 크기로 모든 버튼을 맞추고, 칸 너비도 같게</summary>
    void EqualizeButtons()
    {
        int w = Ui.S(120), h = Ui.S(48);
        foreach (var b in buttons)
        {
            var size = TextRenderer.MeasureText(b.Text, b.Font);
            w = Math.Max(w, size.Width + Ui.S(36));
            h = Math.Max(h, size.Height + Ui.S(18));
        }
        foreach (var b in buttons) b.Size = new Size(w, h);

        ColumnCount = choiceColumns + 1;
        ColumnStyles.Clear();
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (int i = 0; i < choiceColumns; i++) ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, w + Ui.S(12)));
    }
}
