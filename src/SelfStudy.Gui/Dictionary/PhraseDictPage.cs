using SelfStudy.Core.Classics;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Dictionary;

/// <summary>
/// 사전 › 천자문 · 명심보감 · 사자성어: 묶음(편 · 주제) 고르기 + 검색창 (독음 · 한자 · 초성 · 뜻),
/// 왼쪽 목록, 오른쪽 카드 (글자마다 훈음 · 독음 · 뜻풀이), 아래 ◀ 이전 · 다음 ▶
/// </summary>
public sealed class PhraseDictPage : StudyPage
{
    const string AllGroups = "전체";

    readonly PhraseBookKind kind;
    readonly PhraseBook book;
    readonly string? loadError;
    readonly ComboBox groupBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(15f), Width = Ui.S(230), Anchor = AnchorStyles.Left, Margin = new Padding(Ui.S(8)) };
    readonly TextBox search = new() { Font = Theme.Font(18f), Width = Ui.S(240), Anchor = AnchorStyles.Left, Margin = new Padding(Ui.S(8)) };
    readonly Label count = Ui.Label("", 14f, Theme.SubText, bold: true, ContentAlignment.MiddleRight);
    readonly ListBox list = new() { Dock = DockStyle.Fill, Font = Theme.Font(16f), IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, HorizontalScrollbar = true };
    readonly PhraseCardView card = new() { Dock = DockStyle.Fill };
    readonly Label position = Ui.Label("", 15f, Theme.SubText, bold: true);
    IReadOnlyList<PhraseEntry> shown = [];

    public override string? PageTitle => book.Title;

    public PhraseDictPage(AppServices services, PhraseBookKind kind) : base(services)
    {
        this.kind = kind;
        (book, loadError) = Services.Phrases(kind);
        card.Hanja = Services.Hanja;

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
        top.Controls.Add(Caption(kind == PhraseBookKind.Myeongsim ? "편" : kind == PhraseBookKind.Idioms ? "주제" : "묶음"));
        top.Controls.Add(groupBox);
        top.Controls.Add(Caption("찾기"));
        top.Controls.Add(search);
        var topRow = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, BackColor = Color.Transparent };
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topRow.Controls.Add(top, 0, 0);
        topRow.Controls.Add(count, 1, 0);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, BackColor = Color.Transparent };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(list, 0, 0);
        body.Controls.Add(card, 1, 0);

        var bottom = Ui.CenteredRow(
            Ui.Button("◀ 이전", Theme.PrevButton, 15f, (_, _) => Step(-1)),
            position,
            Ui.Button("다음 ▶", Theme.NextButton, 15f, (_, _) => Step(1)));
        position.AutoSize = true;
        position.Dock = DockStyle.None;
        position.Anchor = AnchorStyles.None;
        position.Margin = new Padding(Ui.S(16), 0, Ui.S(16), 0);

        var layout = Ui.Stack(0, 0, 0, 100, 0);
        layout.Controls.Add(DictionaryTabs.Bar(this, DictionaryTabs.KindOf(kind)), 0, 0);
        layout.Controls.Add(topRow, 0, 1);
        layout.Controls.Add(Ui.Label(Hint(kind), 12f, Theme.SubText, align: ContentAlignment.MiddleLeft), 0, 2);
        layout.Controls.Add(body, 0, 3);
        layout.Controls.Add(bottom, 0, 4);
        Controls.Add(layout);

        groupBox.Items.Add(AllGroups);
        foreach (var g in book.Items.Select(e => e.Group).Where(g => g.Length > 0).Distinct())
            groupBox.Items.Add(g);
        groupBox.SelectedIndex = 0;
        groupBox.SelectedIndexChanged += (_, _) => UpdateList();
        search.TextChanged += (_, _) => UpdateList();
        search.KeyDown += OnSearchKey;
        list.SelectedIndexChanged += (_, _) => ShowSelected();
        UpdateList();
    }

    static Label Caption(string text)
    {
        var label = Ui.Label(text, 15f, Theme.Text, bold: true);
        label.AutoSize = true;
        label.Dock = DockStyle.None;
        label.Anchor = AnchorStyles.Left;
        label.Margin = new Padding(Ui.S(8), Ui.S(14), 0, 0);
        return label;
    }

    static string Hint(PhraseBookKind kind) => kind switch
    {
        PhraseBookKind.Cheonjamun => "천자문은 서로 다른 한자 1000자로 지은 글이에요. 소리 · 한자 · 뜻으로 찾을 수 있어요 (예: 천지, 하늘)",
        PhraseBookKind.Myeongsim => "명심보감은 마음을 밝히는 좋은 말을 모은 책이에요. 소리나 뜻으로 찾을 수 있어요 (예: 효, 친구)",
        _ => "네 글자로 된 옛말이에요. 소리 · 초성 · 뜻으로 찾을 수 있어요 (예: 일석, ㅇㅅㅇㅈ, 친구)",
    };

    string ItemText(PhraseEntry e, int bookIndex) => kind switch
    {
        PhraseBookKind.Cheonjamun => $"{bookIndex + 1}. {e.Reading}",
        PhraseBookKind.Idioms => $"{e.Reading}  {e.Hanja}",
        _ => e.Reading,
    };

    void UpdateList()
    {
        var found = book.Search(search.Text);
        if (groupBox.SelectedIndex > 0)
        {
            string group = book.Items.Select(e => e.Group).Where(g => g.Length > 0).Distinct().ElementAt(groupBox.SelectedIndex - 1);
            found = found.Where(e => e.Group == group).ToList();
        }
        shown = found;
        var index = new Dictionary<PhraseEntry, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < book.Items.Count; i++) index[book.Items[i]] = i;
        list.BeginUpdate();
        list.Items.Clear();
        list.Items.AddRange([.. shown.Select(e => (object)ItemText(e, index[e]))]);
        list.EndUpdate();
        count.Text = $"{shown.Count}개";
        if (shown.Count > 0) list.SelectedIndex = 0;
        ShowSelected();
    }

    void ShowSelected()
    {
        int i = list.SelectedIndex;
        var e = i >= 0 && i < shown.Count ? shown[i] : null;
        string empty = loadError ?? (book.Items.Count == 0 ? $"{book.Title}에 넣은 내용이 없어요." : $"'{search.Text.Trim()}' 에 맞는 것이 없어요.\n다른 말로 찾아볼까요?");
        card.ShowEntry(e, book.NoteLabel, empty);
        position.Text = e is null ? "" : $"{i + 1} / {shown.Count}";
    }

    void Step(int delta)
    {
        if (shown.Count == 0) return;
        list.SelectedIndex = Math.Clamp(list.SelectedIndex + delta, 0, shown.Count - 1);
    }

    void OnSearchKey(object? sender, KeyEventArgs e)
    {
        int delta = e.KeyCode switch { Keys.Down => 1, Keys.Up => -1, Keys.PageDown => 10, Keys.PageUp => -10, _ => 0 };
        if (delta == 0 || shown.Count == 0) return;
        Step(delta);
        e.Handled = e.SuppressKeyPress = true;
    }

    public override void OnEntered() => search.Focus();
}
