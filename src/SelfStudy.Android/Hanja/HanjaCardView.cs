using Android.Content;
using Android.Graphics;
using SelfStudy.Core.Hanja;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>한자 카드 (Windows HanjaCardView): 한자(아주 크게) · 대표훈음 · 급수 · 부수 · 부수 밖 획수 · 총 획수 · 음표</summary>
public sealed class HanjaCardView(Context c) : PaintedView(c)
{
    HanjaEntry? entry;
    string? radicalReading;
    string emptyText = "";

    /// <param name="radical">부수의 훈음 (사전에 있으면)</param>
    public void ShowEntry(HanjaEntry? e, string? radical, string emptyMessage = "")
    {
        entry = e;
        radicalReading = radical;
        emptyText = emptyMessage;
        Invalidate();
    }

    protected override void OnDraw(Canvas g)
    {
        var card = new RectF(Ui.S(8), Ui.S(4), Width - Ui.S(12), Height - Ui.S(10));
        if (card.Width() < 80 || card.Height() < 80) return;
        Ui.DrawCard(g, card, AppTheme.Line, Ui.Sf(3));
        if (entry is null)
        {
            using var ep = Ui.WrapPaint(AppTheme.SubText, Math.Min(card.Height(), card.Width()) * 0.05f);
            using var el = Ui.Layout(emptyText, ep, (int)(card.Width() * 0.9f));
            g.Save();
            g.Translate(card.Left + card.Width() * 0.05f, card.CenterY() - el.Height / 2f);
            el.Draw(g);
            g.Restore();
            return;
        }

        float unit = Math.Min(card.Height(), card.Width() * 1.1f);
        float y = card.Top + unit * 0.03f;
        using (var big = Ui.TextPaint(AppTheme.HanjaColor, unit * 0.30f, face: AppTheme.Hanja()))
        {
            float h = unit * 0.38f;
            Ui.DrawCentered(g, entry.Char, big, new RectF(card.Left, y, card.Right, y + h));
            y += h;
        }
        using (var read = Ui.TextPaint(AppTheme.Text, unit * 0.065f, bold: true))
        {
            foreach (var r in entry.Readings)
            {
                float h = read.FontSpacing * 1.15f;
                Ui.DrawCentered(g, r, read, new RectF(card.Left, y, card.Right, y + h));
                y += h;
            }
        }
        using (var badgeFont = Ui.TextPaint(Color.White, unit * 0.040f, bold: true))
        {
            string text = $"{entry.LevelInfo.Name} 배정한자";
            float bw = badgeFont.MeasureText(text) + Ui.S(24), bh = badgeFont.FontSpacing + Ui.S(8);
            var badge = new RectF(card.CenterX() - bw / 2, y + unit * 0.015f, card.CenterX() + bw / 2, y + unit * 0.015f + bh);
            using (var p = Ui.RoundRect(badge, bh / 2)) using (var b = Ui.Fill(AppTheme.Purple)) g.DrawPath(p, b);
            Ui.DrawCentered(g, text, badgeFont, badge);
            y = badge.Bottom + unit * 0.04f;
        }

        string radical = radicalReading is null ? entry.Radical : $"{entry.Radical}   ({radicalReading})";
        var rows = new (string Label, string Value)[]
        {
            ("대표음", entry.Sound),
            ("부수", radical),
            ("부수 밖 획수", $"{entry.Strokes}획"),
            ("총 획수", $"{entry.TotalStrokes}획"),
            ("음표", entry.LongText),
        };
        using var label = Ui.TextPaint(AppTheme.SubText, unit * 0.040f, bold: true);
        using var value = Ui.TextPaint(AppTheme.Text, unit * 0.044f);
        using var radicalPaint = Ui.TextPaint(AppTheme.Text, unit * 0.044f, face: AppTheme.Hanja());
        label.TextAlign = value.TextAlign = radicalPaint.TextAlign = Paint.Align.Left;
        float rowH = Math.Min(value.FontSpacing * 1.45f, (card.Bottom - y - Ui.S(8)) / rows.Length);
        if (rowH < value.FontSpacing * 0.9f) return;
        float tableW = Math.Min(card.Width() * 0.84f, unit * 0.95f), tx = card.CenterX() - tableW / 2, labelW = tableW * 0.36f;
        using var line = Ui.Stroke(AppTheme.Line, Math.Max(1, Ui.Sf(1)));
        foreach (var (name, text) in rows)
        {
            Ui.DrawCentered(g, name, label, new RectF(tx, y, tx + labelW, y + rowH));
            Ui.DrawCentered(g, text, name == "부수" ? radicalPaint : value, new RectF(tx + labelW, y, tx + tableW, y + rowH));
            y += rowH;
            g.DrawLine(tx, y, tx + tableW, y, line);
        }
    }
}
