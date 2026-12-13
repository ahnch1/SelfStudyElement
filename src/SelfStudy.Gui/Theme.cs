using System.Drawing.Text;
using SelfStudy.Core.Hint;

namespace SelfStudy.Gui;

/// <summary>버튼 한 종류의 색: 바탕 · 테두리(아래 입체 그림자) · 글자</summary>
public sealed record ButtonStyle(Color Back, Color Border, Color Text);

/// <summary>시작 화면 과목 카드 색 + 마스코트</summary>
public sealed record SubjectStyle(Color Header, Color Body, Color Border, string Mascot);

/// <summary>
/// 공용 색 · 글꼴: '동물 친구들 튜터' 테마 (doc/UI/README_v2.md, theme.json 에서 읽음).
/// 글자와 버튼은 크게, 화면은 단순하게 (기획서 1. 설계 원칙)
/// </summary>
public static class Theme
{
    static Color C(string path, string fallback) => ThemeSpec.Color("colors." + path, ColorTranslator.FromHtml(fallback));
    static ButtonStyle B(string path, string back, string border, string text = "#FFFFFF") =>
        new(C(path + ".background", back), C(path + ".border", border), C(path + ".text", text));

    public static readonly Color Background = C("background.main", "#FDF5E2");
    public static readonly Color BottomBanner = C("background.bottom_banner", "#FFEDC9");
    public static readonly Color Card = C("background.card_surface", "#FFFFFF");
    public static readonly Color CalendarSurface = C("background.calendar_surface", "#FEFEFE");
    public static readonly Color Text = C("text.primary", "#5C4332");
    public static readonly Color SubText = C("text.secondary", "#7A6252");
    public static readonly Color Sunday = C("text.calendar_sunday", "#E05A5A");
    public static readonly Color Saturday = C("text.calendar_saturday", "#4A89DC");
    public static readonly Color Weekday = C("text.calendar_weekday", "#3D312A");
    public static readonly Color Line = C("math_solve_screen.tutor_area.speech_bubble_border", "#E3C9A8");

    public static readonly Color Blue = C("math_solve_screen.top_bar.progress_dot_active", "#4A90D9");
    public static readonly Color Orange = C("math_intro_screen.btn_start.background", "#F59342");
    public static readonly Color Green = C("math_intro_screen.btn_continue.background", "#73BE77");
    public static readonly Color Purple = C("math_intro_screen.btn_today.background", "#A88AD8");
    public static readonly Color Gray = Color.FromArgb(150, 150, 150);
    public static readonly Color Highlight = Color.FromArgb(255, 241, 168);
    public static readonly Color HanjaColor = Color.FromArgb(150, 60, 40);

    // 과목 카드 · 배지
    public static readonly SubjectStyle KoreanCard = new(C("home_screen.korean_card.header", "#DBEFFA"), C("home_screen.korean_card.body", "#9CD1F1"), C("home_screen.korean_card.border", "#6BAED6"), Assets.MascotPuppy);
    public static readonly SubjectStyle MathCard = new(C("home_screen.math_card.header", "#FEE8D0"), C("home_screen.math_card.body", "#F7B267"), C("home_screen.math_card.border", "#E89242"), Assets.MascotRabbit);
    public static readonly SubjectStyle HanjaCard = new(C("home_screen.hanja_card.header", "#EDE2FA"), C("home_screen.hanja_card.body", "#B899DE"), C("home_screen.hanja_card.border", "#936EB3"), Assets.MascotOwl);
    /// <summary>사전 카드 (테마에 없으면 민트색)</summary>
    public static readonly SubjectStyle DictionaryCard = new(C("home_screen.dictionary_card.header", "#DDF3E4"), C("home_screen.dictionary_card.body", "#8FD0A6"), C("home_screen.dictionary_card.border", "#5FAE7E"), Assets.MascotDictionary);
    public static readonly Color StatusBadgeBack = C("home_screen.status_badge.background", "#EDE2FA");
    public static readonly Color StatusBadgeText = C("home_screen.status_badge.text", "#6B4FA2");
    public static readonly Color SummaryPillBack = C("math_intro_screen.summary_pill.background", "#DCEEFB");
    public static readonly Color SummaryPillText = C("math_intro_screen.summary_pill.text", "#2D5F8B");
    public static readonly Color FooterText = C("math_intro_screen.btn_start.border", "#D97524");

