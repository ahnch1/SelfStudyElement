using System.Reflection;
using SelfStudy.Core;
using SelfStudy.Gui.Common;

namespace SelfStudy.Windows.Shell;

/// <summary>도움말 › SelfStudy 정보: 아이콘 · 버전 · 빌드 날짜 · 프로그램 설명</summary>
public sealed class AboutForm : Form
{
    const string Description =
        "초등학교 1~2학년 자습 프로그램\n\n" +
        "• 국어 단어장: 낱말 · 한자(훈과 음) · 뜻 · 예문 카드, 낱말 퀴즈\n" +
        "• 수학 연습: 덧셈 · 뺄셈, 한 자리 · 두 자리, 가로식 · 세로식\n" +
        "• 구슬 힌트: 받아올림 · 받아내림을 구슬 애니메이션으로\n" +
        "• 한자 공부 · 사전: 급수별 한자, 한자 퀴즈, 천자문 · 명심보감 · 사자성어\n" +
        "• 학습 기록: 외운 낱말, 푼 문제, 모은 별\n\n" +
        Core.Hanja.HanjaExamples.Credit + "\n" + Core.Classics.PhraseBook.Credit;

    public AboutForm()
    {
        AppBranding.Apply(this, "SelfStudy 정보");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Theme.Background;
        ClientSize = new Size(Ui.S(560), Ui.S(500));

        var picture = new PictureBox
        {
            Image = AppIcon.Load(128)?.ToBitmap(),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(Ui.S(128), Ui.S(128)),
            Anchor = AnchorStyles.None,
        };
        var ok = Ui.Button("확인", Theme.Blue, 14f, (_, _) => Close());
        AcceptButton = CancelButton = ok;

        var layout = Ui.Stack(0, 0, 0, 100, 0);
        layout.Controls.Add(picture, 0, 0);
        layout.Controls.Add(Ui.Label(AppInfo.Title, 22f, Theme.Text, bold: true), 0, 1);
        layout.Controls.Add(Ui.Label($"버전 {AppInfo.Version}   ·   빌드 {BuildDate}   ·   .NET {Environment.Version}", 11f, Theme.SubText), 0, 2);
        layout.Controls.Add(Ui.Label(Description, 12f, Theme.Text, align: ContentAlignment.MiddleLeft), 0, 3);
        layout.Controls.Add(Ui.CenteredRow(ok), 0, 4);
        layout.Padding = new Padding(Ui.S(24));
        Controls.Add(layout);
    }

    static string BuildDate =>
        Assembly.GetEntryAssembly()?.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "BuildDate")?.Value ?? "-";

    protected override void Dispose(bool disposing)
    {
        if (disposing) foreach (var p in Controls.OfType<TableLayoutPanel>().SelectMany(t => t.Controls.OfType<PictureBox>())) p.Image?.Dispose();
        base.Dispose(disposing);
    }
}
