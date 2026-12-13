using Android.Views;
using Android.Widget;
using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 수학 연습 시작 화면 (Windows MathSetupPage): 지금 세트(설정)와 그 기록, 시작 · 이어 하기,
/// 설정 바꾸기 · 달력에서 세트 고르기 · 오늘의 학습 · 오답 노트
/// </summary>
public sealed class MathSetupPage(MainActivity host, StudyTask? chosen = null) : Page(host)
{
    StudyTask? set;

    public override bool Decorated => true;
    public override string? Title => "수학 연습";

    MathOptions CurrentOptions => (Data.Records.Data.LastMathOptions ?? MathOptions.Default).Normalize();

    public override View CreateView()
    {
        var options = CurrentOptions;
        var data = Data.Records.Data;
        set = chosen ?? data.FindMathSet(options, DateTime.Today);
        var unfinished = set is { Status: StudyStatus.InProgress, Pending.Count: > 0 } ? set : null;

        var title = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        title.SetGravity(GravityFlags.Center);
        title.AddView(Text("오늘의 수학 연습", 32f, AppTheme.Text, bold: true), Ui.Wrap());
        title.AddView(new PillLabel(Ctx, options.Describe(), AppTheme.SummaryPillBack, AppTheme.SummaryPillText, 17f), Ui.Wrap(2));
        title.AddView(Text(MathStarter.Describe(set), 14f, AppTheme.SubText, bold: true), Ui.Wrap(2));
        var titleRow = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        titleRow.SetGravity(GravityFlags.Center);
        titleRow.AddView(new ImageBox(Ctx, Assets.MascotRabbitCheer), Ui.Lp(150, 150));
        titleRow.AddView(title, Ui.Wrap(4));

        var start = Big(Button("시작하기 ▶", AppTheme.StartButton, 22f, () => MathStarter.Start(Host, CurrentOptions, set)));
        var main = Ui.Row(Ctx, start);
        if (unfinished is not null)
            main.AddView(Big(Button($"이어 하기 (남은 {unfinished.Pending.Count}문제)", AppTheme.ContinueButton, 22f, () => MathPlayPage.Continue(Host, unfinished))), Ui.Wrap(14));

        var tools = Ui.Row(Ctx,
            Button("설정 바꾸기", AppTheme.SettingsButton, 16f, () => MathSettingsDialog.Edit(Host, OnSettingsChanged), Assets.Settings),
            Button("달력에서 세트 고르기", AppTheme.TodayButton, 16f, PickSet, Assets.Paw),
            Button("오늘의 학습", AppTheme.TodayButton, 16f, () => Navigator.Show(new TodayPage(Host)), Assets.Star),
            Button($"오답 노트 ({data.OpenNotes.Count})", AppTheme.WrongNoteButton, 16f, () => Navigator.Show(new WrongNotePage(Host)), Assets.WrongNote));

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        top.AddView(HomeButton(), Ui.Wrap(4));

        var center = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        center.SetGravity(GravityFlags.Center);
        center.AddView(titleRow, Ui.Wrap());
        center.AddView(Text("틀린 문제는 모두 맞힐 때까지 다시 풀어요. 설정은 메뉴 › 설정에서 바꿀 수 있어요.", 15f), Ui.Wrap(4));
        center.AddView(main, Ui.Wrap(10));
        center.AddView(tools, Ui.Wrap(4));

        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        page.SetPadding(Ui.S(12), Ui.S(8), Ui.S(12), 0);
        page.AddView(top, Ui.Lp(-1, -2));
        page.AddView(center, Ui.Lp(-1, 0, 1));
        page.AddView(new FooterBanner(Ctx, "수학 문제를 한 번에 맞히면 별을 모을 수 있어요 ★"), FooterBanner.Params());
        return page;
    }

    /// <summary>주요 버튼 (시작 · 이어 하기): 크고 도톰하게</summary>
    static RoundButton Big(RoundButton b)
    {
        b.PadH = Ui.S(44);
        b.PadV = Ui.S(16);
        return b;
    }

    /// <summary>달력에서 세트를 고르면 그 설정을 지금 설정으로 저장하고 그 세트를 보여 줌</summary>
    void PickSet() => MathSetDialog.Pick(Host, set, picked =>
    {
        if (picked.Options is not { } options) return;
        Data.Records.Data.LastMathOptions = options.Normalize();
        Data.SaveRecords();
        Navigator.Show(new MathSetupPage(Host, picked));
    });

    public override void OnSettingsChanged() => Navigator.Show(new MathSetupPage(Host));
}
