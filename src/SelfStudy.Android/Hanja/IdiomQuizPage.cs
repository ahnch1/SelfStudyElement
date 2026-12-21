using Android.Views;
using Android.Widget;
using SelfStudy.Core;
using SelfStudy.Core.Classics;
using SelfStudy.Core.Records;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 사자성어 퀴즈 (Windows IdiomQuizPage, 사지선다, 틀리면 다시 고름):
/// 한자 · 한글 보고 뜻 · 한자만 보고 뜻 · 뜻 보고 사자성어 (보기 = 한글 + 한자) · 섞어서
/// </summary>
public sealed class IdiomQuizPage(MainActivity host, IdiomQuizMode mode) : Page(host)
{
    List<IdiomQuizQuestion> questions = [];
    TextView progress = null!, prompt = null!, clueHanja = null!, clueText = null!, feedback = null!;
    LinearLayout choices = null!;
    FrameLayout root = null!;
    int index, firstTry;
    bool missed, waiting, left, finished;

    public override string? Title => $"사자성어 퀴즈 · {IdiomQuiz.ModeName(mode)}";
    public override BgmTrack Music => BgmTrack.Progress;

    public override View CreateView()
    {
        questions = IdiomQuiz.Create(Data.Phrases(PhraseBookKind.Idioms).Book.Items, IdiomQuiz.QuestionCount, Data.Rng, mode);
        progress = Text("", 16f, AppTheme.SubText, bold: true, GravityFlags.Left | GravityFlags.CenterVertical);
        prompt = Text("", 20f, AppTheme.Text, bold: true);
        clueHanja = Text("", 60f, AppTheme.HanjaColor);
        clueHanja.Typeface = AppTheme.Hanja();
        clueText = Text("", 26f, AppTheme.Blue, bold: true);
        feedback = Text("", 20f, AppTheme.Green, bold: true);
        choices = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(progress, Ui.Lp(0, -2, 1));
        top.AddView(Button("그만하기", AppTheme.BackButton, 13f, () => Navigator.Show(new HanjaLevelPage(Host))), Ui.Wrap(6));

        var clue = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        clue.SetGravity(GravityFlags.Center);
        clue.AddView(clueHanja, Ui.Lp(-1, -2));
        clue.AddView(clueText, Ui.Lp(-1, -2));

        var quiz = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        quiz.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), Ui.S(8));
        quiz.AddView(top, Ui.Lp(-1, -2));
        quiz.AddView(prompt, Ui.Lp(-1, 0, 10));
        quiz.AddView(clue, Ui.Lp(-1, 0, 32));
        quiz.AddView(choices, Ui.Lp(-1, 0, 44));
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
        progress.Text = $"사자성어 · {IdiomQuiz.ModeName(mode)}   문제 {index + 1} / {questions.Count}    ★ {firstTry}";
        prompt.Text = q.Prompt;
        clueHanja.Visibility = q.ClueHanja is null ? ViewStates.Gone : ViewStates.Visible;
        clueHanja.Text = q.ClueHanja ?? "";
        string text = q.ClueReading ?? q.ClueMeaning ?? "";
        clueText.Visibility = text.Length == 0 ? ViewStates.Gone : ViewStates.Visible;
        clueText.Text = text;
        clueText.SetTextSize(Android.Util.ComplexUnitType.Px, Ui.Pt(q.ClueMeaning is null ? 26f : 24f));
        clueText.SetTextColor(q.ClueMeaning is null ? AppTheme.Blue : AppTheme.Text);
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
            b = q.ChoicesAreIdioms
                ? Button(choice, AppTheme.BlueButton, 20f, () => Choose(b!, choice))
                : Button(Ui.BreakLines(choice, 18), AppTheme.BlueButton, 15f, () => Choose(b!, choice));
            row!.AddView(b, Ui.Lp(0, -1, 1, 8));
        }
    }

    void Choose(RoundButton b, string choice)
    {
        if (waiting) return;
        var q = questions[index];
        if (q.IsCorrect(choice))
        {
            if (!missed) { firstTry++; Data.Records.Data.AddStars(1, DateTime.Now); } // 한 번에 맞히면 별 하나
            b.Style = AppTheme.ContinueButton;
            feedback.SetTextColor(AppTheme.Green);
            feedback.Text = $"{Feedback.PraiseText(Data.Rng)}  {q.Answer.Reading}({q.Answer.Hanja})";
            Ui.PlayCorrectSound();
            waiting = true;
            root.PostDelayed(() => { if (left) return; index++; ShowQuestion(); }, 1500);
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
        finished = true;
        if (questions.Count > 0)
        {
            Data.Records.Data.Add(new QuizLog(DateTime.Now, questions.Count, firstTry));
            Data.SaveRecords();
        }
        string msg = questions.Count == 0 ? (Data.Phrases(PhraseBookKind.Idioms).Error ?? "퀴즈로 낼 사자성어가 없어요.")
            : firstTry == questions.Count ? "모두 한 번에 맞혔어요! 정말 대단해요!" : "끝까지 잘 풀었어요!";
        string score = questions.Count == 0 ? "" : $"{questions.Count}문제 중 {firstTry}문제를 한 번에 맞혔어요!\n";
        var end = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        end.SetGravity(GravityFlags.Center);
        end.AddView(Text(score + msg, 26f, AppTheme.Text, bold: true), Ui.Lp(-1, -2, 0, 12));
        end.AddView(Ui.Row(Ctx,
            Button("한자 공부로", AppTheme.BackButton, 18f, () => Navigator.Show(new HanjaLevelPage(Host))),
            Button("다시 하기", AppTheme.ContinueButton, 18f, () => Navigator.Show(new IdiomQuizPage(Host, mode)))), Ui.Lp(-1, -2));
        root.RemoveAllViews();
        root.AddView(end);
    }

    public override void OnLeaving()
    {
        left = true;
        if (!finished && firstTry > 0) Data.SaveRecords(); // 그만두어도 모은 별은 남김
    }
}
