using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using SelfStudy.Core.Arithmetic;
using Color = Android.Graphics.Color;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>숫자 키패드 (Windows NumberPad): 7 8 9 / 4 5 6 / 1 2 3 / ← 0 확인</summary>
public sealed class NumberPad : LinearLayout
{
    public event Action<int>? DigitPressed;
    public event Action? BackPressed;
    public event Action? EnterPressed;

    public NumberPad(Context c) : base(c)
    {
        Orientation = Orientation.Vertical;
        int[][] rows = [[7, 8, 9], [4, 5, 6], [1, 2, 3]];
        foreach (var r in rows)
        {
            var line = new LinearLayout(c) { Orientation = Orientation.Horizontal };
            foreach (int d in r) line.AddView(Key(c, d.ToString(), AppTheme.KeyNumber, 26f, () => DigitPressed?.Invoke(d)), KeyLp());
            AddView(line);
        }
        var last = new LinearLayout(c) { Orientation = Orientation.Horizontal };
        last.AddView(Key(c, "←", AppTheme.KeyBack, 24f, () => BackPressed?.Invoke()), KeyLp());
        last.AddView(Key(c, "0", AppTheme.KeyNumber, 26f, () => DigitPressed?.Invoke(0)), KeyLp());
        last.AddView(Key(c, "확인", AppTheme.KeyConfirm, 19f, () => EnterPressed?.Invoke()), KeyLp());
        AddView(last);
    }

    static LayoutParams KeyLp() => Ui.Lp(92, 80, 0, 5);

    static RoundButton Key(Context c, string text, ButtonStyle style, float pt, Action press)
    {
        var b = Ui.Button(c, text, style, pt, press);
        b.PadH = b.PadV = 0;
        return b;
    }
}

/// <summary>
/// 문제 진행 표시 (Windows ProgressDots): ★ 한 번에 맞힘 · ☆ 다시 풀어 맞힘 · △ 넘어감 · ○ 아직.
/// 지금 보는 문제는 파란 동그라미 + 아래 ▲. 누르면 그 문제로 (ProblemClicked)
/// </summary>
public sealed class ProgressDots(Context c) : PaintedView(c)
{
    MathSession? session;
    readonly List<RectF> cells = [];

    public event Action<int>? ProblemClicked;

    public void SetSession(MathSession s) { session = s; Invalidate(); }

    protected override void OnDraw(Canvas g)
    {
        cells.Clear();
        if (session is null || session.Count == 0) return;
        float markH = Height - Ui.S(12);
        float cell = Math.Min(Ui.S(34), Math.Max(Ui.S(14), (float)Width / session.Count));
        float x = Width - cell * session.Count;
        using var font = Ui.TextPaint(Color.White, cell * 0.45f, bold: true);
        using var arrow = Ui.TextPaint(AppTheme.DotActive, Ui.Sf(10), bold: true);
        for (int i = 0; i < session.Count; i++)
        {
            var r = session.Records[i];
            var box = new RectF(x + i * cell, 0, x + (i + 1) * cell, markH);
            cells.Add(new RectF(box.Left, 0, box.Right, Height));
            bool current = i == session.Index;
            float d = Math.Min(box.Width(), box.Height()) - Ui.S(6), cx = box.CenterX(), cy = box.CenterY();
            Color? fill = current ? AppTheme.DotActive : r.Solved ? AppTheme.DotDone : r.Skipped ? AppTheme.Gray : null;
            if (fill is { } f)
            {
                using (var b = Ui.Fill(f)) g.DrawCircle(cx, cy, d / 2, b);
                if (current)
                {
                    using (var ring = Ui.Stroke(Color.White, Ui.Sf(2))) g.DrawCircle(cx, cy, d / 2 - Ui.S(3), ring);
                    using (var outer = Ui.Stroke(AppTheme.Lighten(AppTheme.DotActive, 0.5f), Ui.Sf(2))) g.DrawCircle(cx, cy, d / 2 + Ui.S(2), outer);
                    Ui.DrawCentered(g, "▲", arrow, new RectF(box.Left, markH - Ui.S(1), box.Right, Height));
                }
                string mark = r.FirstTry ? "★" : r.Solved ? "☆" : r.Skipped ? "△" : "";
                if (mark.Length > 0) Ui.DrawCentered(g, mark, font, box);
            }
            else using (var pen = Ui.Stroke(AppTheme.DotPending, Ui.Sf(2))) g.DrawCircle(cx, cy, d / 2, pen);
        }
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e?.Action == MotionEventActions.Down) return true;
        if (e?.Action != MotionEventActions.Up) return base.OnTouchEvent(e);
        int i = cells.FindIndex(r => r.Contains(e.GetX(), e.GetY()));
        if (i >= 0) ProblemClicked?.Invoke(i);
        return true;
    }
}

