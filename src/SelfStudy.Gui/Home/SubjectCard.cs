using System.Drawing.Drawing2D;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Home;

/// <summary>
/// 시작 화면 과목 카드 (테마 home_screen): 윗부분 연한 머리 띠 위로 마스코트가 고개를 내밀고,
/// 아래 진한 몸통에 과목 이름과 예시 글자 (흰 글자 + 테두리색 외곽선). 마우스를 올리면 살짝 떠오름
/// </summary>
public sealed class SubjectCard : PaintedControl
{
    readonly SubjectStyle style;
    readonly string title, sample;
    bool hover;

    public SubjectCard(string title, string sample, SubjectStyle style)
    {
        this.title = title;
        this.sample = sample;
        this.style = style;
        Text = title;
        Cursor = Cursors.Hand;
        Size = new Size(Ui.S(250), Ui.S(340));
        Margin = new Padding(Ui.S(10));
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        float lift = hover ? Ui.S(4) : 0;

        // 마스코트 아래 끝 = 머리 띠 아래 선 + 조금 → 카드 위치를 마스코트가 잘리지 않게 맞춤
        float mascot = Math.Min(Height * 0.56f, Width * 0.78f), headerH = Height * 0.2f, overlap = Ui.S(12);
        float top = mascot - headerH - overlap + Ui.S(4); // 떠오를 자리 (마우스를 올렸을 때)
        var card = new RectangleF(Ui.S(4), top - lift, Width - Ui.S(10), Height - top - Ui.S(10));
        float radius = Ui.S(20);

        using (var shadow = Ui.RoundRect(new RectangleF(card.X + Ui.S(2), card.Y + Ui.S(6) + lift, card.Width, card.Height), radius))
        using (var sb = new SolidBrush(Color.FromArgb(hover ? 45 : 30, 90, 60, 30))) g.FillPath(sb, shadow);

        using var cardPath = Ui.RoundRect(card, radius);
        using (var b = new SolidBrush(style.Body)) g.FillPath(b, cardPath);
        var oldClip = g.Clip;
        g.SetClip(cardPath);
        using (var b = new SolidBrush(style.Header)) g.FillRectangle(b, card.X, card.Y, card.Width, headerH);
        using (var pen = new Pen(style.Border, Ui.S(2))) g.DrawLine(pen, card.X, card.Y + headerH, card.Right, card.Y + headerH);
        g.Clip = oldClip;

        using (var pen = new Pen(style.Border, Ui.S(4))) g.DrawPath(pen, cardPath);
        // 마스코트: 카드 위 테두리를 가리며 고개를 내밀고, 발은 머리 띠 아래 선에 걸침
        if (Assets.Get(style.Mascot) is { } img)
        {
            float bottom = card.Y + headerH + overlap;
            g.DrawImage(img, new RectangleF((Width - mascot) / 2f, bottom - mascot, mascot, mascot));
        }

        var body = new RectangleF(card.X, card.Y + headerH, card.Width, card.Height - headerH);
        DrawOutlined(g, title, Ui.S(34), new RectangleF(body.X, body.Y + body.Height * 0.12f, body.Width, body.Height * 0.4f));
        DrawOutlined(g, sample, Ui.S(sample.Length > 8 ? 22 : 36), new RectangleF(body.X, body.Y + body.Height * 0.5f, body.Width, body.Height * 0.4f));
    }

    /// <summary>흰 글자 + 테두리색 외곽선 (가운데 정렬)</summary>
    void DrawOutlined(Graphics g, string text, float px, RectangleF r)
    {
        using var family = new FontFamily(Theme.UiFontName);
        using var path = new GraphicsPath();
        using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        path.AddString(text, family, (int)FontStyle.Bold, px, r, fmt);
        using (var pen = new Pen(style.Border, Ui.S(6)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
        g.FillPath(Brushes.White, path);
    }
}
