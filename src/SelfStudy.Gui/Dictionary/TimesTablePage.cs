using SelfStudy.Core.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Dictionary;

/// <summary>사전 › 구구단: 2단 ~ 9단 버튼 또는 곱셈표</summary>
public sealed class TimesTablePage : StudyPage
{
    static int lastDan = 2;
    readonly TimesTableView view = new() { Dock = DockStyle.Fill };
    readonly List<(int Dan, RoundButton Button)> buttons = [];

    public override string? PageTitle => "구구단";

    public TimesTablePage(AppServices services) : base(services)
    {
        var dans = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        foreach (int d in TimesTable.Dans.Append(0))
        {
            var b = Ui.Button(d == 0 ? "곱셈표" : $"{d}단", Theme.BackButton, 16f, (_, _) => Show(d));
            buttons.Add((d, b));
            dans.Controls.Add(b);
        }
        var layout = Ui.Stack(0, 0, 100);
        layout.Controls.Add(DictionaryTabs.Bar(this, DictionaryKind.Times), 0, 0);
        layout.Controls.Add(dans, 0, 1);
        layout.Controls.Add(view, 0, 2);
        Controls.Add(layout);
        Show(lastDan);
    }

    void Show(int dan)
    {
        lastDan = dan;
        view.Dan = dan;
        foreach (var (d, b) in buttons) b.ApplyStyle(d == dan ? Theme.StartButton : Theme.BackButton);
    }
}
