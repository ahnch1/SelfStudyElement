using SelfStudy.Core.Hanja;

namespace SelfStudy.Core.Tests;

/// <summary>한자 퀴즈 (HanjaQuiz) 검사</summary>
public class HanjaQuizTests
{
    static HanjaEntry E(string ch, string sound, string reading, string level = "80") =>
        new() { Char = ch, Sound = sound, Reading = reading, Level = level };

    static readonly HanjaEntry[] Level8 =
    [
        E("水", "수", "물 수"), E("木", "목", "나무 목"), E("火", "화", "불 화(:)"), E("土", "토", "흙 토"),
        E("金", "금", "쇠 금 | 성(姓) 김"), E("上", "상", "윗  상:"), E("手", "수", "손 수(:)"),
    ];

    [Theory]
    [InlineData("윗  상:", "윗 상")]
    [InlineData("불 화(:)", "불 화")]
    [InlineData("쇠 금 | 성(姓) 김", "쇠 금")]
    [InlineData("시내[澗] 간:", "시내 간")]
    public void ReadingTextCleansMarks(string reading, string text) => Assert.Equal(text, HanjaQuiz.ReadingText(E("X", "x", reading)));

    [Fact]
    public void QuestionsHaveFourDistinctChoicesWithAnswer()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var qs = HanjaQuiz.Create(Level8, Level8, 10, new Random(seed));
            Assert.Equal(Level8.Length, qs.Count);
            Assert.Equal(Level8.Length, qs.Select(q => q.Answer.Char).Distinct().Count());
            foreach (var q in qs)
            {
                Assert.Equal(HanjaQuiz.ChoiceCount, q.Choices.Count);
                Assert.Equal(q.Choices.Count, q.Choices.Distinct().Count());
                Assert.Single(q.Choices, q.AnswerText);
                Assert.True(q.IsCorrect(q.AnswerText));
                if (q.Answer.Char == "水") Assert.Equal(q.Kind == HanjaQuizKind.ReadingToHanja ? "물 수" : "水", q.Clue);
            }
        }
    }

    [Fact]
    public void ChoiceTextByKind()
    {
        var water = Level8[0];
        Assert.Equal("물 수", HanjaQuiz.ChoiceText(HanjaQuizKind.HanjaToReading, water));
        Assert.Equal("水", HanjaQuiz.ChoiceText(HanjaQuizKind.ReadingToHanja, water));
        Assert.Equal("수", HanjaQuiz.ChoiceText(HanjaQuizKind.HanjaToSound, water));
    }

    [Fact]
    public void SoundQuizNeverHasSameSoundTwice()
    {
        // 水 · 手 는 소리가 같음 → 소리 보기에 '수' 가 두 번 나오면 안 됨 (Distinct 검사로 확인됨), 정답이 하나
        for (int seed = 0; seed < 50; seed++)
            foreach (var q in HanjaQuiz.Create(Level8, Level8, 10, new Random(seed)).Where(q => q.Kind == HanjaQuizKind.HanjaToSound))
                Assert.Single(q.Choices, c => q.IsCorrect(c));
    }

    [Fact]
    public void SmallLevelBorrowsDistractorsFromDictionary()
    {
        var qs = HanjaQuiz.Create(Level8[..1], Level8, 10, new Random(1));
        Assert.Equal(HanjaQuiz.ChoiceCount, Assert.Single(qs).Choices.Count);
    }

    [Fact]
    public void RealDictionaryEveryLevelMakesQuiz()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        var dict = HanjaDictionary.Load(Path.Combine(dir!.FullName, "reference", HanjaDictionary.FileName));
        var rng = new Random(7);
        foreach (var exam in HanjaLevel.Exams)
        {
            var qs = HanjaQuiz.Create(dict.OfExam(exam), dict.Entries, 10, rng);
            Assert.Equal(10, qs.Count);
            Assert.All(qs, q => Assert.Equal(HanjaQuiz.ChoiceCount, q.Choices.Distinct().Count()));
        }
    }
    [Theory]
    [InlineData("물 수", "물")]
    [InlineData("윗  상:", "윗")]
    [InlineData("하/할 위(:)", "하/할")]
    [InlineData("수", "")]
    public void MeaningTextDropsSound(string reading, string meaning) => Assert.Equal(meaning, HanjaQuiz.MeaningText(E("X", "x", reading)));

    [Fact]
    public void HanjaToSoundOrMeaningShowsHanjaAndAsksSoundOrMeaning()
    {
        var kinds = new HashSet<HanjaQuizKind>();
        for (int seed = 0; seed < 30; seed++)
            foreach (var q in HanjaQuiz.Create(Level8, Level8, 10, new Random(seed), HanjaQuizMode.HanjaToSoundOrMeaning))
            {
                kinds.Add(q.Kind);
                Assert.True(q.ClueIsHanja);
                Assert.Equal(q.Answer.Char, q.Clue);
                Assert.Contains(q.AnswerText, q.Choices);
                Assert.Equal(q.Choices.Count, q.Choices.Distinct().Count());
                if (q.Kind == HanjaQuizKind.HanjaToMeaning) Assert.Equal(HanjaQuiz.MeaningText(q.Answer), q.AnswerText);
            }
        // 손 수 · 물 수 처럼 소리가 같은 보기가 모자라면 뜻 문제로 바뀌어도 둘 다 나옴
        Assert.Equal([HanjaQuizKind.HanjaToSound, HanjaQuizKind.HanjaToMeaning], kinds.Order());
    }

    [Fact]
    public void ReadingToHanjaShowsReadingAndAsksHanja()
    {
        var qs = HanjaQuiz.Create(Level8, Level8, 10, new Random(3), HanjaQuizMode.ReadingToHanja);
        Assert.Equal(Level8.Length, qs.Count);
        Assert.All(qs, q =>
        {
            Assert.Equal(HanjaQuizKind.ReadingToHanja, q.Kind);
            Assert.Equal(HanjaQuiz.ReadingText(q.Answer), q.Clue);
            Assert.True(q.ChoicesAreHanja);
            Assert.Equal(HanjaQuiz.ChoiceCount, q.Choices.Count);
            Assert.Contains(q.Answer.Char, q.Choices);
        });
    }

    [Theory]
    [InlineData(HanjaQuizMode.HanjaToSoundOrMeaning)]
    [InlineData(HanjaQuizMode.ReadingToHanja)]
    public void RealDictionaryEveryLevelMakesModeQuiz(HanjaQuizMode mode)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        var dict = HanjaDictionary.Load(Path.Combine(dir!.FullName, "reference", HanjaDictionary.FileName));
        var rng = new Random(11);
        var allowed = HanjaQuiz.KindsOf(mode).Append(HanjaQuizKind.HanjaToReading).ToHashSet();
        foreach (var exam in HanjaLevel.Exams)
        {
            var qs = HanjaQuiz.Create(dict.OfExam(exam), dict.Entries, 10, rng, mode);
            Assert.Equal(10, qs.Count);
            Assert.All(qs, q => Assert.Equal(HanjaQuiz.ChoiceCount, q.Choices.Distinct().Count()));
            Assert.All(qs, q => Assert.Contains(q.Kind, allowed));
        }
    }
}
