using SelfStudy.Core;
using SelfStudy.Core.Classics;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Hanja;

/// <summary>
/// 사자성어 퀴즈 (사지선다, 틀리면 다시 고름): 한자 · 한글 보고 뜻 · 한자만 보고 뜻 · 뜻 보고 사자성어 (보기 = 한글 + 한자) · 섞어서
/// </summary>
public sealed class IdiomQuizPage : StudyPage
{
    readonly IdiomQuizMode mode;
    readonly List<IdiomQuizQuestion> questions;
    readonly Label progress = Ui.Label("", 16f, Theme.SubText, bold: true, ContentAlignment.MiddleLeft);
    readonly Label prompt = Ui.Label("", 20f, Theme.Text, bold: true);
    readonly Label clueHanja = Ui.Label("", 30f, Theme.HanjaColor);
    readonly Label clueText = Ui.Label("", 26f, Theme.Blue, bold: true);
    readonly Label feedback = Ui.Label("", 20f, Theme.Green, bold: true);
    readonly TableLayoutPanel cluePanel;
    readonly TableLayoutPanel choicePanel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
    readonly TableLayoutPanel endPanel;
    readonly TableLayoutPanel quizPanel;
    readonly Font hanjaFont = new(Theme.HanjaFontName, 60f);
    readonly System.Windows.Forms.Timer nextTimer = new() { Interval = 1500 };
    int index, firstTry;
    bool missed, finished;

    public override string? PageTitle => $"사자성어 퀴즈 · {IdiomQuiz.ModeName(mode)}";
    public override BgmTrack Music => BgmTrack.Progress;

    public IdiomQuizPage(AppServices services, IdiomQuizMode mode) : base(services)
    {
        this.mode = mode;
        questions = IdiomQuiz.Create(services.Phrases(PhraseBookKind.Idioms).Book.Items, IdiomQuiz.QuestionCount, services.Rng, mode);
        for (int i = 0; i < 2; i++)
        {
            choicePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            choicePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        }
        clueHanja.Font = hanjaFont;

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.Controls.Add(progress, 0, 0);
        top.Controls.Add(Ui.Button("그만하기", Theme.Gray, 13f, (_, _) => Navigator.Show(new HanjaLevelPage(Services))), 1, 0);

        cluePanel = Ui.Stack(65, 35);
        cluePanel.Padding = Padding.Empty;
        cluePanel.Controls.Add(clueHanja, 0, 0);
        cluePanel.Controls.Add(clueText, 0, 1);

        endPanel = Ui.Stack(60, 40);
        endPanel.Visible = false;

        quizPanel = Ui.Stack(0, 10, 32, 44, 14);
        quizPanel.Controls.Add(top, 0, 0);
        quizPanel.Controls.Add(prompt, 0, 1);
        quizPanel.Controls.Add(cluePanel, 0, 2);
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
        progress.Text = $"사자성어 · {IdiomQuiz.ModeName(mode)}   문제 {index + 1} / {questions.Count}    ★ {firstTry}";
        prompt.Text = q.Prompt;
        // 한자 문제: 위 = 한자 (크게), 아래 = 한글 (한자 + 한글 문제만) / 뜻 문제: 가운데 = 뜻
        cluePanel.RowStyles[0].Height = q.ClueHanja is null ? 0 : q.ClueReading is null ? 100 : 65;
        cluePanel.RowStyles[1].Height = q.ClueHanja is null ? 100 : q.ClueReading is null ? 0 : 35;
        clueHanja.Text = q.ClueHanja ?? "";
        clueText.Text = q.ClueReading ?? q.ClueMeaning ?? "";
        clueText.Font = Theme.Font(q.ClueMeaning is null ? 26f : 24f, bold: true);
        clueText.ForeColor = q.ClueMeaning is null ? Theme.Blue : Theme.Text;
        feedback.Text = "";

        choicePanel.SuspendLayout();
        foreach (Control c in choicePanel.Controls.Cast<Control>().ToList()) c.Dispose();
        for (int i = 0; i < q.Choices.Count; i++)
        {
            string choice = q.Choices[i];
            var b = Ui.Button(choice, Theme.Blue, q.ChoicesAreIdioms ? 20f : 16f);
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
            feedback.Text = $"{Feedback.PraiseText(Services.Rng)}  {q.Answer.Reading}({q.Answer.Hanja})";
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
        if (questions.Count > 0)
        {
            Services.Records.Data.Add(new QuizLog(DateTime.Now, questions.Count, firstTry));
            Services.SaveRecords();
        }
        string msg = questions.Count == 0 ? (Services.Phrases(PhraseBookKind.Idioms).Error ?? "퀴즈로 낼 사자성어가 없어요.")
            : firstTry == questions.Count ? "모두 한 번에 맞혔어요! 정말 대단해요!" : "끝까지 잘 풀었어요!";
        string score = questions.Count == 0 ? "" : $"{questions.Count}문제 중 {firstTry}문제를 한 번에 맞혔어요!\n";
        endPanel.Controls.Add(Ui.Label(score + msg, 26f, Theme.Text, bold: true), 0, 0);
        endPanel.Controls.Add(Ui.CenteredRow(
            Ui.Button("한자 공부로", Theme.Gray, 18f, (_, _) => Navigator.Show(new HanjaLevelPage(Services))),
            Ui.Button("다시 하기", Theme.Green, 18f, (_, _) => Navigator.Show(new IdiomQuizPage(Services, mode)))), 0, 1);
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
        if (disposing) { nextTimer.Dispose(); hanjaFont.Dispose(); }
        base.Dispose(disposing);
    }
}
