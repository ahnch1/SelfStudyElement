using Android.Content;
using Android.Views;

namespace SelfStudy.Droid;

/// <summary>화면 전환: MainActivity 가 구현 (Windows INavigator 와 같음)</summary>
public interface INavigator
{
    void Show(Page page);
    void GoHome();
}

/// <summary>
/// 화면 하나 (Windows StudyPage 와 같은 역할): CreateView 로 뷰를 만들고 MainActivity 가운데에 붙임.
/// 뒤로 가기는 OnBack (false 면 처음 화면으로)
/// </summary>
public abstract class Page(MainActivity host)
{
    public MainActivity Host { get; } = host;
    public Context Ctx => Host;
    public AppData Data { get; } = AppData.Get(host);
    public INavigator Navigator => Host;

    /// <summary>바탕에 발자국 · 별 무늬 (테마 화면: 시작 · 수학)</summary>
    public virtual bool Decorated => false;

    /// <summary>위 막대에 보이는 화면 이름 (null = 프로그램 이름만)</summary>
    public virtual string? Title => null;

    /// <summary>배경 음악 (메뉴 화면 = Menu, 문제를 푸는 학습 화면 = Progress)</summary>
    public virtual BgmTrack Music => BgmTrack.Menu;

    public abstract View CreateView();

    /// <summary>화면이 보인 뒤</summary>
    public virtual void OnEntered() { }

    /// <summary>설정 메뉴에서 설정을 바꾼 뒤 (설정을 보여 주는 화면은 새로 그림)</summary>
    public virtual void OnSettingsChanged() { }

    /// <summary>화면을 떠나기 전 (타이머 멈춤, 저장 등)</summary>
    public virtual void OnLeaving() { }

    /// <summary>뒤로 가기 (처리했으면 true, 아니면 처음 화면으로)</summary>
    public virtual bool OnBack() => false;

    protected Android.Widget.TextView Text(string text, float pt, Android.Graphics.Color? color = null, bool bold = false, GravityFlags gravity = GravityFlags.Center) =>
        Ui.Text(Ctx, text, pt, color, bold, gravity);

    protected RoundButton Button(string text, ButtonStyle style, float pt = 16f, Action? click = null, string? icon = null) =>
        Ui.Button(Ctx, text, style, pt, click, icon);

    /// <summary>처음 화면으로 돌아가는 베이지 버튼</summary>
    protected RoundButton HomeButton(float pt = 15f) => Button("◀ 처음으로", AppTheme.BackButton, pt, Navigator.GoHome);
}
