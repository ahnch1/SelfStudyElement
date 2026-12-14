using SelfStudy.Core.Hanja;

namespace SelfStudy.Core.Tests;

public class HanjaTests
{
    const string Sample = """
    [
      {"char": "歌", "sound": "가", "level": "70", "reading": "노래 가", "radical": "欠", "strokes": 10, "totalStrokes": 14, "long": ""},
      {"char": "學", "sound": "학", "level": "80", "reading": "배울 학", "radical": "子", "strokes": 13, "totalStrokes": 16, "long": ""},
      {"char": "家", "sound": "가", "level": "72", "reading": "집 가", "radical": "宀", "strokes": 7, "totalStrokes": 10, "long": ""},
      {"char": "宀", "sound": "면", "level": "00", "reading": "집 면", "radical": "宀", "strokes": 0, "totalStrokes": 3, "long": ""},
      {"char": "賈", "sound": "가", "level": "12", "reading": "성(姓) 가 | 장사 고", "radical": "貝", "strokes": 6, "totalStrokes": 13, "long": ""},
      {"char": "可", "sound": "가", "level": "50", "reading": "옳을 가:", "radical": "口", "strokes": 2, "totalStrokes": 5, "long": ":"},
      {"char": "", "sound": "가"}
    ]
    """;

    static HanjaDictionary Dict => HanjaDictionary.Parse(Sample);

    static string Chars(IEnumerable<HanjaEntry> es) => string.Concat(es.Select(e => e.Char));

    [Theory]
    [InlineData("80", "8급")]
    [InlineData("72", "7급Ⅱ")]
    [InlineData("30", "3급")]
    [InlineData("32", "3급Ⅱ")]
    [InlineData("12", "2급 (인명·지명)")]
    [InlineData("10", "1급")]
    [InlineData("02", "특급Ⅱ")]
    [InlineData("00", "특급")]
    public void LevelNames(string code, string name) => Assert.Equal(name, HanjaLevel.FromCode(code).Name);

    [Fact]
    public void LevelCoverage()
    {
        var level3 = HanjaLevel.FromCode("30");
        Assert.True(level3.Covers(HanjaLevel.FromCode("32")));
        Assert.True(level3.Covers(HanjaLevel.FromCode("80")));
        Assert.False(level3.Covers(HanjaLevel.FromCode("20")));
        Assert.Equal(12, new HanjaLevel(20).ReadingLimit.Code);
    }

    [Fact]
    public void SortsBySoundThenEasierLevel()
    {
        Assert.Equal("家歌可賈宀學", Chars(Dict.Entries)); // 빈 한자는 빠짐
    }

    [Fact]
    public void SearchRanksCharSoundInitialThenReading()
    {
        var d = Dict;
        Assert.Equal("學", Chars(d.Search("學")));
        Assert.Equal("家歌可賈", Chars(d.Search("가")));
        Assert.Equal("學", Chars(d.Search("ㅎ")));
        Assert.Equal("家宀", Chars(d.Search("집")));
        Assert.Equal("賈", Chars(d.Search("성")));      // 성(姓) 의 괄호는 빼고 비교
        Assert.Equal("歌", Chars(d.Search("노")));      // 훈이 그 말로 시작
        Assert.Equal("賈", Chars(d.Search("장사")));
        Assert.Equal("學", Chars(d.Search(" 배울 ")));
        Assert.Empty(d.Search("없는말"));
        Assert.Equal(6, d.Search("").Count);
        Assert.Equal("家學", Chars(d.Search("", e => e.LevelInfo.Code >= 72)));
    }

    [Fact]
    public void EntryDetails()
    {
        var d = Dict;
        var jia = d.Find("賈")!;
        Assert.Equal(["성(姓) 가", "장사 고"], jia.Readings);
        Assert.Equal("집 면", d.RadicalReading(d.Find("家")!));
        Assert.Null(d.RadicalReading(jia));
        Assert.StartsWith("긴소리", d.Find("可")!.LongText);
        Assert.Equal(["옳을", "가"], d.Find("可")!.Words);
    }

    [Fact]
    public void BadJsonThrows() => Assert.Throws<HanjaDictionaryException>(() => HanjaDictionary.Parse("[{"));

    // ── 배포하는 reference/hanja.json (tools/build_hanja.ps1 로 만든 것) ──

    static HanjaDictionary LoadFile()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return HanjaDictionary.Load(Path.Combine(dir!.FullName, "reference", HanjaDictionary.FileName));
    }

    [Fact]
    public void FileMatchesOfficialReadingCounts()
    {
        var all = LoadFile().Entries;
        Assert.Equal(5978, all.Count);
        Assert.Equal(all.Count, all.Select(e => e.Char).Distinct().Count());
        var expected = new Dictionary<int, int>
        {
            [80] = 50, [72] = 100, [70] = 150, [62] = 225, [60] = 300, [52] = 400, [50] = 500, [42] = 750,
            [40] = 1000, [32] = 1500, [30] = 1817, [20] = 2355, [10] = 3500, [02] = 4650, [00] = 5978, // 특급Ⅱ: 일러두기 표는 4918자지만 데이터는 4650자
        };
        foreach (var exam in HanjaLevel.Exams)
        {
            var limit = exam.ReadingLimit;
            Assert.Equal(expected[exam.Code], all.Count(e => limit.Covers(e.LevelInfo)));
        }
    }

    [Fact]
    public void FileEntriesAreComplete()
    {
        foreach (var e in LoadFile().Entries)
        {
            Assert.True(e.LevelInfo.IsValid, e.Char);
            Assert.NotNull(HanjaDictionary.Initial(e.Sound));
            Assert.NotEmpty(e.Readings);
            Assert.NotEmpty(e.Radical);
            Assert.InRange(e.Strokes, 0, e.TotalStrokes);
            Assert.Contains(e.Long, new[] { "", ":", "(:)" });
        }
    }
}
