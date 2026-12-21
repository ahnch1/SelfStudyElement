using SelfStudy.Core.Classics;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Hanja;

namespace SelfStudy.Gui.Dictionary;

/// <summary>사전 모드의 사전들</summary>
public enum DictionaryKind { Hanja, Times, Korean, Cheonjamun, Myeongsim, Idioms }

/// <summary>
/// 사전 모드: 시작 화면의 사전 카드 → 한자 사전 · 구구단 · 국어 사전 · 천자문 · 명심보감 · 사자성어.
/// 화면 맨 위 탭으로 서로 바꾸고, 다시 들어오면 마지막으로 본 사전
/// </summary>
public static class DictionaryTabs
{
    public static DictionaryKind Last { get; private set; } = DictionaryKind.Hanja;

    static readonly (DictionaryKind Kind, string Text)[] Tabs =
    [
        (DictionaryKind.Hanja, "한자 사전"), (DictionaryKind.Times, "구구단"), (DictionaryKind.Korean, "국어 사전"),
        (DictionaryKind.Cheonjamun, "천자문"), (DictionaryKind.Myeongsim, "명심보감"), (DictionaryKind.Idioms, "사자성어"),
    ];

    public static StudyPage Open(AppServices services, DictionaryKind? kind = null)
    {
        Last = kind ?? Last;
        return Last switch
        {
            DictionaryKind.Times => new TimesTablePage(services),
            DictionaryKind.Korean => new KoreanDictPage(services),
            DictionaryKind.Cheonjamun => new PhraseDictPage(services, PhraseBookKind.Cheonjamun),
            DictionaryKind.Myeongsim => new PhraseDictPage(services, PhraseBookKind.Myeongsim),
            DictionaryKind.Idioms => new PhraseDictPage(services, PhraseBookKind.Idioms),
            _ => new HanjaPage(services),
        };
    }

    public static DictionaryKind KindOf(PhraseBookKind book) => book switch
    {
        PhraseBookKind.Cheonjamun => DictionaryKind.Cheonjamun,
        PhraseBookKind.Myeongsim => DictionaryKind.Myeongsim,
        _ => DictionaryKind.Idioms,
    };

    /// <summary>맨 위 막대: 처음으로 + 사전 탭 (지금 사전은 파란색)</summary>
    public static Control Bar(StudyPage page, DictionaryKind current)
    {
        var row = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
        row.Controls.Add(Ui.Button("◀ 처음으로", Theme.Gray, 13f, (_, _) => page.Navigator.GoHome()));
        var gap = new Panel { Width = Ui.S(12), Height = 1, BackColor = Color.Transparent };
        row.Controls.Add(gap);
        foreach (var (kind, text) in Tabs)
        {
            var style = kind == current ? Theme.SettingsButton : Theme.BackButton;
            row.Controls.Add(Ui.Button(text, style, 14f, (_, _) => { if (kind != current) page.Navigator.Show(Open(page.Services, kind)); }));
        }
        return row;
    }
}
