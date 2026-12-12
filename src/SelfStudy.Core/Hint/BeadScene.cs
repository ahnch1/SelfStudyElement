namespace SelfStudy.Core.Hint;

/// <summary>구슬 한 개(=1) 또는 10개 묶음 막대(=10)</summary>
public enum BeadKind { One, Ten }

/// <summary>색 구분: 첫 번째 수=파랑, 두 번째 수=주황, 새로 생긴 묶음·풀린 낱개=초록</summary>
public enum BeadRole { First, Second, NewTen }

/// <summary>구역: 위 왼쪽(첫 번째 수) · 위 오른쪽(두 번째 수) · 아래 가운데(합치는 곳)</summary>
public enum BeadZone { Left, Right, Center }

public enum BeadState
{
    Normal,
    /// <summary>반짝임 (부족 표시, "짠!" 묶음 변신)</summary>
    Flash,
    /// <summary>빼는 구슬: 떨어져 나가며 흐려짐 (다음 단계에서 사라짐)</summary>
    Removed,
}

/// <summary>세로식 화면과 연동해 강조할 자리</summary>
public enum PlaceHighlight { None, Ones, Tens }

/// <summary>
/// 한 단계 화면의 구슬 하나. 같은 Id 는 단계가 바뀌어도 같은 구슬 → 화면은 위치를 옮기며 애니메이션.
/// Slot: 같은 구역 · 같은 종류 안에서의 자리 순서 (-1 = MergeTo 로 합쳐지는 중)
/// MergeTo: 이 단계에서 그 묶음 막대로 모여 사라짐 (낱개 10개 → 10개 묶음)
/// From: 이 단계에 처음 나오며 이전 단계의 그 구슬 자리에서 출발 (10개 묶음 → 낱개 10개)
/// </summary>
public sealed record BeadItem(
    string Id, BeadKind Kind, BeadRole Role, BeadZone Zone, int Slot,
    BeadState State = BeadState.Normal, int? Label = null, string? MergeTo = null, string? From = null)
{
    public int Value => Kind == BeadKind.Ten ? 10 : 1;

    /// <summary>단계가 끝났을 때 남아 있는 구슬인지</summary>
    public bool Remains => State != BeadState.Removed && MergeTo is null;
}

/// <summary>힌트 한 단계: 설명 문구 + 구슬 배치 (+ 마지막 단계의 식)</summary>
public sealed record HintStep(string Text, IReadOnlyList<BeadItem> Items, PlaceHighlight Highlight = PlaceHighlight.None, string? Equation = null)
{
    /// <summary>이 단계 끝에 남은 구슬이 나타내는 수</summary>
    public int RemainingValue(BeadZone? zone = null) =>
        Items.Where(i => i.Remains && (zone is null || i.Zone == zone)).Sum(i => i.Value);

    public int LabelCount => Items.Count(i => i.Label is not null);
}
