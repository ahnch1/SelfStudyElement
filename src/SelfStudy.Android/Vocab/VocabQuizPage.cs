using Android.Views;
using Android.Widget;
using SelfStudy.Core;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>단어 퀴즈 (Windows VocabQuizPage): 뜻 보고 낱말 고르기 · 한자 보고 읽는 소리 고르기 (틀리면 다시 고름)</summary>
public sealed class VocabQuizPage(MainActivity host, IReadOnlyList<WordEntry> targets) : Page(host)
{
    public const int QuestionCount = 10;

    List<QuizQuestion> questions = [];
    TextView progress = null!, prompt = null!, clue = null!, feedback = null!;
    LinearLayout choices = null!;
    FrameLayout root = null!;
    int index, firstTry;
    bool missed, waiting, left;

    public override string? Title => "낱말 퀴즈";
    public override BgmTrack Music => BgmTrack.Progress;

    public override View CreateView()
    {
        questions = WordQuiz.Create(targets, Data.Words.Words, QuestionCount, Data.Rng);
        progress = Text("", 16f, AppTheme.SubText, bold: true, GravityFlags.Left | GravityFlags.CenterVertical);
        prompt = Text("", 20f, AppTheme.Text, bold: true);
        clue = Text("", 28f);
        feedback = Text("", 20f, AppTheme.Green, bold: true);
        choices = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(progress, Ui.Lp(0, -2, 1));
        top.AddView(Button("그만하기", AppTheme.BackButton, 13f, () => Navigator.Show(new VocabPage(Host))), Ui.Wrap(6));

        var quiz = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        quiz.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), Ui.S(8));
        quiz.AddView(top, Ui.Lp(-1, -2));
        quiz.AddView(prompt, Ui.Lp(-1, 0, 10));
        quiz.AddView(clue, Ui.Lp(-1, 0, 26));
        quiz.AddView(choices, Ui.Lp(-1, 0, 46));
        quiz.AddView(feedback, Ui.Lp(-1, 0, 14));
        root = new FrameLayout(Ctx);
        root.AddView(quiz);
        ShowQuestion();
        return root;
    }

    void ShowQuestion()
    {
        if (index >= questions.Count) { Finish(); return; }
        var q = questions[index];
        missed = waiting = false;
        progress.Text = $"문제 {index + 1} / {questions.Count}    ★ {firstTry}";
        prompt.Text = q.Prompt;
        bool hanja = q.Kind == QuizKind.HanjaToWord;
        clue.Typeface = hanja ? AppTheme.Hanja() : AppTheme.Ui();
        clue.SetTextSize(Android.Util.ComplexUnitType.Px, Ui.Pt(hanja ? 60f : 28f));
        clue.SetTextColor(hanja ? AppTheme.HanjaColor : AppTheme.Text);
        clue.Text = hanja ? q.Answer.Hanja : q.Answer.Meaning;
        feedback.Text = "";

        choices.RemoveAllViews();
        LinearLayout? row = null;
        for (int i = 0; i < q.Choices.Count; i++)
        {
            if (i % 2 == 0)
            {
                row = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
                choices.AddView(row, Ui.Lp(-1, 0, 1));
            }
            string choice = q.Choices[i];
            RoundButton? b = null;
            b = Button(choice, AppTheme.BlueButton, 28f, () => Choose(b!, choice));
            row!.AddView(b, Ui.Lp(0, -1, 1, 8));
        }
    }

    void Choose(RoundButton b, string choice)
    {
        if (waiting) return;
        var q = questions[index];
        if (q.IsCorrect(choice))
        {
            if (!missed) firstTry++;
            b.Style = AppTheme.ContinueButton;
            feedback.SetTextColor(AppTheme.Green);
            feedback.Text = Feedback.PraiseText(Data.Rng);
            Ui.PlayCorrectSound();
            waiting = true;
            root.PostDelayed(() => { if (left) return; index++; ShowQuestion(); }, 1300);
        }
        else
        {
            missed = true;
            b.Enabled = false;
            b.Style = AppTheme.BackButton;
            feedback.SetTextColor(AppTheme.Orange);
            feedback.Text = "다시 골라 볼까요?";
        }
    }

    void Finish()
    {
        Data.Records.Data.Add(new QuizLog(DateTime.Now, questions.Count, firstTry));
        Data.SaveRecords();
        string msg = firstTry == questions.Count ? "모두 한 번에 맞혔어요! 정말 대단해요!" : "끝까지 잘 풀었어요!";
        var end = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        end.SetGravity(GravityFlags.Center);
        end.AddView(Text($"{questions.Count}문제 중 {firstTry}문제를 한 번에 맞혔어요!\n{msg}", 26f, AppTheme.Text, bold: true), Ui.Lp(-1, -2, 0, 12));
        end.AddView(Ui.Row(Ctx,
            Button("단어장으로", AppTheme.BackButton, 18f, () => Navigator.Show(new VocabPage(Host))),
            Button("다시 하기", AppTheme.ContinueButton, 18f, () => Navigator.Show(new VocabQuizPage(Host, targets)))), Ui.Lp(-1, -2));
        root.RemoveAllViews();
        root.AddView(end);
    }

    public override void OnLeaving() => left = true;
}
