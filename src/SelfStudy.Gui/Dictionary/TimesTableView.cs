using System.Drawing.Drawing2D;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Dictionary;

/// <summary>
/// 구구단 그림: Dan 이 2~9 이면 그 단 아홉 줄 (3 × 4 = 12 와 3 + 3 + 3 + 3),
/// 0 이면 곱셈표 (가로 · 세로 1~9, 누른 칸의 줄과 칸을 강조)
/// </summary>
public sealed class TimesTableView : Control
{
    int dan = 2;
    (int Row, int Col)? picked;

    public TimesTableView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Background;
    }

    /// <summary>2~9 = 그 단, 0 = 곱셈표</summary>
    public int Dan
    {
        get => dan;
        set { dan = value; picked = null; Invalidate(); }
    }

    const TextFormatFlags Middle = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var card = new RectangleF(Ui.S(8), Ui.S(4), Width - Ui.S(20), Height - Ui.S(14));
        if (card.Width < 100 || card.Height < 100) return;
        Ui.DrawCard(g, card, Theme.Line, Ui.S(3));
        if (dan == 0) DrawGrid(g, RectangleF.Inflate(card, -Ui.S(16), -Ui.S(16)));
        else DrawDan(g, RectangleF.Inflate(card, -Ui.S(24), -Ui.S(12)));
    }

    void DrawDan(Graphics g, RectangleF r)
    {
        var rows = TimesTable.Rows(dan);
        float h = r.Height / (rows.Count + 1.3f);
        using var titleFont = Theme.PixelFont(h * 0.75f, bold: true);
        using var lineFont = Theme.PixelFont(h * 0.58f, bold: true);
        using var addFont = Theme.PixelFont(h * 0.36f);
        TextRenderer.DrawText(g, $"{dan}단", titleFont, Rectangle.Round(new RectangleF(r.X, r.Y, r.Width, h * 1.2f)), Theme.Orange, Middle | TextFormatFlags.HorizontalCenter);
        float y = r.Y + h * 1.3f;
        foreach (var row in rows)
        {
            var line = new RectangleF(r.X, y, r.Width, h);
            if (row.Times % 2 == 0)
                using (var b = new SolidBrush(Color.FromArgb(70, Theme.Line))) g.FillRectangle(b, line);
            float split = r.X + r.Width * 0.42f;
            TextRenderer.DrawText(g, $"{row.Dan} × {row.Times} =", lineFont, Rectangle.Round(new RectangleF(r.X, y, split - r.X - Ui.S(80), h)), Theme.Text, Middle | TextFormatFlags.Right);
            TextRenderer.DrawText(g, row.Product.ToString(), lineFont, Rectangle.Round(new RectangleF(split - Ui.S(76), y, Ui.S(96), h)), Theme.Blue, Middle | TextFormatFlags.Right);
            TextRenderer.DrawText(g, row.Addition, addFont, Rectangle.Round(new RectangleF(split + Ui.S(48), y, r.Right - split - Ui.S(48), h)), Theme.SubText, Middle | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            y += h;
        }
    }

    RectangleF gridArea;

    void DrawGrid(Graphics g, RectangleF r)
    {
        float cell = Math.Min(r.Width, r.Height) / 10f;
        gridArea = new RectangleF(r.X + (r.Width - cell * 10) / 2f, r.Y + (r.Height - cell * 10) / 2f, cell * 10, cell * 10);
        using var font = Theme.PixelFont(cell * 0.38f, bold: true);
        using var pen = new Pen(Theme.Line, 1f);
        for (int row = 0; row <= 9; row++)
            for (int col = 0; col <= 9; col++)
            {
                var c = new RectangleF(gridArea.X + col * cell, gridArea.Y + row * cell, cell, cell);
                bool head = row == 0 || col == 0;
                bool lit = picked is { } p && ((row == p.Row && col <= p.Col) || (col == p.Col && row <= p.Row));
                bool target = picked is { } q && row == q.Row && col == q.Col;
                var back = target ? Theme.Orange : lit ? Theme.Highlight : head ? Theme.Lighten(Theme.Blue, 0.6f) : Theme.Card;
                using (var b = new SolidBrush(back)) g.FillRectangle(b, c);
                g.DrawRectangle(pen, c.X, c.Y, c.Width, c.Height);
                string text = row == 0 && col == 0 ? "×" : row == 0 ? col.ToString() : col == 0 ? row.ToString() : (row * col).ToString();
                TextRenderer.DrawText(g, text, font, Rectangle.Round(c), target ? Color.White : head ? Theme.Blue : Theme.Text, Middle | TextFormatFlags.HorizontalCenter);
            }
        if (picked is { } s)
        {
            using var f = Theme.PixelFont(cell * 0.4f, bold: true);
            TextRenderer.DrawText(g, $"{s.Row} × {s.Col} = {s.Row * s.Col}", f, Rectangle.Round(new RectangleF(gridArea.Right + Ui.S(8), gridArea.Y, Width - gridArea.Right - Ui.S(24), cell * 2)), Theme.Orange, Middle | TextFormatFlags.Left | TextFormatFlags.WordBreak);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (dan != 0 || gridArea.Width <= 0) return;
        float cell = gridArea.Width / 10f;
        int col = (int)((e.X - gridArea.X) / cell), row = (int)((e.Y - gridArea.Y) / cell);
        picked = row is >= 1 and <= 9 && col is >= 1 and <= 9 ? (row, col) : null;
        Invalidate();
    }
}
