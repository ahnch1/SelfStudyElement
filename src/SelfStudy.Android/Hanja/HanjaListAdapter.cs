using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using SelfStudy.Core.Hanja;

namespace SelfStudy.Droid;

/// <summary>
/// 한자 목록 (Windows HanjaListView): 음 | 한자 | 대표훈음 | 급수. 줄 뷰를 다시 써서 6천 자도 가볍게.
/// 음은 바뀌는 첫 줄에만 쓰고 그 위에 구분선, 고른 줄은 노란 바탕
/// </summary>
public sealed class HanjaListAdapter(Context context) : BaseAdapter<HanjaEntry>
{
    IReadOnlyList<HanjaEntry> items = [];

    public int SelectedIndex { get; private set; } = -1;

    public HanjaEntry? Selected => SelectedIndex >= 0 && SelectedIndex < items.Count ? items[SelectedIndex] : null;

    public void SetItems(IReadOnlyList<HanjaEntry> entries, int selected)
    {
        items = entries;
        SelectedIndex = entries.Count == 0 ? -1 : Math.Clamp(selected, 0, entries.Count - 1);
        NotifyDataSetChanged();
    }

    public void Select(int index)
    {
        SelectedIndex = index;
        NotifyDataSetChanged();
    }

    public int IndexOf(HanjaEntry e)
    {
        for (int i = 0; i < items.Count; i++) if (ReferenceEquals(items[i], e)) return i;
        return -1;
    }

    public override HanjaEntry this[int position] => items[position];
    public override int Count => items.Count;
    public override long GetItemId(int position) => position;

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        var row = convertView as Row ?? new Row(context) { LayoutParameters = new AbsListView.LayoutParams(-1, Ui.S(44)) };
        row.Set(items[position], position == 0 || items[position - 1].Sound != items[position].Sound, position == SelectedIndex);
        return row;
    }

    sealed class Row(Context c) : View(c)
    {
        HanjaEntry? entry;
        bool startsGroup, selected;
        static readonly Paint Sound = Ui.TextPaint(AppTheme.Blue, Ui.Pt(15f), bold: true);
        static readonly Paint Char = Ui.TextPaint(AppTheme.HanjaColor, Ui.Pt(20f), face: AppTheme.Hanja());
        static readonly Paint Body = Ui.TextPaint(AppTheme.Text, Ui.Pt(14f)).Also(p => p.TextAlign = Paint.Align.Left);
        static readonly Paint Level = Ui.TextPaint(AppTheme.SubText, Ui.Pt(13f)).Also(p => p.TextAlign = Paint.Align.Left);

        public void Set(HanjaEntry e, bool group, bool sel)
        {
            entry = e;
            startsGroup = group;
            selected = sel;
            Invalidate();
        }

        protected override void OnDraw(Canvas g)
        {
            if (entry is null) return;
            g.DrawColor(selected ? AppTheme.Highlight : AppTheme.Card);
            if (startsGroup) using (var p = Ui.Stroke(AppTheme.Line, Math.Max(1, Ui.Sf(1)))) g.DrawLine(0, 0, Width, 0, p);
            float c0 = Ui.S(56), c1 = c0 + Ui.S(64), c3 = Width - Ui.S(120);
            if (startsGroup) Ui.DrawCentered(g, entry.Sound, Sound, new RectF(0, 0, c0, Height));
            Ui.DrawCentered(g, entry.Char, Char, new RectF(c0, 0, c1, Height));
            string readings = string.Join(", ", entry.Readings);
            float maxW = c3 - c1 - Ui.S(12);
            int n = Body.BreakText(readings, true, maxW, null);
            if (n < readings.Length) readings = readings[..Math.Max(0, n - 1)] + "…";
            Ui.DrawCentered(g, readings, Body, new RectF(c1 + Ui.S(4), 0, c3, Height));
            Ui.DrawCentered(g, entry.LevelInfo.ExamName, Level, new RectF(c3 + Ui.S(4), 0, Width, Height));
        }
    }
}
