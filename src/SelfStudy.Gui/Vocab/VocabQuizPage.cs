using SelfStudy.Core;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Vocab;

/// <summary>
/// 단어 퀴즈 (틀리면 다시 고름): 방식 = 낱말 보고 뜻 고르기 · 뜻 보고 낱말 고르기 · 섞어서 (한자 → 낱말 포함), 또는 초성 퀴즈
/// </summary>
public sealed class VocabQuizPage : StudyPage
{
    public const int QuestionCount = 10;

    readonly IReadOnlyList<WordEntry> targets;
    readonly bool initials;
    readonly WordQuizMode mode;
    readonly List<QuizQuestion> questions;
    readonly Label progress = Ui.Label("", 16f, Theme.SubText, bold: true, ContentAlignment.MiddleLeft);
    readonly Label prompt = Ui.Label("", 20f, Theme.Text, bold: true);
    readonly Label clue = Ui.Label("", 30f, Theme.Text);
    readonly Label feedback = Ui.Label("", 20f, Theme.Green, bold: true);
    readonly TableLayoutPanel choicePanel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
    readonly TableLayoutPanel endPanel;
    readonly TableLayoutPanel quizPanel;
    readonly Font hanjaFont = new(Theme.HanjaFontName, 60f);
    readonly Font initialsFont = Theme.Font(56f, bold: true);
    readonly System.Windows.Forms.Timer nextTimer = new() { Interval = 1300 };
    int index, firstTry;
    bool missed, finished;

    public override string? PageTitle => initials ? "초성 퀴즈" : $"낱말 퀴즈 · {WordQuiz.ModeName(mode)}";
    public override BgmTrack Music => BgmTrack.Progress;

    /// <param name="initials">초성 퀴즈 (아니면 mode 방식의 낱말 퀴즈)</param>
    public VocabQuizPage(AppServices services, IReadOnlyList<WordEntry> targets, bool initials = false, WordQuizMode mode = WordQuizMode.Mixed) : base(services)
    {
        this.targets = targets;
        this.initials = initials;
        this.mode = mode;
        questions = initials
            ? WordQuiz.CreateInitials(targets, services.Words.Words, QuestionCount, services.Rng)
            : WordQuiz.Create(targets, services.Words.Words, QuestionCount, services.Rng, mode);
        for (int i = 0; i < 2; i++)
        {
            choicePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            choicePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        }

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.Controls.Add(progress, 0, 0);
        top.Controls.Add(Ui.Button("그만하기", Theme.Gray, 13f, (_, _) => Navigator.Show(new VocabPage(Services))), 1, 0);

        endPanel = Ui.Stack(60, 40);
        endPanel.Visible = false;

        quizPanel = Ui.Stack(0, 14, 26, 44, 16);
        quizPanel.Controls.Add(top, 0, 0);
        quizPanel.Controls.Add(prompt, 0, 1);
        quizPanel.Controls.Add(clue, 0, 2);
        quizPanel.Controls.Add(choicePanel, 0, 3);
        quizPanel.Controls.Add(feedback, 0, 4);
        Controls.Add(endPanel);
        Controls.Add(quizPanel);

        nextTimer.Tick += (_, _) => { nextTimer.Stop(); index++; ShowQuestion(); };
        ShowQuestion();
    }

    void ShowQuestion()
    {
        if (index >= questions.Count) { Finish(); return; }
        var q = questions[index];
        missed = false;
        progress.Text = $"문제 {index + 1} / {questions.Count}    ★ {firstTry}";
        prompt.Text = q.Hint is { } hint ? $"{q.Prompt}\n{hint}" : q.Prompt;
        clue.Font = q.Kind switch { QuizKind.HanjaToWord => hanjaFont, QuizKind.InitialsToWord or QuizKind.WordToMeaning => initialsFont, _ => Theme.Font(28f) };
        clue.ForeColor = q.Kind switch { QuizKind.HanjaToWord => Theme.HanjaColor, QuizKind.InitialsToWord or QuizKind.WordToMeaning => Theme.Blue, _ => Theme.Text };
        clue.Text = q.Kind == QuizKind.InitialsToWord ? string.Join(" ", q.Clue.ToCharArray()) : q.Clue;
        feedback.Text = "";

        choicePanel.SuspendLayout();
        foreach (Control c in choicePanel.Controls.Cast<Control>().ToList()) c.Dispose();
        for (int i = 0; i < q.Choices.Count; i++)
        {
            string choice = q.Choices[i];
            var b = Ui.Button(choice, Theme.Blue, q.ChoicesAreMeanings ? 16f : 28f);
            b.AutoSize = false;
            b.Dock = DockStyle.Fill;
            b.Click += (_, _) => Choose(b, choice);
            choicePanel.Controls.Add(b, i % 2, i / 2);
        }
        choicePanel.ResumeLayout();
    }

    void Choose(Button b, string choice)
    {
        if (nextTimer.Enabled) return;
        var q = questions[index];
        if (q.IsCorrect(choice))
        {
            if (!missed) { firstTry++; Services.Records.Data.AddStars(1, DateTime.Now); } // 한 번에 맞히면 별 하나
            Ui.Recolor(b, Theme.Green);
            feedback.ForeColor = Theme.Green;
            feedback.Text = q.ChoicesAreMeanings ? $"{Feedback.PraiseText(Services.Rng)}  {q.Answer.Word}" : Feedback.PraiseText(Services.Rng);
            Ui.PlayCorrectSound();
            nextTimer.Start();
        }
        else
        {
            missed = true;
            b.Enabled = false;
            Ui.Recolor(b, Theme.Gray);
            feedback.ForeColor = Theme.Orange;
            feedback.Text = "다시 골라 볼까요?";
        }
    }

    void Finish()
    {
        finished = true;
        Services.Records.Data.Add(new QuizLog(DateTime.Now, questions.Count, firstTry));
        Services.SaveRecords();

        string msg = firstTry == questions.Count ? "모두 한 번에 맞혔어요! 정말 대단해요!" : "끝까지 잘 풀었어요!";
        endPanel.Controls.Add(Ui.Label($"{questions.Count}문제 중 {firstTry}문제를 한 번에 맞혔어요!\n{msg}", 26f, Theme.Text, bold: true), 0, 0);
        endPanel.Controls.Add(Ui.CenteredRow(
            Ui.Button("단어장으로", Theme.Gray, 18f, (_, _) => Navigator.Show(new VocabPage(Services))),
            Ui.Button("다시 하기", Theme.Green, 18f, (_, _) => Navigator.Show(new VocabQuizPage(Services, targets, initials, mode)))), 0, 1);
        quizPanel.Visible = false;
        endPanel.Visible = true;
        endPanel.BringToFront();
    }

    public override void OnLeaving()
    {
        nextTimer.Stop();
        if (!finished && firstTry > 0) Services.SaveRecords(); // 그만두어도 모은 별은 남김
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { nextTimer.Dispose(); hanjaFont.Dispose(); initialsFont.Dispose(); }
        base.Dispose(disposing);
    }
}
