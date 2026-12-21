using Android.Views;
using Android.Widget;
using SelfStudy.Core.Vocab;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>국어 단어장 (Windows VocabPage): 카드 넘기기(밀기 · 버튼), 순서대로/무작위, 학년·모르는 낱말 골라 보기, 외웠어요/모르겠어요, 퀴즈</summary>
public sealed class VocabPage(MainActivity host) : Page(host)
{
    WordDeck deck = null!;
    WordCardView card = null!;
    RoundButton orderButton = null!, quizButton = null!, initialsButton = null!;
    TextView position = null!;
    readonly List<Func<WordEntry, bool>> filters = [];
    int filterIndex;

    public override string? Title => "국어 단어장";
    public override BgmTrack Music => BgmTrack.Progress;

    public override View CreateView()
    {
        deck = new WordDeck(Data.Rng);
        var names = BuildFilters();
        orderButton = Button("순서대로", AppTheme.TodayButton, 14f, () => Rebuild(!deck.Shuffled));
        quizButton = Button("퀴즈 풀기", AppTheme.ContinueButton, 16f, StartQuiz);
        initialsButton = Button("초성 퀴즈", AppTheme.StartButton, 16f, () => Navigator.Show(new VocabQuizPage(Host, deck.Cards.ToList(), initials: true)));
        position = Text("", 16f, AppTheme.SubText, bold: true, GravityFlags.Right | GravityFlags.CenterVertical);

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(HomeButton(13f), Ui.Wrap(6));
        top.AddView(Ui.Picker(Ctx, names, 0, i => { filterIndex = i; Rebuild(deck.Shuffled); }), Ui.Wrap(6));
        top.AddView(orderButton, Ui.Wrap(6));
        top.AddView(position, Ui.Lp(0, -2, 1, 6));
        top.AddView(quizButton, Ui.Wrap(6));
        top.AddView(initialsButton, Ui.Wrap(6));

        card = new WordCardView(Ctx);
        var swipe = new GestureDetector(Ctx, new SwipeListener(Flip));
        card.Touch += (_, e) => { if (!card.HandlePanelTouch(e.Event!)) swipe.OnTouchEvent(e.Event!); e.Handled = true; };

        var nav = Ui.Row(Ctx,
            Button("◀ 이전", AppTheme.BlueButton, 20f, () => Flip(-1)),
            Button("외웠어요 ★", AppTheme.ContinueButton, 16f, () => Mark(WordMark.Known)),
            Button("모르겠어요 ?", AppTheme.StartButton, 16f, () => Mark(WordMark.Unknown)),
            Button("다음 ▶", AppTheme.BlueButton, 20f, () => Flip(1)));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), Ui.S(8));
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(card, Ui.Lp(-1, 0, 1));
        page.AddView(nav, Ui.Lp(-1, -2));
        Rebuild(false);
        deck.JumpRandom(); // 처음 열면 무작위 낱말부터 (순서대로 넘기기는 그대로)
        ShowCurrent();
        return page;
    }

    /// <summary>퀴즈 방식 고르기: 낱말 → 뜻 · 뜻 → 낱말 · 섞어서 (모두 보기 4개)</summary>
    void StartQuiz() => Dialogs.Ask(Ctx, "낱말 퀴즈", "어떤 퀴즈를 풀어 볼까요?\n(보기 4개 중에서 골라요)", choice =>
    {
        WordQuizMode? mode = choice switch { 0 => WordQuizMode.WordToMeaning, 1 => WordQuizMode.MeaningToWord, 2 => WordQuizMode.Mixed, _ => null };
        if (mode is not { } m) return;
        var cards = deck.Cards.ToList();
        if (!cards.Any(w => WordQuiz.Quizzable(w, m))) { Dialogs.Alert(Ctx, "낱말 퀴즈", "지금 고른 낱말에는 이 퀴즈로 낼 뜻이 없어요.\n다른 방식을 골라 볼까요?"); return; }
        Navigator.Show(new VocabQuizPage(Host, cards, mode: m));
    }, ("낱말 보고 뜻 고르기", AppTheme.StartButton), ("뜻 보고 낱말 고르기", AppTheme.ContinueButton), ("섞어서", AppTheme.SettingsButton));

    List<string> BuildFilters()
    {
        var names = new List<string> { "모든 낱말" };
        filters.Add(_ => true);
        foreach (int grade in Data.Words.Grades)
        {
            names.Add($"{grade}학년 낱말");
            filters.Add(w => w.Grade == grade);
        }
        names.Add("모르는 낱말만");
        filters.Add(w => Data.Records.Data.MarkOf(w.Word) == WordMark.Unknown);
        foreach (string source in Data.Words.Sources)
        {
            names.Add(source);
            filters.Add(w => w.Source == source);
        }
        return names;
    }

    void Rebuild(bool shuffle)
    {
        deck.Reset(Data.Words.Words.Where(filters[filterIndex]), shuffle);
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
        var data = Data.Records.Data;
        data.SetMark(w.Word, data.MarkOf(w.Word) == mark ? WordMark.None : mark);
        Data.SaveRecords();
        ShowCurrent();
    }

    void ShowCurrent()
    {
        var w = deck.Current;
        string empty = Data.Error ?? (Data.Words.Words.Count == 0 ? "단어장에 낱말이 없어요." : "보여 줄 낱말이 없어요.\n다른 낱말 묶음을 골라 볼까요?");
        card.Hanja = Data.Hanja;
        card.ShowWord(w, w is null ? WordMark.None : Data.Records.Data.MarkOf(w.Word), empty);
        position.Text = deck.Count == 0 ? "" : $"{deck.Index + 1} / {deck.Count}";
        quizButton.Enabled = deck.Cards.Any(x => x.Quizzable) && Data.Words.Words.Select(x => x.Word).Distinct().Count() >= 2;
        initialsButton.Enabled = deck.Cards.Any(WordQuiz.InitialsQuizzable) && Data.Words.Words.Count(WordQuiz.InitialsQuizzable) >= 2;
    }

    /// <summary>카드를 옆으로 밀면 넘김 (왼쪽으로 밀기 = 다음)</summary>
    sealed class SwipeListener(Action<int> flip) : GestureDetector.SimpleOnGestureListener
    {
        public override bool OnDown(MotionEvent e) => true;

        public override bool OnFling(MotionEvent? e1, MotionEvent e2, float velocityX, float velocityY)
        {
            if (e1 is null || Math.Abs(velocityX) < Math.Abs(velocityY)) return false;
            float dx = e2.GetX() - e1.GetX();
            if (Math.Abs(dx) < Ui.S(60)) return false;
            flip(dx < 0 ? 1 : -1);
            return true;
        }
    }
}
