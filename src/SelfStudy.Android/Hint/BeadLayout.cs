using System.Drawing;
using SelfStudy.Core.Hint;

namespace SelfStudy.Droid;

/// <summary>
/// 구슬 배치 (Windows BeadLayout 와 같은 코드, 단위: 구슬 지름 = 1). 위 줄 왼쪽 · 오른쪽 구역에 두 수, 아래 가운데 구역에서 합침.
/// 구역 크기는 모든 단계 중 가장 많을 때에 맞춰 고정 → 단계가 바뀌어도 자리가 흔들리지 않음
///   10개 묶음: 세로 막대 (구슬 10개), 낱개: 5개씩 줄
/// </summary>
public sealed class BeadLayout
{
    public const float BarW = 1.3f, BarH = 10.3f, BarGap = 0.5f, Cell = 1.2f, OnesGap = 0.9f;
    const int OnesPerRow = 5;
    const float Pad = 0.8f, ZoneGap = 3f, RowGap = 2.2f;

    readonly Dictionary<BeadZone, (int Tens, int Ones)> max = [];
    readonly Dictionary<BeadZone, PointF> origin = [];

    public float Width { get; }
    public float Height { get; }

    public BeadLayout(IEnumerable<HintStep> steps)
    {
        foreach (var zone in Enum.GetValues<BeadZone>()) max[zone] = (0, 0);
        foreach (var step in steps)
            foreach (var zone in Enum.GetValues<BeadZone>())
            {
                int tens = step.Items.Count(i => i.Zone == zone && i.Kind == BeadKind.Ten && i.Slot >= 0);
                int ones = step.Items.Count(i => i.Zone == zone && i.Kind == BeadKind.One && i.Slot >= 0);
                max[zone] = (Math.Max(max[zone].Tens, tens), Math.Max(max[zone].Ones, ones));
            }

        var (wl, hl) = ZoneSize(BeadZone.Left);
        var (wr, hr) = ZoneSize(BeadZone.Right);
        var (wc, hc) = ZoneSize(BeadZone.Center);
        bool top = wl > 0 || wr > 0;
        float topW = wl + wr + (wl > 0 && wr > 0 ? ZoneGap : 0);
        float topH = top ? Math.Max(hl, hr) : 0;
        Width = Math.Max(Math.Max(topW, wc), 12f) + 2 * Pad;
        Height = Pad + (top ? topH + RowGap : 0) + Math.Max(hc, 2f) + 1.4f + Pad; // 1.4: 빼는 구슬이 떨어질 자리

        float x = (Width - topW) / 2f;
        origin[BeadZone.Left] = new PointF(x, Pad);
        origin[BeadZone.Right] = new PointF(x + wl + (wl > 0 ? ZoneGap : 0), Pad);
        origin[BeadZone.Center] = new PointF((Width - wc) / 2f, Pad + (top ? topH + RowGap : 0));
    }

    (float W, float H) ZoneSize(BeadZone zone)
    {
        var (tens, ones) = max[zone];
        if (tens == 0 && ones == 0) return (0, 0);
        float w = tens * (BarW + BarGap) + (tens > 0 && ones > 0 ? OnesGap : 0) + Math.Min(ones, OnesPerRow) * Cell;
        float h = Math.Max(tens > 0 ? BarH : 0, (ones + OnesPerRow - 1) / OnesPerRow * Cell);
        return (w, h);
    }

    /// <summary>구슬(또는 막대)의 가운데</summary>
    public PointF Center(BeadItem item)
    {
        var o = origin[item.Zone];
        int slot = Math.Max(0, item.Slot);
        if (item.Kind == BeadKind.Ten)
            return new PointF(o.X + slot * (BarW + BarGap) + BarW / 2f, o.Y + BarH / 2f);
        int tens = max[item.Zone].Tens;
        float onesX = o.X + tens * (BarW + BarGap) + (tens > 0 ? OnesGap : 0);
        return new PointF(onesX + slot % OnesPerRow * Cell + Cell / 2f, o.Y + slot / OnesPerRow * Cell + Cell / 2f);
    }

    /// <summary>막대 안 k번째 구슬의 가운데 (낱개 10개 ↔ 10개 묶음 변신)</summary>
    public static PointF BeadInBar(PointF barCenter, int k) =>
        new(barCenter.X, barCenter.Y - BarH / 2f + 0.15f + 0.5f + k);
}
