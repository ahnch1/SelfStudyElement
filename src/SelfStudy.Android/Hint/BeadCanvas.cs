using System.Diagnostics;
using Android.Content;
using Android.Graphics;
using SelfStudy.Core.Hint;
using Color = Android.Graphics.Color;
using PointF = System.Drawing.PointF;

namespace SelfStudy.Droid;

/// <summary>
/// 구슬 애니메이션 판 (Windows BeadCanvas · BeadPainter). 단계가 바뀌면 같은 Id 구슬은 이전 자리에서 새 자리로 움직이고,
/// 새 구슬은 나타나고(묶음이 풀린 낱개는 막대 자리에서 출발), 없어진 구슬은 흐려지며 사라짐.
/// 낱개 10개는 새 막대 안으로 모여 들어감 ("짠!"), 번호는 하나씩 차례로 나타남.
/// 배치는 구슬 지름 = 1 단위 (BeadLayout), 그릴 때 화면 px 로 바꿈
/// </summary>
public sealed class BeadCanvas(Context c) : PaintedView(c)
{
    public const double MoveSeconds = 0.9;
    public const double CountSeconds = 0.4;
    const float D = 0.9f;

    sealed record Sprite(BeadItem Item, PointF From, PointF To, float A0, float A1);

    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly List<Sprite> sprites = [];
    Dictionary<string, (BeadItem Item, PointF Pos, float Alpha)> endState = [];
    BeadLayout? layout;
    double stepStart;
    float scale = 1, ox, oy;

    public double Elapsed => clock.Elapsed.TotalSeconds - stepStart;

    public static double Duration(HintStep step) => MoveSeconds + step.LabelCount * CountSeconds;

    public void Load(IReadOnlyList<HintStep> steps)
    {
        layout = new BeadLayout(steps);
        Restart();
    }

    public void Restart()
    {
        endState = [];
        sprites.Clear();
    }

    public void ShowStep(HintStep step)
    {
        if (layout is null) return;
        sprites.Clear();
        var centers = step.Items.Where(i => i.Slot >= 0).ToDictionary(i => i.Id, layout.Center);
        var mergeCount = new Dictionary<string, int>();
        var fromCount = new Dictionary<string, int>();
        var next = new Dictionary<string, (BeadItem, PointF, float)>();
        foreach (var item in step.Items)
        {
            PointF to;
            float a1 = 1f;
            if (item.MergeTo is { } target && centers.TryGetValue(target, out var bar))
            {
                int k = mergeCount[target] = mergeCount.GetValueOrDefault(target) + 1;
                to = BeadLayout.BeadInBar(bar, k - 1);
                a1 = 0f;
            }
            else
            {
                to = centers[item.Id];
                if (item.State == BeadState.Removed) { to.Y += 1.1f; a1 = 0.25f; }
            }
            PointF from = to;
            float a0 = 0f;
            if (endState.TryGetValue(item.Id, out var prev)) { from = prev.Pos; a0 = prev.Alpha; }
            else if (item.From is { } src && endState.TryGetValue(src, out var origin))
            {
                int k = fromCount[src] = fromCount.GetValueOrDefault(src) + 1;
                from = BeadLayout.BeadInBar(origin.Pos, k - 1);
                a0 = 1f;
            }
            sprites.Add(new Sprite(item, from, to, a0, a1));
            next[item.Id] = (item, to, a1);
        }
        foreach (var (id, prev) in endState)
            if (!next.ContainsKey(id) && prev.Alpha > 0.01f)
                sprites.Add(new Sprite(prev.Item with { State = BeadState.Normal, Label = null }, prev.Pos, prev.Pos, prev.Alpha, 0f));
        endState = next;
        stepStart = clock.Elapsed.TotalSeconds;
        Invalidate();
    }

    static float Ease(double t) => (float)(t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2);

    float Px(float u) => ox + u * scale;
    float Py(float u) => oy + u * scale;
    RectF R(float x, float y, float w, float h) => new(Px(x), Py(y), Px(x + w), Py(y + h));

