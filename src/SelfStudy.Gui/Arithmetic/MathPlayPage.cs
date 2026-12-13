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
/// 한 판이 끝나면 오늘의 학습에 판 결과를 기록
/// </summary>
public sealed class MathPlayPage : StudyPage
{
    readonly MathSession session;
    readonly StudyTask task;
    readonly TableLayoutPanel body;
    readonly Label progress = Ui.Label("", 16f, Theme.SubText, bold: true, ContentAlignment.MiddleLeft);
    readonly Label dots = Ui.Label("", 18f, Theme.Orange, bold: true, ContentAlignment.MiddleRight);
    readonly Label feedback = Ui.Label("", 22f, Theme.Green, bold: true);
    readonly Button hintButton;
    readonly Button skipButton;
    readonly System.Windows.Forms.Timer nextTimer = new() { Interval = 1300 };
    readonly System.Windows.Forms.Timer flashTimer = new() { Interval = 450 };
    ProblemView? view;
    bool flashOn;

    public override string? PageTitle => "수학 연습";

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
        hintButton = Ui.Button("힌트 보기 (구슬)", Theme.Purple, 18f, (_, _) => ShowHint());
        skipButton = Ui.Button("넘어가기", Theme.Gray, 15f, (_, _) => Skip());

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.Controls.Add(Ui.Button("그만하기", Theme.Gray, 13f, (_, _) => Quit()), 0, 0);
        top.Controls.Add(progress, 1, 0);
        progress.AutoSize = true;
        progress.Anchor = AnchorStyles.Left;
        top.Controls.Add(dots, 2, 0);

        var pad = new NumberPad();
        pad.DigitPressed += d => view?.TypeDigit(d);
        pad.BackPressed += () => view?.Backspace();
        pad.EnterPressed += Submit;

        body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(pad, 1, 0);

        var layout = Ui.Stack(0, 100, 0, 0);
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(body, 0, 1);
        layout.Controls.Add(feedback, 0, 2);
        feedback.Height = Ui.S(56);
        feedback.Dock = DockStyle.Top;
        layout.Controls.Add(Ui.CenteredRow(hintButton, skipButton), 0, 3);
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
        feedback.Text = session.Current.Problem.Layout == ProblemLayout.Vertical ? "일의 자리부터 써 봐요." : "";
        feedback.ForeColor = Theme.SubText;
        UpdateButtons();
        UpdateDots();
    }

    /// <summary>★ 한 번에 맞힘 · ☆ 다시 풀어 맞힘 · △ 넘어감 · ● 지금 · ○ 남은 문제</summary>
    void UpdateDots()
    {
        dots.Text = string.Concat(session.Records.Select((r, i) =>
            i == session.Index && !r.Solved ? "●" : r.FirstTry ? "★" : r.Solved ? "☆" : r.Skipped ? "△" : "○"));
    }

    void UpdateButtons()
    {
        var r = session.Current;
        skipButton.Visible = session.CanSkip;
        bool flash = !r.Solved && !r.HintUsed && r.WrongCount >= MathSession.HintFlashAfterWrong;
        if (flash) flashTimer.Start();
        else { flashTimer.Stop(); Ui.Recolor(hintButton, Theme.Purple); }
    }

    void FlashHint()
    {
        flashOn = !flashOn;
        Ui.Recolor(hintButton, flashOn ? Theme.Orange : Theme.Purple);
    }

    void Submit()
    {
        if (view is null || view.Locked || nextTimer.Enabled) return;
        if (view.Answer is not { } answer)
        {
            feedback.ForeColor = Theme.SubText;
            feedback.Text = view is VerticalProblemView ? "칸을 채워 볼까요?" : "답을 써 볼까요?";
            return;
        }
        if (session.Submit(answer))
        {
            view.Locked = true;
            view.Mark = AnswerMark.Correct;
            feedback.ForeColor = Theme.Green;
            feedback.Text = Feedback.PraiseText(Services.Rng) + (session.Current.FirstTry ? "  ★" : "");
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
        feedback.ForeColor = Theme.SubText;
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
