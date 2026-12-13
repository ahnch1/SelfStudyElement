using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Color = Android.Graphics.Color;
using Path = Android.Graphics.Path;

namespace SelfStudy.Droid;

/// <summary>테마 그림 (assets/ui/*.png → drawable-nodpi). 이름은 Windows Assets 와 같음</summary>
public static class Assets
{
    public const string MascotPuppy = "mascot_puppy";
    public const string MascotRabbit = "mascot_rabbit";
    public const string MascotRabbitCheer = "mascot_rabbit_cheer";
    public const string MascotOwl = "mascot_owl";
    public const string MascotDictionary = "mascot_dic";
    public const string Star = "icon_star";
    public const string Paw = "icon_paw";
    public const string Marble = "icon_marble";
    public const string WrongNote = "icon_wrong_note";
    public const string Settings = "icon_settings";

    static readonly Dictionary<string, Bitmap?> Cache = [];

    static int Id(string name) => name switch
    {
        MascotPuppy => Resource.Drawable.mascot_puppy,
        MascotRabbit => Resource.Drawable.mascot_rabbit,
        MascotRabbitCheer => Resource.Drawable.mascot_rabbit_cheer,
        MascotOwl => Resource.Drawable.mascot_owl,
        MascotDictionary => Resource.Drawable.mascot_dic,
        Star => Resource.Drawable.icon_star,
        Paw => Resource.Drawable.icon_paw,
        Marble => Resource.Drawable.icon_marble,
        WrongNote => Resource.Drawable.icon_wrong_note,
        Settings => Resource.Drawable.icon_settings,
        _ => 0,
    };

    /// <summary>그림 하나 (없으면 null). 함께 쓰므로 Recycle 하지 말 것</summary>
    public static Bitmap? Get(Context c, string name)
    {
        if (Cache.TryGetValue(name, out var bmp)) return bmp;
        int id = Id(name);
        Cache[name] = bmp = id == 0 ? null : BitmapFactory.DecodeResource(c.Resources, id);
        return bmp;
    }

    public static void Draw(Canvas g, Bitmap? bmp, RectF r, int alpha = 255)
    {
        if (bmp is null) return;
        using var p = new Paint(PaintFlags.FilterBitmap | PaintFlags.AntiAlias) { Alpha = alpha };
        g.DrawBitmap(bmp, null, r, p);
    }
}

/// <summary>그리기 전용 뷰 공통 (크기는 만든 쪽에서 정함)</summary>
public abstract class PaintedView(Context c) : View(c)
{
    protected Context Ctx => Context!;
}

/// <summary>그림 한 장 (마스코트 등), 비율을 지켜 칸 가운데에</summary>
public sealed class ImageBox : PaintedView
{
    Bitmap? image;

    public ImageBox(Context c, string? asset) : base(c) => image = asset is null ? null : Assets.Get(c, asset);

    public void SetAsset(string asset) { image = Assets.Get(Ctx, asset); Invalidate(); }

    protected override void OnDraw(Canvas g)
    {
        if (image is null) return;
        float s = Math.Min((float)Width / image.Width, (float)Height / image.Height);
        float w = image.Width * s, h = image.Height * s;
        Assets.Draw(g, image, new RectF((Width - w) / 2, (Height - h) / 2, (Width + w) / 2, (Height + h) / 2));
    }
}

/// <summary>알약 모양 배지: 둥근 바탕 + 아이콘(앞/뒤) + 글자. 크기는 글자에 맞춤</summary>
public sealed class PillLabel : PaintedView
{
    readonly Bitmap? leading, trailing;
    readonly Paint text;
    readonly Color back;
    string label;

    public PillLabel(Context c, string label, Color back, Color fore, float pt, string? leadingIcon = null, string? trailingIcon = null) : base(c)
    {
        this.label = label;
        this.back = back;
        text = Ui.TextPaint(fore, Ui.Pt(pt), bold: true);
        leading = leadingIcon is null ? null : Assets.Get(c, leadingIcon);
        trailing = trailingIcon is null ? null : Assets.Get(c, trailingIcon);
    }

    public string Label { get => label; set { label = value; RequestLayout(); Invalidate(); } }

    int IconSize => (int)(text.FontSpacing * 1.1f);
    int Gap => Ui.S(8);

    protected override void OnMeasure(int w, int h)
    {
        int icons = (leading is null ? 0 : IconSize + Gap) + (trailing is null ? 0 : IconSize + Gap);
        SetMeasuredDimension((int)text.MeasureText(label) + icons + Ui.S(36), Math.Max((int)text.FontSpacing, IconSize) + Ui.S(12));
    }

    protected override void OnDraw(Canvas g)
    {
        var r = new RectF(0, 0, Width, Height);
        using (var p = Ui.RoundRect(r, Height / 2f)) using (var b = Ui.Fill(back)) g.DrawPath(p, b);
        float x = Ui.S(18), icon = IconSize, iy = (Height - icon) / 2f;
        if (leading is not null) { Assets.Draw(g, leading, new RectF(x, iy, x + icon, iy + icon)); x += icon + Gap; }
        float textW = Width - x - Ui.S(18) - (trailing is null ? 0 : icon + Gap);
        Ui.DrawCentered(g, label, text, new RectF(x, 0, x + textW, Height));
        if (trailing is not null) Assets.Draw(g, trailing, new RectF(x + textW + Gap, iy, x + textW + Gap + icon, iy + icon));
    }
}

