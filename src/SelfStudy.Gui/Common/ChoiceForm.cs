namespace SelfStudy.Gui.Common;

/// <summary>
/// 묻는 창: 메시지 + 고를 버튼 여러 개 (예/아니요 대신 하는 일을 버튼 글자로).
/// 누른 버튼 차례 번호를 돌려줌, 닫거나 Esc = -1
/// </summary>
public sealed class ChoiceForm : Form
{
    public int Choice { get; private set; } = -1;

    ChoiceForm(string title, string message, (string Text, ButtonStyle Style)[] choices)
    {
        AppBranding.Apply(this, title);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
        Font = Theme.Body;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(Ui.S(24));
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var text = Ui.Label(message, 16f, Theme.Text);
        text.AutoSize = true;
        text.Dock = DockStyle.None;
        text.Anchor = AnchorStyles.None;
        text.MaximumSize = new Size(Ui.S(620), 0);
        text.Margin = new Padding(0, 0, 0, Ui.S(18));

        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.None, WrapContents = false };
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            var b = Ui.Button(choices[i].Text, choices[i].Style, 16f, (_, _) => { Choice = index; Close(); });
            b.Margin = new Padding(Ui.S(6));
            buttons.Controls.Add(b);
        }
        // 글은 버튼 줄 폭까지 한 줄로 (좁게 감싸면 한글이 낱말 가운데서 끊김), 더 긴 줄만 감쌈
        text.MaximumSize = new Size(Math.Max(Ui.S(620), buttons.PreferredSize.Width), 0);

        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, RowCount = 2, Dock = DockStyle.Fill };
        layout.Controls.Add(text, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        Controls.Add(layout);
    }

    public static int Ask(IWin32Window? owner, string title, string message, params (string Text, ButtonStyle Style)[] choices)
    {
        using var form = new ChoiceForm(title, message, choices);
        form.ShowDialog(owner);
        return form.Choice;
    }
}
