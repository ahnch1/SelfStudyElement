using SelfStudy.Core.Text;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Tests;

public class VocabTests
{
    const string Json = """
        [
          { "word": " 학교 ", "hanja": "學校", "reading": ["배울 학", "학교 교"], "meaning": "공부하는 곳", "example": "학교에 가요.", "grade": 1 },
          { "word": "하늘", "hanja": null, "meaning": "땅 위 공간", "example": "하늘이 파래요.", "grade": 1 },
          { "word": "", "meaning": "빈 낱말은 건너뜀" },
          { "word": "친구", "hanja": "親舊", "meaning": "가까운 사람", "grade": 2 },
          { "word": "나무", "meaning": "자라는 식물", "grade": 2 },
          { "word": "색연필", "pronunciation": "생년필", "source": "알맹이", "grade": 3 },
        ]
        """;

    [Fact]
    public void ParsesAndCleans()
    {
        var book = WordBook.Parse(Json);
        Assert.Equal(5, book.Words.Count);
        Assert.Equal("학교", book.Words[0].Word);
        Assert.False(book.Words[1].HasHanja);
        Assert.Equal([("學", "배울 학"), ("校", "학교 교")], book.Words[0].HanjaChars());
        Assert.Equal([("親", null), ("舊", null)], book.Words[2].HanjaChars());
        Assert.Equal([1, 2, 3], book.Grades);
        Assert.Equal("생년필", book.Words[4].Pronunciation);
        Assert.Equal(["알맹이"], book.Sources);
        Assert.False(book.Words[4].Quizzable); // 뜻도 한자도 없음
    }

    [Fact]
    public void BadJsonThrowsFriendlyError() => Assert.Throws<WordBookException>(() => WordBook.Parse("[ { "));

    [Fact]
    public void DeckWrapsAndKeepsCurrent()
    {
        var book = WordBook.Parse(Json);
        var deck = new WordDeck(new Random(1));
        deck.Reset(book.Words, shuffle: false);
        deck.Previous();
        Assert.Equal("색연필", deck.Current!.Word);
        deck.Next();
        Assert.Equal("학교", deck.Current!.Word);
        deck.Next();
        deck.Reset(book.Words.Where(w => w.Grade == 1), shuffle: false);
        Assert.Equal("하늘", deck.Current!.Word);
        deck.Reset(book.Words, shuffle: true);
        Assert.Equal(5, deck.Cards.Distinct().Count());
    }

    [Fact]
    public void QuizChoicesContainAnswer()
    {
        var book = WordBook.Parse(Json);
        var qs = WordQuiz.Create(book.Words, book.Words, 10, new Random(3));
        Assert.Equal(4, qs.Count); // 색연필은 뜻 · 한자가 없어 문제로 내지 않음
        foreach (var q in qs)
        {
            Assert.True(q.Answer.Quizzable);
            if (!q.Answer.HasMeaning) Assert.Equal(QuizKind.HanjaToWord, q.Kind);
            Assert.Contains(q.AnswerText, q.Choices);
            Assert.Equal(q.Choices.Count, q.Choices.Distinct().Count());
            if (q.Kind != QuizKind.WordToMeaning) Assert.Equal(4, q.Choices.Count); // 뜻 보기는 뜻이 있는 낱말 수만큼
            if (q.Kind == QuizKind.HanjaToWord) Assert.True(q.Answer.HasHanja);
        }
    }

    [Theory]
    [InlineData(27, "은")] [InlineData(15, "는")] [InlineData(10, "은")] [InlineData(42, "는")]
    [InlineData(100, "은")] [InlineData(3, "은")] [InlineData(9, "는")] [InlineData(0, "은")]
    public void Josa(int n, string expected) => Assert.Equal(expected, Korean.EunNeun(n));

    [Fact]
    public void Counting()
    {
        Assert.Equal("하나, 둘!", Korean.CountingText(2));
        Assert.Equal("하나, 둘, 셋 … 열둘!", Korean.CountingText(12));
    }
}
