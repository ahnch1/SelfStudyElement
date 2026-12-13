using System.Drawing.Drawing2D;

namespace SelfStudy.Gui.Common;

/// <summary>그리기 전용 컨트롤 공통: 투명 바탕 (뒤 화면의 무늬가 보임), 더블 버퍼</summary>
public abstract class PaintedControl : Control
{
    protected PaintedControl()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Color.Transparent;
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
}

/// <summary>그림 한 장 (마스코트 등), 비율을 지켜 칸 가운데에</summary>
public sealed class ImageBox : PaintedControl
{
    Image? image;

    public ImageBox(string? asset = null, int size = 120)
    {
        image = asset is null ? null : Assets.Get(asset);
        Size = new Size(Ui.S(size), Ui.S(size));
        Margin = Padding.Empty;
    }

    public Image? Image { get => image; set { image = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (image is null) return;
        float s = Math.Min((float)Width / image.Width, (float)Height / image.Height);
        float w = image.Width * s, h = image.Height * s;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(image, (Width - w) / 2, (Height - h) / 2, w, h);
    }
}

/// <summary>알약 모양 배지 (테마 summary_pill · status_badge): 둥근 바탕 + 아이콘(앞/뒤) + 글자. 크기는 글자에 맞춤</summary>
public sealed class PillLabel : PaintedControl
{
    readonly Image? leading, trailing;

    public PillLabel(string text, Color back, Color fore, float size, string? leadingIcon = null, string? trailingIcon = null)
    {
        Text = text;
        PillColor = back;
        ForeColor = fore;
        Font = Theme.Font(size, bold: true);
        leading = leadingIcon is null ? null : Assets.Get(leadingIcon);
        trailing = trailingIcon is null ? null : Assets.Get(trailingIcon);
        Anchor = AnchorStyles.None;
        Margin = new Padding(Ui.S(4));
        Size = GetPreferredSize(Size.Empty);
    }

    public Color PillColor { get; set; }

    int IconSize => (int)(Font.Height * 1.1f);
    int Gap => Ui.S(8);

    public override Size GetPreferredSize(Size proposedSize)
    {
        var t = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        int icons = (leading is null ? 0 : IconSize + Gap) + (trailing is null ? 0 : IconSize + Gap);
        return new Size(t.Width + icons + Ui.S(36), Math.Max(t.Height, IconSize) + Ui.S(12));
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Size = GetPreferredSize(Size.Empty); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var r = new RectangleF(0, 0, Width - 1, Height - 1);
        using (var path = Ui.RoundRect(r, r.Height / 2))
        using (var b = new SolidBrush(PillColor)) g.FillPath(b, path);

        int x = Ui.S(18), icon = IconSize, iy = (Height - icon) / 2;
        if (leading is not null) { g.DrawImage(leading, x, iy, icon, icon); x += icon + Gap; }
        int textW = Width - x - Ui.S(18) - (trailing is null ? 0 : icon + Gap);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, textW, Height), ForeColor,
            TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine);
        if (trailing is not null) g.DrawImage(trailing, x + textW + Gap, iy, icon, icon);
    }
}

/// <summary>튜터 말풍선 (테마 speech_bubble): 흰 둥근 상자 + 왼쪽 꼬리. 글자 = Text, 색 = ForeColor</summary>
public sealed class SpeechBubble : PaintedControl
{
    public SpeechBubble()
    {
        ForeColor = Theme.BubbleText;
        Font = Theme.Font(17f, bold: true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (string.IsNullOrEmpty(Text)) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int tail = Ui.S(16);
        var r = new RectangleF(tail, Ui.S(4), Width - tail - Ui.S(4), Height - Ui.S(12));
        using var path = Ui.RoundRect(r, Ui.S(16));
        float cy = r.Y + r.Height / 2;
        path.AddPolygon([new PointF(r.X + 1, cy - tail * 0.6f), new PointF(1, cy), new PointF(r.X + 1, cy + tail * 0.6f)]);
        path.FillMode = FillMode.Winding;
        using (var shadow = (GraphicsPath)path.Clone())
        using (var m = new Matrix()) { m.Translate(0, Ui.S(4)); shadow.Transform(m); using var sb = new SolidBrush(Color.FromArgb(25, 90, 60, 30)); g.FillPath(sb, shadow); }
        using (var b = new SolidBrush(Theme.BubbleBack)) g.FillPath(b, path);
        using (var pen = new Pen(Theme.Line, Ui.S(2))) g.DrawPath(pen, path);
        TextRenderer.DrawText(g, Text, Font, Rectangle.Round(RectangleF.Inflate(r, -Ui.S(14), 0)), ForeColor,
            TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
    }
}

/// <summary>화면 맨 아래 띠 (테마 bottom_banner): 별 아이콘 사이에 한 줄 안내</summary>
public sealed class FooterBanner : PaintedControl
{
    public FooterBanner(string text)
    {
        Text = text;
        Dock = DockStyle.Bottom;
        Height = Ui.S(56);
        Font = Theme.Font(15f, bold: true);
        ForeColor = Theme.FooterText;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var b = new SolidBrush(Theme.BottomBanner)) g.FillRectangle(b, ClientRectangle);
        using (var pen = new Pen(Theme.Lighten(Theme.Line, 0.3f), Ui.S(2))) g.DrawLine(pen, 0, 0, Width, 0);
        var size = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        int icon = (int)(Height * 0.6f), gap = Ui.S(12);
        int x = (Width - size.Width) / 2;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, size.Width, Height), ForeColor, TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        if (Assets.Get(Assets.Star) is { } star)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(star, x - gap - icon, (Height - icon) / 2, icon, icon);
            g.DrawImage(star, x + size.Width + gap, (Height - icon) / 2, icon, icon);
        }
    }
}
