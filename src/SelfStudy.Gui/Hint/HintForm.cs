using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Hint;

/// <summary>
/// 구슬 힌트 창 (기획서 5장): 단계마다 설명 문구 + 구슬 애니메이션.
/// [다음] / [다시 보기] / [자동 재생 · 멈춤] / [닫기]. 단계의 자리(일/십)는 세로식 화면에 강조 (onHighlight)
/// </summary>
public sealed class HintForm : Form
{
    /// <summary>자동 재생: 한 단계가 끝난 뒤 읽을 시간</summary>
    const double ReadSeconds = 2.0;

    readonly IReadOnlyList<HintStep> steps;
    readonly Action<PlaceHighlight>? onHighlight;
    readonly BeadCanvas canvas = new() { Dock = DockStyle.Fill };
    readonly Label stepText = Ui.Label("", 22f, Theme.Text, bold: true);
    readonly Label place = Ui.Label("", 14f, Theme.Orange, bold: true, ContentAlignment.MiddleRight);
    readonly Label equation = Ui.Label("", 30f, Theme.Green, bold: true);
    readonly Label counter = Ui.Label("", 14f, Theme.SubText, bold: true, ContentAlignment.MiddleLeft);
    readonly Button nextButton;
    readonly Button playButton;
    readonly System.Windows.Forms.Timer autoTimer = new() { Interval = 100 };
    int index = -1;
    bool autoPlay;

    public HintForm(MathProblem problem, IReadOnlyList<HintStep> steps, Action<PlaceHighlight>? onHighlight = null)
    {
        this.steps = steps;
        this.onHighlight = onHighlight;
        AppBranding.Apply(this, "구슬 힌트");
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(Ui.S(1040), Ui.S(720));
        MinimumSize = new Size(Ui.S(700), Ui.S(520));
        BackColor = Theme.Background;
        Font = Theme.Body;
        KeyPreview = true;
        ShowInTaskbar = false;
        MinimizeBox = false;

        nextButton = Ui.Button("다음 ▶", Theme.Blue, 18f, (_, _) => Next());
        playButton = Ui.Button("▶ 자동 재생", Theme.Purple, 16f, (_, _) => SetAutoPlay(!autoPlay));
        var replay = Ui.Button("다시 보기", Theme.Orange, 16f, (_, _) => Replay());
        var close = Ui.Button("닫기", Theme.Gray, 16f, (_, _) => Close());

        var head = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = Ui.Label($"{problem.Text} = ?", 20f, Theme.SubText, bold: true, ContentAlignment.MiddleLeft);
        head.Controls.Add(title, 0, 0);
        place.AutoSize = true;
        head.Controls.Add(place, 1, 0);

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(110)));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.Controls.Add(counter, 0, 0);
        bottom.Controls.Add(Ui.CenteredRow(replay, playButton, nextButton, close), 1, 0);

        var canvasHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Ui.S(4)), BackColor = Theme.Line };
        canvasHost.Controls.Add(canvas);

        var layout = Ui.Stack(0, 0, 100, 0, 0);
        layout.Controls.Add(head, 0, 0);
        stepText.MinimumSize = new Size(0, Ui.S(90));
        layout.Controls.Add(stepText, 0, 1);
        layout.Controls.Add(canvasHost, 0, 2);
        equation.MinimumSize = new Size(0, Ui.S(64));
        layout.Controls.Add(equation, 0, 3);
        layout.Controls.Add(bottom, 0, 4);
        Controls.Add(layout);

        canvas.Load(steps);
        autoTimer.Tick += (_, _) => AutoAdvance();
        Shown += (_, _) => GoTo(0);
    }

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

    void Next() => GoTo(index + 1);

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
        if (on) autoTimer.Start(); else autoTimer.Stop();
    }

    void AutoAdvance()
    {
        if (!autoPlay || index < 0) return;
        if (canvas.Elapsed >= BeadCanvas.Duration(steps[index]) + ReadSeconds) Next();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Right: case Keys.Space: case Keys.Enter: Next(); return true;
            case Keys.Escape: Close(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        autoTimer.Stop();
        onHighlight?.Invoke(PlaceHighlight.None);
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) autoTimer.Dispose();
        base.Dispose(disposing);
    }
}
