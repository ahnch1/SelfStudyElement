using SelfStudy.Gui.Arithmetic;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Dictionary;
using SelfStudy.Gui.Hanja;
using SelfStudy.Gui.Today;
using SelfStudy.Gui.Vocab;

namespace SelfStudy.Gui.Home;

/// <summary>
/// 시작 화면 (doc/UI Main): 왼쪽 위 모은 별, 인사말 + 오늘의 학습 배지, 오른쪽 위 학습 달력,
/// 동물 친구 과목 카드 (국어 단어장 강아지 · 수학 연습 토끼 · 한자 공부(급수별) 부엉이 · 사전 모드), 아래 별 안내 띠
/// </summary>
public sealed class HomePage : StudyPage
{
    public HomePage(AppServices services) : base(services)
    {
        Decorated = true;

        var calendar = new StudyCalendarView(Services.Records.Data) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
        calendar.DayClicked += day => Navigator.Show(new TodayPage(Services, day));

        var greeting = Ui.Stack(55, 0, 0, 45);
        greeting.Padding = Padding.Empty;
        greeting.Controls.Add(Ui.Label("오늘도 즐겁게 공부해 볼까요?", 28f, Theme.Text, bold: true, ContentAlignment.BottomCenter), 0, 0);
        greeting.Controls.Add(Ui.Label("공부할 과목을 골라요", 16f, Theme.SubText), 0, 1);
        var badge = new PillLabel(TodayText(), Theme.StatusBadgeBack, Theme.StatusBadgeText, 14f, trailingIcon: Assets.Star);
        greeting.Controls.Add(Ui.CenteredRow(badge), 0, 2);

        // 위: 인사말 + 달력 (오른쪽 위)
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Height = calendar.Height + Ui.S(8) };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, calendar.Width + Ui.S(8)));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, calendar.Height + Ui.S(8)));
        top.Controls.Add(greeting, 0, 0);
        top.Controls.Add(calendar, 1, 0);

        var vocab = Card("국어 단어장", "가 나 다", Theme.KoreanCard, () => Navigator.Show(new VocabPage(Services)));
        var math = Card("수학 연습", "1 + 2 = ?", Theme.MathCard, () => Navigator.Show(new MathSetupPage(Services)));
        var hanja = Card("한자 공부", "天 地 人", Theme.HanjaCard, () => Navigator.Show(new HanjaLevelPage(Services)));
        var dictionary = Card("사전", "한자 · 구구단 · 국어", Theme.DictionaryCard, () => Navigator.Show(DictionaryTabs.Open(Services)));
        var tiles = Ui.CenteredRow(vocab, math, hanja, dictionary);
        tiles.AutoSize = false;

        var layout = Ui.Stack(0, 100);
        layout.RowStyles[0] = new RowStyle(SizeType.Absolute, top.Height);
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(tiles, 0, 1);
        Controls.Add(layout);

        int stars = Services.Records.Data.StarsOn(DateTime.Today);
        Controls.Add(new FooterBanner(stars > 0 ? $"오늘 모은 별  ★ {stars}개" : "문제를 한 번에 맞히면 별을 모을 수 있어요 ★"));

        // 왼쪽 위 구석: 지금까지 모은 별
        var total = new PillLabel($"모은 별 {Services.Records.Data.TotalStars}개", Theme.StatusBadgeBack, Theme.StatusBadgeText, 16f, leadingIcon: Assets.Star)
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Left,
            Location = new Point(Ui.S(12), Ui.S(12)),
        };
        Controls.Add(total);
        total.BringToFront();
    }

    static SubjectCard Card(string title, string sample, SubjectStyle style, Action open)
    {
        var card = new SubjectCard(title, sample, style);
        card.Click += (_, _) => open();
        return card;
    }

    /// <summary>예: "오늘의 학습: 완료 1개 · 진행중 1개"</summary>
    string TodayText()
    {
        var (done, open) = Services.Records.Data.ProgressOn(DateTime.Today);
        return done + open == 0 ? "오늘의 학습: 아직 시작하지 않았어요" : $"오늘의 학습: 완료 {done}개 · 진행중 {open}개";
    }
}
