namespace SelfStudy.Core.Hint;

/// <summary>
/// 힌트 단계를 차례로 쌓는 도구. 구슬을 바꾼 뒤 Snapshot 으로 한 단계를 찍음.
/// 상태(반짝임 · 빼기 · 번호 · 합치기 · 출발점)는 그 단계에만 해당 → Snapshot 뒤에 정리
/// </summary>
internal sealed class SceneBuilder
{
    sealed class Item(string id, BeadKind kind, BeadRole role, BeadZone zone)
    {
        public string Id = id;
        public BeadKind Kind = kind;
        public BeadRole Role = role;
        public BeadZone Zone = zone;
        public BeadState State;
        public int? Label;
        public string? MergeTo;
        public string? From;
        public bool Active => State != BeadState.Removed && MergeTo is null;
    }

    readonly List<Item> items = [];
    readonly List<HintStep> steps = [];
    int seq;

    public IReadOnlyList<HintStep> Steps => steps;

    /// <summary>수 하나를 10개 묶음 + 낱개로 놓음 (id: 접두어 + t/o + 번호)</summary>
    public void AddNumber(string prefix, int value, BeadRole role, BeadZone zone)
    {
        for (int t = 0; t < value / 10; t++) items.Add(new Item($"{prefix}t{t}", BeadKind.Ten, role, zone));
        for (int o = 0; o < value % 10; o++) items.Add(new Item($"{prefix}o{o}", BeadKind.One, role, zone));
    }

    /// <summary>화면에 놓이는 순서: 구역·종류별로 첫 번째 수 → 두 번째 수 → 새 묶음 (안정 정렬)</summary>
    List<Item> Ordered(BeadZone zone, BeadKind kind) =>
        items.Where(i => i.Zone == zone && i.Kind == kind).OrderBy(i => i.Role).ToList();

    List<Item> Active(BeadZone zone, BeadKind kind) => Ordered(zone, kind).Where(i => i.Active).ToList();

    public void MoveAll(BeadZone to) => items.ForEach(i => i.Zone = to);

    public void Move(BeadKind kind, BeadZone to) => items.Where(i => i.Kind == kind).ToList().ForEach(i => i.Zone = to);

    /// <summary>낱개에 1부터 번호 (하나씩 세기)</summary>
    public void LabelOnes(BeadZone zone)
    {
        int n = 1;
        foreach (var i in Active(zone, BeadKind.One)) i.Label = n++;
    }

    public void Flash(BeadZone zone, BeadKind kind) => Active(zone, kind).ForEach(i => i.State = BeadState.Flash);

    /// <summary>뒤에서부터 n개를 뺌 (흐려지며 떨어져 나감)</summary>
    public void RemoveLast(BeadZone zone, BeadKind kind, int n)
    {
        foreach (var i in Active(zone, kind).TakeLast(n)) i.State = BeadState.Removed;
    }

    /// <summary>낱개 10개가 모여 새 10개 묶음으로 변신 ("짠!")</summary>
    public void GroupTen(BeadZone zone)
    {
        string id = $"n{seq++}";
        foreach (var i in Active(zone, BeadKind.One).Take(10)) i.MergeTo = id;
        items.Add(new Item(id, BeadKind.Ten, BeadRole.NewTen, zone) { State = BeadState.Flash });
    }

    /// <summary>10개 묶음 하나를 풀어 낱개 10개로 (받아내림)</summary>
    public void UnpackTen(BeadZone zone)
    {
        var bar = Active(zone, BeadKind.Ten).Last();
        items.Remove(bar);
        int s = seq++;
        for (int k = 0; k < 10; k++)
            items.Add(new Item($"u{s}o{k}", BeadKind.One, BeadRole.NewTen, zone) { From = bar.Id });
    }

    public void Snapshot(string text, PlaceHighlight highlight = PlaceHighlight.None, string? equation = null)
    {
        var shot = new List<BeadItem>();
        foreach (var zone in Enum.GetValues<BeadZone>())
            foreach (var kind in Enum.GetValues<BeadKind>())
            {
                int slot = 0;
                foreach (var i in Ordered(zone, kind))
                    shot.Add(new BeadItem(i.Id, i.Kind, i.Role, i.Zone, i.MergeTo is null ? slot++ : -1, i.State, i.Label, i.MergeTo, i.From));
            }
        steps.Add(new HintStep(text, shot, highlight, equation));

        items.RemoveAll(i => !i.Active);
        foreach (var i in items) { i.State = BeadState.Normal; i.Label = null; i.From = null; }
    }
}
