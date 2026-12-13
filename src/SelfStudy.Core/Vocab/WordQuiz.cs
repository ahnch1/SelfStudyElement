using SelfStudy.Core.Text;

namespace SelfStudy.Core.Vocab;

public enum QuizKind
{
    /// <summary>뜻 보고 낱말 고르기</summary>
    MeaningToWord,
    /// <summary>한자 보고 읽는 소리(낱말) 고르기</summary>
    HanjaToWord,
    /// <summary>초성 보고 낱말 고르기 (예: ㅎㄱ → 학교)</summary>
    InitialsToWord,
}

/// <summary>퀴즈 문제 하나: 보기 중 Answer.Word 가 정답</summary>
public sealed record QuizQuestion(QuizKind Kind, WordEntry Answer, IReadOnlyList<string> Choices)
{
    public string Prompt => Kind switch
    {
        QuizKind.MeaningToWord => "이 뜻을 가진 낱말은 무엇일까요?",
        QuizKind.HanjaToWord => "이 한자어는 어떻게 읽을까요?",
        _ => "초성을 보고 알맞은 낱말을 골라요",
    };

    /// <summary>크게 보여 줄 문제 글자: 뜻 · 한자 · 초성</summary>
    public string Clue => Kind switch
    {
        QuizKind.MeaningToWord => Answer.QuizMeaning ?? Answer.Meaning,
        QuizKind.HanjaToWord => Answer.Hanja ?? "",
        _ => Korean.Initials(Answer.Word),
    };

    /// <summary>초성 퀴즈의 도움말 (뜻이 있으면)</summary>
    public string? Hint => Kind == QuizKind.InitialsToWord && Answer.QuizMeaning is { } m ? $"뜻: {m}" : null;

    public bool IsCorrect(string choice) => choice == Answer.Word;
}

public static class WordQuiz
{
    public const int ChoiceCount = 4;

    /// <summary>
    /// targets 중 뜻이나 한자가 있는 낱말에서 count 개를 골라 문제를 만듦. 오답 보기는 distractors(보통 단어장 전체)에서.
    /// 뜻과 한자가 다 있으면 절반쯤 한자 문제로, 한자만 있으면 한자 문제로
    /// </summary>
    public static List<QuizQuestion> Create(IReadOnlyList<WordEntry> targets, IReadOnlyList<WordEntry> distractors, int count, Random rng)
    {
        var picked = targets.Where(w => w.Quizzable).DistinctBy(w => w.Word).ToList();
        picked.Shuffle(rng);
        var others = distractors.Select(w => w.Word).Concat(targets.Select(w => w.Word)).Distinct().ToList();

        var questions = new List<QuizQuestion>();
        foreach (var answer in picked.Take(count))
        {
            var wrong = others.Where(w => w != answer.Word).ToList();
            wrong.Shuffle(rng);
            var choices = wrong.Take(ChoiceCount - 1).Append(answer.Word).ToList();
            choices.Shuffle(rng);
            var kind = answer.QuizMeaning is null || (answer.HasHanja && rng.Coin()) ? QuizKind.HanjaToWord : QuizKind.MeaningToWord;
            questions.Add(new QuizQuestion(kind, answer, choices));
        }
        return questions;
    }

    /// <summary>초성 퀴즈에 낼 수 있는 낱말: 한글 음절(과 띄어쓰기)만, 2~5 글자</summary>
    public static bool InitialsQuizzable(WordEntry w)
    {
        int n = w.Word.Count(Korean.IsSyllable);
        return n is >= 2 and <= 5 && w.Word.All(c => Korean.IsSyllable(c) || c == ' ');
    }

    /// <summary>
    /// 초성 퀴즈: targets 에서 count 개. 오답 보기는 글자 수가 같고 초성은 다른 낱말
    /// (첫 초성이 같은 낱말을 먼저 → 초성을 끝까지 읽어야 맞힘). 모자라면 글자 수가 다른 낱말로 채움
    /// </summary>
    public static List<QuizQuestion> CreateInitials(IReadOnlyList<WordEntry> targets, IReadOnlyList<WordEntry> distractors, int count, Random rng)
    {
        var picked = targets.Where(InitialsQuizzable).DistinctBy(w => w.Word).ToList();
        picked.Shuffle(rng);
        var pool = distractors.Concat(targets).Where(InitialsQuizzable).Select(w => w.Word).Distinct().ToList();
        var questions = new List<QuizQuestion>();
        foreach (var answer in picked.Take(count))
        {
            string initials = Key(answer.Word);
            int length = initials.Length;
            var others = pool.Where(w => Key(w) != initials).ToList();
            others.Shuffle(rng);
            var wrong = others
                .OrderBy(w => Key(w).Length == length ? 0 : 1)
                .ThenBy(w => Key(w)[0] == initials[0] ? 0 : 1)
                .Take(ChoiceCount - 1);
            var choices = wrong.Append(answer.Word).ToList();
            choices.Shuffle(rng);
            questions.Add(new QuizQuestion(QuizKind.InitialsToWord, answer, choices));
        }
        return questions;
    }

    /// <summary>띄어쓰기를 뺀 초성</summary>
    static string Key(string word) => Korean.Initials(word).Replace(" ", "");
}
