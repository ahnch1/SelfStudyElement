using Android.Views;
using Android.Widget;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 시작 화면 (Windows HomePage): 왼쪽 위 모은 별, 인사말 + 오늘의 학습 배지, 오른쪽 위 학습 달력,
/// 동물 친구 과목 카드 (국어 단어장 강아지 · 수학 연습 토끼 · 한자 공부(급수별) 부엉이 · 사전 모드), 아래 별 안내 띠
/// </summary>
public sealed class HomePage(MainActivity host) : Page(host)
{
    public override bool Decorated => true;

    public override View CreateView()
    {
        var page = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };

        var top = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        var greeting = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
        greeting.SetGravity(GravityFlags.Center);
        greeting.AddView(Text("오늘도 즐겁게 공부해 볼까요?", 28f, AppTheme.Text, bold: true), Ui.Wrap());
        greeting.AddView(Text("공부할 과목을 골라요", 16f, AppTheme.SubText), Ui.Wrap());
        greeting.AddView(new PillLabel(Ctx, TodayText(), AppTheme.StatusBadgeBack, AppTheme.StatusBadgeText, 14f, trailingIcon: Assets.Star), Ui.Wrap(6));
        top.AddView(greeting, Ui.Lp(0, -1, 1));
        var calendar = new StudyCalendarView(Ctx, Data.Records.Data);
        calendar.DayClicked += day => Navigator.Show(new TodayPage(Host, day));
        top.AddView(calendar, Ui.Lp(340, 300, 0, 6));
        page.AddView(top, Ui.Lp(-1, -2, 0, 6));

        var cards = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
        cards.SetGravity(GravityFlags.Center);
        cards.AddView(Card("국어 단어장", "가 나 다", AppTheme.KoreanCard, () => Navigator.Show(new VocabPage(Host))), Ui.Lp(250, 340, 0, 10));
        cards.AddView(Card("수학 연습", "1 + 2 = ?", AppTheme.MathCard, () => Navigator.Show(new MathSetupPage(Host))), Ui.Lp(250, 340, 0, 10));
        cards.AddView(Card("한자 공부", "天 地 人", AppTheme.HanjaCard, () => Navigator.Show(new HanjaLevelPage(Host))), Ui.Lp(250, 340, 0, 10));
        cards.AddView(Card("사전", "한자 · 구구단 · 국어", AppTheme.DictionaryCard, () => Navigator.Show(DictionaryTabs.Open(Host))), Ui.Lp(250, 340, 0, 10));
        page.AddView(cards, Ui.Lp(-1, 0, 1));

        int stars = Data.Records.Data.StarsOn(DateTime.Today);
        page.AddView(new FooterBanner(Ctx, stars > 0 ? $"오늘 모은 별  ★ {stars}개" : "문제를 한 번에 맞히면 별을 모을 수 있어요 ★"), FooterBanner.Params());

        // 왼쪽 위 구석: 지금까지 모은 별
        var root = new FrameLayout(Ctx);
        root.AddView(page, new FrameLayout.LayoutParams(-1, -1));
        var total = new PillLabel(Ctx, $"모은 별 {Data.Records.Data.TotalStars}개", AppTheme.StatusBadgeBack, AppTheme.StatusBadgeText, 16f, leadingIcon: Assets.Star);
        var corner = new FrameLayout.LayoutParams(-2, -2, GravityFlags.Top | GravityFlags.Start);
        corner.SetMargins(Ui.S(12), Ui.S(12), 0, 0);
        root.AddView(total, corner);
        return root;
    }

    SubjectCard Card(string title, string sample, SubjectStyle style, Action open)
    {
        var card = new SubjectCard(Ctx, title, sample, style);
        card.Click += (_, _) => open();
        return card;
    }

    /// <summary>예: "오늘의 학습: 완료 1개 · 진행중 1개"</summary>
    string TodayText()
    {
        var (done, open) = Data.Records.Data.ProgressOn(DateTime.Today);
        return done + open == 0 ? "오늘의 학습: 아직 시작하지 않았어요" : $"오늘의 학습: 완료 {done}개 · 진행중 {open}개";
    }
}
