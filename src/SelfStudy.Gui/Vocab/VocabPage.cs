using SelfStudy.Core.Vocab;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Vocab;

/// <summary>국어 단어장: 카드 넘기기, 순서대로/무작위, 학년·모르는 낱말 골라 보기, 외웠어요/모르겠어요, 퀴즈 · 초성 퀴즈</summary>
public sealed class VocabPage : StudyPage
{
    readonly WordDeck deck;
    readonly WordCardView card = new() { Dock = DockStyle.Fill };
    readonly ComboBox filter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(15f), Width = Ui.S(300), Anchor = AnchorStyles.Left };
    readonly Button orderButton;
    readonly Button quizButton, initialsButton;
    readonly Label position = Ui.Label("", 16f, Theme.SubText, bold: true, ContentAlignment.MiddleRight);
    readonly List<Func<WordEntry, bool>> filters = [];

    public override string? PageTitle => "국어 단어장";
    public override BgmTrack Music => BgmTrack.Progress;

    public VocabPage(AppServices services) : base(services)
    {
        deck = new WordDeck(services.Rng);
        orderButton = Ui.Button("순서대로", Theme.Purple, 14f, (_, _) => Rebuild(!deck.Shuffled));
        quizButton = Ui.Button("퀴즈 풀기", Theme.Green, 16f, (_, _) => StartQuiz());
        initialsButton = Ui.Button("초성 퀴즈", Theme.Orange, 16f, (_, _) => Navigator.Show(new VocabQuizPage(Services, deck.Cards.ToList(), initials: true)));

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 6 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.Controls.Add(Ui.Button("◀ 처음으로", Theme.Gray, 13f, (_, _) => Navigator.GoHome()), 0, 0);
        top.Controls.Add(filter, 1, 0);
        top.Controls.Add(orderButton, 2, 0);
        top.Controls.Add(position, 3, 0);
        top.Controls.Add(quizButton, 4, 0);
        top.Controls.Add(initialsButton, 5, 0);

        var nav = Ui.CenteredRow(
            Ui.Button("◀ 이전", Theme.Blue, 20f, (_, _) => Flip(-1)),
            Ui.Button("외웠어요 ★", Theme.Green, 16f, (_, _) => Mark(WordMark.Known)),
            Ui.Button("모르겠어요 ?", Theme.Orange, 16f, (_, _) => Mark(WordMark.Unknown)),
            Ui.Button("다음 ▶", Theme.Blue, 20f, (_, _) => Flip(1)));

        var layout = Ui.Stack(0, 100, 0);
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(card, 0, 1);
        layout.Controls.Add(nav, 0, 2);
        Controls.Add(layout);

        BuildFilters();
        filter.SelectedIndexChanged += (_, _) => Rebuild(deck.Shuffled);
        Rebuild(false);
        deck.JumpRandom(); // 처음 열면 무작위 낱말부터 (순서대로 넘기기는 그대로)
        ShowCurrent();
    }

    void BuildFilters()
    {
        filter.Items.Add("모든 낱말");
        filters.Add(_ => true);
        foreach (int grade in Services.Words.Grades)
        {
            filter.Items.Add($"{grade}학년 낱말");
            filters.Add(w => w.Grade == grade);
        }
        filter.Items.Add("모르는 낱말만");
        filters.Add(w => Services.Records.Data.MarkOf(w.Word) == WordMark.Unknown);
        foreach (string source in Services.Words.Sources)
        {
            filter.Items.Add(source);
            filters.Add(w => w.Source == source);
        }
        filter.SelectedIndex = 0;
    }

    IEnumerable<WordEntry> Filtered => Services.Words.Words.Where(filters[Math.Max(0, filter.SelectedIndex)]);

    void Rebuild(bool shuffle)
    {
        deck.Reset(Filtered, shuffle);
        orderButton.Text = deck.Shuffled ? "무작위로" : "순서대로";
        ShowCurrent();
    }

    void Flip(int delta)
    {
        if (delta > 0) deck.Next(); else deck.Previous();
        ShowCurrent();
    }

    void Mark(WordMark mark)
    {
        if (deck.Current is not { } w) return;
        var data = Services.Records.Data;
        data.SetMark(w.Word, data.MarkOf(w.Word) == mark ? WordMark.None : mark);
        Services.SaveRecords();
        ShowCurrent();
    }

    void ShowCurrent()
    {
        var w = deck.Current;
        string empty = Services.WordsError ?? (Services.Words.Words.Count == 0
            ? "단어장에 낱말이 없어요.\nreference\\kice_dict.json 에 낱말을 넣어 주세요."
            : "보여 줄 낱말이 없어요.\n다른 낱말 묶음을 골라 볼까요?");
        card.Hanja = Services.Hanja;
        card.ShowWord(w, w is null ? WordMark.None : Services.Records.Data.MarkOf(w.Word), empty);
        position.Text = deck.Count == 0 ? "" : $"{deck.Index + 1} / {deck.Count}";
        quizButton.Enabled = deck.Cards.Any(x => x.Quizzable) && Services.Words.Words.Select(x => x.Word).Distinct().Count() >= 2;
        initialsButton.Enabled = deck.Cards.Any(WordQuiz.InitialsQuizzable) && Services.Words.Words.Count(WordQuiz.InitialsQuizzable) >= 2;
    }

    /// <summary>퀴즈 방식 고르기: 낱말 → 뜻 · 뜻 → 낱말 · 섞어서 (모두 보기 4개)</summary>
    void StartQuiz()
    {
        int choice = ChoiceForm.Ask(FindForm(), "낱말 퀴즈", "어떤 퀴즈를 풀어 볼까요?\n(보기 4개 중에서 골라요)",
            ("낱말 보고 뜻 고르기", Theme.StartButton), ("뜻 보고 낱말 고르기", Theme.ContinueButton), ("섞어서", Theme.SettingsButton));
        WordQuizMode? mode = choice switch { 0 => WordQuizMode.WordToMeaning, 1 => WordQuizMode.MeaningToWord, 2 => WordQuizMode.Mixed, _ => null };
        if (mode is not { } m) return;
        var cards = deck.Cards.ToList();
        if (!cards.Any(w => WordQuiz.Quizzable(w, m)))
        {
            ChoiceForm.Ask(FindForm(), "낱말 퀴즈", "지금 고른 낱말에는 이 퀴즈로 낼 뜻이 없어요.\n다른 방식을 골라 볼까요?", ("확인", Theme.StartButton));
            return;
        }
        Navigator.Show(new VocabQuizPage(Services, cards, mode: m));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Left: Flip(-1); return true;
            case Keys.Right: Flip(1); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
