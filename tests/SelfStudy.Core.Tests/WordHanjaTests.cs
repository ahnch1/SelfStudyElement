using SelfStudy.Core.Hanja;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Tests;

/// <summary>단어장의 뜻이 같은 한자 (hunHanja, tools/build_word_hanja.py) 검사</summary>
public class WordHanjaTests
{
    static string Reference(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "reference", file);
    }

    static WordEntry Word(WordBook book, string word) => book.Words.First(w => w.Word == word);

    [Fact]
    public void ReadingSplitsIntoHunAndSound()
    {
        var h = new HunHanja { Char = "暇", Reading = "틈/겨를 가" };
        Assert.Equal("틈/겨를", h.Hun);
        Assert.Equal("가", h.Sound);
    }

    [Fact]
    public void ParseReadsHunHanjaAndDefaultsToEmpty()
    {
        var book = WordBook.Parse("""[{"word":"가깝다","hunHanja":[{"char":" 近 ","reading":"가까울 근"}]},{"word":"가게"}]""");
        Assert.Equal("近", book.Words[0].HunHanja.Single().Char);
        Assert.Empty(book.Words[1].HunHanja);
    }

    /// <summary>모든 한자는 급수별 배정한자 (hanja.json) 에 있고, 맞은 훈음은 그 한자의 훈음 가운데 하나</summary>
    [Fact]
    public void EveryHanjaIsInTheLevelDictionary()
    {
        var hanja = HanjaDictionary.Load(Reference(HanjaDictionary.FileName));
        var book = WordBook.Load(Reference(WordBook.FileName));
        Assert.True(book.Words.Count(w => w.HunHanja.Length > 0) >= 200);
        foreach (var w in book.Words)
            foreach (var h in w.HunHanja)
            {
                var e = hanja.Find(h.Char);
                Assert.NotNull(e);
                Assert.Contains(e!.Readings, r => r.Replace("(:)", "").Replace(":", "").Trim() == h.Reading);
                Assert.NotEmpty(h.Hun);
            }
    }

    [Fact]
    public void VerbsMatchByModifierFormAndEasyLevelComesFirst()
    {
        var book = WordBook.Load(Reference(WordBook.FileName));
        Assert.Equal("近", Word(book, "가깝다").HunHanja[0].Char);   // 가까울 근 (ㅂ 불규칙)
        Assert.Equal("敎", Word(book, "가르치다").HunHanja[0].Char); // 가르칠 교
        Assert.Equal("中", Word(book, "가운데").HunHanja[0].Char);   // 8급 먼저
        Assert.Contains(Word(book, "짓다").HunHanja, h => h.Char == "作"); // 지을 작 (ㅅ 불규칙)
        Assert.DoesNotContain(Word(book, "달다").HunHanja, h => h.Char == "月"); // 소리만 같은 것은 뺌
    }
}
