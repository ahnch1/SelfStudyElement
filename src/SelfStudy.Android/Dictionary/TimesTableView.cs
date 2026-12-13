using Android.Content;
using Android.Graphics;
using Android.Views;
using SelfStudy.Core.Arithmetic;

namespace SelfStudy.Droid;

/// <summary>
/// 구구단 그림 (Windows TimesTableView): Dan 이 2~9 이면 그 단 아홉 줄 (3 × 4 = 12 와 3 + 3 + 3 + 3),
/// 0 이면 곱셈표 (누른 칸의 줄과 칸을 강조)
/// </summary>
public sealed class TimesTableView(Context c) : PaintedView(c)
{
    int dan = 2;
    (int Row, int Col)? picked;
    RectF gridArea = new();

    public int Dan
    {
        get => dan;
        set { dan = value; picked = null; Invalidate(); }
    }

    protected override void OnDraw(Canvas g)
    {
        var card = new RectF(Ui.Sf(8), Ui.Sf(4), Width - Ui.Sf(12), Height - Ui.Sf(10));
        if (card.Width() < 100 || card.Height() < 100) return;
        Ui.DrawCard(g, card, AppTheme.Line, Ui.Sf(3));
        if (dan == 0) DrawGrid(g, Inset(card, Ui.Sf(16)));
        else DrawDan(g, Inset(card, Ui.Sf(20)));
    }

    static RectF Inset(RectF r, float d) => new(r.Left + d, r.Top + d, r.Right - d, r.Bottom - d);

    static Paint AlignLeft(Paint p) { p.TextAlign = Paint.Align.Left; return p; }
    static Paint AlignRight(Paint p) { p.TextAlign = Paint.Align.Right; return p; }

    void DrawDan(Canvas g, RectF r)
    {
        var rows = TimesTable.Rows(dan);
        float h = r.Height() / (rows.Count + 1.3f);
        using var title = Ui.TextPaint(AppTheme.Orange, h * 0.75f, bold: true);
        using var line = AlignRight(Ui.TextPaint(AppTheme.Text, h * 0.58f, bold: true));
        using var product = AlignRight(Ui.TextPaint(AppTheme.Blue, h * 0.58f, bold: true));
        using var add = AlignLeft(Ui.TextPaint(AppTheme.SubText, h * 0.36f));
        using var stripe = Ui.Fill(AppTheme.WithAlpha(AppTheme.Line, 70));
        Ui.DrawCentered(g, $"{dan}단", title, new RectF(r.Left, r.Top, r.Right, r.Top + h * 1.2f));
        float y = r.Top + h * 1.3f, split = r.Left + r.Width() * 0.42f;
        foreach (var row in rows)
        {
            if (row.Times % 2 == 0) g.DrawRect(r.Left, y, r.Right, y + h, stripe);
            Ui.DrawCentered(g, $"{row.Dan} × {row.Times} =", line, new RectF(r.Left, y, split - Ui.Sf(80), y + h));
            Ui.DrawCentered(g, row.Product.ToString(), product, new RectF(split - Ui.Sf(76), y, split + Ui.Sf(20), y + h));
            Ui.DrawCentered(g, row.Addition, add, new RectF(split + Ui.Sf(48), y, r.Right, y + h));
            y += h;
        }
    }

    void DrawGrid(Canvas g, RectF r)
    {
        float cell = Math.Min(r.Width(), r.Height()) / 10f;
        float gx = r.Left + (r.Width() - cell * 10) / 2f, gy = r.Top + (r.Height() - cell * 10) / 2f;
        gridArea = new RectF(gx, gy, gx + cell * 10, gy + cell * 10);
        using var line = Ui.Stroke(AppTheme.Line, Math.Max(1, Ui.Sf(1)));
        for (int row = 0; row <= 9; row++)
            for (int col = 0; col <= 9; col++)
            {
                var c = new RectF(gx + col * cell, gy + row * cell, gx + (col + 1) * cell, gy + (row + 1) * cell);
                bool head = row == 0 || col == 0;
                bool lit = picked is { } p && ((row == p.Row && col <= p.Col) || (col == p.Col && row <= p.Row));
                bool target = picked is { } q && row == q.Row && col == q.Col;
                var back = target ? AppTheme.Orange : lit ? AppTheme.Highlight : head ? AppTheme.Lighten(AppTheme.Blue, 0.6f) : AppTheme.Card;
                using (var b = Ui.Fill(back)) g.DrawRect(c, b);
                g.DrawRect(c, line);
                string text = row == 0 && col == 0 ? "×" : row == 0 ? col.ToString() : col == 0 ? row.ToString() : (row * col).ToString();
                using var t = Ui.TextPaint(target ? Android.Graphics.Color.White : head ? AppTheme.Blue : AppTheme.Text, cell * 0.38f, bold: true);
                Ui.DrawCentered(g, text, t, c);
            }
        if (picked is { } s)
        {
            using var t = AlignLeft(Ui.TextPaint(AppTheme.Orange, cell * 0.4f, bold: true));
            Ui.DrawCentered(g, $"{s.Row} × {s.Col} = {s.Row * s.Col}", t, new RectF(gridArea.Right + Ui.Sf(12), gy, Width, gy + cell * 2));
        }
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e is null || dan != 0 || gridArea.Width() <= 0) return base.OnTouchEvent(e);
        if (e.Action != MotionEventActions.Down) return true;
        float cell = gridArea.Width() / 10f;
        int col = (int)((e.GetX() - gridArea.Left) / cell), row = (int)((e.GetY() - gridArea.Top) / cell);
        picked = row is >= 1 and <= 9 && col is >= 1 and <= 9 && e.GetX() >= gridArea.Left && e.GetY() >= gridArea.Top ? (row, col) : null;
        Invalidate();
        return true;
    }
}
