using System.Text.RegularExpressions;

namespace SelfStudy.Core.Hanja;

public enum HanjaQuizKind
{
    /// <summary>한자 보고 훈음 고르기 (水 → 물 수)</summary>
    HanjaToReading,
    /// <summary>훈음 보고 한자 고르기 (물 수 → 水)</summary>
    ReadingToHanja,
    /// <summary>한자 보고 소리(대표음) 고르기 (水 → 수)</summary>
    HanjaToSound,
    /// <summary>한자 보고 뜻(훈) 고르기 (水 → 물)</summary>
    HanjaToMeaning,
}

/// <summary>퀴즈 방식: 어떤 문제를 낼지</summary>
public enum HanjaQuizMode
{
    /// <summary>섞어서 (훈음 · 한자 · 소리)</summary>
    Mixed,
    /// <summary>한자를 보고 대표음 또는 뜻 고르기 (사지선다)</summary>
    HanjaToSoundOrMeaning,
    /// <summary>뜻과 대표음을 보고 한자 고르기 (사지선다)</summary>
    ReadingToHanja,
}

/// <summary>한자 퀴즈 문제 하나: 보기 중 AnswerText 가 정답</summary>
public sealed record HanjaQuizQuestion(HanjaQuizKind Kind, HanjaEntry Answer, IReadOnlyList<string> Choices)
{
    public string Prompt => Kind switch
    {
        HanjaQuizKind.HanjaToReading => "이 한자의 뜻과 소리는 무엇일까요?",
        HanjaQuizKind.ReadingToHanja => "이 뜻과 소리를 가진 한자는 무엇일까요?",
        HanjaQuizKind.HanjaToMeaning => "이 한자의 뜻은 무엇일까요?",
        _ => "이 한자의 대표음(소리)은 무엇일까요?",
    };

    /// <summary>크게 보여 줄 문제 글자: 한자 또는 훈음</summary>
    public string Clue => Kind == HanjaQuizKind.ReadingToHanja ? HanjaQuiz.ReadingText(Answer) : Answer.Char;

    /// <summary>문제 글자가 한자인지 (한자 글꼴로 크게)</summary>
    public bool ClueIsHanja => Kind != HanjaQuizKind.ReadingToHanja;

    /// <summary>보기가 한자인지</summary>
    public bool ChoicesAreHanja => Kind == HanjaQuizKind.ReadingToHanja;

    public string AnswerText => HanjaQuiz.ChoiceText(Kind, Answer);

    public bool IsCorrect(string choice) => choice == AnswerText;
}

public static class HanjaQuiz
{
    public const int ChoiceCount = 4;

    /// <summary>방식에 따라 낼 문제 종류 (이 가운데 무작위)</summary>
    public static HanjaQuizKind[] KindsOf(HanjaQuizMode mode) => mode switch
    {
        HanjaQuizMode.HanjaToSoundOrMeaning => [HanjaQuizKind.HanjaToSound, HanjaQuizKind.HanjaToMeaning],
        HanjaQuizMode.ReadingToHanja => [HanjaQuizKind.ReadingToHanja],
        _ => [HanjaQuizKind.HanjaToReading, HanjaQuizKind.ReadingToHanja, HanjaQuizKind.HanjaToSound],
    };

    /// <summary>방식 이름 (화면 제목 · 버튼)</summary>
    public static string ModeName(HanjaQuizMode mode) => mode switch
    {
        HanjaQuizMode.HanjaToSoundOrMeaning => "한자 → 뜻 · 음",
        HanjaQuizMode.ReadingToHanja => "뜻 · 음 → 한자",
        _ => "섞어서",
    };

