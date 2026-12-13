using Android.Content;
using Android.Graphics;
using SelfStudy.Core.Vocab;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>
/// 단어 카드 (Windows WordCardView, 기획서 3.2): 낱말(아주 크게) · 품사 · 한자(한자어일 때만, 훈·음 함께) · 발음 · 뜻(여럿이면 번호) · 예문 · 학년.
/// 없는 칸은 그리지 않음. 뜻이 많아 넘치면 글자를 줄이고, 그래도 넘치면 앞의 뜻만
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
        string example = string.IsNullOrEmpty(word.Example) ? "" : $"예문: {word.Example}";
        string sound = word.Pronunciation is { } p ? $"[소리 나는 대로]  /{p}/" : "";

        var blocks = new List<(string Text, Android.Text.TextPaint Paint, float Gap, bool Left)>
        {
            (Spaced(word.Word), Ui.WrapPaint(AppTheme.Text, h * 0.17f, bold: true), 0, false),
        };
        if (word.Pos is { } pos) blocks.Add((pos, Ui.WrapPaint(AppTheme.Purple, h * 0.045f), Ui.S(2), false));
        if (chars.Count > 0) blocks.Add((string.Join(" ", chars.Select(ch => ch.Char)), Ui.WrapPaint(AppTheme.HanjaColor, h * 0.13f, face: AppTheme.Hanja()), 0, false));
        if (readText.Length > 0) blocks.Add((readText, Ui.WrapPaint(AppTheme.SubText, h * 0.045f), Ui.S(4), false));
        if (sound.Length > 0) blocks.Add((sound, Ui.WrapPaint(AppTheme.Purple, h * 0.052f), Ui.S(8), false));
        if (example.Length > 0) blocks.Add((example, Ui.WrapPaint(AppTheme.Blue, h * 0.052f), h * 0.025f, false));

        using var small = Ui.TextPaint(AppTheme.SubText, h * 0.045f);
        float bottomH = small.FontSpacing + Ui.S(24); // 아래 학년 줄 자리
        var senses = word.Senses.Length > 0 ? word.Senses : word.HasMeaning ? [word.Meaning] : [];
        if (senses.Length > 0)
        {
            float fixedH = blocks.Sum(b => { using var l = Ui.Layout(b.Text, b.Paint, textW); return b.Gap + l.Height; });
            float gap = h * 0.05f;
            var (text, paint) = FitSenses(senses, h, textW, h - bottomH - Ui.S(24) - fixedH - gap);
            blocks.Insert(example.Length > 0 ? blocks.Count - 1 : blocks.Count, (text, paint, gap, senses.Length > 1));
        }

        var layouts = blocks.Select(b => Ui.Layout(b.Text, b.Paint, textW, b.Left ? Android.Text.Layout.Alignment.AlignNormal : null)).ToList();
        float total = blocks.Sum(b => b.Gap) + layouts.Sum(l => l.Height);
        float y = card.Top + Math.Max(Ui.S(12), (h - bottomH - total) / 2f);
        float x = card.CenterX() - textW / 2f;
        for (int i = 0; i < blocks.Count; i++)
        {
            y += blocks[i].Gap;
            g.Save();
            // 왼쪽 맞춤 뜻 목록은 가장 긴 줄 너비만큼 가운데로
            float lx = blocks[i].Left ? card.CenterX() - Widest(layouts[i]) / 2f : x;
            g.Translate(lx, y);
            layouts[i].Draw(g);
            g.Restore();
            y += layouts[i].Height;
            layouts[i].Dispose();
            blocks[i].Paint.Dispose();
        }

        small.TextAlign = Paint.Align.Right;
        g.DrawText(word.Source is { } source ? $"{word.Grade}학년 · {source}" : $"{word.Grade}학년 기초 어휘", card.Right - Ui.S(24), card.Bottom - Ui.S(18), small);
        if (mark != WordMark.None)
        {
            using var bp = Ui.TextPaint(mark == WordMark.Known ? AppTheme.Green : AppTheme.Orange, h * 0.04f, bold: true);
            bp.TextAlign = Paint.Align.Right;
            g.DrawText(mark == WordMark.Known ? "★ 외웠어요" : "? 모르겠어요", card.Right - Ui.S(24), card.Top + Ui.S(16) + bp.TextSize, bp);
        }
    }

    static float Widest(Android.Text.StaticLayout l)
    {
        float w = 0;
        for (int i = 0; i < l.LineCount; i++) w = Math.Max(w, l.GetLineWidth(i));
        return w;
    }

    /// <summary>뜻들을 "1. …" 줄로 → room 높이에 들어가게 글자를 줄이고 (가장 작게 0.036), 그래도 넘치면 앞의 뜻만</summary>
    static (string Text, Android.Text.TextPaint Paint) FitSenses(string[] senses, float h, int width, float room)
    {
        string Join(int n) => senses.Length == 1 ? senses[0]
            : string.Join("\n", senses.Take(n).Select((s, i) => $"{i + 1}. {s}")) + (n < senses.Length ? $"\n… 뜻이 {senses.Length - n}개 더 있어요" : "");
        float Height(string text, Android.Text.TextPaint p) { using var l = Ui.Layout(text, p, width, Android.Text.Layout.Alignment.AlignNormal); return l.Height; }
        Android.Text.TextPaint? paint = null;
        foreach (float k in new[] { 0.052f, 0.046f, 0.041f, 0.036f })
        {
            paint?.Dispose();
            paint = Ui.WrapPaint(AppTheme.Text, h * k);
            if (Height(Join(senses.Length), paint) <= room) return (Join(senses.Length), paint);
        }
        int count = senses.Length - 1;
        while (count > 1 && Height(Join(count), paint!) > room) count--;
        return (Join(count), paint!);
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
