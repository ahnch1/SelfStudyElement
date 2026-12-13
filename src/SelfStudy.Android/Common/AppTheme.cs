using System.Text.Json;
using Android.Content;
using Android.Graphics;
using SelfStudy.Core.Hint;
using Color = Android.Graphics.Color;

namespace SelfStudy.Droid;

/// <summary>버튼 한 종류의 색: 바탕 · 테두리(아래 입체 그림자) · 글자</summary>
public sealed record ButtonStyle(Color Back, Color Border, Color Text);

/// <summary>시작 화면 과목 카드 색 + 마스코트</summary>
public sealed record SubjectStyle(Color Header, Color Body, Color Border, string Mascot);

/// <summary>
/// '동물 친구들 튜터' 테마 색 (assets/ui/theme.json, Windows Gui 의 Theme 와 같은 파일 · 같은 이름).
/// 앱 시작 때 Load 로 읽고, 없으면 기본값
/// </summary>
public static class AppTheme
{
    static JsonElement? root;

    public static void Load(Context context)
    {
        if (root is not null) return;
        try
        {
            using var stream = context.Assets!.Open("theme.json");
            using var doc = JsonDocument.Parse(stream);
            root = doc.RootElement.Clone();
        }
        catch (Exception ex) when (ex is IOException or Java.IO.IOException or JsonException) { root = default(JsonElement); }
        Init();
    }

