using Android.Content;
using Android.Graphics;
using SelfStudy.Core.Vocab;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>
/// 단어 카드 (Windows WordCardView, 기획서 3.2): 낱말(아주 크게) · 한자(한자어일 때만, 훈·음 함께) · 발음 · 뜻 · 예문 · 교재.
/// 없는 칸은 그리지 않음
/// </summary>
public sealed class WordCardView(Context c) : PaintedView(c)
{
    WordEntry? word;
    WordMark mark;
    string emptyText = "";

    public void ShowWord(WordEntry? w, WordMark m, string emptyMessage = "")
    {
        word = w;
        mark = m;
        emptyText = emptyMessage;
        Invalidate();
    }

    protected override void OnDraw(Canvas g)
    {
        var card = new RectF(Ui.S(16), Ui.S(8), Width - Ui.S(16), Height - Ui.S(12));
        if (card.Width() < 50 || card.Height() < 50) return;
        Ui.DrawCard(g, card, mark switch { WordMark.Known => AppTheme.Green, WordMark.Unknown => AppTheme.Orange, _ => AppTheme.Line }, Ui.Sf(3));
        float h = card.Height();
        int textW = (int)(card.Width() * 0.86f);
        if (word is null)
        {
            using var ep = Ui.WrapPaint(AppTheme.SubText, h * 0.06f);
            using var el = Ui.Layout(emptyText, ep, textW);
            g.Save();
            g.Translate(card.CenterX() - textW / 2f, card.CenterY() - el.Height / 2f);
            el.Draw(g);
            g.Restore();
            return;
        }

        var chars = word.HanjaChars();
        string readText = string.Join("     ", chars.Where(ch => ch.Reading is not null).Select(ch => $"{ch.Char} {ch.Reading}"));
        string meaning = word.HasMeaning ? $"뜻: {word.Meaning}" : "";
        string example = string.IsNullOrEmpty(word.Example) ? "" : $"예문: {word.Example}";
        string sound = word.Pronunciation is { } p ? $"[소리 나는 대로]  /{p}/" : "";

        var blocks = new List<(string Text, Android.Text.TextPaint Paint, float Gap)>
        {
            (Spaced(word.Word), Ui.WrapPaint(AppTheme.Text, h * 0.17f, bold: true), 0),
        };
        if (chars.Count > 0) blocks.Add((string.Join(" ", chars.Select(ch => ch.Char)), Ui.WrapPaint(AppTheme.HanjaColor, h * 0.13f, face: AppTheme.Hanja()), 0));
        if (readText.Length > 0) blocks.Add((readText, Ui.WrapPaint(AppTheme.SubText, h * 0.045f), Ui.S(4)));
        if (sound.Length > 0) blocks.Add((sound, Ui.WrapPaint(AppTheme.Purple, h * 0.052f), Ui.S(8)));
        if (meaning.Length > 0) blocks.Add((meaning, Ui.WrapPaint(AppTheme.Text, h * 0.052f), h * 0.06f));
        if (example.Length > 0) blocks.Add((example, Ui.WrapPaint(AppTheme.Blue, h * 0.052f), h * 0.025f));

        var layouts = blocks.Select(b => Ui.Layout(b.Text, b.Paint, textW)).ToList();
        float total = blocks.Sum(b => b.Gap) + layouts.Sum(l => l.Height);
        using var small = Ui.TextPaint(AppTheme.SubText, h * 0.045f);
        float sourceH = word.Source is null ? 0 : small.FontSpacing + Ui.S(24);
        float y = card.Top + Math.Max(Ui.S(12), (h - sourceH - total) / 2f);
        float x = card.CenterX() - textW / 2f;
        for (int i = 0; i < blocks.Count; i++)
        {
            y += blocks[i].Gap;
            g.Save();
            g.Translate(x, y);
            layouts[i].Draw(g);
            g.Restore();
            y += layouts[i].Height;
            layouts[i].Dispose();
            blocks[i].Paint.Dispose();
        }

        if (word.Source is { } source)
        {
            small.TextAlign = Paint.Align.Right;
            g.DrawText($"{word.Grade}학년 · {source}", card.Right - Ui.S(24), card.Bottom - Ui.S(18), small);
        }
        if (mark != WordMark.None)
        {
            using var bp = Ui.TextPaint(mark == WordMark.Known ? AppTheme.Green : AppTheme.Orange, h * 0.04f, bold: true);
            bp.TextAlign = Paint.Align.Right;
            g.DrawText(mark == WordMark.Known ? "★ 외웠어요" : "? 모르겠어요", card.Right - Ui.S(24), card.Top + Ui.S(16) + bp.TextSize, bp);
        }
    }

    /// <summary>글자 사이를 띄움: "학교" → "학 교"</summary>
    static string Spaced(string s)
    {
        var parts = new List<string>();
        var it = System.Globalization.StringInfo.GetTextElementEnumerator(s);
        while (it.MoveNext()) parts.Add(it.GetTextElement());
        return string.Join(" ", parts);
    }
}
