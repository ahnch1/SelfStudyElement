using SelfStudy.Gui.Arithmetic;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Home;
using SelfStudy.Gui.Today;

namespace SelfStudy.Windows.Shell;

/// <summary>메인 창: 메뉴 + 가운데 화면 하나. 창 제목 "화면 이름 - SelfStudy v버전"</summary>
public sealed class MainForm : Form, INavigator
{
    readonly AppServices services;
    readonly Panel host = new() { Dock = DockStyle.Fill };
    StudyPage? current;
    readonly BgmPlayer bgm = new(AppPaths.BgmDir);

    public MainForm(AppServices services)
    {
        this.services = services;
        AppBranding.Apply(this);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(Ui.S(1200), Ui.S(820));
        MinimumSize = new Size(Ui.S(900), Ui.S(640));
        BackColor = Theme.Background;
        Font = Theme.Body;

        bgm.Enabled = !services.Records.Data.MusicOff;
        Controls.Add(host);
        Controls.Add(BuildMenu());
        Shown += (_, _) =>
        {
            GoHome();
            ReportLoadErrors();
        };
    }

    MenuStrip BuildMenu()
    {
        var file = new ToolStripMenuItem("파일(&F)");
        file.DropDownItems.Add(new ToolStripMenuItem("처음 화면(&H)", null, (_, _) => GoHome()) { ShortcutKeys = Keys.Control | Keys.H });
        file.DropDownItems.Add(new ToolStripMenuItem("단어장 · 한자 사전 다시 읽기(&R)", null, (_, _) => ReloadWords()));
        file.DropDownItems.Add(new ToolStripMenuItem("참고 자료(reference) 폴더 열기(&O)", null, (_, _) => OpenFolder(AppPaths.ReferenceDir)));
        file.DropDownItems.Add(new ToolStripMenuItem("기록(log) 폴더 열기(&L)", null, (_, _) => OpenFolder(AppPaths.LogDir)));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(new ToolStripMenuItem("끝내기(&X)", null, (_, _) => Close()));

        // 최상위 메뉴: 누르면 바로 오늘의 학습 화면
        var today = new ToolStripMenuItem("오늘의 학습(&T)", null, (_, _) => Show(new TodayPage(services))) { ShortcutKeys = Keys.Control | Keys.T };

        var settings = new ToolStripMenuItem("설정(&S)");
        settings.DropDownItems.Add(new ToolStripMenuItem("수학 연습 설정(&M)...", null, (_, _) => EditMathSettings()));
        settings.DropDownItems.Add(new ToolStripMenuItem("오답 노트(&W)", null, (_, _) => Show(new WrongNotePage(services))));
        settings.DropDownItems.Add(new ToolStripSeparator());
        var music = new ToolStripMenuItem("배경 음악(&B)") { CheckOnClick = true, Checked = bgm.Enabled };
        music.CheckedChanged += (_, _) => SetMusic(music.Checked);
        settings.DropDownItems.Add(music);

        var help = new ToolStripMenuItem("도움말(&H)");
        help.DropDownItems.Add(new ToolStripMenuItem("SelfStudy 정보(&A)", null, (_, _) => ShowAbout()) { ShortcutKeys = Keys.F1 });

        var menu = new MenuStrip { Font = Theme.Font(11f), BackColor = Theme.Card };
        menu.Items.AddRange([file, today, settings, help]);
        MainMenuStrip = menu;
        return menu;
    }

    public void Show(StudyPage page)
    {
        if (current is { } old)
        {
            old.OnLeaving();
            host.Controls.Remove(old);
            BeginInvoke(old.Dispose); // 지금 처리 중인 버튼 클릭이 끝난 뒤 정리
        }
        current = page;
        page.Navigator = this;
        host.Controls.Add(page);
        AppBranding.Apply(this, page.PageTitle);
        bgm.Play(page.Music);
        page.Focus();
        page.OnEntered();
    }

    public void GoHome() => Show(new HomePage(services));

    void ReloadWords()
    {
        services.LoadWords();
        services.LoadHanja();
        if (!ReportLoadErrors())
            MessageBox.Show(this, $"다시 읽었어요. (낱말 {services.Words.Words.Count}개, 한자 {services.Hanja.Entries.Count}자)", AppBranding.Title);
        GoHome();
    }

    /// <summary>단어장 · 한자 사전을 못 읽었으면 알림 (알렸으면 true)</summary>
    bool ReportLoadErrors()
    {
        var errors = new List<string>();
        if (services.WordsError is { } w) errors.Add($"단어장을 읽지 못했어요.\n{w}");
        if (services.HanjaError is { } h) errors.Add($"한자 사전을 읽지 못했어요.\n{h}");
        if (errors.Count == 0) return false;
        MessageBox.Show(this, string.Join("\n\n", errors), AppBranding.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return true;
    }

    /// <summary>배경 음악 켜기 · 끄기 (학습 기록에 저장 → 다음 실행에도)</summary>
    void SetMusic(bool on)
    {
        bgm.Enabled = on;
        services.Records.Data.MusicOff = !on;
        services.SaveRecords();
    }

    /// <summary>창을 내리면 음악을 멈추고, 다시 올리면 이어서</summary>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        bgm.Suspend(WindowState == FormWindowState.Minimized);
    }

    void EditMathSettings()
    {
        if (MathSettingsForm.Edit(this, services)) current?.OnSettingsChanged();
    }

    static void OpenFolder(string dir)
    {
        Directory.CreateDirectory(dir);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true });
    }

    void ShowAbout()
    {
        using var about = new AboutForm();
        about.ShowDialog(this);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        current?.OnLeaving();
        bgm.Dispose();
        base.OnFormClosing(e);
    }
}
