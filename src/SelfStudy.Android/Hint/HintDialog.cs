using Android.Views;
using Android.Widget;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 구슬 힌트 창 (Windows HintForm, 기획서 5장): 단계마다 설명 문구 + 구슬 애니메이션.
/// [다시 보기] [자동 재생 · 멈춤] [다음] [닫기]. 단계의 자리(일/십)는 세로식 화면에 강조 (onHighlight)
/// </summary>
public static class HintDialog
{
    /// <summary>자동 재생: 한 단계가 끝난 뒤 읽을 시간</summary>
    const double ReadSeconds = 2.0;

    public static void Show(MainActivity host, MathProblem problem, IReadOnlyList<HintStep> steps, Action<PlaceHighlight>? onHighlight, Action closed)
    {
        var canvas = new BeadCanvas(host);
        var stepText = Ui.Text(host, "", 20f, AppTheme.Text, bold: true);
        var place = Ui.Text(host, "", 14f, AppTheme.Orange, bold: true, GravityFlags.Right | GravityFlags.CenterVertical);
        var equation = Ui.Text(host, "", 28f, AppTheme.Green, bold: true);
        var counter = Ui.Text(host, "", 14f, AppTheme.SubText, bold: true, GravityFlags.Left | GravityFlags.CenterVertical);
        int index = -1;
        bool autoPlay = false, open = true;
        RoundButton nextButton = null!, playButton = null!;

        void GoTo(int i)
        {
            if (i < 0 || i >= steps.Count) return;
            index = i;
            var step = steps[i];
            stepText.Text = step.Text;
            equation.Text = step.Equation ?? "";
            counter.Text = $"{i + 1} / {steps.Count}";
            place.Text = step.Highlight switch
            {
                PlaceHighlight.Ones => "지금은  일의 자리",
                PlaceHighlight.Tens => "지금은  십의 자리",
                _ => "",
            };
            canvas.ShowStep(step);
            onHighlight?.Invoke(step.Highlight);
            bool last = i == steps.Count - 1;
            nextButton.Enabled = !last;
            if (last) SetAutoPlay(false);
        }

        void Replay()
        {
            canvas.Restart();
            GoTo(0);
        }

        void SetAutoPlay(bool on)
        {
            if (on && index >= steps.Count - 1) Replay();
            autoPlay = on;
            playButton.Text = on ? "■ 멈춤" : "▶ 자동 재생";
            if (on) canvas.PostDelayed(AutoAdvance, 100);
        }

        void AutoAdvance()
        {
            if (!autoPlay || !open || index < 0) return;
            if (canvas.Elapsed >= BeadCanvas.Duration(steps[index]) + ReadSeconds) GoTo(index + 1);
            if (autoPlay) canvas.PostDelayed(AutoAdvance, 100);
        }

        Android.App.Dialog? d = null;
        nextButton = Ui.Button(host, "다음 ▶", AppTheme.BlueButton, 18f, () => GoTo(index + 1));
        playButton = Ui.Button(host, "▶ 자동 재생", AppTheme.PurpleButton, 16f, () => SetAutoPlay(!autoPlay));
        var replay = Ui.Button(host, "다시 보기", AppTheme.StartButton, 16f, Replay);
        var close = Ui.Button(host, "닫기", AppTheme.BackButton, 16f, () => d?.Dismiss());

        var head = new LinearLayout(host) { Orientation = Orientation.Horizontal };
        head.AddView(Ui.Text(host, $"{problem.Text} = ?", 20f, AppTheme.SubText, bold: true, GravityFlags.Left | GravityFlags.CenterVertical), Ui.Lp(0, -2, 1));
        head.AddView(place, Ui.Wrap());
        var canvasHost = new FrameLayout(host);
        canvasHost.SetBackgroundColor(AppTheme.Line);
        canvasHost.SetPadding(Ui.S(4), Ui.S(4), Ui.S(4), Ui.S(4));
        canvasHost.AddView(canvas, new FrameLayout.LayoutParams(-1, -1));
        var bottom = new LinearLayout(host) { Orientation = Orientation.Horizontal };
        bottom.SetGravity(GravityFlags.CenterVertical);
        bottom.AddView(counter, Ui.Lp(110, -2));
        bottom.AddView(Ui.Row(host, replay, playButton, nextButton, close), Ui.Lp(0, -2, 1));

        var column = new LinearLayout(host) { Orientation = Orientation.Vertical };
        column.AddView(head, Ui.Lp(-1, -2));
        column.AddView(stepText, Ui.Lp(-1, 90));
        column.AddView(canvasHost, Ui.Lp(-1, 0, 1));
        column.AddView(equation, Ui.Lp(-1, 64));
        column.AddView(bottom, Ui.Lp(-1, -2));
        column.LayoutParameters = new ViewGroup.LayoutParams(-1, Ui.S(700));

        canvas.Load(steps);
        d = Dialogs.Show(host, column, dismissed: () =>
        {
            open = false;
            onHighlight?.Invoke(PlaceHighlight.None);
            closed();
        }, widthPx: Ui.S(1040));
        canvas.Post(() => GoTo(0));
    }
}
