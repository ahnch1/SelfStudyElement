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

        var start = new List<Control>
        {
            Ui.Button("시작하기 ▶", Theme.Orange, 24f, (_, _) => Start()),
        };
        if (unfinished is not null)
            start.Add(Ui.Button($"이어 하기 (남은 {unfinished.Pending.Count}문제)", Theme.Green, 20f,
                (_, _) => MathPlayPage.Continue(Navigator, Services, unfinished)));

        var tools = Ui.CenteredRow(
            Ui.Button("설정 바꾸기", Theme.Blue, 15f, (_, _) => { if (MathSettingsForm.Edit(FindForm(), Services)) OnSettingsChanged(); }),
            Ui.Button("오늘의 학습", Theme.Purple, 15f, (_, _) => Navigator.Show(new TodayPage(Services))),
            Ui.Button($"오답 노트 ({data.OpenNotes.Count})", Theme.Purple, 15f, (_, _) => Navigator.Show(new WrongNotePage(Services))));

        var layout = Ui.Stack(0, 18, 0, 0, 30, 0, 22);
        layout.Controls.Add(Ui.Button("◀ 처음으로", Theme.Gray, 13f, (_, _) => Navigator.GoHome()), 0, 0);
        layout.Controls.Add(Ui.Label("오늘의 수학 연습", 26f, Theme.Text, bold: true, ContentAlignment.BottomCenter), 0, 1);
        layout.Controls.Add(Ui.Label(options.Describe(), 18f, Theme.Blue, bold: true), 0, 2);
        layout.Controls.Add(Ui.Label("틀린 문제는 모두 맞힐 때까지 다시 풀어요. 설정은 메뉴 › 설정에서 바꿀 수 있어요.", 13f, Theme.SubText), 0, 3);
        layout.Controls.Add(Ui.CenteredRow([.. start]), 0, 4);
        layout.Controls.Add(tools, 0, 5);
        Controls.Add(layout);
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
