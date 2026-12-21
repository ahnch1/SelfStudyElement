namespace SelfStudy.Core.Classics;

public enum IdiomQuizKind
{
    /// <summary>한자와 한글(一石二鳥 일석이조)을 보고 뜻 고르기</summary>
    HanjaReadingToMeaning,
    /// <summary>한자(一石二鳥)만 보고 뜻 고르기</summary>
    HanjaToMeaning,
    /// <summary>뜻을 보고 사자성어 고르기 (보기 = 한글 + 한자)</summary>
    MeaningToIdiom,
}

/// <summary>사자성어 퀴즈 방식: 세 종류 하나씩, 또는 섞어서</summary>
public enum IdiomQuizMode { HanjaReadingToMeaning, HanjaToMeaning, MeaningToIdiom, Mixed }

/// <summary>사자성어 퀴즈 문제 하나: 보기 중 AnswerText 가 정답</summary>
public sealed record IdiomQuizQuestion(IdiomQuizKind Kind, PhraseEntry Answer, IReadOnlyList<string> Choices)
{
    public string Prompt => Kind switch
    {
        IdiomQuizKind.MeaningToIdiom => "이 뜻을 가진 사자성어는 무엇일까요?",
        _ => "이 사자성어의 뜻은 무엇일까요?",
    };

    /// <summary>문제로 보여 줄 한자 (뜻 → 사자성어 문제는 없음)</summary>
    public string? ClueHanja => Kind == IdiomQuizKind.MeaningToIdiom ? null : Answer.Hanja;

    /// <summary>한자 아래 보여 줄 한글 (한자 + 한글 문제만)</summary>
    public string? ClueReading => Kind == IdiomQuizKind.HanjaReadingToMeaning ? Answer.Reading : null;

    /// <summary>문제로 보여 줄 뜻 (뜻 → 사자성어 문제만)</summary>
    public string? ClueMeaning => Kind == IdiomQuizKind.MeaningToIdiom ? Answer.Meaning : null;

    /// <summary>보기가 사자성어인지 (아니면 뜻 문장)</summary>
    public bool ChoicesAreIdioms => Kind == IdiomQuizKind.MeaningToIdiom;

    public string AnswerText => IdiomQuiz.ChoiceText(Kind, Answer);

    public bool IsCorrect(string choice) => choice == AnswerText;
}

public static class IdiomQuiz
{
    public const int ChoiceCount = 4;
    public const int QuestionCount = 10;

    /// <summary>방식 고르기 창의 차례 (한자 · 한글 → 뜻, 한자 → 뜻, 뜻 → 사자성어, 섞어서)</summary>
    public static IReadOnlyList<IdiomQuizMode> Modes { get; } =
        [IdiomQuizMode.HanjaReadingToMeaning, IdiomQuizMode.HanjaToMeaning, IdiomQuizMode.MeaningToIdiom, IdiomQuizMode.Mixed];

    public static string ModeName(IdiomQuizMode mode) => mode switch
    {
        IdiomQuizMode.HanjaReadingToMeaning => "한자 · 한글 → 뜻",
        IdiomQuizMode.HanjaToMeaning => "한자 → 뜻",
        IdiomQuizMode.MeaningToIdiom => "뜻 → 사자성어",
        _ => "섞어서",
    };

    /// <summary>보기 글자: 뜻 문장, 또는 사자성어 "일석이조\n一石二鳥"</summary>
    public static string ChoiceText(IdiomQuizKind kind, PhraseEntry e) =>
        kind == IdiomQuizKind.MeaningToIdiom ? $"{e.Reading}\n{e.Hanja}" : e.Meaning;

    /// <summary>
    /// 사자성어 count 개로 문제를 만듦 (섞어서면 문제마다 종류 무작위). 오답 보기는 같은 주제 먼저, 모자라면 다른 주제.
    /// 보기 글자는 서로 다름
    /// </summary>
    public static List<IdiomQuizQuestion> Create(IReadOnlyList<PhraseEntry> idioms, int count, Random rng, IdiomQuizMode mode)
    {
        var pool = idioms.Where(e => e.Hanja.Length > 0 && e.Reading.Length > 0 && e.Meaning.Length > 0).DistinctBy(e => e.Reading).ToList();
        var picked = pool.ToList();
        picked.Shuffle(rng);
        var kinds = Enum.GetValues<IdiomQuizKind>();

        var questions = new List<IdiomQuizQuestion>();
        foreach (var answer in picked.Take(count))
        {
            var kind = mode == IdiomQuizMode.Mixed ? kinds[rng.Next(kinds.Length)] : (IdiomQuizKind)(int)mode;
            string right = ChoiceText(kind, answer);
            var others = pool.Where(e => e.Reading != answer.Reading).ToList();
            others.Shuffle(rng);
            var used = new HashSet<string> { right };
            var wrong = others.OrderBy(e => e.Group == answer.Group ? 0 : 1) // 안정 정렬 → 같은 주제 안에서는 무작위
                .Select(e => ChoiceText(kind, e)).Where(used.Add).Take(ChoiceCount - 1);
            var choices = wrong.Append(right).ToList();
            if (choices.Count < 2) continue;
            choices.Shuffle(rng);
            questions.Add(new IdiomQuizQuestion(kind, answer, choices));
        }
        return questions;
    }
}
