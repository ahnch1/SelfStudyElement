using Android.Content;
using Android.Graphics;
using Android.Views;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

public enum AnswerMark { None, Correct, Wrong }

/// <summary>문제 한 개를 크게 보여 주고 답을 받는 뷰 (Windows ProblemView: 가로식 · 세로식 공통)</summary>
public abstract class ProblemView(Context c, MathProblem problem) : PaintedView(c)
{
    PlaceHighlight highlight;
    AnswerMark mark;

    public MathProblem Problem { get; } = problem;

    /// <summary>구슬 힌트와 연동: 지금 보는 자리 (세로식에서 칸 강조)</summary>
    public PlaceHighlight Highlight { get => highlight; set { highlight = value; Invalidate(); } }

    public AnswerMark Mark { get => mark; set { mark = value; Invalidate(); } }

    /// <summary>맞힌 뒤에는 입력을 받지 않음</summary>
    public bool Locked { get; set; }

    /// <summary>써 넣은 답 (비었거나 칸이 덜 찼으면 null)</summary>
    public abstract int? Answer { get; }
    public abstract void TypeDigit(int digit);
    public abstract void Backspace();
    public abstract void ClearAnswer();

    /// <summary>답을 칸에 채워 보여 줌 (맞힌 문제를 다시 볼 때)</summary>
    public abstract void ShowAnswer(int value);

    protected Color MarkColor => mark switch
    {
        AnswerMark.Correct => AppTheme.Green,
        AnswerMark.Wrong => AppTheme.Orange,
        _ => AppTheme.ProblemBorder,
    };

    protected Color AnswerColor => mark == AnswerMark.Correct ? AppTheme.Green : AppTheme.Blue;

    protected override void OnDraw(Canvas g)
    {
        var card = new RectF(Ui.S(8), Ui.S(8), Width - Ui.S(8), Height - Ui.S(10));
        if (card.Width() < 40 || card.Height() < 40) return;
        Ui.DrawCard(g, card, MarkColor, Ui.Sf(mark == AnswerMark.None ? 4 : 6));
        PaintProblem(g, card);
    }

    protected abstract void PaintProblem(Canvas g, RectF card);

    /// <summary>입력 칸 (둥근 네모, 지금 칸은 파란 빛)</summary>
    protected void DrawInputBox(Canvas g, RectF r, bool active)
    {
        bool on = active && !Locked;
        using var path = Ui.RoundRect(r, Math.Min(Ui.Sf(12), r.Height() * 0.2f));
        if (on) using (var glow = Ui.Stroke(AppTheme.WithAlpha(AppTheme.AnswerActiveBorder, 70), Ui.Sf(10))) g.DrawPath(path, glow);
        using (var fill = Ui.Fill(on ? AppTheme.AnswerActiveBack : AppTheme.Card)) g.DrawPath(path, fill);
        using var pen = Ui.Stroke(on ? AppTheme.AnswerActiveBorder : AppTheme.AnswerBorder, Ui.Sf(on ? 4 : 3));
        g.DrawPath(path, pen);
    }

    public static ProblemView Create(Context c, MathProblem p) =>
        p.Layout == ProblemLayout.Vertical ? new VerticalProblemView(c, p) : new HorizontalProblemView(c, p);
}

/// <summary>가로식: 27 + 15 = [   ] (숫자를 바로 입력)</summary>
public sealed class HorizontalProblemView(Context c, MathProblem problem) : ProblemView(c, problem)
{
    const int MaxDigits = 3;
    string input = "";

    public override int? Answer => input.Length == 0 ? null : int.Parse(input);

    public override void TypeDigit(int digit)
    {
        if (Locked || input.Length >= MaxDigits) return;
        input = input == "0" ? digit.ToString() : input + digit;
        Invalidate();
    }

    public override void Backspace()
    {
        if (Locked || input.Length == 0) return;
        input = input[..^1];
        Invalidate();
    }

    public override void ClearAnswer() { if (!Locked) { input = ""; Invalidate(); } }

    public override void ShowAnswer(int value) { input = value.ToString(); Invalidate(); }

    protected override void PaintProblem(Canvas g, RectF card)
    {
        string left = $"{Problem.A} {Problem.Symbol} {Problem.B} = ";
        using var font = Ui.TextPaint(AppTheme.Text, card.Height() * 0.32f, bold: true);
        float leftW, boxW, boxH;
        while (true)
        {
            float px = font.TextSize;
            leftW = font.MeasureText(left);
            boxW = font.MeasureText("000") + px * 0.3f;
            boxH = px * 1.35f;
            if (leftW + boxW < card.Width() * 0.9f || px < 12) break;
            font.TextSize = px * 0.9f;
        }
        float x = card.CenterX() - (leftW + boxW) / 2, cy = card.CenterY();
        Ui.DrawCentered(g, left, font, new RectF(x, cy - boxH / 2, x + leftW, cy + boxH / 2));
        var box = new RectF(x + leftW, cy - boxH / 2, x + leftW + boxW, cy + boxH / 2);
        DrawInputBox(g, box, active: true);
        font.Color = AnswerColor;
        Ui.DrawCentered(g, input, font, box);
    }
}

/// <summary>
/// 세로식 (기획서 4.4): 자릿수를 맞춰 정렬, 답 칸은 자리마다 하나. 입력은 일의 자리 → 십의 자리 순서.
/// 덧셈은 받아올림 메모 칸(누르면 1). 칸을 누르면 그 칸에 씀
/// </summary>
public sealed class VerticalProblemView : ProblemView
{
    readonly int columns;
    readonly int?[] cells;
    readonly bool[] memo;
    int active;
    RectF[] cellRects = [];
    RectF?[] memoRects = [];

