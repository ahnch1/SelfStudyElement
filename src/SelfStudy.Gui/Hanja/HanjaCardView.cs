using SelfStudy.Core.Hanja;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Hanja;

/// <summary>한자 카드: 한자(아주 크게) · 대표훈음 · 급수 · 부수 · 획수 (총 · 부수 밖) · 음표 · 낱말 예</summary>
public sealed class HanjaCardView : Control
{
    HanjaEntry? entry;
    string? radicalReading;
    IReadOnlyList<HanjaExample> examples = [];
    string emptyText = "";

    public HanjaCardView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Background;
    }

    /// <param name="radical">부수의 훈음 (사전에 있으면)</param>
    /// <param name="words">그 한자가 쓰인 낱말 예 (교실(敎室) …), 한 줄에 하나씩 세 개까지</param>
    public void ShowEntry(HanjaEntry? e, string? radical, string emptyMessage = "", IReadOnlyList<HanjaExample>? words = null)
    {
        entry = e;
        radicalReading = radical;
        examples = words ?? [];
        emptyText = emptyMessage;
        Invalidate();
    }

    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    const TextFormatFlags LeftText = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var card = new RectangleF(Ui.S(8), Ui.S(4), Width - Ui.S(20), Height - Ui.S(14));
        if (card.Width < 80 || card.Height < 80) return;
        Ui.DrawCard(g, card, Theme.Line, Ui.S(3));

        if (entry is null)
        {
            using var f = Theme.PixelFont(Math.Min(card.Height * 0.05f, card.Width * 0.05f));
            TextRenderer.DrawText(g, emptyText, f, Rectangle.Round(card), Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            return;
        }

        float unit = Math.Min(card.Height, card.Width * 1.1f);
        int x = (int)card.X, w = (int)card.Width;
        float y = card.Y + unit * 0.03f;

        // 한자
        using (var big = Theme.PixelFont(unit * 0.30f, family: Theme.HanjaFontName))
        {
            int h = (int)(unit * 0.38f);
            TextRenderer.DrawText(g, entry.Char, big, new Rectangle(x, (int)y, w, h), Theme.HanjaColor, Center);
            y += h;
        }

        // 대표훈음 (여러 개면 줄마다)
        using (var readFont = Theme.PixelFont(unit * 0.065f, bold: true))
        {
            foreach (var r in entry.Readings)
            {
                int h = (int)(readFont.Height * 1.25f);
                TextRenderer.DrawText(g, r, readFont, new Rectangle(x, (int)y, w, h), Theme.Text, Center);
                y += h;
            }
        }

        // 급수 띠
        var level = entry.LevelInfo;
        using (var badgeFont = Theme.PixelFont(unit * 0.040f, bold: true))
        {
            string text = level.IsValid ? $"{level.Name} 배정한자" : "천자문 글자 (배정한자 밖)";
            var size = TextRenderer.MeasureText(g, text, badgeFont);
            var badge = new RectangleF(card.X + (card.Width - size.Width - Ui.S(24)) / 2f, y + unit * 0.015f, size.Width + Ui.S(24), size.Height + Ui.S(8));
            using (var path = Ui.RoundRect(badge, badge.Height / 2f))
            using (var b = new SolidBrush(Theme.Purple)) g.FillPath(b, path);
            TextRenderer.DrawText(g, text, badgeFont, Rectangle.Round(badge), Color.White, Center);
            y = badge.Bottom + unit * 0.04f;
        }

        // 정보 표
        string radical = radicalReading is null ? entry.Radical : $"{entry.Radical}   ({radicalReading})";
        var rows = new List<(string Label, string Value)>
        {
            ("대표음", entry.Sound),
            ("부수", radical),
            ("획수", $"총 {entry.TotalStrokes}획 (부수 밖 {entry.Strokes}획)"),
            ("음표", entry.LongText),
        };
        for (int i = 0; i < Math.Min(3, examples.Count); i++) // 낱말 예: 한 줄에 하나씩, 세 개까지
            rows.Add((i == 0 ? "낱말 예" : "", examples[i].Text));
        using var labelFont = Theme.PixelFont(unit * 0.040f, bold: true);
        using var valueFont = Theme.PixelFont(unit * 0.044f);
        using var radicalFont = Theme.PixelFont(unit * 0.044f, family: Theme.HanjaFontName);
        while (rows.Count > 4 &&(card.Bottom - y - Ui.S(8)) / rows.Count < valueFont.Height * 1.2f) rows.RemoveAt(rows.Count - 1); // 좁으면 낱말 예부터 뺌
        int rowH = (int)Math.Min(valueFont.Height * 1.55f, (card.Bottom - y - Ui.S(8)) / rows.Count);
        if (rowH < valueFont.Height) return;
        int tableW = (int)Math.Min(card.Width * 0.84f, unit * 0.95f);
        int tx = (int)(card.X + (card.Width - tableW) / 2f), labelW = (int)(tableW * 0.36f);
        using var linePen = new Pen(Theme.Line, 1f);
        foreach (var (label, value) in rows)
        {
            TextRenderer.DrawText(g, label, labelFont, new Rectangle(tx, (int)y, labelW, rowH), Theme.SubText, LeftText);
            var font = label == "부수" ? radicalFont : valueFont;
            TextRenderer.DrawText(g, value, font, new Rectangle(tx + labelW, (int)y, tableW - labelW, rowH), Theme.Text, LeftText);
            y += rowH;
            g.DrawLine(linePen, tx, y, tx + tableW, y);
        }
    }
}
