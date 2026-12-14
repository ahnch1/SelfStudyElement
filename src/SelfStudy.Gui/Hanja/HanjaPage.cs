using SelfStudy.Core.Hanja;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Dictionary;

namespace SelfStudy.Gui.Hanja;

/// <summary>
/// 사전 › 한자 사전: 맨 위 사전 탭, 검색창(한글로 찾기) · 급수 고르기, 왼쪽 한자 목록(대표음 순서), 오른쪽 한자 카드.
/// 검색창에서 ↑ ↓ 로 목록을 움직일 수 있음
/// </summary>
public sealed class HanjaPage : StudyPage
{
    readonly TextBox search = new() { Font = Theme.Font(18f), Width = Ui.S(280), Anchor = AnchorStyles.Left, Margin = new Padding(Ui.S(8)) };
    readonly ComboBox levelBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(15f), Width = Ui.S(230), Anchor = AnchorStyles.Left, Margin = new Padding(Ui.S(8)) };
    readonly Label count = Ui.Label("", 14f, Theme.SubText, bold: true, ContentAlignment.MiddleRight);
    readonly HanjaListView list = new() { Dock = DockStyle.Fill };
    readonly HanjaCardView card = new() { Dock = DockStyle.Fill };
    readonly List<Func<HanjaEntry, bool>?> filters = [];
    IReadOnlyList<HanjaEntry> shown = [];

    public override string? PageTitle => "한자 사전";

    public HanjaPage(AppServices services) : base(services)
    {
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 5, BackColor = Color.Transparent };
        for (int i = 0; i < 4; i++) top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var searchLabel = Ui.Label("찾기", 15f, Theme.Text, bold: true);
        searchLabel.AutoSize = true;
        searchLabel.Dock = DockStyle.None;
        searchLabel.Anchor = AnchorStyles.Left;
        top.Controls.Add(searchLabel, 1, 0);
        top.Controls.Add(search, 2, 0);
        top.Controls.Add(levelBox, 3, 0);
        top.Controls.Add(count, 4, 0);

        var hint = Ui.Label("음(가, 학), 뜻(집, 배울), 첫소리(ㄱ, ㅎ)나 한자로 찾을 수 있어요", 12f, Theme.SubText, align: ContentAlignment.MiddleLeft);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(list, 0, 0);
        body.Controls.Add(card, 1, 0);

        var layout = Ui.Stack(0, 0, 0, 100);
        layout.Controls.Add(DictionaryTabs.Bar(this, DictionaryKind.Hanja), 0, 0);
        layout.Controls.Add(top, 0, 1);
        layout.Controls.Add(hint, 0, 2);
        layout.Controls.Add(body, 0, 3);
        Controls.Add(layout);

        BuildLevels();
        search.TextChanged += (_, _) => UpdateList(keepSelection: false);
        search.KeyDown += OnSearchKey;
        levelBox.SelectedIndexChanged += (_, _) => UpdateList(keepSelection: true);
        list.SelectedIndexChanged += (_, _) => ShowSelected();
        UpdateList(keepSelection: false);
    }

    void BuildLevels()
    {
        var all = Services.Hanja.Entries;
        levelBox.Items.Add($"모든 급수 ({all.Count}자)");
        filters.Add(null);
        foreach (var exam in HanjaLevel.Exams)
        {
            var limit = exam.ReadingLimit;
            int n = all.Count(e => limit.Covers(e.LevelInfo));
            if (n == 0) continue;
            levelBox.Items.Add($"{exam.ExamName}까지 ({n}자)");
            filters.Add(e => limit.Covers(e.LevelInfo));
        }
        levelBox.SelectedIndex = 0;
    }

    /// <summary>검색어 · 급수로 목록을 다시 만듦</summary>
    void UpdateList(bool keepSelection)
    {
        var previous = list.Selected;
        shown = Services.Hanja.Search(search.Text, filters[Math.Max(0, levelBox.SelectedIndex)]);
        list.SetItems(shown);
        count.Text = $"{shown.Count}자";

        int index = keepSelection && previous is not null ? IndexOf(previous) : -1;
        list.SelectAt(index >= 0 ? index : 0);
        ShowSelected();
    }

    int IndexOf(HanjaEntry e)
    {
        for (int i = 0; i < shown.Count; i++) if (ReferenceEquals(shown[i], e)) return i;
        return -1;
    }

    void ShowSelected()
    {
        var e = list.Selected;
        string empty = Services.HanjaError
            ?? (Services.Hanja.Entries.Count == 0 ? "한자 사전에 한자가 없어요.\nreference\\hanja.json 을 넣어 주세요."
            : $"'{search.Text.Trim()}' 에 맞는 한자가 없어요.\n다른 글자로 찾아볼까요?");
        card.ShowEntry(e, e is null ? null : Services.Hanja.RadicalReading(e), empty, e is null ? null : Services.Hanja.Examples.Of(e.Char));
    }

    void OnSearchKey(object? sender, KeyEventArgs e)
    {
        int delta = e.KeyCode switch
        {
            Keys.Down => 1,
            Keys.Up => -1,
            Keys.PageDown => 10,
            Keys.PageUp => -10,
            _ => 0,
        };
        if (delta == 0) return;
        list.SelectAt(Math.Clamp(list.SelectedIndex + delta, 0, Math.Max(0, shown.Count - 1)));
        e.Handled = e.SuppressKeyPress = true;
    }

    public override void OnEntered()
    {
        search.Focus();
        if (list.Selected is null) UpdateList(keepSelection: false); // 화면이 만들어지기 전에 고른 줄은 사라질 수 있음
    }
}
