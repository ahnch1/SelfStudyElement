using SelfStudy.Core;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Hint;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 문제 풀이 (기획서 4.3~4.5): 한 화면에 한 문제. 맞히면 칭찬 → 다음 문제,
/// 틀리면 다시 생각해 보기 + 힌트 버튼 강조 (2번 이상 틀리면 반짝임), 3번 틀리면 넘어가기.
/// 맨 위 ◀ 이전 · 다음 ▶ 으로 문제를 옮겨 다닐 수 있고 (맞힌 문제는 답을 보여 줌), 오른쪽 표시는 지금 위치.
/// 모든 문제를 맞히거나 넘어가면 오늘의 학습에 판 결과를 기록
/// </summary>
public sealed class MathPlayPage : StudyPage
{
    readonly MathSession session;
    readonly StudyTask task;
    readonly TableLayoutPanel body;
    readonly Label progress = Ui.Label("", 16f, Theme.SubText, bold: true, ContentAlignment.MiddleLeft);
    readonly ProgressDots dots = new() { Dock = DockStyle.Fill };
    readonly Button prevButton;
    readonly Button nextButton;
    readonly SpeechBubble feedback = new() { Dock = DockStyle.Fill, Margin = new Padding(0, Ui.S(8), Ui.S(8), Ui.S(8)) };
    readonly ImageBox tutor = new(Assets.MascotRabbit, 150) { Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
    readonly Button hintButton;
    readonly Button skipButton;
    readonly System.Windows.Forms.Timer nextTimer = new() { Interval = 1300 };
    readonly System.Windows.Forms.Timer flashTimer = new() { Interval = 450 };
    ProblemView? view;
    bool flashOn;

    public override string? PageTitle => "수학 연습";
    public override BgmTrack Music => BgmTrack.Progress;

    /// <summary>오늘의 학습의 남은 문제로 한 판을 시작</summary>
    public static void Continue(INavigator navigator, AppServices services, StudyTask task)
    {
        if (task.Pending.Count == 0) return;
        var options = task.Options ?? services.Records.Data.LastMathOptions ?? MathOptions.Default;
        navigator.Show(new MathPlayPage(services, new MathSession(options, task.Pending), task));
    }

    MathPlayPage(AppServices services, MathSession session, StudyTask task) : base(services)
    {
        this.session = session;
        this.task = task;
        Decorated = true;
        hintButton = Ui.Button("힌트 보기 (구슬)", Theme.HintButton, 18f, (_, _) => ShowHint(), Assets.Marble);
        skipButton = Ui.Button("넘어가기", Theme.BackButton, 15f, (_, _) => Skip());
        prevButton = Ui.Button("◀ 이전", Theme.PrevButton, 15f, (_, _) => GoProblem(-1));
        nextButton = Ui.Button("다음 ▶", Theme.NextButton, 15f, (_, _) => GoProblem(1));

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 5, BackColor = Color.Transparent };
        for (int i = 0; i < 4; i++) top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.Controls.Add(Ui.Button("그만하기", Theme.QuitButton, 15f, (_, _) => Quit()), 0, 0);
        top.Controls.Add(prevButton, 1, 0);
        top.Controls.Add(progress, 2, 0);
        progress.AutoSize = true;
        progress.Anchor = AnchorStyles.None;
        top.Controls.Add(nextButton, 3, 0);
        top.Controls.Add(dots, 4, 0);
        dots.SetSession(session);
        dots.ProblemClicked += i => GoProblem(i - session.Index);

        var pad = new NumberPad();
        pad.DigitPressed += d => view?.TypeDigit(d);
        pad.BackPressed += () => view?.Backspace();
        pad.EnterPressed += Submit;

        body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(pad, 1, 0);

        // 아래: 토끼 튜터 + 말풍선 (안내 · 칭찬) + 힌트 · 넘어가기
        var tutorRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Color.Transparent, Height = tutor.Height };
        tutorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tutorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        tutorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        tutorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tutorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tutorRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tutorRow.Controls.Add(tutor, 0, 0);
        tutorRow.Controls.Add(feedback, 1, 0);
        hintButton.Anchor = skipButton.Anchor = AnchorStyles.None;
        tutorRow.Controls.Add(hintButton, 3, 0);
        tutorRow.Controls.Add(skipButton, 4, 0);

        var layout = Ui.Stack(0, 100, 0);
        layout.RowStyles[2] = new RowStyle(SizeType.Absolute, tutor.Height + Ui.S(4));
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(body, 0, 1);
        layout.Controls.Add(tutorRow, 0, 2);
        Controls.Add(layout);

