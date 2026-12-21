using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;

namespace SelfStudy.Core.Tests;

/// <summary>천자문 · 명심보감 · 사자성어 (PhraseBook) 검사</summary>
public class PhraseBookTests
{
    static string Reference(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "reference", file);
    }

    static PhraseBook Load(PhraseBookKind kind) => PhraseBook.Load(kind, Reference(PhraseBook.FileName(kind)));

    [Fact]
    public void CheonjamunHasThousandDifferentLetters()
    {
        var book = Load(PhraseBookKind.Cheonjamun);
        Assert.Equal("천자문", book.Title);
        Assert.Equal(125, book.Items.Count);
        var letters = book.Items.SelectMany(e => e.Letters).ToList();
        Assert.Equal(1000, letters.Count);
        Assert.True(letters.Select(l => l.Char).Distinct().Count() >= 990); // 판본에 따라 겹치는 글자가 몇 있음
        Assert.Equal("天地玄黃 宇宙洪荒", book.Items[0].Hanja);
        Assert.Equal("천지현황 우주홍황", book.Items[0].Reading);
        Assert.All(book.Items, e => Assert.NotEmpty(e.Meaning));
    }

    [Theory]
    [InlineData(PhraseBookKind.Cheonjamun)]
    [InlineData(PhraseBookKind.Myeongsim)]
    [InlineData(PhraseBookKind.Idioms)]
    public void ReadingMatchesHanjaLetterByLetter(PhraseBookKind kind)
    {
        var book = Load(kind);
        Assert.NotEmpty(book.Items);
        Assert.All(book.Items, e =>
        {
            Assert.All(e.Letters, l => Assert.NotEqual("", l.Sound));
            Assert.Equal(e.HanjaWords.Select(w => w.Length), e.Reading.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Length));
            Assert.NotEmpty(e.Group);
            Assert.NotEmpty(e.Meaning);
        });
    }

    [Fact]
    public void IdiomsAreFourLettersAndUnique()
    {
        var book = Load(PhraseBookKind.Idioms);
        Assert.True(book.Items.Count >= 100);
        Assert.All(book.Items, e => { Assert.Equal(4, e.Hanja.Length); Assert.Equal(4, e.Reading.Length); Assert.NotEmpty(e.Note); });
        Assert.Equal(book.Items.Count, book.Items.Select(e => e.Reading).Distinct().Count());
        Assert.Equal("글자 풀이", book.NoteLabel);
    }

    [Fact]
    public void IdiomLettersAreInHanjaDictionary()
    {
        var dict = HanjaDictionary.Load(Reference(HanjaDictionary.FileName));
        var missing = Load(PhraseBookKind.Idioms).Items.SelectMany(e => e.Letters).Where(l => dict.FindAny(l.Char) is null).Select(l => l.Char).Distinct();
        Assert.Empty(missing);
    }

    [Fact]
    public void FindAnyMatchesCompatibilityHanja()
    {
        var dict = HanjaDictionary.Load(Reference(HanjaDictionary.FileName));
        Assert.Equal("금", dict.FindAny("\u91D1")?.Sound); // 사전은 호환 한자 金(U+F90A)
        Assert.Equal("불", dict.FindAny("\u4E0D")?.Sound);
        Assert.Null(dict.FindAny("가"));
    }

    [Fact]
    public void SearchByReadingHanjaInitialsAndMeaning()
    {
        var book = Load(PhraseBookKind.Idioms);
        Assert.Equal("일석이조", book.Search("일석")[0].Reading);
        Assert.Equal("일석이조", book.Search("一石")[0].Reading);
        Assert.Equal("일석이조", book.Search("ㅇㅅㅇㅈ")[0].Reading);
        Assert.Contains(book.Search("친구"), e => e.Reading == "죽마고우");
        Assert.Equal(book.Items.Count, book.Search("  ").Count);
        Assert.Empty(book.Search("없는말없는말"));
    }

    [Fact]
    public void ParseSkipsEmptyAndUsesDefaults()
    {
        var book = PhraseBook.Parse(PhraseBookKind.Myeongsim, """{"items": [{"hanja": " 子曰 ", "reading": "자왈"}, {"hanja": ""}, null]}""");
        Assert.Equal("명심보감", book.Title);
        var e = Assert.Single(book.Items);
        Assert.Equal("子曰", e.Hanja);
        Assert.Equal("", e.Note);
        Assert.Throws<PhraseBookException>(() => PhraseBook.Parse(PhraseBookKind.Idioms, "{bad"));
    }

    [Fact]
    public void LayoutKeepsWordsTogetherAndSplitsLongOnes()
    {
        // 칸 10, 줄 너비 100 → 한 줄에 10칸 (마디 사이 3.5)
        Assert.Equal([[4, 4]], PhraseLayout.Rows([4, 4], 10, 100));
        Assert.Equal([[4, 4], [4]], PhraseLayout.Rows([4, 4, 4], 10, 100));
        var rows = PhraseLayout.Rows([25], 10, 100);
        Assert.Equal(25, rows.Sum(r => r.Sum()));
        Assert.All(rows, r => Assert.True(r.Sum() <= 10));
        Assert.All(PhraseLayout.Rows([2, 3, 9, 1, 6], 10, 60), r => Assert.True(r.Sum() * 10 + (r.Count - 1) * 3.5f <= 60.5f));
    }
}