/// <summary>
/// 수학 연습 설정 표 (Windows MathOptionsGrid, 기획서 4.1): 연산 · 자릿수 · 표시 방식 · 받아올림 · 문제 수.
/// 줄 이름 칸 + 같은 크기 선택 버튼 (고른 것 = 파랑)
/// </summary>
public sealed class MathOptionsGrid : LinearLayout
{
    readonly List<RoundButton> buttons = [];

    public MathOptions Options { get; private set; }

    public MathOptionsGrid(Context c, MathOptions options) : base(c)
    {
        Orientation = Orientation.Vertical;
        Options = options.Normalize();
        AddRow("연산", [("덧셈", MathOperation.Add), ("뺄셈", MathOperation.Subtract), ("섞어서", MathOperation.Mixed)], Options.Operation, v => Options = Options with { Operation = v });
        AddRow("자릿수", [("한 자리", DigitMode.One), ("두 자리", DigitMode.Two), ("섞어서", DigitMode.Mixed)], Options.Digits, v => Options = Options with { Digits = v });
        AddRow("표시 방식", [("가로식", SelfStudy.Core.Arithmetic.LayoutMode.Horizontal), ("세로식", SelfStudy.Core.Arithmetic.LayoutMode.Vertical), ("번갈아", SelfStudy.Core.Arithmetic.LayoutMode.Alternate)], Options.Layout, v => Options = Options with { Layout = v });
        AddRow("받아올림·받아내림", [("없음", CarryMode.None), ("있음", CarryMode.With), ("섞어서", CarryMode.Mixed)], Options.Carry, v => Options = Options with { Carry = v });
        AddRow("문제 수", MathOptions.CountChoices.Select(n => ($"{n}문제", n)).ToArray(), Options.Count, v => Options = Options with { Count = v });
        int w = Ui.S(120);
        foreach (var b in buttons) { b.Measure(0, 0); w = Math.Max(w, b.MeasuredWidth); }
        foreach (var b in buttons) b.MinWidthPx = w;
    }

    static ButtonStyle Off => new(AppTheme.Card, AppTheme.Line, AppTheme.Text);

    void AddRow<T>(string title, (string Text, T Value)[] choices, T selected, Action<T> onPick)
    {
        var row = new LinearLayout(Context) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        row.AddView(Ui.Text(Context!, title, 16f, AppTheme.Text, bold: true, GravityFlags.Right | GravityFlags.CenterVertical), Ui.Lp(230, -2, 0, 4));
        var group = new List<RoundButton>();
        foreach (var (text, value) in choices)
        {
            RoundButton? b = null;
            b = Ui.Button(Context!, text, EqualityComparer<T>.Default.Equals(value, selected) ? AppTheme.BlueButton : Off, 15f, () =>
            {
                foreach (var other in group) other.Style = ReferenceEquals(other, b) ? AppTheme.BlueButton : Off;
                onPick(value);
            });
            group.Add(b);
            buttons.Add(b);
            row.AddView(b, Ui.Wrap(4));
        }
        AddView(row);
    }
}
