using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Dictionary;

/// <summary>
/// 천자문 · 명심보감 · 사자성어 카드: 묶음 띠 · 글자 칸 (한자 + 그 아래 훈음, 마디마다 띄움) · 독음 · 뜻풀이 · 글자 풀이(도움말).
/// 글자 칸 크기는 카드 높이의 절반 안에 모두 들어가도록 맞춤 (긴 명심보감 구절은 여러 줄)
/// </summary>
public sealed class PhraseCardView : Control
{
    PhraseEntry? entry;
    string emptyText = "", noteLabel = "도움말";

    public PhraseCardView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Background;
    }

    /// <summary>글자 아래 훈음을 찾을 한자 사전</summary>
    public HanjaDictionary Hanja { get; set; } = HanjaDictionary.Empty;

    public void ShowEntry(PhraseEntry? e, string note, string emptyMessage = "")
    {
        entry = e;
        noteLabel = note;
        emptyText = emptyMessage;
        Invalidate();
    }

    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    const TextFormatFlags Para = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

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
        float pad = card.Width * 0.06f;
        var inner = new RectangleF(card.X + pad, card.Y + unit * 0.03f, card.Width - 2 * pad, card.Height - unit * 0.05f);
        float y = inner.Y;

        if (entry.Group.Length > 0) y = DrawBadge(g, entry.Group, inner, y, unit) + unit * 0.025f;
        y = DrawLetters(g, entry, new RectangleF(inner.X, y, inner.Width, inner.Height * 0.5f)) + unit * 0.02f;

        using (var readFont = Theme.PixelFont(unit * 0.05f, bold: true))
        {
            var size = TextRenderer.MeasureText(g, entry.Reading, readFont, new Size((int)inner.Width, 0), Para);
            TextRenderer.DrawText(g, entry.Reading, readFont, new Rectangle((int)inner.X, (int)y, (int)inner.Width, size.Height), Theme.Blue, Para);
            y += size.Height + unit * 0.025f;
        }
        y = DrawParagraph(g, entry.Meaning, inner, y, unit * 0.047f, Theme.Text, minSize: unit * 0.03f) + unit * 0.02f;
        if (entry.Note.Length > 0) DrawParagraph(g, $"{noteLabel}: {entry.Note}", inner, y, unit * 0.036f, Theme.SubText, minSize: unit * 0.026f);
    }

    static float DrawBadge(Graphics g, string text, RectangleF inner, float y, float unit)
    {
        using var font = Theme.PixelFont(unit * 0.036f, bold: true);
        var size = TextRenderer.MeasureText(g, text, font);
        var badge = new RectangleF(inner.X + (inner.Width - size.Width - Ui.S(24)) / 2f, y, size.Width + Ui.S(24), size.Height + Ui.S(6));
        using (var path = Ui.RoundRect(badge, badge.Height / 2f))
        using (var b = new SolidBrush(Theme.Purple)) g.FillPath(b, path);
        TextRenderer.DrawText(g, text, font, Rectangle.Round(badge), Color.White, Center);
        return badge.Bottom;
    }

    /// <summary>남은 높이 안에서 글자를 줄여 가며 문단을 그림. 그린 아래 끝을 돌려줌</summary>
    static float DrawParagraph(Graphics g, string text, RectangleF inner, float y, float size, Color color, float minSize)
    {
        float room = inner.Bottom - y;
        if (room < 4) return y;
        for (float s = size; ; s *= 0.92f)
        {
            using var font = Theme.PixelFont(s);
            var measured = TextRenderer.MeasureText(g, text, font, new Size((int)inner.Width, 0), Para);
            if (measured.Height <= room || s * 0.92f < minSize)
            {
                int h = (int)Math.Min(measured.Height, room);
                TextRenderer.DrawText(g, text, font, new Rectangle((int)inner.X, (int)y, (int)inner.Width, h), color, Para | TextFormatFlags.EndEllipsis);
                return y + h;
            }
        }
    }

    /// <summary>글자 칸: 마디(띄어쓰기)마다 조금 띄우고, 줄이 넘치면 다음 줄로. 칸 아래 = 사전 훈음 (없으면 독음 글자)</summary>
    float DrawLetters(Graphics g, PhraseEntry phrase, RectangleF area)
    {
        var letters = phrase.Letters;
        var words = phrase.HanjaWords.Select(w => w.Length).ToList();
        if (letters.Count == 0) return area.Y;

        float cell = Math.Min(area.Width / 4.6f, area.Height / 1.25f);
        List<List<int>> rows;
        while (true)
        {
            rows = PhraseLayout.Rows(words, cell, area.Width);
            if (rows.Count * cell * 1.25f <= area.Height || cell < Ui.S(22)) break;
            cell *= 0.92f;
        }

        using var hanjaFont = Theme.PixelFont(cell * 0.62f, family: Theme.HanjaFontName);
        using var readFont = Theme.PixelFont(Math.Max(cell * 0.17f, Ui.S(9)), bold: true);
        using var soundFont = Theme.PixelFont(Math.Max(cell * 0.2f, Ui.S(9)), bold: true);
        float gap = cell * 0.35f, y = area.Y;
        int index = 0;
        foreach (var row in rows)
        {
            float rowW = row.Sum() * cell + (row.Count - 1) * gap;
            float x = area.X + (area.Width - rowW) / 2f;
            foreach (int count in row)
            {
                for (int i = 0; i < count && index < letters.Count; i++, index++)
                {
                    var (ch, sound) = letters[index];
                    var box = new RectangleF(x + i * cell + cell * 0.04f, y, cell * 0.92f, cell * 1.18f);
                    using (var path = Ui.RoundRect(box, cell * 0.12f))
                    using (var fill = new SolidBrush(Theme.Card))
                    using (var pen = new Pen(Theme.Line, Math.Max(1f, cell * 0.02f)))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(pen, path);
                    }
                    TextRenderer.DrawText(g, ch, hanjaFont, new Rectangle((int)box.X, (int)box.Y, (int)box.Width, (int)(cell * 0.86f)), Theme.HanjaColor, Center);
                    string reading = Hanja.FindAny(ch) is { } h ? HanjaQuiz.ReadingText(h) : sound;
                    bool onlySound = reading == sound;
                    TextRenderer.DrawText(g, reading, onlySound ? soundFont : readFont,
                        new Rectangle((int)box.X, (int)(box.Y + cell * 0.82f), (int)box.Width, (int)(cell * 0.32f)), Theme.Text, Center | TextFormatFlags.EndEllipsis);
                }
                x += count * cell + gap;
            }
            y += cell * 1.25f;
        }
        return y;
    }
}
