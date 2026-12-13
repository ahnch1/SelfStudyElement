using Android.Views;
using Android.Widget;
using SelfStudy.Core.Arithmetic;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>사전 › 구구단 (Windows TimesTablePage): 2단 ~ 9단 버튼 또는 곱셈표</summary>
public sealed class TimesTablePage(MainActivity host) : Page(host)
{
    static int lastDan = 2;
    readonly List<(int Dan, RoundButton Button)> buttons = [];
    TimesTableView view = null!;

    public override string? Title => "구구단";

    public override View CreateView()
    {
        view = new TimesTableView(Ctx);
        var dans = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        foreach (int d in TimesTable.Dans.Append(0))
        {
            var b = Button(d == 0 ? "곱셈표" : $"{d}단", AppTheme.BackButton, 16f, () => Show(d));
            buttons.Add((d, b));
            dans.AddView(b, Ui.Wrap(4));
        }
        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(6), Ui.S(12), Ui.S(8));
        page.AddView(DictionaryTabs.Bar(Host, DictionaryKind.Times), Ui.Lp(-1, -2));
        page.AddView(dans, Ui.Lp(-1, -2));
        page.AddView(view, Ui.Lp(-1, 0, 1));
        Show(lastDan);
        return page;
    }

    void Show(int dan)
    {
        lastDan = dan;
        view.Dan = dan;
        foreach (var (d, b) in buttons) b.Style = d == dan ? AppTheme.StartButton : AppTheme.BackButton;
    }
}