    static Color C(string path, string fallback)
    {
        if (root is { ValueKind: JsonValueKind.Object } e)
        {
            bool found = true;
            foreach (var part in ("colors." + path).Split('.'))
            {
                if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(part, out e)) { found = false; break; }
            }
            if (found && e.ValueKind == JsonValueKind.String)
            {
                try { return Color.ParseColor(e.GetString()!); }
                catch (Java.Lang.IllegalArgumentException) { }
            }
        }
        return Color.ParseColor(fallback);
    }

    static ButtonStyle B(string path, string back, string border, string text = "#FFFFFF") =>
        new(C(path + ".background", back), C(path + ".border", border), C(path + ".text", text));

    public static Color Background, BottomBanner, Card, CalendarSurface, Text, SubText, Sunday, Saturday, Weekday, Line;
    public static Color Blue, Orange, Green, Purple, Red;
    public static readonly Color Gray = Color.Rgb(150, 150, 150);
    public static readonly Color Highlight = Color.Rgb(255, 241, 168);
    public static readonly Color HanjaColor = Color.Rgb(150, 60, 40);
    public static SubjectStyle KoreanCard = null!, MathCard = null!, HanjaCard = null!, DictionaryCard = null!;
    public static Color StatusBadgeBack, StatusBadgeText, SummaryPillBack, SummaryPillText, FooterText;
    public static ButtonStyle BackButton = null!, StartButton = null!, ContinueButton = null!, SettingsButton = null!, TodayButton = null!,
        WrongNoteButton = null!, QuitButton = null!, PrevButton = null!, NextButton = null!, KeyNumber = null!, KeyBack = null!,
        KeyConfirm = null!, HintButton = null!, BlueButton = null!, PurpleButton = null!;
    public static Color DotActive, DotDone, DotPending, ProblemBorder, CarryBorder, AnswerBorder, AnswerActiveBack, AnswerActiveBorder, BubbleBack, BubbleText;

    static void Init()
    {
        Background = C("background.main", "#FDF5E2");
        BottomBanner = C("background.bottom_banner", "#FFEDC9");
        Card = C("background.card_surface", "#FFFFFF");
        CalendarSurface = C("background.calendar_surface", "#FEFEFE");
        Text = C("text.primary", "#5C4332");
        SubText = C("text.secondary", "#7A6252");
        Sunday = C("text.calendar_sunday", "#E05A5A");
        Saturday = C("text.calendar_saturday", "#4A89DC");
        Weekday = C("text.calendar_weekday", "#3D312A");
        Line = C("math_solve_screen.tutor_area.speech_bubble_border", "#E3C9A8");
        Blue = C("math_solve_screen.top_bar.progress_dot_active", "#4A90D9");
        Orange = C("math_intro_screen.btn_start.background", "#F59342");
        Green = C("math_intro_screen.btn_continue.background", "#73BE77");
        Purple = C("math_intro_screen.btn_today.background", "#A88AD8");
        Red = Color.ParseColor("#E05A5A");

        KoreanCard = new(C("home_screen.korean_card.header", "#DBEFFA"), C("home_screen.korean_card.body", "#9CD1F1"), C("home_screen.korean_card.border", "#6BAED6"), Assets.MascotPuppy);
        MathCard = new(C("home_screen.math_card.header", "#FEE8D0"), C("home_screen.math_card.body", "#F7B267"), C("home_screen.math_card.border", "#E89242"), Assets.MascotRabbit);
        HanjaCard = new(C("home_screen.hanja_card.header", "#EDE2FA"), C("home_screen.hanja_card.body", "#B899DE"), C("home_screen.hanja_card.border", "#936EB3"), Assets.MascotOwl);
        DictionaryCard = new(C("home_screen.dictionary_card.header", "#DDF3E4"), C("home_screen.dictionary_card.body", "#8FD0A6"), C("home_screen.dictionary_card.border", "#5FAE7E"), Assets.MascotDictionary);
        StatusBadgeBack = C("home_screen.status_badge.background", "#EDE2FA");
        StatusBadgeText = C("home_screen.status_badge.text", "#6B4FA2");
        SummaryPillBack = C("math_intro_screen.summary_pill.background", "#DCEEFB");
        SummaryPillText = C("math_intro_screen.summary_pill.text", "#2D5F8B");
        FooterText = C("math_intro_screen.btn_start.border", "#D97524");

        BackButton = B("math_intro_screen.back_button", "#F6E7CB", "#DEC59E", "#5C4332");
        StartButton = B("math_intro_screen.btn_start", "#F59342", "#D97524");
        ContinueButton = B("math_intro_screen.btn_continue", "#73BE77", "#529B56");
        SettingsButton = B("math_intro_screen.btn_settings", "#6FB7E8", "#539ED1");
        TodayButton = B("math_intro_screen.btn_today", "#A88AD8", "#8E6EC2");
        WrongNoteButton = B("math_intro_screen.btn_wrong_note", "#A478C9", "#8A5EB0");
        QuitButton = new(C("math_solve_screen.top_bar.btn_quit_bg", "#F2B6A0"), C("math_solve_screen.top_bar.btn_quit_border", "#DE9B84"), C("math_solve_screen.top_bar.btn_quit_text", "#5C4332"));
        PrevButton = new(C("math_solve_screen.top_bar.btn_prev_bg", "#9BB6E8"), C("math_solve_screen.top_bar.btn_prev_border", "#7E9CD4"), Color.White);
        NextButton = new(C("math_solve_screen.top_bar.btn_next_bg", "#86C2EB"), C("math_solve_screen.top_bar.btn_next_border", "#68A9D6"), Color.White);
        KeyNumber = new(C("math_solve_screen.keypad.number_bg", "#85C0E8"), C("math_solve_screen.keypad.number_border", "#63A3CF"), Color.White);
        KeyBack = new(C("math_solve_screen.keypad.backspace_bg", "#DEC7A8"), C("math_solve_screen.keypad.backspace_border", "#C4AA88"), Color.White);
        KeyConfirm = new(C("math_solve_screen.keypad.confirm_bg", "#8CC98E"), C("math_solve_screen.keypad.confirm_border", "#68A86A"), Color.White);
        HintButton = new(C("math_solve_screen.tutor_area.hint_button_bg", "#B898DC"), C("math_solve_screen.tutor_area.hint_button_border", "#9D7BC4"), C("math_solve_screen.tutor_area.hint_button_text", "#FFFFFF"));
        BlueButton = new(Blue, Darken(Blue, 0.1f), Color.White);
        PurpleButton = new(Purple, Darken(Purple, 0.12f), Color.White);

        DotActive = Blue;
        DotDone = C("math_solve_screen.top_bar.progress_dot_done", "#73BE77");
        DotPending = C("math_solve_screen.top_bar.progress_dot_pending_border", "#CBB6D9");
        ProblemBorder = C("math_solve_screen.problem_card.border", "#F2BFA8");
        CarryBorder = C("math_solve_screen.problem_card.carry_box_border", "#BDBDBD");
        AnswerBorder = C("math_solve_screen.problem_card.answer_box_border", "#CFCFCF");
        AnswerActiveBack = C("math_solve_screen.problem_card.answer_box_active_bg", "#E6F4FF");
        AnswerActiveBorder = C("math_solve_screen.problem_card.answer_box_active_border", "#5CA9E6");
        BubbleBack = C("math_solve_screen.tutor_area.speech_bubble_bg", "#FFFFFF");
        BubbleText = C("math_solve_screen.tutor_area.speech_bubble_text", "#5C4332");
    }

    /// <summary>구슬 색: 첫 번째 수=파랑, 두 번째 수=주황, 새로 생긴 묶음=초록</summary>
    public static Color BeadColor(BeadRole role) => role switch
    {
        BeadRole.First => Blue,
        BeadRole.Second => Orange,
        _ => Green,
    };

    public static Color Lighten(Color c, float t) =>
        Color.Argb(c.A, (int)(c.R + (255 - c.R) * t), (int)(c.G + (255 - c.G) * t), (int)(c.B + (255 - c.B) * t));

    public static Color Darken(Color c, float t) => Color.Argb(c.A, (int)(c.R * (1 - t)), (int)(c.G * (1 - t)), (int)(c.B * (1 - t)));

    public static Color Blend(Color a, Color b, float t) =>
        Color.Argb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    public static Color WithAlpha(Color c, int alpha) => Color.Argb(alpha, c.R, c.G, c.B);

    /// <summary>화면 글꼴 (기본 = 기기 한글 글꼴), 한자 = 명조 (Noto Serif CJK)</summary>
    public static Typeface Ui(bool bold = false) => Typeface.Create(Typeface.Default, bold ? TypefaceStyle.Bold : TypefaceStyle.Normal)!;

    public static Typeface Hanja(bool bold = false) => Typeface.Create(Typeface.Serif, bold ? TypefaceStyle.Bold : TypefaceStyle.Normal)!;
}
