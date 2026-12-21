using Android.Content;
using Android.Graphics;
using Android.Media;
using Android.Views;
using Android.Widget;
using Color = Android.Graphics.Color;
using Path = Android.Graphics.Path;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 크기 · 글자 · 배치 도우미. 크기는 Windows 판 창(1200 × 800) 기준 숫자를 그대로 쓰고 기기 화면에 맞게 늘이거나 줄임 (S).
/// 글자 크기는 Windows 와 같은 포인트 숫자 (Pt)
/// </summary>
public static class Ui
{
    /// <summary>Windows 기준 1px → 기기 px</summary>
    public static float Scale { get; private set; } = 1f;

    /// <summary>앱 화면 크기에서 배율을 정함 (가로 1200 · 세로 800 이 들어가게)</summary>
    public static void Init(int widthPx, int heightPx) => Scale = Math.Max(0.4f, Math.Min(widthPx / 1200f, heightPx / 800f));

    public static int S(float px) => (int)Math.Round(px * Scale);

    public static float Sf(float px) => px * Scale;

    /// <summary>Windows 포인트 글자 크기 → px (96 DPI: 1pt = 4/3 px)</summary>
    public static float Pt(float pt) => pt * 4f / 3f * Scale;

    public static TextView Text(Context c, string text, float pt, Color? color = null, bool bold = false, GravityFlags gravity = GravityFlags.Center)
    {
        var t = new TextView(c) { Text = text, Gravity = gravity };
        t.SetTextSize(Android.Util.ComplexUnitType.Px, Pt(pt));
        t.SetTextColor(color ?? AppTheme.Text);
        t.Typeface = AppTheme.Ui(bold);
        t.SetPadding(S(4), S(2), S(4), S(2));
        return t;
    }

    public static RoundButton Button(Context c, string text, ButtonStyle style, float pt = 16f, Action? click = null, string? icon = null)
    {
        var b = new RoundButton(c, text, style, pt, icon is null ? null : Assets.Get(c, icon));
        if (click is not null) b.Click += (_, _) => click();
        return b;
    }

    public static LinearLayout Row(Context c, params View[] items) => Line(c, Orientation.Horizontal, items);

    public static LinearLayout Column(Context c, params View[] items) => Line(c, Orientation.Vertical, items);

    /// <summary>가운데 정렬 줄, 각 칸 여백 S(8)</summary>
    static LinearLayout Line(Context c, Orientation o, View[] items)
    {
        var l = new LinearLayout(c) { Orientation = o };
        l.SetGravity(GravityFlags.Center);
        foreach (var v in items) l.AddView(v, Wrap(margin: 8));
        return l;
    }

    public static LinearLayout.LayoutParams Wrap(int margin = 0) => Lp(-2, -2, 0, margin);

    public static LinearLayout.LayoutParams Fill(float weight = 1, int margin = 0) => Lp(-1, -1, weight, margin);

    /// <summary>LinearLayout 칸: w · h = -1 꽉 채움, -2 내용 크기, 그 밖 = Windows px (S 로 늘임). weight > 0 이면 남은 자리 나눔</summary>
    public static LinearLayout.LayoutParams Lp(int w, int h, float weight = 0, int margin = 0)
    {
        var p = new LinearLayout.LayoutParams(Dim(w), Dim(h), weight) { Gravity = GravityFlags.Center };
        int m = S(margin);
        p.SetMargins(m, m, m, m);
        return p;
    }

    public static int Dim(int v) => v < 0 ? v : S(v);

    public static FrameLayout.LayoutParams Frame(int w, int h, GravityFlags gravity) => new(Dim(w), Dim(h), gravity);

    /// <summary>둥근 사각형 경로</summary>
    public static Path RoundRect(RectF r, float radius)
    {
        var p = new Path();
        float rad = Math.Min(radius, Math.Min(r.Width(), r.Height()) / 2);
        p.AddRoundRect(r, rad, rad, Path.Direction.Cw!);
        return p;
    }

    public static Paint Fill(Color c) => new(PaintFlags.AntiAlias) { Color = c };

    public static Paint Stroke(Color c, float width) => new Paint(PaintFlags.AntiAlias) { Color = c, StrokeWidth = width, StrokeJoin = Paint.Join.Round, StrokeCap = Paint.Cap.Round }.Also(p => p.SetStyle(Paint.Style.Stroke));

