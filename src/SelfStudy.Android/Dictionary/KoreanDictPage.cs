using Android.Content;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using SelfStudy.Core.Vocab;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 사전 › 국어 사전 (Windows KoreanDictPage): 단어장 낱말을 가나다 순으로, 검색창으로 찾기 (낱말 · 한자 · 뜻).
/// 왼쪽 낱말 목록, 오른쪽 단어 카드
/// </summary>
public sealed class KoreanDictPage(MainActivity host) : Page(host)
{
    WordDictionary dictionary = null!;
    EditText search = null!;
    TextView count = null!;
    ListView list = null!;
    WordListAdapter adapter = null!;
    WordCardView card = null!;

    public override string? Title => "국어 사전";

    public override View CreateView()
    {
        dictionary = new WordDictionary(Data.Words.Words);
        search = new EditText(Ctx) { Hint = "낱말 찾기", ImeOptions = ImeAction.Search | (ImeAction)ImeFlags.NoExtractUi };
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
        top.AddView(Text("찾기", 15f, AppTheme.Text, bold: true), Ui.Wrap(4));
        top.AddView(search, Ui.Lp(280, -2, 0, 6));
        top.AddView(count, Ui.Lp(0, -2, 1, 6));

        adapter = new WordListAdapter(Ctx);
        list = new ListView(Ctx) { Adapter = adapter, FastScrollEnabled = true };
        list.SetBackgroundColor(AppTheme.Card);
        list.ItemClick += (_, e) => { adapter.Select(e.Position); ShowSelected(); HideKeyboard(); };
        card = new WordCardView(Ctx);
        var body = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        body.AddView(list, Ui.Lp(0, -1, 32, 4));
        body.AddView(card, Ui.Lp(0, -1, 68));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(6), Ui.S(12), Ui.S(8));
        page.AddView(DictionaryTabs.Bar(Host, DictionaryKind.Korean), Ui.Lp(-1, -2));
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(Text("낱말이나 뜻풀이로 찾을 수 있어요 (예: 학교, 물건을 파는)", 12f, AppTheme.SubText, gravity: GravityFlags.Left), Ui.Lp(-1, -2));
        page.AddView(body, Ui.Lp(-1, 0, 1));
        UpdateList();
        return page;
    }

    void UpdateList()
    {
        var shown = dictionary.Search(search.Text);
        adapter.SetItems(shown);
        adapter.Select(shown.Count > 0 ? 0 : -1);
        list.SetSelection(0);
        count.Text = $"{shown.Count}개";
        ShowSelected();
    }

    void ShowSelected()
    {
        string empty = Data.Error ?? (dictionary.Entries.Count == 0 ? "단어장에 낱말이 없어요." : $"'{search.Text?.Trim()}' 에 맞는 낱말이 없어요.\n다른 말로 찾아볼까요?");
        card.Hanja = Data.Hanja;
        card.ShowWord(adapter.Selected, WordMark.None, empty);
    }

    void HideKeyboard()
    {
        var imm = (InputMethodManager?)Ctx.GetSystemService(Context.InputMethodService);
        imm?.HideSoftInputFromWindow(search.WindowToken, HideSoftInputFlags.None);
        search.ClearFocus();
    }

    public override void OnLeaving() => HideKeyboard();

    /// <summary>낱말 목록 (고른 줄은 노란 바탕)</summary>
    sealed class WordListAdapter(Context c) : BaseAdapter<WordEntry>
    {
        IReadOnlyList<WordEntry> items = [];
        int selected = -1;

        public WordEntry? Selected => selected >= 0 && selected < items.Count ? items[selected] : null;

        public void SetItems(IReadOnlyList<WordEntry> words) { items = words; selected = -1; NotifyDataSetChanged(); }
        public void Select(int i) { selected = i; NotifyDataSetChanged(); }

        public override WordEntry this[int position] => items[position];
        public override int Count => items.Count;
        public override long GetItemId(int position) => position;

        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var t = convertView as TextView ?? Ui.Text(c, "", 17f, AppTheme.Text, gravity: GravityFlags.Left | GravityFlags.CenterVertical)
                .Also(v => { v.SetPadding(Ui.S(12), 0, Ui.S(8), 0); v.LayoutParameters = new AbsListView.LayoutParams(-1, Ui.S(44)); v.SetSingleLine(true); });
            t.Text = items[position].Word;
            t.SetBackgroundColor(position == selected ? AppTheme.Highlight : AppTheme.Card);
            return t;
        }
    }
}
