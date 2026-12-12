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

    public static Button Button(string text, Color back, float size = 16f, EventHandler? click = null)
    {
        var b = new Button
        {
            Text = text,
            BackColor = back,
            ForeColor = Color.White,
            Font = Theme.Font(size, bold: true),
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(S(18), S(8), S(18), S(8)),
            Margin = new Padding(S(8)),
            Cursor = Cursors.Hand,
            TabStop = false,
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.Lighten(back, 0.15f);
        b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(back, 0.05f);
        if (click is not null) b.Click += click;
        return b;
    }

    /// <summary>버튼 색을 바꿀 때 마우스 효과 색도 함께</summary>
    public static void Recolor(Button b, Color back)
    {
        b.BackColor = back;
        b.FlatAppearance.MouseOverBackColor = Theme.Lighten(back, 0.15f);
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
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, RowCount = 1, ColumnCount = items.Length + 2 };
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
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows.Length, Padding = new Padding(S(12)) };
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
        float rad = Math.Min(r.Width, r.Height) * 0.06f;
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
