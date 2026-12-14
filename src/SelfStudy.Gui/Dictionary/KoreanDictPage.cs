using SelfStudy.Core.Vocab;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Vocab;

namespace SelfStudy.Gui.Dictionary;

/// <summary>
/// 사전 › 국어 사전: 단어장 낱말을 가나다 순으로, 검색창으로 찾기 (낱말 · 한자 · 뜻).
/// 왼쪽 낱말 목록, 오른쪽 단어 카드 (한자 · 훈음 · 발음 · 뜻 · 예문)
/// </summary>
public sealed class KoreanDictPage : StudyPage
{
    readonly WordDictionary dictionary;
    readonly TextBox search = new() { Font = Theme.Font(18f), Width = Ui.S(280), Anchor = AnchorStyles.Left, Margin = new Padding(Ui.S(8)) };
    readonly Label count = Ui.Label("", 14f, Theme.SubText, bold: true, ContentAlignment.MiddleRight);
    readonly ListBox list = new() { Dock = DockStyle.Fill, Font = Theme.Font(17f), IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
    readonly WordCardView card = new() { Dock = DockStyle.Fill };
    IReadOnlyList<WordEntry> shown = [];

    public override string? PageTitle => "국어 사전";

    public KoreanDictPage(AppServices services) : base(services)
    {
        dictionary = new WordDictionary(Services.Words.Words);
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, BackColor = Color.Transparent };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var label = Ui.Label("찾기", 15f, Theme.Text, bold: true);
        label.AutoSize = true;
        label.Dock = DockStyle.None;
        label.Anchor = AnchorStyles.Left;
        top.Controls.Add(label, 0, 0);
        top.Controls.Add(search, 1, 0);
        top.Controls.Add(count, 2, 0);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, BackColor = Color.Transparent };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(list, 0, 0);
        body.Controls.Add(card, 1, 0);

        var layout = Ui.Stack(0, 0, 0, 100);
        layout.Controls.Add(DictionaryTabs.Bar(this, DictionaryKind.Korean), 0, 0);
        layout.Controls.Add(top, 0, 1);
        layout.Controls.Add(Ui.Label("낱말이나 뜻풀이로 찾을 수 있어요 (예: 학교, 물건을 파는)", 12f, Theme.SubText, align: ContentAlignment.MiddleLeft), 0, 2);
        layout.Controls.Add(body, 0, 3);
        Controls.Add(layout);

        search.TextChanged += (_, _) => UpdateList();
        search.KeyDown += OnSearchKey;
        list.SelectedIndexChanged += (_, _) => ShowSelected();
        UpdateList();
    }

    void UpdateList()
    {
        shown = dictionary.Search(search.Text);
        list.BeginUpdate();
        list.Items.Clear();
        list.Items.AddRange([.. shown.Select(w => (object)w.Word)]);
        list.EndUpdate();
        count.Text = $"{shown.Count}개";
        if (shown.Count > 0) list.SelectedIndex = 0;
        ShowSelected();
    }

    void ShowSelected()
    {
        var w = list.SelectedIndex >= 0 && list.SelectedIndex < shown.Count ? shown[list.SelectedIndex] : null;
        string empty = Services.WordsError
            ?? (dictionary.Entries.Count == 0 ? "단어장에 낱말이 없어요." : $"'{search.Text.Trim()}' 에 맞는 낱말이 없어요.\n다른 말로 찾아볼까요?");
        card.Hanja = Services.Hanja;
        card.ShowWord(w, WordMark.None, empty);
    }

    void OnSearchKey(object? sender, KeyEventArgs e)
    {
        int delta = e.KeyCode switch { Keys.Down => 1, Keys.Up => -1, Keys.PageDown => 10, Keys.PageUp => -10, _ => 0 };
        if (delta == 0 || shown.Count == 0) return;
        list.SelectedIndex = Math.Clamp(list.SelectedIndex + delta, 0, shown.Count - 1);
        e.Handled = e.SuppressKeyPress = true;
    }

    public override void OnEntered() => search.Focus();
}
