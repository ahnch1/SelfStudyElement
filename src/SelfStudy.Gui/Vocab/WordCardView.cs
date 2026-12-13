using SelfStudy.Core.Vocab;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Vocab;

/// <summary>
/// 단어 카드 (기획서 3.2): 낱말(아주 크게) · 품사 · 한자(한자어일 때만, 훈·음 함께) · 발음 · 뜻(여럿이면 번호) · 예문 · 학년.
/// 없는 칸은 그리지 않음. 뜻이 많아 넘치면 글자를 줄이고, 그래도 넘치면 앞의 뜻만 (몇 개 더 있는지 표시)
/// </summary>
public sealed class WordCardView : Control
{
    WordEntry? word;
    WordMark mark;
    string emptyText = "";

    public WordCardView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Background;
    }

    public void ShowWord(WordEntry? w, WordMark m, string emptyMessage = "")
    {
        word = w;
        mark = m;
        emptyText = emptyMessage;
        Invalidate();
    }

    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var card = new RectangleF(Ui.S(16), Ui.S(8), Width - Ui.S(32), Height - Ui.S(20));
        if (card.Width < 50 || card.Height < 50) return;
        Ui.DrawCard(g, card, mark switch { WordMark.Known => Theme.Green, WordMark.Unknown => Theme.Orange, _ => Theme.Line }, Ui.S(3));

        if (word is null)
        {
            using var f = Theme.PixelFont(card.Height * 0.06f);
            TextRenderer.DrawText(g, emptyText, f, Rectangle.Round(card), Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        float h = card.Height;
        int textW = (int)(card.Width * 0.86f);
        using var wordFont = Theme.PixelFont(h * 0.17f, bold: true);
        using var hanjaFont = Theme.PixelFont(h * 0.13f, family: Theme.HanjaFontName);
        using var readFont = Theme.PixelFont(h * 0.045f);
        using var bodyFont = Theme.PixelFont(h * 0.052f);

        string wordText = Spaced(word.Word);
        var chars = word.HanjaChars();
        string hanjaText = string.Join(" ", chars.Select(c => c.Char));
        string readText = string.Join("     ", chars.Where(c => c.Reading is not null).Select(c => $"{c.Char} {c.Reading}"));
        string example = string.IsNullOrEmpty(word.Example) ? "" : $"예문: {word.Example}";
        string sound = word.Pronunciation is { } p ? $"[소리 나는 대로]  /{p}/" : "";

        var blocks = new List<Block> { new(wordText, wordFont, Theme.Text, 0) };
        if (word.Pos is { } pos) blocks.Add(new(pos, readFont, Theme.Purple, Ui.S(2)));
        if (chars.Count > 0) blocks.Add(new(hanjaText, hanjaFont, Theme.HanjaColor, 0));
        if (readText.Length > 0) blocks.Add(new(readText, readFont, Theme.SubText, Ui.S(4)));
        if (sound.Length > 0) blocks.Add(new(sound, bodyFont, Theme.Purple, Ui.S(8)));
        if (example.Length > 0) blocks.Add(new(example, bodyFont, Theme.Blue, (int)(h * 0.025f)));

        float bottomH = readFont.Height + Ui.S(24); // 아래 학년 줄 자리
        var box = new Size(textW, 0);
        int fixedH = blocks.Sum(b => b.Gap + TextRenderer.MeasureText(g, b.Text, b.Font, box, Center).Height);
        var senses = word.Senses.Length > 0 ? word.Senses : word.HasMeaning ? [word.Meaning] : [];
        if (senses.Length > 0)
        {
            int gap = (int)(h * 0.05f);
            var (text, font) = FitSenses(g, senses, h, textW, (int)(card.Height - bottomH - Ui.S(24) - fixedH - gap));
            int at = example.Length > 0 ? blocks.Count - 1 : blocks.Count;
            blocks.Insert(at, new(text, font, Theme.Text, gap, senses.Length > 1));
        }

        var sizes = blocks.Select(b => TextRenderer.MeasureText(g, b.Text, b.Font, box, b.Left ? LeftText : Center)).ToList();
        int total = blocks.Sum(b => b.Gap) + sizes.Sum(s => s.Height);
        float y = card.Y + Math.Max(Ui.S(12), (card.Height - bottomH - total) / 2f);
        int x = (int)(card.X + (card.Width - textW) / 2f);
        for (int i = 0; i < blocks.Count; i++)
        {
            y += blocks[i].Gap;
            int w = blocks[i].Left ? Math.Min(textW, sizes[i].Width) : textW;
            int bx = blocks[i].Left ? x + (textW - w) / 2 : x;
            TextRenderer.DrawText(g, blocks[i].Text, blocks[i].Font, new Rectangle(bx, (int)y, w + 2, sizes[i].Height), blocks[i].Color, blocks[i].Left ? LeftText : Center);
            y += sizes[i].Height;
            if (blocks[i].Font != wordFont && blocks[i].Font != readFont && blocks[i].Font != hanjaFont && blocks[i].Font != bodyFont) blocks[i].Font.Dispose();
        }

        {
            string src = word.Source is { } source ? $"{word.Grade}학년 · {source}" : $"{word.Grade}학년 기초 어휘";
            var r = new Rectangle((int)card.X, (int)card.Bottom - readFont.Height - Ui.S(18), (int)card.Width - Ui.S(24), readFont.Height + Ui.S(4));
            TextRenderer.DrawText(g, src, readFont, r, Theme.SubText, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
        }

        if (mark != WordMark.None)
        {
            string badge = mark == WordMark.Known ? "★ 외웠어요" : "? 모르겠어요";
            using var bf = Theme.PixelFont(h * 0.04f, bold: true);
            var size = TextRenderer.MeasureText(badge, bf);
            var r = new Rectangle((int)card.Right - size.Width - Ui.S(24), (int)card.Y + Ui.S(16), size.Width, size.Height);
            TextRenderer.DrawText(g, badge, bf, r, mark == WordMark.Known ? Theme.Green : Theme.Orange);
        }
    }

    const TextFormatFlags LeftText = TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    record Block(string Text, Font Font, Color Color, int Gap, bool Left = false);

    /// <summary>뜻들을 "1. …" 줄로 → room 높이에 들어가게 글자를 줄이고 (가장 작게 0.036), 그래도 넘치면 앞의 뜻만</summary>
    static (string Text, Font Font) FitSenses(Graphics g, string[] senses, float h, int width, int room)
    {
        string Join(int n) => senses.Length == 1 ? senses[0]
            : string.Join("\n", senses.Take(n).Select((s, i) => $"{i + 1}. {s}")) + (n < senses.Length ? $"\n… 뜻이 {senses.Length - n}개 더 있어요" : "");
        Font? font = null;
        foreach (float k in new[] { 0.052f, 0.046f, 0.041f, 0.036f })
        {
            font?.Dispose();
            font = Theme.PixelFont(h * k);
            if (TextRenderer.MeasureText(g, Join(senses.Length), font, new Size(width, 0), LeftText).Height <= room) return (Join(senses.Length), font);
        }
        int count = senses.Length - 1;
        while (count > 1 && TextRenderer.MeasureText(g, Join(count), font!, new Size(width, 0), LeftText).Height > room) count--;
        return (Join(count), font!);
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