    /// <summary>
    /// targets(보통 한 급수)에서 count 개를 골라 문제를 만듦. 종류는 방식 안에서 무작위.
    /// 오답 보기는 targets 에서 먼저, 모자라면 distractors(보통 사전 전체)에서. 보기 글자는 서로 다름
    /// </summary>
    public static List<HanjaQuizQuestion> Create(IReadOnlyList<HanjaEntry> targets, IReadOnlyList<HanjaEntry> distractors, int count, Random rng,
        HanjaQuizMode mode = HanjaQuizMode.Mixed)
    {
        var picked = targets.Where(Quizzable).DistinctBy(e => e.Char).ToList();
        picked.Shuffle(rng);
        var kinds = KindsOf(mode);

        var questions = new List<HanjaQuizQuestion>();
        foreach (var answer in picked.Take(count))
        {
            var kind = kinds[rng.Next(kinds.Length)];
            var choices = Choices(kind, answer, targets, distractors, rng);
            if (choices.Count < 2 && kind is HanjaQuizKind.HanjaToSound or HanjaQuizKind.HanjaToMeaning)
            {
                // 소리(뜻)가 다른 보기가 없으면 같은 방식의 다른 종류로, 그래도 없으면 훈음 문제로
                kind = kind == HanjaQuizKind.HanjaToSound ? HanjaQuizKind.HanjaToMeaning : HanjaQuizKind.HanjaToSound;
                choices = Choices(kind, answer, targets, distractors, rng);
                if (choices.Count < 2)
                {
                    kind = HanjaQuizKind.HanjaToReading;
                    choices = Choices(kind, answer, targets, distractors, rng);
                }
            }
            if (choices.Count < 2) continue;
            questions.Add(new HanjaQuizQuestion(kind, answer, choices));
        }
        return questions;
    }

    /// <summary>퀴즈에 낼 수 있는 한자: 글자 · 소리 · 훈음 · 뜻(훈)이 있음</summary>
    public static bool Quizzable(HanjaEntry e) => e.Char.Length > 0 && e.Sound.Length > 0 && MeaningText(e).Length > 0;

    static List<string> Choices(HanjaQuizKind kind, HanjaEntry answer, IReadOnlyList<HanjaEntry> targets, IReadOnlyList<HanjaEntry> distractors, Random rng)
    {
        string right = ChoiceText(kind, answer);
        var used = new HashSet<string> { right };
        var wrong = new List<string>();
        foreach (var source in new[] { targets, distractors })
        {
            var pool = source.Where(e => e.Char != answer.Char && Quizzable(e)).ToList();
            pool.Shuffle(rng);
            foreach (var e in pool)
            {
                if (wrong.Count >= ChoiceCount - 1) break;
                // 한자 고르기: 훈음이 같은 한자는 오답으로 쓰지 않음
                if (kind == HanjaQuizKind.ReadingToHanja && ReadingText(e) == ReadingText(answer)) continue;
                string text = ChoiceText(kind, e);
                if (used.Add(text)) wrong.Add(text);
            }
        }
        var choices = wrong.Append(right).ToList();
        choices.Shuffle(rng);
        return choices;
    }

    public static string ChoiceText(HanjaQuizKind kind, HanjaEntry e) => kind switch
    {
        HanjaQuizKind.HanjaToReading => ReadingText(e),
        HanjaQuizKind.ReadingToHanja => e.Char,
        HanjaQuizKind.HanjaToMeaning => MeaningText(e),
        _ => e.Sound,
    };

    /// <summary>뜻(훈)만: 훈음에서 끝의 소리 한 마디를 뺌 (물 수 → 물, 윗 상 → 윗). 소리만 있으면 빈 문자열</summary>
    public static string MeaningText(HanjaEntry e)
    {
        string reading = ReadingText(e);
        int space = reading.LastIndexOf(' ');
        return space > 0 ? reading[..space].Trim() : "";
    }

    /// <summary>보여 줄 훈음: 첫 대표훈음에서 음표(: · (:))와 [ ] 풀이를 빼고 띄어쓰기 정리 (예: "윗  상:" → "윗 상")</summary>
    public static string ReadingText(HanjaEntry e)
    {
        string first = e.Readings.Count > 0 ? e.Readings[0] : "";
        return Spaces.Replace(Marks.Replace(first, ""), " ").Trim();
    }

    static readonly Regex Marks = new(@"\(:\)|:|\[[^\]]*\]", RegexOptions.Compiled);
    static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);
}
