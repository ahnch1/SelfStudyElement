using System.Drawing.Drawing2D;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 문제 진행 표시: ★ 한 번에 맞힘 · ☆ 다시 풀어 맞힘 · △ 넘어감 · ○ 아직.
/// 지금 보는 문제는 파란 동그라미 바탕 + 아래 ▲. 표시를 누르면 그 문제로 (ProblemClicked)
/// </summary>
public sealed class ProgressDots : Control
{
    MathSession? session;
    readonly List<Rectangle> cells = [];

    public event Action<int>? ProblemClicked;

    public ProgressDots()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = Ui.S(48);
        Cursor = Cursors.Hand;
    }

    public void SetSession(MathSession s)
    {
        session = s;
        Invalidate();
    }

        protected override void OnPaint(PaintEventArgs e)
    {
        cells.Clear();
        if (session is null || session.Count == 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int markH = Height - Ui.S(12);
        int cell = Math.Min(Ui.S(34), Math.Max(Ui.S(14), Width / session.Count));
        int x = Width - cell * session.Count; // 오른쪽 정렬
        using var font = Theme.PixelFont(cell * 0.45f, bold: true);
        using var arrowFont = Theme.PixelFont(Ui.S(10), bold: true);
        const TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

        for (int i = 0; i < session.Count; i++)
        {
            var r = session.Records[i];
            var box = new Rectangle(x + i * cell, 0, cell, markH);
            cells.Add(new Rectangle(box.X, 0, box.Width, Height));
            bool current = i == session.Index;
            int d = Math.Min(box.Width, box.Height) - Ui.S(6);
            var circle = new Rectangle(box.X + (box.Width - d) / 2, box.Y + (box.Height - d) / 2, d, d);

            Color? fill = current ? Theme.DotActive : r.Solved ? Theme.DotDone : r.Skipped ? Theme.Gray : null;
            if (fill is { } f)
            {
                using var b = new SolidBrush(f);
                g.FillEllipse(b, circle);
                if (current)
                {
                    using var ring = new Pen(Color.White, Ui.S(2));
                    g.DrawEllipse(ring, Rectangle.Inflate(circle, -Ui.S(3), -Ui.S(3)));
                    using var outer = new Pen(Theme.Lighten(Theme.DotActive, 0.5f), Ui.S(2));
                    g.DrawEllipse(outer, Rectangle.Inflate(circle, Ui.S(2), Ui.S(2)));
                    TextRenderer.DrawText(g, "▲", arrowFont, new Rectangle(box.X, markH - Ui.S(1), box.Width, Height - markH + Ui.S(1)), Theme.DotActive, center);
                }
                string mark = r.FirstTry ? "★" : r.Solved ? "☆" : r.Skipped ? "△" : "";
                if (mark.Length > 0) TextRenderer.DrawText(g, mark, font, box, Color.White, center);
            }
            else
            {
                using var pen = new Pen(Theme.DotPending, Ui.S(2));
                g.DrawEllipse(pen, circle);
            }
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int i = cells.FindIndex(c => c.Contains(e.Location));
        if (i >= 0) ProblemClicked?.Invoke(i);
    }
}
