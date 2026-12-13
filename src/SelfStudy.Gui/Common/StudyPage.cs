using System.Drawing.Imaging;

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

    /// <summary>바탕에 발자국 · 별 무늬를 흐리게 그림 (테마 화면: 시작 · 수학)</summary>
    protected bool Decorated { get; set; }

    /// <summary>무늬 자리 (화면 비율 x, y · 크기 px · 그림)</summary>
    static readonly (float X, float Y, int Size, string Asset)[] Decor =
    [
        (0.035f, 0.18f, 40, Assets.Paw), (0.08f, 0.12f, 34, Assets.Star), (0.03f, 0.78f, 36, Assets.Paw),
        (0.055f, 0.86f, 42, Assets.Paw), (0.62f, 0.12f, 34, Assets.Star), (0.95f, 0.18f, 38, Assets.Paw),
        (0.93f, 0.84f, 42, Assets.Paw), (0.89f, 0.89f, 30, Assets.Star), (0.97f, 0.76f, 24, Assets.Star),
    ];

    static readonly ImageAttributes Faint = MakeFaint(0.45f);

    static ImageAttributes MakeFaint(float alpha)
    {
        var a = new ImageAttributes();
        a.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
        return a;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        if (!Decorated) return;
        var g = e.Graphics;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        foreach (var (x, y, size, asset) in Decor)
        {
            if (Assets.Get(asset) is not { } img) continue;
            int s = Ui.S(size);
            g.DrawImage(img, new Rectangle((int)(Width * x) - s / 2, (int)(Height * y) - s / 2, s, s), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, Faint);
        }
    }

    /// <summary>창 제목에 붙는 화면 이름 (null = 프로그램 제목만)</summary>
    public virtual string? PageTitle => null;

    /// <summary>이 화면의 배경 음악 (메뉴 화면 = Menu, 문제를 푸는 학습 화면 = Progress)</summary>
    public virtual BgmTrack Music => BgmTrack.Menu;

    /// <summary>메인 창이 화면을 붙일 때 넣어 줌</summary>
    public INavigator Navigator { get; set; } = null!;

    /// <summary>화면이 보인 뒤 (포커스 등)</summary>
    public virtual void OnEntered() { }

    /// <summary>설정 메뉴에서 설정을 바꾼 뒤 (설정을 보여 주는 화면은 새로 그림)</summary>
    public virtual void OnSettingsChanged() { }

    /// <summary>화면을 떠나기 전 (타이머 멈춤, 저장 등)</summary>
    public virtual void OnLeaving() { }
}
