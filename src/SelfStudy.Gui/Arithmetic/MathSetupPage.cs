using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Today;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 수학 연습 시작 화면: 지금 설정을 보여 주고 시작 (설정은 설정 › 수학 연습 설정에서).
/// 시작하면 오늘의 학습이 하나 생기고, 오늘 끝내지 못한 수학 학습이 있으면 이어 하기
/// </summary>
public sealed class MathSetupPage : StudyPage
{
    public override string? PageTitle => "수학 연습";

    public MathSetupPage(AppServices services) : base(services)
    {
        var options = CurrentOptions;
        var data = Services.Records.Data;
        var unfinished = data.TasksOn(DateTime.Today).LastOrDefault(t => t.Status == StudyStatus.InProgress);

        Decorated = true;
        var start = new List<Control>
        {
            Big(Ui.Button("시작하기 ▶", Theme.StartButton, 22f, (_, _) => Start())),
        };
        if (unfinished is not null)
            start.Add(Big(Ui.Button($"이어 하기 (남은 {unfinished.Pending.Count}문제)", Theme.ContinueButton, 22f,
                (_, _) => MathPlayPage.Continue(Navigator, Services, unfinished))));

        var tools = Ui.CenteredRow(
            Ui.Button("설정 바꾸기", Theme.SettingsButton, 16f, (_, _) => { if (MathSettingsForm.Edit(FindForm(), Services)) OnSettingsChanged(); }, Assets.Settings),
            Ui.Button("오늘의 학습", Theme.TodayButton, 16f, (_, _) => Navigator.Show(new TodayPage(Services)), Assets.Star),
            Ui.Button($"오답 노트 ({data.OpenNotes.Count})", Theme.WrongNoteButton, 16f, (_, _) => Navigator.Show(new WrongNotePage(Services)), Assets.WrongNote));

        // 제목: 응원하는 토끼 + "오늘의 수학 연습" + 설정 알약 배지
        var titleStack = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Anchor = AnchorStyles.None };
        var title = Ui.Label("오늘의 수학 연습", 32f, Theme.Text, bold: true);
        title.AutoSize = true;
        title.Dock = DockStyle.None;
        title.Anchor = AnchorStyles.None;
        titleStack.Controls.Add(title, 0, 0);
        titleStack.Controls.Add(new PillLabel(options.Describe(), Theme.SummaryPillBack, Theme.SummaryPillText, 17f), 0, 1);
        var titleRow = Ui.CenteredRow(new ImageBox(Assets.MascotRabbitCheer, 150), titleStack);

        var layout = Ui.Stack(0, 10, 0, 0, 30, 0, 14);
        layout.Controls.Add(Ui.Button("◀ 처음으로", Theme.BackButton, 15f, (_, _) => Navigator.GoHome()), 0, 0);
        layout.Controls.Add(titleRow, 0, 2);
        layout.Controls.Add(Ui.Label("틀린 문제는 모두 맞힐 때까지 다시 풀어요. 설정은 메뉴 › 설정에서 바꿀 수 있어요.", 15f, Theme.Text), 0, 3);
        layout.Controls.Add(Ui.CenteredRow([.. start]), 0, 4);
        layout.Controls.Add(tools, 0, 5);
        Controls.Add(layout);
        Controls.Add(new FooterBanner("수학 문제를 한 번에 맞히면 별을 모을 수 있어요 ★"));
    }

    /// <summary>주요 버튼 (시작 · 이어 하기): 크고 도톰하게</summary>
    static RoundButton Big(RoundButton b)
    {
        b.Padding = new Padding(Ui.S(44), Ui.S(16), Ui.S(44), Ui.S(16));
        b.Margin = new Padding(Ui.S(14));
        return b;
    }

    MathOptions CurrentOptions => (Services.Records.Data.LastMathOptions ?? MathOptions.Default).Normalize();

    void Start()
    {
        var options = CurrentOptions;
        var problems = new ProblemGenerator(Services.Rng).Generate(options);
        var task = Services.Records.Data.StartTask(StudyKind.Math, options, problems, DateTime.Now);
        Services.SaveRecords();
        MathPlayPage.Continue(Navigator, Services, task);
    }

    /// <summary>설정이 바뀌면 화면을 새로 그림</summary>
    public override void OnSettingsChanged() => Navigator.Show(new MathSetupPage(Services));
}
