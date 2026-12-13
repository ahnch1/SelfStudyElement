using Android.Views;
using Android.Widget;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>사전 모드의 사전들</summary>
public enum DictionaryKind { Hanja, Times, Korean }

/// <summary>
/// 사전 모드 (Windows DictionaryTabs): 시작 화면의 사전 카드 → 한자 사전 · 구구단 · 국어 사전.
/// 화면 맨 위 탭으로 서로 바꾸고, 다시 들어오면 마지막으로 본 사전
/// </summary>
public static class DictionaryTabs
{
    public static DictionaryKind Last { get; private set; } = DictionaryKind.Hanja;

    public static Page Open(MainActivity host, DictionaryKind? kind = null)
    {
        Last = kind ?? Last;
        return Last switch
        {
            DictionaryKind.Times => new TimesTablePage(host),
            DictionaryKind.Korean => new KoreanDictPage(host),
            _ => new HanjaPage(host),
        };
    }

    /// <summary>맨 위 막대: 처음으로 + 사전 탭 (지금 사전은 파란색)</summary>
    public static LinearLayout Bar(MainActivity host, DictionaryKind current)
    {
        var row = new LinearLayout(host) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        row.AddView(Ui.Button(host, "◀ 처음으로", AppTheme.BackButton, 13f, host.GoHome), Ui.Wrap(4));
        row.AddView(new View(host), Ui.Lp(16, 1));
        foreach (var (kind, text) in new[] { (DictionaryKind.Hanja, "한자 사전"), (DictionaryKind.Times, "구구단"), (DictionaryKind.Korean, "국어 사전") })
        {
            var style = kind == current ? AppTheme.SettingsButton : AppTheme.BackButton;
            row.AddView(Ui.Button(host, text, style, 15f, () => { if (kind != current) host.Show(Open(host, kind)); }), Ui.Wrap(4));
        }
        return row;
    }
}