    protected override void OnDraw(Canvas g)
    {
        g.DrawColor(Color.White);
        if (layout is null) return;
        scale = Math.Min(Width / layout.Width, Height / layout.Height);
        ox = (Width - layout.Width * scale) / 2f;
        oy = (Height - layout.Height * scale) / 2f;
        double elapsed = Elapsed;
        float t = Ease(Math.Clamp(elapsed / MoveSeconds, 0, 1));
        float pulse = (float)(0.5 + 0.5 * Math.Sin(clock.Elapsed.TotalSeconds * 7));
        using var label = Ui.TextPaint(Color.White, 0.55f * scale, bold: true);
        foreach (var s in sprites.OrderBy(s => s.Item.Kind == BeadKind.Ten ? 0 : 1))
        {
            float alpha = s.A0 + (s.A1 - s.A0) * t;
            if (alpha <= 0.01f) continue;
            var pos = new PointF(s.From.X + (s.To.X - s.From.X) * t, s.From.Y + (s.To.Y - s.From.Y) * t);
            bool flash = s.Item.State == BeadState.Flash;
            if (s.Item.Kind == BeadKind.Ten) DrawBar(g, pos, s.Item.Role, alpha, flash ? pulse : -1);
            else DrawBead(g, pos, s.Item.Role, alpha, flash ? pulse : -1);
            if (s.Item.Label is { } n && elapsed >= MoveSeconds * 0.5 + (n - 1) * CountSeconds)
                Ui.DrawCentered(g, n.ToString(), label, R(pos.X - 0.6f, pos.Y - 0.5f, 1.2f, 1.04f));
        }
        PostInvalidateOnAnimation(); // 계속 움직임 (반짝임 · 번호)
    }

    static Color A(Color c, float a) => Color.Argb((int)(Math.Clamp(a, 0, 1) * 255), c.R, c.G, c.B);

    void DrawBead(Canvas g, PointF c, BeadRole role, float alpha, float glow)
    {
        var color = AppTheme.BeadColor(role);
        if (glow >= 0) using (var gp = Ui.Fill(Color.Argb((int)(60 + 120 * glow), 255, 213, 79))) g.DrawOval(R(c.X - 0.75f, c.Y - 0.75f, 1.5f, 1.5f), gp);
        var r = R(c.X - D / 2, c.Y - D / 2, D, D);
        using (var b = Ui.Fill(A(color, alpha))) g.DrawOval(r, b);
        using (var p = Ui.Stroke(A(AppTheme.Darken(color, 0.1f), alpha), 0.06f * scale)) g.DrawOval(r, p);
        using var shine = Ui.Fill(A(Color.White, alpha * 0.55f));
        g.DrawOval(R(c.X - D * 0.3f, c.Y - D * 0.32f, D * 0.3f, D * 0.22f), shine);
    }

    void DrawBar(Canvas g, PointF center, BeadRole role, float alpha, float glow)
    {
        var color = AppTheme.BeadColor(role);
        float l = center.X - BeadLayout.BarW / 2, t = center.Y - BeadLayout.BarH / 2;
        if (glow >= 0)
        {
            using (var gp = Ui.Fill(Color.Argb((int)(60 + 120 * glow), 255, 213, 79)))
            using (var path = Ui.RoundRect(R(l - 0.35f, t - 0.35f, BeadLayout.BarW + 0.7f, BeadLayout.BarH + 0.7f), 0.6f * scale)) g.DrawPath(path, gp);
            using var sp = Ui.Stroke(Color.Argb((int)(120 + 135 * glow), 255, 179, 0), 0.12f * scale);
            float len = 0.3f + 0.3f * glow, rr = l + BeadLayout.BarW, bb = t + BeadLayout.BarH;
            foreach (var (sx, sy) in new[] { (l - 0.6f, t), (rr + 0.6f, t + 1.5f), (l - 0.6f, bb - 2f), (rr + 0.6f, bb - 0.5f) })
            {
                g.DrawLine(Px(sx - len), Py(sy), Px(sx + len), Py(sy), sp);
                g.DrawLine(Px(sx), Py(sy - len), Px(sx), Py(sy + len), sp);
            }
        }
        using (var path = Ui.RoundRect(R(l, t, BeadLayout.BarW, BeadLayout.BarH), 0.4f * scale))
        {
            using (var fill = Ui.Fill(A(AppTheme.Lighten(color, 0.75f), alpha))) g.DrawPath(path, fill);
            using var pen = Ui.Stroke(A(color, alpha), 0.08f * scale);
            g.DrawPath(path, pen);
        }
        for (int k = 0; k < 10; k++) DrawBead(g, BeadLayout.BeadInBar(center, k), role, alpha, -1);
    }
}
