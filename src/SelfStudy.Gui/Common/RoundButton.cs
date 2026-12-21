using System.Drawing.Drawing2D;

namespace SelfStudy.Gui.Common;

/// <summary>
/// 둥글고 도톰한 입체 버튼 (테마 button_border_radius 14): 아래쪽에 테두리 색 두께, 위쪽에 살짝 빛,
/// 누르면 내려앉음. 아이콘이 있으면 글자 왼쪽에. 바탕색 = BackColor, 테두리 = BorderColor, 글자 = ForeColor
/// </summary>
public sealed class RoundButton : Button
{
    bool hover, pressed;
    Image? icon;

    public RoundButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
    }

    public Color BorderColor { get; set; } = Color.Gray;

    /// <summary>글자 왼쪽 아이콘 (크기는 글자 높이에 맞춤)</summary>
    public Image? Icon { get => icon; set { icon = value; Invalidate(); } }

    int Depth => Ui.S(4);
    int Radius => Ui.S(14);
    int IconSize => (int)(Font.Height * 1.15f);
    int IconGap => icon is null ? 0 : IconSize + Ui.S(8);

    public void ApplyStyle(ButtonStyle style)
    {
        BackColor = style.Back;
        BorderColor = style.Border;
        ForeColor = style.Text;
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        return new Size(text.Width + IconGap + Padding.Horizontal + Ui.S(8), Math.Max(text.Height, IconSize) + Padding.Vertical + Depth + Ui.S(6));
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    /// <summary>둥근 모서리 밖은 부모 바탕색 (투명한 표 칸이면 그 위 화면의 색)</summary>
    static Color ParentBack(Control? c)
    {
        while (c is not null && c.BackColor.A < 255) c = c.Parent;
        return c?.BackColor ?? Theme.Background;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(ParentBack(Parent));
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var back = Enabled ? BackColor : Blend(BackColor, Theme.Background, 0.55f);
        var border = Enabled ? BorderColor : Blend(BorderColor, Theme.Background, 0.55f);
        if (Enabled && hover && !pressed) back = Theme.Lighten(back, 0.12f);

        int depth = Depth, sink = pressed ? depth / 2 : 0;
        var bottom = new RectangleF(1, 1 + depth, Width - 2, Height - depth - 2);
        var face = new RectangleF(1, 1 + sink, Width - 2, Height - depth - 2);

        using (var path = Ui.RoundRect(bottom, Radius))
        using (var b = new SolidBrush(border)) g.FillPath(b, path);
        using (var path = Ui.RoundRect(face, Radius))
        {
            using (var b = new SolidBrush(back)) g.FillPath(b, path);
            using var pen = new Pen(border, Ui.S(2));
            g.DrawPath(pen, path);
        }
        // 위쪽 빛 (입체감)
        var shine = new RectangleF(face.X + Radius * 0.6f, face.Y + Ui.S(4), face.Width - Radius * 1.2f, Math.Max(2, face.Height * 0.16f));
        using (var path = Ui.RoundRect(shine, shine.Height / 2))
        using (var b = new SolidBrush(Color.FromArgb(Enabled ? 40 : 18, Color.White))) g.FillPath(b, path);

        var fore = Enabled ? ForeColor : Blend(ForeColor, back, 0.4f);
        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        var content = Rectangle.Round(face);
        if (icon is null)
        {
            if (!Text.Contains('\n') && TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width <= content.Width)
            {
                TextRenderer.DrawText(g, Text, Font, content, fore, flags | TextFormatFlags.HorizontalCenter);
                return;
            }
            // 여러 줄 (줄바꿈이 있거나 한 줄로 넘치면 낱말 단위로 줄바꿈)
            const TextFormatFlags multi = TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak;
            var size = TextRenderer.MeasureText(g, Text, Font, new Size(content.Width, 0), multi);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(content.X, content.Y + (content.Height - size.Height) / 2, content.Width, size.Height), fore, multi);
            return;
        }
        var textSize = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        int total = IconGap + textSize.Width;
        int x = content.X + Math.Max(0, (content.Width - total) / 2);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(icon, new Rectangle(x, content.Y + (content.Height - IconSize) / 2, IconSize, IconSize));
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x + IconGap, content.Y, content.Right - x - IconGap, content.Height), fore, flags);
    }

    static Color Blend(Color a, Color b, float t) =>
        Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
}
