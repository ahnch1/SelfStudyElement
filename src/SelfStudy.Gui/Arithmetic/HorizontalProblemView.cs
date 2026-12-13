using SelfStudy.Core.Arithmetic;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>가로식: 27 + 15 = [   ] (숫자를 바로 입력)</summary>
public sealed class HorizontalProblemView(MathProblem problem) : ProblemView(problem)
{
    const int MaxDigits = 3;
    string input = "";

    public override int? Answer => input.Length == 0 ? null : int.Parse(input);

    public override void TypeDigit(int digit)
    {
        if (Locked || input.Length >= MaxDigits) return;
        input = input == "0" ? digit.ToString() : input + digit;
        Invalidate();
    }

    public override void Backspace()
    {
        if (Locked || input.Length == 0) return;
        input = input[..^1];
        Invalidate();
    }

    public override void ClearAnswer() { if (!Locked) { input = ""; Invalidate(); } }

    public override void ShowAnswer(int value) { input = value.ToString(); Invalidate(); }

    protected override void PaintProblem(Graphics g, RectangleF card)
    {
        string left = $"{Problem.A} {Problem.Symbol} {Problem.B} = ";
        float px = card.Height * 0.32f;
        SizeF leftSize, boxSize;
        Font font;
        while (true)
        {
            font = Theme.PixelFont(px, bold: true);
            leftSize = g.MeasureString(left, font);
            boxSize = g.MeasureString("000", font);
            boxSize = new SizeF(boxSize.Width + px * 0.3f, px * 1.35f);
            if (leftSize.Width + boxSize.Width < card.Width * 0.9f || px < 12) break;
            font.Dispose();
            px *= 0.9f;
        }
        using (font)
        {
            float x = card.X + (card.Width - leftSize.Width - boxSize.Width) / 2f;
            float cy = card.Y + card.Height / 2f;
            DrawCentered(g, left, font, Theme.Text, new RectangleF(x, cy - leftSize.Height / 2f, leftSize.Width, leftSize.Height));
            var box = new RectangleF(x + leftSize.Width, cy - boxSize.Height / 2f, boxSize.Width, boxSize.Height);
            DrawInputBox(g, box, active: true);
            DrawCentered(g, input, font, AnswerColor, box);
        }
    }
}
