using SelfStudy.Core.Hanja;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Hanja;

/// <summary>
/// 한자 목록 (가상 목록이라 6천 자도 바로 그림): 음 | 한자 | 대표훈음 | 급수.
/// 음은 바뀌는 첫 줄에만 쓰고 그 위에 구분선
/// </summary>
public sealed class HanjaListView : ListView
{
    IReadOnlyList<HanjaEntry> items = [];
    readonly Font hanjaFont = new(Theme.HanjaFontName, 20f);
    readonly Font soundFont = Theme.Font(15f, bold: true);

    public HanjaListView()
    {
        View = View.Details;
        VirtualMode = true;
        FullRowSelect = true;
        MultiSelect = false;
        HideSelection = false;
        OwnerDraw = true;
        HeaderStyle = ColumnHeaderStyle.Nonclickable;
        Font = Theme.Font(14f);
        BorderStyle = BorderStyle.FixedSingle;
        DoubleBuffered = true;
        SmallImageList = new ImageList { ImageSize = new Size(1, Ui.S(40)) }; // 줄 높이
        Columns.Add("음", Ui.S(56));
        Columns.Add("한자", Ui.S(64));
        Columns.Add("대표훈음", Ui.S(200));
        Columns.Add("급수", Ui.S(120));
        RetrieveVirtualItem += (_, e) => e.Item = new ListViewItem(["", "", "", ""]);
        DrawColumnHeader += (_, e) => e.DrawDefault = true;
        DrawItem += (_, _) => { };
        DrawSubItem += OnDrawSubItem;
    }

    public void SetItems(IReadOnlyList<HanjaEntry> entries)
    {
        items = entries;
        SelectedIndices.Clear();
        VirtualListSize = entries.Count;
        Invalidate();
    }

    public int SelectedIndex => SelectedIndices.Count > 0 ? SelectedIndices[0] : -1;

    public HanjaEntry? Selected => SelectedIndex is int i && i >= 0 && i < items.Count ? items[i] : null;

    /// <summary>줄 하나를 고르고 보이게 함 (목록이 비면 아무것도 안 함)</summary>
    public void SelectAt(int index)
    {
        if (index < 0 || index >= items.Count) { SelectedIndices.Clear(); return; }
        SelectedIndices.Clear();
        SelectedIndices.Add(index);
        FocusedItem = Items[index];
        EnsureVisible(index);
    }

    bool StartsGroup(int i) => i == 0 || items[i - 1].Sound != items[i].Sound;

    void OnDrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        if (e.ItemIndex < 0 || e.ItemIndex >= items.Count || e.SubItem is null) return;
        var entry = items[e.ItemIndex];
        bool selected = SelectedIndices.Contains(e.ItemIndex);
        var g = e.Graphics;
        var r = e.Bounds;

        using (var back = new SolidBrush(selected ? Theme.Highlight : Theme.Card)) g.FillRectangle(back, r);
        if (StartsGroup(e.ItemIndex))
        {
            using var pen = new Pen(Theme.Line, 1f);
            g.DrawLine(pen, r.Left, r.Top, r.Right, r.Top);
        }

        var (text, font, color, align) = e.ColumnIndex switch
        {
            0 => (StartsGroup(e.ItemIndex) ? entry.Sound : "", soundFont, Theme.Blue, TextFormatFlags.HorizontalCenter),
            1 => (entry.Char, hanjaFont, Theme.HanjaColor, TextFormatFlags.HorizontalCenter),
            2 => (string.Join(", ", entry.Readings), Font, Theme.Text, TextFormatFlags.Left),
            _ => (entry.LevelInfo.ExamName, Font, Theme.SubText, TextFormatFlags.Left), // 카드에는 "2급 (인명·지명)"처럼 전체 이름
        };
        var flags = align | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        var textRect = Rectangle.Inflate(r, -Ui.S(4), 0);
        TextRenderer.DrawText(g, text, font, textRect, color, flags);
    }

    /// <summary>대표훈음 칸이 남는 너비를 채우도록</summary>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Columns.Count < 4) return;
        int rest = ClientSize.Width - Columns[0].Width - Columns[1].Width - Columns[3].Width;
        Columns[2].Width = Math.Max(Ui.S(120), rest);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            hanjaFont.Dispose();
            SmallImageList?.Dispose();
        }
        base.Dispose(disposing);
    }
}
