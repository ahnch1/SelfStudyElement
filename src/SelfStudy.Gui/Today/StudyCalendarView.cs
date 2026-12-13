using System.Drawing.Drawing2D;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Today;

/// <summary>
/// 오늘의 학습 달력: 한 달 칸마다 그날 진행 상황.
/// 모두 완료한 날 = 발자국 도장 (테마 icon_paw), 진행중이 있는 날 = 주황 ●개수, 오늘 = 주황 둥근 칸.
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

    /// <summary>고른 날 (파란 테두리, null = 표시 안 함). 바꾸면 그 달을 보여 줌</summary>
    public DateTime? Selected
    {
        get => selected;
        set
        {
            selected = value?.Date;
            if (selected is { } d) month = new DateTime(d.Year, d.Month, 1);
            Invalidate();
        }
    }
    DateTime? selected;

    public StudyCalendarView(StudyRecord data)
    {
        this.data = data;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(Ui.S(340), Ui.S(300));
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var card = new RectangleF(Ui.S(2), Ui.S(2), Width - Ui.S(8), Height - Ui.S(9));
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        DrawSurface(g, card);
        var paw = Assets.Get(Assets.Paw);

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
        string title = $"{month.Year}년 {month.Month}월 학습";
        var titleRect = new Rectangle(inner.X, inner.Y, inner.Width, headerH);
        TextRenderer.DrawText(g, title, headFont, titleRect, Theme.Weekday, center);
        if (paw is not null)
        {
            int tw = TextRenderer.MeasureText(g, title, headFont).Width, ps = Ui.S(20);
            int cx = titleRect.X + titleRect.Width / 2, py = titleRect.Y + (headerH - ps) / 2;
            g.DrawImage(paw, cx - tw / 2 - ps - Ui.S(4), py, ps, ps);
            g.DrawImage(paw, cx + tw / 2 + Ui.S(4), py, ps, ps);
        }

        // 요일
        using var weekFont = Theme.PixelFont(Ui.S(12), bold: true);
        int y = inner.Y + headerH;
        for (int i = 0; i < 7; i++)
            TextRenderer.DrawText(g, WeekDays[i], weekFont, new Rectangle(inner.X + i * cellW, y, cellW, weekH),
                i == 0 ? Theme.Sunday : i == 6 ? Theme.Saturday : Theme.Weekday, center);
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
            bool today = day == DateTime.Today;
            if (today || hover == day)
            {
                using var path = Ui.RoundRect(box, Ui.S(8));
                using var b = new SolidBrush(today ? Theme.Lighten(Theme.Orange, 0.7f) : Theme.Lighten(Theme.Highlight, 0.4f));
                g.FillPath(b, path);
                if (today) { using var pen = new Pen(Theme.Orange, Ui.S(2)); g.DrawPath(pen, path); }
            }
            if (selected == day)
            {
                using var path = Ui.RoundRect(box, Ui.S(8));
                using var pen = new Pen(Theme.Blue, Ui.S(3));
                g.DrawPath(pen, path);
            }
            // 모두 완료한 날: 오른쪽 아래 발자국 도장
            if (done > 0 && open == 0 && paw is not null)
            {
                int ps = (int)(Math.Min(box.Width, box.Height) * 0.55f);
                g.DrawImage(paw, box.Right - ps, box.Bottom - ps, ps, ps);
            }

            var numRect = open > 0 ? new Rectangle(box.X, box.Y, box.Width, box.Height * 3 / 5) : box;
            Color numColor = cell % 7 == 0 ? Theme.Sunday : cell % 7 == 6 ? Theme.Saturday : Theme.Weekday;
            TextRenderer.DrawText(g, d.ToString(), dayFont, numRect, numColor, center);
            if (open > 0)
                TextRenderer.DrawText(g, $"●{done + open}", countFont, new Rectangle(box.X, numRect.Bottom - Ui.S(2), box.Width, box.Height - numRect.Height),
                    Theme.Orange, center);
        }
    }

    /// <summary>둥근 흰 판 (테마 calendar_border_radius 18) + 그림자</summary>
    static void DrawSurface(Graphics g, RectangleF r)
    {
        float rad = Ui.S(18);
        using (var shadow = Ui.RoundRect(new RectangleF(r.X + 2, r.Y + 4, r.Width, r.Height), rad))
        using (var sb = new SolidBrush(Color.FromArgb(30, 90, 60, 30))) g.FillPath(sb, shadow);
        using var path = Ui.RoundRect(r, rad);
        using (var b = new SolidBrush(Theme.CalendarSurface)) g.FillPath(b, path);
        using var pen = new Pen(Theme.Lighten(Theme.Line, 0.3f), Ui.S(2));
        g.DrawPath(pen, path);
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
