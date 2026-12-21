using Android.Content;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using SelfStudy.Core.Classics;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 사전 › 천자문 · 명심보감 · 사자성어 (Windows PhraseDictPage): 묶음 고르기 + 검색창 (독음 · 한자 · 초성 · 뜻),
/// 왼쪽 목록, 오른쪽 카드, 아래 ◀ 이전 · 다음 ▶
/// </summary>
public sealed class PhraseDictPage(MainActivity host, PhraseBookKind kind) : Page(host)
{
    PhraseBook book = null!;
    string? loadError;
    List<string> groups = [];
    int groupIndex;
    EditText search = null!;
    TextView count = null!, position = null!;
    ListView list = null!;
    PhraseListAdapter adapter = null!;
    PhraseCardView card = null!;

    public override string? Title => PhraseBook.DefaultTitle(kind);

    public override View CreateView()
    {
        (book, loadError) = Data.Phrases(kind);
        groups = book.Items.Select(e => e.Group).Where(g => g.Length > 0).Distinct().ToList();
        var groupNames = new List<string> { "전체" };
        groupNames.AddRange(groups);

        search = new EditText(Ctx) { Hint = "찾기", ImeOptions = ImeAction.Search | (ImeAction)ImeFlags.NoExtractUi };
        search.SetSingleLine(true);
        search.SetTextSize(Android.Util.ComplexUnitType.Px, Ui.Pt(18f));
        search.SetTextColor(AppTheme.Text);
        var box = new GradientDrawable();
        box.SetColor(AppTheme.Card);
        box.SetCornerRadius(Ui.Sf(10));
        box.SetStroke(Ui.S(2), AppTheme.Line);
        search.Background = box;
        search.SetPadding(Ui.S(12), Ui.S(6), Ui.S(12), Ui.S(6));
        search.TextChanged += (_, _) => UpdateList();
        search.EditorAction += (_, e) => { HideKeyboard(); e.Handled = true; };
        count = Text("", 14f, AppTheme.SubText, bold: true, GravityFlags.Right | GravityFlags.CenterVertical);

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(Ui.Picker(Ctx, groupNames, 0, i => { groupIndex = i; UpdateList(); }), Ui.Wrap(4));
        top.AddView(Text("찾기", 15f, AppTheme.Text, bold: true), Ui.Wrap(4));
        top.AddView(search, Ui.Lp(240, -2, 0, 6));
        top.AddView(count, Ui.Lp(0, -2, 1, 6));

        adapter = new PhraseListAdapter(Ctx, kind, book);
        list = new ListView(Ctx) { Adapter = adapter, FastScrollEnabled = true };
        list.SetBackgroundColor(AppTheme.Card);
        list.ItemClick += (_, e) => { adapter.Select(e.Position); ShowSelected(); HideKeyboard(); };
        card = new PhraseCardView(Ctx) { Hanja = Data.Hanja };
        var body = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        body.AddView(list, Ui.Lp(0, -1, 32, 4));
        body.AddView(card, Ui.Lp(0, -1, 68));

        position = Text("", 15f, AppTheme.SubText, bold: true);
        var bottom = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        bottom.SetGravity(GravityFlags.Center);
        bottom.AddView(Button("◀ 이전", AppTheme.PrevButton, 15f, () => Step(-1)), Ui.Wrap(4));
        bottom.AddView(position, Ui.Lp(140, -2, 0, 4));
        bottom.AddView(Button("다음 ▶", AppTheme.NextButton, 15f, () => Step(1)), Ui.Wrap(4));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(6), Ui.S(12), Ui.S(8));
        page.AddView(DictionaryTabs.Bar(Host, DictionaryTabs.KindOf(kind)), Ui.Lp(-1, -2));
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(Text(Hint(kind), 12f, AppTheme.SubText, gravity: GravityFlags.Left), Ui.Lp(-1, -2));
        page.AddView(body, Ui.Lp(-1, 0, 1));
        page.AddView(bottom, Ui.Lp(-1, -2));
        UpdateList();
        return page;
    }

    static string Hint(PhraseBookKind kind) => kind switch
    {
        PhraseBookKind.Cheonjamun => "천자문은 서로 다른 한자 1000자로 지은 글이에요. 소리 · 한자 · 뜻으로 찾을 수 있어요 (예: 천지, 하늘)",
        PhraseBookKind.Myeongsim => "명심보감은 마음을 밝히는 좋은 말을 모은 책이에요. 소리나 뜻으로 찾을 수 있어요 (예: 효, 친구)",
        _ => "네 글자로 된 옛말이에요. 소리 · 초성 · 뜻으로 찾을 수 있어요 (예: 일석, ㅇㅅㅇㅈ, 친구)",
    };

    void UpdateList()
    {
        IEnumerable<PhraseEntry> found = book.Search(search.Text);
        if (groupIndex > 0) found = found.Where(e => e.Group == groups[groupIndex - 1]);
        var shown = found.ToList();
        adapter.SetItems(shown);
        adapter.Select(shown.Count > 0 ? 0 : -1);
        list.SetSelection(0);
        count.Text = $"{shown.Count}개";
        ShowSelected();
    }

    void ShowSelected()
    {
        string empty = loadError ?? (book.Items.Count == 0 ? $"{book.Title}에 넣은 내용이 없어요." : $"'{search.Text?.Trim()}' 에 맞는 것이 없어요.\n다른 말로 찾아볼까요?");
        card.ShowEntry(adapter.Selected, book.NoteLabel, empty);
        position.Text = adapter.Selected is null ? "" : $"{adapter.SelectedIndex + 1} / {adapter.Count}";
    }

    void Step(int delta)
    {
        if (adapter.Count == 0) return;
        int i = Math.Clamp(adapter.SelectedIndex + delta, 0, adapter.Count - 1);
        adapter.Select(i);
        list.SmoothScrollToPosition(i);
        ShowSelected();
    }

    void HideKeyboard()
    {
        var imm = (InputMethodManager?)Ctx.GetSystemService(Context.InputMethodService);
        imm?.HideSoftInputFromWindow(search.WindowToken, HideSoftInputFlags.None);
        search.ClearFocus();
    }

    public override void OnLeaving() => HideKeyboard();

    /// <summary>목록 (고른 줄은 노란 바탕): 천자문 = 번호. 독음, 사자성어 = 독음 + 한자, 명심보감 = 독음</summary>
    sealed class PhraseListAdapter(Context c, PhraseBookKind kind, PhraseBook book) : BaseAdapter<PhraseEntry>
    {
        IReadOnlyList<PhraseEntry> items = [];
        readonly Dictionary<PhraseEntry, int> bookIndex = book.Items.Select((e, i) => (e, i))
            .ToDictionary(x => x.e, x => x.i, ReferenceEqualityComparer.Instance as IEqualityComparer<PhraseEntry>);
        int selected = -1;

        public PhraseEntry? Selected => selected >= 0 && selected < items.Count ? items[selected] : null;
        public int SelectedIndex => selected;

        public void SetItems(IReadOnlyList<PhraseEntry> entries) { items = entries; selected = -1; NotifyDataSetChanged(); }
        public void Select(int i) { selected = i; NotifyDataSetChanged(); }

        public override PhraseEntry this[int position] => items[position];
        public override int Count => items.Count;
        public override long GetItemId(int position) => position;

        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var t = convertView as TextView ?? Ui.Text(c, "", 16f, AppTheme.Text, gravity: GravityFlags.Left | GravityFlags.CenterVertical)
                .Also(v => { v.SetPadding(Ui.S(12), 0, Ui.S(8), 0); v.LayoutParameters = new AbsListView.LayoutParams(-1, Ui.S(44)); v.SetSingleLine(true); v.Ellipsize = Android.Text.TextUtils.TruncateAt.End; });
            var e = items[position];
            t.Text = kind switch
            {
                PhraseBookKind.Cheonjamun => $"{bookIndex.GetValueOrDefault(e) + 1}. {e.Reading}",
                PhraseBookKind.Idioms => $"{e.Reading}  {e.Hanja}",
                _ => e.Reading,
            };
            t.SetBackgroundColor(position == selected ? AppTheme.Highlight : AppTheme.Card);
            return t;
        }
    }
}
