using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Dictionary;

namespace SelfStudy.Gui.Hanja;

/// <summary>
/// 한자 공부 (단계 단위): 급수 단계 = 그 급수에서 새로 배우는 한자 (8급 50자, 7급Ⅱ 50자 …), 그 뒤에 천자문 단계 (1000자 한 번에).
/// 칸을 누르면 오른쪽에 한자 카드, ◀ 이전 글자 · 다음 글자 ▶ 로 차례로. 마지막으로 본 단계는 기억.
/// 퀴즈 풀기 = 그 단계 한자 퀴즈, 사자성어 퀴즈 = 사자성어 전체에서
/// </summary>
public sealed class HanjaLevelPage : StudyPage
{
    readonly List<HanjaStage> levels;
    readonly ComboBox levelBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(16f), Width = Ui.S(230), Anchor = AnchorStyles.Left, Margin = new Padding(Ui.S(6)) };
    readonly HanjaGridView grid = new() { Dock = DockStyle.Fill };
    readonly HanjaCardView card = new() { Dock = DockStyle.Fill };
    readonly Label position = Ui.Label("", 15f, Theme.SubText, bold: true);
    readonly RoundButton prevLevel, nextLevel;

    public override string? PageTitle => "한자 공부";

    public HanjaLevelPage(AppServices services) : base(services)
    {
        Decorated = true;
        prevLevel = Ui.Button("◀", Theme.PrevButton, 15f, (_, _) => MoveLevel(-1));
        nextLevel = Ui.Button("▶", Theme.NextButton, 15f, (_, _) => MoveLevel(1));
        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        top.Controls.Add(Ui.Button("◀ 처음으로", Theme.Gray, 13f, (_, _) => Navigator.GoHome()));
        var title = Ui.Label("단계별 한자", 20f, Theme.Text, bold: true);
        title.AutoSize = true;
        title.Dock = DockStyle.None;
        title.Margin = new Padding(Ui.S(12), Ui.S(10), Ui.S(4), 0);
        top.Controls.AddRange([title, prevLevel, levelBox, nextLevel]);
        top.Controls.Add(Ui.Button("퀴즈 풀기", Theme.Green, 13f, (_, _) => StartQuiz()));
        top.Controls.Add(Ui.Button("사자성어 퀴즈", Theme.SettingsButton, 13f, (_, _) => StartIdiomQuiz()));

        var bottom = Ui.CenteredRow(
            Ui.Button("◀ 이전 글자", Theme.PrevButton, 16f, (_, _) => grid.SelectAt(grid.SelectedIndex - 1)),
            position,
            Ui.Button("다음 글자 ▶", Theme.NextButton, 16f, (_, _) => grid.SelectAt(grid.SelectedIndex + 1)));
        position.AutoSize = true;
        position.Dock = DockStyle.None;
        position.Anchor = AnchorStyles.None;
        position.Margin = new Padding(Ui.S(16), 0, Ui.S(16), 0);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, BackColor = Color.Transparent };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(grid, 0, 0);
        body.Controls.Add(card, 1, 0);

        var layout = Ui.Stack(0, 0, 100, 0);
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(Ui.Label("급수 단계는 그 급수에서 새로 배우는 한자, 천자문 단계는 천자문 1000자를 차례대로 보여 줘요. 칸을 누르면 뜻과 소리를 볼 수 있어요.", 12f, Theme.SubText, align: ContentAlignment.MiddleLeft), 0, 1);
        layout.Controls.Add(body, 0, 2);
        layout.Controls.Add(bottom, 0, 3);
        Controls.Add(layout);

        var (cheonjamun, cheonjamunError) = Services.Phrases(PhraseBookKind.Cheonjamun);
        levels = HanjaStage.Build(Services.Hanja, cheonjamunError is null ? cheonjamun : null);
        foreach (var stage in levels) levelBox.Items.Add(stage.ListName);
        grid.SelectedChanged += ShowSelected;
        levelBox.SelectedIndexChanged += (_, _) => ShowLevel();
        int saved = levels.FindIndex(l => l.Code == Services.Records.Data.LastHanjaLevel);
        if (levels.Count > 0) levelBox.SelectedIndex = Math.Max(0, saved);
        else ShowSelected();
    }

    /// <summary>퀴즈 방식 고르기: ① 한자 → 대표음 또는 뜻 ② 뜻 · 대표음 → 한자 ③ 섞어서 (모두 사지선다)</summary>
    void StartQuiz()
    {
        if (levelBox.SelectedIndex < 0) return;
        var level = levels[levelBox.SelectedIndex];
        int choice = ChoiceForm.Ask(FindForm(), "한자 퀴즈", $"{level.Name} 한자로 어떤 퀴즈를 풀어 볼까요?\n(보기 4개 중에서 골라요)",
            ("한자 보고 뜻 · 음 고르기", Theme.StartButton), ("뜻 · 음 보고 한자 고르기", Theme.ContinueButton), ("섞어서", Theme.SettingsButton));
        HanjaQuizMode? mode = choice switch
        {
            0 => HanjaQuizMode.HanjaToSoundOrMeaning,
            1 => HanjaQuizMode.ReadingToHanja,
            2 => HanjaQuizMode.Mixed,
            _ => null,
        };
        if (mode is { } m) Navigator.Show(new HanjaQuizPage(Services, level, m));
    }

    /// <summary>사자성어 퀴즈 방식 고르기: 한자 + 한글 → 뜻 · 한자 → 뜻 · 뜻 → 사자성어 · 섞어서</summary>
    void StartIdiomQuiz()
    {
        int choice = ChoiceForm.Ask(FindForm(), "사자성어 퀴즈", "어떤 퀴즈를 풀어 볼까요?\n(보기 4개 중에서 골라요)",
            ("한자 · 한글 보고 뜻", Theme.StartButton), ("한자만 보고 뜻", Theme.ContinueButton), ("뜻 보고 사자성어", Theme.TodayButton), ("섞어서", Theme.SettingsButton));
        if (choice >= 0) Navigator.Show(new IdiomQuizPage(Services, IdiomQuiz.Modes[choice]));
    }

    void MoveLevel(int delta)
    {
        int i = levelBox.SelectedIndex + delta;
        if (i >= 0 && i < levels.Count) levelBox.SelectedIndex = i;
    }

    void ShowLevel()
    {
        int i = levelBox.SelectedIndex;
        if (i < 0) return;
        var level = levels[i];
        prevLevel.Enabled = i > 0;
        nextLevel.Enabled = i < levels.Count - 1;
        grid.SetItems(level.Entries);
        grid.SelectAt(0);
        if (Services.Records.Data.LastHanjaLevel != level.Code)
        {
            Services.Records.Data.LastHanjaLevel = level.Code;
            Services.SaveRecords();
        }
    }

    void ShowSelected()
    {
        var e = grid.Selected;
        string empty = Services.HanjaError ?? "한자 사전에 한자가 없어요.\nreference\\hanja.json 을 넣어 주세요.";
        card.ShowEntry(e, e is null ? null : Services.Hanja.RadicalReading(e), empty, e is null ? null : Services.Hanja.Examples.Of(e.Char));
        int count = levelBox.SelectedIndex >= 0 ? levels[levelBox.SelectedIndex].Entries.Count : 0;
        position.Text = e is null ? "" : $"{grid.SelectedIndex + 1} / {count}";
    }

    public override void OnEntered() => grid.Focus();
}
