using SelfStudy.Gui.Common;
using SelfStudy.Gui.Home;

namespace SelfStudy.Windows.Shell;

/// <summary>메인 창: 메뉴 + 가운데 화면 하나. 창 제목 "화면 이름 - SelfStudy v버전"</summary>
public sealed class MainForm : Form, INavigator
{
    readonly AppServices services;
    readonly Panel host = new() { Dock = DockStyle.Fill };
    StudyPage? current;

    public MainForm(AppServices services)
    {
        this.services = services;
        AppBranding.Apply(this);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(Ui.S(1200), Ui.S(820));
        MinimumSize = new Size(Ui.S(900), Ui.S(640));
        BackColor = Theme.Background;
        Font = Theme.Body;

        Controls.Add(host);
        Controls.Add(BuildMenu());
        Shown += (_, _) =>
        {
            GoHome();
            if (services.WordsError is { } err)
                MessageBox.Show(this, $"단어장을 읽지 못했어요.\n{err}", AppBranding.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
    }

    MenuStrip BuildMenu()
    {
        var file = new ToolStripMenuItem("파일(&F)");
        file.DropDownItems.Add(new ToolStripMenuItem("처음 화면(&H)", null, (_, _) => GoHome()) { ShortcutKeys = Keys.Control | Keys.H });
        file.DropDownItems.Add(new ToolStripMenuItem("단어장 다시 읽기(&R)", null, (_, _) => ReloadWords()));
        file.DropDownItems.Add(new ToolStripMenuItem("단어장 파일 폴더 열기(&O)", null, (_, _) => OpenFolder(AppPaths.SettingDir)));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(new ToolStripMenuItem("끝내기(&X)", null, (_, _) => Close()));

        var help = new ToolStripMenuItem("도움말(&H)");
        help.DropDownItems.Add(new ToolStripMenuItem("SelfStudy 정보(&A)", null, (_, _) => ShowAbout()) { ShortcutKeys = Keys.F1 });

        var menu = new MenuStrip { Font = Theme.Font(11f), BackColor = Theme.Card };
        menu.Items.AddRange([file, help]);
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
        page.Focus();
        page.OnEntered();
    }

    public void GoHome() => Show(new HomePage(services));

    void ReloadWords()
    {
        services.LoadWords();
        if (services.WordsError is { } err)
            MessageBox.Show(this, $"단어장을 읽지 못했어요.\n{err}", AppBranding.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            MessageBox.Show(this, $"단어장을 다시 읽었어요. (낱말 {services.Words.Words.Count}개)", AppBranding.Title);
        GoHome();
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
        base.OnFormClosing(e);
    }
}
