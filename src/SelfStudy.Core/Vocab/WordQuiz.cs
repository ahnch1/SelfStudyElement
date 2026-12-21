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
    /// <summary>낱말 보고 뜻 고르기</summary>
    WordToMeaning,
}

/// <summary>낱말 퀴즈 방식</summary>
public enum WordQuizMode
{
    /// <summary>섞어서: 낱말 → 뜻 · 뜻 → 낱말 · 한자 → 낱말 가운데 무작위</summary>
    Mixed,
    /// <summary>낱말을 보고 뜻 고르기</summary>
    WordToMeaning,
    /// <summary>뜻을 보고 낱말 고르기</summary>
    MeaningToWord,
}

/// <summary>퀴즈 문제 하나: 보기 중 AnswerText 가 정답 (낱말 → 뜻 은 뜻, 나머지는 낱말)</summary>
public sealed record QuizQuestion(QuizKind Kind, WordEntry Answer, IReadOnlyList<string> Choices)
{
    public string Prompt => Kind switch
    {
        QuizKind.MeaningToWord => "이 뜻을 가진 낱말은 무엇일까요?",
        QuizKind.HanjaToWord => "이 한자어는 어떻게 읽을까요?",
        QuizKind.WordToMeaning => "이 낱말의 뜻은 무엇일까요?",
        _ => "초성을 보고 알맞은 낱말을 골라요",
    };

    /// <summary>크게 보여 줄 문제 글자: 뜻 · 한자 · 초성</summary>
    public string Clue => Kind switch
    {
        QuizKind.MeaningToWord => Answer.QuizMeaning ?? Answer.Meaning,
        QuizKind.HanjaToWord => Answer.Hanja ?? "",
        QuizKind.WordToMeaning => Answer.Word,
        _ => Korean.Initials(Answer.Word),
    };

    /// <summary>보기가 뜻 문장인지 (작은 글자로 여러 줄)</summary>
    public bool ChoicesAreMeanings => Kind == QuizKind.WordToMeaning;

    public string AnswerText => Kind == QuizKind.WordToMeaning ? Answer.QuizMeaning ?? Answer.Meaning : Answer.Word;

    /// <summary>초성 퀴즈의 도움말 (뜻이 있으면)</summary>
    public string? Hint => Kind == QuizKind.InitialsToWord && Answer.QuizMeaning is { } m ? $"뜻: {m}" : null;

    public bool IsCorrect(string choice) => choice == AnswerText;
}

public static class WordQuiz
{
    public const int ChoiceCount = 4;

    /// <summary>방식 이름 (화면 제목)</summary>
    public static string ModeName(WordQuizMode mode) => mode switch
    {
        WordQuizMode.WordToMeaning => "낱말 → 뜻",
        WordQuizMode.MeaningToWord => "뜻 → 낱말",
        _ => "섞어서",
    };

    /// <summary>방식에 낼 수 있는 낱말: 낱말 ↔ 뜻 은 퀴즈용 뜻이 있어야, 섞어서는 뜻이나 한자가 있으면</summary>
    public static bool Quizzable(WordEntry w, WordQuizMode mode) => mode == WordQuizMode.Mixed ? w.Quizzable : w.QuizMeaning is not null;

    /// <summary>
    /// targets 에서 count 개를 골라 문제를 만듦. 오답 보기는 distractors(보통 단어장 전체)에서.
    /// 섞어서: 뜻이 있으면 낱말 → 뜻 · 뜻 → 낱말 (한자가 있으면 한자 → 낱말도) 가운데 무작위, 뜻이 없으면 한자 문제.
    /// 다른 뜻 보기가 모자라면 뜻 → 낱말 로
    /// </summary>
    public static List<QuizQuestion> Create(IReadOnlyList<WordEntry> targets, IReadOnlyList<WordEntry> distractors, int count, Random rng,
        WordQuizMode mode = WordQuizMode.Mixed)
    {
        var picked = targets.Where(w => Quizzable(w, mode)).DistinctBy(w => w.Word).ToList();
        picked.Shuffle(rng);
        var all = distractors.Concat(targets).ToList();
        var words = all.Select(w => w.Word).Distinct().ToList();
        var meanings = all.Where(w => w.QuizMeaning is not null).DistinctBy(w => w.Word).Select(w => (w.Word, Meaning: w.QuizMeaning!)).ToList();

        var questions = new List<QuizQuestion>();
        foreach (var answer in picked.Take(count))
        {
            var kind = KindFor(answer, mode, rng);
            if (kind == QuizKind.WordToMeaning)
            {
                string right = answer.QuizMeaning!;
                var wrong = meanings.Where(m => m.Word != answer.Word && m.Meaning != right).Select(m => m.Meaning).Distinct().ToList();
                if (wrong.Count > 0)
                {
                    wrong.Shuffle(rng);
                    questions.Add(new QuizQuestion(kind, answer, Mix(wrong, right, rng)));
                    continue;
                }
                kind = QuizKind.MeaningToWord;
            }
            var others = words.Where(w => w != answer.Word).ToList();
            others.Shuffle(rng);
            questions.Add(new QuizQuestion(kind, answer, Mix(others, answer.Word, rng)));
        }
        return questions;
    }

    static QuizKind KindFor(WordEntry w, WordQuizMode mode, Random rng)
    {
        if (mode == WordQuizMode.WordToMeaning) return QuizKind.WordToMeaning;
        if (mode == WordQuizMode.MeaningToWord) return QuizKind.MeaningToWord;
        if (w.QuizMeaning is null) return QuizKind.HanjaToWord;
        QuizKind[] kinds = w.HasHanja ? [QuizKind.WordToMeaning, QuizKind.MeaningToWord, QuizKind.HanjaToWord] : [QuizKind.WordToMeaning, QuizKind.MeaningToWord];
        return kinds[rng.Next(kinds.Length)];
    }

    /// <summary>오답 (섞어 둔 것) 앞에서 3개 + 정답, 다시 섞음</summary>
    static List<string> Mix(List<string> wrong, string right, Random rng)
    {
        var choices = wrong.Take(ChoiceCount - 1).Append(right).ToList();
        choices.Shuffle(rng);
        return choices;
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
