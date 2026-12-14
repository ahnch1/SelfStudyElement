using Android.Graphics;
using SelfStudy.Core.Hanja;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Droid;

/// <summary>
/// 단어 카드 오른쪽 칸 (Windows HunHanjaPanel): 낱말과 뜻이 같은 한자 한 글자씩 — 한자 · 뜻(훈) · 음 · 급수 · 낱말 예 두 개.
/// 여러 개면 아래 ◀ ▶ 로 넘김 (끝에서 처음으로). 없으면 "없어요" 문구
/// </summary>
sealed class HunHanjaPanel
{
    HunHanja[] items = [];
    int index;
    RectF prevRect = new(), nextRect = new();

    /// <summary>낱말이 바뀌면 첫 글자부터 (같은 낱말을 다시 보이면 보던 글자 그대로)</summary>
    public void Show(HunHanja[] list)
    {
        if (!ReferenceEquals(list, items)) index = 0;
        items = list;
    }

    /// <summary>눌린 자리가 화살표면 넘기고 true (누를 자리는 조금 넓게)</summary>
    public bool Click(float x, float y)
    {
        if (items.Length < 2) return false;
        if (Hit(prevRect, x, y)) index = (index + items.Length - 1) % items.Length;
        else if (Hit(nextRect, x, y)) index = (index + 1) % items.Length;
        else return false;
        return true;
    }

    public bool IsArrow(float x, float y) => items.Length > 1 && (Hit(prevRect, x, y) || Hit(nextRect, x, y));

    static bool Hit(RectF r, float x, float y)
    {
        float m = Ui.Sf(10);
        return r.Width() > 0 && x >= r.Left - m && x <= r.Right + m && y >= r.Top - m && y <= r.Bottom + m;
    }

    /// <summary>h = 카드 높이 (글자 크기 기준)</summary>
    public void Draw(Canvas g, RectF r, float h, HanjaDictionary hanja)
    {
        prevRect = new RectF();
        nextRect = new RectF();
        Ui.DrawCard(g, r, AppTheme.HanjaColor, Ui.Sf(2));
        float pad = Ui.Sf(10);
        int w = (int)(r.Width() - pad * 2);
        float y = r.Top + Ui.S(12);

        using var title = Ui.TextPaint(AppTheme.Purple, h * 0.042f, bold: true);
        Ui.DrawCentered(g, "같은 뜻 한자", title, new RectF(r.Left, y, r.Right, y + title.FontSpacing));
        y += title.FontSpacing + Ui.S(4);

        if (items.Length == 0)
        {
            using var ep = Ui.WrapPaint(AppTheme.SubText, h * 0.042f);
            using var el = Ui.Layout("뜻이 같은\n한자가 없어요", ep, w);
            DrawAt(g, el, r.Left + pad, y + (r.Bottom - y - el.Height) / 2f);
            return;
        }

        var item = items[Math.Min(index, items.Length - 1)];
        float arrowD = Math.Min(h * 0.085f, r.Width() * 0.24f);
        float arrowsH = arrowD + Ui.S(14); // 화살표가 없어도 자리는 둠 → 한자 자리가 같음

        using var charPaint = Ui.WrapPaint(AppTheme.HanjaColor, Math.Min(h * 0.17f, r.Width() * 0.5f), face: AppTheme.Hanja());
        using var hunPaint = Ui.WrapPaint(AppTheme.Text, h * 0.05f, bold: true);
        using var soundPaint = Ui.WrapPaint(AppTheme.HanjaColor, h * 0.05f, bold: true);
        using var smallPaint = Ui.WrapPaint(AppTheme.SubText, h * 0.038f);
        string level = hanja.Find(item.Char)?.LevelInfo is { IsValid: true } lv ? lv.Name : "";
        using var charL = Ui.Layout(item.Char, charPaint, w);
        using var hunL = Ui.Layout("뜻: " + item.Hun.Replace("/", ", "), hunPaint, w);
        using var soundL = Ui.Layout("음: " + item.Sound, soundPaint, w);
        using var levelL = Ui.Layout(level, smallPaint, w);
        float oneLine = hunPaint.FontSpacing;
        using var wordPaint = Ui.TextPaint(AppTheme.Blue, h * 0.036f);
        var words = hanja.Examples.Of(item.Char).Take(2).Select(ex => ex.Text).ToList(); // 낱말 예 (교실(敎室))
        float wordsH = wordPaint.FontSpacing * 2 + Ui.S(6); // 두 줄 자리는 언제나 둠 → 한자 자리가 같음
        float levelH = smallPaint.FontSpacing + Ui.S(4);
        float room = r.Bottom - arrowsH - Ui.S(8) - y;
        // 가운데로 (뜻이 한 줄일 때 기준 → 글자마다 한자 자리가 같음)
        y += Math.Max(0, (room - (charL.Height + oneLine + soundL.Height + levelH + wordsH + Ui.S(10))) / 2f);

        float x = r.Left + pad;
        DrawAt(g, charL, x, y); y += charL.Height;
        DrawAt(g, hunL, x, y); y += hunL.Height + Ui.S(6);
        DrawAt(g, soundL, x, y); y += soundL.Height + Ui.S(4);
        if (level.Length > 0) DrawAt(g, levelL, x, y);
        y += levelH + Ui.S(6);
        foreach (string text in words)
        {
            string fit = text;
            while (fit.Length > 1 && wordPaint.MeasureText(fit) > w) fit = fit[..^2] + "…"; // 넘치면 줄임
            Ui.DrawCentered(g, fit, wordPaint, new RectF(r.Left, y, r.Right, y + wordPaint.FontSpacing));
            y += wordPaint.FontSpacing;
        }

        if (items.Length > 1)
        {
            float ay = r.Bottom - Ui.S(10) - arrowD;
            prevRect = new RectF(r.Left + pad, ay, r.Left + pad + arrowD, ay + arrowD);
            nextRect = new RectF(r.Right - pad - arrowD, ay, r.Right - pad, ay + arrowD);
            DrawArrow(g, prevRect, "◀", AppTheme.PrevButton);
            DrawArrow(g, nextRect, "▶", AppTheme.NextButton);
            using var np = Ui.TextPaint(AppTheme.SubText, h * 0.04f, bold: true);
            Ui.DrawCentered(g, $"{index + 1} / {items.Length}", np, new RectF(prevRect.Right, ay, nextRect.Left, ay + arrowD));
        }
    }

    static void DrawAt(Canvas g, Android.Text.StaticLayout l, float x, float y)
    {
        g.Save();
        g.Translate(x, y);
        l.Draw(g);
        g.Restore();
    }

    static void DrawArrow(Canvas g, RectF r, string text, ButtonStyle style)
    {
        using (var fill = Ui.Fill(style.Back)) g.DrawOval(r, fill);
        using (var pen = Ui.Stroke(style.Border, Ui.Sf(2))) g.DrawOval(r, pen);
        using var tp = Ui.TextPaint(style.Text, r.Height() * 0.4f, bold: true);
        Ui.DrawCentered(g, text, tp, r);
    }
}
