using System.Drawing.Drawing2D;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Today;

/// <summary>
/// 오늘의 학습 달력: 한 달 칸마다 그날 진행 상황.
/// 초록 = 모두 완료, 주황 = 진행중이 있음, 칸 아래 숫자 = 학습 개수, 오늘은 파란 테두리.
/// ◀ ▶ 로 달을 넘기고, 날짜를 누르면 DayClicked
/// </summary>
public sealed class StudyCalendarView : Control
{
    static readonly string[] WeekDays = ["일", "월", "화", "수", "목", "금", "토"];

    readonly StudyRecord data;
    DateTime month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    Rectangle prevRect, nextRect;
    readonly Dictionary<DateTime, Rectangle> dayRects = [];
    DateTime? hover;

    public event Action<DateTime>? DayClicked;

    public StudyCalendarView(StudyRecord data)
    {
        this.data = data;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Background;
        Size = new Size(Ui.S(340), Ui.S(300));
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var card = new RectangleF(Ui.S(2), Ui.S(2), Width - Ui.S(8), Height - Ui.S(9));
        Ui.DrawCard(g, card, Theme.Line, Ui.S(2));

        int pad = Ui.S(8);
        var inner = Rectangle.Round(RectangleF.Inflate(card, -pad, -pad));
        int headerH = Ui.S(30), weekH = Ui.S(20);
        int cellW = inner.Width / 7, cellH = (inner.Height - headerH - weekH) / 6;
        const TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        // 머리: ◀ 2026년 12월 ▶
        using var headFont = Theme.PixelFont(Ui.S(16), bold: true);
        prevRect = new Rectangle(inner.X, inner.Y, Ui.S(32), headerH);
        nextRect = new Rectangle(inner.Right - Ui.S(32), inner.Y, Ui.S(32), headerH);
        TextRenderer.DrawText(g, "◀", headFont, prevRect, Theme.Blue, center);
        TextRenderer.DrawText(g, "▶", headFont, nextRect, Theme.Blue, center);
        TextRenderer.DrawText(g, $"{month.Year}년 {month.Month}월 학습", headFont,
            new Rectangle(inner.X, inner.Y, inner.Width, headerH), Theme.Text, center);

        // 요일
        using var weekFont = Theme.PixelFont(Ui.S(12), bold: true);
        int y = inner.Y + headerH;
        for (int i = 0; i < 7; i++)
            TextRenderer.DrawText(g, WeekDays[i], weekFont, new Rectangle(inner.X + i * cellW, y, cellW, weekH),
                i == 0 ? Theme.Orange : i == 6 ? Theme.Blue : Theme.SubText, center);
        y += weekH;

        // 날짜 칸
        using var dayFont = Theme.PixelFont(Ui.S(15), bold: true);
        using var countFont = Theme.PixelFont(Ui.S(11), bold: true);
        dayRects.Clear();
        int offset = (int)month.DayOfWeek;
        int days = DateTime.DaysInMonth(month.Year, month.Month);
        for (int d = 1; d <= days; d++)
        {
            var day = month.AddDays(d - 1);
            int cell = offset + d - 1;
            var r = new Rectangle(inner.X + cell % 7 * cellW, y + cell / 7 * cellH, cellW, cellH);
            dayRects[day] = r;
            var box = Rectangle.Inflate(r, -Ui.S(2), -Ui.S(2));

            var (done, open) = data.ProgressOn(day);
            Color? fill = open > 0 ? Theme.Lighten(Theme.Orange, 0.55f) : done > 0 ? Theme.Lighten(Theme.Green, 0.55f) : null;
            if (fill is { } f || hover == day)
            {
                using var path = Ui.RoundRect(box, Ui.S(5));
                using var b = new SolidBrush(fill ?? Theme.Highlight);
                g.FillPath(b, path);
            }
            if (day == DateTime.Today)
            {
                using var path = Ui.RoundRect(box, Ui.S(5));
                using var pen = new Pen(Theme.Blue, Ui.S(2));
                g.DrawPath(pen, path);
            }

            int total = done + open;
            var numRect = total > 0 ? new Rectangle(box.X, box.Y, box.Width, box.Height * 3 / 5) : box;
            Color numColor = cell % 7 == 0 ? Theme.Orange : cell % 7 == 6 ? Theme.Blue : Theme.Text;
            TextRenderer.DrawText(g, d.ToString(), dayFont, numRect, numColor, center);
            if (total > 0)
            {
                string mark = open > 0 ? $"●{total}" : $"✓{total}";
                TextRenderer.DrawText(g, mark, countFont, new Rectangle(box.X, numRect.Bottom - Ui.S(2), box.Width, box.Height - numRect.Height),
                    open > 0 ? Theme.Orange : Theme.Green, center);
            }
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (prevRect.Contains(e.Location)) { month = month.AddMonths(-1); Invalidate(); return; }
        if (nextRect.Contains(e.Location)) { month = month.AddMonths(1); Invalidate(); return; }
        if (DayAt(e.Location) is { } day) DayClicked?.Invoke(day);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var day = DayAt(e.Location);
        if (day != hover) { hover = day; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hover is not null) { hover = null; Invalidate(); }
    }

    DateTime? DayAt(Point p)
    {
        foreach (var (day, r) in dayRects) if (r.Contains(p)) return day;
        return null;
    }
}