    public static Paint TextPaint(Color c, float px, bool bold = false, Typeface? face = null) =>
        new Paint(PaintFlags.AntiAlias) { Color = c, TextSize = px, TextAlign = Paint.Align.Center }.Also(p => p.SetTypeface(face ?? AppTheme.Ui(bold)));

    /// <summary>글자를 칸 가운데에 (한 줄)</summary>
    public static void DrawCentered(Canvas g, string text, Paint p, RectF r)
    {
        var fm = p.GetFontMetrics()!;
        float x = p.TextAlign == Paint.Align.Center ? r.CenterX() : p.TextAlign == Paint.Align.Left ? r.Left : r.Right;
        g.DrawText(text, x, r.CenterY() - (fm.Ascent + fm.Descent) / 2, p);
    }

    /// <summary>둥근 흰 카드 (그림자 포함)</summary>
    public static void DrawCard(Canvas g, RectF r, Color border, float borderWidth)
    {
        float rad = Math.Min(S(20), Math.Min(r.Width(), r.Height()) * 0.2f);
        using (var shadow = RoundRect(new RectF(r.Left + S(3), r.Top + S(4), r.Right + S(3), r.Bottom + S(4)), rad))
        using (var sp = Fill(Color.Argb(30, 0, 0, 0))) g.DrawPath(shadow, sp);
        using var path = RoundRect(r, rad);
        using (var fp = Fill(AppTheme.Card)) g.DrawPath(path, fp);
        using var pen = Stroke(border, borderWidth);
        g.DrawPath(path, pen);
    }

    /// <summary>여러 줄 글자 배치 (가운데 · 왼쪽 · 오른쪽 정렬)</summary>
    public static Android.Text.StaticLayout Layout(string text, Android.Text.TextPaint paint, int width, Android.Text.Layout.Alignment? align = null) =>
        Android.Text.StaticLayout.Builder.Obtain(text, 0, text.Length, paint, Math.Max(1, width))!
            .SetAlignment(align ?? Android.Text.Layout.Alignment.AlignCenter!)!.Build()!;

    public static Android.Text.TextPaint WrapPaint(Color c, float px, bool bold = false, Typeface? face = null)
    {
        var p = new Android.Text.TextPaint(PaintFlags.AntiAlias) { Color = c, TextSize = px };
        p.SetTypeface(face ?? AppTheme.Ui(bold));
        return p;
    }

    /// <summary>
    /// 고르기 버튼 (Windows 드롭다운 대신): 누르면 목록 창, 고르면 글자가 바뀌고 changed(번호)
    /// </summary>
    public static RoundButton Picker(Context c, IReadOnlyList<string> items, int selected, Action<int> changed, float pt = 15f)
    {
        var b = Button(c, items.Count > 0 ? items[Math.Clamp(selected, 0, items.Count - 1)] + "  ▾" : "", AppTheme.BackButton, pt);
        b.Click += (_, _) =>
        {
            var list = new ListView(c);
            list.Adapter = new ArrayAdapter<string>(c, Android.Resource.Layout.SimpleListItem1, items.ToArray());
            Android.App.Dialog? d = null;
            list.ItemClick += (_, e) => { b.Text = items[e.Position] + "  ▾"; d?.Dismiss(); changed(e.Position); };
            d = Dialogs.Show(c, list, widthPx: S(520));
        };
        return b;
    }

    /// <summary>긴 글을 띄어쓰기에서 끊어 여러 줄로 (RoundButton 은 \n 으로만 줄을 바꿈). 한 줄 최대 글자 수 perLine</summary>
    public static string BreakLines(string text, int perLine)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > perLine) { lines.Add(line); line = word; }
            else line = line.Length == 0 ? word : $"{line} {word}";
        }
        if (line.Length > 0) lines.Add(line);
        return string.Join("\n", lines);
    }

    static ToneGenerator? tone;

    /// <summary>맞혔을 때 소리 (Windows: 시스템 소리)</summary>
    public static void PlayCorrectSound()
    {
        try
        {
            tone ??= new ToneGenerator(Android.Media.Stream.Notification, 70);
            tone.StartTone(Tone.PropAck, 180);
        }
        catch (Java.Lang.RuntimeException) { }
    }

    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
