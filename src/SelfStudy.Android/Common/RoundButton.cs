using Android.Content;
using Android.Graphics;
using Android.Views;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>
/// 둥글고 도톰한 입체 버튼 (Windows RoundButton 과 같은 모양): 아래쪽에 테두리 색 두께, 위쪽에 살짝 빛,
/// 누르면 내려앉음. 아이콘이 있으면 글자 왼쪽에. 글자에 \n 이 있으면 여러 줄
/// </summary>
public sealed class RoundButton : View
{
    string text;
    ButtonStyle style;
    Bitmap? icon;
    readonly Paint textPaint;

    public RoundButton(Context context, string text, ButtonStyle style, float pt, Bitmap? icon = null) : base(context)
    {
        this.text = text;
        this.style = style;
        this.icon = icon;
        textPaint = Ui.TextPaint(style.Text, Ui.Pt(pt), bold: true);
        PadH = Ui.S(20);
        PadV = Ui.S(8);
        Clickable = true;
        Focusable = true;
        SoundEffectsEnabled = true;
    }

    public int PadH { get; set; }
    public int PadV { get; set; }

    /// <summary>최소 너비 (같은 크기 버튼 표 · 키패드)</summary>
    public int MinWidthPx { get; set; }

    public string Text
    {
        get => text;
        set { text = value; RequestLayout(); Invalidate(); }
    }

    public ButtonStyle Style
    {
        get => style;
        set { style = value; textPaint.Color = value.Text; Invalidate(); }
    }

    public float TextPx
    {
        get => textPaint.TextSize;
        set { textPaint.TextSize = value; RequestLayout(); Invalidate(); }
    }

    /// <summary>글꼴 (한자 보기 등)</summary>
    public Typeface? Typeface
    {
        get => textPaint.Typeface;
        set { textPaint.SetTypeface(value); RequestLayout(); Invalidate(); }
    }

    int Depth => Ui.S(4);
    float Radius => Ui.Sf(14);
    int LineH => (int)(textPaint.FontSpacing);
    int IconSize => icon is null ? 0 : (int)(LineH * 1.1f);
    int IconGap => icon is null ? 0 : IconSize + Ui.S(8);
    string[] Lines => text.Split('\n');

    protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
    {
        float textW = Lines.Max(l => textPaint.MeasureText(l));
        int w = Math.Max(MinWidthPx, (int)Math.Ceiling(textW) + IconGap + PadH * 2 + Ui.S(8));
        int h = Math.Max(LineH * Lines.Length, IconSize) + PadV * 2 + Depth + Ui.S(6);
        SetMeasuredDimension(ResolveSize(w, widthMeasureSpec), ResolveSize(h, heightMeasureSpec));
    }

    protected override void DrawableStateChanged()
    {
        base.DrawableStateChanged();
        Invalidate();
    }

    public override bool Enabled
    {
        get => base.Enabled;
        set { base.Enabled = value; Invalidate(); }
    }

    protected override void OnDraw(Canvas g)
    {
        var back = Enabled ? style.Back : AppTheme.Blend(style.Back, AppTheme.Background, 0.55f);
        var border = Enabled ? style.Border : AppTheme.Blend(style.Border, AppTheme.Background, 0.55f);
        int depth = Depth, sink = Pressed ? depth / 2 : 0;
        var bottom = new RectF(1, 1 + depth, Width - 1, Height - 1);
        var face = new RectF(1, 1 + sink, Width - 1, Height - depth - 1 + sink);

        using (var p = Ui.RoundRect(bottom, Radius)) using (var b = Ui.Fill(border)) g.DrawPath(p, b);
        using (var p = Ui.RoundRect(face, Radius))
        {
            using (var b = Ui.Fill(back)) g.DrawPath(p, b);
            using var pen = Ui.Stroke(border, Ui.Sf(2));
            g.DrawPath(p, pen);
        }
        var shine = new RectF(face.Left + Radius * 0.6f, face.Top + Ui.S(4), face.Right - Radius * 0.6f, face.Top + Ui.S(4) + Math.Max(2, face.Height() * 0.16f));
        using (var p = Ui.RoundRect(shine, shine.Height() / 2)) using (var b = Ui.Fill(Color.Argb(Enabled ? 40 : 18, 255, 255, 255))) g.DrawPath(p, b);

        textPaint.Color = Enabled ? style.Text : AppTheme.Blend(style.Text, back, 0.4f);
        var lines = Lines;
        float lineH = LineH, totalH = lineH * lines.Length;
        if (icon is null)
        {
            for (int i = 0; i < lines.Length; i++)
                Ui.DrawCentered(g, lines[i], textPaint, new RectF(face.Left, face.CenterY() - totalH / 2 + i * lineH, face.Right, face.CenterY() - totalH / 2 + (i + 1) * lineH));
            return;
        }
        float textW = textPaint.MeasureText(text);
        float x = face.Left + Math.Max(0, (face.Width() - IconGap - textW) / 2);
        int s = IconSize;
        using (var ip = new Paint(PaintFlags.FilterBitmap | PaintFlags.AntiAlias))
            g.DrawBitmap(icon, null, new RectF(x, face.CenterY() - s / 2f, x + s, face.CenterY() + s / 2f), ip);
        textPaint.TextAlign = Paint.Align.Left;
        Ui.DrawCentered(g, text, textPaint, new RectF(x + IconGap, face.Top, face.Right, face.Bottom));
        textPaint.TextAlign = Paint.Align.Center;
    }
}
