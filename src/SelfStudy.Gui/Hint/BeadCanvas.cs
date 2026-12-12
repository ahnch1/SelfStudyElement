using System.Diagnostics;
using System.Drawing.Drawing2D;
using SelfStudy.Core.Hint;

namespace SelfStudy.Gui.Hint;

/// <summary>
/// 구슬 애니메이션 판. 단계가 바뀌면 같은 Id 구슬은 이전 자리에서 새 자리로 움직이고,
/// 새 구슬은 나타나고(묶음이 풀린 낱개는 막대 자리에서 출발), 없어진 구슬은 흐려지며 사라짐.
/// 낱개 10개는 새 막대 안으로 모여 들어감 ("짠!"), 번호는 하나씩 차례로 나타남
/// </summary>
public sealed class BeadCanvas : Control
{
    /// <summary>움직이는 시간 (기획서: 0.6~1.0초)</summary>
    public const double MoveSeconds = 0.9;
    /// <summary>번호 하나가 나타나는 간격</summary>
    public const double CountSeconds = 0.4;

    sealed record Sprite(BeadItem Item, PointF From, PointF To, float A0, float A1);

    readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly List<Sprite> sprites = [];
    Dictionary<string, (BeadItem Item, PointF Pos, float Alpha)> endState = [];
    BeadLayout? layout;
    double stepStart;

    public BeadCanvas()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Color.White;
        timer.Tick += (_, _) => Invalidate();
        timer.Start();
    }

    public double Elapsed => clock.Elapsed.TotalSeconds - stepStart;

    /// <summary>이 단계의 움직임 · 번호 세기가 끝나는 시간</summary>
    public static double Duration(HintStep step) => MoveSeconds + step.LabelCount * CountSeconds;

    public void Load(IReadOnlyList<HintStep> steps)
    {
        layout = new BeadLayout(steps);
        Restart();
    }

    /// <summary>처음부터 다시 (이전 단계 없음)</summary>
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

    protected override void OnPaint(PaintEventArgs e)
    {
        if (layout is null) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = Math.Min(Width / layout.Width, Height / layout.Height);
        g.TranslateTransform((Width - layout.Width * scale) / 2f, (Height - layout.Height * scale) / 2f);
        g.ScaleTransform(scale, scale);

        double elapsed = Elapsed;
        float t = Ease(Math.Clamp(elapsed / MoveSeconds, 0, 1));
        float pulse = (float)(0.5 + 0.5 * Math.Sin(clock.Elapsed.TotalSeconds * 7));
        using var labelFont = new Font(Theme.UiFontName, 0.55f, FontStyle.Bold, GraphicsUnit.Pixel);

        // 막대를 먼저, 낱개를 위에 (모여 들어가는 낱개가 막대 위로 보이게)
        foreach (var s in sprites.OrderBy(s => s.Item.Kind == BeadKind.Ten ? 0 : 1))
        {
            float alpha = s.A0 + (s.A1 - s.A0) * t;
            if (alpha <= 0.01f) continue;
            var pos = new PointF(s.From.X + (s.To.X - s.From.X) * t, s.From.Y + (s.To.Y - s.From.Y) * t);
            bool flash = s.Item.State == BeadState.Flash;
            if (s.Item.Kind == BeadKind.Ten) BeadPainter.DrawBar(g, pos, s.Item.Role, alpha, flash ? pulse : -1);
            else BeadPainter.DrawBead(g, pos, s.Item.Role, alpha, flash ? pulse : -1);

            if (s.Item.Label is { } n && elapsed >= MoveSeconds * 0.5 + (n - 1) * CountSeconds)
                BeadPainter.DrawLabel(g, pos, n, labelFont);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}
