using SelfStudy.Core.Hanja;
using SelfStudy.Core.Vocab;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Vocab;

/// <summary>
/// 단어 카드 오른쪽 칸: 낱말과 뜻이 같은 한자 (WordEntry.HunHanja) 한 글자씩 — 한자 · 뜻(훈) · 음 · 급수.
/// 여러 개면 아래 ◀ ▶ 로 넘김 (끝에서 처음으로). 없으면 "없어요" 문구
/// </summary>
sealed class HunHanjaPanel
{
    HunHanja[] items = [];
    int index;

    public RectangleF PrevRect { get; private set; }
    public RectangleF NextRect { get; private set; }

    /// <summary>낱말이 바뀌면 첫 글자부터 (같은 낱말을 다시 보이면 보던 글자 그대로)</summary>
    public void Show(HunHanja[] list)
    {
        if (!ReferenceEquals(list, items)) index = 0;
        items = list;
    }

    /// <summary>눌린 자리가 화살표면 넘기고 true</summary>
    public bool Click(Point p)
    {
        if (items.Length < 2) return false;
        if (PrevRect.Contains(p)) index = (index + items.Length - 1) % items.Length;
        else if (NextRect.Contains(p)) index = (index + 1) % items.Length;
        else return false;
        return true;
    }

    public bool IsArrow(Point p) => items.Length > 1 && (PrevRect.Contains(p) || NextRect.Contains(p));

    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    /// <summary>h = 카드 높이 (글자 크기 기준)</summary>
    public void Draw(Graphics g, RectangleF r, float h, HanjaDictionary hanja)
    {
        PrevRect = NextRect = RectangleF.Empty;
        Ui.DrawCard(g, r, Theme.HanjaColor, Ui.S(2));
        int pad = Ui.S(10), w = (int)r.Width - pad * 2, x = (int)r.X + pad;
        float y = r.Y + Ui.S(12);

        using var titleFont = Theme.PixelFont(h * 0.042f, bold: true);
        TextRenderer.DrawText(g, "같은 뜻 한자", titleFont, new Rectangle(x, (int)y, w, titleFont.Height), Theme.Purple, Center);
        y += titleFont.Height + Ui.S(4);

        if (items.Length == 0)
        {
            using var f = Theme.PixelFont(h * 0.042f);
            TextRenderer.DrawText(g, "뜻이 같은\n한자가 없어요", f, new Rectangle(x, (int)y, w, (int)(r.Bottom - y)), Theme.SubText,
                Center | TextFormatFlags.VerticalCenter);
            return;
        }

        var item = items[Math.Min(index, items.Length - 1)];
        float arrowD = Math.Min(h * 0.085f, r.Width * 0.24f);
        float arrowsH = arrowD + Ui.S(14); // 화살표가 없어도 자리는 둠 → 한자 자리가 같음

        using var charFont = Theme.PixelFont(Math.Min(h * 0.22f, r.Width * 0.62f), family: Theme.HanjaFontName);
        using var lineFont = Theme.PixelFont(h * 0.05f, bold: true);
        using var smallFont = Theme.PixelFont(h * 0.038f);
        var box = new Size(w, 0);
        string hun = "뜻: " + item.Hun.Replace("/", ", ");
        string sound = "음: " + item.Sound;
        string level = hanja.Find(item.Char)?.LevelInfo is { IsValid: true } lv ? lv.Name : "";
        int charH = TextRenderer.MeasureText(g, item.Char, charFont, box, Center).Height;
        int hunH = TextRenderer.MeasureText(g, hun, lineFont, box, Center).Height;
        int soundH = lineFont.Height;
        int levelH = level.Length > 0 ? smallFont.Height + Ui.S(4) : 0;
        float room = r.Bottom - arrowsH - Ui.S(8) - y;
        // 가운데로 (뜻이 한 줄일 때 기준 → 글자마다 한자 자리가 같음)
        y += Math.Max(0, (room - (charH + lineFont.Height + soundH + levelH + Ui.S(6))) / 2f);

        TextRenderer.DrawText(g, item.Char, charFont, new Rectangle(x, (int)y, w, charH), Theme.HanjaColor, Center);
        y += charH;
        TextRenderer.DrawText(g, hun, lineFont, new Rectangle(x, (int)y, w, hunH), Theme.Text, Center);
        y += hunH + Ui.S(6);
        TextRenderer.DrawText(g, sound, lineFont, new Rectangle(x, (int)y, w, soundH), Theme.HanjaColor, Center);
        y += soundH + Ui.S(4);
        if (level.Length > 0)
            TextRenderer.DrawText(g, level, smallFont, new Rectangle(x, (int)y, w, smallFont.Height), Theme.SubText, Center);

        if (items.Length > 1)
        {
            float ay = r.Bottom - Ui.S(10) - arrowD;
            PrevRect = new RectangleF(r.X + pad, ay, arrowD, arrowD);
            NextRect = new RectangleF(r.Right - pad - arrowD, ay, arrowD, arrowD);
            DrawArrow(g, PrevRect, "◀", Theme.PrevButton);
            DrawArrow(g, NextRect, "▶", Theme.NextButton);
            using var nf = Theme.PixelFont(h * 0.04f, bold: true);
            TextRenderer.DrawText(g, $"{index + 1} / {items.Length}", nf,
                Rectangle.Round(new RectangleF(PrevRect.Right, ay, NextRect.Left - PrevRect.Right, arrowD)), Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    static void DrawArrow(Graphics g, RectangleF r, string text, ButtonStyle style)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var b = new SolidBrush(style.Back)) g.FillEllipse(b, r);
        using (var p = new Pen(style.Border, Ui.S(2))) g.DrawEllipse(p, r);
        using var f = Theme.PixelFont(r.Height * 0.4f, bold: true);
        TextRenderer.DrawText(g, text, f, Rectangle.Round(r), style.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}
