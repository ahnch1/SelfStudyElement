using SelfStudy.Core.Arithmetic;
using SelfStudy.Gui.Common;

namespace SelfStudy.Gui.Arithmetic;

/// <summary>결과 요약: 맞힌 개수, 문제별 기록(입력값 · 힌트), 다시 풀기 · 틀린 문제 다시 풀기</summary>
public sealed class MathResultPage : StudyPage
{
    readonly MathSession session;

    public override string? PageTitle => "수학 결과";

    public MathResultPage(AppServices services, MathSession session) : base(services)
    {
        this.session = session;
        int total = session.Count, ok = session.FirstTryCount;
        string cheer = ok == total ? "모두 한 번에 맞혔어요! 정말 대단해요!"
            : ok * 10 >= total * 7 ? "아주 잘했어요!"
            : "조금씩 늘고 있어요! 다시 해 볼까요?";

        var list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            Font = Theme.Font(15f),
            BorderStyle = BorderStyle.None,
        };
        list.Columns.Add("번호", Ui.S(80), HorizontalAlignment.Center);
        list.Columns.Add("문제", Ui.S(200), HorizontalAlignment.Center);
        list.Columns.Add("정답", Ui.S(110), HorizontalAlignment.Center);
        list.Columns.Add("내가 쓴 답", Ui.S(260), HorizontalAlignment.Center);
        list.Columns.Add("결과", Ui.S(200), HorizontalAlignment.Center);
        list.Columns.Add("힌트", Ui.S(100), HorizontalAlignment.Center);
        for (int i = 0; i < session.Records.Count; i++)
        {
            var r = session.Records[i];
            string result = r.FirstTry ? "★ 한 번에" : r.Solved ? "☆ 다시 풀어 맞힘" : "△ 넘어감";
            var item = new ListViewItem([
                (i + 1).ToString(), r.Problem.Text, r.Problem.Answer.ToString(),
                string.Join(", ", r.Inputs), result, r.HintUsed ? "○" : "",
            ]) { ForeColor = r.FirstTry ? Theme.Text : Theme.Orange };
            list.Items.Add(item);
        }

        var buttons = new List<Control>
        {
            Ui.Button("처음으로", Theme.Gray, 17f, (_, _) => Navigator.GoHome()),
        };
        if (session.Missed.Count > 0)
            buttons.Add(Ui.Button("틀린 문제 다시 풀기", Theme.Purple, 17f, (_, _) => Replay(session.Missed)));
        buttons.Add(Ui.Button("다시 풀기", Theme.Orange, 17f, (_, _) =>
            Replay(new ProblemGenerator(Services.Rng).Generate(session.Options))));

        var layout = Ui.Stack(0, 0, 100, 0);
        layout.Controls.Add(Ui.Label($"{total}문제 중 {ok}문제를 한 번에 맞혔어요!", 26f, Theme.Text, bold: true), 0, 0);
        layout.Controls.Add(Ui.Label($"{new string('★', ok)}{new string('☆', total - ok)}\n{cheer}", 20f, Theme.Orange, bold: true), 0, 1);
        layout.Controls.Add(list, 0, 2);
        layout.Controls.Add(Ui.CenteredRow([.. buttons]), 0, 3);
        Controls.Add(layout);
    }

    void Replay(IReadOnlyList<MathProblem> problems) =>
        Navigator.Show(new MathPlayPage(Services, new MathSession(session.Options, problems)));
}
