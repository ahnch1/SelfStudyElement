namespace SelfStudy.Core.Vocab;

public enum QuizKind
{
    /// <summary>뜻 보고 낱말 고르기</summary>
    MeaningToWord,
    /// <summary>한자 보고 읽는 소리(낱말) 고르기</summary>
    HanjaToWord,
}

/// <summary>퀴즈 문제 하나: 보기 중 Answer.Word 가 정답</summary>
public sealed record QuizQuestion(QuizKind Kind, WordEntry Answer, IReadOnlyList<string> Choices)
{
    public string Prompt => Kind == QuizKind.MeaningToWord
        ? "이 뜻을 가진 낱말은 무엇일까요?"
        : "이 한자어는 어떻게 읽을까요?";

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
            var kind = !answer.HasMeaning || (answer.HasHanja && rng.Coin()) ? QuizKind.HanjaToWord : QuizKind.MeaningToWord;
            questions.Add(new QuizQuestion(kind, answer, choices));
        }
        return questions;
    }
}
