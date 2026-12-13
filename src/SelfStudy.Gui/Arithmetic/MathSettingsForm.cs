using SelfStudy.Core.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>설정 › 수학 연습 설정: 고른 값은 학습 기록의 마지막 수학 설정으로 저장 → 다음 시작부터 씀</summary>
public sealed class MathSettingsForm : Form
{
    readonly MathOptionsGrid grid;

    public MathOptions Options => grid.Options;

    public MathSettingsForm(MathOptions options)
    {
        AppBranding.Apply(this, "수학 연습 설정");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
        Font = Theme.Body;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(Ui.S(20));

        grid = new MathOptionsGrid(options);
        var ok = Ui.Button("저장", Theme.Orange, 17f);
        ok.DialogResult = DialogResult.OK;
        var cancel = Ui.Button("취소", Theme.Gray, 17f);
        cancel.DialogResult = DialogResult.Cancel;
        AcceptButton = ok;
        CancelButton = cancel;

        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, RowCount = 3, Dock = DockStyle.Fill };
        layout.Controls.Add(Ui.Label("어떤 문제를 풀어 볼까요?", 20f, Theme.Text, bold: true), 0, 0);
        layout.Controls.Add(grid, 0, 1);
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(0, Ui.S(16), 0, 0) };
        buttons.Controls.AddRange([ok, cancel]);
        layout.Controls.Add(buttons, 0, 2);
        Controls.Add(layout);
    }

    /// <summary>설정 창을 띄우고, 저장을 누르면 기록에 저장 (바꿨으면 true)</summary>
    public static bool Edit(IWin32Window? owner, AppServices services)
    {
        using var form = new MathSettingsForm(services.Records.Data.LastMathOptions ?? MathOptions.Default);
        if (form.ShowDialog(owner) != DialogResult.OK) return false;
        services.Records.Data.LastMathOptions = form.Options;
        services.SaveRecords();
        return true;
    }
}