        nextTimer.Tick += (_, _) => { nextTimer.Stop(); Advance(); };
        flashTimer.Tick += (_, _) => FlashHint();
        ShowProblem();
    }

    void ShowProblem()
    {
        view?.Dispose();
        view = ProblemView.Create(session.Current.Problem);
        view.Dock = DockStyle.Fill;
        body.Controls.Add(view, 0, 0);
        string round = task.Rounds.Count == 0 ? "" : $"{task.Rounds.Count + 1}번째 도전 · ";
        progress.Text = $"{round}문제 {session.Index + 1} / {session.Count}";
        var r = session.Current;
        tutor.Image = Assets.Get(r.Solved ? Assets.MascotRabbitCheer : Assets.MascotRabbit);
        feedback.ForeColor = Theme.BubbleText;
        if (r.Solved)
        {
            view.ShowAnswer(r.Problem.Answer);
            view.Locked = true;
            view.Mark = AnswerMark.Correct;
            feedback.ForeColor = Theme.Green;
            feedback.Text = r.FirstTry ? "한 번에 맞힌 문제예요  ★" : "다시 풀어서 맞힌 문제예요  ☆";
        }
        else if (r.Skipped) feedback.Text = "넘어간 문제예요. 다시 풀어 봐도 좋아요.";
        else feedback.Text = r.Problem.Layout == ProblemLayout.Vertical ? "일의 자리부터 써 봐요." : "답을 써 볼까요?";
        UpdateButtons();
        UpdateDots();
    }

    /// <summary>오른쪽 진행 표시 (지금 위치 포함) · 이전/다음 버튼</summary>
    void UpdateDots()
    {
        dots.Invalidate();
        prevButton.Enabled = session.CanGoPrevious;
        nextButton.Enabled = session.CanGoNext;
    }

    /// <summary>이전 · 다음 문제로 (맞힌 뒤 넘어가기를 기다리는 중이면 바로 옮김)</summary>
    void GoProblem(int delta)
    {
        int target = Math.Clamp(session.Index + delta, 0, session.Count - 1);
        if (target == session.Index) return;
        if (nextTimer.Enabled && session.IsFinished) return; // 마지막 문제를 맞혔으면 결과로 넘어가게 둠
        nextTimer.Stop();
        session.Go(target - session.Index);
        ShowProblem();
    }

    void UpdateButtons()
    {
        var r = session.Current;
        skipButton.Visible = session.CanSkip;
        bool flash = !r.Solved && !r.HintUsed && r.WrongCount >= MathSession.HintFlashAfterWrong;
        if (flash) flashTimer.Start();
        else { flashTimer.Stop(); ((RoundButton)hintButton).ApplyStyle(Theme.HintButton); }
    }

    void FlashHint()
    {
        flashOn = !flashOn;
        ((RoundButton)hintButton).ApplyStyle(flashOn ? Theme.StartButton : Theme.HintButton);
    }

    void Submit()
    {
        if (view is null || view.Locked || nextTimer.Enabled) return;
        if (view.Answer is not { } answer)
        {
            feedback.ForeColor = Theme.BubbleText;
            feedback.Text = view is VerticalProblemView ? "칸을 채워 볼까요?" : "답을 써 볼까요?";
            return;
        }
        if (session.Submit(answer))
        {
            view.Locked = true;
            view.Mark = AnswerMark.Correct;
            feedback.ForeColor = Theme.Green;
            feedback.Text = Feedback.PraiseText(Services.Rng) + (session.Current.FirstTry ? "  ★" : "");
            tutor.Image = Assets.Get(Assets.MascotRabbitCheer); // 정답 축하
            Ui.PlayCorrectSound();
            UpdateDots();
            nextTimer.Start();
        }
        else
        {
            view.Mark = AnswerMark.Wrong;
            view.ClearAnswer();
            feedback.ForeColor = Theme.Orange;
            feedback.Text = Feedback.RetryText(Services.Rng, session.Current.WrongCount);
        }
        UpdateButtons();
    }

    void ShowHint()
    {
        if (view is null || nextTimer.Enabled) return;
        session.UseHint();
        UpdateButtons();
        var current = view;
        using (var form = new HintForm(current.Problem, HintBuilder.Build(current.Problem), h => current.Highlight = h))
            form.ShowDialog(FindForm());
        current.Highlight = PlaceHighlight.None;
        current.Mark = AnswerMark.None;
        feedback.ForeColor = Theme.BubbleText;
        feedback.Text = "이제 답을 써 볼까요?";
    }

    void Skip()
    {
        if (!session.CanSkip) return;
        session.Skip();
        Advance();
    }

    void Advance()
    {
        if (session.MoveNext()) { ShowProblem(); return; }
        flashTimer.Stop();
        Services.Records.Data.RecordRound(task, session, DateTime.Now);
        Services.SaveRecords();
        Navigator.Show(new MathResultPage(Services, session, task));
    }

    void Quit()
    {
        var answer = MessageBox.Show("그만하고 처음 화면으로 갈까요?\n(오늘의 학습은 '진행중'으로 남아 나중에 이어 할 수 있어요)", AppBranding.Title,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes) Navigator.GoHome();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is >= Keys.D0 and <= Keys.D9) { view?.TypeDigit(keyData - Keys.D0); return true; }
        if (keyData is >= Keys.NumPad0 and <= Keys.NumPad9) { view?.TypeDigit(keyData - Keys.NumPad0); return true; }
        switch (keyData)
        {
            case Keys.Back: view?.Backspace(); return true;
            case Keys.Delete: case Keys.Escape: view?.ClearAnswer(); return true;
            case Keys.Enter: Submit(); return true;
            case Keys.PageUp: case Keys.Left: GoProblem(-1); return true;
            case Keys.PageDown: case Keys.Right: GoProblem(1); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    public override void OnLeaving()
    {
        nextTimer.Stop();
        flashTimer.Stop();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { nextTimer.Dispose(); flashTimer.Dispose(); }
        base.Dispose(disposing);
    }
}