    // 버튼
    public static readonly ButtonStyle BackButton = B("math_intro_screen.back_button", "#F6E7CB", "#DEC59E", "#5C4332");
    public static readonly ButtonStyle StartButton = B("math_intro_screen.btn_start", "#F59342", "#D97524");
    public static readonly ButtonStyle ContinueButton = B("math_intro_screen.btn_continue", "#73BE77", "#529B56");
    public static readonly ButtonStyle SettingsButton = B("math_intro_screen.btn_settings", "#6FB7E8", "#539ED1");
    public static readonly ButtonStyle TodayButton = B("math_intro_screen.btn_today", "#A88AD8", "#8E6EC2");
    public static readonly ButtonStyle WrongNoteButton = B("math_intro_screen.btn_wrong_note", "#A478C9", "#8A5EB0");
    public static readonly ButtonStyle QuitButton = new(C("math_solve_screen.top_bar.btn_quit_bg", "#F2B6A0"), C("math_solve_screen.top_bar.btn_quit_border", "#DE9B84"), C("math_solve_screen.top_bar.btn_quit_text", "#5C4332"));
    public static readonly ButtonStyle PrevButton = new(C("math_solve_screen.top_bar.btn_prev_bg", "#9BB6E8"), C("math_solve_screen.top_bar.btn_prev_border", "#7E9CD4"), Color.White);
    public static readonly ButtonStyle NextButton = new(C("math_solve_screen.top_bar.btn_next_bg", "#86C2EB"), C("math_solve_screen.top_bar.btn_next_border", "#68A9D6"), Color.White);
    public static readonly ButtonStyle KeyNumber = new(C("math_solve_screen.keypad.number_bg", "#85C0E8"), C("math_solve_screen.keypad.number_border", "#63A3CF"), Color.White);
    public static readonly ButtonStyle KeyBack = new(C("math_solve_screen.keypad.backspace_bg", "#DEC7A8"), C("math_solve_screen.keypad.backspace_border", "#C4AA88"), Color.White);
    public static readonly ButtonStyle KeyConfirm = new(C("math_solve_screen.keypad.confirm_bg", "#8CC98E"), C("math_solve_screen.keypad.confirm_border", "#68A86A"), Color.White);
    public static readonly ButtonStyle HintButton = new(C("math_solve_screen.tutor_area.hint_button_bg", "#B898DC"), C("math_solve_screen.tutor_area.hint_button_border", "#9D7BC4"), C("math_solve_screen.tutor_area.hint_button_text", "#FFFFFF"));

    // 수학 풀이 화면
    public static readonly Color DotActive = Blue;
    public static readonly Color DotDone = C("math_solve_screen.top_bar.progress_dot_done", "#73BE77");
    public static readonly Color DotPending = C("math_solve_screen.top_bar.progress_dot_pending_border", "#CBB6D9");
    public static readonly Color ProblemBorder = C("math_solve_screen.problem_card.border", "#F2BFA8");
    public static readonly Color CarryBorder = C("math_solve_screen.problem_card.carry_box_border", "#BDBDBD");
    public static readonly Color AnswerBorder = C("math_solve_screen.problem_card.answer_box_border", "#CFCFCF");
    public static readonly Color AnswerActiveBack = C("math_solve_screen.problem_card.answer_box_active_bg", "#E6F4FF");
    public static readonly Color AnswerActiveBorder = C("math_solve_screen.problem_card.answer_box_active_border", "#5CA9E6");
    public static readonly Color BubbleBack = C("math_solve_screen.tutor_area.speech_bubble_bg", "#FFFFFF");
    public static readonly Color BubbleText = C("math_solve_screen.tutor_area.speech_bubble_text", "#5C4332");

    /// <summary>
    /// 바탕색으로 버튼 모양 고르기: 테마 버튼 색이면 그 모양, 회색(돌아가기 · 그만하기 류)은 베이지 버튼,
    /// 그 밖에는 조금 진한 테두리 + 흰 글자
    /// </summary>
    public static ButtonStyle StyleFor(Color back)
    {
        if (back == Gray) return BackButton;
        foreach (var s in new[] { StartButton, ContinueButton, SettingsButton, TodayButton, WrongNoteButton })
            if (s.Back == back) return s;
        if (back == Blue) return new(back, ControlPaint.Dark(back, 0.1f), Color.White);
        return new(back, ControlPaint.Dark(back, 0.12f), Color.White);
    }

    /// <summary>구슬 색: 첫 번째 수=파랑, 두 번째 수=주황, 새로 생긴 묶음=초록</summary>
    public static Color BeadColor(BeadRole role) => role switch
    {
        BeadRole.First => Blue,
        BeadRole.Second => Orange,
        _ => Green,
    };

    static string? uiFontName;

    /// <summary>화면 글꼴: 테마 추천 글꼴 (주아 · 나눔스퀘어라운드 …) 중 설치된 것 → 맑은 고딕</summary>
    public static string UiFontName => uiFontName ??= PickInstalled([.. ThemeSpec.RecommendedFonts(), "NanumSquareRound", "BM JUA_TTF", "Jua"]) ?? "Malgun Gothic";

    static string? hanjaFontName;

    /// <summary>한자 글꼴: Noto Serif KR → 바탕 → 기본 글꼴 (설치된 것 중 첫 번째)</summary>
    public static string HanjaFontName => hanjaFontName ??= PickInstalled("Noto Serif KR", "Noto Serif CJK KR", "Batang", "바탕") ?? UiFontName;

    static string? PickInstalled(params string[] names)
    {
        using var fonts = new InstalledFontCollection();
        var installed = fonts.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return names.FirstOrDefault(installed.Contains);
    }

    static readonly Dictionary<(float, bool), Font> Cache = [];

    /// <summary>화면 글꼴 (포인트 단위, 같은 크기는 공유하므로 Dispose 하지 말 것)</summary>
    public static Font Font(float size, bool bold = false)
    {
        if (!Cache.TryGetValue((size, bold), out var f))
            Cache[(size, bold)] = f = new Font(UiFontName, size, bold ? FontStyle.Bold : FontStyle.Regular);
        return f;
    }

    public static Font Body => Font(13f);

    /// <summary>그림 그리기용 픽셀 단위 글꼴 (호출한 쪽에서 Dispose)</summary>
    public static Font PixelFont(float px, bool bold = false, string? family = null) =>
        new(family ?? UiFontName, Math.Max(1f, px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

    public static Color Lighten(Color c, float amount) => Color.FromArgb(c.A,
        (int)(c.R + (255 - c.R) * amount), (int)(c.G + (255 - c.G) * amount), (int)(c.B + (255 - c.B) * amount));
}
