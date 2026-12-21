using Android.Content;
using Android.Graphics;
using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>
/// 천자문 · 명심보감 · 사자성어 카드 (Windows PhraseCardView): 묶음 띠 · 글자 칸 (한자 + 그 아래 훈음) · 독음 · 뜻풀이 · 글자 풀이
/// </summary>
public sealed class PhraseCardView(Context c) : PaintedView(c)
{
    PhraseEntry? entry;
    string emptyText = "", noteLabel = "도움말";

    /// <summary>글자 아래 훈음을 찾을 한자 사전</summary>
    public HanjaDictionary Hanja { get; set; } = HanjaDictionary.Empty;

    public void ShowEntry(PhraseEntry? e, string note, string emptyMessage = "")
    {
        entry = e;
        noteLabel = note;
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
        float pad = card.Width() * 0.06f;
        var inner = new RectF(card.Left + pad, card.Top + unit * 0.03f, card.Right - pad, card.Bottom - unit * 0.02f);
        float y = inner.Top;
        if (entry.Group.Length > 0) y = DrawBadge(g, entry.Group, inner, y, unit) + unit * 0.025f;
        y = DrawLetters(g, entry, new RectF(inner.Left, y, inner.Right, y + inner.Height() * 0.5f)) + unit * 0.02f;
        y = DrawParagraph(g, entry.Reading, inner, y, unit * 0.05f, AppTheme.Blue, bold: true, minSize: unit * 0.03f) + unit * 0.025f;
        y = DrawParagraph(g, entry.Meaning, inner, y, unit * 0.047f, AppTheme.Text, bold: false, minSize: unit * 0.03f) + unit * 0.02f;
        if (entry.Note.Length > 0) DrawParagraph(g, $"{noteLabel}: {entry.Note}", inner, y, unit * 0.036f, AppTheme.SubText, bold: false, minSize: unit * 0.026f);
    }

    static float DrawBadge(Canvas g, string text, RectF inner, float y, float unit)
    {
        using var font = Ui.TextPaint(Color.White, unit * 0.036f, bold: true);
        float bw = font.MeasureText(text) + Ui.S(24), bh = font.FontSpacing + Ui.S(6);
        var badge = new RectF(inner.CenterX() - bw / 2, y, inner.CenterX() + bw / 2, y + bh);
        using (var p = Ui.RoundRect(badge, bh / 2)) using (var b = Ui.Fill(AppTheme.Purple)) g.DrawPath(p, b);
        Ui.DrawCentered(g, text, font, badge);
        return badge.Bottom;
    }

    /// <summary>남은 높이 안에서 글자를 줄여 가며 문단을 그림 (가운데 정렬). 그린 아래 끝을 돌려줌</summary>
    static float DrawParagraph(Canvas g, string text, RectF inner, float y, float size, Color color, bool bold, float minSize)
    {
        float room = inner.Bottom - y;
        if (room < 4 || text.Length == 0) return y;
        for (float s = size; ; s *= 0.92f)
        {
            using var paint = Ui.WrapPaint(color, s, bold);
            using var layout = Ui.Layout(text, paint, (int)inner.Width());
            if (layout.Height <= room || s * 0.92f < minSize)
            {
                g.Save();
                g.ClipRect(inner.Left, y, inner.Right, y + room);
                g.Translate(inner.Left, y);
                layout.Draw(g);
                g.Restore();
                return y + Math.Min(layout.Height, room);
            }
        }
    }

    /// <summary>글자 칸: 마디(띄어쓰기)마다 조금 띄우고, 줄이 넘치면 다음 줄로. 칸 아래 = 사전 훈음 (없으면 독음 글자)</summary>
    float DrawLetters(Canvas g, PhraseEntry phrase, RectF area)
    {
        var letters = phrase.Letters;
        var words = phrase.HanjaWords.Select(w => w.Length).ToList();
        if (letters.Count == 0) return area.Top;

        float cell = Math.Min(area.Width() / 4.6f, area.Height() / 1.25f);
        List<List<int>> rows;
        while (true)
        {
            rows = PhraseLayout.Rows(words, cell, area.Width());
            if (rows.Count * cell * 1.25f <= area.Height() || cell < Ui.S(22)) break;
            cell *= 0.92f;
        }

        using var hanjaFont = Ui.TextPaint(AppTheme.HanjaColor, cell * 0.62f, face: AppTheme.Hanja());
        using var readFont = Ui.TextPaint(AppTheme.Text, Math.Max(cell * 0.17f, Ui.Sf(11)), bold: true);
        using var fill = Ui.Fill(AppTheme.Card);
        using var pen = Ui.Stroke(AppTheme.Line, Math.Max(1f, cell * 0.02f));
        float gap = cell * 0.35f, y = area.Top;
        int index = 0;
        foreach (var row in rows)
        {
            float rowW = row.Sum() * cell + (row.Count - 1) * gap;
            float x = area.Left + (area.Width() - rowW) / 2f;
            foreach (int count in row)
            {
                for (int i = 0; i < count && index < letters.Count; i++, index++)
                {
                    var (ch, sound) = letters[index];
                    float left = x + i * cell + cell * 0.04f;
                    var box = new RectF(left, y, left + cell * 0.92f, y + cell * 1.18f);
                    using (var path = Ui.RoundRect(box, cell * 0.12f))
                    {
                        g.DrawPath(path, fill);
                        g.DrawPath(path, pen);
                    }
                    Ui.DrawCentered(g, ch, hanjaFont, new RectF(box.Left, box.Top, box.Right, box.Top + cell * 0.86f));
                    string reading = Hanja.FindAny(ch) is { } h ? HanjaQuiz.ReadingText(h) : sound;
                    while (reading.Length > 1 && readFont.MeasureText(reading) > box.Width()) reading = reading[..^2] + "…";
                    Ui.DrawCentered(g, reading, readFont, new RectF(box.Left, box.Top + cell * 0.82f, box.Right, box.Top + cell * 1.14f));
                }
                x += count * cell + gap;
            }
            y += cell * 1.25f;
        }
        return y;
    }
}