/// <summary>튜터 말풍선: 흰 둥근 상자 + 왼쪽 꼬리, 글자는 여러 줄 가운데</summary>
public sealed class SpeechBubble : PaintedView
{
    readonly Android.Text.TextPaint paint;
    string message = "";

    public SpeechBubble(Context c) : base(c)
    {
        paint = new Android.Text.TextPaint(PaintFlags.AntiAlias) { Color = AppTheme.BubbleText, TextSize = Ui.Pt(17f) };
        paint.SetTypeface(AppTheme.Ui(true));
    }

    public string Message { get => message; set { message = value; Invalidate(); } }

    public Color TextColor { get => paint.Color; set { paint.Color = value; Invalidate(); } }

    protected override void OnDraw(Canvas g)
    {
        if (string.IsNullOrEmpty(message)) return;
        float tail = Ui.Sf(16);
        var r = new RectF(tail, Ui.S(4), Width - Ui.S(4), Height - Ui.S(8));
        using var path = Ui.RoundRect(r, Ui.Sf(16));
        float cy = r.CenterY();
        using var tri = new Path();
        tri.MoveTo(r.Left + 1, cy - tail * 0.6f);
        tri.LineTo(1, cy);
        tri.LineTo(r.Left + 1, cy + tail * 0.6f);
        tri.Close();
        path.AddPath(tri);
        g.Save();
        g.Translate(0, Ui.S(4));
        using (var sp = Ui.Fill(Color.Argb(25, 90, 60, 30))) g.DrawPath(path, sp);
        g.Restore();
        using (var b = Ui.Fill(AppTheme.BubbleBack)) g.DrawPath(path, b);
        using (var pen = Ui.Stroke(AppTheme.Line, Ui.Sf(2))) g.DrawPath(path, pen);

        int textW = (int)(r.Width() - Ui.S(28));
        if (textW <= 0) return;
        using var layout = Android.Text.StaticLayout.Builder.Obtain(message, 0, message.Length, paint, textW)!
            .SetAlignment(Android.Text.Layout.Alignment.AlignCenter!)!.Build()!;
        g.Save();
        g.Translate(r.Left + Ui.S(14), cy - layout.Height / 2f);
        layout.Draw(g);
        g.Restore();
    }
}

/// <summary>화면 맨 아래 띠: 별 아이콘 사이에 한 줄 안내</summary>
public sealed class FooterBanner : PaintedView
{
    readonly Paint text = Ui.TextPaint(AppTheme.FooterText, Ui.Pt(15f), bold: true);
    readonly string message;

    public FooterBanner(Context c, string message) : base(c) => this.message = message;

    protected override void OnDraw(Canvas g)
    {
        using (var b = Ui.Fill(AppTheme.BottomBanner)) g.DrawRect(0, 0, Width, Height, b);
        using (var pen = Ui.Stroke(AppTheme.Lighten(AppTheme.Line, 0.3f), Ui.Sf(2))) g.DrawLine(0, 0, Width, 0, pen);
        float w = text.MeasureText(message), icon = Height * 0.6f, gap = Ui.S(12), x = (Width - w) / 2;
        Ui.DrawCentered(g, message, text, new RectF(0, 0, Width, Height));
        var star = Assets.Get(Ctx, Assets.Star);
        Assets.Draw(g, star, new RectF(x - gap - icon, (Height - icon) / 2, x - gap, (Height + icon) / 2));
        Assets.Draw(g, star, new RectF(x + w + gap, (Height - icon) / 2, x + w + gap + icon, (Height + icon) / 2));
    }

    public static LinearLayout.LayoutParams Params() => Ui.Lp(-1, 56);
}

/// <summary>화면 바탕: 테마 바탕색 + (Decorated 이면) 흐린 발자국 · 별 무늬</summary>
public sealed class DecorDrawable(Context c, bool decorated) : Drawable
{
    static readonly (float X, float Y, int Size, string Asset)[] Decor =
    [
        (0.035f, 0.18f, 40, Assets.Paw), (0.08f, 0.12f, 34, Assets.Star), (0.03f, 0.78f, 36, Assets.Paw),
        (0.055f, 0.86f, 42, Assets.Paw), (0.62f, 0.12f, 34, Assets.Star), (0.95f, 0.18f, 38, Assets.Paw),
        (0.93f, 0.84f, 42, Assets.Paw), (0.89f, 0.89f, 30, Assets.Star), (0.97f, 0.76f, 24, Assets.Star),
    ];

    public override void Draw(Canvas g)
    {
        var b = Bounds;
        g.DrawColor(AppTheme.Background);
        if (!decorated) return;
        foreach (var (x, y, size, asset) in Decor)
        {
            float s = Ui.Sf(size), cx = b.Left + b.Width() * x, cy = b.Top + b.Height() * y;
            Assets.Draw(g, Assets.Get(c, asset), new RectF(cx - s / 2, cy - s / 2, cx + s / 2, cy + s / 2), 115);
        }
    }

    public override void SetAlpha(int alpha) { }
    public override void SetColorFilter(ColorFilter? colorFilter) { }
    public override int Opacity => (int)Format.Opaque;
}
