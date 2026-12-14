using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using SelfStudy.Core.Hanja;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 사전 › 한자 사전 (Windows HanjaPage): 맨 위 사전 탭, 검색창(한글로 찾기) · 급수 고르기, 왼쪽 한자 목록(대표음 순서), 오른쪽 한자 카드
/// </summary>
public sealed class HanjaPage(MainActivity host) : Page(host)
{
    EditText search = null!;
    TextView count = null!;
    ListView list = null!;
    HanjaListAdapter adapter = null!;
    HanjaCardView card = null!;
    readonly List<Func<HanjaEntry, bool>?> filters = [];
    int levelIndex;

    public override string? Title => "한자 사전";

    public override View CreateView()
    {
        search = new EditText(Ctx) { Hint = "한글로 찾기", ImeOptions = ImeAction.Search | (ImeAction)ImeFlags.NoExtractUi };
        search.SetSingleLine(true);
        search.SetTextSize(Android.Util.ComplexUnitType.Px, Ui.Pt(18f));
        search.SetTextColor(AppTheme.Text);
        var box = new GradientDrawable();
        box.SetColor(AppTheme.Card);
        box.SetCornerRadius(Ui.Sf(10));
        box.SetStroke(Ui.S(2), AppTheme.Line);
        search.Background = box;
        search.SetPadding(Ui.S(12), Ui.S(6), Ui.S(12), Ui.S(6));
        search.TextChanged += (_, _) => UpdateList(keepSelection: false);
        search.EditorAction += (_, e) => { HideKeyboard(); e.Handled = true; };
        count = Text("", 14f, AppTheme.SubText, bold: true, GravityFlags.Right | GravityFlags.CenterVertical);

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(Text("찾기", 15f, AppTheme.Text, bold: true), Ui.Wrap(4));
        top.AddView(search, Ui.Lp(280, -2, 0, 6));
        top.AddView(Ui.Picker(Ctx, BuildLevels(), 0, i => { levelIndex = i; UpdateList(keepSelection: true); }), Ui.Wrap(4));
        top.AddView(count, Ui.Lp(0, -2, 1, 6));

        adapter = new HanjaListAdapter(Ctx);
        list = new ListView(Ctx) { Adapter = adapter, Divider = null, FastScrollEnabled = true };
        list.SetBackgroundColor(AppTheme.Card);
        list.ItemClick += (_, e) => { adapter.Select(e.Position); ShowSelected(); HideKeyboard(); };
        card = new HanjaCardView(Ctx);

        var body = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        body.AddView(list, Ui.Lp(0, -1, 42, 4));
        body.AddView(card, Ui.Lp(0, -1, 58));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(6), Ui.S(12), Ui.S(8));
        page.AddView(DictionaryTabs.Bar(Host, DictionaryKind.Hanja), Ui.Lp(-1, -2));
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(Text("음(가, 학), 뜻(집, 배울), 첫소리(ㄱ, ㅎ)나 한자로 찾을 수 있어요", 12f, AppTheme.SubText, gravity: GravityFlags.Left), Ui.Lp(-1, -2));
        page.AddView(body, Ui.Lp(-1, 0, 1));
        UpdateList(keepSelection: false);
        return page;
    }

    List<string> BuildLevels()
    {
        var all = Data.Hanja.Entries;
        var names = new List<string> { $"모든 급수 ({all.Count}자)" };
        filters.Add(null);
        foreach (var exam in HanjaLevel.Exams)
        {
            var limit = exam.ReadingLimit;
            int n = all.Count(e => limit.Covers(e.LevelInfo));
            if (n == 0) continue;
            names.Add($"{exam.ExamName}까지 ({n}자)");
            filters.Add(e => limit.Covers(e.LevelInfo));
        }
        return names;
    }

    void UpdateList(bool keepSelection)
    {
        var previous = adapter.Selected;
        var shown = Data.Hanja.Search(search.Text ?? "", filters[levelIndex]);
        adapter.SetItems(shown, 0);
        int index = keepSelection && previous is not null ? adapter.IndexOf(previous) : -1;
        adapter.Select(index >= 0 ? index : shown.Count > 0 ? 0 : -1);
        if (adapter.SelectedIndex >= 0) list.SetSelection(adapter.SelectedIndex);
        count.Text = $"{shown.Count}자";
        ShowSelected();
    }

    void ShowSelected()
    {
        var e = adapter.Selected;
        string empty = Data.Error ?? (Data.Hanja.Entries.Count == 0 ? "한자 사전에 한자가 없어요."
            : $"'{search.Text?.Trim()}' 에 맞는 한자가 없어요.\n다른 글자로 찾아볼까요?");
        card.ShowEntry(e, e is null ? null : Data.Hanja.RadicalReading(e), empty, e is null ? null : Data.Hanja.Examples.Of(e.Char));
    }

    void HideKeyboard()
    {
        var imm = (InputMethodManager?)Ctx.GetSystemService(Android.Content.Context.InputMethodService);
        imm?.HideSoftInputFromWindow(search.WindowToken, HideSoftInputFlags.None);
        search.ClearFocus();
    }

    public override void OnLeaving() => HideKeyboard();
}
