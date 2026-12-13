using SelfStudy.Gui.Arithmetic;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Hanja;
using SelfStudy.Gui.Today;
using SelfStudy.Gui.Vocab;

namespace SelfStudy.Gui.Home;

/// <summary>시작 화면: 국어 단어장 / 수학 연습 / 한자 사전, 오른쪽 위 오늘의 학습 달력</summary>
public sealed class HomePage : StudyPage
{
    public HomePage(AppServices services) : base(services)
    {
        var calendar = new StudyCalendarView(Services.Records.Data) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
        calendar.DayClicked += day => Navigator.Show(new TodayPage(Services, day));

        var greeting = Ui.Stack(100, 0, 0);
        greeting.Padding = Padding.Empty;
        greeting.Controls.Add(Ui.Label("오늘도 즐겁게 공부해 볼까요?", 26f, Theme.Text, bold: true, ContentAlignment.BottomCenter), 0, 0);
        greeting.Controls.Add(Ui.Label("공부할 과목을 골라요", 15f, Theme.SubText), 0, 1);
        greeting.Controls.Add(Ui.Label(TodayText(), 14f, Theme.Purple, bold: true), 0, 2);

        // 위: 인사말 + 달력 (오른쪽 위)
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Height = calendar.Height + Ui.S(8) };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, calendar.Width + Ui.S(8)));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, calendar.Height + Ui.S(8)));
        top.Controls.Add(greeting, 0, 0);
        top.Controls.Add(calendar, 1, 0);

        var layout = Ui.Stack(0, 100, 0);
        layout.RowStyles[0] = new RowStyle(SizeType.Absolute, top.Height);
        layout.Controls.Add(top, 0, 0);

        var vocab = Tile("국어 단어장\n\n가  나  다", Theme.Blue, (_, _) => Navigator.Show(new VocabPage(Services)));
        var math = Tile("수학 연습\n\n1 + 2 = ?", Theme.Orange, (_, _) => Navigator.Show(new MathSetupPage(Services)));
        var hanja = Tile("한자 사전\n\n天  地  人", Theme.Purple, (_, _) => Navigator.Show(new HanjaPage(Services)));
        var tiles = Ui.CenteredRow(vocab, math, hanja);
        tiles.AutoSize = false;
        layout.Controls.Add(tiles, 0, 1);

        int stars = Services.Records.Data.StarsOn(DateTime.Today);
        string starText = stars > 0 ? $"오늘 모은 별  ★ {stars}개" : "수학 문제를 한 번에 맞히면 별을 모을 수 있어요  ★";
        layout.Controls.Add(Ui.Label(starText, 16f, Theme.Orange, bold: true), 0, 2);
        Controls.Add(layout);
    }

    /// <summary>예: "오늘의 학습: 완료 1개 · 진행중 1개"</summary>
    string TodayText()
    {
        var (done, open) = Services.Records.Data.ProgressOn(DateTime.Today);
        return done + open == 0 ? "오늘의 학습: 아직 시작하지 않았어요" : $"오늘의 학습: 완료 {done}개 · 진행중 {open}개";
    }

    static Button Tile(string text, Color color, EventHandler click)
    {
        var b = Ui.Button(text, color, 26f, click);
        b.AutoSize = false;
        b.Size = new Size(Ui.S(270), Ui.S(260));
        b.Margin = new Padding(Ui.S(14));
        return b;
    }
}
