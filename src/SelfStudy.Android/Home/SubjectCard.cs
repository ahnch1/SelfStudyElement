using Android.Content;
using Android.Graphics;
using Android.Views;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>
/// 시작 화면 과목 카드 (Windows SubjectCard): 연한 머리 띠 위로 마스코트가 고개를 내밀고,
/// 진한 몸통에 과목 이름 · 예시 글자 (흰 글자 + 테두리색 외곽선). 누르고 있으면 살짝 떠오름
/// </summary>
public sealed class SubjectCard : PaintedView
{
    readonly SubjectStyle style;
    readonly string title, sample;

    public SubjectCard(Context c, string title, string sample, SubjectStyle style) : base(c)
    {
        this.title = title;
        this.sample = sample;
        this.style = style;
        Clickable = true;
    }

    protected override void DrawableStateChanged()
    {
        base.DrawableStateChanged();
        Invalidate();
    }

    protected override void OnDraw(Canvas g)
    {
        float lift = Pressed ? Ui.S(4) : 0;
        float mascot = Math.Min(Height * 0.56f, Width * 0.78f), headerH = Height * 0.2f, overlap = Ui.S(12);
        float top = mascot - headerH - overlap + Ui.S(4);
        var card = new RectF(Ui.S(4), top - lift, Width - Ui.S(6), Height - Ui.S(10) - lift);
        float radius = Ui.Sf(20);
        using (var sh = Ui.RoundRect(new RectF(card.Left + Ui.S(2), card.Top + Ui.S(6) + lift, card.Right + Ui.S(2), card.Bottom + Ui.S(6) + lift), radius))
        using (var sp = Ui.Fill(Color.Argb(Pressed ? 45 : 30, 90, 60, 30))) g.DrawPath(sh, sp);
        using var cardPath = Ui.RoundRect(card, radius);
        using (var b = Ui.Fill(style.Body)) g.DrawPath(cardPath, b);
        g.Save();
        g.ClipPath(cardPath);
        using (var b = Ui.Fill(style.Header)) g.DrawRect(card.Left, card.Top, card.Right, card.Top + headerH, b);
        using (var pen = Ui.Stroke(style.Border, Ui.Sf(2))) g.DrawLine(card.Left, card.Top + headerH, card.Right, card.Top + headerH, pen);
        g.Restore();
        using (var pen = Ui.Stroke(style.Border, Ui.Sf(4))) g.DrawPath(cardPath, pen);

        float bottom = card.Top + headerH + overlap;
        Assets.Draw(g, Assets.Get(Ctx, style.Mascot), new RectF((Width - mascot) / 2f, bottom - mascot, (Width + mascot) / 2f, bottom));

        var body = new RectF(card.Left, card.Top + headerH, card.Right, card.Bottom);
        float bh = body.Height();
        DrawOutlined(g, title, Ui.Sf(34), new RectF(body.Left, body.Top + bh * 0.12f, body.Right, body.Top + bh * 0.52f));
        DrawOutlined(g, sample, Ui.Sf(sample.Length > 8 ? 22 : 36), new RectF(body.Left, body.Top + bh * 0.5f, body.Right, body.Top + bh * 0.9f));
    }

    /// <summary>흰 글자 + 테두리색 외곽선 (가운데). 너무 길면 줄임</summary>
    void DrawOutlined(Canvas g, string text, float px, RectF r)
    {
        using var p = Ui.TextPaint(style.Border, px, bold: true);
        float w = p.MeasureText(text);
        if (w > r.Width() * 0.9f) p.TextSize = px * r.Width() * 0.9f / w;
        p.SetStyle(Paint.Style.Stroke);
        p.StrokeWidth = Ui.Sf(6);
        p.StrokeJoin = Paint.Join.Round;
        Ui.DrawCentered(g, text, p, r);
        p.SetStyle(Paint.Style.Fill);
        p.Color = Color.White;
        Ui.DrawCentered(g, text, p, r);
    }
}
