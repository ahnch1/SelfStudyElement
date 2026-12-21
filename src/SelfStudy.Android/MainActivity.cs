using Android.Content.PM;
using Android.Views;
using Android.Widget;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 앱 창 하나 (Windows MainForm): 위 막대 (화면 이름 · 처음 화면 · 오늘의 학습 · 설정 메뉴) + 가운데 화면 하나.
/// 화면은 Page 로 바꿔 끼움. 가로 화면 고정, 화면을 돌려도 다시 만들지 않음
/// </summary>
[Activity(Label = "@string/app_name", MainLauncher = true, Theme = "@android:style/Theme.Material.Light.NoActionBar",
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.KeyboardHidden)]
public class MainActivity : Activity, INavigator
{
    FrameLayout host = null!;
    TextView titleLabel = null!;
    Page? current;
    BgmPlayer bgm = null!;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        AppTheme.Load(this);
        var metrics = Resources!.DisplayMetrics!;
        Ui.Init(Math.Max(metrics.WidthPixels, metrics.HeightPixels), Math.Min(metrics.WidthPixels, metrics.HeightPixels));
        var data = AppData.Get(this);
        bgm = new BgmPlayer(this) { Enabled = !data.Records.Data.MusicOff };

        var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
        root.SetBackgroundColor(AppTheme.Background);
        root.SetFitsSystemWindows(true);
        root.AddView(BuildTopBar(), new LinearLayout.LayoutParams(-1, -2));
        host = new FrameLayout(this);
        root.AddView(host, new LinearLayout.LayoutParams(-1, 0, 1f));
        SetContentView(root);

        GoHome();
        if (data.Error is { } err) Dialogs.Alert(this, "단어장 · 한자 사전", $"읽지 못했어요.\n{err}");
    }

    View BuildTopBar()
    {
        var bar = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        bar.SetGravity(GravityFlags.CenterVertical);
        bar.SetBackgroundColor(AppTheme.Card);
        bar.SetPadding(Ui.S(12), 0, Ui.S(8), 0);
        titleLabel = Ui.Text(this, "", 12f, AppTheme.SubText, bold: true, GravityFlags.CenterVertical | GravityFlags.Left);
        bar.AddView(titleLabel, new LinearLayout.LayoutParams(0, -2, 1f));
        bar.AddView(MenuText("처음 화면", GoHome));
        bar.AddView(MenuText("오늘의 학습", () => Show(new TodayPage(this))));
        TextView? settings = null;
        settings = MenuText("설정 ▾", () => ShowSettingsMenu(settings!));
        bar.AddView(settings);
        return bar;
    }

    TextView MenuText(string text, Action click)
    {
        var t = Ui.Text(this, text, 12f, AppTheme.Text, bold: true);
        t.SetPadding(Ui.S(14), Ui.S(6), Ui.S(14), Ui.S(6));
        t.Clickable = true;
        t.Click += (_, _) => click();
        return t;
    }

    /// <summary>설정 메뉴 (Windows 설정 · 도움말): 수학 연습 설정 · 오답 노트 · 배경 음악 · 정보</summary>
    void ShowSettingsMenu(View anchor)
    {
        var menu = new PopupMenu(this, anchor);
        var items = menu.Menu!;
        items.Add(0, 1, 0, "수학 연습 설정…");
        items.Add(0, 2, 1, "오답 노트");
        var music = items.Add(0, 3, 2, "배경 음악")!;
        music.SetCheckable(true);
        music.SetChecked(bgm.Enabled);
        items.Add(0, 4, 3, "SelfStudy 정보");
        menu.MenuItemClick += (_, e) =>
        {
            switch (e.Item!.ItemId)
            {
                case 1: MathSettingsDialog.Edit(this, () => current?.OnSettingsChanged()); break;
                case 2: Show(new WrongNotePage(this)); break;
                case 3: SetMusic(!bgm.Enabled); break;
                case 4: ShowAbout(); break;
            }
        };
        menu.Show();
    }

    void SetMusic(bool on)
    {
        bgm.Enabled = on;
        var data = AppData.Get(this);
        data.Records.Data.MusicOff = !on;
        data.SaveRecords();
    }

    void ShowAbout()
    {
        string version = PackageManager?.GetPackageInfo(PackageName!, 0)?.VersionName ?? "";
        Dialogs.Alert(this, "SelfStudy 정보", $"SelfStudy v{version}\n초등 1~2학년 자습 프로그램\n국어 단어장 · 수학 연습 · 한자 공부 · 사전 (천자문 · 명심보감 · 사자성어)\n\n{SelfStudy.Core.Hanja.HanjaExamples.Credit}\n{SelfStudy.Core.Classics.PhraseBook.Credit}");
    }

    public void Show(Page page)
    {
        current?.OnLeaving();
        current = page;
        var view = page.CreateView();
        view.Background = new DecorDrawable(this, page.Decorated);
        host.RemoveAllViews();
        host.AddView(view, new FrameLayout.LayoutParams(-1, -1));
        titleLabel.Text = page.Title is { } t ? $"{t} - SelfStudy" : "SelfStudy";
        bgm.Play(page.Music);
        host.Post(page.OnEntered);
    }

    public void GoHome() => Show(new HomePage(this));

#pragma warning disable CS0618, CS0672, CA1422 // OnBackPressed: 모든 안드로이드 버전에서 같은 동작 (뒤로 가기 = 처음 화면, 처음 화면에서는 끝내기)
    public override void OnBackPressed()
    {
        if (current?.OnBack() == true) return;
        if (current is HomePage) { base.OnBackPressed(); return; }
        GoHome();
    }
#pragma warning restore CS0618, CS0672, CA1422

    protected override void OnPause()
    {
        base.OnPause();
        bgm.Suspend(true);
    }

    protected override void OnResume()
    {
        base.OnResume();
        bgm.Suspend(false);
    }

    protected override void OnDestroy()
    {
        current?.OnLeaving();
        bgm.Dispose();
        base.OnDestroy();
    }
}