    public VerticalProblemView(Context c, MathProblem problem) : base(c, problem)
    {
        columns = problem.Columns;
        cells = new int?[columns];
        memo = new bool[columns];
        active = columns - 1;
    }

    bool HasMemo => Problem.Op == MathOp.Add && columns > 1;

    public override int? Answer
    {
        get
        {
            int first = Array.FindIndex(cells, x => x is not null);
            if (first < 0) return null;
            int value = 0;
            for (int i = first; i < columns; i++)
            {
                if (cells[i] is not { } d) return null;
                value = value * 10 + d;
            }
            return value;
        }
    }

    public override void TypeDigit(int digit)
    {
        if (Locked) return;
        cells[active] = digit;
        if (active > 0) active--;
        Invalidate();
    }

    public override void Backspace()
    {
        if (Locked) return;
        if (cells[active] is null && active < columns - 1) active++;
        cells[active] = null;
        Invalidate();
    }

    public override void ClearAnswer()
    {
        if (Locked) return;
        Array.Clear(cells);
        active = columns - 1;
        Invalidate();
    }

    public override void ShowAnswer(int value)
    {
        for (int col = 0; col < columns; col++) cells[columns - 1 - col] = DigitAt(value, col);
        active = 0;
        Invalidate();
    }

    static int? DigitAt(int number, int columnFromRight)
    {
        string s = number.ToString();
        int i = s.Length - 1 - columnFromRight;
        return i >= 0 ? s[i] - '0' : null;
    }

    protected override void PaintProblem(Canvas g, RectF card)
    {
        float memoH = HasMemo ? 0.62f : 0f, rowsTotal = memoH + 1f + 1f + 0.3f + 1.25f;
        float cs = Math.Min(card.Width() * 0.8f / (columns + 1.3f), card.Height() * 0.86f / rowsTotal);
        float gridW = (columns + 1.3f) * cs;
        float x0 = card.Left + (card.Width() - gridW) / 2f + 1.3f * cs;
        float y = card.Top + (card.Height() - rowsTotal * cs) / 2f;
        RectF Col(int col, float top, float h) => new(x0 + col * cs, top, x0 + (col + 1) * cs, top + h);

        int hl = Highlight switch { PlaceHighlight.Ones => columns - 1, PlaceHighlight.Tens => columns - 2, _ => -1 };
        if (hl >= 0) using (var hb = Ui.Fill(AppTheme.Highlight)) g.DrawRect(Col(hl, y + memoH * cs, rowsTotal * cs - memoH * cs), hb);

        memoRects = new RectF?[columns];
        if (HasMemo)
        {
            using var mf = Ui.TextPaint(AppTheme.Orange, cs * 0.38f, bold: true);
            using var pen = Ui.Stroke(AppTheme.CarryBorder, Math.Max(2f, cs * 0.04f));
            pen.StrokeCap = Paint.Cap.Butt;
            pen.SetPathEffect(new DashPathEffect([cs * 0.08f, cs * 0.06f], 0));
            for (int col = 0; col < columns - 1; col++)
            {
                float m = cs * 0.5f, mx = x0 + col * cs + (cs - m) / 2f, my = y + cs * 0.04f;
                var r = new RectF(mx, my, mx + m, my + m);
                memoRects[col] = r;
                g.DrawRect(r, pen);
                if (memo[col]) Ui.DrawCentered(g, "1", mf, r);
            }
            y += memoH * cs;
        }

        using var font = Ui.TextPaint(AppTheme.Text, cs * 0.72f, bold: true);
        for (int col = 0; col < columns; col++)
        {
            int fromRight = columns - 1 - col;
            if (DigitAt(Problem.A, fromRight) is { } da) Ui.DrawCentered(g, da.ToString(), font, Col(col, y, cs));
            if (DigitAt(Problem.B, fromRight) is { } db) Ui.DrawCentered(g, db.ToString(), font, Col(col, y + cs, cs));
        }
        Ui.DrawCentered(g, Problem.Symbol, font, new RectF(x0 - 1.2f * cs, y + cs, x0 - 0.2f * cs, y + 2 * cs));
        y += 2 * cs;
        using (var line = Ui.Stroke(AppTheme.Text, Math.Max(2f, cs * 0.06f))) g.DrawLine(x0 - 1.2f * cs, y + 0.15f * cs, x0 + columns * cs, y + 0.15f * cs, line);
        y += 0.3f * cs;

        cellRects = new RectF[columns];
        font.Color = AnswerColor;
        for (int col = 0; col < columns; col++)
        {
            var r = Col(col, y, cs * 1.15f);
            r.Inset(cs * 0.08f, cs * 0.08f);
            cellRects[col] = r;
            DrawInputBox(g, r, col == active);
            if (cells[col] is { } d) Ui.DrawCentered(g, d.ToString(), font, r);
        }
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e?.Action != MotionEventActions.Down || Locked) return base.OnTouchEvent(e);
        float x = e.GetX(), y = e.GetY();
        for (int col = 0; col < cellRects.Length; col++)
            if (cellRects[col].Contains(x, y)) { active = col; Invalidate(); return true; }
        for (int col = 0; col < memoRects.Length; col++)
            if (memoRects[col] is { } r && r.Contains(x, y)) { memo[col] = !memo[col]; Invalidate(); return true; }
        return base.OnTouchEvent(e);
    }
}
