using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using SelfStudy.Core.Hanja;

namespace SelfStudy.Droid;

/// <summary>한자 칸 목록 (Windows HanjaGridView): 칸마다 한자(크게) + 대표음, 고른 칸은 노란 바탕 · 주황 테두리</summary>
public sealed class HanjaGridAdapter(Context context) : BaseAdapter<HanjaEntry>
{
    public static int CellPx => Ui.S(88);

    IReadOnlyList<HanjaEntry> items = [];
    public int SelectedIndex { get; private set; } = -1;
    public HanjaEntry? Selected => SelectedIndex >= 0 && SelectedIndex < items.Count ? items[SelectedIndex] : null;

    public void SetItems(IReadOnlyList<HanjaEntry> entries)
    {
        items = entries;
        SelectedIndex = -1;
        NotifyDataSetChanged();
    }

    public void Select(int index)
    {
        SelectedIndex = items.Count == 0 ? -1 : Math.Clamp(index, 0, items.Count - 1);
        NotifyDataSetChanged();
    }

    public override HanjaEntry this[int position] => items[position];
    public override int Count => items.Count;
    public override long GetItemId(int position) => position;

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        var cell = convertView as Cell ?? new Cell(context) { LayoutParameters = new AbsListView.LayoutParams(CellPx, CellPx) };
        cell.Set(items[position], position == SelectedIndex);
        return cell;
    }

    sealed class Cell(Context c) : View(c)
    {
        HanjaEntry? entry;
        bool selected;

        public void Set(HanjaEntry e, bool sel)
        {
            entry = e;
            selected = sel;
            Invalidate();
        }

        protected override void OnDraw(Canvas g)
        {
            if (entry is null) return;
            float pad = Ui.Sf(4);
            var r = new RectF(pad, pad, Width - pad, Height - pad);
            using (var path = Ui.RoundRect(r, Ui.Sf(12)))
            {
                using (var b = Ui.Fill(selected ? AppTheme.Highlight : AppTheme.Background)) g.DrawPath(path, b);
                using var pen = Ui.Stroke(selected ? AppTheme.Orange : AppTheme.Line, Ui.Sf(selected ? 3 : 1));
                g.DrawPath(path, pen);
            }
            using var hanja = Ui.TextPaint(AppTheme.HanjaColor, r.Height() * 0.5f, face: AppTheme.Hanja());
            using var sound = Ui.TextPaint(AppTheme.Blue, r.Height() * 0.17f, bold: true);
            Ui.DrawCentered(g, entry.Char, hanja, new RectF(r.Left, r.Top, r.Right, r.Top + r.Height() * 0.74f));
            Ui.DrawCentered(g, entry.Sound, sound, new RectF(r.Left, r.Top + r.Height() * 0.70f, r.Right, r.Bottom - Ui.Sf(2)));
        }
    }
}
