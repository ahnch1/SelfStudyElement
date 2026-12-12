using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Tests;

/// <summary>배포하는 단어장 setting/words.json (tools/build_words.py 로 만든 것) 검사</summary>
public class WordsFileTests
{
    static WordBook Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return WordBook.Load(Path.Combine(dir!.FullName, "setting", WordBook.FileName));
    }

    [Fact]
    public void LoadsWithoutDuplicates()
    {
        var words = Load().Words;
        Assert.True(words.Count > 1000);
        var dupes = words.GroupBy(w => w.Word.Replace(" ", "")).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.Empty(dupes);
    }

    [Fact]
    public void EveryWordIsCleanAndHasSource()
    {
        foreach (var w in Load().Words)
        {
            Assert.False(string.IsNullOrWhiteSpace(w.Source), w.Word);
            Assert.DoesNotMatch(@"^\d+\s|\s\d+$|[,./]", w.Word); // 쪽수가 붙은 것
            Assert.InRange(w.Grade, 1, 6);
            if (w.HasHanja) Assert.Equal(w.HanjaChars().Count, w.Reading?.Length ?? 0);
        }
    }

    [Fact]
    public void QuizHasEnoughWords() => Assert.True(Load().Words.Count(w => w.Quizzable) >= WordQuiz.ChoiceCount);
}
