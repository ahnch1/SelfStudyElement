using SelfStudy.Core.Hanja;

namespace SelfStudy.Core.Tests;

/// <summary>한자 낱말 예 (reference/hanja_words.json, tools/build_hanja_words.py) 검사</summary>
public class HanjaExamplesTests
{
    static string Reference(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "reference", file);
    }

    [Fact]
    public void ParseSkipsBrokenItems()
    {
        var ex = HanjaExamples.Parse("""{"敎": [["교실", "敎室"], ["교"], ["", "敎"]], "木": []}""");
        Assert.Equal("교실(敎室)", ex.Of("敎").Single().Text);
        Assert.Empty(ex.Of("木"));
        Assert.Empty(ex.Of("水"));
        Assert.Same(HanjaExamples.Empty, HanjaExamples.Parse("not json"));
    }

    [Fact]
    public void MissingFileIsEmpty() => Assert.Same(HanjaExamples.Empty, HanjaExamples.LoadOrEmpty(Path.Combine(Path.GetTempPath(), "없는파일.json")));

    /// <summary>예시의 한자는 모두 배정한자, 낱말과 한자 글자 수가 같고, 그 자리 한자를 그 음으로 읽음 (두음 법칙 포함)</summary>
    [Fact]
    public void EveryExampleUsesTheHanjaInLevelDictionary()
    {
        var hanja = HanjaDictionary.Load(Reference(HanjaDictionary.FileName));
        var examples = HanjaExamples.LoadOrEmpty(Reference(HanjaExamples.FileName));
        Assert.True(examples.Count >= 2500);
        foreach (var e in hanja.Entries)
            foreach (var x in examples.Of(e.Char))
            {
                var chars = System.Globalization.StringInfo.ParseCombiningCharacters(x.Hanja).Length;
                Assert.Equal(x.Word.Length, chars);
                Assert.Contains(e.Char, x.Hanja);
                Assert.All(x.Hanja.EnumerateRunes(), r => Assert.NotNull(hanja.Find(r.ToString())));
            }
    }

    /// <summary>쉬운 급수 (8급 ~ 5급) 한자는 모두 낱말 예가 있음</summary>
    [Fact]
    public void EasyLevelsAllHaveExamples()
    {
        var hanja = HanjaDictionary.Load(Reference(HanjaDictionary.FileName));
        var examples = HanjaExamples.LoadOrEmpty(Reference(HanjaExamples.FileName));
        Assert.All(hanja.Entries.Where(e => e.LevelInfo.Code >= 50), e => Assert.NotEmpty(examples.Of(e.Char)));
        Assert.Contains(examples.Of("敎"), x => x.Word == "교실");
        Assert.Contains(examples.Of("學"), x => x.Word == "학교");
    }
}
