namespace SelfStudy.Gui.Common;

/// <summary>화면 전환: 메인 창이 구현</summary>
public interface INavigator
{
    void Show(StudyPage page);
    void GoHome();
}

/// <summary>메인 창 가운데에 들어가는 화면 하나 (시작 · 단어장 · 수학 …)</summary>
public class StudyPage : UserControl
{
    protected StudyPage(AppServices services)
    {
        Services = services;
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        Font = Theme.Body;
        DoubleBuffered = true;
    }

    /// <summary>디자이너용</summary>
    protected StudyPage() : this(null!) { }

    public AppServices Services { get; }

    /// <summary>창 제목에 붙는 화면 이름 (null = 프로그램 제목만)</summary>
    public virtual string? PageTitle => null;

    /// <summary>메인 창이 화면을 붙일 때 넣어 줌</summary>
    public INavigator Navigator { get; set; } = null!;

    /// <summary>화면이 보인 뒤 (포커스 등)</summary>
    public virtual void OnEntered() { }

    /// <summary>설정 메뉴에서 설정을 바꾼 뒤 (설정을 보여 주는 화면은 새로 그림)</summary>
    public virtual void OnSettingsChanged() { }

    /// <summary>화면을 떠나기 전 (타이머 멈춤, 저장 등)</summary>
    public virtual void OnLeaving() { }
}
