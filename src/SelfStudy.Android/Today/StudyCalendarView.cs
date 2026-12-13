using Android.Content;
using Android.Graphics;
using Android.Views;
using SelfStudy.Core.Records;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>
/// 학습 달력 (Windows StudyCalendarView): 흰 둥근 판, 제목 양옆 발자국, 오늘 = 주황 칸,
/// 모두 완료한 날 = 발자국 도장, 끝내지 못한 학습이 있는 날 = 주황 "●개수". ◀ ▶ 로 달을 넘기고, 날짜를 누르면 DayClicked
/// </summary>
public sealed class StudyCalendarView : PaintedView
{
    static readonly string[] WeekDays = ["일", "월", "화", "수", "목", "금", "토"];

    readonly StudyRecord data;
    DateTime month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    RectF prevRect = new(), nextRect = new();
    readonly Dictionary<DateTime, RectF> dayRects = [];
    DateTime? selected;

    public event Action<DateTime>? DayClicked;

    public StudyCalendarView(Context c, StudyRecord data) : base(c) => this.data = data;

    /// <summary>고른 날 (파란 테두리). 바꾸면 그 달을 보여 줌</summary>
    public DateTime? SelectedDay
    {
        get => selected;
        set
        {
            selected = value?.Date;
            if (selected is { } d) month = new DateTime(d.Year, d.Month, 1);
            Invalidate();
        }
    }

    protected override void OnDraw(Canvas g)
    {
        var card = new RectF(Ui.S(2), Ui.S(2), Width - Ui.S(6), Height - Ui.S(7));
        float rad = Ui.Sf(18);
        using (var sh = Ui.RoundRect(new RectF(card.Left + 2, card.Top + 4, card.Right + 2, card.Bottom + 4), rad)) using (var sp = Ui.Fill(Color.Argb(30, 90, 60, 30))) g.DrawPath(sh, sp);
        using (var path = Ui.RoundRect(card, rad))
        {
            using (var b = Ui.Fill(AppTheme.CalendarSurface)) g.DrawPath(path, b);
            using var pen = Ui.Stroke(AppTheme.Lighten(AppTheme.Line, 0.3f), Ui.Sf(2));
            g.DrawPath(path, pen);
        }

        float pad = Ui.Sf(8);
        var inner = new RectF(card.Left + pad, card.Top + pad, card.Right - pad, card.Bottom - pad);
        float headerH = Ui.Sf(30), weekH = Ui.Sf(20);
        float cellW = inner.Width() / 7, cellH = (inner.Height() - headerH - weekH) / 6;

        using var head = Ui.TextPaint(AppTheme.Blue, Ui.Sf(16), bold: true);
        prevRect = new RectF(inner.Left, inner.Top, inner.Left + Ui.S(40), inner.Top + headerH);
        nextRect = new RectF(inner.Right - Ui.S(40), inner.Top, inner.Right, inner.Top + headerH);
        Ui.DrawCentered(g, "◀", head, prevRect);
        Ui.DrawCentered(g, "▶", head, nextRect);
        string title = $"{month.Year}년 {month.Month}월 학습";
        head.Color = AppTheme.Weekday;
        var titleRect = new RectF(inner.Left, inner.Top, inner.Right, inner.Top + headerH);
        Ui.DrawCentered(g, title, head, titleRect);
        var paw = Assets.Get(Ctx, Assets.Paw);
        float tw = head.MeasureText(title), ps = Ui.Sf(20), cx = titleRect.CenterX(), py = titleRect.CenterY() - ps / 2;
        Assets.Draw(g, paw, new RectF(cx - tw / 2 - ps - Ui.S(4), py, cx - tw / 2 - Ui.S(4), py + ps));
        Assets.Draw(g, paw, new RectF(cx + tw / 2 + Ui.S(4), py, cx + tw / 2 + Ui.S(4) + ps, py + ps));

        using var week = Ui.TextPaint(AppTheme.Weekday, Ui.Sf(12), bold: true);
        float y = inner.Top + headerH;
        for (int i = 0; i < 7; i++)
        {
            week.Color = i == 0 ? AppTheme.Sunday : i == 6 ? AppTheme.Saturday : AppTheme.Weekday;
            Ui.DrawCentered(g, WeekDays[i], week, new RectF(inner.Left + i * cellW, y, inner.Left + (i + 1) * cellW, y + weekH));
        }
        y += weekH;

        using var dayFont = Ui.TextPaint(AppTheme.Weekday, Ui.Sf(15), bold: true);
        using var countFont = Ui.TextPaint(AppTheme.Orange, Ui.Sf(11), bold: true);
        dayRects.Clear();
        int offset = (int)month.DayOfWeek, days = DateTime.DaysInMonth(month.Year, month.Month);
        for (int d = 1; d <= days; d++)
        {
            var day = month.AddDays(d - 1);
            int cell = offset + d - 1;
            var r = new RectF(inner.Left + cell % 7 * cellW, y + cell / 7 * cellH, inner.Left + (cell % 7 + 1) * cellW, y + (cell / 7 + 1) * cellH);
            dayRects[day] = r;
            var box = new RectF(r.Left + Ui.S(2), r.Top + Ui.S(2), r.Right - Ui.S(2), r.Bottom - Ui.S(2));
            var (done, open) = data.ProgressOn(day);
            if (day == DateTime.Today)
            {
                using var p = Ui.RoundRect(box, Ui.Sf(8));
                using (var b = Ui.Fill(AppTheme.Lighten(AppTheme.Orange, 0.7f))) g.DrawPath(p, b);
                using var pen = Ui.Stroke(AppTheme.Orange, Ui.Sf(2));
                g.DrawPath(p, pen);
            }
            if (selected == day)
            {
                using var p = Ui.RoundRect(box, Ui.Sf(8));
                using var pen = Ui.Stroke(AppTheme.Blue, Ui.Sf(3));
                g.DrawPath(p, pen);
            }
            if (done > 0 && open == 0)
            {
                float s = Math.Min(box.Width(), box.Height()) * 0.55f;
                Assets.Draw(g, paw, new RectF(box.Right - s, box.Bottom - s, box.Right, box.Bottom));
            }
            var numRect = open > 0 ? new RectF(box.Left, box.Top, box.Right, box.Top + box.Height() * 0.6f) : box;
            dayFont.Color = cell % 7 == 0 ? AppTheme.Sunday : cell % 7 == 6 ? AppTheme.Saturday : AppTheme.Weekday;
            Ui.DrawCentered(g, d.ToString(), dayFont, numRect);
            if (open > 0) Ui.DrawCentered(g, $"●{done + open}", countFont, new RectF(box.Left, numRect.Bottom - Ui.S(2), box.Right, box.Bottom));
        }
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e is null) return false;
        if (e.Action == MotionEventActions.Down) return true;
        if (e.Action != MotionEventActions.Up) return base.OnTouchEvent(e);
        float x = e.GetX(), y = e.GetY();
        if (prevRect.Contains(x, y)) { month = month.AddMonths(-1); Invalidate(); return true; }
        if (nextRect.Contains(x, y)) { month = month.AddMonths(1); Invalidate(); return true; }
        foreach (var (day, r) in dayRects)
            if (r.Contains(x, y)) { DayClicked?.Invoke(day); return true; }
        return true;
    }
}
