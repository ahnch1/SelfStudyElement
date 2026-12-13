using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 세로식 (기획서 4.4): 자릿수를 맞춰 정렬, 답 칸은 자리마다 하나.
/// 입력은 일의 자리 → 십의 자리 순서 (처음 포커스는 일의 자리). 덧셈은 받아올림 메모 칸(누르면 1)
/// </summary>
public sealed class VerticalProblemView : ProblemView
{
    readonly int columns;
    readonly int?[] cells;
    readonly bool[] memo;
    int active;
    // 그릴 때 계산한 칸 위치 (마우스 클릭 판정용)
    RectangleF[] cellRects = [];
    RectangleF[] memoRects = [];

    public VerticalProblemView(MathProblem problem) : base(problem)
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
            int first = Array.FindIndex(cells, c => c is not null);
            if (first < 0) return null;
            int value = 0;
            for (int i = first; i < columns; i++)
            {
                if (cells[i] is not { } d) return null; // 사이가 빈 칸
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

    protected override void PaintProblem(Graphics g, RectangleF card)
    {
        float memoH = HasMemo ? 0.62f : 0f;
        float rowsTotal = memoH + 1f + 1f + 0.3f + 1.25f;
        float cs = Math.Min(card.Width * 0.8f / (columns + 1.3f), card.Height * 0.86f / rowsTotal);
        float gridW = (columns + 1.3f) * cs;
        float x0 = card.X + (card.Width - gridW) / 2f + 1.3f * cs; // 첫 자리 칸의 왼쪽
        float y = card.Y + (card.Height - rowsTotal * cs) / 2f;
        RectangleF Col(int c, float top, float h) => new(x0 + c * cs, top, cs, h);

        // 강조 자리 (구슬 힌트와 연동)
        int hl = Highlight switch { PlaceHighlight.Ones => columns - 1, PlaceHighlight.Tens => columns - 2, _ => -1 };
        if (hl >= 0)
        {
            using var hb = new SolidBrush(Theme.Highlight);
            g.FillRectangle(hb, Col(hl, y + memoH * cs, rowsTotal * cs - memoH * cs));
        }

        // 받아올림 메모 칸
        memoRects = new RectangleF[columns];
        if (HasMemo)
        {
            using var mf = Theme.PixelFont(cs * 0.38f, bold: true);
            for (int c = 0; c < columns - 1; c++)
            {
                float m = cs * 0.5f;
                var r = new RectangleF(x0 + c * cs + (cs - m) / 2f, y + cs * 0.04f, m, m);
                memoRects[c] = r;
                using var pen = new Pen(Theme.CarryBorder, Math.Max(2f, cs * 0.04f)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                if (memo[c]) DrawCentered(g, "1", mf, Theme.Orange, r);
            }
            y += memoH * cs;
        }

        using var font = Theme.PixelFont(cs * 0.72f, bold: true);
        for (int c = 0; c < columns; c++)
        {
            int fromRight = columns - 1 - c;
            if (DigitAt(Problem.A, fromRight) is { } da) DrawCentered(g, da.ToString(), font, Theme.Text, Col(c, y, cs));
            if (DigitAt(Problem.B, fromRight) is { } db) DrawCentered(g, db.ToString(), font, Theme.Text, Col(c, y + cs, cs));
        }
        DrawCentered(g, Problem.Symbol, font, Theme.Text, new RectangleF(x0 - 1.2f * cs, y + cs, cs, cs));
        y += 2 * cs;
        using (var pen = new Pen(Theme.Text, Math.Max(2f, cs * 0.06f)))
            g.DrawLine(pen, x0 - 1.2f * cs, y + 0.15f * cs, x0 + columns * cs, y + 0.15f * cs);
        y += 0.3f * cs;

        cellRects = new RectangleF[columns];
        for (int c = 0; c < columns; c++)
        {
            var r = Col(c, y, cs * 1.15f);
            r.Inflate(-cs * 0.08f, -cs * 0.08f);
            cellRects[c] = r;
            DrawInputBox(g, r, c == active);
            if (cells[c] is { } d) DrawCentered(g, d.ToString(), font, AnswerColor, r);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Locked) return;
        for (int c = 0; c < cellRects.Length; c++)
            if (cellRects[c].Contains(e.Location)) { active = c; Invalidate(); return; }
        for (int c = 0; c < memoRects.Length; c++)
            if (!memoRects[c].IsEmpty && memoRects[c].Contains(e.Location)) { memo[c] = !memo[c]; Invalidate(); return; }
    }
}
