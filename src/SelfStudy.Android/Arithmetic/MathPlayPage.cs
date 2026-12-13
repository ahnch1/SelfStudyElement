using Android.Views;
using Android.Widget;
using SelfStudy.Core;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;
using SelfStudy.Core.Records;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 문제 풀이 (Windows MathPlayPage, 기획서 4.3~4.5): 한 화면에 한 문제. 맞히면 칭찬 → 다음 문제,
/// 틀리면 다시 생각해 보기 + 힌트 버튼 강조 (2번 이상 틀리면 반짝임), 3번 틀리면 넘어가기.
/// ◀ 이전 · 다음 ▶ 으로 문제 이동, 오른쪽 표시 = 지금 위치. 모두 맞히거나 넘어가면 판 결과를 기록
/// </summary>
public sealed class MathPlayPage : Page
{
    readonly MathSession session;
    readonly StudyTask task;
    FrameLayout problemHost = null!;
    TextView progress = null!;
    ProgressDots dots = null!;
    RoundButton prevButton = null!, nextButton = null!, hintButton = null!, skipButton = null!;
    SpeechBubble feedback = null!;
    ImageBox tutor = null!;
    ProblemView? view;
    View root = null!;
    bool waiting, flashing, flashOn, left;

    public override bool Decorated => true;
    public override string? Title => "수학 연습";
    public override BgmTrack Music => BgmTrack.Progress;

    /// <summary>오늘의 학습의 남은 문제로 한 판을 시작</summary>
    public static void Continue(MainActivity host, StudyTask task)
    {
        if (task.Pending.Count == 0) return;
        var options = task.Options ?? AppData.Get(host).Records.Data.LastMathOptions ?? MathOptions.Default;
        host.Show(new MathPlayPage(host, new MathSession(options, task.Pending), task));
    }

    MathPlayPage(MainActivity host, MathSession session, StudyTask task) : base(host)
    {
        this.session = session;
        this.task = task;
    }

