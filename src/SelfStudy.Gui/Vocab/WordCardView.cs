using SelfStudy.Core.Vocab;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Vocab;

/// <summary>
/// 단어 카드 (기획서 3.2): 낱말(아주 크게) · 한자(한자어일 때만, 훈·음 함께) · 발음 · 뜻 · 예문 · 교재.
/// 없는 칸은 그리지 않음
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
        string meaning = word.HasMeaning ? $"뜻: {word.Meaning}" : "";
        string example = string.IsNullOrEmpty(word.Example) ? "" : $"예문: {word.Example}";
        string sound = word.Pronunciation is { } p ? $"[소리 나는 대로]  /{p}/" : "";

        var blocks = new List<(string Text, Font Font, Color Color, int Gap)> { (wordText, wordFont, Theme.Text, 0) };
        if (chars.Count > 0) blocks.Add((hanjaText, hanjaFont, Theme.HanjaColor, 0));
        if (readText.Length > 0) blocks.Add((readText, readFont, Theme.SubText, Ui.S(4)));
        if (sound.Length > 0) blocks.Add((sound, bodyFont, Theme.Purple, Ui.S(8)));
        if (meaning.Length > 0) blocks.Add((meaning, bodyFont, Theme.Text, (int)(h * 0.06f)));
        if (example.Length > 0) blocks.Add((example, bodyFont, Theme.Blue, (int)(h * 0.025f)));

        var sizes = blocks.Select(b => TextRenderer.MeasureText(g, b.Text, b.Font, new Size(textW, 0), Center)).ToList();
        int total = blocks.Sum(b => b.Gap) + sizes.Sum(s => s.Height);
        float sourceH = word.Source is null ? 0 : readFont.Height + Ui.S(24); // 아래 교재 줄 자리
        float y = card.Y + Math.Max(Ui.S(12), (card.Height - sourceH - total) / 2f);
        int x = (int)(card.X + (card.Width - textW) / 2f);
        for (int i = 0; i < blocks.Count; i++)
        {
            y += blocks[i].Gap;
            TextRenderer.DrawText(g, blocks[i].Text, blocks[i].Font, new Rectangle(x, (int)y, textW, sizes[i].Height), blocks[i].Color, Center);
            y += sizes[i].Height;
        }

        if (word.Source is { } source)
        {
            string src = $"{word.Grade}학년 · {source}";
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

    /// <summary>글자 사이를 띄움: "학교" → "학 교"</summary>
    static string Spaced(string s)
    {
        var parts = new List<string>();
        var it = System.Globalization.StringInfo.GetTextElementEnumerator(s);
        while (it.MoveNext()) parts.Add(it.GetTextElement());
        return string.Join(" ", parts);
    }
}
