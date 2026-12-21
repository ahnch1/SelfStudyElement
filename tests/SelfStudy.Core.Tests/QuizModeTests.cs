using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Tests;

/// <summary>낱말 퀴즈 방식 · 사자성어 퀴즈 · 한자 공부 단계 (천자문) 검사</summary>
public class QuizModeTests
{
    static string Reference(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "reference", file);
    }

    static readonly Lazy<WordBook> Words = new(() => WordBook.Load(Reference(WordBook.FileName)));
    static readonly Lazy<PhraseBook> Idioms = new(() => PhraseBook.Load(PhraseBookKind.Idioms, Reference(PhraseBook.FileName(PhraseBookKind.Idioms))));

    [Fact]
    public void WordToMeaningAsksMeaningOfShownWord()
    {
        var w = Words.Value.Words;
        var qs = WordQuiz.Create(w, w, 10, new Random(2), WordQuizMode.WordToMeaning);
        Assert.Equal(10, qs.Count);
        Assert.All(qs, q =>
        {
            Assert.Equal(QuizKind.WordToMeaning, q.Kind);
            Assert.Equal(q.Answer.Word, q.Clue);
            Assert.Equal(q.Answer.QuizMeaning, q.AnswerText);
            Assert.True(q.ChoicesAreMeanings);
            Assert.Equal(WordQuiz.ChoiceCount, q.Choices.Distinct().Count());
            Assert.Contains(q.AnswerText, q.Choices);
        });
    }

    [Fact]
    public void MeaningToWordAsksWordOfShownMeaning()
    {
        var w = Words.Value.Words;
        var qs = WordQuiz.Create(w, w, 10, new Random(4), WordQuizMode.MeaningToWord);
        Assert.Equal(10, qs.Count);
        Assert.All(qs, q =>
        {
            Assert.Equal(QuizKind.MeaningToWord, q.Kind);
            Assert.Equal(q.Answer.QuizMeaning, q.Clue);
            Assert.Equal(q.Answer.Word, q.AnswerText);
            Assert.Equal(WordQuiz.ChoiceCount, q.Choices.Distinct().Count());
        });
    }

    [Fact]
    public void MixedWordQuizUsesBothDirections()
    {
        var w = Words.Value.Words;
        var kinds = new HashSet<QuizKind>();
        for (int seed = 0; seed < 10; seed++)
            foreach (var q in WordQuiz.Create(w, w, 10, new Random(seed)))
            {
                kinds.Add(q.Kind);
                Assert.Contains(q.AnswerText, q.Choices);
            }
        Assert.Contains(QuizKind.WordToMeaning, kinds);
        Assert.Contains(QuizKind.MeaningToWord, kinds);
    }

    [Fact]
    public void DeckJumpRandomStaysInRange()
    {
        var deck = new WordDeck(new Random(5));
        deck.Reset(Words.Value.Words, shuffle: false);
        var seen = new HashSet<int>();
        for (int i = 0; i < 20; i++) { deck.JumpRandom(); seen.Add(deck.Index); Assert.InRange(deck.Index, 0, deck.Count - 1); }
        Assert.True(seen.Count > 1);
        new WordDeck(new Random(1)).JumpRandom(); // 빈 묶음도 괜찮음
    }

    [Theory]
    [InlineData(IdiomQuizMode.HanjaReadingToMeaning)]
    [InlineData(IdiomQuizMode.HanjaToMeaning)]
    [InlineData(IdiomQuizMode.MeaningToIdiom)]
    public void IdiomQuizEachMode(IdiomQuizMode mode)
    {
        var qs = IdiomQuiz.Create(Idioms.Value.Items, 10, new Random(3), mode);
        Assert.Equal(10, qs.Count);
        Assert.All(qs, q =>
        {
            Assert.Equal((IdiomQuizKind)(int)mode, q.Kind);
            Assert.Equal(IdiomQuiz.ChoiceCount, q.Choices.Distinct().Count());
            Assert.Contains(q.AnswerText, q.Choices);
            switch (q.Kind)
            {
                case IdiomQuizKind.HanjaReadingToMeaning:
                    Assert.Equal(q.Answer.Hanja, q.ClueHanja); Assert.Equal(q.Answer.Reading, q.ClueReading); Assert.Equal(q.Answer.Meaning, q.AnswerText); break;
                case IdiomQuizKind.HanjaToMeaning:
                    Assert.Equal(q.Answer.Hanja, q.ClueHanja); Assert.Null(q.ClueReading); Assert.Equal(q.Answer.Meaning, q.AnswerText); break;
                default:
                    Assert.Null(q.ClueHanja); Assert.Equal(q.Answer.Meaning, q.ClueMeaning);
                    Assert.Equal($"{q.Answer.Reading}\n{q.Answer.Hanja}", q.AnswerText); Assert.True(q.ChoicesAreIdioms); break;
            }
        });
    }

    [Fact]
    public void IdiomQuizMixedUsesEveryKind()
    {
        var kinds = new HashSet<IdiomQuizKind>();
        for (int seed = 0; seed < 5; seed++) kinds.UnionWith(IdiomQuiz.Create(Idioms.Value.Items, 10, new Random(seed), IdiomQuizMode.Mixed).Select(q => q.Kind));
        Assert.Equal(3, kinds.Count);
        Assert.Equal(IdiomQuiz.Modes.Count, Enum.GetValues<IdiomQuizMode>().Length);
    }

    [Fact]
    public void StagesHaveExamsThenCheonjamunGroups()
    {
        var dict = HanjaDictionary.Load(Reference(HanjaDictionary.FileName));
        var cheonjamun = PhraseBook.Load(PhraseBookKind.Cheonjamun, Reference(PhraseBook.FileName(PhraseBookKind.Cheonjamun)));
        var stages = HanjaStage.Build(dict, cheonjamun);
        Assert.Equal("8급", stages[0].Name);
        var cj = stages.Where(s => s.IsCheonjamun).ToList();
        Assert.Equal(13, cj.Count);
        Assert.Equal(1000, cj.Sum(s => s.Entries.Count));
        Assert.Equal("天", cj[0].Entries[0].Char);
        Assert.StartsWith("천자문 1묶음 (1~80)", cj[0].Name);
        Assert.Equal(stages.Count, stages.Select(s => s.Code).Distinct().Count());
        foreach (var s in cj)
        {
            var qs = HanjaQuiz.Create(s.Entries, dict.Entries, 10, new Random(1), HanjaQuizMode.ReadingToHanja);
            Assert.Equal(10, qs.Count);
        }
        Assert.Equal(stages.Count - 13, HanjaStage.Build(dict, null).Count);
    }
}