    public override View CreateView()
    {
        hintButton = Button("힌트 보기 (구슬)", AppTheme.HintButton, 18f, ShowHint, Assets.Marble);
        skipButton = Button("넘어가기", AppTheme.BackButton, 15f, Skip);
        prevButton = Button("◀ 이전", AppTheme.PrevButton, 15f, () => GoProblem(-1));
        nextButton = Button("다음 ▶", AppTheme.NextButton, 15f, () => GoProblem(1));
        progress = Text("", 16f, AppTheme.SubText, bold: true);
        dots = new ProgressDots(Ctx);
        dots.SetSession(session);
        dots.ProblemClicked += i => GoProblem(i - session.Index);

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.SetGravity(GravityFlags.CenterVertical);
        top.AddView(Button("그만하기", AppTheme.QuitButton, 15f, Quit), Ui.Wrap(4));
        top.AddView(prevButton, Ui.Wrap(4));
        top.AddView(progress, Ui.Wrap(4));
        top.AddView(nextButton, Ui.Wrap(4));
        top.AddView(dots, Ui.Lp(0, 48, 1, 4));

        var pad = new NumberPad(Ctx);
        pad.DigitPressed += d => view?.TypeDigit(d);
        pad.BackPressed += () => view?.Backspace();
        pad.EnterPressed += Submit;
        problemHost = new FrameLayout(Ctx);
        var body = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        body.SetGravity(GravityFlags.CenterVertical);
        body.AddView(problemHost, Ui.Lp(0, -1, 1));
        body.AddView(pad, Ui.Wrap(4));

        tutor = new ImageBox(Ctx, Assets.MascotRabbit);
        feedback = new SpeechBubble(Ctx);
        var tutorRow = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        tutorRow.SetGravity(GravityFlags.CenterVertical);
        tutorRow.AddView(tutor, Ui.Lp(150, 150));
        tutorRow.AddView(feedback, Ui.Lp(0, 130, 62, 4));
        tutorRow.AddView(new View(Ctx), Ui.Lp(0, 1, 38));
        tutorRow.AddView(hintButton, Ui.Wrap(6));
        tutorRow.AddView(skipButton, Ui.Wrap(6));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), 0);
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(body, Ui.Lp(-1, 0, 1));
        page.AddView(tutorRow, Ui.Lp(-1, 154));
        root = page;
        ShowProblem();
        return page;
    }

    void ShowProblem()
    {
        view = ProblemView.Create(Ctx, session.Current.Problem);
        problemHost.RemoveAllViews();
        problemHost.AddView(view, new FrameLayout.LayoutParams(-1, -1));
        string round = task.Rounds.Count == 0 ? "" : $"{task.Rounds.Count + 1}번째 도전 · ";
        progress.Text = $"{round}문제 {session.Index + 1} / {session.Count}";
        var r = session.Current;
        tutor.SetAsset(r.Solved ? Assets.MascotRabbitCheer : Assets.MascotRabbit);
        feedback.TextColor = AppTheme.BubbleText;
        if (r.Solved)
        {
            view.ShowAnswer(r.Problem.Answer);
            view.Locked = true;
            view.Mark = AnswerMark.Correct;
            feedback.TextColor = AppTheme.Green;
            feedback.Message = r.FirstTry ? "한 번에 맞힌 문제예요  ★" : "다시 풀어서 맞힌 문제예요  ☆";
        }
        else if (r.Skipped) feedback.Message = "넘어간 문제예요. 다시 풀어 봐도 좋아요.";
        else feedback.Message = r.Problem.Layout == ProblemLayout.Vertical ? "일의 자리부터 써 봐요." : "답을 써 볼까요?";
        UpdateButtons();
        UpdateDots();
    }

    void UpdateDots()
    {
        dots.Invalidate();
        prevButton.Enabled = session.CanGoPrevious;
        nextButton.Enabled = session.CanGoNext;
    }

    /// <summary>이전 · 다음 문제로 (맞힌 뒤 넘어가기를 기다리는 중이면 바로 옮김, 마지막 문제를 맞혔으면 결과로)</summary>
    void GoProblem(int delta)
    {
        int target = Math.Clamp(session.Index + delta, 0, session.Count - 1);
        if (target == session.Index) return;
        if (waiting && session.IsFinished) return;
        waiting = false;
        session.Go(target - session.Index);
        ShowProblem();
    }

    void UpdateButtons()
    {
        var r = session.Current;
        skipButton.Visibility = session.CanSkip ? ViewStates.Visible : ViewStates.Invisible;
        bool flash = !r.Solved && !r.HintUsed && r.WrongCount >= MathSession.HintFlashAfterWrong;
        if (flash && !flashing) { flashing = true; root.PostDelayed(FlashHint, 450); }
        if (!flash) { flashing = false; hintButton.Style = AppTheme.HintButton; }
    }

    void FlashHint()
    {
        if (!flashing || left) return;
        flashOn = !flashOn;
        hintButton.Style = flashOn ? AppTheme.StartButton : AppTheme.HintButton;
        root.PostDelayed(FlashHint, 450);
    }

    void Submit()
    {
        if (view is null || view.Locked || waiting) return;
        if (view.Answer is not { } answer)
        {
            feedback.TextColor = AppTheme.BubbleText;
            feedback.Message = view is VerticalProblemView ? "칸을 채워 볼까요?" : "답을 써 볼까요?";
            return;
        }
        if (session.Submit(answer))
        {
            view.Locked = true;
            view.Mark = AnswerMark.Correct;
            feedback.TextColor = AppTheme.Green;
            feedback.Message = Feedback.PraiseText(Data.Rng) + (session.Current.FirstTry ? "  ★" : "");
            tutor.SetAsset(Assets.MascotRabbitCheer);
            Ui.PlayCorrectSound();
            UpdateDots();
            waiting = true;
            var shown = view;
            root.PostDelayed(() => { if (!left && waiting && view == shown) { waiting = false; Advance(); } }, 1300);
        }
        else
        {
            view.Mark = AnswerMark.Wrong;
            view.ClearAnswer();
            feedback.TextColor = AppTheme.Orange;
            feedback.Message = Feedback.RetryText(Data.Rng, session.Current.WrongCount);
        }
        UpdateButtons();
    }

    void ShowHint()
    {
        if (view is null || waiting) return;
        session.UseHint();
        UpdateButtons();
        var current = view;
        HintDialog.Show(Host, current.Problem, HintBuilder.Build(current.Problem), h => current.Highlight = h, () =>
        {
            current.Highlight = PlaceHighlight.None;
            current.Mark = AnswerMark.None;
            feedback.TextColor = AppTheme.BubbleText;
            feedback.Message = "이제 답을 써 볼까요?";
        });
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
        flashing = false;
        Data.Records.Data.RecordRound(task, session, DateTime.Now);
        Data.SaveRecords();
        Navigator.Show(new MathResultPage(Host, session, task));
    }

    void Quit() => Dialogs.Ask(Ctx, "그만하기", "그만하고 처음 화면으로 갈까요?\n(오늘의 학습은 '진행중'으로 남아 나중에 이어 할 수 있어요)",
        i => { if (i == 0) Navigator.GoHome(); }, ("그만하기", AppTheme.QuitButton), ("계속 풀기", AppTheme.ContinueButton));

    public override bool OnBack()
    {
        Quit();
        return true;
    }

    public override void OnLeaving()
    {
        left = true;
        flashing = false;
    }
}
