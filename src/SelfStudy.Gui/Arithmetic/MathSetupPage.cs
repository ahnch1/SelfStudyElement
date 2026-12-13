using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Today;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>
/// 수학 연습 시작 화면: 지금 세트(설정)를 보여 주고 시작 (설정은 설정 › 수학 연습 설정에서).
/// 세트 = 같은 설정으로 한 오늘의 학습 하나. 설정을 바꾸면 따로 기록되고, 달력에서 이전 세트를 골라 이어 하기 · 다시 하기.
/// 같은 세트를 다시 시작하면 새 문제로 이전 기록을 덮어쓸지 물음
/// </summary>
public sealed class MathSetupPage : StudyPage
{
    public override string? PageTitle => "수학 연습";

    /// <summary>지금 세트의 기록 (없으면 null = 이 설정으로 처음)</summary>
    readonly StudyTask? set;

    /// <param name="set">달력에서 고른 세트 (null = 오늘 같은 설정으로 한 세트)</param>
    public MathSetupPage(AppServices services, StudyTask? set = null) : base(services)
    {
        var options = CurrentOptions;
        var data = Services.Records.Data;
        this.set = set ?? data.FindMathSet(options, DateTime.Today);
        var unfinished = this.set is { Status: StudyStatus.InProgress, Pending.Count: > 0 } ? this.set : null;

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
            Ui.Button("달력에서 세트 고르기", Theme.TodayButton, 16f, (_, _) => PickSet(), Assets.Paw),
            Ui.Button("오늘의 학습", Theme.TodayButton, 16f, (_, _) => Navigator.Show(new TodayPage(Services)), Assets.Star),
            Ui.Button($"오답 노트 ({data.OpenNotes.Count})", Theme.WrongNoteButton, 16f, (_, _) => Navigator.Show(new WrongNotePage(Services)), Assets.WrongNote));

        // 제목: 응원하는 토끼 + "오늘의 수학 연습" + 설정 알약 배지
        var titleStack = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent, Anchor = AnchorStyles.None };
        var title = Ui.Label("오늘의 수학 연습", 32f, Theme.Text, bold: true);
        title.AutoSize = true;
        title.Dock = DockStyle.None;
        title.Anchor = AnchorStyles.None;
        titleStack.Controls.Add(title, 0, 0);
        titleStack.Controls.Add(new PillLabel(options.Describe(), Theme.SummaryPillBack, Theme.SummaryPillText, 17f), 0, 1);
        var setLabel = Ui.Label(MathStarter.Describe(this.set), 14f, Theme.SubText, bold: true);
        setLabel.AutoSize = true;
        setLabel.Dock = DockStyle.None;
        setLabel.Anchor = AnchorStyles.None;
        setLabel.Margin = new Padding(0, Ui.S(6), 0, 0);
        titleStack.Controls.Add(setLabel, 0, 2);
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

    void Start() => MathStarter.Start(FindForm(), Services, Navigator, CurrentOptions, set);

    /// <summary>달력에서 세트를 고르면 그 설정을 지금 설정으로 저장하고 그 세트를 보여 줌</summary>
    void PickSet()
    {
        if (MathSetForm.Pick(FindForm(), Services.Records.Data, set) is not { Options: { } options } picked) return;
        Services.Records.Data.LastMathOptions = options.Normalize();
        Services.SaveRecords();
        Navigator.Show(new MathSetupPage(Services, picked));
    }

    /// <summary>설정이 바뀌면 화면을 새로 그림</summary>
    public override void OnSettingsChanged() => Navigator.Show(new MathSetupPage(Services));
}
