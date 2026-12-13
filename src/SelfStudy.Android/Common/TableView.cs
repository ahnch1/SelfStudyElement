using Android.Content;
using Android.Views;
using Android.Widget;
using Color = Android.Graphics.Color;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 표 (Windows ListView Details 대신): 머리 줄 + 줄 목록. 칸은 너비 비율, 줄마다 글자색 · Tag.
/// 누르면 고르고 (노란 바탕) RowClicked, 고른 줄을 한 번 더 누르면 RowActivated (Windows 두 번 클릭)
/// </summary>
public sealed class TableView : LinearLayout
{
    public sealed record Column(string Title, float Weight, GravityFlags Align = GravityFlags.Center);
    public sealed record Row(string[] Cells, Color Color, object? Tag = null);

    readonly Column[] columns;
    readonly Adapter adapter;
    readonly ListView list;
    readonly float pt;

    public event Action<int>? RowClicked;
    public event Action<int>? RowActivated;

    public TableView(Context c, float pt, params Column[] columns) : base(c)
    {
        this.columns = columns;
        this.pt = pt;
        Orientation = Orientation.Vertical;
        SetBackgroundColor(AppTheme.Card);
        var header = Line(c, columns.Select(x => x.Title).ToArray(), AppTheme.SubText, bold: true);
        header.SetBackgroundColor(AppTheme.Lighten(AppTheme.Line, 0.6f));
        AddView(header, new LayoutParams(-1, -2));
        adapter = new Adapter(this);
        list = new ListView(c) { Adapter = adapter, DividerHeight = 1 };
        list.Divider = new Android.Graphics.Drawables.ColorDrawable(AppTheme.Lighten(AppTheme.Line, 0.4f));
        list.ItemClick += (_, e) =>
        {
            bool again = e.Position == SelectedIndex;
            Select(e.Position);
            RowClicked?.Invoke(e.Position);
            if (again) RowActivated?.Invoke(e.Position);
        };
        AddView(list, new LayoutParams(-1, 0, 1f));
    }

    public List<Row> Rows { get; } = [];

    public int SelectedIndex { get; private set; } = -1;

    public object? SelectedTag => SelectedIndex >= 0 && SelectedIndex < Rows.Count ? Rows[SelectedIndex].Tag : null;

    public void SetRows(IEnumerable<Row> rows)
    {
        Rows.Clear();
        Rows.AddRange(rows);
        SelectedIndex = -1;
        adapter.NotifyDataSetChanged();
    }

    public void Select(int index)
    {
        SelectedIndex = index;
        adapter.NotifyDataSetChanged();
        if (index >= 0) list.SmoothScrollToPosition(index);
    }

    LinearLayout Line(Context c, string[] cells, Color color, bool bold)
    {
        var row = new LinearLayout(c) { Orientation = Orientation.Horizontal };
        row.SetPadding(Ui.S(4), Ui.S(6), Ui.S(4), Ui.S(6));
        for (int i = 0; i < columns.Length; i++)
        {
            var t = Ui.Text(c, i < cells.Length ? cells[i] : "", pt, color, bold, columns[i].Align | GravityFlags.CenterVertical);
            row.AddView(t, new LayoutParams(0, -2, columns[i].Weight));
        }
        return row;
    }

    sealed class Adapter(TableView owner) : BaseAdapter<Row>
    {
        public override Row this[int position] => owner.Rows[position];
        public override int Count => owner.Rows.Count;
        public override long GetItemId(int position) => position;

        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var r = owner.Rows[position];
            var line = convertView as LinearLayout ?? owner.Line(owner.Context!, r.Cells, r.Color, false);
            for (int i = 0; i < owner.columns.Length && i < line.ChildCount; i++)
            {
                var t = (TextView)line.GetChildAt(i)!;
                t.Text = i < r.Cells.Length ? r.Cells[i] : "";
                t.SetTextColor(r.Color);
            }
            line.SetBackgroundColor(position == owner.SelectedIndex ? AppTheme.Highlight : AppTheme.Card);
            return line;
        }
    }
}
