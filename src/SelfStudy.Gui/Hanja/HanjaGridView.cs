using System.Drawing.Drawing2D;
using SelfStudy.Core.Hanja;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Hanja;

/// <summary>
/// 한자 칸 목록 (급수 하나의 한자들): 칸마다 한자(크게) + 대표음. 누르거나 방향키로 고름,
/// 칸이 많으면 오른쪽 스크롤 막대 · 마우스 휠
/// </summary>
public sealed class HanjaGridView : Control
{
    readonly VScrollBar bar = new() { Dock = DockStyle.Right };
    IReadOnlyList<HanjaEntry> items = [];
    int selected = -1;

    public event Action? SelectedChanged;

    public HanjaGridView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        BackColor = Theme.Card;
        Controls.Add(bar);
        bar.ValueChanged += (_, _) => Invalidate();
    }

    static int Cell => Ui.S(88);
    int Cols => Math.Max(1, (ClientSize.Width - bar.Width - Ui.S(8)) / Cell);
    int Rows => (items.Count + Cols - 1) / Cols;
    int Left0 => (ClientSize.Width - bar.Width - Cols * Cell) / 2;

    public int SelectedIndex => selected;
    public HanjaEntry? Selected => selected >= 0 && selected < items.Count ? items[selected] : null;

    public void SetItems(IReadOnlyList<HanjaEntry> entries)
    {
        items = entries;
        selected = -1;
        UpdateBar();
        bar.Value = 0;
        Invalidate();
    }

    /// <summary>칸 하나를 고르고 보이게 함</summary>
    public void SelectAt(int index)
    {
        index = items.Count == 0 ? -1 : Math.Clamp(index, 0, items.Count - 1);
        if (index == selected) return;
        selected = index;
        EnsureVisible();
        Invalidate();
        SelectedChanged?.Invoke();
    }

    /// <summary>고른 칸이 보이게 스크롤 (크기가 정해지기 전에는 건너뜀)</summary>
    void EnsureVisible()
    {
        int view = ClientSize.Height;
        if (selected < 0 || view < Cell) return;
        int top = selected / Cols * Cell;
        if (top < bar.Value) bar.Value = top;
        else if (top + Cell > bar.Value + view) bar.Value = Math.Min(MaxScroll, top + Cell + Ui.S(8) - view);
    }

    int MaxScroll => Math.Max(0, Rows * Cell + Ui.S(8) - ClientSize.Height);

    void UpdateBar()
    {
        int total = Rows * Cell + Ui.S(8);
        bar.Minimum = 0;
        bar.LargeChange = Math.Max(1, ClientSize.Height);
        bar.SmallChange = Cell;
        bar.Maximum = Math.Max(0, total - 1);
        bar.Enabled = total > ClientSize.Height;
        if (bar.Value > MaxScroll) bar.Value = MaxScroll;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateBar();
        EnsureVisible();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (items.Count == 0) return;
        int cols = Cols, cell = Cell, scroll = bar.Value;
        int first = scroll / cell * cols, last = Math.Min(items.Count, (scroll + ClientSize.Height) / cell * cols + cols);
        using var hanjaFont = Theme.PixelFont(cell * 0.46f, family: Theme.HanjaFontName);
        using var soundFont = Theme.PixelFont(cell * 0.16f, bold: true);
        for (int i = first; i < last; i++)
        {
            var r = new RectangleF(Left0 + i % cols * cell + Ui.S(4), i / cols * cell - scroll + Ui.S(6), cell - Ui.S(8), cell - Ui.S(8));
            bool sel = i == selected;
            using (var path = Ui.RoundRect(r, Ui.S(12)))
            {
                using (var b = new SolidBrush(sel ? Theme.Highlight : Theme.Background)) g.FillPath(b, path);
                using var pen = new Pen(sel ? Theme.Orange : Theme.Line, Ui.S(sel ? 3 : 1));
                g.DrawPath(pen, path);
            }
            var hanja = Rectangle.Round(new RectangleF(r.X, r.Y, r.Width, r.Height * 0.74f));
            TextRenderer.DrawText(g, items[i].Char, hanjaFont, hanja, Theme.HanjaColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            var sound = Rectangle.Round(new RectangleF(r.X, r.Y + r.Height * 0.70f, r.Width, r.Height * 0.28f));
            TextRenderer.DrawText(g, items[i].Sound, soundFont, sound, Theme.Blue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        int col = (e.X - Left0) / Cell, row = (e.Y + bar.Value) / Cell;
        if (e.X < Left0 || col >= Cols) return;
        int i = row * Cols + col;
        if (i < items.Count) SelectAt(i);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        bar.Value = Math.Clamp(bar.Value - Math.Sign(e.Delta) * Cell, 0, MaxScroll);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int delta = e.KeyCode switch { Keys.Left => -1, Keys.Right => 1, Keys.Up => -Cols, Keys.Down => Cols, _ => 0 };
        if (delta != 0) SelectAt(Math.Max(0, selected) + delta);
    }
}
