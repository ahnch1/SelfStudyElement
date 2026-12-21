using Android.Views;
using Android.Widget;
using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 한자 공부 (급수 단위, Windows HanjaLevelPage): 급수를 고르면 그 급수에서 새로 배우는 한자만 칸으로.
/// 칸을 누르면 오른쪽에 한자 카드, ◀ 이전 글자 · 다음 글자 ▶. 마지막으로 본 급수는 기억
/// </summary>
public sealed class HanjaLevelPage(MainActivity host) : Page(host)
{
    List<HanjaStage> levels = [];
    readonly List<string> names = [];
    int levelIndex;
    GridView grid = null!;
    HanjaGridAdapter adapter = null!;
    HanjaCardView card = null!;
    RoundButton levelButton = null!, prevLevel = null!, nextLevel = null!;
    TextView position = null!;

    public override bool Decorated => true;
    public override string? Title => "한자 공부";

    public override View CreateView()
    {
        var (cheonjamun, cheonjamunError) = Data.Phrases(PhraseBookKind.Cheonjamun);
        levels = HanjaStage.Build(Data.Hanja, cheonjamunError is null ? cheonjamun : null);
        names.AddRange(levels.Select(s => s.ListName));
        levelIndex = Math.Max(0, levels.FindIndex(l => l.Code == Data.Records.Data.LastHanjaLevel));

        levelButton = Button("", AppTheme.BackButton, 16f, PickLevel);
        prevLevel = Button("◀", AppTheme.PrevButton, 15f, () => SetLevel(levelIndex - 1));
        nextLevel = Button("▶", AppTheme.NextButton, 15f, () => SetLevel(levelIndex + 1));
        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(HomeButton(13f), Ui.Wrap(4));
        top.AddView(Text("단계별 한자", 20f, AppTheme.Text, bold: true), Ui.Wrap(8));
        top.AddView(prevLevel, Ui.Wrap(4));
        top.AddView(levelButton, Ui.Wrap(4));
        top.AddView(nextLevel, Ui.Wrap(4));
        top.AddView(Button("퀴즈 풀기", AppTheme.ContinueButton, 13f, StartQuiz), Ui.Wrap(8));
        top.AddView(Button("사자성어 퀴즈", AppTheme.SettingsButton, 13f, StartIdiomQuiz), Ui.Wrap(8));

        adapter = new HanjaGridAdapter(Ctx);
        grid = new GridView(Ctx) { Adapter = adapter, StretchMode = StretchMode.StretchSpacingUniform };
        grid.SetColumnWidth(HanjaGridAdapter.CellPx);
        grid.SetNumColumns(-1); // AUTO_FIT
        grid.SetBackgroundColor(AppTheme.Card);
        grid.ItemClick += (_, e) => Select(e.Position);
        card = new HanjaCardView(Ctx);
        var body = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        body.AddView(grid, Ui.Lp(0, -1, 50, 4));
        body.AddView(card, Ui.Lp(0, -1, 50));

        position = Text("", 15f, AppTheme.SubText, bold: true);
        var bottom = Ui.Row(Ctx,
            Button("◀ 이전 글자", AppTheme.PrevButton, 16f, () => Select(adapter.SelectedIndex - 1)),
            position,
            Button("다음 글자 ▶", AppTheme.NextButton, 16f, () => Select(adapter.SelectedIndex + 1)));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(6), Ui.S(12), Ui.S(6));
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(Text("급수 단계는 그 급수에서 새로 배우는 한자, 천자문 단계는 천자문 1000자를 차례대로 보여 줘요. 칸을 누르면 뜻과 소리를 볼 수 있어요.", 12f, AppTheme.SubText, gravity: GravityFlags.Left), Ui.Lp(-1, -2));
        page.AddView(body, Ui.Lp(-1, 0, 1));
        page.AddView(bottom, Ui.Lp(-1, -2));
        SetLevel(levelIndex);
        return page;
    }

    /// <summary>퀴즈 방식 고르기: ① 한자 → 대표음 또는 뜻 ② 뜻 · 대표음 → 한자 ③ 섞어서 (모두 사지선다)</summary>
    void StartQuiz()
    {
        if (levels.Count == 0) return;
        var level = levels[levelIndex];
        Dialogs.Ask(Ctx, "한자 퀴즈", $"{level.Name} 한자로 어떤 퀴즈를 풀어 볼까요?\n(보기 4개 중에서 골라요)", choice =>
        {
            HanjaQuizMode? mode = choice switch
            {
                0 => HanjaQuizMode.HanjaToSoundOrMeaning,
                1 => HanjaQuizMode.ReadingToHanja,
                2 => HanjaQuizMode.Mixed,
                _ => null,
            };
            if (mode is { } m) Navigator.Show(new HanjaQuizPage(Host, level, m));
        }, ("한자 보고 뜻 · 음 고르기", AppTheme.StartButton), ("뜻 · 음 보고 한자 고르기", AppTheme.ContinueButton), ("섞어서", AppTheme.SettingsButton));
    }

    /// <summary>사자성어 퀴즈 방식 고르기: 한자 + 한글 → 뜻 · 한자 → 뜻 · 뜻 → 사자성어 · 섞어서</summary>
    void StartIdiomQuiz() => Dialogs.Ask(Ctx, "사자성어 퀴즈", "어떤 퀴즈를 풀어 볼까요?\n(보기 4개 중에서 골라요)",
        choice => { if (choice >= 0) Navigator.Show(new IdiomQuizPage(Host, IdiomQuiz.Modes[choice])); },
        ("한자 · 한글 보고 뜻", AppTheme.StartButton), ("한자만 보고 뜻", AppTheme.ContinueButton), ("뜻 보고 사자성어", AppTheme.TodayButton), ("섞어서", AppTheme.SettingsButton));

    void PickLevel()
    {
        var list = new ListView(Ctx) { Adapter = new ArrayAdapter<string>(Ctx, Android.Resource.Layout.SimpleListItem1, names.ToArray()) };
        Android.App.Dialog? d = null;
        list.ItemClick += (_, e) => { d?.Dismiss(); SetLevel(e.Position); };
        d = Dialogs.Show(Ctx, list, widthPx: Ui.S(420));
    }

    void SetLevel(int index)
    {
        if (levels.Count == 0) { ShowSelected(); return; }
        levelIndex = Math.Clamp(index, 0, levels.Count - 1);
        var level = levels[levelIndex];
        levelButton.Text = names[levelIndex] + "  ▾";
        prevLevel.Enabled = levelIndex > 0;
        nextLevel.Enabled = levelIndex < levels.Count - 1;
        adapter.SetItems(level.Entries);
        Select(0);
        if (Data.Records.Data.LastHanjaLevel != level.Code)
        {
            Data.Records.Data.LastHanjaLevel = level.Code;
            Data.SaveRecords();
        }
    }

    void Select(int index)
    {
        adapter.Select(index);
        if (adapter.SelectedIndex >= 0) grid.SmoothScrollToPosition(adapter.SelectedIndex);
        ShowSelected();
    }

    void ShowSelected()
    {
        var e = adapter.Selected;
        card.ShowEntry(e, e is null ? null : Data.Hanja.RadicalReading(e), Data.Error ?? "한자 사전에 한자가 없어요.", e is null ? null : Data.Hanja.Examples.Of(e.Char));
        position.Text = e is null ? "" : $"{adapter.SelectedIndex + 1} / {adapter.Count}";
    }
}
