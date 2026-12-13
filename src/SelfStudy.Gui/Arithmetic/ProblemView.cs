using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hint;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

public enum AnswerMark { None, Correct, Wrong }

/// <summary>문제 한 개를 크게 보여 주고 답을 받는 화면 (가로식 · 세로식 공통)</summary>
public abstract class ProblemView : Control
{
    PlaceHighlight highlight;
    AnswerMark mark;

    protected ProblemView(MathProblem problem)
    {
        Problem = problem;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    public MathProblem Problem { get; }

    /// <summary>구슬 힌트와 연동: 지금 보는 자리 (세로식에서 칸 강조)</summary>
    public PlaceHighlight Highlight { get => highlight; set { highlight = value; Invalidate(); } }

    public AnswerMark Mark { get => mark; set { mark = value; Invalidate(); } }

    /// <summary>맞힌 뒤에는 입력을 받지 않음</summary>
    public bool Locked { get; set; }

    /// <summary>써 넣은 답 (비었거나 칸이 덜 찼으면 null)</summary>
    public abstract int? Answer { get; }

    public abstract void TypeDigit(int digit);
    public abstract void Backspace();
    public abstract void ClearAnswer();

    /// <summary>답을 칸에 채워 보여 줌 (맞힌 문제를 다시 볼 때)</summary>
    public abstract void ShowAnswer(int value);

    protected Color MarkColor => mark switch
    {
        AnswerMark.Correct => Theme.Green,
        AnswerMark.Wrong => Theme.Orange,
        _ => Theme.ProblemBorder,
    };

    protected Color AnswerColor => mark == AnswerMark.Correct ? Theme.Green : Theme.Blue;

    protected RectangleF CardRect => new(Ui.S(8), Ui.S(8), Width - Ui.S(16), Height - Ui.S(18));

    protected override void OnPaint(PaintEventArgs e)
    {
        var card = CardRect;
        if (card.Width < 40 || card.Height < 40) return;
        Ui.DrawCard(e.Graphics, card, MarkColor, Ui.S(mark == AnswerMark.None ? 4 : 6));
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        PaintProblem(e.Graphics, card);
    }

    protected abstract void PaintProblem(Graphics g, RectangleF card);

    /// <summary>입력 칸 (둥근 네모)</summary>
    protected void DrawInputBox(Graphics g, RectangleF r, bool active)
    {
        bool on = active && !Locked;
        using var path = Ui.RoundRect(r, Math.Min(Ui.S(12), r.Height * 0.2f)); // 테마 answer_box_border_radius 12
        if (on)
        {
            using var glow = new Pen(Color.FromArgb(70, Theme.AnswerActiveBorder), Ui.S(10));
            g.DrawPath(glow, path);
        }
        using (var fill = new SolidBrush(on ? Theme.AnswerActiveBack : Theme.Card)) g.FillPath(fill, path);
        using var pen = new Pen(on ? Theme.AnswerActiveBorder : Theme.AnswerBorder, on ? Ui.S(4) : Ui.S(3));
        g.DrawPath(pen, path);
    }

    protected static void DrawCentered(Graphics g, string text, Font font, Color color, RectangleF r)
    {
        using var brush = new SolidBrush(color);
        using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, brush, r, fmt);
    }

    public static ProblemView Create(MathProblem p) =>
        p.Layout == ProblemLayout.Vertical ? new VerticalProblemView(p) : new HorizontalProblemView(p);
}
