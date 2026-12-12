using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>숫자 키패드: 7 8 9 / 4 5 6 / 1 2 3 / ← 0 확인</summary>
public sealed class NumberPad : TableLayoutPanel
{
    public event Action<int>? DigitPressed;
    public event Action? BackPressed;
    public event Action? EnterPressed;

    public NumberPad()
    {
        ColumnCount = 3;
        RowCount = 4;
        AutoSize = true;
        Anchor = AnchorStyles.None;
        int[] digits = [7, 8, 9, 4, 5, 6, 1, 2, 3];
        for (int i = 0; i < digits.Length; i++)
        {
            int d = digits[i];
            Controls.Add(Key(d.ToString(), Theme.Blue, 26f, () => DigitPressed?.Invoke(d)), i % 3, i / 3);
        }
        Controls.Add(Key("←", Theme.Gray, 22f, () => BackPressed?.Invoke()), 0, 3);
        Controls.Add(Key("0", Theme.Blue, 26f, () => DigitPressed?.Invoke(0)), 1, 3);
        Controls.Add(Key("확인", Theme.Green, 18f, () => EnterPressed?.Invoke()), 2, 3);
    }

    static Button Key(string text, Color color, float size, Action press)
    {
        var b = Ui.Button(text, color, size, (_, _) => press());
        b.AutoSize = false;
        b.Size = new Size(Ui.S(92), Ui.S(80));
        b.Margin = new Padding(Ui.S(5));
        b.Padding = Padding.Empty;
        return b;
    }
}
