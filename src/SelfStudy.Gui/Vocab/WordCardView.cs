using SelfStudy.Core.Hanja;
using SelfStudy.Core.Vocab;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Vocab;

/// <summary>
/// 단어 카드 (기획서 3.2): 낱말(아주 크게) · 품사 · 한자(한자어일 때만, 훈·음 함께) · 발음 · 뜻(여럿이면 번호) · 예문 · 학년.
/// 낱말은 위에서부터 고정 자리 (뜻풀이 길이와 상관없이 같은 곳), 긴 낱말은 한 줄에 들어가게 글자를 줄임.
/// 오른쪽 칸 = 뜻이 같은 한자 (HunHanjaPanel, ◀ ▶ 로 한 글자씩).
/// 없는 칸은 그리지 않음. 뜻이 많아 넘치면 글자를 줄이고, 그래도 넘치면 앞의 뜻만 (몇 개 더 있는지 표시)
/// </summary>
public sealed class WordCardView : Control
{
    WordEntry? word;
    WordMark mark;
    string emptyText = "";
    readonly HunHanjaPanel panel = new();

    /// <summary>급수 표시용 한자 사전 (없으면 급수를 빼고 보임)</summary>
    public HanjaDictionary Hanja { get; set; } = HanjaDictionary.Empty;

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
        panel.Show(w?.HunHanja ?? []);
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (panel.Click(e.Location)) Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = panel.IsArrow(e.Location) ? Cursors.Hand : Cursors.Default;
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
        using var readFont = Theme.PixelFont(h * 0.045f);
        float bottomH = readFont.Height + Ui.S(24); // 아래 학년 줄 자리

        // 오른쪽 한자 칸 (언제나 같은 너비 → 낱말 자리가 바뀌지 않음)
        float panelW = Math.Min(card.Width * 0.27f, h * 0.62f);
        var panelRect = new RectangleF(card.Right - panelW - Ui.S(20), card.Y + Ui.S(20), panelW, card.Height - Ui.S(20) - bottomH);
        panel.Draw(g, panelRect, h, Hanja);

        float left = card.X + Ui.S(20), right = panelRect.Left - Ui.S(12);
        int textW = (int)((right - left) * 0.92f);
        int x = (int)(left + (right - left - textW) / 2f);

        using var wordFont = FitOneLine(g, Spaced(word.Word), h * 0.17f, textW, bold: true);
        using var hanjaFont = Theme.PixelFont(h * 0.13f, family: Theme.HanjaFontName);
        using var bodyFont = Theme.PixelFont(h * 0.052f);

        var chars = word.HanjaChars();
        string hanjaText = string.Join(" ", chars.Select(c => c.Char));
        string readText = string.Join("     ", chars.Where(c => c.Reading is not null).Select(c => $"{c.Char} {c.Reading}"));
        string example = string.IsNullOrEmpty(word.Example) ? "" : $"예문: {word.Example}";
        string sound = word.Pronunciation is { } p ? $"[소리 나는 대로]  /{p}/" : "";

        var blocks = new List<Block> { new(Spaced(word.Word), wordFont, Theme.Text, 0) };
        if (word.Pos is { } pos) blocks.Add(new(pos, readFont, Theme.Purple, Ui.S(2)));
        if (chars.Count > 0) blocks.Add(new(hanjaText, hanjaFont, Theme.HanjaColor, 0));
        if (readText.Length > 0) blocks.Add(new(readText, readFont, Theme.SubText, Ui.S(4)));
        if (sound.Length > 0) blocks.Add(new(sound, bodyFont, Theme.Purple, Ui.S(8)));
        if (example.Length > 0) blocks.Add(new(example, bodyFont, Theme.Blue, (int)(h * 0.025f)));

        float top = card.Y + h * 0.06f; // 낱말 자리 (고정)
        var box = new Size(textW, 0);
        int fixedH = blocks.Sum(b => b.Gap + TextRenderer.MeasureText(g, b.Text, b.Font, box, Center).Height);
        var senses = word.Senses.Length > 0 ? word.Senses : word.HasMeaning ? [word.Meaning] : [];
        Font? senseFont = null;
        if (senses.Length > 0)
        {
            int gap = (int)(h * 0.05f);
            var (text, font) = FitSenses(g, senses, h, textW, (int)(card.Bottom - bottomH - Ui.S(8) - top - fixedH - gap));
            senseFont = font;
            int at = example.Length > 0 ? blocks.Count - 1 : blocks.Count;
            blocks.Insert(at, new(text, font, Theme.Text, gap, senses.Length > 1));
        }

        float y = top;
        foreach (var b in blocks)
        {
            y += b.Gap;
            var size = TextRenderer.MeasureText(g, b.Text, b.Font, box, b.Left ? LeftText : Center);
            int w = b.Left ? Math.Min(textW, size.Width) : textW;
            int bx = b.Left ? x + (textW - w) / 2 : x;
            TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(bx, (int)y, w + 2, size.Height), b.Color, b.Left ? LeftText : Center);
            y += size.Height;
        }
        senseFont?.Dispose();

        {
            string src = word.Source is { } source ? $"{word.Grade}학년 · {source}" : $"{word.Grade}학년 기초 어휘";
            var r = new Rectangle((int)card.X, (int)card.Bottom - readFont.Height - Ui.S(18), (int)card.Width - Ui.S(24), readFont.Height + Ui.S(4));
            TextRenderer.DrawText(g, src, readFont, r, Theme.SubText, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
        }

        if (mark != WordMark.None)
        {
            string badge = mark == WordMark.Known ? "★ 외웠어요" : "? 모르겠어요";
            using var bf = Theme.PixelFont(h * 0.04f, bold: true);
            var r = new Rectangle((int)card.X + Ui.S(24), (int)card.Y + Ui.S(16), (int)(right - card.X), bf.Height);
            TextRenderer.DrawText(g, badge, bf, r, mark == WordMark.Known ? Theme.Green : Theme.Orange, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    const TextFormatFlags LeftText = TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    record Block(string Text, Font Font, Color Color, int Gap, bool Left = false);

    /// <summary>한 줄에 들어가는 가장 큰 글꼴 (px 부터 줄여 감)</summary>
    static Font FitOneLine(Graphics g, string text, float px, int width, bool bold)
    {
        var font = Theme.PixelFont(px, bold);
        while (px > 12 && TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width > width)
        {
            font.Dispose();
            px *= 0.92f;
            font = Theme.PixelFont(px, bold);
        }
        return font;
    }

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
