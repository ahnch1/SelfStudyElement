using System.Drawing.Drawing2D;
using SelfStudy.Core.Hint;

namespace SelfStudy.Gui.Hint;

/// <summary>구슬 · 10개 묶음 막대 그리기 (단위: 구슬 지름 = 1)</summary>
internal static class BeadPainter
{
    const float D = 0.9f;

    static Color WithAlpha(Color c, float a) => Color.FromArgb((int)(Math.Clamp(a, 0, 1) * 255), c);

    /// <summary>glow ≥ 0 이면 반짝임 (0~1 맥박)</summary>
    public static void DrawBead(Graphics g, PointF c, BeadRole role, float alpha, float glow)
    {
        var color = Theme.BeadColor(role);
        if (glow >= 0) DrawGlow(g, new RectangleF(c.X - 0.75f, c.Y - 0.75f, 1.5f, 1.5f), glow, ellipse: true);
        var r = new RectangleF(c.X - D / 2, c.Y - D / 2, D, D);
        using (var b = new SolidBrush(WithAlpha(color, alpha))) g.FillEllipse(b, r);
        using (var p = new Pen(WithAlpha(ControlPaint.Dark(color, 0.1f), alpha), 0.06f)) g.DrawEllipse(p, r);
        using var shine = new SolidBrush(WithAlpha(Color.White, alpha * 0.55f));
        g.FillEllipse(shine, c.X - D * 0.3f, c.Y - D * 0.32f, D * 0.3f, D * 0.22f);
    }

    public static void DrawBar(Graphics g, PointF center, BeadRole role, float alpha, float glow)
    {
        var color = Theme.BeadColor(role);
        var r = new RectangleF(center.X - BeadLayout.BarW / 2, center.Y - BeadLayout.BarH / 2, BeadLayout.BarW, BeadLayout.BarH);
        if (glow >= 0)
        {
            DrawGlow(g, RectangleF.Inflate(r, 0.35f, 0.35f), glow, ellipse: false);
            DrawSparkles(g, r, glow);
        }
        using (var path = Common.Ui.RoundRect(r, 0.4f))
        {
            using (var fill = new SolidBrush(WithAlpha(Theme.Lighten(color, 0.75f), alpha))) g.FillPath(fill, path);
            using var pen = new Pen(WithAlpha(color, alpha), 0.08f);
            g.DrawPath(pen, path);
        }
        for (int k = 0; k < 10; k++)
            DrawBead(g, BeadLayout.BeadInBar(center, k), role, alpha, -1);
    }

    static void DrawGlow(Graphics g, RectangleF r, float glow, bool ellipse)
    {
        using var b = new SolidBrush(Color.FromArgb((int)(60 + 120 * glow), 255, 213, 79));
        if (ellipse) g.FillEllipse(b, r);
        else
        {
            using var path = Common.Ui.RoundRect(r, 0.6f);
            g.FillPath(b, path);
        }
    }

    /// <summary>"짠!" 반짝이: 막대 둘레의 작은 별빛</summary>
    static void DrawSparkles(Graphics g, RectangleF r, float glow)
    {
        using var pen = new Pen(Color.FromArgb((int)(120 + 135 * glow), 255, 179, 0), 0.12f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float len = 0.3f + 0.3f * glow;
        PointF[] spots = [new(r.Left - 0.6f, r.Top), new(r.Right + 0.6f, r.Top + 1.5f), new(r.Left - 0.6f, r.Bottom - 2f), new(r.Right + 0.6f, r.Bottom - 0.5f)];
        foreach (var s in spots)
        {
            g.DrawLine(pen, s.X - len, s.Y, s.X + len, s.Y);
            g.DrawLine(pen, s.X, s.Y - len, s.X, s.Y + len);
        }
    }

    public static void DrawLabel(Graphics g, PointF c, int n, Font font)
    {
        using var brush = new SolidBrush(Color.White);
        using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(n.ToString(), font, brush, new RectangleF(c.X - 0.6f, c.Y - 0.5f, 1.2f, 1.04f), fmt);
    }
}
