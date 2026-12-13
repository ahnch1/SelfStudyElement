using Android.Content.PM;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using Color = Android.Graphics.Color;
using Orientation = Android.Widget.Orientation;

namespace SelfStudy.Droid;

/// <summary>
/// 시작 화면 (Windows 시작 화면과 같은 구성): 인사말 · 오늘의 학습 배지 · 동물 친구 과목 카드 · 아래 별 안내 띠.
/// 지금은 환경 구성용 첫 화면: 과목 화면은 차례로 옮겨 올 예정 (카드를 누르면 안내)
/// </summary>
[Activity(Label = "@string/app_name", MainLauncher = true, Theme = "@android:style/Theme.Material.Light.NoActionBar",
    ScreenOrientation = ScreenOrientation.FullUser)]
public class MainActivity : Activity
{
    AppData data = null!;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        AppTheme.Load(this);
        data = AppData.Get(this);
        if (!OperatingSystem.IsAndroidVersionAtLeast(35)) Window?.SetStatusBarColor(AppTheme.Background); // 35 부터는 화면 끝까지 그림 (상태 표시줄 색 없음)
        SetContentView(BuildHome());
    }

    View BuildHome()
    {
        var page = new LinearLayout(this) { Orientation = Orientation.Vertical };
        page.SetBackgroundColor(AppTheme.Background);
        page.SetFitsSystemWindows(true); // 상태 표시줄 · 내비게이션 바 밑으로 들어가지 않게

        var scroll = new ScrollView(this);
        var body = new LinearLayout(this) { Orientation = Orientation.Vertical };
        body.SetGravity(GravityFlags.CenterHorizontal);
        body.SetPadding(Dp(16), Dp(32), Dp(16), Dp(16));
        scroll.AddView(body);
        page.AddView(scroll, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));

        body.AddView(Text("오늘도 즐겁게 공부해 볼까요?", 26, AppTheme.Text, bold: true));
        body.AddView(Text("공부할 과목을 골라요", 16, AppTheme.SubText));
        body.AddView(Badge(TodayText()), Wrap(top: 12));

        var cards = new LinearLayout(this) { Orientation = Orientation.Vertical };
        cards.SetGravity(GravityFlags.CenterHorizontal);
        cards.AddView(Card("국어 단어장", $"낱말 {data.Words.Words.Count}개", "korean_card", Resource.Drawable.mascot_puppy), CardParams(top: 24));
        cards.AddView(Card("수학 연습", "1 + 2 = ?", "math_card", Resource.Drawable.mascot_rabbit), CardParams(top: 16));
        cards.AddView(Card("한자 사전", $"한자 {data.Hanja.Entries.Count}자", "hanja_card", Resource.Drawable.mascot_owl), CardParams(top: 16));
        body.AddView(cards);

        if (data.Error is { } err) body.AddView(Text(err, 13, Color.ParseColor("#E05A5A")), Wrap(top: 16));

        var footer = Text("수학 문제를 한 번에 맞히면 별을 모을 수 있어요 ★", 15, AppTheme.FooterText, bold: true);
        footer.SetBackgroundColor(AppTheme.BottomBanner);
        footer.SetPadding(Dp(12), Dp(14), Dp(12), Dp(14));
        page.AddView(footer, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        return page;
    }

    string TodayText()
    {
        var (done, open) = data.Records.Data.ProgressOn(DateTime.Today);
        return done + open == 0 ? "오늘의 학습: 아직 시작하지 않았어요" : $"오늘의 학습: 완료 {done}개 · 진행중 {open}개";
    }

    /// <summary>과목 카드: 연한 머리 띠 위 마스코트 + 진한 몸통의 과목 이름 (테두리 둥글게)</summary>
    View Card(string title, string sample, string style, int mascot)
    {
        var (header, bodyColor, border) = AppTheme.Card(style);
        var card = new LinearLayout(this) { Orientation = Orientation.Vertical, Clickable = true };
        card.SetGravity(GravityFlags.CenterHorizontal);
        card.Background = Rounded(header, border, 20, 3);
        card.ClipToOutline = true;

        var image = new ImageView(this);
        image.SetImageResource(mascot);
        image.SetScaleType(ImageView.ScaleType.FitCenter!);
        card.AddView(image, new LinearLayout.LayoutParams(Dp(120), Dp(120)) { TopMargin = Dp(8) });

        var lower = new LinearLayout(this) { Orientation = Orientation.Vertical };
        lower.SetBackgroundColor(bodyColor);
        lower.SetPadding(Dp(8), Dp(12), Dp(8), Dp(16));
        lower.AddView(Text(title, 26, Color.White, bold: true));
        lower.AddView(Text(sample, 20, Color.White, bold: true));
        card.AddView(lower, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

        card.Click += (_, _) => Toast.MakeText(this, $"{title} 화면은 곧 만들어요", ToastLength.Short)!.Show();
        return card;
    }

    TextView Badge(string text)
    {
        var t = Text(text, 14, AppTheme.BadgeText, bold: true);
        t.Background = Rounded(AppTheme.BadgeBack, AppTheme.BadgeBack, 999, 0);
        t.SetPadding(Dp(18), Dp(8), Dp(18), Dp(8));
        return t;
    }

    TextView Text(string text, float sp, Color color, bool bold = false)
    {
        var t = new TextView(this) { Text = text, TextSize = sp, Gravity = GravityFlags.Center };
        t.SetTextColor(color);
        if (bold) t.SetTypeface(null, Android.Graphics.TypefaceStyle.Bold);
        return t;
    }

    GradientDrawable Rounded(Color fill, Color stroke, int radiusDp, int strokeDp)
    {
        var d = new GradientDrawable();
        d.SetColor(fill);
        d.SetCornerRadius(Dp(radiusDp));
        if (strokeDp > 0) d.SetStroke(Dp(strokeDp), stroke);
        return d;
    }

    LinearLayout.LayoutParams Wrap(int top = 0)
    {
        var p = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(top) };
        p.Gravity = GravityFlags.CenterHorizontal;
        return p;
    }

    LinearLayout.LayoutParams CardParams(int top) =>
        new(Dp(300), ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(top), Gravity = GravityFlags.CenterHorizontal };

    int Dp(int dp) => (int)(dp * Resources!.DisplayMetrics!.Density + 0.5f);
}
