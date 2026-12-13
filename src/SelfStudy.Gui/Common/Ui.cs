using System.Drawing.Drawing2D;

namespace SelfStudy.Gui.Common;

/// <summary>큰 버튼 · 글자 · 배치 도우미</summary>
public static class Ui
{
    static float? dpiScale;

    /// <summary>96 DPI 기준 픽셀 → 지금 화면 픽셀</summary>
    public static int S(int px)
    {
        if (dpiScale is null)
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            dpiScale = g.DpiX / 96f;
        }
        return (int)Math.Round(px * dpiScale.Value);
    }

    /// <summary>둥근 입체 버튼. 바탕색으로 테마 버튼 모양을 고름 (Theme.StyleFor: 회색 = 베이지 돌아가기 버튼)</summary>
    public static RoundButton Button(string text, Color back, float size = 16f, EventHandler? click = null) =>
        Button(text, Theme.StyleFor(back), size, click);

    /// <summary>둥근 입체 버튼 (테마 모양 · 아이콘)</summary>
    public static RoundButton Button(string text, ButtonStyle style, float size = 16f, EventHandler? click = null, string? icon = null)
    {
        var b = new RoundButton
        {
            Text = text,
            Font = Theme.Font(size, bold: true),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(S(20), S(8), S(20), S(8)),
            Margin = new Padding(S(8)),
            TabStop = false,
            Icon = icon is null ? null : Assets.Get(icon),
        };
        b.ApplyStyle(style);
        if (click is not null) b.Click += click;
        return b;
    }

    /// <summary>버튼 색을 바꿈 (반짝임 등)</summary>
    public static void Recolor(Button b, Color back)
    {
        if (b is RoundButton rb) rb.ApplyStyle(Theme.StyleFor(back) with { Text = rb.ForeColor });
        else b.BackColor = back;
    }

    /// <summary>
    /// 칸을 채우는 글자. 높이는 글자에 맞춰 둠 → 크기 자동(AutoSize) 행에 넣어도 잘리지 않음
    /// (비율 행에서는 Dock=Fill 로 늘어남)
    /// </summary>
    public static Label Label(string text, float size, Color? color = null, bool bold = false,
        ContentAlignment align = ContentAlignment.MiddleCenter)
    {
        var label = new Label
        {
            Text = text.Length > 0 ? text : "가",
            Font = Theme.Font(size, bold),
            ForeColor = color ?? Theme.Text,
            TextAlign = align,
            AutoSize = false,
            Dock = DockStyle.Fill,
            UseMnemonic = false,
        };
        label.Height = label.GetPreferredSize(Size.Empty).Height + S(6);
        label.Text = text;
        return label;
    }

    /// <summary>자식들을 가운데에 한 줄로</summary>
    public static TableLayoutPanel CenteredRow(params Control[] items)
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, RowCount = 1, ColumnCount = items.Length + 2, BackColor = Color.Transparent };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int i = 0; i < items.Length; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            items[i].Anchor = AnchorStyles.None;
            row.Controls.Add(items[i], i + 1, 0);
        }
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        return row;
    }

    /// <summary>세로로 칸을 나눈 판 (rows: AutoSize = 0, 그 외 = 비율)</summary>
    public static TableLayoutPanel Stack(params float[] rows)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows.Length, Padding = new Padding(S(12)), BackColor = Color.Transparent };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var r in rows)
            t.RowStyles.Add(r <= 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, r));
        return t;
    }

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>둥근 흰 카드 (그림자 포함)</summary>
    public static void DrawCard(Graphics g, RectangleF r, Color border, float borderWidth = 2f)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float rad = Math.Min(S(20), Math.Min(r.Width, r.Height) * 0.2f); // 테마 card_border_radius 20
        using (var shadow = RoundRect(new RectangleF(r.X + 3, r.Y + 4, r.Width, r.Height), rad))
        using (var sb = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
            g.FillPath(sb, shadow);
        using var path = RoundRect(r, rad);
        using (var fill = new SolidBrush(Theme.Card)) g.FillPath(fill, path);
        using var pen = new Pen(border, borderWidth);
        g.DrawPath(pen, path);
    }

    public static void PlayCorrectSound() => System.Media.SystemSounds.Asterisk.Play();
}
